using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The customise mode draws a field its condition hides right now like a hidden one, and the condition has the last word
    /// on it.</summary>
    public class HiddenByConditionTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        private const string Json = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""on"", ""default"": false, ""page"": ""p"" }, { ""key"": ""free"", ""default"": """", ""page"": ""p"" },
            { ""key"": ""stores"", ""kind"": ""multi"", ""default"": ""steam"", ""page"": ""p"", ""options"": [ ""steam"", ""gog"" ] },
            { ""key"": ""own"", ""default"": """", ""page"": ""p"", ""showWhen"": ""on"" },
            { ""key"": ""note"", ""kind"": ""note"", ""help"": ""Only then."", ""page"": ""p"", ""showWhen"": ""on"" },
            { ""key"": ""gog"", ""default"": """", ""page"": ""p"", ""showWhen"": ""stores=gog"" }, { ""key"": ""steam"", ""default"": """", ""page"": ""p"", ""showWhen"": ""stores=steam"" },
            { ""key"": ""both"", ""default"": """", ""page"": ""p"", ""section"": ""S"", ""showWhen"": ""stores=steam"" }, { ""key"": ""inS"", ""default"": """", ""page"": ""p"", ""section"": ""S"" },
            { ""key"": ""old"", ""default"": """", ""page"": ""p"", ""showWhen"": ""on"", ""hidden"": true },
            { ""key"": ""posterOn"", ""default"": false, ""page"": ""p"", ""setsAction"": ""poster"" }, { ""key"": ""while"", ""default"": """", ""page"": ""p"", ""showWhen"": ""posterOn"" },
            { ""key"": ""pair"", ""default"": """", ""page"": ""p"", ""showWhen"": ""on && action:poster"" }, { ""key"": ""notThere"", ""default"": """", ""page"": ""p"", ""showWhen"": ""action:poster=missing"" },
            { ""key"": ""posted"", ""default"": """", ""page"": ""p"", ""showWhen"": ""action:poster"" },
            { ""key"": ""msg"", ""kind"": ""template"", ""default"": ""Hi"", ""page"": ""messages"", ""showWhen"": ""on"" },
            { ""key"": ""elsewhere"", ""kind"": ""template"", ""default"": ""Hi"", ""showWhen"": ""on"" },
            { ""key"": ""debug"", ""default"": """", ""page"": ""about"", ""showWhen"": ""on"" }, { ""key"": ""name"", ""default"": """", ""page"": ""about"" } ],
            ""window"": { ""title"": ""Demo"", ""actions"": [ { ""name"": ""poster"", ""id"": ""3f6c1a52-8b0e-4d47-9a61-c2e5d7f04b18"" } ], ""sections"": [ { ""name"": ""S"", ""showWhen"": ""on"" } ],
              ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""q"", ""title"": ""Q"", ""fields"": [ ""elsewhere"" ] }, ""messages"", ""about"" ] } }";

        private WindowSpec Window(out PageContext ctx, out Schema schema, string layout = null, bool customizing = true)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "gone-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(Json);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, layout);
            }
            Entry.Prepare(spec, schema);
            ctx = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            return spec;
        }

        /// <summary>A page as the window has it once it is open: built, and its conditions read.</summary>
        private static FrameworkElement Page(WindowSpec spec, PageContext ctx, string id = "p", bool settle = true)
        {
            var page = (FrameworkElement)spec.Pages.First(p => p.Id == id).Build(ctx);
            foreach (Action wire in ctx.AfterBuild.ToList())
                wire();
            if (settle)
                Settle(ctx);
            return page;
        }

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
                if (child is DependencyObject next)
                    foreach (T found in In<T>(next))
                        yield return found;
        }

        private static Border Frame(FrameworkElement page, string key) => In<Border>(page).Single(b => (b.Tag as string) == key);

        private static TextBlock Word(Border frame) => ((DockPanel)frame.Child).Children.OfType<TextBlock>().Single(t => DockPanel.GetDock(t) == Dock.Right);

        private static MenuItem MenuEntry(Border frame, string key) => frame.ContextMenu.Items.OfType<MenuItem>().SingleOrDefault(i => (i.Header as string) == Text.T(key));

        private static readonly DependencyProperty Faded = (DependencyProperty)typeof(Ui).GetField("FadedProperty", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        /// <summary>Hidden or not, as the frame, its word and its menu say it, whoever hides it.</summary>
        private static void Shows(Border frame, bool gone)
        {
            Assert.Equal(gone ? 0.5 : 1.0, frame.Opacity);
            Assert.Equal(gone, (bool)frame.GetValue(Faded));
            Assert.Equal(gone ? Text.T("cust.hidden") : "", Word(frame).Text);
            Assert.True(MenuEntry(frame, gone ? "cust.show" : "cust.hide").IsEnabled);
            Assert.Null(MenuEntry(frame, gone ? "cust.hide" : "cust.show"));
        }

        /// <summary>Hide or Show in a field's menu, and the window built again from the file, as it is after every change.</summary>
        private static FrameworkElement Press(ref PageContext ctx, WindowSpec spec, Schema schema, FrameworkElement page, string key, bool hide)
        {
            MenuEntry(Frame(page, key), hide ? "cust.hide" : "cust.show").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            return Again(ref ctx, spec, schema, true);
        }

        private static FrameworkElement Again(ref PageContext ctx, WindowSpec spec, Schema schema, bool customizing, bool on = false)
        {
            spec.Layout = null;
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            ctx = Entry.ContextFor(spec, new JObject { ["on"] = on }, new WindowParts(), new QuietLog(), null);
            return Page(spec, ctx);
        }

        /// <summary>What the window does with the saved values: as it opens, and with every save.</summary>
        private static bool Settle(PageContext ctx) => (bool)typeof(Ui).Assembly.GetType("UIFramework.HiddenState").GetMethod("Settle").Invoke(null, new object[] { ctx.Parts });

        private static bool OnPage(PageContext ctx, string key) => ctx.Parts.Elements[key].Visibility == Visibility.Visible;

        [Fact]
        public void A_field_whose_condition_does_not_hold_looks_hidden() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            FrameworkElement page = Page(spec, ctx);
            Shows(Frame(page, "free"), false);
            Shows(Frame(page, "own"), true);
            Shows(Frame(page, "note"), true);
            // What is ticked in a multi field counts as in the normal window, and a section's condition beside the field's own.
            Shows(Frame(page, "gog"), true);
            Shows(Frame(page, "steam"), false);
            Shows(Frame(page, "both"), true);
            Shows(Frame(page, "inS"), true);
        });

        [Fact]
        public void It_follows_what_the_condition_asks_about() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            FrameworkElement page = Page(spec, ctx);
            foreach (bool on in new[] { true, false })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                foreach (string key in new[] { "own", "note", "both", "inS" })
                    Shows(Frame(page, key), !on);
            }
        });

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Hidden_by_hand_it_comes_once_the_condition_switches_it_on(bool customizing) => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, ByHand, customizing);
            FrameworkElement page = Page(spec, ctx);
            foreach (bool on in new[] { false, true, false })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                foreach (string key in new[] { "own", "inS" })
                    if (customizing)
                        Shows(Frame(page, key), !on);
                    else
                        Assert.Equal(on, OnPage(ctx, key));
                // Nothing brings these back: no condition, or the extension hides it.
                foreach (string key in new[] { "free", "old" })
                    if (customizing)
                        Shows(Frame(page, key), true);
                    else
                        Assert.False(ctx.Parts.Elements.ContainsKey(key));
            }
        });

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_message_on_another_page_is_a_field_like_any_other(bool customizing) => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, @"{ ""fields"": { ""elsewhere"": { ""hidden"": true }, ""msg"": { ""hidden"": true } } }", customizing);
            FrameworkElement page = Page(spec, ctx, "q");
            if (customizing)
                Shows(Frame(page, "elsewhere"), true);
            else
                Assert.Equal(Visibility.Collapsed, ctx.Parts.Elements["elsewhere"].Visibility);
            // One on the Messages page stays hidden.
            Assert.DoesNotContain(spec.Messages, m => m.Key == "msg");
        });

        private const string ByHand = @"{ ""fields"": { ""own"": { ""hidden"": true }, ""free"": { ""hidden"": true }, ""inS"": { ""hidden"": true } } }";

        [Theory]
        [InlineData("own")]
        [InlineData("inS")]
        public void Hide_and_Show_are_the_ones_every_field_has(string key) => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out Schema schema);
            // Shown while the condition hides it, in the normal window too.
            FrameworkElement page = Press(ref ctx, spec, schema, Page(spec, ctx), key, false);
            Shows(Frame(page, key), false);
            Again(ref ctx, spec, schema, false);
            Assert.True(OnPage(ctx, key));
            // Trying the switch ends nothing. Once saved with it on, the condition has the say again.
            foreach (bool on in new[] { true, false, true })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                Assert.True(OnPage(ctx, key));
            }
            Assert.True(Settle(ctx));
            foreach (bool on in new[] { false, true })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                Assert.Equal(on, OnPage(ctx, key));
            }
            // Hidden again by hand, nothing is left in the file.
            page = Again(ref ctx, spec, schema, true);
            page = Press(ref ctx, spec, schema, page, key, true);
            Shows(Frame(page, key), true);
            Assert.Null(spec.Layout.Field(key));

            // Hidden while the condition shows it: it stays so until the condition has been off.
            page = Again(ref ctx, spec, schema, true, on: true);
            Shows(Frame(page, key), false);
            MenuEntry(Frame(page, key), "cust.hide").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            page = Again(ref ctx, spec, schema, true, on: true);
            Shows(Frame(page, key), true);
            Again(ref ctx, spec, schema, false, on: true);
            foreach (bool on in new[] { true, false, true, false })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                Assert.False(OnPage(ctx, key));
            }
            Assert.True(Settle(ctx));
            ctx.Parts.Switches["on"].IsChecked = true;
            Assert.True(OnPage(ctx, key));
        });

        [Fact]
        public void What_the_condition_has_overtaken_leaves_the_file() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out Schema schema, @"{ ""fields"": { ""own"": { ""hidden"": true }, ""inS"": { ""shown"": true }, ""free"": { ""hidden"": true }, ""old"": { ""hidden"": false }, ""note"": { ""hidden"": false } } }", false);
            Page(spec, ctx, settle: false);
            Assert.True(Settle(ctx));
            Assert.Null(spec.Layout.Field("own"));             // the condition hides it
            Assert.True(spec.Layout.Field("inS").Shown);       // the condition says otherwise
            Assert.True(spec.Layout.Field("free").Hidden);     // no condition
            Assert.False(spec.Layout.Field("old").Hidden);     // what lifts the extension's own hide stays
            Assert.False(OnPage(ctx, "note"));                 // as copied from uiframework.layout.default.json: says nothing
            Assert.False(Settle(ctx));
            ctx.Parts.Switches["on"].IsChecked = true;
            Assert.True(Settle(ctx));
            Assert.Null(spec.Layout.Field("inS"));
            Assert.True(OnPage(ctx, "own"));
            ctx.Parts.Switches["on"].IsChecked = false;
            Assert.False(OnPage(ctx, "inS"));
        });

        [Fact]
        public void A_save_takes_it_out_of_the_file_and_an_unsaved_change_does_not()
        {
            const string demo = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""on"", ""default"": true, ""page"": ""p"", ""label"": ""On"" }, { ""key"": ""own"", ""default"": """", ""page"": ""p"", ""showWhen"": ""on"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";
            string file = null;
            void ByHand(string folder)
            {
                file = new LayoutFile(Path.Combine(folder, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, @"{ ""fields"": { ""own"": { ""hidden"": true } } }");
            }
            JToken InFile() => JObject.Parse(File.ReadAllText(file)).SelectToken("fields.own.hidden");
            using (var w = new GlobalSettingTests.Opened(demo, ByHand))
            {
                bool Shown() => w.On(() => OnPage(w.Context, "own"));
                void Turn(bool on) => w.On(() => w.Context.Parts.Switches["on"].IsChecked = on);
                Assert.False(Shown());
                Assert.NotNull(InFile());
                Turn(false);
                Turn(true);
                Assert.False(Shown());
                Assert.NotNull(InFile());
                Turn(false);
                w.On(() => w.Click(Text.T("btn.save")));
                Assert.Null(InFile());
                Turn(true);
                Assert.True(Shown());
            }
        }

        [Fact]
        public void An_action_nobody_has_told_of_yet_overtakes_nothing() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, @"{ ""fields"": { ""posted"": { ""shown"": true } } }", false);
            var watch = new ActionWatch(spec.Actions, null);
            ctx.Parts.Actions = watch;
            Page(spec, ctx);
            Assert.True(OnPage(ctx, "posted"));
            Assert.Equal(true, spec.Layout.Field("posted")?.Shown);
            foreach (string state in new[] { "off", "on", "off" })
            {
                watch.Take(new Dictionary<string, KeyValuePair<string, string>> { ["poster"] = new KeyValuePair<string, string>(state, "Poster") });
                ctx.Parts.RaiseActions();
                Assert.Equal(state == "on", Settle(ctx));
            }
            Assert.False(OnPage(ctx, "posted"));
        });

        [Fact]
        public void Beside_an_action_nobody_tells_of_a_switch_that_is_off_is_enough() => Sta(() =>
        {
            // "both of them": on, and the action, which no host tells of.
            WindowSpec spec = Window(out PageContext ctx, out _, @"{ ""fields"": { ""pair"": { ""hidden"": true }, ""notThere"": { ""hidden"": true } } }", false);
            Page(spec, ctx, settle: false);
            Assert.True(Settle(ctx));
            Assert.Null(spec.Layout.Field("pair"));
            Assert.True(spec.Layout.Field("notThere").Hidden);
        });

        [Fact]
        public void A_reset_leaves_what_the_user_hides_alone() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out Schema schema, ByHand, false);
            Again(ref ctx, spec, schema, false, on: true);
            var now = new JObject { ["own"] = "kept", ["inS"] = "kept", ["steam"] = "typed" };
            var defaults = new JObject { ["own"] = "", ["inS"] = "", ["steam"] = "" };
            Assert.Equal(new JObject { ["own"] = "kept", ["inS"] = "kept", ["steam"] = "" }.ToString(), SettingsStore.ResetShown(now, defaults, spec.ResolvedSettings).ToString());
        });

        [Fact]
        public void One_the_extension_hides_can_be_shown_and_hidden_again() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out Schema schema, @"{ ""fields"": { ""old"": { ""hidden"": false } } }");
            FrameworkElement page = Page(spec, ctx);
            Shows(Frame(page, "old"), true);
            ctx.Parts.Switches["on"].IsChecked = true;
            Shows(Frame(page, "old"), false);
            // Hidden again it is hidden by the extension, and Show brings it while its condition does not.
            page = Press(ref ctx, spec, schema, page, "old", true);
            Assert.Null(spec.Layout.Field("old"));
            ctx.Parts.Switches["on"].IsChecked = true;
            Shows(Frame(page, "old"), true);
            page = Again(ref ctx, spec, schema, true);
            page = Press(ref ctx, spec, schema, page, "old", false);
            Shows(Frame(page, "old"), false);
        });

        [Fact]
        public void What_hangs_on_an_action_follows_the_action() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            var watch = new ActionWatch(spec.Actions, null);
            void Told(string state) => watch.Take(new Dictionary<string, KeyValuePair<string, string>> { ["poster"] = new KeyValuePair<string, string>(state, "Poster") });
            Told("on");
            ctx.Parts.Actions = watch;
            FrameworkElement page = Page(spec, ctx);
            foreach (string state in new[] { "on", "off", "missing", "on" })
            {
                Told(state);
                ctx.Parts.RaiseActions();
                // By the action itself, and by the switch that sets it.
                Assert.Equal(state == "on", ctx.Parts.Switches["posterOn"].IsChecked);
                foreach (string key in new[] { "posted", "while" })
                    Shows(Frame(page, key), state != "on");
            }
        });

        [Fact]
        public void The_layout_file_says_nothing_about_it_and_it_still_moves() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out Schema schema);
            Page(spec, ctx);
            Assert.DoesNotContain("hidden", spec.Layout.Root.ToString());
            Assert.True(Customize.SwapFields(ctx, "p", "own", "free"));
            Assert.DoesNotContain("hidden", spec.Layout.Root.ToString());
            spec.Layout.Save();
            spec.Layout = null;
            Entry.Prepare(spec, schema);
            ctx = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            Shows(Frame(Page(spec, ctx), "own"), true);
            var keys = spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).Select(s => s.Key).ToList();
            Assert.True(keys.IndexOf("own") < keys.IndexOf("free"));
        });

        [Fact]
        public void Messages_stay_as_they_are_and_About_looks_as_in_the_normal_window() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            // The normal window offers every message.
            Shows(Frame(Page(spec, ctx, "messages"), "msg"), false);
            foreach (bool customizing in new[] { true, false })
            {
                spec = Window(out ctx, out _, null, customizing);
                Page(spec, ctx, "about");
                Assert.Equal(Visibility.Collapsed, ctx.Parts.Elements["debug"].Visibility);
                Assert.Equal(Visibility.Visible, ctx.Parts.Elements["name"].Visibility);
            }
        });
    }
}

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
        private static FrameworkElement Page(WindowSpec spec, PageContext ctx, string id = "p")
        {
            var page = (FrameworkElement)spec.Pages.First(p => p.Id == id).Build(ctx);
            foreach (Action wire in ctx.AfterBuild.ToList())
                wire();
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

        private static string Why => Text.T("cust.hidden.condition");

        /// <summary>Hidden or not, as the frame, its word and its menu say it. Where a condition of its own does it, the menu
        /// has nothing to hide.</summary>
        private static void Shows(Border frame, bool gone, bool byItself = false)
        {
            Assert.Equal(gone ? 0.5 : 1.0, frame.Opacity);
            Assert.Equal(gone, (bool)frame.GetValue(Faded));
            Assert.Equal(gone ? Text.T("cust.hidden") : "", Word(frame).Text);
            MenuItem entry = MenuEntry(frame, "cust.hide") ?? MenuEntry(frame, "cust.show");
            Assert.Equal(!byItself, entry.IsEnabled);
            Assert.Equal(byItself ? Why : null, entry.ToolTip as string);
            if (byItself)
                Assert.Equal(Why, Word(frame).ToolTip as string);
        }

        [Fact]
        public void A_field_whose_condition_does_not_hold_looks_hidden() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            FrameworkElement page = Page(spec, ctx);
            Shows(Frame(page, "free"), false);
            Shows(Frame(page, "own"), true, true);
            Shows(Frame(page, "note"), true, true);
            // What is ticked in a multi field counts as in the normal window, and a section's condition beside the field's own.
            Shows(Frame(page, "gog"), true, true);
            Shows(Frame(page, "steam"), false, true);
            Shows(Frame(page, "both"), true, true);
            // By its section alone: it can still be hidden for good.
            Shows(Frame(page, "inS"), true);
            Assert.NotNull(MenuEntry(Frame(page, "inS"), "cust.hide"));
            Assert.Equal(Why, Word(Frame(page, "inS")).ToolTip);
        });

        [Fact]
        public void It_follows_what_the_condition_asks_about() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            FrameworkElement page = Page(spec, ctx);
            foreach (bool on in new[] { true, false })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                foreach (string key in new[] { "own", "note", "both" })
                    Shows(Frame(page, key), !on, true);
                Shows(Frame(page, "inS"), !on);
            }
        });

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Hidden_by_hand_it_still_comes_with_its_condition(bool customizing) => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, ByHand, customizing);
            FrameworkElement page = Page(spec, ctx);
            foreach (bool on in new[] { false, true, false })
            {
                ctx.Parts.Switches["on"].IsChecked = on;
                if (customizing)
                    Shows(Frame(page, "own"), !on, true);
                else
                    Assert.Equal(on ? Visibility.Visible : Visibility.Collapsed, ctx.Parts.Elements["own"].Visibility);
                // Nothing of its own brings these back: no condition, its section's, or the extension hides it.
                foreach (string key in new[] { "free", "inS", "old" })
                    if (customizing)
                    {
                        Shows(Frame(page, key), true);
                        Assert.NotNull(MenuEntry(Frame(page, key), "cust.show"));
                    }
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
                Shows(Frame(page, "elsewhere"), true, true);
            else
                Assert.Equal(Visibility.Collapsed, ctx.Parts.Elements["elsewhere"].Visibility);
            // One on the Messages page stays hidden.
            Assert.DoesNotContain(spec.Messages, m => m.Key == "msg");
        });

        private const string ByHand = @"{ ""fields"": { ""own"": { ""hidden"": true }, ""free"": { ""hidden"": true }, ""inS"": { ""hidden"": true } } }";

        [Fact]
        public void One_the_extension_hides_can_be_shown_and_hidden_again() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, @"{ ""fields"": { ""old"": { ""hidden"": false } } }");
            FrameworkElement page = Page(spec, ctx);
            ctx.Parts.Switches["on"].IsChecked = true;
            Shows(Frame(page, "old"), false);
            Assert.NotNull(MenuEntry(Frame(page, "old"), "cust.hide"));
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
                    Shows(Frame(page, key), state != "on", true);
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
            Shows(Frame(Page(spec, ctx), "own"), true, true);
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

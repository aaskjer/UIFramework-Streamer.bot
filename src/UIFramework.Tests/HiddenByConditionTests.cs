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
    /// <summary>The customise mode draws a field its condition hides right now like a hidden one, and says why.</summary>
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
            { ""key"": ""both"", ""default"": """", ""page"": ""p"", ""section"": ""S"", ""showWhen"": ""stores=steam"" },
            { ""key"": ""posterOn"", ""default"": false, ""page"": ""p"", ""setsAction"": ""poster"" }, { ""key"": ""while"", ""default"": """", ""page"": ""p"", ""showWhen"": ""posterOn"" },
            { ""key"": ""posted"", ""default"": """", ""page"": ""p"", ""showWhen"": ""action:poster"" },
            { ""key"": ""msg"", ""kind"": ""template"", ""default"": ""Hi"", ""page"": ""messages"", ""showWhen"": ""on"" },
            { ""key"": ""debug"", ""default"": """", ""page"": ""about"", ""showWhen"": ""on"" }, { ""key"": ""name"", ""default"": """", ""page"": ""about"" } ],
            ""window"": { ""title"": ""Demo"", ""actions"": [ { ""name"": ""poster"", ""id"": ""3f6c1a52-8b0e-4d47-9a61-c2e5d7f04b18"" } ], ""sections"": [ { ""name"": ""S"", ""showWhen"": ""on"" } ],
              ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, ""messages"", ""about"" ] } }";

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

        private static string Why => Text.T("cust.hidden.condition", Text.T("cust.hide"));

        /// <summary>"hidden" and why, or nothing at all, as the frame, its word and its menu say it.</summary>
        private static void Shows(Border frame, bool gone, string why = null)
        {
            Assert.Equal(gone ? 0.5 : 1.0, frame.Opacity);
            Assert.Equal(gone, (bool)frame.GetValue(Faded));
            Assert.Equal(gone ? Text.T("cust.hidden") : "", Word(frame).Text);
            Assert.Equal(why, Word(frame).ToolTip as string);
            Assert.Equal(why, (MenuEntry(frame, "cust.hide") ?? MenuEntry(frame, "cust.show")).ToolTip as string);
        }

        [Fact]
        public void A_field_whose_condition_does_not_hold_looks_hidden_and_says_why() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _);
            FrameworkElement page = Page(spec, ctx);
            Shows(Frame(page, "free"), false);
            Shows(Frame(page, "own"), true, Why);
            Shows(Frame(page, "note"), true, Why);
            // What is ticked in a multi field counts as in the normal window, and a section's condition beside the field's own.
            Shows(Frame(page, "gog"), true, Why);
            Shows(Frame(page, "steam"), false);
            Shows(Frame(page, "both"), true, Why);
            // Show could not bring it back: the menu hides it for good.
            Assert.NotNull(MenuEntry(Frame(page, "own"), "cust.hide"));
            Assert.Null(MenuEntry(Frame(page, "own"), "cust.show"));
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
                    Shows(Frame(page, key), !on, on ? null : Why);
            }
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
                    Shows(Frame(page, key), state != "on", state == "on" ? null : Why);
            }
        });

        [Fact]
        public void One_the_user_hid_says_hidden_alone_and_can_be_shown() => Sta(() =>
        {
            WindowSpec spec = Window(out PageContext ctx, out _, @"{ ""fields"": { ""own"": { ""hidden"": true }, ""free"": { ""hidden"": true } } }");
            FrameworkElement page = Page(spec, ctx);
            foreach (string key in new[] { "own", "free" })
            {
                Shows(Frame(page, key), true);
                Assert.NotNull(MenuEntry(Frame(page, key), "cust.show"));
            }
            // The condition does not fade it in again.
            ctx.Parts.Switches["on"].IsChecked = true;
            Shows(Frame(page, "own"), true);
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
            Shows(Frame(Page(spec, ctx), "own"), true, Why);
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

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>What the window asks again while it is in use does not hold its thread: an auto panel after a change and
    /// every few seconds, a dropdown's options after a change, the log after a round. And the log goes into its table in
    /// one step, and only while its page is in front.</summary>
    [Collection("Patient.QuickMs")]
    public class WindowHoldTests
    {
        // Long enough to tell a window that waits from a slow machine.
        private const int Quick = 4000, HeldAfter = 2000;

        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                int quick = Patient.QuickMs;
                try
                {
                    Text.Use(Conventions.Default.Lang);
                    Theme.IsDark = Theme.IsDark;
                    Patient.QuickMs = Quick;
                    body();
                }
                catch (Exception ex) { failure = ex; }
                finally { Patient.QuickMs = quick; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static void Pump(int milliseconds) => PumpUntil(() => false, milliseconds);

        private static void PumpUntil(Func<bool> done, int milliseconds = 10000)
        {
            var watch = Stopwatch.StartNew();
            while (!done() && watch.ElapsedMilliseconds < milliseconds)
            {
                var frame = new DispatcherFrame();
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
                Dispatcher.PushFrame(frame);
                Thread.Sleep(10);
            }
        }

        private static IEnumerable<T> Find<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit) yield return hit;
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                foreach (var found in Find<T>(child))
                    yield return found;
        }

        private static void Set(PageContext ctx, string property, object value) =>
            typeof(PageContext).GetProperty(property).SetValue(ctx, value);

        /// <summary>The project behind the window. Each question notes whether the window's thread did anything while it
        /// was out.</summary>
        private sealed class Project : NoHooks
        {
            private readonly Dispatcher _window = Dispatcher.CurrentDispatcher;
            private readonly List<bool> _held = new List<bool>();
            public Func<JObject, string> Answer = values => null;
            public Func<JObject, string> Offer = values => null;
            public readonly List<string> Lines = new List<string>();

            /// <summary>Per question so far: whether the window waited for its answer.</summary>
            public bool[] Held { get { lock (_held) return _held.ToArray(); } }

            private void Note()
            {
                // Not disposed: a window that waited sets it only after this.
                var alive = new ManualResetEventSlim();
                _window.BeginInvoke(DispatcherPriority.Send, new Action(alive.Set));
                bool held = !alive.Wait(HeldAfter);
                lock (_held) _held.Add(held);
            }

            public override string Test(string name, JObject settings) { Note(); return Answer(settings); }
            public override string Options(string key, JObject settings) { Note(); return Offer(settings); }
            public override IEnumerable<LogEntry> ReadLog()
            {
                List<string> lines;
                lock (Lines) lines = Lines.ToList();
                Note();
                return lines.Select(LogEntry.Parse).ToList();
            }
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        private const string Head = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [ ";

        /// <summary>The settings as fields on one page, with what the shell gives a page: the values as they stand, and
        /// word of every change.</summary>
        private static (WindowSpec Spec, WindowParts Parts, StackPanel Page) Built(string settings, IHostHooks hooks)
        {
            var schema = Schema.Parse(Head + settings + " ] }");
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            Text.Use(Conventions.Default.Lang);
            Assert.Empty(spec.Problems);
            var saved = (JObject)spec.Defaults.DeepClone();
            var parts = new WindowParts();
            var ctx = Entry.ContextFor(spec, saved, parts, new QuietLog(), hooks);
            var page = new StackPanel();
            var listeners = new List<Action>();
            Set(ctx, "OnAnyChange", (Action<Action>)listeners.Add);
            Set(ctx, "LiveSettings", (Func<JObject>)(() =>
            {
                var live = (JObject)saved.DeepClone();
                FieldBinding.Save(live, page, transientToo: true);
                return live;
            }));
            foreach (var setting in spec.ResolvedSettings)
                page.Children.Add(SchemaPage.Render(ctx, setting));
            foreach (var wire in ctx.AfterBuild)
                wire();
            FieldBinding.HookChangeTracking(page, () => { foreach (var listener in listeners) listener(); });
            return (spec, parts, page);
        }

        private static bool Shows(DependencyObject page, string text) => Find<TextBlock>(page).Any(t => t.Text == text);

        private const string Odds = @"{ ""key"": ""odds"", ""default"": """", ""kind"": ""action"", ""auto"": true }, { ""key"": ""bet"", ""default"": 10 }, { ""key"": ""name"", ""default"": ""a"" }";

        // ---- Panels --------------------------------------------------------------------------------------------

        [Fact]
        public void APanelIsWaitedForWhenItsPageFirstShowsAndNotAfterAChange() => Sta(() =>
        {
            var project = new Project { Answer = values => @"{ ""lines"": [ ""Bet " + values["bet"] + @""" ] }" };
            var (spec, parts, page) = Built(Odds, project);
            string on = spec.ResolvedSettings.First().Page;

            // A quick answer is in the box as the page comes to the front, without a look at the queue.
            parts.Refresh(on);
            Assert.True(Shows(page, "Bet 10"));
            Assert.Equal(new[] { true }, project.Held);

            // After a change the window goes on, and the last answer stands until the new one is there.
            parts.Boxes["bet"].Text = "25";
            PumpUntil(() => Shows(page, "Bet 25"));
            Assert.True(Shows(page, "Bet 25"));
            Assert.Equal(new[] { true, false }, project.Held);

            // Neither does coming back to the page hold it.
            parts.Refresh(on);
            Assert.True(Shows(page, "Bet 25"));
            PumpUntil(() => project.Held.Length == 3);
            Assert.Equal(new[] { true, false, false }, project.Held);
        });

        [Fact]
        public void AnAnswerForTheValuesBeforeAChangeDoesNotGoOverWhatWasTyped() => Sta(() =>
        {
            var typed = new ManualResetEventSlim();
            int asked = 0;
            var project = new Project();
            var (_, parts, _) = Built(Odds, project);
            project.Answer = values =>
            {
                // The first answer is on its way while the user types into the field it sets.
                if (Interlocked.Increment(ref asked) == 1)
                {
                    typed.Wait(5000);
                    return @"{ ""set"": { ""bet"": 11 } }";
                }
                return @"{ ""set"": { ""name"": ""for " + values["bet"] + @""" } }";
            };
            parts.Boxes["name"].Text = "b";
            PumpUntil(() => Volatile.Read(ref asked) == 1);
            parts.Boxes["bet"].Text = "99";
            typed.Set();
            PumpUntil(() => parts.Boxes["name"].Text == "for 99");
            Assert.Equal("for 99", parts.Boxes["name"].Text);
            Assert.Equal("99", parts.Boxes["bet"].Text);
        });

        // ---- Options -------------------------------------------------------------------------------------------

        [Fact]
        public void OptionsAreWaitedForAsThePagesAreBuiltAndNotAfterAChange() => Sta(() =>
        {
            var project = new Project { Offer = values => (string)values["country"] == "FR" ? @"[""BRE"", ""IDF""]" : @"[""BE"", ""HH""]" };
            var (_, parts, _) = Built(@"{ ""key"": ""country"", ""default"": ""DE"", ""kind"": ""options"", ""options"": [""DE"", ""FR""] },
                { ""key"": ""region"", ""default"": """", ""kind"": ""options"", ""optionsFrom"": ""country"" }", project);
            string[] Offered() => parts.Combos["region"].Items.OfType<ComboBoxItem>().Select(i => i.Tag as string).Where(v => !string.IsNullOrEmpty(v)).ToArray();
            Assert.Equal(new[] { "BE", "HH" }, Offered());

            var country = parts.Combos["country"];
            country.SelectedItem = country.Items.OfType<ComboBoxItem>().Single(i => (i.Tag as string) == "FR");
            PumpUntil(() => Offered().Contains("BRE"));
            Assert.Equal(new[] { "BRE", "IDF" }, Offered());
            Assert.Equal(new[] { true, false }, project.Held);
        });

        // ---- The log -------------------------------------------------------------------------------------------

        private static string Line(int i) => $"[2026-11-07 {i / 3600:00}:{i / 60 % 60:00}:{i % 60:00}] {(i % 2 == 0 ? "WIN" : "LOSS")} | User: user{i} | Platform: twitch";

        private static FrameworkElement LogPageOf(Project project, string folder = null)
        {
            var spec = new WindowSpec();
            spec.Log.Folder = folder;
            var ctx = new PageContext();
            Set(ctx, "Spec", spec);
            Set(ctx, "Hooks", project);
            Set(ctx, "Log", new QuietLog());
            return (FrameworkElement)LogPage.Build(ctx);
        }

        private static ComboBox Combo(FrameworkElement page, string name) =>
            Find<ComboBox>(page).Single(c => AutomationProperties.GetName(c) == Text.T(name));

        private static void ClickReload(FrameworkElement page) =>
            Find<Button>(page).Single(b => AutomationProperties.GetName(b) == Text.T("log.reload")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        [Fact]
        public void ALogReadAgainGoesIntoTheTableInOneStepAndDoesNotHoldTheWindow() => Sta(() =>
        {
            var project = new Project();
            for (int i = 0; i < 500; i++) project.Lines.Add(Line(i));
            var page = LogPageOf(project);
            var grid = Find<DataGrid>(page).Single();
            Assert.Equal(500, grid.Items.Count);   // there as the page is built
            Combo(page, "log.result").SelectedItem = "Win";
            Assert.Equal(250, grid.Items.Count);

            int told = 0;
            ((INotifyCollectionChanged)grid.Items).CollectionChanged += (sender, e) => told++;
            lock (project.Lines) project.Lines.Add(Line(500));
            ClickReload(page);
            Assert.Equal(250, grid.Items.Count);   // the entries there stay until the new ones come
            PumpUntil(() => grid.Items.Count == 251);
            Assert.Equal(251, grid.Items.Count);
            Assert.Equal("Win", Combo(page, "log.result").SelectedItem);
            Assert.Equal("user500", ((LogEntry)grid.Items[0]).User);
            // Once for the entries, once for the filter; it was once per entry.
            Assert.InRange(told, 1, 5);
            Assert.Equal(new[] { true, false }, project.Held);
        });

        [Fact]
        public void ALogWrittenToBehindAnotherPageIsReadWhenItsPageShows() => Sta(() =>
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "holds-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var project = new Project();
            project.Lines.Add(Line(0));
            var page = LogPageOf(project, folder);
            var window = new Window
            {
                Width = 700, Height = 420, Content = new Grid { Children = { page } }, ShowInTaskbar = false, ShowActivated = false,
                Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual
            };
            window.Show();
            try
            {
                var grid = Find<DataGrid>(page).Single();
                int Reads() => project.Held.Length;
                void Round(int i)
                {
                    lock (project.Lines) project.Lines.Add(Line(i));
                    File.AppendAllText(Path.Combine(folder, "a.log"), Line(i) + "\r\n");
                }
                Assert.Equal(1, Reads());

                // In front, a round shows up by itself.
                Round(1);
                PumpUntil(() => grid.Items.Count == 2);
                Assert.Equal(2, grid.Items.Count);

                // Behind another page nothing is read, however often it is written to.
                page.Visibility = Visibility.Collapsed;
                Pump(100);
                int before = Reads();
                Round(2);
                Pump(1200);
                Round(3);
                Pump(1200);
                Assert.Equal(before, Reads());

                // Back in front it is read once.
                page.Visibility = Visibility.Visible;
                PumpUntil(() => grid.Items.Count == 4);
                Assert.Equal(4, grid.Items.Count);
                Pump(900);
                Assert.Equal(before + 1, Reads());

                // Shown again without a round in between, it is not.
                page.Visibility = Visibility.Collapsed;
                Pump(100);
                page.Visibility = Visibility.Visible;
                Pump(300);
                Assert.Equal(before + 1, Reads());
            }
            finally
            {
                window.Close();
                try { Directory.Delete(folder, true); } catch (IOException) { }
            }
        });
    }
}

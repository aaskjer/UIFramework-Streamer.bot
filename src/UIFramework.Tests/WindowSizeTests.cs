using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.9.0: the place it was closed at, and the least, largest and fixed width a project declares. 3.6.0: the window opens at the size it was closed with, kept in the layout file, and the customise
    /// mode's bar shows and sets that size.</summary>
    public class WindowSizeTests : IDisposable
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

        private string Settings()
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "size-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            return Path.Combine(root, "settings.json");
        }

        private static WindowSpec Spec() => new WindowSpec { Width = 620, Height = 720, MinWidth = 560, MinHeight = 560 };

        [Fact]
        public void The_layout_file_keeps_the_size_and_whether_it_was_maximized()
        {
            string settings = Settings();
            var layout = new LayoutFile(settings);
            Assert.Null(layout.WindowSize);
            Assert.False(layout.WindowMaximized);

            layout.WindowSize = new Size(900.4, 759.6);
            layout.WindowMaximized = true;
            layout.Save();
            var again = LayoutFile.Load(settings);
            Assert.Equal(new Size(900, 760), again.WindowSize);
            Assert.True(again.WindowMaximized);
            Assert.Equal(900, (int)again.Root["window"]["width"]);

            // Taken away, nothing of the window is left in the file.
            again.WindowSize = null;
            again.WindowMaximized = false;
            Assert.Null(again.Root["window"]);

            // A hand edit that is no size reads as none.
            foreach (string window in new[] { @"{ ""width"": ""900"", ""height"": 700 }", @"{ ""width"": 0, ""height"": 700 }", @"{ ""width"": -5, ""height"": 700 }", @"{ ""height"": 700 }", @"""big""" })
            {
                again.Root["window"] = JToken.Parse(window);
                Assert.Null(again.WindowSize);
            }
        }

        [Fact]
        public void It_opens_at_the_kept_size_within_its_least_and_the_screen()
        {
            WindowSpec spec = Spec();
            var layout = new LayoutFile(Settings());
            var screen = new Size(1920, 1040);
            Assert.Equal(new Size(620, 720), Shell.OpeningSize(spec, layout, screen));
            Assert.Equal(new Size(620, 720), Shell.OpeningSize(spec, null, screen));

            layout.WindowSize = new Size(1000, 800);
            Assert.Equal(new Size(1000, 800), Shell.OpeningSize(spec, layout, screen));
            // A smaller screen than the one it was kept on, a hand edit: within the screen, never under the least.
            Assert.Equal(new Size(900, 600), Shell.OpeningSize(spec, layout, new Size(900, 600)));
            layout.WindowSize = new Size(100, 100);
            Assert.Equal(new Size(560, 560), Shell.OpeningSize(spec, layout, screen));
        }

        [Fact]
        public void Closing_keeps_the_size_unless_it_is_the_declared_one()
        {
            WindowSpec spec = Spec();
            var layout = new LayoutFile(Settings());
            // Closed at the size it opened with: nothing to keep.
            Assert.False(Shell.Keep(spec, layout, new Size(620, 720), false));
            Assert.Null(layout.Root["window"]);

            Assert.True(Shell.Keep(spec, layout, new Size(899.6, 701.2), false));
            Assert.Equal(new Size(900, 701), layout.WindowSize);
            Assert.False(Shell.Keep(spec, layout, new Size(900, 701), false));

            // Maximized: its size before that, and that it was.
            Assert.True(Shell.Keep(spec, layout, new Size(900, 701), true));
            Assert.True(layout.WindowMaximized);

            // Back at the declared size: the layout keeps none.
            Assert.True(Shell.Keep(spec, layout, new Size(620, 720), false));
            Assert.Null(layout.Root["window"]);
        }

        [Fact]
        public void The_declared_layout_names_the_declared_size()
        {
            var spec = Spec();
            spec.Title = "Demo";
            JObject declared = LayoutDefault.Of(spec, "en");
            Assert.Equal(620, (int)declared["window"]["width"]);
            Assert.Equal(720, (int)declared["window"]["height"]);
            Assert.Contains(@"""window"": { ""width"": 620, ""height"": 720 }", LayoutDefault.Text(declared));
        }

        // ---- The widths a project declares ------------------------------------------------------------------------

        private static WindowSpec Declared(UiWindow window) => SpecJson.Parse(window.ToJson());

        [Fact]
        public void A_project_declares_the_least_the_largest_or_the_one_width()
        {
            WindowSpec bare = Declared(new UiWindow("Demo"));
            Assert.Equal((620, 560), (bare.Width, bare.MinWidth));
            Assert.True(double.IsPositiveInfinity(bare.MaxWidth));
            Assert.False(bare.FixedWidth);

            WindowSpec both = Declared(new UiWindow("Demo", width: 500, minWidth: 600, maxWidth: 900));
            Assert.Equal((600, 600, 900), (both.Width, both.MinWidth, both.MaxWidth));
            Assert.False(both.FixedWidth);
            Assert.Equal(900, Declared(new UiWindow("Demo", width: 1200, maxWidth: 900)).Width);
            // A largest width under the usual least one takes that along.
            WindowSpec narrow = Declared(new UiWindow("Demo", maxWidth: 480));
            Assert.Equal((480, 480, 480), (narrow.Width, narrow.MinWidth, narrow.MaxWidth));

            WindowSpec one = Declared(new UiWindow("Demo", width: 900, fixedWidth: 700));
            Assert.Equal((700, 700, 700), (one.Width, one.MinWidth, one.MaxWidth));
            Assert.True(one.FixedWidth);
            Assert.Empty(one.ReadProblems);

            // A size kept from before the limits, and a typed one, stay within them.
            var layout = new LayoutFile(Settings()) { WindowSize = new Size(1400, 800) };
            Assert.Equal(new Size(900, 800), Shell.OpeningSize(both, layout, new Size(1920, 1040)));
            Assert.Equal(new Size(700, 800), Shell.OpeningSize(one, layout, new Size(1920, 1040)));
        }

        [Fact]
        public void Widths_that_make_no_sense_are_named_and_left_out()
        {
            WindowSpec crossed = Declared(new UiWindow("Demo", minWidth: 800, maxWidth: 600));
            Assert.Equal(800, crossed.MinWidth);
            Assert.True(double.IsPositiveInfinity(crossed.MaxWidth));
            Assert.Single(crossed.ReadProblems);

            WindowSpec all = Declared(new UiWindow("Demo", minWidth: 600, fixedWidth: 700));
            Assert.Equal((700, 700), (all.MinWidth, all.MaxWidth));
            Assert.Single(all.ReadProblems);

            WindowSpec odd = SpecJson.Parse(JObject.Parse(@"{ ""title"": ""Demo"", ""minWidth"": ""600"", ""maxWidth"": -1, ""fixedWidth"": 0 }"));
            Assert.Equal(560, odd.MinWidth);
            Assert.True(double.IsPositiveInfinity(odd.MaxWidth));
            Assert.Equal(3, odd.ReadProblems.Count);
        }

        // ---- The place --------------------------------------------------------------------------------------------

        [Fact]
        public void It_opens_where_it_was_closed_unless_no_monitor_shows_it_there()
        {
            var size = new Size(600, 700);
            var one = new[] { new Rect(0, 0, 1920, 1040) };
            var two = new[] { new Rect(0, 0, 1920, 1040), new Rect(1920, 0, 1920, 1040) };
            var left = new[] { new Rect(0, 0, 1920, 1040), new Rect(-1280, 0, 1280, 984) };
            Point? At(double x, double y, Rect[] monitors) => WindowPlace.Opening(new Point(x, y), size, monitors);

            Assert.Null(WindowPlace.Opening(null, size, one));
            Assert.Equal(new Point(100, 50), At(100, 50, one));
            Assert.Equal(new Point(-900, 50), At(-900, 50, left));
            // Snapped to an edge: Windows' invisible frame reaches past it.
            Assert.Equal(new Point(-7, 0), At(-7, 0, one));
            // Across two monitors it stays; the second one gone, it moves onto the first.
            Assert.Equal(new Point(1700, 50), At(1700, 50, two));
            Assert.Equal(new Point(1328, 50), At(1700, 50, one));
            // Its monitor is gone, or a hand edit: the middle of the screen.
            Assert.Null(At(2500, 50, one));
            Assert.Null(At(-900, 50, one));
            Assert.Null(At(100, 9000, one));
            Assert.Null(At(100, 50, new Rect[0]));
            // The title bar above the top edge, the lower end under the taskbar.
            Assert.Equal(new Point(100, 0), At(100, -300, one));
            Assert.Equal(new Point(100, 348), At(100, 800, one));
            // Higher than the monitor: the title bar stays on it.
            Assert.Equal(new Point(100, 0), WindowPlace.Opening(new Point(100, 200), new Size(600, 1500), one));
        }

        [Fact]
        public void The_place_is_kept_once_the_window_was_moved_or_resized()
        {
            string settings = Settings();
            var layout = new LayoutFile(settings);
            var opened = new Rect(600, 100, 620, 720);
            Assert.False(Shell.KeepPlace(layout, opened, opened));
            Assert.Null(layout.Root["window"]);

            Assert.True(Shell.KeepPlace(layout, opened, new Rect(-300.4, 80.2, 620, 720)));
            layout.Save();
            layout = LayoutFile.Load(settings);
            Assert.Equal(new Point(-300, 80), layout.WindowPlace);

            // Opened elsewhere, its monitor being gone, and left alone: the place waits for the monitor.
            Assert.False(Shell.KeepPlace(layout, opened, opened));
            Assert.Equal(new Point(-300, 80), layout.WindowPlace);

            // The size going leaves the place, and a file with one of the two names none.
            layout.WindowSize = new Size(900, 700);
            layout.WindowSize = null;
            Assert.Equal(new Point(-300, 80), layout.WindowPlace);
            ((JObject)layout.Root["window"]).Remove("top");
            Assert.Null(layout.WindowPlace);
            layout.WindowPlace = null;
            Assert.Null(layout.Root["window"]);
        }

        /// <summary>The window as Streamer.bot shows it, on a thread of its own, with one page to reach it by.</summary>
        private sealed class Open : NoHooks, IDisposable
        {
            private readonly string _settings;
            private readonly Thread _runner;
            private readonly ManualResetEventSlim _built = new ManualResetEventSlim();
            private volatile FrameworkElement _probe;

            public Open(string settings, string widths)
            {
                _settings = settings;
                var schema = UIFramework.Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""g1"", ""default"": ""x"", ""page"": ""general"" } ],
                    ""window"": { ""title"": ""Demo"", ""width"": 640, ""height"": 600, " + widths + @"
                      ""pages"": [ { ""id"": ""general"", ""title"": ""General"" }, { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }");
                var spec = Entry.SpecFor(schema, settings);
                _runner = new Thread(() => { try { Entry.Show(spec, schema, new QuietLog(), this); } catch (Exception) { } }) { IsBackground = true };
                _runner.Start();
                if (!_built.Wait(15000))
                    throw new TimeoutException("The window was not built.");
                _probe.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            }

            public override FrameworkElement BuildPage(string pageId, PageContext context)
            {
                _probe = new TextBlock();
                _built.Set();
                return _probe;
            }

            private Window Window
            {
                get
                {
                    DependencyObject node = _probe;
                    while (node != null && !(node is Window))
                        node = LogicalTreeHelper.GetParent(node) ?? VisualTreeHelper.GetParent(node);
                    return (Window)node;
                }
            }

            public Rect Set(Action<Window> change)
            {
                _probe.Dispatcher.Invoke(() => change(Window));
                _probe.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                return _probe.Dispatcher.Invoke(() => new Rect(Window.Left, Window.Top, Window.ActualWidth, Window.ActualHeight));
            }

            public T Ask<T>(Func<Window, T> ask) => _probe.Dispatcher.Invoke(() => ask(Window));

            public void Dispose()
            {
                Shell.Close(_settings);
                _runner.Join(15000);
                Text.Use(Conventions.Default.Lang);
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);

        private static bool CanMaximize(Window window) =>
            (GetWindowLong(new System.Windows.Interop.WindowInteropHelper(window).Handle, -16) & 0x10000) != 0;

        [Fact]
        public void A_window_moved_and_closed_opens_there_again()
        {
            string settings = Settings();
            using (var w = new Open(settings, ""))
            {
                Assert.True(w.Ask(CanMaximize));
                w.Set(_ => { });
            }
            // Left where it opened: nothing is written about it.
            Assert.Null(LayoutFile.Load(settings).WindowPlace);
            Rect moved;
            using (var w = new Open(settings, ""))
                moved = w.Set(x => { x.Left = 31; x.Top = 17; x.Width = 700; });
            Assert.Equal(new Point(31, 17), LayoutFile.Load(settings).WindowPlace);
            using (var w = new Open(settings, ""))
            {
                Rect again = w.Set(_ => { });
                Assert.Equal(moved.X, again.X, 0);
                Assert.Equal(moved.Y, again.Y, 0);
                Assert.Equal(700, again.Width, 0);
            }
            // No monitor reaches that far: it opens on the screen, and the file keeps the place.
            var layout = LayoutFile.Load(settings);
            layout.WindowPlace = new Point(90000, 90000);
            layout.Save();
            using (var w = new Open(settings, ""))
            {
                Rect back = w.Set(_ => { });
                Assert.Contains(WindowPlace.Monitors(), m => m.IntersectsWith(back));
            }
            Assert.Equal(new Point(90000, 90000), LayoutFile.Load(settings).WindowPlace);
        }

        [Fact]
        public void The_window_keeps_to_its_widths()
        {
            using (var w = new Open(Settings(), @"""minWidth"": 610, ""maxWidth"": 680, "))
            {
                Assert.Equal(610, w.Set(x => x.Width = 300).Width, 0);
                Assert.Equal(680, w.Set(x => x.Width = 1000).Width, 0);
                Assert.False(w.Ask(CanMaximize));
            }
            using (var w = new Open(Settings(), @"""fixedWidth"": 650, "))
            {
                Rect at = w.Set(x => { x.Width = 900; x.Height = 640; });
                Assert.Equal(650, at.Width, 0);
                Assert.Equal(640, at.Height, 0);
                Assert.Equal(650, w.Set(x => x.Width = 500).Width, 0);
            }
            // Less than the footer's buttons need: they decide.
            using (var w = new Open(Settings(), @"""fixedWidth"": 200, "))
            {
                double needed = w.Set(_ => { }).Width;
                Assert.True(needed > 200, "the buttons are cut at " + needed);
                Assert.Equal(needed, w.Set(x => x.Width = 900).Width, 0);
            }
        }

        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""g1"", ""default"": ""x"", ""page"": ""general"" } ],
            ""window"": { ""title"": ""Demo"", ""width"": 640, ""height"": 600, ""pages"": [ { ""id"": ""general"", ""title"": ""General"" } ] } }";

        private static IEnumerable<T> All<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T found)
                    yield return found;
                foreach (T below in All<T>(child))
                    yield return below;
            }
        }

        private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

        [Fact]
        public void The_bar_shows_the_size_takes_a_typed_one_and_goes_back_to_the_declared_one() => Sta(() =>
        {
            var schema = Schema.Parse(SchemaJson);
            var spec = Entry.SpecFor(schema, Settings());
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            spec.Layout.WindowSize = new Size(700, 650);
            spec.Layout.Save();
            PageContext ctx = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            FrameworkElement bar = Customize.Bar(ctx, () => { });
            var window = new Window
            {
                Content = bar, Width = 700, Height = 650, ShowInTaskbar = false, ShowActivated = false,
                Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual
            };
            try
            {
                window.Show();
                Pump();
                TextBox Box(string name) => All<TextBox>(window).Single(b => AutomationProperties.GetName(b) == Text.T(name));
                TextBox width = Box("cust.size.width"), height = Box("cust.size.height");
                Assert.Equal("700", width.Text);
                Assert.Equal("650", height.Text);

                // The window resized by hand: the boxes follow.
                window.Width = 720;
                Pump();
                Assert.Equal("720", width.Text);

                // Typed in and Enter: the window takes it at once.
                width.Text = "760";
                height.Text = "610";
                width.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(width), 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent });
                Pump();
                Assert.Equal(760, window.Width);
                Assert.Equal(610, window.Height);

                // The arrow: the declared size, and the layout file keeps none.
                Button reset = All<Button>(window).Single(b => b.ToolTip as string == Text.T("cust.size.reset", 640, 600));
                reset.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Pump();
                Assert.Equal(640, window.Width);
                Assert.Equal(600, window.Height);
                Assert.Null(spec.Layout.WindowSize);
                Assert.Null(LayoutFile.Load(spec.SettingsPath).Root["window"]);
            }
            finally
            {
                window.Close();
            }
        });
    }
}

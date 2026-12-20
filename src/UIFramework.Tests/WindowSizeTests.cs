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
    /// <summary>3.6.0: the window opens at the size it was closed with, kept in the layout file, and the customise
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

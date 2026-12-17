using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.0.3: three colours in a row stay on one line in a window of the default width whose page scrolls.</summary>
    public class Fixes303Tests
    {
        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        /// <summary>The window as a project opens it, at the default size; a custom page hands the test the context.</summary>
        private sealed class Opened : NoHooks, IDisposable
        {
            private readonly string _settingsPath;
            private readonly Thread _runner;
            private readonly ManualResetEventSlim _built = new ManualResetEventSlim();
            private FrameworkElement _probe;
            public PageContext Context { get; private set; }

            public Opened(string schemaJson)
            {
                string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "rows-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                _settingsPath = Path.Combine(folder, "settings.json");
                var schema = Schema.Parse(schemaJson);
                var spec = Entry.SpecFor(schema, _settingsPath);
                _runner = new Thread(() => { try { Entry.Show(spec, schema, new QuietLog(), this); } catch (Exception) { } }) { IsBackground = true };
                _runner.Start();
                if (!_built.Wait(15000))
                    throw new TimeoutException("The window was not built.");
                On(() => { }, DispatcherPriority.ApplicationIdle);
            }

            public override FrameworkElement BuildPage(string pageId, PageContext context)
            {
                Context = context;
                _probe = new TextBlock { Text = "probe" };
                _built.Set();
                return _probe;
            }

            public T On<T>(Func<T> body) => _probe.Dispatcher.Invoke(body);
            public void On(Action body, DispatcherPriority priority = DispatcherPriority.Send) => _probe.Dispatcher.Invoke(body, priority);

            public void Dispose()
            {
                Shell.Close(_settingsPath);
                _runner.Join(15000);
            }
        }

        private static T Up<T>(DependencyObject node) where T : DependencyObject
        {
            while (node != null && !(node is T))
                node = VisualTreeHelper.GetParent(node);
            return (T)node;
        }

        [Fact]
        public void Three_colours_share_a_line_in_a_window_of_the_default_width_whose_page_scrolls()
        {
            // A page as SuTo's Discord page is: a switch, three colours in a row, and enough under them to scroll.
            string filler = string.Join(",", Enumerable.Range(1, 24).Select(i => @"{ ""key"": ""text" + i + @""", ""default"": """", ""page"": ""p"", ""section"": ""More"", ""label"": ""Text " + i + @""" }"));
            string schema = @"{ ""host"": ""rows"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""random"", ""default"": false, ""page"": ""p"", ""section"": ""Colour"", ""label"": ""A random colour for every post"" },
                { ""key"": ""twitch"", ""kind"": ""colour"", ""default"": ""#9146FF"", ""page"": ""p"", ""section"": ""Colour"", ""label"": ""Twitch"", ""row"": ""colours"" },
                { ""key"": ""youTube"", ""kind"": ""colour"", ""default"": ""#FF0000"", ""page"": ""p"", ""section"": ""Colour"", ""label"": ""YouTube"", ""row"": ""colours"" },
                { ""key"": ""kick"", ""kind"": ""colour"", ""default"": ""#53FC18"", ""page"": ""p"", ""section"": ""Colour"", ""label"": ""Kick"", ""row"": ""colours"" },
                " + filler + @" ],
                ""window"": { ""title"": ""Rows"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";
            using (var w = new Opened(schema))
            {
                w.On(() =>
                {
                    var boxes = new[] { "twitch", "youTube", "kick" }.Select(key => w.Context.Parts.Boxes[key]).ToArray();
                    var window = Window.GetWindow(boxes[0]);
                    Assert.Equal(new WindowSpec().Width, window.ActualWidth, 0);
                    var row = Up<FieldRow>(boxes[0]);
                    Assert.True(Up<ScrollViewer>(row).ComputedVerticalScrollBarVisibility == Visibility.Visible, "the page does not scroll");
                    Assert.Equal(1, row.LineCount);
                    double[] tops = boxes.Select(b => b.TranslatePoint(new Point(0, 0), window).Y).ToArray();
                    Assert.All(tops, top => Assert.Equal(tops[0], top, 1));

                    // The narrower box still shows every #RRGGBB whole, in its widest letters too, and a colour with
                    // an alpha as the picker writes it.
                    var text = (ScrollViewer)boxes[2].Template.FindName("PART_ContentHost", boxes[2]);
                    foreach (string colour in "0123456789ABCDEFabcdef".Select(digit => "#" + new string(digit, 6)).Concat(new[] { "#80FF0000" }))
                    {
                        boxes[2].Text = colour;
                        boxes[2].UpdateLayout();
                        Assert.True(text.ScrollableWidth < 0.5, colour + " does not fit its box");
                    }
                });
            }
        }
    }
}

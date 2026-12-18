using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The two log pages read their files on another thread: a large log held the window's thread at every
    /// open and rebuild. A read that is there in a moment is shown at once, as before; a slower one says it is
    /// reading and comes in when it is done.</summary>
    [Collection("Patient.QuickMs")]
    public class BackgroundReadsTests
    {
        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static IEnumerable<T> Find<T>(object node) where T : class
        {
            if (node is T hit) yield return hit;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Find<T>(child))
                        yield return found;
        }

        /// <summary>Runs the window thread's queue until <paramref name="done"/> holds, for up to ten seconds.</summary>
        private static void PumpUntil(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done() && watch.ElapsedMilliseconds < 10000)
            {
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
                Thread.Sleep(10);
            }
        }

        private static string Said(object page) =>
            string.Join(" | ", Find<TextBlock>(page).Where(t => t.TextAlignment == TextAlignment.Center && t.Visibility == Visibility.Visible).Select(t => t.Text));

        private sealed class SlowLog : NoHooks
        {
            public override IEnumerable<LogEntry> ReadLog()
            {
                Thread.Sleep(1500);
                return new[] { "2026-11-07 10:00:00 | alice | TWITCH | WIN | 25", "2026-11-07 10:01:00 | bob | TWITCH | LOSS | 10" }.Select(LogEntry.Parse).ToList();
            }
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        [Fact]
        public void A_slow_log_does_not_hold_the_window_and_comes_in_when_it_is_read() => Sta(() =>
        {
            var ctx = new PageContext();
            typeof(PageContext).GetProperty("Spec").SetValue(ctx, new WindowSpec());
            typeof(PageContext).GetProperty("Hooks").SetValue(ctx, new SlowLog());
            typeof(PageContext).GetProperty("Log").SetValue(ctx, new QuietLog());
            var watch = Stopwatch.StartNew();
            var page = (FrameworkElement)LogPage.Build(ctx);
            Assert.True(watch.ElapsedMilliseconds < 1000, "building the page took " + watch.ElapsedMilliseconds + " ms");
            var grid = Find<DataGrid>(page).Single();
            Assert.Empty(grid.Items);
            Assert.Equal(Text.T("log.reading"), Said(page));

            PumpUntil(() => grid.Items.Count == 2);
            Assert.Equal(2, grid.Items.Count);
            Assert.Equal("", Said(page));
        });

        [Fact]
        public void A_large_day_of_Streamer_bots_log_is_read_beside_the_window() => Sta(() =>
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "sblog-slow-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var day = new StringBuilder();
            for (int i = 0; i < 30000; i++)
                day.Append("[2026-11-07 10:00:00.000 INF] [Demo Game] line ").Append(i).Append("\r\n");
            File.WriteAllText(Path.Combine(folder, "log_20261107.log"), day.ToString());
            var schema = Schema.Parse(@"{ ""host"": ""t"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [ { ""key"": ""a"", ""default"": 1 } ],
                ""window"": { ""title"": ""T"", ""streamerBotLog"": [ ""[Demo Game"" ] } }");
            var spec = Entry.SpecFor(schema, "");
            Entry.Prepare(spec, schema);
            spec.SbLog.Folder = folder;
            int quick = Patient.QuickMs;
            try
            {
                // The window's thread does not wait at all: whatever the read takes, it comes in afterwards.
                Patient.QuickMs = 0;
                var page = StreamerBotLogPage.Build(Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), null, null));
                var grid = Find<DataGrid>(page).Single();
                Assert.Empty(grid.Items);
                Assert.Equal(Text.T("log.reading"), Said(page));

                PumpUntil(() => grid.Items.Count > 0);
                Assert.Equal(StreamerBotLog.MaxRows, grid.Items.Count);
                Assert.Equal("[Demo Game] line 29999", "[" + ((SbLogLine)grid.Items[0]).Source + "] " + ((SbLogLine)grid.Items[0]).Text);
                Assert.Equal("", Said(page));
            }
            finally
            {
                Patient.QuickMs = quick;
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        });
    }

    /// <summary>Tests that change <see cref="Patient.QuickMs"/> run alone: it is static, and a test of another class that
    /// counts on a quick answer would meet the changed value.</summary>
    [CollectionDefinition("Patient.QuickMs", DisableParallelization = true)]
    public class QuickMsCollection { }
}

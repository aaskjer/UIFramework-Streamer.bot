using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>A click on a header of a read-only table sorts numbers by their value, whatever text they come as.</summary>
    public class TableSortTests
    {
        private static string Sorted(bool down, bool decimals, params string[] cells) => string.Join(" | ", TableSort.Sorted(
            cells.Select(c => new Dictionary<string, string> { ["v"] = c }).ToList(), "v",
            down ? ListSortDirection.Descending : ListSortDirection.Ascending, decimals).Select(r => r["v"]));

        [Fact]
        public void Ranks_count_up_and_down()
        {
            string[] ranks = Enumerable.Range(1, 25).Select(n => n.ToString()).ToArray();
            Assert.Equal(string.Join(" | ", ranks), Sorted(false, false, ranks));
            Assert.Equal(string.Join(" | ", ranks.Reverse()), Sorted(true, false, ranks));
        }

        [Theory]
        [InlineData("900", "52.468", "45.494.356")]
        [InlineData("900", "52,468", "45,494,356")]
        [InlineData("900", "52 468", "45 494 356")]
        [InlineData("900", "52'468", "45'494'356")]
        [InlineData("-5.000", "-20", "1.500")]
        [InlineData("0.125", "1.5", "1.525")]
        [InlineData("2,5", "10,25", "100")]
        [InlineData("999.5", "1,234.5", "2,000,000")]
        public void Numbers_go_by_value(string low, string middle, string high)
        {
            Assert.Equal($"{low} | {middle} | {high}", Sorted(false, false, high, low, middle));
            Assert.Equal($"{high} | {middle} | {low}", Sorted(true, false, middle, low, high));
        }

        [Fact]
        public void A_double_column_has_decimals()
            => Assert.Equal("1.250 | 2 | 3.500", Sorted(false, true, "3.500", "2", "1.250"));

        [Fact]
        public void Text_goes_by_text_and_cells_without_a_value_come_last()
        {
            Assert.Equal("10 | alice | Bob", Sorted(false, false, "Bob", "10", "alice"));
            Assert.Equal("2 | 10 | -", Sorted(false, false, "-", "10", "2"));
            Assert.Equal("10 | 2 | -", Sorted(true, false, "-", "2", "10"));
        }

        private sealed class Game : NoHooks
        {
            public string Rows;
            public override string ReadTable(string key) => Rows;
        }

        private static void Sta(Action action)
        {
            Exception failed = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception ex) { failed = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failed != null)
                ExceptionDispatchInfo.Capture(failed).Throw();
        }

        private static IEnumerable<object> Walk(object node)
        {
            yield return node;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Walk(child))
                        yield return found;
        }

        private static string Shown(DataGrid grid) => string.Join(" ", grid.Items.Cast<Dictionary<string, string>>().Select(r => r["rank"]));

        private static void Click(DataGrid grid, int column) => typeof(DataGrid).GetMethod("OnSorting", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(grid, new object[] { new DataGridSortingEventArgs(grid.Columns[column]) });

        private static void WaitFor(Func<bool> there)
        {
            for (int i = 0; i < 200 && !there(); i++)
            {
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Thread.Sleep(10);
            }
            Assert.True(there(), "the rows never came");
        }

        [Fact]
        public void The_headers_sort_and_the_order_outlives_a_reload() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [
                { ""key"": ""standings"", ""default"": [], ""kind"": ""table"", ""columns"": [ ""rank|string|#"", ""platform|string|Platform"" ] } ] }");
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            try
            {
                string Rows(int count) => new JArray(Enumerable.Range(1, count).Select(n =>
                    new JObject { ["rank"] = n.ToString(), ["platform"] = n % 2 == 0 ? "Kick" : "Twitch" })).ToString();
                var game = new Game { Rows = Rows(12) };
                var parts = new WindowParts();
                var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), parts, null, game);
                var drawn = Walk(SchemaPage.Render(ctx, spec.ResolvedSettings.Single(s => s.Key == "standings"))).ToList();
                var grid = drawn.OfType<DataGrid>().Single();
                var reload = drawn.OfType<Button>().First();
                reload.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                WaitFor(() => grid.Items.Count == 12);
                Assert.Equal("1 2 3 4 5 6 7 8 9 10 11 12", Shown(grid));

                Click(grid, 0);
                Assert.Equal("1 2 3 4 5 6 7 8 9 10 11 12", Shown(grid));
                Click(grid, 0);
                Assert.Equal("12 11 10 9 8 7 6 5 4 3 2 1", Shown(grid));
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);

                game.Rows = Rows(13);
                reload.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                WaitFor(() => grid.Items.Count == 13);
                Assert.Equal("13 12 11 10 9 8 7 6 5 4 3 2 1", Shown(grid));
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);

                // Equal rows stay in the order they came in.
                Click(grid, 1);
                Assert.Equal("2 4 6 8 10 12 1 3 5 7 9 11 13", Shown(grid));
                Assert.Null(grid.Columns[0].SortDirection);
            }
            finally { Text.Use(Conventions.Default.Lang); }
        });
    }
}

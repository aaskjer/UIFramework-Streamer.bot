using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.2.0: on a line of sections side by side, a section goes above or under another in that one's column,
    /// beside a taller one, instead of only onto a line of its own.</summary>
    public class SectionColumnsTests : IDisposable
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

        /// <summary>The BsA page of the report: a tall "Announcement" and short sections to stand beside it.</summary>
        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""a1"", ""default"": """", ""page"": ""p"", ""section"": ""Announcement"" },
            { ""key"": ""a2"", ""default"": """", ""page"": ""p"", ""section"": ""Announcement"" },
            { ""key"": ""a3"", ""default"": """", ""page"": ""p"", ""section"": ""Announcement"" },
            { ""key"": ""r1"", ""default"": """", ""page"": ""p"", ""section"": ""Role Assign"" },
            { ""key"": ""t1"", ""default"": """", ""page"": ""p"", ""section"": ""Role Twitch"" },
            { ""key"": ""y1"", ""default"": """", ""page"": ""p"", ""section"": ""Role YouTube"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""Page"" }, { ""id"": ""q"", ""title"": ""Other"" } ] } }";

        private WindowSpec Window(out Schema schema, bool customizing = true)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "columns-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(SchemaJson);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        private static void Again(WindowSpec spec, Schema schema)
        {
            spec.Layout.Save();
            spec.Layout = null;
            Entry.Prepare(spec, schema);
        }

        /// <summary>The page's sections as the page draws them: a line each, "|" between columns, "/" between
        /// sections one under the other in a column.</summary>
        private static string Shape(WindowSpec spec, string pageId = "p")
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order)).Where(r => r.Title != null);
            return string.Join("\n", runs.GroupBy(r => r.Line).Select(l => string.Concat(l.Select((r, i) => (i == 0 ? "" : r.Under ? "/" : "|") + r.Title))));
        }

        /// <summary>Announcement | Role Assign / Role Twitch, Role YouTube below: the shape of the report.</summary>
        private void Report(WindowSpec spec, Schema schema)
        {
            Assert.True(Customize.PlaceSection(Context(spec), "p", "r1", "a1", false, true));
            Again(spec, schema);
            Assert.True(Customize.StackSection(Context(spec), "p", "t1", "r1", false));
            Again(spec, schema);
        }

        [Fact]
        public void A_section_goes_under_one_that_stands_beside_a_taller_one() => Sta(() =>
        {
            var spec = Window(out var schema);
            Report(spec, schema);
            Assert.Equal("Announcement|Role Assign/Role Twitch\nRole YouTube", Shape(spec));
            SectionRun twitch = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order)).First(r => r.Id == "Role Twitch");
            Assert.True(twitch.Under);
            Assert.Equal(2, twitch.Columns);
            var sections = (JObject)spec.Layout.Root["sections"]["p"];
            Assert.True((bool)sections["Role Twitch"]["under"]);
            Assert.Null(sections["Role Assign"]["under"]);
            Assert.Equal((string)sections["Announcement"]["row"], (string)sections["Role Twitch"]["row"]);

            // Above one in a column: the column's head moves down.
            Assert.True(Customize.StackSection(Context(spec), "p", "y1", "r1", true));
            Again(spec, schema);
            Assert.Equal("Announcement|Role YouTube/Role Assign/Role Twitch", Shape(spec));

            // The same drop again moves nothing.
            Assert.False(Customize.StackSection(Context(spec), "p", "y1", "r1", true));
        });

        [Fact]
        public void Beside_a_section_in_a_column_is_beside_the_whole_column() => Sta(() =>
        {
            var spec = Window(out var schema);
            Report(spec, schema);
            Assert.True(Customize.PlaceSection(Context(spec), "p", "y1", "t1", false, true));
            Again(spec, schema);
            Assert.Equal("Announcement|Role Assign/Role Twitch|Role YouTube", Shape(spec));
            Assert.True(Customize.PlaceSection(Context(spec), "p", "y1", "t1", true, true));
            Again(spec, schema);
            Assert.Equal("Announcement|Role YouTube|Role Assign/Role Twitch", Shape(spec));
        });

        [Fact]
        public void A_section_under_another_heads_the_column_once_that_one_leaves() => Sta(() =>
        {
            var spec = Window(out var schema);
            Report(spec, schema);
            Assert.True(Customize.StepSection(Context(spec), "p", "r1", 1));
            Again(spec, schema);
            Assert.Equal("Announcement|Role Twitch\nRole Assign\nRole YouTube", Shape(spec));

            // Off to another page: what is left of one column is lines of their own.
            Report(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "a1", "q"));
            Again(spec, schema);
            Assert.Equal("Role Assign\nRole Twitch\nRole YouTube", Shape(spec));
            Assert.Null(spec.Layout.Root["sections"]?["p"]);
        });

        [Fact]
        public void Under_alone_on_a_line_or_first_on_it_is_no_column() => Sta(() =>
        {
            var spec = Window(out var schema);
            // A hand edit: "under" on the first of a line, and a line whose sections are all under the first.
            spec.Layout.SetSection("p", "Announcement", "row", "r");
            spec.Layout.SetSection("p", "Announcement", "under", true);
            spec.Layout.SetSection("p", "Role Assign", "row", "r");
            spec.Layout.SetSection("p", "Role Assign", "under", true);
            Again(spec, schema);
            Assert.Equal("Announcement\nRole Assign\nRole Twitch\nRole YouTube", Shape(spec));
            Assert.All(SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order)), r => Assert.False(r.Under));
        });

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

        [Fact]
        public void The_page_draws_the_column_and_the_last_of_it_reaches_down() => Sta(() =>
        {
            var spec = Window(out var schema);
            Report(spec, schema);
            foreach (bool customizing in new[] { false, true })
            {
                spec.Customizing = customizing;
                Entry.Prepare(spec, schema);
                var settings = spec.ResolvedSettings.Where(s => s.Page == "p").ToList();
                var page = (ScrollViewer)SchemaPage.Build(Context(spec), settings, "p");
                var grid = All<Grid>((DependencyObject)page.Content).First(g => g.Children.OfType<DockPanel>().Any(d => Equals(d.Tag, SchemaPage.ColumnTag)));
                Assert.Equal(2, grid.Children.Count);
                var column = grid.Children.OfType<DockPanel>().Single();
                Assert.Equal(2, column.Children.Count);
                Assert.True(column.LastChildFill);
            }
        });

        // ---- Half width ----------------------------------------------------------------------------------------

        [Fact]
        public void Half_width_gives_a_field_half_its_line_and_two_share_one() => Sta(() =>
        {
            var spec = Window(out var schema);
            ContextMenu Menu(string key) =>
                ((Border)Customize.Wrap(Context(spec), spec.ResolvedSettings.First(s => s.Key == key), new TextBlock(), "p")).ContextMenu;
            MenuItem Half(string key) => Menu(key).Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.half"));
            Assert.False(Half("a1").IsChecked);

            Half("a1").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.True((bool)spec.Layout.Root["fields"]["a1"]["half"]);
            Assert.True(Half("a1").IsChecked);
            var fields = spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).ToList();
            List<int> lines = Customize.Lines(fields);
            // a1 alone on its line, a2 and a3 below it each on one of their own.
            Assert.Equal(3, lines.Take(3).Distinct().Count());

            Half("a2").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            fields = spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).ToList();
            lines = Customize.Lines(fields);
            Assert.Equal(lines[0], lines[1]);
            Assert.NotEqual(lines[1], lines[2]);

            // Drawn: a1 in a line of two cells with an empty one beside it once a2 is full width again.
            Half("a2").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.Null(spec.Layout.Root["fields"]["a2"]?["half"]);
            spec.Customizing = false;
            Entry.Prepare(spec, schema);
            var page = (ScrollViewer)SchemaPage.Build(Context(spec), spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
            FieldRow line = Assert.Single(All<FieldRow>((DependencyObject)page.Content));
            Assert.Equal(2, line.Children.Count);
            Assert.Contains(line.Children.OfType<TextBlock>(), t => string.IsNullOrEmpty(t.Text));
        });

        [Fact]
        public void A_field_in_a_row_has_the_rows_width_and_no_half() => Sta(() =>
        {
            var spec = Window(out var schema);
            spec.Layout.SetField("a1", "row", "pair");
            spec.Layout.SetField("a2", "row", "pair");
            spec.Layout.SetField("a1", "half", true);
            Again(spec, schema);
            Setting a1 = spec.ResolvedSettings.First(s => s.Key == "a1");
            Assert.Equal("row pair", SchemaPage.LineOf(a1, 1).Kind);
            MenuItem half = ((Border)Customize.Wrap(Context(spec), a1, new TextBlock(), "p")).ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.half"));
            Assert.False(half.IsEnabled);
            Assert.False(half.IsChecked);

            // On a line of its own ("" in the layout) it is half again.
            spec.Layout.SetField("a1", "row", "");
            Again(spec, schema);
            Assert.Equal("half", SchemaPage.LineOf(spec.ResolvedSettings.First(s => s.Key == "a1"), 1).Kind);
        });
    }
}

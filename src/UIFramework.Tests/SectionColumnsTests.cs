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

            // Off to another page: what is left stays one column of half the width.
            Report(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "a1", "q"));
            Again(spec, schema);
            Assert.Equal("Role Assign/Role Twitch\nRole YouTube", Shape(spec));
            Assert.All(new[] { "Role Assign", "Role Twitch" }, id => Assert.True(spec.Layout.SectionOf("p", id).Half));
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

            // On a line of its own ("" in the layout) it is half again, alone on that line.
            spec.Layout.SetField("a1", "row", "");
            Again(spec, schema);
            string kind = SchemaPage.LineOf(spec.ResolvedSettings.First(s => s.Key == "a1"), 1).Kind;
            Assert.Equal("half ~a1", kind);
            Assert.True(SchemaPage.IsHalf(kind));
        });

        // ---- 3.5.0: a number by itself is a real half, and halves stand one under the other -----------------------

        private static Setting Number(string key, string row = null) => new Setting { Key = key, Kind = "int", Row = row };
        private static Setting Text1(string key) => new Setting { Key = key, Kind = "string" };
        private static string[] Kinds(int columns, params Setting[] fields) => SchemaPage.LinesOf(fields, columns).Select(k => k.Kind).ToArray();

        [Fact]
        public void A_number_with_no_other_beside_it_is_half_the_width()
        {
            // Between two texts: half, not a third with two empty cells beside it.
            Assert.Equal(new[] { "single", "half", "single" }, Kinds(1, Text1("s"), Number("n"), Text1("t")));
            // In a section beside another the same, where it was half already without being one.
            Assert.Equal(new[] { "single", "half", "single" }, Kinds(2, Text1("s"), Number("n"), Text1("t")));
            // Beside two other sections a number has a line of its own anyway.
            Assert.Equal(new[] { "single", "number", "single" }, Kinds(3, Text1("s"), Number("n"), Text1("t")));
            // Numbers together stay together, and the last of four keeps the width of the three above it.
            Assert.Equal(new[] { "number", "number" }, Kinds(1, Number("a"), Number("b")));
            Assert.Equal(new[] { "number", "number", "number", "number" }, Kinds(1, Number("a"), Number("b"), Number("c"), Number("d")));
            // On a line of its own it is half there, and leaves the one before it alone; in a row it takes the row's width.
            Assert.Equal(new[] { "half", "half ~b" }, Kinds(1, Number("a"), Number("b", "~b")));
            Assert.Equal(new[] { "number", "number", "half ~c" }, Kinds(1, Number("a"), Number("b"), Number("c", "~c")));
            Assert.Equal(new[] { "row pair", "row pair" }, Kinds(1, Number("a", "pair"), new Setting { Key = "t", Kind = "string", Row = "pair" }));
            // The user's "half": false gives it the whole line.
            Assert.Equal(new[] { "single", "single" }, Kinds(1, Text1("s"), new Setting { Key = "n", Kind = "int", FullWidth = true }));
            Assert.Equal(new[] { "row ~n" }, Kinds(1, new Setting { Key = "n", Kind = "int", Row = "~n", FullWidth = true }));
            // A switch on its own is no number.
            Assert.Equal(new[] { "single", "bool" }, Kinds(1, Text1("s"), new Setting { Key = "b", Kind = "bool" }));
        }

        [Fact]
        public void Halves_put_on_lines_of_their_own_stand_one_under_the_other()
        {
            Setting Half(string key, string row = null) => new Setting { Key = key, Kind = "string", Half = true, Row = row };
            // One after the other they share a line.
            Assert.Equal(new[] { 0, 0 }, Customize.Lines(new List<Setting> { Half("a"), Half("b") }));
            // Dropped above or below another ("" in the layout), each has a line of its own.
            Assert.Equal(new[] { 0, 1, 2 }, Customize.Lines(new List<Setting> { Half("a"), Half("b", "~b"), Half("c", "~c") }));
            // A number by itself shares a line with the half before it, as a half does.
            Assert.Equal(new[] { 0, 0, 1 }, Customize.Lines(new List<Setting> { Half("a"), Number("n"), Half("c", "~c") }));
            Assert.Equal(new[] { 0, 1, 2 }, Customize.Lines(new List<Setting> { Half("a"), Number("n", "~n"), Half("c", "~c") }));
        }

        private const string NumbersJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""on"", ""default"": true, ""page"": ""p"", ""section"": ""Presence"" },
            { ""key"": ""status"", ""default"": """", ""page"": ""p"", ""section"": ""Presence"" },
            { ""key"": ""type"", ""default"": 0, ""page"": ""p"", ""section"": ""Presence"" },
            { ""key"": ""title"", ""default"": """", ""page"": ""p"", ""section"": ""Presence"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""Page"" } ] } }";

        /// <summary>3.7.1: in the customise mode a section stands in a light frame, so it shows which fields belong to
        /// it; its heading sits at the frame's top, the room above the heading outside the frame.</summary>
        [Fact]
        public void In_the_customise_mode_a_section_stands_in_a_light_frame() => Sta(() =>
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "frames-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(NumbersJson);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            var page = (ScrollViewer)SchemaPage.Build(Context(spec), spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
            Border frame = All<Border>((DependencyObject)page.Content).Single(b => b.Tag?.GetType().Name == "SectionMark");
            Assert.Equal(new Thickness(1), frame.BorderThickness);
            Assert.Equal(Theme.Line, ((SolidColorBrush)frame.BorderBrush).Color);
            Assert.True(frame.Margin.Top > 0);
            var heading = (FrameworkElement)((Panel)frame.Child).Children[0];
            Assert.Equal("Presence", System.Windows.Automation.AutomationProperties.GetName(heading));
            Assert.Equal(0, heading.Margin.Top);

            // Outside the customise mode the section has no frame.
            spec.Customizing = false;
            Entry.Prepare(spec, schema);
            page = (ScrollViewer)SchemaPage.Build(Context(spec), spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
            Assert.DoesNotContain(All<Border>((DependencyObject)page.Content), b => b.Tag?.GetType().Name == "SectionMark");
        });

        [Fact]
        public void A_number_by_itself_shows_half_width_ticked_and_takes_the_whole_line_once_unticked() => Sta(() =>
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "halves-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(NumbersJson);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            MenuItem Half(string key) =>
                ((Border)Customize.Wrap(Context(spec), spec.ResolvedSettings.First(s => s.Key == key), new TextBlock(), "p")).ContextMenu
                    .Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.half"));
            List<int> Lines() => Customize.Lines(spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).ToList());
            FieldRow Drawn()
            {
                spec.Customizing = false;
                Entry.Prepare(spec, schema);
                var page = (ScrollViewer)SchemaPage.Build(Context(spec), spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
                spec.Customizing = true;
                Entry.Prepare(spec, schema);
                return All<FieldRow>((DependencyObject)page.Content).SingleOrDefault(r => r.Children.Count == 2);
            }

            Assert.True(Half("type").IsChecked);
            Assert.False(Half("status").IsChecked);
            // Drawn as a half: two cells, the second one empty.
            Assert.Contains(Drawn().Children.OfType<TextBlock>(), t => string.IsNullOrEmpty(t.Text));

            // Unticked: the whole line, kept as "half": false.
            Half("type").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.False((bool)spec.Layout.Root["fields"]["type"]["half"]);
            Assert.False(Half("type").IsChecked);
            Assert.Null(Drawn());

            // Ticked again: half by itself, nothing left in the layout.
            Half("type").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.Null(spec.Layout.Root["fields"]?["type"]?["half"]);
            Assert.True(Half("type").IsChecked);

            // Status made half shares a line with it; dropped under it, it stands under it on a line of its own.
            Half("status").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.Equal(Lines()[1], Lines()[2]);
            var place = typeof(Customize).GetMethod("PlaceField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            place.Invoke(null, new object[] { Context(spec), "p", "status", "type", false, false });
            Again(spec, schema);
            Assert.Equal(new[] { "on", "type", "status", "title" }, spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).Select(s => s.Key));
            Assert.Equal(new[] { 0, 1, 2, 3 }, Lines());
            Assert.True(Half("status").IsChecked);
            Assert.True(Half("type").IsChecked);
        });
    }
}

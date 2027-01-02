using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>Sections the user adds in the customise mode: empty ones that stay, and take fields and whole sections.</summary>
    public class AddedSectionsTests : IDisposable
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
            { ""key"": ""h1"", ""default"": """", ""page"": ""p"" },
            { ""key"": ""a1"", ""default"": """", ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""a2"", ""default"": """", ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""b1"", ""default"": """", ""page"": ""p"", ""section"": ""B"" }, { ""key"": ""c1"", ""default"": """", ""page"": ""p"", ""section"": ""C"" },
            { ""key"": ""x1"", ""default"": """", ""page"": ""t"", ""tab"": ""x"", ""section"": ""X"" }, { ""key"": ""y1"", ""default"": """", ""page"": ""t"", ""tab"": ""y"", ""section"": ""Y"" },
            { ""key"": ""q1"", ""default"": """", ""page"": ""q"", ""section"": ""A"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""q"", ""title"": ""Q"" },
              { ""id"": ""t"", ""title"": ""T"", ""tabs"": [ { ""id"": ""x"", ""title"": ""X"" }, { ""id"": ""y"", ""title"": ""Y"" } ] } ] } }";

        private WindowSpec Window(out Schema schema, string layout = null, bool customizing = true, string json = Json)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "added-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(json);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, layout);
            }
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        private static void Again(WindowSpec spec, Schema schema, bool? customizing = null)
        {
            spec.Layout.Save();
            spec.Layout = null;
            spec.Customizing = customizing ?? spec.Customizing;
            Entry.Prepare(spec, schema);
        }

        /// <summary>A page's sections with what is in them: "-[h1] ; G[]{A[a1 a2] ; B[b1]} ; C[c1]".</summary>
        private static string Shape(WindowSpec spec, string page = "p", string tab = null)
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == page && s.TabId == tab && (spec.Customizing || !s.Hidden)).OrderBy(s => s.Order));
            string Of(string holder) => string.Join(" ; ", runs.Where(r => r.In == holder).GroupBy(r => r.Line).Select(l => string.Join(" | ", l.Select(r =>
                (r.Title ?? "-") + "[" + string.Join(" ", r.Fields.Where(f => f.Key[0] != '~').Select(f => f.Key)) + "]" + (r.Added && runs.Any(o => o.In == r.Id) ? "{" + Of(r.Id) + "}" : "")))));
            return Of(null);
        }

        private static void Field(WindowSpec spec, Schema schema, string dragged, string target, bool before, bool beside, string page = "p")
        {
            typeof(Customize).GetMethod("PlaceField", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), page, dragged, target, before, beside });
            Again(spec, schema);
        }

        private static FrameworkElement Page(WindowSpec spec, string id = "p") => (FrameworkElement)spec.Pages.First(p => p.Id == id).Build(Context(spec));

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
                if (child is DependencyObject next)
                    foreach (T found in In<T>(next))
                        yield return found;
        }

        private void Do(WindowSpec spec, Schema schema, Func<PageContext, bool> move, string shape)
        {
            Assert.True(move(Context(spec)));
            Again(spec, schema);
            Assert.Equal(shape, Shape(spec));
        }

        private const string Start = "-[h1] ; A[a1 a2] ; B[b1] ; C[c1]";

        [Fact]
        public void An_empty_section_goes_where_asked_and_stays_until_it_is_deleted() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.Equal(Start, Shape(spec));
            Do(spec, schema, c => Customize.AddSection(c, "p", null, "  Gruppe "), Start + " ; Gruppe[]");
            Do(spec, schema, c => Customize.AddSection(c, "p", null, "Oben", "b1", true), "-[h1] ; A[a1 a2] ; Oben[] ; B[b1] ; C[c1] ; Gruppe[]");
            Do(spec, schema, c => Customize.AddSection(c, "p", null, "Drin", "~p/Oben", false, true), "-[h1] ; A[a1 a2] ; Oben[]{Drin[]} ; B[b1] ; C[c1] ; Gruppe[]");
            // No two of a name on a page, none without one, and none where the framework draws the sections.
            foreach (string taken in new[] { "gruppe", "A", "Drin", " ", null })
                Assert.False(Customize.AddSection(Context(spec), "p", null, taken));
            foreach (string page in new[] { "messages", "log", "help", "about" })
                Assert.False(Customize.AddSection(Context(spec), page, null, "Neu"));
            // Nothing in any of them: the normal window has none, hidden or not.
            Again(spec, schema, false);
            Assert.Equal(Start, Shape(spec));
            Assert.DoesNotContain(In<TextBlock>(Page(spec)), t => t.Text == "Gruppe" || t.Text == "GRUPPE");
            Again(spec, schema, true);
            // Only an empty one can be deleted, and only one of the user's.
            Assert.False(Customize.DeleteSection(Context(spec), "p", "~p/Oben"));
            Assert.False(Customize.DeleteSection(Context(spec), "p", "a1"));
            Do(spec, schema, c => Customize.DeleteSection(c, "p", "~p/Drin"), "-[h1] ; A[a1 a2] ; Oben[] ; B[b1] ; C[c1] ; Gruppe[]");
            Do(spec, schema, c => Customize.DeleteSection(c, "p", "~p/Oben"), Start + " ; Gruppe[]");
            Do(spec, schema, c => Customize.DeleteSection(c, "p", "~p/Gruppe"), Start);
            Assert.Null(spec.Layout.SectionOf("p", "Gruppe"));
        });

        [Fact]
        public void It_takes_fields_and_whole_sections_and_lets_both_out_again() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.AddSection(Context(spec), "p", null, "G", "a1", true));
            Again(spec, schema);
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "b1", "~p/G"), "-[h1] ; G[]{B[b1]} ; A[a1 a2] ; C[c1]");
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "a1", "~p/G"), "-[h1] ; G[]{B[b1] ; A[a1 a2]} ; C[c1]");
            Assert.False(Customize.PutSectionInto(Context(spec), "p", "a1", "~p/G"));
            // Single fields stand above the sections in it.
            Field(spec, schema, "h1", "~p/G", false, false);
            Assert.Equal("G[h1]{B[b1] ; A[a1 a2]} ; C[c1]", Shape(spec));
            Field(spec, schema, "a2", "h1", false, false);
            Assert.Equal("G[h1 a2]{B[b1] ; A[a1]} ; C[c1]", Shape(spec));
            // The same out of the mode.
            Again(spec, schema, false);
            Assert.Equal("G[h1 a2]{B[b1] ; A[a1]} ; C[c1]", Shape(spec));
            Again(spec, schema, true);
            // In it, they are sorted as on a page.
            Do(spec, schema, c => Customize.StepSection(c, "p", "a1", -1), "G[h1 a2]{A[a1] ; B[b1]} ; C[c1]");
            Assert.False(Customize.StepSection(Context(spec), "p", "a1", -1));
            Do(spec, schema, c => Customize.SideSection(c, "p", "b1", false), "G[h1 a2]{A[a1] | B[b1]} ; C[c1]");
            // All of it goes along, by its own heading.
            Do(spec, schema, c => Customize.StepSection(c, "p", "~p/G", 1), "C[c1] ; G[h1 a2]{A[a1] | B[b1]}");
            Do(spec, schema, c => Customize.PlaceSection(c, "p", "~p/G", "c1", true, true), "G[h1 a2]{A[a1] | B[b1]} | C[c1]");
            // Two beside each other in one that is half the width: a quarter of the page each.
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order));
            Assert.Equal(4, runs.Single(r => r.Id == "A").Parts);
            Do(spec, schema, c => Customize.StepSection(c, "p", "~p/G", -1), "G[h1 a2]{A[a1] | B[b1]} ; C[c1]");
            // Out again, each where it is put.
            Do(spec, schema, c => Customize.TakeSectionOut(c, "p", "a1"), "G[h1 a2]{B[b1]} ; A[a1] ; C[c1]");
            Assert.False(Customize.TakeSectionOut(Context(spec), "p", "a1"));
            Do(spec, schema, c => Customize.PlaceSection(c, "p", "b1", "c1", false, false), "G[h1 a2] ; A[a1] ; C[c1] ; B[b1]");
            Field(spec, schema, "h1", "b1", false, false);
            Field(spec, schema, "a2", "a1", false, false);
            Assert.Equal("G[] ; A[a1 a2] ; C[c1] ; B[b1 h1]", Shape(spec));
            Do(spec, schema, c => Customize.DeleteSection(c, "p", "~p/G"), "A[a1 a2] ; C[c1] ; B[b1 h1]");
        });

        [Fact]
        public void A_section_goes_into_a_new_one_in_its_place() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.SideSection(Context(spec), "p", "b1", false));
            Again(spec, schema);
            Do(spec, schema, c => Customize.PutSectionInNew(c, "p", "b1", "G"), "-[h1] ; A[a1 a2] | G[]{B[b1]} ; C[c1]");
            // One in another, and not into what is in it.
            Do(spec, schema, c => Customize.PutSectionInNew(c, "p", "~p/G", "H"), "-[h1] ; A[a1 a2] | H[]{G[]{B[b1]}} ; C[c1]");
            Assert.False(Customize.PutSectionInto(Context(spec), "p", "~p/H", "~p/G"));
            Assert.False(Customize.PlaceSection(Context(spec), "p", "~p/H", "b1", true, false));
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "c1", "~p/G"), "-[h1] ; A[a1 a2] | H[]{G[]{B[b1] ; C[c1]}}");
            Do(spec, schema, c => Customize.SwapSections(c, "p", "a1", "c1"), "-[h1] ; C[c1] | H[]{G[]{B[b1] ; A[a1 a2]}}");
        });

        [Fact]
        public void One_that_keeps_what_is_in_it_takes_none_and_lets_none_out() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "a1", "G"));
            spec.Layout.SetSection("p", "G", "keepFields", true);
            Again(spec, schema);
            string shape = "-[h1] ; G[]{A[a1 a2]} ; B[b1] ; C[c1]";
            Assert.False(Customize.PutSectionInto(Context(spec), "p", "b1", "~p/G"));
            Assert.False(Customize.TakeSectionOut(Context(spec), "p", "a1"));
            Assert.False(Customize.MoveSectionToPage(Context(spec), "p", "a1", "q"));
            Field(spec, schema, "b1", "~p/G", false, false);
            Assert.Equal(shape, Shape(spec));
            Do(spec, schema, c => Customize.AddSection(c, "p", null, "Neu", "a1", false), "-[h1] ; G[]{A[a1 a2]} ; Neu[] ; B[b1] ; C[c1]");
        });

        [Fact]
        public void It_moves_to_another_page_with_all_that_is_in_it() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "b1", "G"));
            Again(spec, schema);
            Assert.True(Customize.PutSectionInto(Context(spec), "p", "c1", "~p/G"));
            Again(spec, schema);
            Field(spec, schema, "h1", "~p/G", false, false);
            Assert.Equal("A[a1 a2] ; G[h1]{B[b1] ; C[c1]}", Shape(spec));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "h1", "q"));
            Again(spec, schema);
            Assert.Equal("A[a1 a2]", Shape(spec));
            Assert.Equal("A[q1] ; G[h1]{B[b1] ; C[c1]}", Shape(spec, "q"));
            Assert.Null(spec.Layout.SectionOf("p", "G"));
            // To a tab, and on to the other one.
            Assert.True(Customize.MoveSectionToPage(Context(spec), "q", "h1", "t", "y"));
            Again(spec, schema);
            Assert.Equal("Y[y1] ; G[h1]{B[b1] ; C[c1]}", Shape(spec, "t", "y"));
            Assert.Equal("A[q1]", Shape(spec, "q"));
            Assert.True(Customize.AddSection(Context(spec), "t", "x", "G"));
            Again(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "t", "h1", "t", "x"));
            Again(spec, schema);
            // A heading of that name is there already, and stays another section.
            Assert.Equal("X[x1] ; G[] ; G[h1]{B[b1] ; C[c1]}", Shape(spec, "t", "x"));
            Assert.Equal("Y[y1]", Shape(spec, "t", "y"));
            // Not to a page that draws its sections itself.
            Assert.False(Customize.MoveSectionToPage(Context(spec), "t", "h1", "messages"));
        });

        [Theory]
        [InlineData(@"""G"": { ""added"": true, ""in"": ""H"", ""order"": 100 }, ""H"": { ""added"": true, ""in"": ""G"", ""order"": 200 }, ""A"": { ""in"": ""G"" }")]
        [InlineData(@"""G"": { ""added"": true, ""in"": ""G"", ""order"": 100 }, ""H"": { ""added"": true, ""in"": ""missing"", ""order"": 200 }, ""A"": { ""in"": ""G"" }")]
        public void A_file_that_puts_sections_in_circles_or_nowhere_loses_no_field(string sections) => Sta(() =>
        {
            foreach (bool customizing in new[] { true, false })
            {
                var spec = Window(out _, @"{ ""sections"": { ""p"": { " + sections + " } } }", customizing);
                string shape = Shape(spec);
                foreach (string key in new[] { "h1", "a1", "a2", "b1", "c1" })
                    Assert.Contains(key, shape);
                Assert.Contains("G[]{A[a1 a2]}", shape);
                Page(spec);
            }
        });

        [Fact]
        public void A_pinned_section_stays_and_one_in_another_goes_to_no_end_of_the_page() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "a1", "G"));
            Again(spec, schema);
            Assert.True(Customize.PutSectionInto(Context(spec), "p", "b1", "~p/G"));
            Again(spec, schema);
            Assert.False(Customize.PinSection(Context(spec), "p", "a1", "top"));
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", "here"));
            Again(spec, schema);
            Assert.False(Customize.TakeSectionOut(Context(spec), "p", "b1"));
            Assert.False(Customize.StepSection(Context(spec), "p", "a1", 1));
            Do(spec, schema, c => Customize.PinSection(c, "p", "~p/G", "bottom"), "-[h1] ; C[c1] ; G[]{A[a1 a2] ; B[b1]}");
            Assert.False(Customize.MoveSectionToPage(Context(spec), "p", "~p/G", "q"));
            Do(spec, schema, c => Customize.PinSection(c, "p", "~p/G", null), "-[h1] ; G[]{A[a1 a2] ; B[b1]} ; C[c1]");
        });

        [Fact]
        public void The_normal_window_frames_it_only_where_the_user_says_so() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "a1", "G"));
            Again(spec, schema, false);
            FrameworkElement plain = Page(spec);
            Assert.DoesNotContain(In<Border>(plain), b => (b.Tag as string) == SchemaPage.BoxTag);
            Assert.Equal(new[] { "G", "A", "B" }, In<TextBlock>(plain).Select(t => t.Text).Where(t => t == "G" || t == "A" || t == "B"));
            spec.Layout.SetSection("p", "G", "frame", true);
            Again(spec, schema, false);
            Border box = In<Border>(Page(spec)).Single(b => (b.Tag as string) == SchemaPage.BoxTag);
            Assert.Equal(new[] { "G", "A" }, In<TextBlock>(box).Select(t => t.Text).Where(t => t == "G" || t == "A" || t == "B"));
            // In the mode, the frame of the section does it, with A's in it.
            Again(spec, schema, true);
            FrameworkElement page = Page(spec);
            Assert.DoesNotContain(In<Border>(page), b => (b.Tag as string) == SchemaPage.BoxTag);
            Assert.DoesNotContain(In<Border>(page), b => (b.Tag as string) == "~p/G");
            // With all its fields hidden nothing is left of it.
            foreach (string key in new[] { "a1", "a2" })
                spec.Layout.SetField(key, "hidden", true);
            Again(spec, schema, false);
            Assert.Equal("-[h1] ; B[b1] ; C[c1]", Shape(spec));
        });

        [Fact]
        public void The_menu_of_its_heading_turns_the_frame_on_and_off() => Sta(() =>
        {
            var spec = Window(out var schema);
            List<MenuItem> Entries() => In<FrameworkElement>(Page(spec)).Where(e => e.ContextMenu != null)
                .SelectMany(e => e.ContextMenu.Items.OfType<MenuItem>()).Where(i => (i.Header as string) == Text.T("cust.frame")).ToList();
            // A section the extension declares has none to turn on.
            Assert.Empty(Entries());
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "a1", "G"));
            Again(spec, schema);
            foreach (bool on in new[] { true, false })
            {
                MenuItem entry = Assert.Single(Entries());
                Assert.Equal(!on, entry.IsChecked);
                entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, entry));
                Assert.Equal(on, spec.Layout.SectionOf("p", "G").Frame);
                Again(spec, schema);
            }
            // Turned off, the file says nothing about it.
            Assert.DoesNotContain("frame", File.ReadAllText(spec.Layout.Path));
        });

        [Fact]
        public void It_takes_no_room_while_conditions_hide_all_that_is_in_it() => Sta(() =>
        {
            const string json = @"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""on"", ""default"": false, ""page"": ""p"" },
                { ""key"": ""s1"", ""default"": """", ""page"": ""p"", ""section"": ""S"", ""showWhen"": ""on"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";
            double Height(string sections)
            {
                var spec = Window(out _, @"{ ""sections"": { ""p"": {" + sections + "} } }", false, json);
                PageContext ctx = Context(spec);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                foreach (Action wire in ctx.AfterBuild.ToList())
                    wire();
                var content = (FrameworkElement)In<ScrollViewer>(page).First().Content;
                content.Measure(new Size(800, double.PositiveInfinity));
                Assert.Equal(Visibility.Collapsed, ctx.Parts.Elements["s1"].Visibility);
                return content.DesiredSize.Height;
            }
            double none = Height("");
            Assert.Equal(none, Height(@"""G"": { ""added"": true, ""order"": 5000 }, ""S"": { ""in"": ""G"" }"), 1);
            Assert.Equal(none, Height(@"""G"": { ""added"": true, ""order"": 5000, ""frame"": true }, ""S"": { ""in"": ""G"" }"), 1);
        });

        [Fact]
        public void Sections_the_project_puts_side_by_side_stay_so_on_another_page() => Sta(() =>
        {
            string json = Json.Replace(@"""title"": ""Demo"",", @"""title"": ""Demo"", ""sections"": [ { ""name"": ""B"", ""page"": ""p"", ""row"": ""r"" }, { ""name"": ""C"", ""page"": ""p"", ""row"": ""r"" } ],");
            var spec = Window(out var schema, @"{ ""sections"": { ""p"": { ""G"": { ""added"": true, ""order"": 3 }, ""B"": { ""in"": ""G"" }, ""C"": { ""in"": ""G"" } } } }", json: json);
            Assert.Equal("-[h1] ; A[a1 a2] ; G[]{B[b1] | C[c1]}", Shape(spec));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "~p/G", "q"));
            Again(spec, schema);
            Assert.Equal("A[q1] ; G[]{B[b1] | C[c1]}", Shape(spec, "q"));
        });

        [Fact]
        public void A_section_moved_to_a_page_goes_into_none_it_once_stood_in_there() => Sta(() =>
        {
            var spec = Window(out var schema, @"{ ""sections"": { ""q"": { ""G"": { ""added"": true, ""order"": 30 }, ""B"": { ""in"": ""G"" } } } }");
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "b1", "q"));
            Again(spec, schema);
            Assert.Equal("A[q1] ; G[] ; B[b1]", Shape(spec, "q"));
        });

        [Fact]
        public void The_frame_goes_around_fields_alone_too_and_along_to_another_page() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "a1", "G"));
            spec.Layout.SetSection("p", "G", "frame", true);
            Again(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "~p/G", "q"));
            Again(spec, schema);
            Assert.True(spec.Layout.SectionOf("q", "G").Frame);
            // The page has a section A, which took A's fields: G is empty there.
            Field(spec, schema, "q1", "~q/G", false, false, "q");
            Assert.Equal("A[a1 a2] ; G[q1]", Shape(spec, "q"));
            Again(spec, schema, false);
            Border box = In<Border>(Page(spec, "q")).Single(b => (b.Tag as string) == SchemaPage.BoxTag);
            Assert.Contains("G", In<TextBlock>(box).Select(t => t.Text));
            // One the extension declares gets none, whatever the file says.
            spec.Layout.SetSection("p", "B", "frame", true);
            Again(spec, schema, false);
            Assert.DoesNotContain(In<Border>(Page(spec)), b => (b.Tag as string) == SchemaPage.BoxTag);
        });

        [Fact]
        public void It_stays_where_it_is_when_a_field_has_no_place_of_its_own() => Sta(() =>
        {
            var spec = Window(out var schema, null, true, Json.Replace(@"{ ""key"": ""x1""", @"{ ""key"": ""c2"", ""default"": """", ""page"": ""p"", ""section"": ""C"" },
                { ""key"": ""c3"", ""default"": """", ""page"": ""p"", ""section"": ""C"" }, { ""key"": ""x1"""));
            Assert.True(Customize.AddSection(Context(spec), "p", null, "G", "a1", true));
            Again(spec, schema);
            Assert.True(Customize.AddSection(Context(spec), "p", null, "Ende", "c1", false));
            Again(spec, schema);
            Assert.True(Customize.AddSection(Context(spec), "p", null, "Leer", "c1", true));
            Again(spec, schema);
            Field(spec, schema, "a2", "~p/G", false, false);
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "b1", "~p/G"), "-[h1] ; G[a2]{B[b1]} ; A[a1] ; Leer[] ; C[c1 c2 c3] ; Ende[]");
            // As after Reset this field, or for one an update brings: first of its section, and last of it.
            foreach (string key in new[] { "c1", "c3", "c2" })
            {
                spec.Layout.SetField(key, "order", null);
                Again(spec, schema);
                Assert.Equal("-[h1] ; G[a2]{B[b1]} ; A[a1] ; Leer[] ; C[c1 c2 c3] ; Ende[]", Shape(spec));
                // One at a time: the next move writes them all.
                foreach (Setting field in spec.ResolvedSettings.Where(s => s.Page == "p" && s.Key[0] != '~'))
                    spec.Layout.SetField(field.Key, "order", field.Order);
                foreach (string id in new[] { "G", "Leer", "Ende" })
                    spec.Layout.SetSection("p", id, "order", spec.ResolvedSettings.First(s => s.Key == "~p/" + id).Order);
            }
            spec.Layout.SetField("c2", "order", null);
            Again(spec, schema, false);
            Assert.Equal("-[h1] ; G[a2]{B[b1]} ; A[a1] ; C[c1 c2 c3]", Shape(spec));
        });

        [Fact]
        public void A_page_that_gets_tabs_keeps_it_on_the_tab_of_what_is_in_it() => Sta(() =>
        {
            string tabbed = Json.Replace(@"{ ""id"": ""q"", ""title"": ""Q"" }", @"{ ""id"": ""q"", ""title"": ""Q"", ""tabs"": [ { ""id"": ""m"", ""title"": ""M"" }, { ""id"": ""n"", ""title"": ""N"" } ] }")
                .Replace(@"""page"": ""q"", ""section"": ""A"" } ]", @"""page"": ""q"", ""tab"": ""n"", ""section"": ""A"" }, { ""key"": ""q2"", ""default"": """", ""page"": ""q"", ""tab"": ""m"", ""section"": ""Z"" } ]");
            const string layout = @"{ ""sections"": { ""q"": { ""G"": { ""added"": true, ""order"": 0 }, ""H"": { ""added"": true, ""order"": 1, ""in"": ""G"" }, ""A"": { ""in"": ""H"" }, ""Leer"": { ""added"": true, ""order"": 50 } } } }";
            var spec = Window(out var schema, layout, false, tabbed);
            Assert.Equal("G[]{H[]{A[q1]}}", Shape(spec, "q", "n"));
            Assert.Equal("Z[q2]", Shape(spec, "q", "m"));
            Again(spec, schema, true);
            Assert.Equal("G[]{H[]{A[q1]}}", Shape(spec, "q", "n"));
            Assert.Equal("Z[q2] ; Leer[]", Shape(spec, "q", "m"));
            Again(spec, schema, false);
            Assert.Equal("G[]{H[]{A[q1]}}", Shape(spec, "q", "n"));
            Assert.Null(spec.Layout.Root["sections"]["q"]);
        });

        [Fact]
        public void One_that_keeps_its_fields_keeps_what_stands_deeper_in_it_too() => Sta(() =>
        {
            var spec = Window(out var schema, @"{ ""sections"": { ""p"": { ""G"": { ""added"": true, ""order"": 5000, ""keepFields"": true }, ""N"": { ""added"": true, ""order"": 5001, ""in"": ""G"" },
                ""M"": { ""added"": true, ""order"": 5002, ""in"": ""G"" }, ""B"": { ""in"": ""N"" } } } }");
            Assert.Equal("-[h1] ; A[a1 a2] ; C[c1] ; G[]{N[]{B[b1]} ; M[]}", Shape(spec));
            PageContext ctx = Context(spec);
            Assert.False(Customize.PlaceSection(ctx, "p", "b1", "c1", true, true));
            Assert.False(Customize.MoveSectionToPage(ctx, "p", "b1", "q"));
            Assert.False(Customize.PutSectionInto(ctx, "p", "c1", "~p/N"));
            string was = Shape(spec);
            Field(spec, schema, "b1", "c1", false, false);
            Field(spec, schema, "a1", "b1", false, false);
            typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == "b1"), "q", null });
            Again(spec, schema);
            Assert.Equal(was, Shape(spec));
            // Within it, both move.
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "b1", "~p/M"), "-[h1] ; A[a1 a2] ; C[c1] ; G[]{N[] ; M[]{B[b1]}}");
            Field(spec, schema, "b1", "~p/N", false, false);
            Assert.Equal("-[h1] ; A[a1 a2] ; C[c1] ; G[]{N[b1] ; M[]}", Shape(spec));
            // A new one goes below the outermost that keeps what is in it.
            Do(spec, schema, c => Customize.AddSection(c, "p", null, "Neu", "~p/N", false, true), "-[h1] ; A[a1 a2] ; C[c1] ; G[]{N[b1] ; M[]} ; Neu[]");
        });

        [Fact]
        public void A_new_section_for_a_field_is_of_the_same_kind() => Sta(() =>
        {
            var spec = Window(out var schema);
            Do(spec, schema, c => Customize.PutInSection(c, "p", "a2", "Mine"), "-[h1] ; A[a1] ; Mine[a2] ; B[b1] ; C[c1]");
            Assert.True(spec.Layout.SectionOf("p", "Mine").Added);
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "c1", "~p/Mine"), "-[h1] ; A[a1] ; Mine[a2]{C[c1]} ; B[b1]");
            // Its field gone to another page, it stays, and one of its name begins there.
            typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == "a2"), "q", null });
            Again(spec, schema);
            Assert.Equal("-[h1] ; A[a1] ; Mine[]{C[c1]} ; B[b1]", Shape(spec));
            Assert.Equal("A[q1] ; Mine[a2]", Shape(spec, "q"));
            Assert.True(spec.Layout.SectionOf("q", "Mine").Added);
            // One the extension declares comes back as it declares it.
            Assert.True(Customize.PutInSection(Context(spec), "q", "a2", "B"));
            Again(spec, schema);
            Assert.Equal("A[q1] ; Mine[] ; B[a2]", Shape(spec, "q"));
            Assert.Null(spec.Layout.SectionOf("q", "B"));
        });

        [Fact]
        public void The_menus_name_the_sections_in_the_order_of_the_page() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PutSectionInNew(Context(spec), "p", "b1", "G"));
            Again(spec, schema);
            FrameworkElement page = Page(spec);
            string[] Entries(ItemsControl of, string header) =>
                of.Items.OfType<MenuItem>().Single(m => (string)m.Header == Text.T(header)).Items.OfType<MenuItem>().Select(m => (string)m.Header).ToArray();
            ContextMenu field = In<Border>(page).Single(b => (b.Tag as string) == "a1").ContextMenu;
            Assert.Equal(new[] { "G", "B", "C", Text.T("cust.newSection") }, Entries(field, "cust.moveToSection"));
            Assert.Equal(new[] { "B", "C" }, Entries(field, "cust.swap").Where(e => e == "B" || e == "C"));
            // A heading has the empty section, too: a page's free spots have no keyboard.
            var heading = In<Border>(page).Where(b => b.Focusable && b.ContextMenu != null).Select(b => b.ContextMenu)
                .First(m => m.Items.OfType<MenuItem>().Any(i => (string)i.Header == Text.T("cust.keepFields")));
            Assert.Equal(new[] { "G", "B", "C" }, Entries(heading, "cust.swap"));
            var names = heading.Items.OfType<MenuItem>().Select(i => (string)i.Header).ToList();
            Assert.Equal(names.IndexOf(Text.T("cust.moveToSection")) + 1, names.IndexOf(Text.T("cust.newEmptySection")));
        });

        [Fact]
        public void A_right_click_on_a_free_spot_offers_an_empty_section() => Sta(() =>
        {
            var spec = Window(out _);
            ScrollViewer scroll = In<ScrollViewer>(Page(spec)).First();
            Assert.Equal(Text.T("cust.newEmptySection"), ((MenuItem)Assert.Single(scroll.ContextMenu.Items)).Header);
            // Its own place takes drops and says it is empty.
            Assert.True(Customize.AddSection(Context(spec), "p", null, "G"));
            Again(spec, Schema.Parse(Json));
            Border place = In<Border>(Page(spec)).Single(b => (b.Tag as string) == "~p/G");
            Assert.True(place.AllowDrop);
            Assert.Contains(In<TextBlock>(place), t => t.Text == Text.T("cust.emptyAdded"));
        });

        [Fact]
        public void The_arrow_keys_take_a_field_into_it_and_out_again() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.AddSection(Context(spec), "p", null, "G", "a1", true));
            Again(spec, schema);
            void Menu(string field, string entry)
            {
                Border box = In<Border>(Page(spec)).Single(b => (b.Tag as string) == field);
                MenuItem item = box.ContextMenu.Items.OfType<MenuItem>().Single(m => (m.Header as string) == Text.T(entry));
                Assert.True(item.IsEnabled);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Again(spec, schema);
            }
            Menu("a1", "cust.moveUp");
            Assert.Equal("-[h1] ; G[a1] ; A[a2] ; B[b1] ; C[c1]", Shape(spec));
            Menu("a1", "cust.moveUp");
            Assert.Equal("-[h1 a1] ; G[] ; A[a2] ; B[b1] ; C[c1]", Shape(spec));
            Menu("a1", "cust.moveDown");
            Assert.Equal("-[h1] ; G[a1] ; A[a2] ; B[b1] ; C[c1]", Shape(spec));
            Menu("a1", "cust.moveDown");
            Assert.Equal("-[h1] ; G[] ; A[a1 a2] ; B[b1] ; C[c1]", Shape(spec));
        });
    }
}

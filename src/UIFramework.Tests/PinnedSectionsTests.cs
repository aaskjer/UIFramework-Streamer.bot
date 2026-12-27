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
    /// <summary>3.8.5: sections pinned to the top or the bottom of their page or where they are, and what a check of
    /// every move in the customise mode turned up.</summary>
    public class PinnedSectionsTests : IDisposable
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

        private static string Json(string sections = "") => @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""h1"", ""default"": """", ""page"": ""p"" }, { ""key"": ""h2"", ""default"": """", ""page"": ""p"" },
            { ""key"": ""a1"", ""default"": """", ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""a2"", ""default"": """", ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""b1"", ""default"": """", ""page"": ""p"", ""section"": ""B"" }, { ""key"": ""b2"", ""default"": """", ""page"": ""p"" },
            { ""key"": ""c1"", ""default"": """", ""page"": ""p"", ""section"": ""C"" }, { ""key"": ""d1"", ""default"": """", ""page"": ""p"", ""section"": ""D"" },
            { ""key"": ""x1"", ""default"": """", ""page"": ""t"", ""tab"": ""x"", ""section"": ""X"" }, { ""key"": ""x2"", ""default"": """", ""page"": ""t"", ""tab"": ""x"", ""section"": ""X2"" },
            { ""key"": ""y1"", ""default"": """", ""page"": ""t"", ""tab"": ""y"", ""section"": ""X"" }, { ""key"": ""q1"", ""default"": """", ""page"": ""q"", ""section"": ""Q"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""q"", ""title"": ""Q"" },
              { ""id"": ""t"", ""title"": ""T"", ""tabs"": [ { ""id"": ""x"", ""title"": ""X"" }, { ""id"": ""y"", ""title"": ""Y"" } ] } ], ""sections"": [ " + sections + " ] } }";

        private WindowSpec Window(out Schema schema, string sections = "", bool customizing = true)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "pins-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(Json(sections));
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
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

        /// <summary>The lines of a page's sections with their fields: "A[a1 a2] | B[b1]", "-" for the fields before the
        /// first heading, a section without fields as "A[]".</summary>
        private static string Shape(WindowSpec spec, string page = "p", string tab = null)
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == page && s.TabId == tab && (spec.Customizing || !s.Hidden)).OrderBy(s => s.Order));
            return string.Join(" ; ", runs.GroupBy(r => r.Line).Select(l => string.Join(" | ", l.Select(r => (r.Title ?? "-") + "[" + string.Join(" ", r.Fields.Where(f => f.Key[0] != '~').Select(f => f.Key)) + "]"))));
        }

        private static void Field(WindowSpec spec, Schema schema, string page, string dragged, string target, bool before, bool beside)
        {
            typeof(Customize).GetMethod("PlaceField", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), page, dragged, target, before, beside });
            Again(spec, schema);
        }

        private static FrameworkElement Page(WindowSpec spec, PageContext ctx, string id = "p") => (FrameworkElement)spec.Pages.First(p => p.Id == id).Build(ctx);

        private static List<Setting> On(string method, WindowSpec spec, string page) =>
            (List<Setting>)typeof(Customize).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { spec, page });

        private const string Start = "-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; C[c1] ; D[d1]";

        [Fact]
        public void A_section_pinned_to_an_end_stays_there_whatever_else_moves() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.Equal(Start, Shape(spec));
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", "bottom"));
            Again(spec, schema);
            // b2 names no section and is in B all the same: it goes along.
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; C[c1] ; D[d1] ; B[b1 b2]", Shape(spec));
            Assert.True(Customize.PinSection(Context(spec), "p", "d1", "top"));
            Again(spec, schema);
            // The fields without a heading do not fall into the section that stands above them now.
            Assert.Equal("D[d1] ; -[h1 h2] ; A[a1 a2] ; C[c1] ; B[b1 b2]", Shape(spec));

            // Not below the last nor above the first: the pinned ones keep their ends. Above the last there is room.
            Assert.False(Customize.PlaceSection(Context(spec), "p", "a1", "b1", false, false));
            Assert.True(Customize.PlaceSection(Context(spec), "p", "a1", "b1", true, false));
            Again(spec, schema);
            Assert.Equal("D[d1] ; -[h1 h2] ; C[c1] ; A[a1 a2] ; B[b1 b2]", Shape(spec));
            Assert.False(Customize.PlaceSection(Context(spec), "p", "a1", "d1", true, false));
            Again(spec, schema);
            Assert.StartsWith("D[d1] ; ", Shape(spec));
            Assert.EndsWith(" ; B[b1 b2]", Shape(spec));
            // It moves in no way itself, and nothing goes beside it.
            foreach (string pinned in new[] { "b1", "d1" })
            {
                Assert.False(Customize.StepSection(Context(spec), "p", pinned, -1));
                Assert.False(Customize.StepSection(Context(spec), "p", pinned, 1));
                Assert.False(Customize.SideSection(Context(spec), "p", pinned, false));
                Assert.False(Customize.PlaceSection(Context(spec), "p", pinned, "c1", true, false));
                Assert.False(Customize.PlaceSection(Context(spec), "p", "c1", pinned, true, true));
                Assert.False(Customize.MoveSectionToPage(Context(spec), "p", pinned, "q"));
            }

            // Let go of, they go back to where they were declared or sorted.
            spec.Layout.ResetLayout();
            Again(spec, schema);
            Assert.Equal(Start, Shape(spec));
        });

        [Fact]
        public void A_section_pinned_where_it_is_keeps_its_line() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", "here"));
            Again(spec, schema);
            Assert.Equal(Start, Shape(spec));
            // One line up goes past it, and the two others change places.
            Assert.True(Customize.StepSection(Context(spec), "p", "c1", -1));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; C[c1] ; B[b1 b2] ; A[a1 a2] ; D[d1]", Shape(spec));
            // A section above it leaves the page: the next one closes the gap.
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "c1", "q"));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; D[d1]", Shape(spec));
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", null));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; D[d1]", Shape(spec));
            Assert.Null(spec.Layout.SectionOf("p", "B")?.Pin);
            Assert.True(Customize.StepSection(Context(spec), "p", "b1", -1));
        });

        [Theory]
        [InlineData("here", "-[h1 h2] ; A[a1 a2] ; B[] ; C[c1 b1 b2] ; D[d1]")]
        [InlineData("top", "B[] ; -[h1 h2] ; A[a1 a2] ; C[c1 b1 b2] ; D[d1]")]
        [InlineData("bottom", "-[h1 h2] ; A[a1 a2] ; C[c1 b1 b2] ; D[d1] ; B[]")]
        public void A_pinned_section_stays_without_fields(string pin, string empty) => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", pin));
            Again(spec, schema);
            Field(spec, schema, "p", "b2", "c1", false, false);
            Field(spec, schema, "p", "b1", "c1", false, false);
            Assert.Equal(empty, Shape(spec));
            Again(spec, schema, false);
            Assert.Equal(empty, Shape(spec));
            var parts = new WindowParts();
            var ctx = Entry.ContextFor(spec, new JObject(), parts, new QuietLog(), null);
            Page(spec, ctx);
            Assert.True(parts.Elements.ContainsKey("~p/B"));
            Assert.DoesNotContain(LayoutDefault.Of(spec, null)["fields"].Children().OfType<JProperty>(), f => f.Name.StartsWith("~"));

            // Others move around it, and a field dropped on it goes back in.
            Again(spec, schema, true);
            Page(spec, Context(spec));
            Customize.StepSection(Context(spec), "p", "d1", -1);
            Again(spec, schema);
            Assert.Equal(empty.Split(new[] { " ; " }, StringSplitOptions.None).ToList().IndexOf("B[]"), Shape(spec).Split(new[] { " ; " }, StringSplitOptions.None).ToList().IndexOf("B[]"));
            Field(spec, schema, "p", "b1", "~p/B", true, true);
            Assert.Contains("B[b1]", Shape(spec));
            Assert.Null(spec.Layout.SectionOf("p", "B").Order);

            // Emptied again and let go of, it goes.
            Field(spec, schema, "p", "b1", "a1", false, false);
            Assert.Contains("B[]", Shape(spec));
            Assert.True(Customize.PinSection(Context(spec), "p", "~p/B", null));
            Again(spec, schema);
            Assert.DoesNotContain("B[", Shape(spec));
        });

        /// <summary>Where a section of the page p stands: line, column, how many columns that line has.</summary>
        private static string Spot(WindowSpec spec, string section)
        {
            SectionRun run = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "p" && (spec.Customizing || !s.Hidden)).OrderBy(s => s.Order)).Single(r => r.Id == section);
            return run.Line + " " + run.Column + "/" + run.Columns;
        }

        [Fact]
        public void Only_the_section_clicked_is_pinned_and_it_keeps_its_column_and_width() => Sta(() =>
        {
            var spec = Window(out var schema);
            // A | B over C, as a tall section with two beside it.
            Customize.PlaceSection(Context(spec), "p", "b1", "a1", false, true);
            Again(spec, schema);
            Customize.StackSection(Context(spec), "p", "c1", "b1", false);
            Again(spec, schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", "here"));
            Again(spec, schema);
            string line = "-[h1 h2] ; A[a1 a2] | B[b1 b2] | C[c1] ; D[d1]";
            Assert.Equal(line, Shape(spec));
            Assert.Equal("B", string.Join(" ", spec.ResolvedSettings.Where(s => s.SectionPin != null).Select(s => s.SectionId).Distinct()));
            Assert.Equal("1 1/2", Spot(spec, "B"));

            // Its neighbours may go, and leave their place empty.
            Assert.False(Customize.StackSection(Context(spec), "p", "b1", "a1", true));
            Assert.True(Customize.StepSection(Context(spec), "p", "a1", 1));
            Again(spec, schema);
            Assert.Equal("1 1/2", Spot(spec, "B"));
            Assert.True(Customize.StepSection(Context(spec), "p", "c1", 1));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; B[b1 b2] ; C[c1] ; A[a1 a2] ; D[d1]", Shape(spec));
            Assert.Equal("1 1/2", Spot(spec, "B"));
            Again(spec, schema, false);
            Assert.Equal("1 1/2", Spot(spec, "B"));
            var grid = Assert.IsType<Grid>(((StackPanel)((ScrollViewer)Page(spec, Context(spec))).Content).Children.OfType<Grid>().Last());
            Assert.Equal(2, grid.Children.Count);
            Again(spec, schema, true);

            // The empty column takes one section, whichever side it is dropped on; a second finds no room.
            Assert.True(Customize.PlaceSection(Context(spec), "p", "d1", "b1", false, true));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; D[d1] | B[b1 b2] ; C[c1] ; A[a1 a2]", Shape(spec));
            Assert.Equal("1 1/2", Spot(spec, "B"));
            Assert.False(Customize.PlaceSection(Context(spec), "p", "c1", "b1", false, true));
            Assert.False(Customize.SideSection(Context(spec), "p", "c1", false));
            // Under it there is room, not above it.
            Assert.True(Customize.StackSection(Context(spec), "p", "c1", "b1", false));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; D[d1] | B[b1 b2] | C[c1] ; A[a1 a2]", Shape(spec));
            // Dropped above it, a section goes beside it.
            Assert.True(Customize.StackSection(Context(spec), "p", "a1", "b1", true));
            Again(spec, schema);
            Assert.Equal("1 1/2", Spot(spec, "B"));
            Assert.Equal("A/D | B/C", Line(spec, "B"));
            Assert.True(Customize.StepSection(Context(spec), "p", "a1", 1));
            Again(spec, schema);

            // Let go of alone, it keeps its width until told otherwise.
            Customize.StepSection(Context(spec), "p", "c1", 1);
            Again(spec, schema);
            Customize.StepSection(Context(spec), "p", "d1", 1);
            Again(spec, schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "b1", null));
            Again(spec, schema);
            Assert.Equal("1 1/2", Spot(spec, "B"));
            Assert.Null(spec.Layout.SectionOf("p", "B").Columns);
            Assert.True(Customize.HalveSection(Context(spec), "p", "b1", false));
            Again(spec, schema);
            Assert.EndsWith(" 0/1", Spot(spec, "B"));
        });

        [Fact]
        public void A_pinned_section_keeps_its_width_when_the_one_beside_it_is_empty_or_hidden() => Sta(() =>
        {
            foreach (string pin in new[] { "here", "top", "bottom" })
            {
                var spec = Window(out var schema);
                Customize.SideSection(Context(spec), "p", "d1", false);
                Again(spec, schema);
                Customize.PinSection(Context(spec), "p", "d1", pin);
                Again(spec, schema);
                Assert.EndsWith(" 1/2", Spot(spec, "D"));
                spec.Layout.SetField("c1", "hidden", true);
                Again(spec, schema, false);
                Assert.DoesNotContain("C[", Shape(spec));
                Assert.EndsWith(" 1/2", Spot(spec, "D"));
                spec.Layout.SetField("c1", "hidden", null);
                Again(spec, schema, true);
                // Its only field goes to another section, or to another page.
                if (pin == "here")
                    Field(spec, schema, "p", "c1", "a1", false, false);
                else
                {
                    typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static)
                        .Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == "c1"), "q", null });
                    Again(spec, schema);
                }
                Assert.DoesNotContain("C[", Shape(spec));
                Assert.EndsWith(" 1/2", Spot(spec, "D"));
                // The pinned one without a field stays as well.
                Field(spec, schema, "p", "d1", "a1", false, false);
                Assert.Contains("D[]", Shape(spec));
                Assert.EndsWith(" 1/2", Spot(spec, "D"));
            }
        });

        /// <summary>The columns of the line a section is on, from the left: "A / B | C", "." for an empty one.</summary>
        private static string Line(WindowSpec spec, string section)
        {
            SectionRun run = SchemaPage.Runs(On("FieldsOn", spec, "p")).First(r => r.Id == section);
            return string.Join(" | ", Enumerable.Range(0, run.Columns).Select(c => string.Join("/", run.Shared.Where(r => r.Column == c).Select(r => r.Title)) is var s && s != "" ? s : "."));
        }

        /// <summary>Drops a section as the page does: above or below another, so far across the page.</summary>
        private static bool Drop(WindowSpec spec, Schema schema, string dragged, string onto, bool above, double across)
        {
            object lines = typeof(Customize).GetMethod("StackedLines", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), "p", dragged, onto, above, across });
            bool moved = (bool)typeof(Customize).GetMethod("WriteSettled", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new[] { Context(spec), "p", lines });
            Again(spec, schema);
            return moved;
        }

        [Fact]
        public void A_section_dropped_where_a_pinned_line_stands_goes_beside_the_pinned_one() => Sta(() =>
        {
            foreach (string pin in new[] { "here", "top" })
            {
                // A | B with A pinned; C and D below.
                WindowSpec Set(out Schema schema)
                {
                    var spec = Window(out schema);
                    Customize.PlaceSection(Context(spec), "p", "b1", "a1", false, true);
                    Again(spec, schema);
                    Customize.PinSection(Context(spec), "p", "a1", pin);
                    Again(spec, schema);
                    return spec;
                }
                string line = pin == "here" ? "1 0/2" : "0 0/2";

                // Above the pinned one: on top of the column beside it. The pinned one keeps line, column and width.
                var spec = Set(out var schema);
                Assert.True(Drop(spec, schema, "c1", "a1", true, 0.2));
                Assert.Equal("A | C/B", Line(spec, "A"));
                Assert.Equal(line, Spot(spec, "A"));
                // The one that stands there already stays: it does not go below the pinned one's line.
                Assert.False(Drop(spec, schema, "c1", "a1", true, 0.2));
                Assert.Equal("A | C/B", Line(spec, "A"));

                // On its right edge, with that column taken; its left has none.
                spec = Set(out schema);
                Assert.False(Customize.PlaceSection(Context(spec), "p", "c1", "a1", true, true));
                Assert.True(Customize.PlaceSection(Context(spec), "p", "c1", "a1", false, true));
                Again(spec, schema);
                Assert.Equal("A | C/B", Line(spec, "A"));
                Assert.Equal(line, Spot(spec, "A"));
                // Under it in its column.
                Assert.True(Drop(spec, schema, "d1", "a1", false, 0.2));
                Assert.Equal("A/D | C/B", Line(spec, "A"));
                Assert.Equal(line, Spot(spec, "A"));
            }
        });

        [Fact]
        public void A_section_dropped_under_the_one_above_a_pinned_line_is_not_thrown_below_it() => Sta(() =>
        {
            // A over B | C with B pinned, D below: as Other Platforms over Picarto and Rumble.
            var spec = Window(out var schema);
            Customize.PlaceSection(Context(spec), "p", "c1", "b1", false, true);
            Again(spec, schema);
            Customize.PinSection(Context(spec), "p", "b1", "here");
            Again(spec, schema);
            string was = Shape(spec);
            foreach (double across in new[] { 0.1, 0.9 })
            {
                Assert.False(Drop(spec, schema, "c1", "a1", false, across));
                Assert.Equal(was, Shape(spec));
            }
            Assert.True(Drop(spec, schema, "d1", "a1", false, 0.1));
            Assert.Equal("B | D/C", Line(spec, "B"));
            Assert.Equal("2 0/2", Spot(spec, "B"));
            // Away below and back again, into the column it left empty.
            foreach (string head in new[] { "d1", "c1" })
            {
                Assert.True(Customize.StepSection(Context(spec), "p", head, 1));
                Again(spec, schema);
            }
            Assert.Equal("B | .", Line(spec, "B"));
            Assert.True(Drop(spec, schema, "c1", "a1", false, 0.1));
            Assert.Equal("B | C", Line(spec, "B"));
            Assert.Equal("2 0/2", Spot(spec, "B"));

            // Of two columns beside it, the one it was dropped nearer to; under the fields without a heading as well.
            foreach (var (across, line) in new[] { (0.1, "B | A/C | D"), (0.5, "B | A/C | D"), (0.9, "B | C | A/D") })
            {
                spec = Window(out schema);
                foreach (var (head, onto) in new[] { ("c1", "b1"), ("d1", "c1") })
                {
                    Customize.PlaceSection(Context(spec), "p", head, onto, false, true);
                    Again(spec, schema);
                }
                Customize.StepSection(Context(spec), "p", "a1", 1);
                Again(spec, schema);
                Customize.PinSection(Context(spec), "p", "b1", "here");
                Again(spec, schema);
                Assert.Equal("-[h1 h2] ; B[b1 b2] | C[c1] | D[d1] ; A[a1 a2]", Shape(spec));
                Assert.True(Drop(spec, schema, "a1", "h1", false, across));
                Assert.Equal(line, Line(spec, "B"));
                Assert.Equal("1 0/3", Spot(spec, "B"));
            }
        });

        [Fact]
        public void Around_a_pinned_section_of_the_whole_width_it_and_its_line_stay() => Sta(() =>
        {
            var spec = Window(out var schema);
            Customize.PinSection(Context(spec), "p", "b1", "here");
            Again(spec, schema);
            // Nothing can stand between A and B, and nothing beside B.
            Assert.False(Drop(spec, schema, "d1", "b1", true, 0.5));
            Assert.False(Drop(spec, schema, "d1", "a1", false, 0.5));
            Assert.False(Customize.PlaceSection(Context(spec), "p", "d1", "b1", false, true));
            Again(spec, schema);
            Assert.Equal(Start, Shape(spec));
            // From above to right below it: the next one takes the free line above.
            Assert.True(Drop(spec, schema, "a1", "b1", false, 0.5));
            Assert.Equal("-[h1 h2] ; C[c1] ; B[b1 b2] ; A[a1 a2] ; D[d1]", Shape(spec));
            Assert.True(Drop(spec, schema, "d1", "b1", false, 0.5));
            Assert.Equal("-[h1 h2] ; C[c1] ; B[b1 b2] ; D[d1] ; A[a1 a2]", Shape(spec));
        });

        [Fact]
        public void A_section_takes_half_the_width_and_keeps_it() => Sta(() =>
        {
            var spec = Window(out var schema);
            void Half(string head, bool half) { Assert.True(Customize.HalveSection(Context(spec), "p", head, half)); Again(spec, schema); }
            // Two halves on lines of their own, one under the other: neither widens nor moves up beside the other.
            Half("c1", true);
            Half("d1", true);
            Assert.False(Customize.HalveSection(Context(spec), "p", "d1", true));
            Assert.Equal(Start, Shape(spec));
            Assert.Equal("3 0/2 4 0/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            Again(spec, schema, false);
            Assert.Equal("3 0/2 4 0/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            Again(spec, schema, true);
            // Beside each other and apart again, each keeps its width, whether it went or stayed.
            Assert.True(Customize.SideSection(Context(spec), "p", "d1", false));
            Again(spec, schema);
            Assert.Equal("3 0/2 3 1/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            Assert.True(Customize.StepSection(Context(spec), "p", "c1", -1));
            Again(spec, schema);
            Assert.Equal("3 0/2 4 1/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            // The room of one on the right is on its left.
            Assert.True(Customize.StepSection(Context(spec), "p", "d1", -1));
            Again(spec, schema);
            Assert.True(Customize.SideSection(Context(spec), "p", "c1", false));
            Again(spec, schema);
            Assert.Equal("3 0/2 3 1/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            // Under a half one, in one column with it.
            Assert.True(Customize.StackSection(Context(spec), "p", "c1", "d1", false));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; D[d1] | C[c1]", Shape(spec));
            Assert.Equal("3 1/2 3 1/2", Spot(spec, "C") + " " + Spot(spec, "D"));
            // The whole width: out of the column, the other stays.
            Half("d1", false);
            Assert.Equal(Start.Replace("C[c1] ; D[d1]", "D[d1] ; C[c1]"), Shape(spec));
            Assert.Equal("4 1/2 3 0/1", Spot(spec, "C") + " " + Spot(spec, "D"));
            // The one beside it loses its last field, or goes to another page with its width.
            Assert.True(Customize.PlaceSection(Context(spec), "p", "d1", "c1", true, true));
            Again(spec, schema);
            Field(spec, schema, "p", "c1", "a1", false, false);
            Assert.EndsWith(" 0/2", Spot(spec, "D"));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "d1", "q"));
            Again(spec, schema);
            Assert.True(spec.Layout.SectionOf("q", "D").Half);
            Assert.Null(spec.Layout.SectionOf("p", "D"));
        });

        [Fact]
        public void Two_sections_of_a_line_have_pins_of_their_own() => Sta(() =>
        {
            var spec = Window(out var schema);
            Customize.SideSection(Context(spec), "p", "d1", false);
            Again(spec, schema);
            Customize.PinSection(Context(spec), "p", "c1", "here");
            Again(spec, schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "d1", "here"));
            Again(spec, schema);
            Assert.False(Customize.StepSection(Context(spec), "p", "d1", 1));
            Assert.True(Customize.PinSection(Context(spec), "p", "c1", null));
            Again(spec, schema);
            Assert.Equal("here", spec.Layout.SectionOf("p", "D").Pin);
            Assert.Equal("3 1/2", Spot(spec, "D"));
            // To an end of the page, away from one that stays.
            Assert.True(Customize.PinSection(Context(spec), "p", "c1", "top"));
            Again(spec, schema);
            Assert.Equal("C[c1] ; -[h1 h2] ; A[a1 a2] ; D[d1] ; B[b1 b2]", Shape(spec));
            Assert.Equal("3 1/2", Spot(spec, "D"));
            Assert.Equal("0 0/2", Spot(spec, "C"));
        });

        [Fact]
        public void A_project_declares_a_pin_and_the_user_lets_go_of_it() => Sta(() =>
        {
            var spec = Window(out var schema, @"{ ""name"": ""A"", ""pin"": ""bottom"" }, { ""name"": ""X"", ""page"": ""t"", ""tab"": ""x"", ""pin"": ""bottom"" }, { ""name"": ""C"", ""pin"": ""left"" }, { ""name"": ""Nowhere"", ""pin"": ""top"" }");
            Assert.Equal("-[h1 h2] ; B[b1 b2] ; C[c1] ; D[d1] ; A[a1 a2]", Shape(spec));
            Assert.Equal("X2[x2] ; X[x1]", Shape(spec, "t", "x"));
            Assert.Equal("X[y1]", Shape(spec, "t", "y"));
            Assert.Contains(spec.Problems, p => p.Contains("'C' has the pin 'left'"));
            Assert.Contains(spec.Problems, p => p.Contains("'Nowhere' is pinned"));
            Assert.Equal("bottom", (string)LayoutDefault.Of(spec, null)["sections"]["p"]["A"]["pin"]);
            Assert.True(Customize.PinSection(Context(spec), "p", "a1", null));
            Again(spec, schema);
            Assert.Equal("none", (string)spec.Layout.Root["sections"]["p"]["A"]["pin"]);
            Assert.Equal(Start, Shape(spec));
            spec.Layout.ResetSection("p", "A");
            Again(spec, schema);
            Assert.EndsWith("A[a1 a2]", Shape(spec));
            Assert.Equal("bottom", (string)new UiWindow("T").Section("Links", pin: "bottom").ToJson()["sections"][0]["pin"]);
        });

        [Theory]
        [InlineData(1400, true)]
        [InlineData(150, false)]
        public void A_section_at_the_bottom_stands_at_the_windows_edge_or_at_the_end(double height, bool room) => Sta(() =>
        {
            foreach (bool customizing in new[] { false, true })
            {
                var spec = Window(out _, @"{ ""name"": ""A"", ""pin"": ""bottom"" }", customizing);
                var ctx = Context(spec);
                var scroll = (ScrollViewer)Page(spec, ctx);
                scroll.Measure(new Size(600, height));
                scroll.Arrange(new Rect(0, 0, 600, height));
                scroll.UpdateLayout();
                var panel = (StackPanel)scroll.Content;
                double Bottom(string key) { var e = ctx.Parts.Elements[key]; return e.TranslatePoint(new Point(0, e.ActualHeight), panel).Y; }
                Assert.Equal(room, scroll.ScrollableHeight == 0);
                Assert.InRange(panel.ActualHeight - Bottom("a2"), 0, 25);
                double gap = ctx.Parts.Elements["a1"].TranslatePoint(new Point(0, 0), panel).Y - Bottom("d1");
                Assert.Equal(room, gap > 200);
            }
        });

        [Fact]
        public void The_menu_pins_and_undo_takes_it_back() => Sta(() =>
        {
            var spec = Window(out var schema);
            Border Heading()
            {
                var all = new List<DependencyObject>();
                Down(Page(spec, Context(spec)), all);
                return all.OfType<Border>().First(b => b.ContextMenu != null && System.Windows.Automation.AutomationProperties.GetName(b) == "C");
            }
            MenuItem Entry_(string key) => Heading().ContextMenu.Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T(key));
            Button Pin() { var all = new List<DependencyObject>(); Down(Heading(), all); return all.OfType<Button>().Last(); }
            Button Half() { var all = new List<DependencyObject>(); Down(Heading(), all); return all.OfType<Button>().First(); }
            CheckBox Bond() { var all = new List<DependencyObject>(); Down(Heading(), all); return all.OfType<CheckBox>().Single(); }
            void Click(FrameworkElement what, RoutedEvent click) { what.RaiseEvent(new RoutedEventArgs(click)); Entry.Prepare(spec, schema); }
            string Pinned() => spec.ResolvedSettings.First(s => s.Key == "c1").SectionPin;

            Click(Entry_("cust.pin.bottom"), MenuItem.ClickEvent);
            Assert.EndsWith("C[c1]", Shape(spec));
            Assert.True(Entry_("cust.pin.bottom").IsChecked);
            Assert.False(Entry_("cust.pin.top").IsChecked);
            Assert.Equal(Text.T("cust.pinned.bottom"), Pin().ToolTip);
            Assert.True(Customize.Undo(Context(spec)));
            Entry.Prepare(spec, schema);
            Assert.Equal(Start, Shape(spec));

            // The pin in the corner: where the section is, and off again; it lets go of one at an end too.
            Click(Pin(), Button.ClickEvent);
            Assert.Equal("here", Pinned());
            Click(Pin(), Button.ClickEvent);
            Assert.Null(Pinned());
            Click(Entry_("cust.pin.top"), MenuItem.ClickEvent);
            Assert.Equal("top", Pinned());
            Click(Pin(), Button.ClickEvent);
            Assert.Null(Pinned());

            // The box and the menu's entry are one switch.
            Assert.False(Bond().IsChecked);
            Click(Bond(), CheckBox.ClickEvent);
            Assert.True(Bond().IsChecked);
            Assert.True(Entry_("cust.keepFields").IsChecked);
            Assert.Equal(Text.T("cust.kept.tip"), Bond().ToolTip);
            Click(Entry_("cust.keepFields"), MenuItem.ClickEvent);
            Assert.False(Bond().IsChecked);

            // Half the width, left of that box; a pinned section keeps the width it has.
            Assert.Equal(Text.T("cust.half"), Half().ToolTip);
            Click(Half(), Button.ClickEvent);
            Assert.EndsWith("0/2", Spot(spec, "C"));
            Assert.True(Entry_("cust.half").IsChecked);
            Click(Pin(), Button.ClickEvent);
            Assert.False(Half().IsEnabled);
            Assert.Equal(Text.T("cust.half.held"), Half().ToolTip);
            Click(Pin(), Button.ClickEvent);
            Click(Half(), Button.ClickEvent);
            Assert.EndsWith("0/1", Spot(spec, "C"));
        });

        private static void Down(DependencyObject node, List<DependencyObject> into)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) { into.Add(child); Down(child, into); }
        }

        [Fact]
        public void A_label_takes_its_style_on_every_kind_that_has_one() => Sta(() =>
        {
            const string rest = @"""page"": ""p"", ""label"": ""My label"", ""style"": ""bold, italic underline strikethrough""";
            var kinds = new Dictionary<string, string>
            {
                ["string"] = @"""default"": """"", ["text"] = @"""default"": """"", ["bool"] = @"""default"": true", ["int"] = @"""default"": 1, ""unit"": ""min""",
                ["long"] = @"""default"": 1", ["double"] = @"""default"": 1.5", ["percent"] = @"""default"": 5", ["duration"] = @"""default"": 5", ["time"] = @"""default"": ""09:00""",
                ["colour"] = @"""default"": ""#ff0000""", ["path"] = @"""default"": """"", ["emote"] = @"""default"": """"", ["slider"] = @"""default"": 5, ""min"": 1, ""max"": 9",
                ["options"] = @"""default"": ""a"", ""options"": [ ""a"", ""b"" ]", ["multi"] = @"""default"": ""a"", ""options"": [ ""a"", ""b"" ]", ["country"] = @"""default"": """"",
                ["namelist"] = @"""default"": """"", ["grouplist"] = @"""default"": """"",
                ["action"] = @"""default"": null", ["note"] = @"""default"": ""text"""
            };
            foreach (var kind in kinds)
            {
                var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""k"", ""kind"": """ + kind.Key + @""", " + kind.Value + ", " + rest + " } ] }");
                Assert.NotNull(schema.Settings[0].ToJson()["style"]);
                var spec = Entry.SpecFor(schema, null);
                Entry.Prepare(spec, schema);
                Assert.DoesNotContain(spec.Problems, p => p.Contains("style"));
                var element = SchemaPage.Render(Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null), spec.ResolvedSettings.First(s => s.Key == "k"));
                var all = new List<DependencyObject> { element };
                Down(element, all);
                bool written = all.OfType<TextBlock>().Any(t => t.Text.StartsWith("My label") && t.FontWeight == FontWeights.Bold && t.FontStyle == FontStyles.Italic && t.TextDecorations.Count == 2)
                    || all.OfType<Button>().Any(b => b.Content as string == "My label" && b.FontWeight == FontWeights.Bold && b.FontStyle == FontStyles.Italic && b.ContentTemplate != null);
                Assert.True(written, kind.Key);
            }
        });

        [Fact]
        public void The_user_changes_a_style_and_a_project_declares_one() => Sta(() =>
        {
            var spec = Window(out var schema, @"{ ""name"": ""C"", ""style"": ""bold"" }, { ""name"": ""D"", ""style"": ""loud"" }");
            Assert.Contains(spec.Problems, p => p.Contains("the style 'loud'"));
            List<DependencyObject> All() { var all = new List<DependencyObject>(); Down(Page(spec, Context(spec)), all); return all; }
            void Pick(string named, string style)
            {
                var frame = All().OfType<Border>().First(b => b.ContextMenu != null && System.Windows.Automation.AutomationProperties.GetName(b) == named);
                var menu = frame.ContextMenu.Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T("cust.style"));
                menu.Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T("cust.style." + style)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Entry.Prepare(spec, schema);
            }
            TextBlock Written(string text) => All().OfType<TextBlock>().First(t => t.Text == text);
            Assert.Equal(FontWeights.Bold, Written("C").FontWeight);
            // Off, and on again: nothing of it is left in the file.
            Pick("C", "bold");
            Assert.NotEqual(FontWeights.Bold, Written("C").FontWeight);
            Assert.Equal("", (string)spec.Layout.Root["sections"]["p"]["C"]["style"]);
            Pick("C", "bold");
            Assert.Null(spec.Layout.Root["sections"]);
            string label = spec.ResolvedSettings.First(s => s.Key == "a1").Label;
            Pick(label, "italic");
            Pick(label, "strikethrough");
            Assert.Equal("italic strikethrough", (string)spec.Layout.Root["fields"]["a1"]["style"]);
            Assert.Equal(FontStyles.Italic, Written(label).FontStyle);
            Assert.Equal("bold", (string)LayoutDefault.Of(spec, null)["sections"]["p"]["C"]["style"]);
            Again(spec, schema, false);
            Assert.Equal(FontStyles.Italic, Written(label).FontStyle);
            Assert.Equal("bold", (string)new UiWindow("T").Section("Links", style: "bold").ToJson()["sections"][0]["style"]);
        });

        [Fact]
        public void A_field_can_go_among_those_without_a_heading() => Sta(() =>
        {
            foreach (var (before, beside, shape) in new[] { (true, false, "-[a1 h1 h2]"), (true, true, "-[a1 h1 h2]"), (false, true, "-[h1 a1 h2]"), (false, false, "-[h1 a1 h2]") })
            {
                var spec = Window(out var schema);
                Field(spec, schema, "p", "a1", "h1", before, beside);
                Assert.Equal(shape + " ; A[a2] ; B[b1 b2] ; C[c1] ; D[d1]", Shape(spec));
                spec.Layout.ResetField("a1");
                Again(spec, schema);
                Assert.Contains("A[a1 a2]", Shape(spec));
            }
        });

        [Fact]
        public void A_row_whose_fields_parted_takes_no_third_field_and_holds_nothing_back() => Sta(() =>
        {
            var spec = Window(out var schema);
            Field(spec, schema, "p", "a2", "a1", false, true);
            Field(spec, schema, "p", "a1", "a2", false, false);
            // a2 stands alone now: half the width can be had again.
            var a2 = spec.ResolvedSettings.First(s => s.Key == "a2");
            var half = ((Border)Customize.Wrap(Context(spec), a2, new TextBlock(), "p")).ContextMenu.Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T("cust.half"));
            Assert.True(half.IsEnabled);
            Field(spec, schema, "p", "h1", "a1", false, true);
            string Row(string key) => spec.ResolvedSettings.First(s => s.Key == key).Row;
            Assert.Equal(Row("a1"), Row("h1"));
            Assert.NotEqual(Row("a1"), Row("a2"));
        });

        [Fact]
        public void No_run_of_moves_shifts_a_pinned_section() => Sta(() =>
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var random = new Random(seed);
                var spec = Window(out var schema);
                if (seed % 2 == 0)
                {
                    Customize.SideSection(Context(spec), "p", "d1", false);
                    Again(spec, schema);
                }
                Customize.PinSection(Context(spec), "p", "a1", seed % 3 == 0 ? "top" : "here");
                Again(spec, schema);
                Customize.PinSection(Context(spec), "p", "d1", seed % 5 == 0 ? "here" : "bottom");
                Again(spec, schema);
                string[] Lines() => Shape(spec).Split(new[] { " ; " }, StringSplitOptions.None);
                // Where the line of a section is, from the top for A, from the bottom for D, and what stands on it.
                string At(string section, bool fromTop)
                {
                    var lines = Lines();
                    int at = Array.FindIndex(lines, l => l.Split('|').Any(s => s.Trim().StartsWith(section + "[")));
                    Assert.True(at >= 0, "seed " + seed + ": " + section + " is gone from " + Shape(spec));
                    return (fromTop ? at : lines.Length - 1 - at) + ":" + Spot(spec, section).Split(' ')[1];
                }
                bool bottom = seed % 5 != 0;
                string a = At("A", true), d = At("D", !bottom);
                for (int step = 0; step < 14; step++)
                {
                    var was = spec.ResolvedSettings.Where(s => s.Page == "p").ToDictionary(s => s.Key, s => s.SectionId);
                    var keys = was.Keys.ToList();
                    string from = keys[random.Next(keys.Count)], onto = keys[random.Next(keys.Count)], shape = Shape(spec), moved = null;
                    bool before = random.Next(2) == 0, beside = random.Next(2) == 0;
                    switch (random.Next(5))
                    {
                        case 0: Customize.PlaceSection(Context(spec), "p", from, onto, before, beside); break;
                        case 1: Customize.StackSection(Context(spec), "p", from, onto, before); break;
                        case 2: Customize.StepSection(Context(spec), "p", from, before ? 1 : -1); break;
                        default:
                            if (from == onto || from[0] == '~') continue;
                            moved = from;
                            Field(spec, schema, "p", from, onto, before, beside);
                            break;
                    }
                    Again(spec, schema);
                    string what = "seed " + seed + " step " + step + " " + from + " " + onto + ": " + shape + " => " + Shape(spec);
                    // A line emptied above it closes up: one pinned where it is keeps its line while there are enough.
                    Assert.True(At("A", true) == a || Lines().Length < 3, what);
                    Assert.True(At("D", !bottom) == d || Lines().Length < 6, what);
                    foreach (Setting s in spec.ResolvedSettings.Where(s => s.Key[0] != '~' && s.Key != moved && was.ContainsKey(s.Key)))
                        Assert.True(was[s.Key] == s.SectionId, s.Key + " changed its section, " + what);
                    string mode = Shape(spec);
                    Again(spec, schema, false);
                    Assert.Equal(mode, Shape(spec));
                    Again(spec, schema, true);
                }
            }
        });

        [Fact]
        public void In_the_window_a_menu_is_filled_as_it_opens() => Sta(() =>
        {
            var spec = Window(out var schema);
            var ctx = Context(spec);
            typeof(PageContext).GetField("MenusOnDemand", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(ctx, true);
            var all = new List<DependencyObject>();
            Down(Page(spec, ctx), all);
            Border frame = all.OfType<Border>().First(b => b.Tag as string == "a1");
            Assert.Empty(frame.ContextMenu.Items);
            var opening = (ContextMenuEventArgs)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(ContextMenuEventArgs));
            opening.RoutedEvent = FrameworkElement.ContextMenuOpeningEvent;
            frame.RaiseEvent(opening);
            Assert.Contains(frame.ContextMenu.Items.OfType<MenuItem>(), m => (string)m.Header == Text.T("cust.rename"));
        });

        [Fact]
        public void Two_fields_or_two_sections_change_places() => Sta(() =>
        {
            var spec = Window(out var schema);
            void Swap(string one, string other, bool may = true)
            {
                Assert.Equal(may, Customize.SwapFields(Context(spec), "p", one, other));
                Again(spec, schema);
            }
            void Sections(string one, string other, bool may = true)
            {
                Assert.Equal(may, Customize.SwapSections(Context(spec), "p", one, other));
                Again(spec, schema);
            }
            // The first of a section: b2, which names none, stays in B.
            Swap("b1", "a2");
            Assert.Equal("-[h1 h2] ; A[a1 b1] ; B[a2 b2] ; C[c1] ; D[d1]", Shape(spec));
            Swap("a2", "b1");
            Assert.Equal(Start, Shape(spec));
            Swap("h2", "c1");
            Assert.Equal("-[h1 c1] ; A[a1 a2] ; B[b1 b2] ; C[h2] ; D[d1]", Shape(spec));
            Swap("c1", "h2");
            Swap("h1", "x1", false);
            Swap("h1", "h1", false);

            // The line and the width are the place's.
            Field(spec, schema, "p", "a2", "a1", false, true);
            spec.Layout.SetField("b1", "half", true);
            Again(spec, schema);
            string row = spec.ResolvedSettings.First(s => s.Key == "a1").Row;
            Swap("a1", "b1");
            var now = spec.ResolvedSettings.ToDictionary(s => s.Key);
            Assert.Equal(row, now["b1"].Row);
            Assert.False(SchemaPage.SharesRow(now["a1"].Row));
            Assert.True(now["a1"].Half);
            Assert.False(now["b1"].Half);
            Swap("a1", "b1");

            // Beside each other, and with one under another.
            Customize.PlaceSection(Context(spec), "p", "b1", "a1", false, true);
            Again(spec, schema);
            Customize.StackSection(Context(spec), "p", "c1", "b1", false);
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 a2] | B[b1 b2] | C[c1] ; D[d1]", Shape(spec));
            Sections("d1", "c1");
            Assert.Equal("-[h1 h2] ; A[a1 a2] | B[b1 b2] | D[d1] ; C[c1]", Shape(spec));
            Assert.True(SchemaPage.Runs(On("FieldsOn", spec, "p")).First(r => r.Id == "D").Under);
            Sections("a1", "b1");
            Assert.Equal("-[h1 h2] ; B[b1 b2] | A[a1 a2] | D[d1] ; C[c1]", Shape(spec));
            Sections("h1", "b1", false);
            Customize.PinSection(Context(spec), "p", "c1", "top");
            Again(spec, schema);
            Sections("c1", "b1", false);

            // No field in or out of a section that keeps its fields.
            spec.Layout.SetSection("p", null, "A", "keepFields", true);
            Again(spec, schema);
            Swap("a1", "h1", false);
            Swap("a1", "a2");
        });

        [Fact]
        public void Fields_go_to_the_pages_the_framework_draws() => Sta(() =>
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "fixed-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""s1"", ""default"": true, ""page"": ""about"", ""label"": ""S one"" }, { ""key"": ""s2"", ""default"": true, ""page"": ""about"", ""label"": ""S two"" },
                { ""key"": ""n"", ""default"": """", ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""sw"", ""default"": true, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""z"", ""default"": """", ""page"": ""p"", ""section"": ""A"" },
                { ""key"": ""tp"", ""kind"": ""template"", ""default"": ""x"", ""page"": ""p"", ""section"": ""B"" },
                { ""key"": ""m1"", ""kind"": ""template"", ""default"": ""a"", ""page"": ""messages"" }, { ""key"": ""m2"", ""kind"": ""template"", ""default"": ""b"", ""page"": ""messages"" } ],
                ""window"": { ""title"": ""Demo"", ""help"": [ { ""heading"": ""H"", ""lines"": [ ""text"" ] } ], ""log"": { ""folder"": ""L"", ""files"": ""*.log"" }, ""pages"": [ ""p"", ""messages"", ""log"", ""help"", ""about"" ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            var method = typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static);
            void Move(string key, string page) { method.Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == key), page, null }); Again(spec, schema); }
            string Keys(string page) => string.Join(" ", On("FieldsOn", spec, page).Select(s => s.Key));
            Border Frame(string page, string key)
            {
                var all = new List<DependencyObject>();
                Down(Page(spec, Context(spec), page), all);
                return all.OfType<Border>().Single(b => b.Tag as string == key);
            }
            MenuItem Menu(Border frame, string text) => frame.ContextMenu.Items.OfType<MenuItem>().Single(m => (string)m.Header == Text.T(text));

            foreach (string page in new[] { "log", "help", "messages", "about" })
            {
                Move("n", page);
                Assert.Equal(page, spec.ResolvedSettings.First(s => s.Key == "n").Page);
                Assert.NotNull(Frame(page, "n"));
                Again(spec, schema, false);
                var ctx = Context(spec);
                Page(spec, ctx, page);
                Assert.True(ctx.Parts.Boxes.ContainsKey("n"), page);
                Again(spec, schema, true);
            }
            // The messages keep their page, and a template of another one is not offered it.
            Assert.Equal("m1 m2", string.Join(" ", On("OnPage", spec, "messages").Select(s => s.Key)));
            Assert.Contains(Menu(Frame("p", "sw"), "cust.moveTo").Items.OfType<MenuItem>(), m => (string)m.Header == Text.T("page.messages") || (string)m.Header == "Messages");
            Assert.DoesNotContain(Menu(Frame("p", "tp"), "cust.moveTo").Items.OfType<MenuItem>(), m => (string)m.Header == "Messages");
            Assert.True(Customize.SwapFields(Context(spec), "messages", "m1", "m2"));
            Again(spec, schema);
            Assert.Equal("m2 m1", string.Join(" ", On("OnPage", spec, "messages").Select(s => s.Key)));

            // A switch goes among About's own, which can be sorted, and back into its section.
            Move("n", "help");
            Move("sw", "about");
            Assert.Equal("s1 s2 sw", Keys("about"));
            Assert.Null(spec.ResolvedSettings.First(s => s.Key == "sw").Section);
            Menu(Frame("about", "sw"), "cust.moveUp").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
            Assert.Equal("s1 sw s2", Keys("about"));
            Assert.False(Menu(Frame("about", "s2"), "cust.moveDown").IsEnabled);
            Assert.True(Customize.SwapFields(Context(spec), "about", "s2", "s1"));
            Again(spec, schema);
            Assert.Equal("s2 sw s1", Keys("about"));
            Move("sw", "p");
            Assert.Equal("z sw tp", Keys("p"));
            Assert.Equal("A", spec.ResolvedSettings.First(s => s.Key == "sw").Section);

            // A whole section too, not one with a template to the Messages page.
            Assert.False(Customize.MoveSectionToPage(Context(spec), "p", "tp", "messages"));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "z", "messages"));
            Again(spec, schema);
            Assert.Equal("z sw", Keys("messages"));
            Assert.Equal("A", spec.ResolvedSettings.First(s => s.Key == "sw").Section);
        });

        [Fact]
        public void A_path_that_holds_a_file_always_gets_the_file_dialog()
        {
            foreach (string value in new[] { "", "https://example.com/a.png", "no such folder" })
            {
                var plan = PathPicker.ForFile(value, "", Path.GetTempPath(), "png, .JPG;*.gif png");
                Assert.True(plan.File);
                Assert.Equal(new[] { "png", "jpg", "gif" }, plan.Extensions);
                Assert.True(Directory.Exists(plan.Folder));
                Assert.Equal("PNG, JPG, GIF (*.png;*.jpg;*.gif)|*.png;*.jpg;*.gif|All (*.*)|*.*", PathPicker.FilterOf(plan, "All"));
            }
            Assert.Equal("All (*.*)|*.*", PathPicker.FilterOf(PathPicker.ForFile("", null, "C:\\", "*"), "All"));
            Assert.Equal("JSON (*.json)|*.json|All (*.*)|*.*", PathPicker.FilterOf(new PathPicker.Plan { File = true, FileName = "a.json" }, "All"));
            Assert.Equal("png", (string)Schema.Parse(@"{ ""host"": ""d"", ""settings"": [ { ""key"": ""k"", ""kind"": ""path"", ""default"": """", ""files"": ""png"" } ] }").Settings[0].ToJson()["files"]);
        }

        [Fact]
        public void On_a_page_with_a_pin_the_first_field_of_a_section_leaves_the_others_in_it() => Sta(() =>
        {
            // b2 names no section itself; it is in B for b1 before it.
            var spec = Window(out var schema);
            Customize.PinSection(Context(spec), "p", "d1", "top");
            Again(spec, schema);
            Field(spec, schema, "p", "b1", "a1", false, false);
            Assert.Contains("A[a1 b1 a2] ; B[b2] ; C[c1]", Shape(spec));
        });

        [Fact]
        public void A_field_dropped_beside_one_of_another_tab_goes_there()
        {
            Sta(() =>
            {
                var spec = Window(out var schema);
                Field(spec, schema, "t", "y1", "x2", false, true);
                Assert.Equal("X[x1] ; X2[x2 y1]", Shape(spec, "t", "x"));
            });
        }

        [Fact]
        public void Red_is_a_tone_everywhere_and_a_text_fields_placeholders_are_checked()
        {
            Assert.Equal(PillStyle.Danger, new PillState { Tone = "error" }.Style);
            Assert.True(LogPage.TryStyle("error", out PillStyle style));
            Assert.Equal(PillStyle.Danger, style);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""greet"", ""default"": ""Hi {nobody}"", ""placeholders"": [ ""user"" ], ""page"": ""p"" } ], ""window"": { ""title"": ""D"" } }");
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            Assert.Contains(spec.Problems, p => p.Contains("'greet' uses {nobody}"));
        }
    }
}

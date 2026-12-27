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

            // Below the last and above the first: the pinned ones keep their ends.
            Customize.PlaceSection(Context(spec), "p", "a1", "b1", false, false);
            Again(spec, schema);
            Assert.Equal("D[d1] ; -[h1 h2] ; C[c1] ; A[a1 a2] ; B[b1 b2]", Shape(spec));
            Customize.PlaceSection(Context(spec), "p", "a1", "d1", true, false);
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

        [Fact]
        public void A_pinned_section_keeps_its_width_when_the_one_beside_it_is_empty() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.SideSection(Context(spec), "p", "d1", false));
            Again(spec, schema);
            Assert.True(Customize.PinSection(Context(spec), "p", "d1", "here"));
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; C[c1] | D[d1]", Shape(spec));
            Assert.False(Customize.SideSection(Context(spec), "p", "c1", true));
            Assert.False(Customize.PlaceSection(Context(spec), "p", "a1", "c1", true, true));
            Field(spec, schema, "p", "c1", "a1", false, false);
            Assert.Equal("-[h1 h2] ; A[a1 c1 a2] ; B[b1 b2] ; C[] | D[d1]", Shape(spec));
            // To another page as well.
            typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == "d1"), "q", null });
            Again(spec, schema);
            Assert.Equal("-[h1 h2] ; A[a1 c1 a2] ; B[b1 b2] ; C[] | D[]", Shape(spec));
            // A hidden field leaves the line as wide outside the mode.
            spec.Layout.ResetLayout();
            Again(spec, schema);
            Customize.SideSection(Context(spec), "p", "d1", false);
            Again(spec, schema);
            Customize.PinSection(Context(spec), "p", "d1", "here");
            spec.Layout.SetField("c1", "hidden", true);
            Again(spec, schema, false);
            Assert.Equal("-[h1 h2] ; A[a1 a2] ; B[b1 b2] ; C[] | D[d1]", Shape(spec));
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
            MenuItem Pin(string entry, string key = "C")
            {
                var all = new List<DependencyObject>();
                void Down(DependencyObject n) { foreach (var c in LogicalTreeHelper.GetChildren(n).OfType<DependencyObject>()) { all.Add(c); Down(c); } }
                Down(Page(spec, Context(spec)));
                var heading = all.OfType<Border>().First(b => b.ContextMenu != null && System.Windows.Automation.AutomationProperties.GetName(b) == key);
                return heading.ContextMenu.Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T("cust.pin")).Items.OfType<MenuItem>().First(m => (string)m.Header == Text.T(entry));
            }
            Assert.False(Pin("cust.pin.off").IsEnabled);
            Pin("cust.pin.bottom").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Entry.Prepare(spec, schema);
            Assert.EndsWith("C[c1]", Shape(spec));
            Assert.True(Pin("cust.pin.bottom").IsChecked);
            Assert.True(Customize.Undo(Context(spec)));
            Entry.Prepare(spec, schema);
            Assert.Equal(Start, Shape(spec));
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
                    return (fromTop ? at : lines.Length - 1 - at) + ":" + string.Join("|", lines[at].Split('|').Select(s => s.Trim()[0]));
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

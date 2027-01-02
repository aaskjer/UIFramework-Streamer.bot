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
    /// <summary>Fields that stand where the user puts them on a line: into an empty place left or right, with nothing else
    /// on the page moving.</summary>
    public class FieldCellsTests : IDisposable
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

        // Two switches that share a line, five numbers on two, a text, two more switches and a row the extension declares.
        private const string Json = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""b1"", ""default"": false, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""b2"", ""default"": false, ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""n1"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""n2"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""n3"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""n4"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""n5"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""t1"", ""default"": """", ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""c1"", ""default"": false, ""page"": ""p"", ""section"": ""B"" }, { ""key"": ""t2"", ""default"": """", ""page"": ""p"", ""section"": ""B"" },
            { ""key"": ""r1"", ""default"": """", ""page"": ""p"", ""section"": ""B"", ""row"": ""r"" }, { ""key"": ""r2"", ""default"": """", ""page"": ""p"", ""section"": ""B"", ""row"": ""r"" },
            { ""key"": ""r3"", ""default"": """", ""page"": ""p"", ""section"": ""B"", ""row"": ""r"" }, { ""key"": ""q1"", ""default"": false, ""page"": ""q"", ""section"": ""Q"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""q"", ""title"": ""Q"" } ] } }";

        private WindowSpec Window(out Schema schema, string layout = null, bool customizing = true, string json = Json)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "cells-" + Guid.NewGuid().ToString("N"));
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

        /// <summary>The lines of a page's sections as drawn: "A: b1 b2 / n1 n2 n3 / n4 n5 _ / t1", "_" for an empty place.
        /// Read off the page the customise mode draws, not off what the layout says.</summary>
        private static string Lines(WindowSpec spec, string id = "p")
        {
            FrameworkElement page = Page(spec, id);
            var sections = new List<string>();
            foreach (SectionRun run in SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == id).OrderBy(s => s.Order)))
            {
                var lines = new List<string>();
                object last = null;
                foreach (Setting field in run.Fields.Where(f => f.Key[0] != '~'))
                {
                    Border box = In<Border>(page).Single(b => (b.Tag as string) == field.Key);
                    if (box.Parent == last && last is FieldRow)
                        continue;
                    last = box.Parent;
                    lines.Add(last is FieldRow row ? string.Join(" ", row.Children.Cast<FrameworkElement>().Select(c => c.Tag as string ?? "_")) : field.Key);
                }
                sections.Add(run.Id + ": " + string.Join(" / ", lines));
            }
            return string.Join("\n", sections);
        }

        private static void Field(WindowSpec spec, Schema schema, string dragged, string target, bool before, bool beside, string page = "p")
        {
            typeof(Customize).GetMethod("PlaceField", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { Context(spec), page, dragged, target, before, beside });
            Again(spec, schema);
        }

        private static void Cell(WindowSpec spec, Schema schema, string dragged, string mate, int cell, string page = "p")
        {
            Assert.True(Customize.PlaceInCell(Context(spec), page, dragged, mate, cell));
            Again(spec, schema);
        }

        private static MenuItem MenuEntry(WindowSpec spec, string field, string entry) =>
            In<Border>(Page(spec)).Single(b => (b.Tag as string) == field).ContextMenu.Items.OfType<MenuItem>().SingleOrDefault(m => (m.Header as string) == Text.T(entry));

        private static void Click(WindowSpec spec, Schema schema, string field, string entry)
        {
            MenuItem item = MenuEntry(spec, field, entry);
            Assert.True(item.IsEnabled);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Again(spec, schema);
        }

        // A number and two switches for Twitch only, each on a line of its own, and a row the extension declares.
        private const string Boosts = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""base"", ""default"": 1234, ""label"": ""Base win"", ""page"": ""p"", ""section"": ""A"", ""row"": ""points"" },
            { ""key"": ""vip"", ""default"": false, ""label"": ""VIP boost"", ""twitchOnly"": true, ""page"": ""p"", ""section"": ""A"", ""row"": ""vip"" },
            { ""key"": ""sub"", ""default"": false, ""label"": ""Subscriber boost"", ""twitchOnly"": true, ""page"": ""p"", ""section"": ""A"", ""row"": ""sub"" },
            { ""key"": ""d1"", ""default"": 1, ""page"": ""p"", ""section"": ""B"", ""row"": ""d"" },
            { ""key"": ""d2"", ""default"": false, ""label"": ""Subscriber boost"", ""twitchOnly"": true, ""page"": ""p"", ""section"": ""B"", ""row"": ""d"" },
            { ""key"": ""d3"", ""default"": false, ""label"": ""Subscriber boost"", ""twitchOnly"": true, ""page"": ""p"", ""section"": ""B"", ""row"": ""d"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_switch_dropped_into_a_gap_sends_none_of_the_line_below(bool customizing) => Sta(() =>
        {
            var spec = Window(out var schema, json: Boosts, layout: @"{ ""fields"": { ""base"": { ""row"": ""x"", ""column"": 0, ""columns"": 3 },
                ""vip"": { ""row"": ""x"", ""column"": 2, ""columns"": 3 } } }");
            Assert.StartsWith("A: base _ vip / sub\n", Lines(spec));
            Cell(spec, schema, "sub", "base", 1);
            Assert.StartsWith("A: base sub vip\n", Lines(spec));
            Again(spec, schema, customizing);
            FrameworkElement page = Page(spec);
            page.Width = customizing ? 740 : 640;   // a third is too little for the label on one line
            page.Measure(new Size(page.Width, 2000));
            page.Arrange(new Rect(0, 0, page.Width, 2000));
            page.UpdateLayout();
            FieldRow[] rows = In<FieldRow>(page).ToArray();
            Assert.Equal(1, rows[0].LineCount);
            Assert.Equal(3, rows[0].Children.Count);
            // A row of the extension's own goes on more lines as before.
            Assert.Equal(2, rows[1].LineCount);
        });

        private const string A = "A: b1 b2 / n1 n2 n3 / n4 n5 _ / t1", B = "B: c1 / t2 / r1 r2 r3";

        [Fact]
        public void A_field_of_half_the_width_goes_to_the_other_side_and_back() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.Equal(A + "\n" + B, Lines(spec));
            Click(spec, schema, "c1", "cust.half");
            Assert.Equal(A + "\nB: c1 _ / t2 / r1 r2 r3", Lines(spec));
            Cell(spec, schema, "c1", "c1", 1);
            Assert.Equal(A + "\nB: _ c1 / t2 / r1 r2 r3", Lines(spec));
            // An older version reads half the width, on the left.
            LayoutField its = spec.Layout.Field("c1");
            Assert.True(its.Half);
            Assert.Equal(1, its.Column);
            Assert.Null(its.Columns);
            // The same out of the mode: its place on the left is empty.
            Again(spec, schema, false);
            FrameworkElement page = Page(spec);
            FieldRow row = In<FieldRow>(page).Single(r => In<CheckBox>(r).Any() && r.Children.Count == 2 && In<CheckBox>(r).Count() == 1);
            Assert.IsType<TextBlock>(row.Children[0]);
            Again(spec, schema, true);
            // By its menu, as by Alt and an arrow.
            Assert.False(MenuEntry(spec, "c1", "cust.moveRight").IsEnabled);
            Click(spec, schema, "c1", "cust.moveLeft");
            Assert.Equal(A + "\nB: c1 _ / t2 / r1 r2 r3", Lines(spec));
            Click(spec, schema, "c1", "cust.moveRight");
            // Half the width off: all of the line.
            Click(spec, schema, "c1", "cust.half");
            Assert.Equal(A + "\n" + B, Lines(spec));
            Assert.Null(spec.Layout.Field("c1")?.Column);
            Assert.Null(MenuEntry(spec, "t2", "cust.moveRight"));
        });

        [Fact]
        public void Nothing_else_moves_when_a_field_leaves_its_line_or_joins_one() => Sta(() =>
        {
            var spec = Window(out var schema);
            // Out of the first line of numbers: the others keep their places, and so does the line below.
            Field(spec, schema, "n2", "t1", false, false);
            Assert.Equal("A: b1 b2 / n1 _ n3 / n4 n5 _ / t1 / n2 _\n" + B, Lines(spec));
            // The right one of two switches stays on the right.
            Field(spec, schema, "b1", "c1", true, false);
            Assert.Equal("A: _ b2 / n1 _ n3 / n4 n5 _ / t1 / n2 _\nB: b1 / c1 / t2 / r1 r2 r3", Lines(spec));
            // One of a declared row leaves a gap in it, and another field fills that.
            Field(spec, schema, "r2", "t2", true, false);
            Assert.Equal("A: _ b2 / n1 _ n3 / n4 n5 _ / t1 / n2 _\nB: b1 / c1 / r2 / t2 / r1 _ r3", Lines(spec));
            Cell(spec, schema, "b1", "r3", 1);
            Assert.Equal("A: _ b2 / n1 _ n3 / n4 n5 _ / t1 / n2 _\nB: c1 / r2 / t2 / r1 b1 r3", Lines(spec));
            Cell(spec, schema, "n5", "b2", 0);
            Assert.Equal("A: n5 b2 / n1 _ n3 / n4 _ _ / t1 / n2 _\nB: c1 / r2 / t2 / r1 b1 r3", Lines(spec));
            Cell(spec, schema, "n4", "n4", 2);
            Assert.Equal("A: n5 b2 / n1 _ n3 / _ _ n4 / t1 / n2 _\nB: c1 / r2 / t2 / r1 b1 r3", Lines(spec));
            // What the layout says is the same after the window was open without the mode.
            Again(spec, schema, false);
            Again(spec, schema, true);
            Assert.Equal("A: n5 b2 / n1 _ n3 / _ _ n4 / t1 / n2 _\nB: c1 / r2 / t2 / r1 b1 r3", Lines(spec));
            spec.Layout.ResetLayout();
            Again(spec, schema);
            Assert.Equal(A + "\n" + B, Lines(spec));
        });

        [Fact]
        public void Beside_another_field_an_empty_place_is_taken_before_the_line_gets_narrower() => Sta(() =>
        {
            var spec = Window(out var schema);
            // Beside n5 there is room on the right, and left of it once that one moves over.
            Field(spec, schema, "c1", "n5", false, true);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 n5 c1 / t1\nB: t2 / r1 r2 r3", Lines(spec));
            Field(spec, schema, "c1", "t2", true, false);
            Field(spec, schema, "c1", "n4", false, true);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 c1 n5 / t1\nB: t2 / r1 r2 r3", Lines(spec));
            // A full line gets one more place.
            Field(spec, schema, "t1", "c1", true, true);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 t1 c1 n5\nB: t2 / r1 r2 r3", Lines(spec));
            // On its own line, a field only changes places with the next one.
            Field(spec, schema, "n1", "n3", false, true);
            Assert.Equal("A: b1 b2 / n2 n3 n1 / n4 t1 c1 n5\nB: t2 / r1 r2 r3", Lines(spec));
        });

        [Fact]
        public void The_gaps_of_a_line_close_by_the_menu_of_an_empty_place() => Sta(() =>
        {
            var spec = Window(out var schema);
            Field(spec, schema, "r2", "t2", true, false);
            void Close(int nth)
            {
                Border gap = In<Border>(Page(spec)).Where(b => b.Tag == null && b.ContextMenu != null && b.ContextMenu.Items.OfType<MenuItem>().Any(m => (string)m.Header == Text.T("cust.closeGap"))).ElementAt(nth);
                gap.ContextMenu.Items.OfType<MenuItem>().Single().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Again(spec, schema);
            }
            Assert.Equal(A + "\nB: c1 / r2 / t2 / r1 _ r3", Lines(spec));
            Close(1);
            Assert.Equal(A + "\nB: c1 / r2 / t2 / r1 r3", Lines(spec));
            Close(0);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 n5 / t1\nB: c1 / r2 / t2 / r1 r3", Lines(spec));
            // A single number is half the width by itself, and gets all of it.
            Field(spec, schema, "n5", "t1", false, false);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 _ / t1 / n5 _\nB: c1 / r2 / t2 / r1 r3", Lines(spec));
            Close(0);
            Assert.Equal("A: b1 b2 / n1 n2 n3 / n4 / t1 / n5 _\nB: c1 / r2 / t2 / r1 r3", Lines(spec));
            // Without the mouse: by the menu of a field there. One alone on half a line has Half width for it.
            Assert.Null(MenuEntry(spec, "n5", "cust.closeGap"));
            Assert.Null(MenuEntry(spec, "n1", "cust.closeGap"));
            Field(spec, schema, "n2", "t1", true, false);
            Click(spec, schema, "n3", "cust.closeGap");
            Assert.Equal("A: b1 b2 / n1 n3 / n4 / n2 _ / t1 / n5 _\nB: c1 / r2 / t2 / r1 r3", Lines(spec));
        });

        private const string Buttons = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""n1"", ""default"": 1, ""page"": ""p"" }, { ""key"": ""n2"", ""default"": 1, ""page"": ""p"" }, { ""key"": ""n3"", ""default"": 1, ""page"": ""p"" },
            { ""key"": ""t1"", ""default"": """", ""page"": ""p"" }, { ""key"": ""go"", ""kind"": ""action"", ""label"": ""Go"", ""page"": ""p"" },
            { ""key"": ""x1"", ""default"": """", ""page"": ""p"", ""row"": ""x"" }, { ""key"": ""x2"", ""kind"": ""action"", ""label"": ""Try"", ""page"": ""p"", ""row"": ""x"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";

        /// <summary>Where the cells of the line a field is on start, and how wide they are, in the normal window.</summary>
        private static string Places(WindowSpec spec, string key)
        {
            PageContext ctx = Context(spec);
            var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
            page.Measure(new Size(800, 1000));
            page.Arrange(new Rect(0, 0, 800, 1000));
            page.UpdateLayout();
            DependencyObject cell = ctx.Parts.Elements[key];
            while (!(LogicalTreeHelper.GetParent(cell) is FieldRow))
                cell = LogicalTreeHelper.GetParent(cell);
            return string.Join(" ", ((FieldRow)LogicalTreeHelper.GetParent(cell)).Children.Cast<FrameworkElement>()
                .Select(c => System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(c)).Select(r => $"{r.X:0}+{r.Width:0}"));
        }

        [Fact]
        public void A_button_in_an_empty_place_leaves_the_others_where_they_are() => Sta(() =>
        {
            var spec = Window(out var schema, null, true, Buttons);
            string Normal(string key)
            {
                Again(spec, schema, false);
                string places = Places(spec, key);
                Again(spec, schema, true);
                return places;
            }
            string three = Normal("n1");
            Field(spec, schema, "n2", "t1", false, false);
            Assert.Equal(": n1 _ n3 / t1 / n2 _ / go / x1 x2", Lines(spec));
            Assert.Equal(three, Normal("n1"));
            Cell(spec, schema, "go", "n1", 1);
            Assert.Equal(": n1 go n3 / t1 / n2 _ / x1 x2", Lines(spec));
            Assert.Equal(three, Normal("n1"));
            // Off again, its place is empty again.
            Field(spec, schema, "go", "t1", true, false);
            Assert.Equal(": n1 _ n3 / go / t1 / n2 _ / x1 x2", Lines(spec));
            Assert.Equal(three, Normal("n1"));
            // Exchanged with a number, it takes that one's place.
            Assert.True(Customize.SwapFields(Context(spec), "p", "n2", "go"));
            Again(spec, schema);
            Cell(spec, schema, "n2", "n1", 1);
            Assert.True(Customize.SwapFields(Context(spec), "p", "n3", "go"));
            Again(spec, schema);
            Assert.Equal(three, Normal("n1"));
            // Beside a field with a line to itself, and on a row of the extension's, a button has the width it needs.
            string loose = Normal("x1");
            Assert.True(double.Parse(loose.Split(' ')[1].Split('+')[1]) < 200, loose);
            Field(spec, schema, "go", "t1", false, true);
            Assert.True(double.Parse(Normal("t1").Split(' ')[1].Split('+')[1]) < 200);
        });

        [Fact]
        public void A_line_with_an_empty_place_takes_no_room_while_its_fields_are_hidden() => Sta(() =>
        {
            const string json = @"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""on"", ""default"": false, ""page"": ""p"" },
                { ""key"": ""r1"", ""default"": """", ""page"": ""p"", ""row"": ""r"", ""showWhen"": ""on"" }, { ""key"": ""r2"", ""default"": """", ""page"": ""p"", ""row"": ""r"", ""showWhen"": ""on"" },
                { ""key"": ""r3"", ""default"": """", ""page"": ""p"", ""row"": ""r"", ""showWhen"": ""on"" }, { ""key"": ""t1"", ""default"": """", ""page"": ""p"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";
            double Height(string layout)
            {
                var spec = Window(out _, layout, false, json);
                PageContext ctx = Context(spec);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                foreach (Action wire in ctx.AfterBuild.ToList())
                    wire();
                var content = (FrameworkElement)In<ScrollViewer>(page).First().Content;
                content.Measure(new Size(800, double.PositiveInfinity));
                Assert.Equal(Visibility.Collapsed, ctx.Parts.Elements["r1"].Visibility);
                return content.DesiredSize.Height;
            }
            double none = Height(null);
            Assert.Equal(none, Height(@"{ ""fields"": { ""r1"": { ""column"": 0, ""columns"": 3 }, ""r2"": { ""hidden"": true }, ""r3"": { ""column"": 2, ""columns"": 3 } } }"), 1);
            Assert.Equal(none, Height(@"{ ""fields"": { ""r1"": { ""half"": true, ""row"": """" }, ""r2"": { ""hidden"": true }, ""r3"": { ""hidden"": true } } }"), 1);
        });

        [Fact]
        public void Steps_and_swaps_go_by_the_places_of_a_line() => Sta(() =>
        {
            var spec = Window(out var schema);
            Field(spec, schema, "n2", "t1", false, false);
            // Right, past the gap, to where the next one is.
            Click(spec, schema, "n1", "cust.moveRight");
            Assert.Equal("A: b1 b2 / _ n1 n3 / n4 n5 _ / t1 / n2 _\n" + B, Lines(spec));
            Click(spec, schema, "n1", "cust.moveRight");
            Assert.Equal("A: b1 b2 / _ n3 n1 / n4 n5 _ / t1 / n2 _\n" + B, Lines(spec));
            Click(spec, schema, "n3", "cust.moveDown");
            Assert.Equal("A: b1 b2 / _ n1 n3 / n4 n5 _ / t1 / n2 _\n" + B, Lines(spec));
            // Down out of the line: below all of it, and then past the whole next one.
            Click(spec, schema, "n3", "cust.moveDown");
            Assert.Equal("A: b1 b2 / _ n1 _ / n3 _ / n4 n5 _ / t1 / n2 _\n" + B, Lines(spec));
            // Two that change places take the line, the width and the side they find there.
            Assert.True(Customize.SwapFields(Context(spec), "p", "n1", "t2"));
            Again(spec, schema);
            Assert.Equal("A: b1 b2 / _ t2 _ / n3 _ / n4 n5 _ / t1 / n2 _\nB: c1 / n1 _ / r1 r2 r3", Lines(spec));
            Assert.True(Customize.SwapFields(Context(spec), "p", "b1", "n5"));
            Again(spec, schema);
            Assert.Equal("A: n5 b2 / _ t2 _ / n3 _ / n4 b1 _ / t1 / n2 _\nB: c1 / n1 _ / r1 r2 r3", Lines(spec));
        });

        [Fact]
        public void Half_the_width_off_leaves_the_other_one_on_its_side() => Sta(() =>
        {
            var spec = Window(out var schema, @"{ ""fields"": { ""t2"": { ""half"": true }, ""c1"": { ""half"": true } } }");
            Assert.Equal(A + "\nB: c1 t2 / r1 r2 r3", Lines(spec));
            Click(spec, schema, "c1", "cust.half");
            Assert.Equal(A + "\nB: c1 / _ t2 / r1 r2 r3", Lines(spec));
        });

        [Fact]
        public void A_field_that_leaves_for_another_page_moves_no_other() => Sta(() =>
        {
            var spec = Window(out var schema);
            var move = typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static);
            move.Invoke(null, new object[] { Context(spec), spec.ResolvedSettings.First(s => s.Key == "n1"), "q", null });
            Again(spec, schema);
            Assert.Equal("A: b1 b2 / _ n2 n3 / n4 n5 _ / t1\n" + B, Lines(spec));
            Assert.Contains("q1", Lines(spec, "q"));
            // Into a section of its own.
            Assert.True(Customize.PutInSection(Context(spec), "p", "b1", "Neu"));
            Again(spec, schema);
            Assert.Equal("A: _ b2 / _ n2 n3 / n4 n5 _ / t1\nNeu: b1\n" + B, Lines(spec));
            // A section that keeps its fields lets none into a gap of its lines.
            spec.Layout.SetSection("p", "A", "keepFields", true);
            Again(spec, schema);
            Assert.False(Customize.PlaceInCell(Context(spec), "p", "t2", "n2", 0));
            Cell(spec, schema, "n5", "n2", 0);
            Assert.Equal("A: _ b2 / n5 n2 n3 / n4 _ _ / t1\nNeu: b1\n" + B, Lines(spec));
        });

        [Theory]
        [InlineData(@"""c1"": { ""half"": true, ""column"": 7 }", "B: c1 _ / t2 / r1 r2 r3")]
        [InlineData(@"""c1"": { ""column"": 1, ""columns"": 1 }", A1)]
        [InlineData(@"""c1"": { ""column"": 9, ""columns"": 3 }", "B: _ _ c1 / t2 / r1 r2 r3")]
        [InlineData(@"""c1"": { ""column"": -2, ""columns"": 3 }", "B: c1 _ _ / t2 / r1 r2 r3")]
        [InlineData(@"""c1"": { ""columns"": 400 }", A1)]
        [InlineData(@"""r1"": { ""column"": 1, ""columns"": 3 }, ""r2"": { ""column"": 1, ""columns"": 3 }, ""r3"": { ""column"": 1, ""columns"": 3 }", "B: c1 / t2 / r2 r1 r3")]
        public void A_file_written_by_hand_loses_no_field(string fields, string lines) => Sta(() =>
        {
            var spec = Window(out _, @"{ ""fields"": { " + fields + " } }");
            Assert.Equal(A + "\n" + lines, Lines(spec));
        });

        private const string A1 = B;

        [Fact]
        public void An_empty_place_refuses_what_may_not_go_there() => Sta(() =>
        {
            var spec = Window(out _);
            PageContext ctx = Context(spec);
            Assert.False(Customize.PlaceInCell(ctx, "p", "t1", "n5", 1));
            Assert.False(Customize.PlaceInCell(ctx, "p", "t1", "n5", 3));
            Assert.False(Customize.PlaceInCell(ctx, "p", "t1", "n5", -1));
            Assert.False(Customize.PlaceInCell(ctx, "p", "nobody", "n5", 2));
            Assert.False(Customize.PlaceInCell(ctx, "q", "t1", "n5", 2));
            Assert.False(Customize.StepAcross(ctx, "p", "t1", 1));
            Assert.Null(spec.Layout.Field("t1"));
        });
    }
}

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
    /// <summary>A switch stays where it is when its label wraps: level with the label's first line, and with the other
    /// switches of its line.</summary>
    public class SwitchesStayTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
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

        private const string Long = "Show difficulty and category with the question";

        private static CheckBox Switch(string label, ControlTemplate template = null) => new CheckBox
        {
            Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
            Template = template ?? Ui.SwitchTemplate(),
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Top
        };

        private static void Lay(FrameworkElement element, double width)
        {
            element.Measure(new Size(width, double.PositiveInfinity));
            element.Arrange(new Rect(0, 0, width, element.DesiredSize.Height));
            element.UpdateLayout();
        }

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                foreach (T found in In<T>(VisualTreeHelper.GetChild(root, i)))
                    yield return found;
        }

        /// <summary>The middle of an element, from the top of the one it is in.</summary>
        private static double Middle(FrameworkElement part, Visual root) => part.TransformToAncestor(root).Transform(new Point(0, part.ActualHeight / 2)).Y;

        private static FrameworkElement Track(CheckBox toggle, string name = "Track") => (FrameworkElement)toggle.Template.FindName(name, toggle);

        private static TextBlock Label(CheckBox toggle) => In<TextBlock>(toggle).First();

        private static int Lines(CheckBox toggle) => (int)Math.Round(Label(toggle).ActualHeight / (Label(toggle).FontSize * Label(toggle).FontFamily.LineSpacing));

        [Theory]
        [InlineData("Track", false)]
        [InlineData("Track", true)]
        [InlineData("Box", false)]
        public void It_stays_beside_the_first_line_of_its_label(string name, bool pill) => Sta(() =>
        {
            CheckBox toggle = Switch(Long, name == "Box" ? Ui.CheckTemplate() : null);
            if (pill)
                Fields.TwitchOnly(toggle);
            var seen = new HashSet<int>();
            double? at = null, pillAt = null;
            foreach (double width in new[] { 600.0, 290, 230, 600 })
            {
                Lay(toggle, width);
                seen.Add(Lines(toggle));
                double track = Middle(Track(toggle, name), toggle);
                at = at ?? track;
                Assert.Equal(at.Value, track, 1);
                // The first line of the text is level with it.
                double line = Label(toggle).FontSize * Label(toggle).FontFamily.LineSpacing;
                Assert.Equal(track, Label(toggle).TransformToAncestor(toggle).Transform(new Point(0, line / 2)).Y, 0);
                if (!pill)
                    continue;
                double beside = Middle(In<Border>(toggle).Single(b => b.Child is TextBlock), toggle);
                pillAt = pillAt ?? beside;
                Assert.Equal(pillAt.Value, beside, 1);
            }
            Assert.True(seen.Count > 1 && seen.Contains(1), string.Join(", ", seen));
        });

        [Fact]
        public void In_a_higher_place_it_stands_in_the_middle() => Sta(() =>
        {
            CheckBox alone = new CheckBox { Template = Ui.CheckTemplate() };
            alone.Measure(new Size(40, 40));
            alone.Arrange(new Rect(0, 0, 40, 40));
            Assert.Equal(20, Middle(Track(alone, "Box"), alone), 1);
        });

        private WindowSpec Window(string fields, string layout, bool customizing, out PageContext ctx)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "stay-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [" + fields + @"], ""window"": { ""title"": ""Demo"", ""actions"": [ { ""name"": ""poster"", ""id"": ""3f6c1a52-8b0e-4d47-9a61-c2e5d7f04b18"" } ], ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, @"{ ""fields"": {" + layout + "} }");
            }
            Entry.Prepare(spec, schema);
            ctx = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            return spec;
        }

        /// <summary>A switch bound to an action is a switch like any other, and the modes agree on where one stands beside a
        /// field with something under it.</summary>
        [Theory]
        [InlineData("setsAction", @"""row"": ""r"", ", null)]
        [InlineData("followsAction", @"""row"": ""r"", ", null)]
        [InlineData("setsAction", "", @"""a"": { ""half"": true }, ""b"": { ""half"": true }")]
        public void One_bound_to_an_action_is_level_too(string bound, string row, string layout) => Sta(() =>
        {
            string fields = @"{ ""key"": ""a"", ""default"": true, ""page"": ""p"", " + row + @"""label"": ""Plain"" },
                { ""key"": ""b"", ""default"": true, ""page"": ""p"", " + row + @"""label"": ""Bound"", """ + bound + @""": ""poster"" }";
            foreach (bool customizing in new[] { false, true })
            {
                WindowSpec spec = Window(fields, layout, customizing, out PageContext ctx);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                Lay(page, 700);
                Assert.Equal(Middle(Track(ctx.Parts.Switches["a"]), page), Middle(Track(ctx.Parts.Switches["b"]), page), 1);
            }
        });

        [Theory]
        [InlineData(@", ""placeholders"": [ ""%user%"" ]", @"""b"": { ""half"": true }, ""t"": { ""half"": true }")]
        [InlineData("", @"""b"": { ""half"": true }, ""t"": { ""half"": true }")]
        [InlineData(@", ""placeholders"": [ ""%user%"" ]", @"""b"": { ""cells"": 2, ""cell"": 0, ""row"": ""x"" }, ""t"": { ""cells"": 2, ""cell"": 1, ""row"": ""x"" }")]
        public void Beside_a_text_it_stands_at_the_box_whatever_is_under_it(string more, string layout) => Sta(() =>
        {
            string fields = @"{ ""key"": ""b"", ""default"": true, ""page"": ""p"", ""label"": ""On"" }, { ""key"": ""t"", ""default"": """", ""page"": ""p"", ""label"": ""Text""" + more + " }";
            foreach (bool customizing in new[] { false, true })
            {
                WindowSpec spec = Window(fields, layout, customizing, out PageContext ctx);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                Lay(page, 700);
                Assert.InRange(Middle(ctx.Parts.Boxes["t"], page) - Middle(Track(ctx.Parts.Switches["b"]), page), 0, 10);
            }
        });

        private const string Two = @"{ ""key"": ""a"", ""default"": true, ""page"": ""p"", ""label"": ""Let chat pick"" },
            { ""key"": ""b"", ""default"": true, ""page"": ""p"", ""label"": """ + Long + @""" }";

        /// <summary>How two switches can come to share a line: by themselves, in a row of the extension's, on places and as
        /// halves of the user's.</summary>
        [Theory]
        [InlineData(null, null)]
        [InlineData("r", null)]
        [InlineData(null, @"""a"": { ""cells"": 2, ""cell"": 0, ""row"": ""x"" }, ""b"": { ""cells"": 2, ""cell"": 1, ""row"": ""x"" }")]
        [InlineData(null, @"""a"": { ""half"": true }, ""b"": { ""half"": true }")]
        public void Two_on_a_line_stay_level_whichever_label_wraps(string row, string layout) => Sta(() =>
        {
            foreach (bool customizing in new[] { false, true })
            {
                string fields = row == null ? Two : Two.Replace(@"""page"": ""p""", @"""page"": ""p"", ""row"": """ + row + @"""");
                WindowSpec spec = Window(fields, layout, customizing, out PageContext ctx);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                CheckBox a = ctx.Parts.Switches["a"], b = ctx.Parts.Switches["b"];
                double? at = null;
                bool uneven = false;
                foreach (double width in new[] { 900.0, 560, 480, 420 })
                {
                    Lay(page, width);
                    if (In<FieldRow>(page).Single().LineCount > 1)
                        continue;
                    uneven |= Lines(a) != Lines(b);
                    Assert.Equal(Middle(Track(a), page), Middle(Track(b), page), 1);
                    at = at ?? Middle(Track(a), page);
                    Assert.Equal(at.Value, Middle(Track(a), page), 1);
                }
                Assert.True(uneven, customizing ? "customise mode" : "window");
            }
        });

        [Theory]
        [InlineData(@"""row"": ""r"", ", null)]
        [InlineData("", @"""b"": { ""half"": true }, ""n"": { ""half"": true }")]
        [InlineData("", @"""b"": { ""cells"": 2, ""cell"": 0, ""row"": ""x"" }, ""n"": { ""cells"": 2, ""cell"": 1, ""row"": ""x"" }")]
        public void Beside_a_labelled_field_it_stays_at_its_box(string row, string layout) => Sta(() =>
        {
            string fields = @"{ ""key"": ""b"", ""default"": true, ""page"": ""p"", " + row + @"""label"": """ + Long + @""" },
                { ""key"": ""n"", ""default"": 1, ""page"": ""p"", " + row + @"""label"": ""Number"" }";
            foreach (bool customizing in new[] { false, true })
            {
                WindowSpec spec = Window(fields, layout, customizing, out PageContext ctx);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                CheckBox b = ctx.Parts.Switches["b"];
                TextBox box = ctx.Parts.Boxes["n"];
                var lines = new HashSet<int>();
                double? apart = null;
                foreach (double width in new[] { 900.0, 560, 480 })
                {
                    Lay(page, width);
                    Assert.Equal(1, In<FieldRow>(page).Single().LineCount);
                    lines.Add(Lines(b));
                    double now = Middle(box, page) - Middle(Track(b), page);
                    apart = apart ?? now;
                    Assert.Equal(apart.Value, now, 1);
                    Assert.InRange(now, 0, 10);
                }
                Assert.True(lines.Count > 1);
            }
        });
    }
}

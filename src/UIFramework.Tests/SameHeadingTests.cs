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
    /// <summary>Sections the extension declares stay apart, whatever they are called.</summary>
    public class SameHeadingTests : IDisposable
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

        // Scoreboard, and behind it Filter beside Reset.
        private const string Three = @"
            { ""key"": ""a1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Scoreboard"" },
            { ""key"": ""b0"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Filter"" },
            { ""key"": ""b1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Filter"" },
            { ""key"": ""c1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Reset"" }";

        private const string OwnNames = @"{ ""name"": ""Mine"", ""sections"": { ""Scoreboard"": ""Filter"" } }";

        private WindowSpec Window(string fields, string layout = null, string own = null, bool customizing = false)
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "heading-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            _folders.Add(folder);
            string settings = Path.Combine(folder, "settings.json");
            File.WriteAllText(settings, "{}");
            string file = new LayoutFile(settings).Path;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var root = JObject.Parse(layout ?? "{}");
            if (own != null)
                root["language"] = "own:mine";
            File.WriteAllText(file, root.ToString());
            if (own != null)
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(file), "uiframework.lang.mine.json"), own);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [" + fields + @"], ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ],
                ""sections"": [ { ""name"": ""Filter"", ""row"": ""x"" }, { ""name"": ""Reset"", ""row"": ""x"" } ] } }");
            var spec = Entry.SpecFor(schema, settings);
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            Assert.Equal(own == null ? null : "Mine", spec.OwnLanguage?.Name);
            return spec;
        }

        private static List<SectionRun> Runs(WindowSpec spec) => SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order));

        /// <summary>The page as it is drawn, one text per line of sections, each by its name and its heading.</summary>
        private static string[] Lines(WindowSpec spec) =>
            Runs(spec).GroupBy(r => r.Line).Select(l => string.Join(" | ", l.Select(r => $"{r.Id}: {r.Title}"))).ToArray();

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                foreach (T found in In<T>(VisualTreeHelper.GetChild(root, i)))
                    yield return found;
        }

        [Theory]
        [InlineData(OwnNames, null, false)]
        [InlineData(OwnNames, null, true)]
        [InlineData(null, @"{ ""sections"": { ""p"": { ""Scoreboard"": { ""title"": ""Filter"" } } } }", false)]
        [InlineData(null, @"{ ""sections"": { ""p"": { ""Scoreboard"": { ""title"": ""Filter"" } } } }", true)]
        public void Two_the_user_gave_one_name_are_two(string own, string layout, bool customizing) => Sta(() =>
        {
            WindowSpec spec = Window(Three, layout, own, customizing);
            Assert.Equal(new[] { "Scoreboard: Filter", "Filter: Filter | Reset: Reset" }, Lines(spec));
            Assert.Equal(new[] { 1, 2, 1 }, Runs(spec).Select(r => r.Fields.Count));

            var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null));
            page.Measure(new Size(700, double.PositiveInfinity));
            page.Arrange(new Rect(0, 0, 700, page.DesiredSize.Height));
            page.UpdateLayout();
            Assert.Equal(2, In<TextBlock>(page).Count(t => t.Text == "Filter"));
        });

        [Fact]
        public void Nothing_is_reported_as_split_for_a_name_of_the_users()
        {
            // Scoreboard, Reset, Filter: with the user's name the first and the last read the same.
            string fields = @"{ ""key"": ""a1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Scoreboard"" }, { ""key"": ""c1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Reset"" },
                { ""key"": ""b1"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Filter"" }";
            Assert.Equal(Window(fields).Problems, Window(fields, own: OwnNames).Problems);
            // One the extension does split is still named.
            Assert.Contains(Window(fields + @", { ""key"": ""a2"", ""default"": ""x"", ""page"": ""p"", ""section"": ""Scoreboard"" }", own: OwnNames).Problems, p => p.Contains("'Scoreboard'") && p.Contains("split"));
        }

        [Fact]
        public void A_field_the_file_does_not_know_goes_to_its_own_section()
        {
            // The user put Filter on top; b0 came with an update.
            string layout = @"{ ""fields"": { ""b1"": { ""order"": 0 }, ""c1"": { ""order"": 10 }, ""a1"": { ""order"": 20 } } }";
            WindowSpec spec = Window(Three, layout, OwnNames);
            Assert.Equal(new[] { "b0", "b1", "c1", "a1" }, spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order).Select(s => s.Key));
            Assert.Equal(new[] { "Filter: Filter | Reset: Reset", "Scoreboard: Filter" }, Lines(spec));
        }

        [Fact]
        public void A_field_the_file_puts_in_a_section_by_its_heading_is_in_that_section()
        {
            // As files of older versions and ones written by hand have it: the heading, not the name.
            string own = @"{ ""name"": ""Mine"", ""sections"": { ""Filter"": ""Filtre"" } }";
            string layout = @"{ ""fields"": { ""a1"": { ""order"": 0 }, ""b0"": { ""order"": 10 }, ""b1"": { ""order"": 20, ""section"": ""Filtre"" }, ""c1"": { ""order"": 30 } } }";
            Assert.Equal(new[] { "Scoreboard: Scoreboard", "Filter: Filtre | Reset: Reset" }, Lines(Window(Three, layout, own)));
        }
    }
}

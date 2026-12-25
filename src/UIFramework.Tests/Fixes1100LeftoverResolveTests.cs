using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>2.0.0, what was left: a field the user never placed on a page the user sorted, and a range slider whose
    /// default makes it hold whole numbers while its step or limits have a fraction.</summary>
    public class Fixes1100LeftoverResolveTests
    {
        /// <summary>A window with its settings file in a folder of its own, so its layout file is its own too.</summary>
        private static WindowSpec Opened(Schema schema, Action<LayoutFile> layout = null)
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "leftover-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var spec = Entry.SpecFor(schema, Path.Combine(folder, "settings.json"));
            if (layout != null)
            {
                var file = LayoutFile.Load(spec.SettingsPath);
                layout(file);
                file.Save();
            }
            Entry.Prepare(spec, schema);
            return spec;
        }

        /// <summary>A page's fields as it draws them, each with the section it sits in: "b:A".</summary>
        private static string[] Drawn(WindowSpec spec, string pageId) =>
            spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order).Select(s => s.Key + ":" + s.Section).ToArray();

        /// <summary>Whether a section's heading shows more than once on the page.</summary>
        private static bool SplitsASection(WindowSpec spec, string pageId)
        {
            var headings = new List<string>();
            string section = null;
            foreach (var s in spec.ResolvedSettings.Where(x => x.Page == pageId).OrderBy(x => x.Order))
                if (s.Section != null && s.Section != section)
                    headings.Add(section = s.Section);
            return headings.Count != headings.Distinct().Count();
        }

        // ---- A field the user never placed on a page the user sorted ------------------------------------------

        [Fact]
        public void A_field_added_in_an_update_goes_behind_the_one_declared_before_it_on_a_sorted_page()
        {
            // n came with an update, declared after b in section A. The user had put section B above A, so the page holds
            // the orders c 0, d 10, a 20, b 30, and n none.
            string Declared(string first) => @"{ ""host"": ""demo"", ""settings"": [ " + first + @"
                { ""key"": ""a"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""b"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""n"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""c"", ""default"": ""x"", ""page"": ""one"", ""section"": ""B"" },
                { ""key"": ""d"", ""default"": ""x"", ""page"": ""one"", ""section"": ""B"" },
                { ""key"": ""m"", ""default"": ""x"", ""page"": ""one"", ""section"": ""M"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ ""one"" ] } }";
            void Sorted(LayoutFile layout)
            {
                layout.SetField("c", "order", 0);
                layout.SetField("d", "order", 10);
                layout.SetField("a", "order", 20);
                layout.SetField("b", "order", 30);
                layout.SetField("m", "order", 40);
            }
            var spec = Opened(Schema.Parse(Declared("")), Sorted);
            // Before, n kept its place among all settings, 2, and sat between c and d: A and B both showed twice.
            Assert.Equal(new[] { "c:B", "d:B", "a:A", "b:A", "n:A", "m:M" }, Drawn(spec, "one"));
            Assert.False(SplitsASection(spec, "one"));

            // A field declared first, in a section that is not the page's first, goes on top of its own section. Until
            // 3.8.1 it went to the end of it, below the fields it switches.
            spec = Opened(Schema.Parse(Declared(@"{ ""key"": ""f"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },")), Sorted);
            Assert.Equal(new[] { "c:B", "d:B", "f:A", "a:A", "b:A", "n:A", "m:M" }, Drawn(spec, "one"));
            Assert.False(SplitsASection(spec, "one"));
        }

        [Fact]
        public void A_field_given_back_by_Reset_this_field_returns_to_its_own_section_on_a_sorted_page()
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""a"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""b"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""c"", ""default"": ""x"", ""page"": ""one"", ""section"": ""B"" },
                { ""key"": ""d"", ""default"": ""x"", ""page"": ""one"", ""section"": ""B"" },
                { ""key"": ""g"", ""default"": ""x"", ""page"": ""one"", ""section"": ""G"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ ""one"" ] } }");
            // The user dragged b between c and d, where it took section B, and put A below B.
            var spec = Opened(schema, layout =>
            {
                layout.SetField("c", "order", 0);
                layout.SetField("b", "order", 10);
                layout.SetField("b", "section", "B");
                layout.SetField("d", "order", 20);
                layout.SetField("a", "order", 30);
                layout.SetField("g", "order", 40);
            });
            Assert.Equal(new[] { "c:B", "b:B", "d:B", "a:A", "g:G" }, Drawn(spec, "one"));

            // Reset this field takes b's entry away: its own section A again, and no order. Before, it went back to its
            // place among all settings, 1, between c and d, and both headings showed twice.
            spec.Layout.ResetField("b");
            spec.Layout.Save();
            Entry.Prepare(spec, schema);
            Assert.Equal(new[] { "c:B", "d:B", "a:A", "b:A", "g:G" }, Drawn(spec, "one"));
            Assert.False(SplitsASection(spec, "one"));

            // A field without a section sits wherever it lands: behind the field declared before it, in that one's section.
            var plain = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""a"", ""default"": ""x"", ""page"": ""one"", ""section"": ""A"" },
                { ""key"": ""p"", ""default"": ""x"", ""page"": ""one"" },
                { ""key"": ""c"", ""default"": ""x"", ""page"": ""one"", ""section"": ""B"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ ""one"" ] } }");
            spec = Opened(plain, layout => { layout.SetField("c", "order", 0); layout.SetField("a", "order", 10); });
            Assert.Equal(new[] { "c:B", "a:A", "p:" }, Drawn(spec, "one"));
        }

        /// <summary>One setting of a page: "key", "key:Section", with ",tab" and ",row" behind it where given.</summary>
        private static string Field(string key, string section = null, string tab = null, string row = null) =>
            $@"{{ ""key"": ""{key}"", ""default"": ""x"", ""page"": ""one"""
            + (section == null ? "" : $@", ""section"": ""{section}""") + (tab == null ? "" : $@", ""tab"": ""{tab}""")
            + (row == null ? "" : $@", ""row"": ""{row}""") + " }";

        private static Schema OnePage(string window, params string[] fields) =>
            Schema.Parse($@"{{ ""host"": ""demo"", ""settings"": [ {string.Join(", ", fields)} ], ""window"": {{ ""title"": ""Demo"", ""pages"": [ {window} ] }} }}");

        /// <summary>The user's layout: these keys in this order, as the customise mode numbers a page.</summary>
        private static Action<LayoutFile> InOrder(params string[] keys) => layout =>
        {
            for (int i = 0; i < keys.Length; i++)
                layout.SetField(keys[i], "order", i * 10);
        };

        [Fact]
        public void A_switch_an_update_puts_on_top_of_each_section_lands_there_on_a_sorted_page()
        {
            // An update gave every section a switch as its first field and a section of its own to the note, which the user
            // had put into section Y, at its end.
            var schema = OnePage(@"""one""", Field("runT", "T"), Field("note", "T"), Field("runY", "Y"), Field("keyY", "Y"), Field("howY", "Y"),
                Field("runK", "K"), Field("idK", "K"), Field("grid", "G"));
            var spec = Opened(schema, layout =>
            {
                InOrder("keyY", "howY", "note", "idK", "grid")(layout);
                layout.SetField("note", "section", "Y");
            });
            // Before, runY and runK stood below their fields and the new section T at the end of the page.
            Assert.Equal(new[] { "runT:T", "runY:Y", "keyY:Y", "howY:Y", "note:Y", "runK:K", "idK:K", "grid:G" }, Drawn(spec, "one"));
        }

        [Fact]
        public void A_new_section_goes_behind_the_one_declared_before_it_and_not_between_two_side_by_side()
        {
            string[] fields = { Field("a", "A"), Field("n1", "N"), Field("n2", "N"), Field("b", "B"), Field("c", "C") };
            var spec = Opened(OnePage(@"""one""", fields), InOrder("c", "a", "b"));
            Assert.Equal(new[] { "c:C", "a:A", "n1:N", "n2:N", "b:B" }, Drawn(spec, "one"));

            // The user put B beside A: N goes behind both.
            spec = Opened(OnePage(@"""one""", fields), layout =>
            {
                InOrder("a", "b", "c")(layout);
                layout.SetSection("one", "A", "row", "line");
                layout.SetSection("one", "B", "row", "line");
            });
            Assert.Equal(new[] { "a:A", "b:B", "n1:N", "n2:N", "c:C" }, Drawn(spec, "one"));

            // Declared first, it goes above the first section; the field without a heading over it keeps having none.
            spec = Opened(OnePage(@"""one""", Field("n1", "N"), Field("p"), Field("a", "A")), InOrder("p", "a"));
            Assert.Equal(new[] { "p:", "n1:N", "a:A" }, Drawn(spec, "one"));
        }

        [Fact]
        public void A_new_field_does_not_go_between_two_that_share_a_line()
        {
            var spec = Opened(OnePage(@"""one""", Field("a", "A"), Field("n", "A"), Field("b", "A"), Field("c", "A")), layout =>
            {
                InOrder("a", "b", "c")(layout);
                layout.SetField("a", "row", "pair");
                layout.SetField("b", "row", "pair");
            });
            Assert.Equal(new[] { "a:A", "b:A", "n:A", "c:A" }, Drawn(spec, "one"));
        }

        [Fact]
        public void A_new_field_stays_with_its_own_tab_where_two_tabs_have_a_section_of_one_name()
        {
            const string Tabs = @"{ ""id"": ""one"", ""title"": ""One"", ""tabs"": [ { ""id"": ""on"", ""title"": ""On"" }, { ""id"": ""off"", ""title"": ""Off"" } ] }";
            var spec = Opened(OnePage(Tabs, Field("a", "S", "on"), Field("b", "T", "on"), Field("n", "S", "off"), Field("c", "S", "off"), Field("d", "T", "off")),
                InOrder("b", "a", "d", "c"));
            string[] On(string tab) => spec.ResolvedSettings.Where(s => s.TabId == tab).OrderBy(s => s.Order).Select(s => $"{s.Key}:{s.Section}").ToArray();
            Assert.Equal(new[] { "b:T", "a:S" }, On("on"));
            Assert.Equal(new[] { "d:T", "n:S", "c:S" }, On("off"));
        }

        [Fact]
        public void New_fields_change_neither_the_order_the_user_made_nor_the_section_a_field_shows_in()
        {
            var random = new Random(381);
            for (int round = 0; round < 100; round++)
            {
                // Sections one after the other, as a project declares them; some fields without one, some not sorted yet.
                var fields = new List<(string Key, string Section)>();
                int sections = random.Next(1, 5);
                for (int s = 0; s < sections; s++)
                    for (int f = random.Next(1, 4); f > 0; f--)
                        fields.Add(($"k{fields.Count}", random.Next(6) == 0 ? null : $"S{s}"));
                List<string> known = fields.Where(_ => random.Next(3) > 0).Select(f => f.Key).ToList();
                if (known.Count == 0)
                    continue;
                // The user sorts the sections, and the fields within each, whole.
                List<string> sorted = fields.Where(f => known.Contains(f.Key)).GroupBy(f => f.Section ?? "").OrderBy(g => g.Key.Length == 0 ? -1 : random.Next())
                    .SelectMany(g => g.OrderBy(_ => random.Next())).Select(f => f.Key).ToList();

                string[] declared = fields.Select(f => Field(f.Key, f.Section)).ToArray();
                Dictionary<string, string> Shown(WindowSpec spec)
                {
                    string section = null;
                    return spec.ResolvedSettings.Where(s => s.Page == "one").OrderBy(s => s.Order).ToDictionary(s => s.Key, s => section = s.Section ?? section);
                }
                var old = Opened(OnePage(@"""one""", fields.Where(f => known.Contains(f.Key)).Select(f => Field(f.Key, f.Section)).ToArray()), InOrder(sorted.ToArray()));
                var updated = Opened(OnePage(@"""one""", declared), InOrder(sorted.ToArray()));
                string at = $"round {round}: {string.Join(" ", fields)} | sorted {string.Join(" ", sorted)} | drawn {string.Join(" ", Drawn(updated, "one"))}";

                Assert.True(sorted.SequenceEqual(updated.ResolvedSettings.Where(s => known.Contains(s.Key)).OrderBy(s => s.Order).Select(s => s.Key)), at);
                Assert.False(SplitsASection(updated, "one"), at);
                Dictionary<string, string> was = Shown(old), now = Shown(updated);
                Assert.True(known.All(k => was[k] == now[k]), at);
            }
        }

        // ---- The declaration check ------------------------------------------------------------------------------

        /// <summary>What the red "i" names for these settings.</summary>
        private static List<string> Problems(string settings)
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [ " + settings + @" ] }");
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            return spec.Problems.ToList();
        }

        [Fact]
        public void A_range_slider_with_a_whole_default_and_a_fraction_in_its_step_or_limits_is_named()
        {
            // The default 1 makes a slider of whole numbers. On a grid of 0.5 its places 0.5 and 1.5 were saved as 0 and
            // 2, the same as their neighbours, and nothing said why.
            Assert.Contains("'x' has the step 0.5, but its default 1 is a whole number, so the slider holds whole numbers and saves"
                + " a place between two of them rounded. Write the default as 1.0 for a slider of decimals.",
                Problems(@"{ ""key"": ""x"", ""default"": 1, ""kind"": ""slider"", ""min"": 0, ""max"": 2, ""step"": 0.5 }"));
            Assert.Contains(Problems(@"{ ""key"": ""x"", ""default"": 1, ""kind"": ""slider"", ""min"": 0.5, ""max"": 3 }"),
                p => p.StartsWith("'x' has the minimum 0.5, but its default 1 is a whole number", StringComparison.Ordinal));
            Assert.Contains(Problems(@"{ ""key"": ""x"", ""default"": 1, ""kind"": ""slider"", ""min"": 0, ""max"": 2.5 }"),
                p => p.StartsWith("'x' has the maximum 2.5, but its default 1 is a whole number", StringComparison.Ordinal));

            // A default with a decimal makes a slider of decimals, whole limits and steps fit whole numbers, and a slider
            // over stops stores the stop's value.
            Assert.DoesNotContain(Problems(@"{ ""key"": ""x"", ""default"": 1.0, ""kind"": ""slider"", ""min"": 0, ""max"": 2, ""step"": 0.5 }"),
                p => p.StartsWith("'x'", StringComparison.Ordinal));
            Assert.DoesNotContain(Problems(@"{ ""key"": ""x"", ""default"": 2, ""kind"": ""slider"", ""min"": 0, ""max"": 10, ""step"": 2.0 }"),
                p => p.StartsWith("'x'", StringComparison.Ordinal));
            Assert.DoesNotContain(Problems(@"{ ""key"": ""x"", ""default"": 1, ""kind"": ""slider"", ""options"": [ 0.5, 1, 1.5 ] }"),
                p => p.StartsWith("'x'", StringComparison.Ordinal));
        }
    }
}

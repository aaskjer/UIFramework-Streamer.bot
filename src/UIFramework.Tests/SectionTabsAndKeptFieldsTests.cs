using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.2.0: a section of the same name on two tabs is two sections in the layout file, a field goes into
    /// another section or a new one by its menu, and a section can keep its fields while it moves as a whole.</summary>
    public class SectionTabsAndKeptFieldsTests : IDisposable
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

        private string Folder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "kept-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            _folders.Add(folder);
            return folder;
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        /// <summary>BsA's shape: a page with two tabs that both have a "Discord" section (declared one into the other),
        /// and a General page whose "SteamGrid DB" section keeps its fields.</summary>
        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""g1"", ""default"": ""x"", ""page"": ""general"", ""section"": ""General"" },
            { ""key"": ""g0"", ""default"": ""x"", ""page"": ""general"", ""section"": ""General"" },
            { ""key"": ""k1"", ""default"": """", ""page"": ""general"", ""section"": ""SteamGrid DB"", ""label"": ""Api Key"" },
            { ""key"": ""k2"", ""default"": """", ""page"": ""general"", ""section"": ""SteamGrid DB"" },
            { ""key"": ""k3"", ""default"": """", ""page"": ""general"", ""section"": ""SteamGrid DB"" },
            { ""key"": ""g2"", ""default"": ""x"", ""page"": ""general"", ""section"": ""Other"" },
            { ""key"": ""top"", ""default"": ""x"", ""page"": ""bc"", ""tab"": ""platforms"" },
            { ""key"": ""d1"", ""default"": """", ""page"": ""bc"", ""tab"": ""platforms"", ""section"": ""Discord"" },
            { ""key"": ""o1"", ""default"": """", ""page"": ""bc"", ""tab"": ""offline"", ""section"": ""Discord"", ""label"": ""Channel ID"" },
            { ""key"": ""s1"", ""default"": """", ""page"": ""bc"", ""tab"": ""platforms"", ""section"": ""Stoat"" },
            { ""key"": ""o2"", ""default"": """", ""page"": ""bc"", ""tab"": ""offline"", ""section"": ""Later"" },
            { ""key"": ""y1"", ""default"": """", ""page"": ""bc"", ""tab"": ""platforms"", ""section"": ""YouTube"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""general"", ""title"": ""General"" },
              { ""id"": ""bc"", ""title"": ""Broadcaster"", ""tabs"": [ { ""id"": ""platforms"", ""title"": ""Platforms"" }, { ""id"": ""offline"", ""title"": ""Offline"" } ] } ],
              ""sections"": [ { ""name"": ""SteamGrid DB"", ""keepFields"": true } ] } }";

        private WindowSpec Window(out Schema schema, bool customizing = true, Action<LayoutFile> before = null, string json = SchemaJson)
        {
            schema = Schema.Parse(json);
            string settings = Path.Combine(Folder(), "settings.json");
            if (before != null)
            {
                var layout = LayoutFile.Load(settings);
                before(layout);
                layout.Save();
            }
            var spec = Entry.SpecFor(schema, settings);
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        /// <summary>Saves what a move wrote and resolves again, as the window does after every change.</summary>
        private static void Again(WindowSpec spec, Schema schema)
        {
            spec.Layout.Save();
            spec.Layout = null;
            Entry.Prepare(spec, schema);
        }

        /// <summary>A page as it is drawn: one text per line of sections, tab after tab.</summary>
        private static string[] Lines(WindowSpec spec, string pageId)
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order));
            return runs.GroupBy(r => r.Line).Select(l => string.Join("|", l.Select(r => r.Title ?? "-"))).ToArray();
        }

        private static string[] Order(WindowSpec spec, string pageId) =>
            spec.ResolvedSettings.Where(s => s.Page == pageId && s.Key[0] != '~').OrderBy(s => s.Order).Select(s => s.Key).ToArray();

        private static Setting Field(WindowSpec spec, string key) => spec.ResolvedSettings.First(s => s.Key == key);

        private static JToken Sections(WindowSpec spec) => spec.Layout.Root["sections"];

        private static MenuItem Entry_(ContextMenu menu, string text) => menu.Items.OfType<MenuItem>().FirstOrDefault(i => (string)i.Header == text);

        private static ContextMenu FieldMenu(WindowSpec spec, string key, string pageId) =>
            ((Border)Customize.Wrap(Context(spec), Field(spec, key), new TextBlock(), pageId)).ContextMenu;

        private static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        // ---- Two sections of one name on two tabs --------------------------------------------------------------

        [Fact]
        public void Each_tab_has_its_own_sections_even_where_the_fields_are_declared_in_turn()
        {
            var spec = Window(out _);
            Assert.Equal(new[] { "-", "Discord", "Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "bc").OrderBy(s => s.Order));
            Assert.Equal(new[] { "platforms", "platforms", "platforms", "platforms", "offline", "offline" }, runs.Select(r => r.Tab).ToArray());
            // The lines of a page with tabs, in the order the fields are given.
            var fields = spec.ResolvedSettings.Where(s => s.Page == "bc").OrderBy(s => s.Order).ToList();
            List<int> lines = Customize.Lines(fields);
            Assert.NotEqual(lines[fields.FindIndex(f => f.Key == "d1")], lines[fields.FindIndex(f => f.Key == "o1")]);
            Assert.Equal(new[] { 0, 1, 4, 2, 5, 3 }, lines.ToArray());
        }

        [Fact]
        public void A_section_beside_Discord_stays_there_though_the_other_tab_has_a_Discord_on_its_own()
        {
            var spec = Window(out var schema);
            Assert.True(Customize.PlaceSection(Context(spec), "bc", "s1", "d1", before: false, beside: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Discord|Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
            JToken platforms = Sections(spec)["bc/platforms"];
            Assert.NotNull((string)platforms["Discord"]["row"]);
            Assert.Equal((string)platforms["Discord"]["row"], (string)platforms["Stoat"]["row"]);
            // The Discord of the other tab stands alone and has no entry; nothing is kept by the page alone.
            Assert.Null(Sections(spec)["bc/offline"]);
            Assert.Null(Sections(spec)["bc"]);
            Assert.Null(Field(spec, "o1").SectionRow);

            // And back on a line of its own: only the width of both is left, and nothing once they have the whole line.
            Assert.True(Customize.SideSection(Context(spec), "bc", "s1", alone: true));
            Again(spec, schema);
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""bc/platforms"": { ""Discord"": { ""half"": true }, ""Stoat"": { ""half"": true, ""column"": 1 } } }"), Sections(spec)));
            Assert.True(Customize.HalveSection(Context(spec), "bc", "s1", false));
            Assert.True(Customize.HalveSection(Context(spec), "bc", "d1", false));
            Again(spec, schema);
            Assert.Null(Sections(spec));
        }

        [Fact]
        public void What_a_file_kept_by_the_page_alone_goes_to_the_section_of_that_name_on_each_tab()
        {
            void Old(LayoutFile layout)
            {
                layout.SetSection("bc", "Discord", "row", "r");
                layout.SetSection("bc", "Stoat", "row", "r");
            }
            // Outside the customise mode it reads as before: every Discord of the page.
            var shown = Window(out _, customizing: false, before: Old);
            Assert.Equal(new[] { "-", "Discord|Stoat", "YouTube", "Discord", "Later" }, Lines(shown, "bc"));
            Assert.Equal("r", Field(shown, "o1").SectionRow);
            Assert.Equal("r", (string)Sections(shown)["bc"]["Discord"]["row"]);

            // The customise mode hands it to each tab's section, which can then be changed alone.
            var spec = Window(out var schema, before: Old);
            Assert.Null(Sections(spec)["bc"]);
            Assert.Equal("r", (string)Sections(spec)["bc/platforms"]["Discord"]["row"]);
            Assert.Equal("r", (string)Sections(spec)["bc/platforms"]["Stoat"]["row"]);
            Assert.Equal("r", (string)Sections(spec)["bc/offline"]["Discord"]["row"]);
            Assert.True(Customize.SideSection(Context(spec), "bc", "s1", alone: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Discord", "Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
            // Both keep the width they had beside each other, and no row is left behind.
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""bc/platforms"": { ""Discord"": { ""half"": true }, ""Stoat"": { ""half"": true, ""column"": 1 } } }"), Sections(spec)));

            // A tab's own entry wins over the page's.
            var layoutFile = new LayoutFile(Path.Combine(Folder(), "settings.json"));
            layoutFile.SetSection("bc", "Discord", "row", "page");
            layoutFile.SetSection("bc", "offline", "Discord", "row", "tab");
            Assert.Equal("tab", layoutFile.SectionOf("bc", "offline", "Discord").Row);
            Assert.Equal("page", layoutFile.SectionOf("bc", "platforms", "Discord").Row);
            layoutFile.SectionToTabs("bc", "Discord", new[] { "platforms", "offline" });
            Assert.Equal("tab", layoutFile.SectionOf("bc", "offline", "Discord").Row);
            Assert.Equal("page", layoutFile.SectionOf("bc", "platforms", "Discord").Row);
            Assert.Null(layoutFile.SectionOf("bc", "Discord"));
            layoutFile.ResetSection("bc", "offline", "Discord");
            Assert.Null(layoutFile.SectionOf("bc", "offline", "Discord"));
        }

        [Fact]
        public void A_section_stays_on_its_tab()
        {
            var spec = Window(out _);
            var ctx = Context(spec);
            // The last one of a tab goes no further down, the first one of the next no further up or beside it.
            Assert.False(Customize.StepSection(ctx, "bc", "y1", 1));
            Assert.False(Customize.StepSection(ctx, "bc", "o1", -1));
            Assert.False(Customize.SideSection(ctx, "bc", "o1", alone: false));
            Assert.False(Customize.PlaceSection(ctx, "bc", "o2", "d1", before: false, beside: true));
            Assert.True(Customize.StepSection(ctx, "bc", "o2", -1));
        }

        [Fact]
        public void The_declared_layout_has_each_tabs_sections_and_what_keeps_its_fields()
        {
            var spec = Window(out _, customizing: false);
            JToken sections = spec.DeclaredLayout["sections"];
            Assert.Equal("Discord", (string)sections["bc/platforms"]["Discord"]["name"]);
            Assert.Equal("Discord", (string)sections["bc/offline"]["Discord"]["name"]);
            Assert.Null(sections["bc"]);
            Assert.True((bool)sections["general"]["SteamGrid DB"]["keepFields"]);
            Assert.False((bool)sections["general"]["Other"]["keepFields"]);
        }

        // ---- A section that keeps its fields ----------------------------------------------------------------------

        [Fact]
        public void The_window_and_the_host_block_declare_a_section_that_keeps_its_fields()
        {
            var json = new UiWindow("T").Section("SteamGrid DB", keepFields: true).Section("IGDB access", "source=igdb").ToJson();
            Assert.True((bool)json["sections"][0]["keepFields"]);
            Assert.Null(json["sections"][1]["keepFields"]);

            var spec = Window(out _);
            Assert.True(Field(spec, "k1").SectionKeepsFields);
            Assert.False(Field(spec, "g2").SectionKeepsFields);
            Assert.DoesNotContain(spec.Problems, p => p.Contains("keeps its fields"));

            var wrong = Window(out _, json: SchemaJson.Replace(@"{ ""name"": ""SteamGrid DB"", ""keepFields"": true }", @"{ ""name"": ""SteamGrid"", ""keepFields"": true }"));
            Assert.Contains(wrong.Problems, p => p.Contains("'SteamGrid' keeps its fields"));
            Assert.False(Field(wrong, "k1").SectionKeepsFields);
        }

        [Fact]
        public void A_field_of_a_section_that_keeps_its_fields_moves_only_within_it() => Sta(() =>
        {
            var spec = Window(out var schema);
            ContextMenu first = FieldMenu(spec, "k1", "general");
            Assert.Null(Entry_(first, Text.T("cust.moveTo")));
            Assert.Null(Entry_(first, Text.T("cust.moveToSection")));
            Assert.False(Entry_(first, Text.T("cust.staysSection", "SteamGrid DB")).IsEnabled);
            // Not up out of it, but down within it.
            Assert.False(Entry_(first, Text.T("cust.moveUp")).IsEnabled);
            Assert.True(Entry_(first, Text.T("cust.moveDown")).IsEnabled);
            Assert.False(Entry_(FieldMenu(spec, "k3", "general"), Text.T("cust.moveDown")).IsEnabled);
            Click(Entry_(first, Text.T("cust.moveDown")));
            Again(spec, schema);
            Assert.Equal(new[] { "g1", "g0", "k2", "k1", "k3", "g2" }, Order(spec, "general"));
            Assert.Equal("SteamGrid DB", Field(spec, "k1").SectionId);

            // And no other field goes into it: not by a step, not by the menu, not by a name.
            ContextMenu other = FieldMenu(spec, "g2", "general");
            Assert.False(Entry_(other, Text.T("cust.moveUp")).IsEnabled);
            MenuItem into = Entry_(other, Text.T("cust.moveToSection"));
            Assert.False(into.Items.OfType<MenuItem>().First(i => (string)i.Header == "SteamGrid DB").IsEnabled);
            Assert.True(into.Items.OfType<MenuItem>().First(i => (string)i.Header == "General").IsEnabled);
            Assert.False(Customize.PutInSection(Context(spec), "general", "g2", "SteamGrid DB"));
            Assert.False(Customize.PutInSection(Context(spec), "general", "k1", "Elsewhere"));
            // The section itself still moves.
            Assert.True(Customize.StepSection(Context(spec), "general", "k2", 1));
        });

        [Fact]
        public void The_heading_menu_binds_the_fields_and_lets_them_go_again() => Sta(() =>
        {
            var spec = Window(out var schema);
            MenuItem Keep(string head)
            {
                SectionRun run = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "general").OrderBy(s => s.Order)).First(r => r.Fields[0].Key == head);
                var heading = (Border)Customize.WrapHeading(Context(spec), run, new TextBlock { Text = run.Title }, "general");
                return heading.ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.keepFields"));
            }
            Assert.True(Keep("k1").IsChecked);
            Assert.False(Keep("g2").IsChecked);

            // What the extension declares is let go of in the layout file; taken back, the entry goes.
            Click(Keep("k1"));
            Again(spec, schema);
            Assert.False(Field(spec, "k1").SectionKeepsFields);
            Assert.False((bool)Sections(spec)["general"]["SteamGrid DB"]["keepFields"]);
            Assert.NotNull(Entry_(FieldMenu(spec, "k1", "general"), Text.T("cust.moveTo")));
            Click(Keep("k1"));
            Again(spec, schema);
            Assert.True(Field(spec, "k1").SectionKeepsFields);
            Assert.Null(Sections(spec));

            // A section of the user's: bound in the file, and *Reset this section* lets go of it.
            Click(Keep("g2"));
            Again(spec, schema);
            Assert.True(Field(spec, "g2").SectionKeepsFields);
            Assert.True((bool)Sections(spec)["general"]["Other"]["keepFields"]);

            // It goes along to another page, onto the tab it lands on there.
            Assert.True(Customize.MoveSectionToPage(Context(spec), "general", "g2", "bc"));
            Again(spec, schema);
            Assert.Equal("platforms", Field(spec, "g2").TabId);
            Assert.True(Field(spec, "g2").SectionKeepsFields);
            Assert.True((bool)Sections(spec)["bc/platforms"]["Other"]["keepFields"]);
            Assert.Null(Sections(spec)["general"]);
            spec.Layout.ResetSection("bc", "platforms", "Other");
            Again(spec, schema);
            Assert.False(Field(spec, "g2").SectionKeepsFields);
        });

        // ---- Into another section, or a new one ----------------------------------------------------------------------

        [Fact]
        public void A_field_goes_into_a_new_section_and_an_emptied_one_comes_back_by_its_name()
        {
            var spec = Window(out var schema);
            // A new one, under the section the field was in.
            Assert.True(Customize.PutInSection(Context(spec), "general", "g1", "Extras"));
            Again(spec, schema);
            Assert.Equal(new[] { "g0", "g1", "k1", "k2", "k3", "g2" }, Order(spec, "general"));
            Assert.Equal(new[] { "General", "Extras", "SteamGrid DB", "Other" }, Lines(spec, "general"));
            Assert.Equal("Extras", Field(spec, "g1").SectionId);

            // Into one that is there: to its end. General is left without a field.
            Assert.True(Customize.PutInSection(Context(spec), "general", "g0", "Extras"));
            Again(spec, schema);
            Assert.Equal(new[] { "Extras", "SteamGrid DB", "Other" }, Lines(spec, "general"));
            Assert.Equal(new[] { "g1", "g0", "k1", "k2", "k3", "g2" }, Order(spec, "general"));

            // Its name, in any case, brings it back as declared.
            Assert.True(Customize.PutInSection(Context(spec), "general", "g1", "general"));
            Again(spec, schema);
            Assert.Equal("General", Field(spec, "g1").SectionId);
            Assert.Equal(new[] { "Extras", "General", "SteamGrid DB", "Other" }, Lines(spec, "general"));

            // Where it is already, nothing; an empty name neither.
            Assert.False(Customize.PutInSection(Context(spec), "general", "g1", "General"));
            Assert.False(Customize.PutInSection(Context(spec), "general", "g1", "  "));
        }

        [Fact]
        public void On_a_page_with_tabs_a_field_goes_into_a_section_of_its_own_tab()
        {
            var spec = Window(out var schema);
            // "Later" is on the other tab: on this one it is a new section, under Discord.
            Assert.True(Customize.PutInSection(Context(spec), "bc", "d1", "Later"));
            Again(spec, schema);
            Assert.Equal("platforms", Field(spec, "d1").TabId);
            Assert.Equal(new[] { "-", "Later", "Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
            // Discord of the offline tab keeps its field.
            Assert.Equal("Discord", Field(spec, "o1").SectionId);
        }

        // ---- To a tab ------------------------------------------------------------------------------------------------

        private static MenuItem MoveMenu(WindowSpec spec, string head, string pageId)
        {
            SectionRun run = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order)).First(r => r.Fields[0].Key == head);
            return Entry_(((Border)Customize.WrapHeading(Context(spec), run, new TextBlock { Text = run.Title }, pageId)).ContextMenu, Text.T("cust.moveTo"));
        }

        private static MenuItem Sub(MenuItem menu, string text) => menu.Items.OfType<MenuItem>().First(i => (string)i.Header == text);

        [Fact]
        public void The_menus_offer_the_tabs_of_a_page() => Sta(() =>
        {
            var spec = Window(out var schema);
            foreach (MenuItem move in new[] { MoveMenu(spec, "s1", "bc"), Entry_(FieldMenu(spec, "s1", "bc"), Text.T("cust.moveTo")) })
            {
                Assert.Empty(Sub(move, "General").Items);
                Assert.True(Sub(move, "General").IsEnabled);
                Assert.True(Sub(move, "Broadcaster").IsEnabled);      // its own page: the other tab is on it
                Assert.False(Sub(Sub(move, "Broadcaster"), "Platforms").IsEnabled);
                Assert.True(Sub(Sub(move, "Broadcaster"), "Offline").IsEnabled);
            }
            Assert.False(Sub(MoveMenu(spec, "g2", "general"), "General").IsEnabled);

            Click(Sub(Sub(MoveMenu(spec, "s1", "bc"), "Broadcaster"), "Offline"));
            Assert.Equal("offline", spec.ShownTabs["bc"]);
            Again(spec, schema);
            Assert.Equal("offline", Field(spec, "s1").TabId);
            Assert.Equal(new[] { "-", "Discord", "YouTube", "Discord", "Later", "Stoat" }, Lines(spec, "bc"));

            // Back to where the project has it: the file names no tab any more.
            Click(Sub(Sub(MoveMenu(spec, "s1", "bc"), "Broadcaster"), "Platforms"));
            Again(spec, schema);
            Assert.Equal("platforms", Field(spec, "s1").TabId);
            Assert.Null(spec.Layout.Field("s1").Tab);
        });

        [Fact]
        public void A_section_goes_to_a_tab_of_another_page_and_the_rail_takes_the_first() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "general", "k1", "bc", "offline"));
            Again(spec, schema);
            Assert.All(new[] { "k1", "k2", "k3" }, k => Assert.Equal("offline", Field(spec, k).TabId));
            Assert.True(Field(spec, "k1").SectionKeepsFields);
            Assert.Equal("offline", (string)LayoutDefault.Of(spec, "en")["fields"]["k1"]["tab"]);
            // On to a page without tabs: the tab goes out of the file.
            Assert.True(Customize.MoveSectionToPage(Context(spec), "bc", "k1", "general"));
            Again(spec, schema);
            Assert.Null(spec.Layout.Field("k1").Tab);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "general", "k1", "bc"));
            Again(spec, schema);
            Assert.Equal("platforms", Field(spec, "k1").TabId);
            // Nowhere to go: the tab it is on.
            Assert.False(Customize.MoveSectionToPage(Context(spec), "bc", "k1", "bc", "platforms"));
        });

        [Fact]
        public void A_section_joins_the_one_of_its_name_on_the_tab() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "bc", "d1", "bc", "offline"));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
            Assert.Equal(new[] { "o1", "d1" }, SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "bc").OrderBy(s => s.Order))
                .Single(r => r.Title == "Discord").Fields.Select(f => f.Key).ToArray());
        });

        [Fact]
        public void An_emptied_tab_can_be_filled_again_and_an_unknown_one_is_not_read() => Sta(() =>
        {
            var spec = Window(out var schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "bc", "o1", "bc", "platforms"));
            Again(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "bc", "o2", "bc", "platforms"));
            Again(spec, schema);
            Assert.Equal(new[] { "platforms" }, spec.Pages.First(p => p.Id == "bc").Tabs.Select(t => t.Id).ToArray());
            Click(Sub(Sub(MoveMenu(spec, "o2", "bc"), "Broadcaster"), "Offline"));
            Again(spec, schema);
            Assert.Equal("offline", Field(spec, "o2").TabId);
            spec.Layout.SetField("o2", "tab", "gone");
            Again(spec, schema);
            Assert.Equal("offline", Field(spec, "o2").TabId);
        });

        [Fact]
        public void The_field_menu_offers_the_sections_of_its_tab_and_a_new_one() => Sta(() =>
        {
            var spec = Window(out var schema);
            MenuItem into = Entry_(FieldMenu(spec, "d1", "bc"), Text.T("cust.moveToSection"));
            string[] offered = into.Items.OfType<MenuItem>().Select(i => (string)i.Header).ToArray();
            Assert.Equal(new[] { "Stoat", "YouTube", Text.T("cust.newSection") }, offered);
            Click(into.Items.OfType<MenuItem>().First(i => (string)i.Header == "YouTube"));
            Again(spec, schema);
            Assert.Equal("YouTube", Field(spec, "d1").SectionId);
            Assert.Equal(new[] { "-", "Stoat", "YouTube", "Discord", "Later" }, Lines(spec, "bc"));
        });
    }
}

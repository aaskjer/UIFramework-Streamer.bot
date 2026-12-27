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
    /// <summary>The customise mode moves a whole section and puts sections side by side, and the names given in it go
    /// into a language of the user's own, a file next to the layout file that the language picker lists.</summary>
    public class SectionsAndOwnLanguageTests : IDisposable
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
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "sections-" + Guid.NewGuid().ToString("N"));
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

        /// <summary>A field before the first heading, three sections on the Game page, one on a second page, and a
        /// group in the rail.</summary>
        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""top"", ""default"": ""x"", ""page"": ""game"" },
            { ""key"": ""a1"", ""default"": true, ""page"": ""game"", ""section"": ""Time reminder"", ""label"": ""Remind"" },
            { ""key"": ""a2"", ""default"": 30, ""page"": ""game"", ""section"": ""Time reminder"" },
            { ""key"": ""b1"", ""default"": true, ""page"": ""game"", ""section"": ""Hints"", ""label"": ""Use hints"" },
            { ""key"": ""b2"", ""default"": 3, ""page"": ""game"", ""section"": ""Hints"" },
            { ""key"": ""b3"", ""default"": 75, ""page"": ""game"", ""section"": ""Hints"" },
            { ""key"": ""c1"", ""default"": false, ""page"": ""game"", ""section"": ""Blitz round"" },
            { ""key"": ""w1"", ""default"": ""x"", ""page"": ""words"", ""section"": ""Lists"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""game"", ""title"": ""Game"" }, { ""id"": ""words"", ""title"": ""Words"" } ],
              ""groups"": [ { ""id"": ""play"", ""title"": ""Play"", ""pages"": [ ""game"" ] } ] } }";

        private WindowSpec Window(out Schema schema, bool customizing = true, string json = SchemaJson, Action<string> before = null)
        {
            schema = Schema.Parse(json);
            string settings = Path.Combine(Folder(), "settings.json");
            before?.Invoke(settings);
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

        /// <summary>The Game page as it is drawn: one text per line of sections, "Time reminder|Hints".</summary>
        private static string[] Lines(WindowSpec spec, string pageId = "game")
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order));
            return runs.GroupBy(r => r.Line).Select(l => string.Join("|", l.Select(r => r.Title ?? "-"))).ToArray();
        }

        // ---- Sections as the page draws them ---------------------------------------------------------------

        [Fact]
        public void A_page_is_its_sections_one_to_a_line_until_the_layout_names_a_row()
        {
            var spec = Window(out var schema);
            Assert.Equal(new[] { "-", "Time reminder", "Hints", "Blitz round" }, Lines(spec));
            Assert.All(SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "game").OrderBy(s => s.Order)), r => Assert.Equal(1, r.Columns));

            spec.Layout.SetSection("game", "Time reminder", "row", "r");
            spec.Layout.SetSection("game", "Hints", "row", "r");
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder|Hints", "Blitz round" }, Lines(spec));
            Assert.Equal("r", spec.ResolvedSettings.First(s => s.Key == "b2").SectionRow);
            // A row only one section names is a line of its own.
            spec.Layout.SetSection("game", "Hints", "row", null);
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder", "Hints", "Blitz round" }, Lines(spec));
        }

        [Fact]
        public void Beside_another_section_fewer_fields_share_a_line()
        {
            Assert.Equal(3, SchemaPage.NumbersPerLine(1));
            Assert.Equal(2, SchemaPage.NumbersPerLine(2));
            Assert.Equal(1, SchemaPage.NumbersPerLine(3));
            Assert.Equal(2, SchemaPage.SwitchesPerLine(1));
            Assert.Equal(1, SchemaPage.SwitchesPerLine(2));

            Setting N(string key, string section, string row) => new Setting { Key = key, Kind = "int", Section = section, SectionId = section, SectionRow = row };
            var alone = new[] { N("a", "A", null), N("b", "A", null), N("c", "A", null), N("d", "B", null) };
            Assert.Equal(new[] { 0, 0, 0, 1 }, Customize.Lines(alone));
            var beside = new[] { N("a", "A", "r"), N("b", "A", "r"), N("c", "A", "r"), N("d", "B", "r") };
            Assert.Equal(new[] { 0, 0, 1, 2 }, Customize.Lines(beside));
        }

        [Fact]
        public void Sections_side_by_side_are_columns_of_one_grid() => Sta(() =>
        {
            var spec = Window(out var schema, customizing: false, before: settings =>
            {
                var layout = LayoutFile.Load(settings);
                layout.SetSection("game", "Time reminder", "row", "r");
                layout.SetSection("game", "Hints", "row", "r");
                layout.Save();
            });
            var page = (StackPanel)((ScrollViewer)spec.Pages.First(p => p.Id == "game").Build(Context(spec))).Content;
            var columns = page.Children.OfType<Grid>().Single(g => g.Children.OfType<StackPanel>().Count() == 2);
            var titles = columns.Children.OfType<StackPanel>().Select(c => ((TextBlock)c.Children[0]).Text).ToArray();
            Assert.Equal(new[] { "Time reminder", "Hints" }, titles);
            // Both headings at one height, and the third section under the two, on the page itself.
            Assert.Equal(((TextBlock)((StackPanel)columns.Children[0]).Children[0]).Margin, ((TextBlock)((StackPanel)columns.Children[1]).Children[0]).Margin);
            Assert.Contains(page.Children.OfType<TextBlock>(), t => t.Text == "Blitz round");
            Assert.True(page.Children.IndexOf(columns) < page.Children.IndexOf(page.Children.OfType<TextBlock>().First(t => t.Text == "Blitz round")));

            // Too narrow for two columns, they go under each other; with room again, back beside each other.
            void Wide(double width)
            {
                page.Children.Remove(columns);
                var host = new Border { Child = columns, Width = width };
                host.Measure(new Size(width, 2000));
                host.Arrange(new Rect(0, 0, width, 2000));
                host.UpdateLayout();
                host.Child = null;
            }
            Wide(700);
            Assert.Equal(3, columns.ColumnDefinitions.Count);
            Wide(300);
            Assert.Equal(2, columns.RowDefinitions.Count);
            Assert.Empty(columns.ColumnDefinitions);
            Wide(700);
            Assert.Equal(3, columns.ColumnDefinitions.Count);
        });

        [Fact]
        public void A_locked_window_draws_its_sections_as_declared()
        {
            string locked = SchemaJson.Replace(@"""title"": ""Demo"",", @"""title"": ""Demo"", ""locked"": true,");
            var spec = Window(out var schema, customizing: false, json: locked, before: settings =>
            {
                var layout = LayoutFile.Load(settings);
                layout.SetSection("game", "Time reminder", "row", "r");
                layout.SetSection("game", "Hints", "row", "r");
                layout.SetSection("game", "Hints", "title", "Mine");
                layout.Save();
            });
            Assert.True(spec.Locked);
            Assert.Equal(new[] { "-", "Time reminder", "Hints", "Blitz round" }, Lines(spec));
        }

        // ---- The layout file's sections --------------------------------------------------------------------

        [Fact]
        public void The_layout_file_keeps_a_section_by_page_and_declared_name()
        {
            var layout = new LayoutFile(Path.Combine(Folder(), "settings.json"));
            Assert.Null(layout.SectionOf("game", "Hints"));
            layout.SetSection("game", "Hints", "row", "r");
            layout.SetSection("game", "Hints", "title", "Tipps");
            Assert.Equal("r", layout.SectionOf("game", "Hints").Row);
            Assert.Equal("Tipps", layout.SectionOf("game", "Hints").Title);
            Assert.Null(layout.SectionOf("words", "Hints"));
            Assert.Equal(1, layout.ChangeCount);
            layout.Save();
            Assert.Equal("r", (string)JObject.Parse(File.ReadAllText(layout.Path))["sections"]["game"]["Hints"]["row"]);

            // Taken back one by one, nothing of it stays in the file.
            layout.SetSection("game", "Hints", "row", null);
            Assert.Null(layout.SectionOf("game", "Hints").Row);
            layout.ResetSection("game", "Hints");
            Assert.Null(layout.Root["sections"]);
            Assert.Equal(0, layout.ChangeCount);

            layout.SetSection("game", "Hints", "row", "r");
            layout.ResetLayout();
            Assert.Null(layout.SectionOf("game", "Hints"));
            // A value of the wrong type reads as not set.
            layout.Root["sections"] = JObject.Parse(@"{ ""game"": { ""Hints"": { ""row"": 3 }, ""Other"": ""x"" } }");
            Assert.Null(layout.SectionOf("game", "Hints").Row);
            Assert.Null(layout.SectionOf("game", "Other"));
        }

        // ---- Moving a section ------------------------------------------------------------------------------

        [Fact]
        public void A_section_dropped_at_the_side_of_another_stands_beside_it()
        {
            var spec = Window(out var schema);
            // Hints (by its first field) onto the right edge of Time reminder: after it, on its line.
            Assert.True(Customize.PlaceSection(Context(spec), "game", "b1", "a1", before: false, beside: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder|Hints", "Blitz round" }, Lines(spec));
            Assert.Equal(spec.Layout.SectionOf("game", "Time reminder").Row, spec.Layout.SectionOf("game", "Hints").Row);
            Assert.NotNull(spec.Layout.SectionOf("game", "Hints").Row);

            // The third one onto the left edge of the first: in front of both.
            Assert.True(Customize.PlaceSection(Context(spec), "game", "c1", "a1", before: true, beside: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Blitz round|Time reminder|Hints" }, Lines(spec));
            Assert.Equal(new[] { "top", "c1", "a1", "a2", "b1", "b2", "b3" }, spec.ResolvedSettings.Where(s => s.Page == "game").OrderBy(s => s.Order).Select(s => s.Key).ToArray());

            // Where it is already: nothing written.
            Assert.False(Customize.PlaceSection(Context(spec), "game", "c1", "a1", before: true, beside: true));
            Assert.False(Customize.PlaceSection(Context(spec), "game", "c1", "c1", before: true, beside: true));
        }

        [Fact]
        public void A_section_dropped_above_or_below_another_gets_a_line_of_its_own()
        {
            var spec = Window(out var schema);
            Customize.PlaceSection(Context(spec), "game", "b1", "a1", before: false, beside: true);
            Again(spec, schema);
            // Below Time reminder, which shares its line with Hints: below that whole line.
            Assert.True(Customize.PlaceSection(Context(spec), "game", "c1", "a1", before: true, beside: false));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Blitz round", "Time reminder|Hints" }, Lines(spec));
            // One of the two leaves: the other is alone on its line, and no row is left behind but the width of both.
            Assert.True(Customize.PlaceSection(Context(spec), "game", "b1", "c1", before: true, beside: false));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Hints", "Blitz round", "Time reminder" }, Lines(spec));
            // Both keep the width they had beside each other, and no row is left behind.
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""game"": { ""Time reminder"": { ""half"": true }, ""Hints"": { ""half"": true, ""column"": 1 } } }"), spec.Layout.Root["sections"]));

            // The fields before the first heading stay on top, whichever side of them a section is dropped on.
            Assert.True(Customize.PlaceSection(Context(spec), "game", "a1", "top", before: true, beside: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder", "Hints", "Blitz round" }, Lines(spec));
            // And they are no section to move.
            Assert.False(Customize.PlaceSection(Context(spec), "game", "top", "c1", before: false, beside: false));
        }

        [Fact]
        public void Move_up_and_down_take_a_section_past_a_line_and_out_of_the_one_it_shares()
        {
            var spec = Window(out var schema);
            Assert.False(Customize.StepSection(Context(spec), "game", "a1", -1));   // the fields without a heading stay on top
            Assert.True(Customize.StepSection(Context(spec), "game", "a1", 1));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Hints", "Time reminder", "Blitz round" }, Lines(spec));
            Assert.False(Customize.StepSection(Context(spec), "game", "c1", 1));    // the last one

            // Beside the section above, by the menu; then a step takes it out of that line again.
            Assert.True(Customize.SideSection(Context(spec), "game", "a1", alone: false));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Hints|Time reminder", "Blitz round" }, Lines(spec));
            Assert.False(Customize.SideSection(Context(spec), "game", "b1", alone: false));   // nothing headed above its line
            Assert.True(Customize.StepSection(Context(spec), "game", "a1", -1));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder", "Hints", "Blitz round" }, Lines(spec));

            Customize.SideSection(Context(spec), "game", "b1", alone: false);
            Again(spec, schema);
            Assert.True(Customize.SideSection(Context(spec), "game", "a1", alone: true));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Hints", "Time reminder", "Blitz round" }, Lines(spec));
            Assert.False(Customize.SideSection(Context(spec), "game", "a1", alone: true));
        }

        [Fact]
        public void A_section_moves_to_another_page_with_all_its_fields()
        {
            var spec = Window(out var schema);
            Customize.PlaceSection(Context(spec), "game", "b1", "a1", before: false, beside: true);
            Again(spec, schema);
            Assert.True(Customize.MoveSectionToPage(Context(spec), "game", "b1", "words"));
            Again(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder", "Blitz round" }, Lines(spec));
            Assert.Equal(new[] { "Lists", "Hints" }, Lines(spec, "words"));
            Assert.Equal(new[] { "w1", "b1", "b2", "b3" }, spec.ResolvedSettings.Where(s => s.Page == "words").OrderBy(s => s.Order).Select(s => s.Key).ToArray());
            // The line it shared is no longer one.
            // Both keep the width they had beside each other, and no row is left behind.
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""game"": { ""Time reminder"": { ""half"": true } }, ""words"": { ""Hints"": { ""half"": true } } }"), spec.Layout.Root["sections"]));
            Assert.False(Customize.MoveSectionToPage(Context(spec), "words", "b1", "words"));
        }

        [Fact]
        public void In_the_customise_mode_a_section_has_a_frame_and_its_heading_a_menu() => Sta(() =>
        {
            var spec = Window(out var schema);
            var page = (StackPanel)((ScrollViewer)spec.Pages.First(p => p.Id == "game").Build(Context(spec))).Content;
            // The field without a heading on the page itself, then one frame per section.
            var frames = page.Children.OfType<Border>().Where(b => !(b.Tag is string)).ToList();
            Assert.Equal(3, frames.Count);
            var heading = (Border)((StackPanel)frames[0].Child).Children[0];
            var entries = heading.ContextMenu.Items.OfType<MenuItem>().ToDictionary(i => (string)i.Header);
            Assert.False(entries[Text.T("cust.moveUp")].IsEnabled);
            Assert.True(entries[Text.T("cust.moveDown")].IsEnabled);
            Assert.False(entries[Text.T("cust.section.beside")].IsEnabled);
            Assert.False(entries[Text.T("cust.section.ownLine")].IsEnabled);
            Assert.False(entries[Text.T("cust.resetSection")].IsEnabled);
            // The two pages of fields, not About.
            Assert.Equal(2, entries[Text.T("cust.moveTo")].Items.Count);

            // The second section's menu puts it beside the first.
            var second = (Border)((StackPanel)frames[1].Child).Children[0];
            var beside = second.ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.section.beside"));
            Assert.True(beside.IsEnabled);
            beside.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            spec.Layout = null;
            Entry.Prepare(spec, schema);
            Assert.Equal(new[] { "-", "Time reminder|Hints", "Blitz round" }, Lines(spec));
            page = (StackPanel)((ScrollViewer)spec.Pages.First(p => p.Id == "game").Build(Context(spec))).Content;
            var columns = page.Children.OfType<Grid>().Single(g => g.Children.OfType<Border>().Count(b => !(b.Tag is string)) == 2);
            var hints = (Border)((StackPanel)((Border)columns.Children[1]).Child).Children[0];
            Assert.True(hints.ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.section.ownLine")).IsEnabled);
            Assert.True(hints.ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.resetSection")).IsEnabled);
        });

        // ---- A language of the user's own ------------------------------------------------------------------

        [Fact]
        public void A_name_makes_a_file_name()
        {
            Assert.Equal("mein-deutsch", OwnLanguage.SlugOf("  Mein Deutsch "));
            Assert.Equal("kölsch", OwnLanguage.SlugOf("Kölsch!"));
            Assert.Equal("a-b", OwnLanguage.SlugOf("a / b"));
            Assert.Null(OwnLanguage.SlugOf(" .. "));
            Assert.Null(OwnLanguage.SlugOf(null));
        }

        [Fact]
        public void The_names_given_in_the_mode_go_into_the_users_own_language()
        {
            var spec = Window(out var schema);
            Assert.Null(spec.OwnLanguage);
            Assert.Equal(new[] { "en", "de", "es", "fr", "pt-BR" }, spec.Languages);
            var ctx = Context(spec);
            var own = OwnLanguage.Create(spec.SettingsPath, "My English", "en");
            Assert.Equal("own:my-english", own.Code);
            spec.Layout.Language = own.Code;
            Customize.NameField(ctx, own, "b1", " Give hints ");
            Customize.NameSection(ctx, own, "game", "Hints", "Clues");
            Customize.NamePage(ctx, own, "words", "Vocabulary");
            Customize.NameGroup(ctx, own, "play", "Playing");
            own.Save();
            Again(spec, schema);

            Assert.Equal("uiframework.lang.my-english.json", Path.GetFileName(own.Path));
            Assert.Equal(Path.GetDirectoryName(spec.Layout.Path), Path.GetDirectoryName(own.Path));
            Assert.Equal("My English", spec.OwnLanguage.Name);
            Assert.Equal("own:my-english", spec.Languages.Last());
            Assert.Equal("Give hints", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            Assert.Equal("Clues", spec.ResolvedSettings.First(s => s.Key == "b2").Section);
            Assert.Equal("Hints", spec.ResolvedSettings.First(s => s.Key == "b2").SectionId);
            Assert.Equal("Vocabulary", spec.Pages.First(p => p.Id == "words").Title);
            Assert.Equal("Playing", spec.RailGroups.First(g => g.Id == "play").Title);
            // Nothing of it is in the layout file but the language's code.
            Assert.Null(spec.Layout.Field("b1"));
            Assert.Null(spec.Layout.Page("words"));
            Assert.Null(spec.Layout.SectionOf("game", "Hints"));
            Assert.Equal(0, spec.Layout.ChangeCount);
            Assert.Equal("Give hints", (string)JObject.Parse(File.ReadAllText(own.Path))["keys"]["b1"]["label"]);

            // Another language, and the names are the declared ones again; the DLL's English took none of them.
            spec.Layout.Language = null;
            Again(spec, schema);
            Assert.Null(spec.OwnLanguage);
            Assert.Equal("Use hints", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            Assert.Equal("Hints", spec.ResolvedSettings.First(s => s.Key == "b2").Section);
            Assert.Equal("Words", spec.Pages.First(p => p.Id == "words").Title);
            Assert.False(Conventions.Default.Lang.Own);
            Assert.Empty(Conventions.Default.Lang.Sections);
            Assert.DoesNotContain("b1", Conventions.Default.Lang.OwnKeys.Keys);
        }

        [Fact]
        public void An_own_language_is_laid_over_the_language_it_names_as_its_base()
        {
            var spec = Window(out var schema, before: settings =>
            {
                var own = OwnLanguage.Create(settings, "Mein Deutsch", "de");
                own.SetText("sections", "Hints", "Tipps");
                own.Save();
                var layout = LayoutFile.Load(settings);
                layout.Language = "OWN:mein-deutsch";   // the code in any case
                layout.Save();
            });
            Assert.Equal("Mein Deutsch", spec.OwnLanguage.Name);
            Assert.Equal("de", spec.Conventions.Lang.Code);
            Assert.True(spec.Conventions.Lang.Own && spec.Conventions.Lang.Translates);
            Assert.Equal("Speichern", Text.T("btn.save"));
            Assert.Equal("Tipps", spec.ResolvedSettings.First(s => s.Key == "b2").Section);
            // A base the window does not have is English.
            var other = Window(out _, before: settings =>
            {
                var own = OwnLanguage.Create(settings, "Mine", "xx");
                own.Save();
                var layout = LayoutFile.Load(settings);
                layout.Language = own.Code;
                layout.Save();
            });
            Assert.Equal("en", other.Conventions.Lang.Code);
            Assert.Equal("Save", Text.T("btn.save"));
        }

        [Fact]
        public void The_picker_lists_an_own_language_by_its_name() => Sta(() =>
        {
            var spec = Window(out var schema, before: settings =>
            {
                OwnLanguage.Create(settings, "Kölsch", "de").Save();
                var layout = LayoutFile.Load(settings);
                layout.Language = "own:kölsch";
                layout.Save();
            });
            var picker = Customize.LanguagePicker(spec, spec.Layout, () => { });
            Assert.Equal(new[] { "English", "Deutsch", "Español", "Français", "Português (Brasil)", "Kölsch" }, picker.Items.Cast<string>().ToArray());
            Assert.Equal("Kölsch", (string)picker.SelectedItem);
            picker.SelectedIndex = 1;
            Assert.Equal("de", spec.Layout.Language);
            picker.SelectedIndex = 5;
            Assert.Equal("own:kölsch", spec.Layout.Language);
        });

        [Fact]
        public void Without_an_own_language_a_name_stays_in_the_layout_file()
        {
            // A window that names its language offers no other, an own one neither: its names are the layout file's.
            string fixedLanguage = SchemaJson.Replace(@"""title"": ""Demo"",", @"""title"": ""Demo"", ""language"": ""de"",");
            var spec = Window(out var schema, json: fixedLanguage, before: settings => OwnLanguage.Create(settings, "Mine", "de").Save());
            Assert.Equal("de", spec.Language);
            Assert.Empty(spec.OwnLanguages);
            Assert.DoesNotContain(spec.Languages, c => c.StartsWith(OwnLanguage.CodePrefix));
            var ctx = Context(spec);
            Customize.NameField(ctx, null, "b1", "Tipps geben");
            Customize.NameSection(ctx, null, "game", "Hints", "Tipps");
            Again(spec, schema);
            Assert.Equal("Tipps geben", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            Assert.Equal("Tipps", spec.ResolvedSettings.First(s => s.Key == "b2").Section);
            Assert.Equal("Tipps", spec.Layout.SectionOf("game", "Hints").Title);
            // An empty name takes it back.
            Customize.NameSection(Context(spec), null, "game", "Hints", "  ");
            Again(spec, schema);
            Assert.Null(spec.Layout.SectionOf("game", "Hints"));
        }

        [Fact]
        public void A_name_in_the_own_language_replaces_one_the_layout_file_kept()
        {
            var spec = Window(out var schema, before: settings =>
            {
                var layout = LayoutFile.Load(settings);
                layout.SetField("b1", "label", "Old name");
                layout.Save();
            });
            Assert.Equal("Old name", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            var own = OwnLanguage.Create(spec.SettingsPath, "Mine", "en");
            spec.Layout.Language = own.Code;
            Customize.NameField(Context(spec), own, "b1", "New name");
            own.Save();
            Again(spec, schema);
            Assert.Equal("New name", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            Assert.Null(spec.Layout.Field("b1"));
            // Taken back, the declared label shows; a help text written into the file by hand stays.
            spec.OwnLanguage.Root["keys"]["b1"]["help"] = "By hand";
            Customize.NameField(Context(spec), spec.OwnLanguage, "b1", "");
            Assert.Null(spec.OwnLanguage.Label("b1"));
            Assert.Equal("By hand", (string)spec.OwnLanguage.Root["keys"]["b1"]["help"]);
            spec.OwnLanguage.Save();
            Again(spec, schema);
            Assert.Equal("Use hints", spec.ResolvedSettings.First(s => s.Key == "b1").Label);
            Assert.Equal("By hand", spec.ResolvedSettings.First(s => s.Key == "b1").Help);
        }

        [Fact]
        public void An_own_language_takes_another_name_and_goes()
        {
            string settings = Path.Combine(Folder(), "settings.json");
            var own = OwnLanguage.Create(settings, "First", "fr");
            own.SetLabel("k", "Nom");
            own.Save();
            OwnLanguage.Create(settings, "Taken", "en").Save();
            Assert.Equal(new[] { "First", "Taken" }, OwnLanguage.List(settings).Select(o => o.Name).ToArray());

            Assert.False(own.Rename("taken"));              // that file is there
            Assert.True(own.Rename("Second one"));
            Assert.Equal("own:second-one", own.Code);
            var listed = OwnLanguage.List(settings);
            Assert.Equal(new[] { "Second one", "Taken" }, listed.Select(o => o.Name).ToArray());
            Assert.Equal("fr", listed[0].Base);
            Assert.Equal("Nom", listed[0].Label("k"));
            Assert.False(File.Exists(Path.Combine(ProjectFolder.Of(settings), "uiframework.lang.first.json")));

            own.Delete();
            Assert.Equal(new[] { "Taken" }, OwnLanguage.List(settings).Select(o => o.Name).ToArray());
            // A copy starts with the other's texts, under its own name.
            var copy = OwnLanguage.Create(settings, "Copy", "en", listed[0].Root);
            Assert.Equal("Copy", copy.Name);
            Assert.Equal("en", copy.Base);
            Assert.Equal("Nom", copy.Label("k"));
        }

        [Fact]
        public void A_language_file_that_cannot_be_read_is_named_and_not_offered()
        {
            var spec = Window(out var schema, customizing: false, before: settings =>
            {
                string folder = Path.GetDirectoryName(settings);
                File.WriteAllText(Path.Combine(folder, "uiframework.lang.broken.json"), "{ not json");
                File.WriteAllText(Path.Combine(folder, "uiframework.lang.Not A Name.json"), "{}");   // no file of the window's
                var layout = LayoutFile.Load(settings);
                layout.Language = "own:broken";
                layout.Save();
            });
            Assert.Empty(spec.OwnLanguages);
            Assert.Null(spec.OwnLanguage);
            Assert.Equal("en", spec.Conventions.Lang.Code);
            Assert.Contains(spec.Problems, p => p.Contains("uiframework.lang.broken.json"));
            Assert.DoesNotContain(spec.Problems, p => p.Contains("Not A Name"));
        }
    }
}

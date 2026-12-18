using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The window keeps its files in the folder UIFramework next to the project's settings file, moves there
    /// what an earlier version left beside the settings file, and writes the declared layout beside the layout file.</summary>
    public class ProjectFolderTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

        private string Settings()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "home-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            _folders.Add(folder);
            return Path.Combine(folder, "settings.json");
        }

        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""top"", ""default"": ""x"", ""page"": ""game"" },
            { ""key"": ""minBet"", ""default"": 6, ""page"": ""game"", ""section"": ""Shoe"" },
            { ""key"": ""a2"", ""default"": 30, ""page"": ""game"", ""section"": ""Shoe"", ""label"": ""Cut card"" },
            { ""key"": ""b1"", ""default"": true, ""page"": ""game"", ""section"": ""Hints"", ""label"": ""Use hints"", ""hidden"": true },
            { ""key"": ""b2"", ""default"": 3, ""page"": ""game"", ""section"": ""Hints"", ""row"": ""pair"" },
            { ""key"": ""b3"", ""default"": 75, ""page"": ""game"", ""section"": ""Hints"", ""row"": ""pair"" },
            { ""key"": ""d1"", ""default"": 5, ""page"": ""extra"", ""section"": ""More"" }
        ] }";

        private static WindowSpec Prepared(string settings, Action<WindowSpec> before = null, string json = SchemaJson)
        {
            var schema = Schema.Parse(json);
            var spec = Entry.SpecFor(schema, settings);
            before?.Invoke(spec);
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static string[] Keys(WindowSpec spec, string page) =>
            spec.ResolvedSettings.Where(s => s.Page == page).OrderBy(s => s.Order).Select(s => s.Key).ToArray();

        // ---- The folder --------------------------------------------------------------------------------

        [Fact]
        public void TheWindowsFilesLieInTheFolderUIFramework()
        {
            string settings = Settings(), folder = Path.Combine(Path.GetDirectoryName(settings), "UIFramework");
            var spec = Prepared(settings);
            Assert.Equal(Path.Combine(folder, "uiframework.layout.json"), spec.Layout.Path);
            Assert.Equal(folder, spec.Layout.Folder);
            spec.Layout.HelpLines = true;
            spec.Layout.Save();
            Assert.True(File.Exists(Path.Combine(folder, "uiframework.layout.json")));
            Assert.Equal(Path.Combine(folder, "uiframework.lang.mine.json"), OwnLanguage.Create(settings, "Mine", "en").Path);
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(settings), "uiframework.layout.json")));
        }

        [Fact]
        public void FilesAnEarlierVersionLeftBesideTheSettingsFileMoveIntoTheFolder()
        {
            string settings = Settings(), beside = Path.GetDirectoryName(settings), folder = Path.Combine(beside, "UIFramework");
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.json"), @"{ ""helpLines"": true, ""language"": ""own:mine"" }");
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.json.broken"), "{ half");
            File.WriteAllText(Path.Combine(beside, "uiframework.lang.mine.json"), @"{ ""name"": ""Mine"", ""keys"": { ""a2"": { ""label"": ""My card"" } } }");
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.default.json"), "{}");
            File.WriteAllText(settings, "{}");

            var spec = Prepared(settings);
            Assert.True(spec.Layout.HelpLines);
            Assert.Equal("Mine", spec.OwnLanguage?.Name);
            Assert.Equal("My card", spec.ResolvedSettings.First(s => s.Key == "a2").Label);
            foreach (var name in new[] { "uiframework.layout.json", "uiframework.layout.json.broken", "uiframework.lang.mine.json" })
            {
                Assert.True(File.Exists(Path.Combine(folder, name)), name);
                Assert.False(File.Exists(Path.Combine(beside, name)), name);
            }
            // The declared layout is written anew, so the old one only goes; the settings file is not the window's to move.
            Assert.False(File.Exists(Path.Combine(beside, "uiframework.layout.default.json")));
            Assert.True(File.Exists(settings));
        }

        [Fact]
        public void AFileTheFolderHasAlreadyIsNotReplaced()
        {
            string settings = Settings(), beside = Path.GetDirectoryName(settings), folder = Path.Combine(beside, "UIFramework");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "uiframework.layout.json"), @"{ ""language"": ""de"" }");
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.json"), @"{ ""language"": ""fr"" }");
            Assert.Equal("de", LayoutFile.Load(settings).Language);
            Assert.Equal("fr", (string)JObject.Parse(File.ReadAllText(Path.Combine(beside, "uiframework.layout.json")))["language"]);
        }

        [Fact]
        public void WithASettingsActionBefore040TheFilesStayBesideTheSettingsFile()
        {
            Assert.True(ProjectFolder.Beside("0.3.5"));
            Assert.True(ProjectFolder.Beside("0.1.0"));
            Assert.False(ProjectFolder.Beside("0.4.0"));
            Assert.False(ProjectFolder.Beside("0.4"));
            Assert.False(ProjectFolder.Beside("0.10.2"));
            Assert.False(ProjectFolder.Beside(null));   // the preview, a host that calls the DLL itself

            string settings = Settings(), beside = Path.GetDirectoryName(settings), folder = Path.Combine(beside, "UIFramework");
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.json"), @"{ ""helpLines"": true }");
            File.WriteAllText(Path.Combine(beside, "uiframework.lang.mine.json"), @"{ ""name"": ""Mine"" }");
            var spec = Prepared(settings, s => s.FilesBeside = true);
            Assert.Equal(Path.Combine(beside, "uiframework.layout.json"), spec.Layout.Path);
            Assert.True(spec.Layout.HelpLines);
            Assert.Equal(new[] { "Mine" }, spec.OwnLanguages.Select(o => o.Name).ToArray());
            Assert.Equal(Path.Combine(beside, "uiframework.lang.other.json"), OwnLanguage.Create(settings, "Other", "en", null, beside: true).Path);
            Assert.False(Directory.Exists(folder));
        }

        [Fact]
        public void AProjectThatWentBackToAnOlderSettingsActionGetsItsFilesBack()
        {
            string settings = Settings(), beside = Path.GetDirectoryName(settings), folder = Path.Combine(beside, "UIFramework");
            var layout = LayoutFile.Load(settings);
            layout.HelpLines = true;
            layout.Save();
            OwnLanguage.Create(settings, "Mine", "en").Save();
            LayoutDefault.Write(folder, new JObject { ["pages"] = new JObject() });

            Assert.True(LayoutFile.Load(settings, beside: true).HelpLines);
            Assert.True(File.Exists(Path.Combine(beside, "uiframework.lang.mine.json")));
            Assert.False(Directory.Exists(folder));   // it held nothing else
        }

        [Fact]
        public void FindReadsALayoutFileWhereverItLiesAndMovesNothing()
        {
            string settings = Settings(), beside = Path.GetDirectoryName(settings), folder = Path.Combine(beside, "UIFramework");
            Assert.True(LayoutFile.Find(settings).UpdateNotices);   // none anywhere
            File.WriteAllText(Path.Combine(beside, "uiframework.layout.json"), @"{ ""updateNotices"": false }");
            Assert.False(LayoutFile.Find(settings).UpdateNotices);
            Assert.True(File.Exists(Path.Combine(beside, "uiframework.layout.json")));
            Assert.False(Directory.Exists(folder));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "uiframework.layout.json"), @"{ ""autoUpdate"": false }");
            var found = LayoutFile.Find(settings);
            Assert.True(found.UpdateNotices);
            Assert.False(found.AutoUpdate);
        }

        // ---- The declared layout -----------------------------------------------------------------------

        [Fact]
        public void TheDeclaredLayoutNamesEveryPageFieldAndSectionAsTheProjectHasThem()
        {
            var declared = Prepared(Settings()).DeclaredLayout;
            Assert.Contains("uiframework.layout.json", (string)declared["$comment"]);
            Assert.True((bool)declared["theme"]["dark"]);
            Assert.Equal("en", (string)declared["language"]);

            var pages = (JObject)declared["pages"];
            Assert.Equal(new[] { "game", "extra", "about" }, pages.Properties().Select(p => p.Name).ToArray());
            Assert.Equal(0, (int)pages["game"]["order"]);
            Assert.Equal(10, (int)pages["extra"]["order"]);
            Assert.False((bool)pages["game"]["hidden"]);
            Assert.NotNull((string)pages["game"]["name"]);
            Assert.NotNull((string)pages["game"]["icon"]);
            Assert.Null(pages["about"]["order"]);    // the foot of the rail is not sorted
            Assert.Null(pages["about"]["hidden"]);   // and About cannot be hidden
            Assert.Null(pages["game"]["group"]);     // this window has no groups
            Assert.Null(declared["groups"]);

            var fields = (JObject)declared["fields"];
            Assert.Equal(new[] { "top", "minBet", "a2", "b1", "b2", "b3", "d1" }, fields.Properties().Select(p => p.Name).ToArray());
            Assert.Equal(@"{""name"":""Cut card"",""page"":""game"",""section"":""Shoe"",""order"":20,""hidden"":false}", fields["a2"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.Null(fields["top"]["section"]);
            Assert.True((bool)fields["b1"]["hidden"]);
            Assert.Equal("pair", (string)fields["b2"]["row"]);
            Assert.Equal("extra", (string)fields["d1"]["page"]);
            Assert.Equal(0, (int)fields["d1"]["order"]);

            var sections = (JObject)declared["sections"];
            Assert.Equal(new[] { "Shoe", "Hints" }, ((JObject)sections["game"]).Properties().Select(p => p.Name).ToArray());
            Assert.Equal(@"{""name"":""More"",""row"":"""",""keepFields"":false}", sections["extra"]["More"].ToString(Newtonsoft.Json.Formatting.None));

            // What a layout file reads as a name is not in it: nothing copied over pins one.
            string text = LayoutDefault.Text(declared);
            Assert.DoesNotContain("\"label\"", text);
            Assert.DoesNotContain("\"title\"", text);
        }

        [Fact]
        public void TheUsersLayoutDoesNotShowInTheDeclaredLayout()
        {
            string plain = LayoutDefault.Text(Prepared(Settings()).DeclaredLayout);
            string settings = Settings();
            var layout = LayoutFile.Load(settings);
            layout.SetField("b2", "page", "extra");
            layout.SetField("a2", "label", "Mine");
            layout.SetField("top", "hidden", true);
            layout.SetPage("extra", "order", 0);
            layout.SetPage("game", "order", 10);
            layout.SetSection("game", "Shoe", "row", "r");
            layout.Dark = false;
            layout.Save();
            var spec = Prepared(settings);
            Assert.Equal(new[] { "extra", "game", "about" }, spec.Pages.Select(p => p.Id).ToArray());   // the window follows the layout
            Assert.Equal(plain, LayoutDefault.Text(spec.DeclaredLayout));
        }

        [Fact]
        public void TheDeclaredLayoutCopiedIntoTheLayoutFileChangesNothingAndPinsNoName()
        {
            string settings = Settings();
            var plain = Prepared(settings);
            var layout = LayoutFile.Load(settings);
            foreach (var part in new[] { "theme", "helpLines", "updateNotices", "pages", "fields", "sections" })
                layout.Root[part] = plain.DeclaredLayout[part].DeepClone();
            layout.Root["$comment"] = plain.DeclaredLayout["$comment"];
            layout.Language = "de";
            layout.Save();

            var copied = Prepared(settings);
            Assert.Equal(plain.Pages.Select(p => p.Id).ToArray(), copied.Pages.Select(p => p.Id).ToArray());
            foreach (var page in new[] { "game", "extra" })
                Assert.Equal(Keys(plain, page), Keys(copied, page));
            Assert.Equal(plain.ResolvedSettings.Where(s => s.Hidden).Select(s => s.Key).ToArray(), copied.ResolvedSettings.Where(s => s.Hidden).Select(s => s.Key).ToArray());
            Assert.Equal(plain.ResolvedSettings.Select(s => s.Row).ToArray(), copied.ResolvedSettings.Select(s => s.Row).ToArray());
            Assert.All(copied.ResolvedSettings, s => Assert.Null(s.SectionRow));

            // In German the conventions' label for the smallest bet, not the English one the declared layout names.
            string settingsDe = Settings();
            var german = LayoutFile.Load(settingsDe);
            german.Language = "de";
            german.Save();
            string label = Prepared(settingsDe).ResolvedSettings.First(s => s.Key == "minBet").Label;
            Assert.NotEqual(plain.ResolvedSettings.First(s => s.Key == "minBet").Label, label);
            Assert.Equal(label, copied.ResolvedSettings.First(s => s.Key == "minBet").Label);
        }

        [Fact]
        public void TheNamesAreInTheLanguageTheWindowIsIn()
        {
            string settings = Settings();
            var layout = LayoutFile.Load(settings);
            layout.Language = "de";
            layout.Save();
            var spec = Prepared(settings);
            Assert.Equal(spec.ResolvedSettings.First(s => s.Key == "minBet").Label, (string)spec.DeclaredLayout["fields"]["minBet"]["name"]);
            Assert.Equal("en", (string)spec.DeclaredLayout["language"]);   // what a window without a layout file is in
        }

        [Fact]
        public void AWindowWithGroupsNamesThemAndWhereEachPageSits()
        {
            const string json = @"{ ""host"": ""demo"", ""window"": { ""pages"": [ ""game"", ""extra"" ], ""groups"": [ { ""id"": ""more"", ""title"": ""More"", ""pages"": [ ""extra"" ] } ] }, ""settings"": [
                { ""key"": ""a"", ""default"": 1, ""page"": ""game"" },
                { ""key"": ""b"", ""default"": 2, ""page"": ""extra"" } ] }";
            var declared = Prepared(Settings(), json: json).DeclaredLayout;
            Assert.Equal(@"{""name"":""More"",""folded"":false}", declared["groups"]["more"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.Equal("", (string)declared["pages"]["game"]["group"]);
            Assert.Equal("more", (string)declared["pages"]["extra"]["group"]);
            Assert.Null(declared["pages"]["about"]["group"]);
        }

        [Fact]
        public void ALockedWindowNamesOnlyWhatItReads()
        {
            const string json = @"{ ""host"": ""demo"", ""window"": { ""locked"": true }, ""settings"": [ { ""key"": ""a"", ""default"": 1, ""page"": ""game"" } ] }";
            var spec = Prepared(Settings(), json: json);
            Assert.True(spec.Locked);
            var declared = spec.DeclaredLayout;
            Assert.Contains("locked", (string)declared["$comment"]);
            Assert.Null(declared["pages"]);
            Assert.Null(declared["fields"]);
            Assert.Null(declared["theme"]["accent"]);
            Assert.False((bool)declared["helpLines"]);
        }

        [Fact]
        public void AWindowThatNamesItsLanguageHasNoneInTheDeclaredLayout()
        {
            const string json = @"{ ""host"": ""demo"", ""window"": { ""language"": ""de"" }, ""settings"": [ { ""key"": ""a"", ""default"": 1, ""page"": ""game"" } ] }";
            Assert.Null(Prepared(Settings(), json: json).DeclaredLayout["language"]);
        }

        [Fact]
        public void TheCustomiseModeLeavesTheDeclaredLayoutAsItWas()
        {
            string settings = Settings();
            var schema = Schema.Parse(SchemaJson);
            var spec = Entry.SpecFor(schema, settings);
            Entry.Prepare(spec, schema);
            var before = spec.DeclaredLayout;
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            Assert.Same(before, spec.DeclaredLayout);
            spec.Customizing = false;
            Entry.Prepare(spec, schema);
            Assert.NotSame(before, spec.DeclaredLayout);
            Assert.Equal(LayoutDefault.Text(before), LayoutDefault.Text(spec.DeclaredLayout));
        }

        [Fact]
        public void TheFileHasAnEntryOnEachLineAndIsWrittenOnlyWhenItChanged()
        {
            string settings = Settings(), folder = ProjectFolder.Of(settings);
            var declared = Prepared(settings).DeclaredLayout;
            string text = LayoutDefault.Text(declared);
            Assert.Equal(declared.ToString(Newtonsoft.Json.Formatting.None), JObject.Parse(text).ToString(Newtonsoft.Json.Formatting.None));
            var lines = text.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            Assert.Contains(lines, l => l.Trim() == @"""theme"": { ""dark"": true, ""accent"": """" },");
            // The braces of a list stand in one column.
            Assert.Contains(lines, l => l == @"    ""top"":    { ""name"": ""Top"", ""page"": ""game"", ""order"": 0, ""hidden"": false },");
            Assert.Contains(lines, l => l == @"    ""minBet"": { ""name"": """ + (string)declared["fields"]["minBet"]["name"] + @""", ""page"": ""game"", ""section"": ""Shoe"", ""order"": 10, ""hidden"": false },");
            Assert.Contains(lines, l => l == @"      ""Shoe"":  { ""name"": ""Shoe"", ""row"": """", ""keepFields"": false },");

            string path = Path.Combine(folder, LayoutDefault.FileName);
            Assert.Null(LayoutDefault.Write(folder, declared));
            Assert.Equal(text, File.ReadAllText(path));
            var stamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(path, stamp);
            Assert.Null(LayoutDefault.Write(folder, declared));
            Assert.Equal(stamp, File.GetLastWriteTimeUtc(path));        // the same text: not written
            declared["helpLines"] = true;
            Assert.Null(LayoutDefault.Write(folder, declared));
            Assert.NotEqual(stamp, File.GetLastWriteTimeUtc(path));
            // A folder that cannot be made: said, and nothing thrown.
            Assert.NotNull(LayoutDefault.Write(Path.Combine(path, "below-a-file"), declared));
        }
    }
}

using System.Windows.Controls;
using Newtonsoft.Json.Linq;
using Xunit;
using Opened = UIFramework.Tests.GlobalSettingTests.Opened;

namespace UIFramework.Tests
{
    /// <summary>What an export must not write over, what an import does not take, which file becomes the .bak, and the
    /// properties of a row that no column shows.</summary>
    public class ImportExportTests
    {
        // The one button of a box with only OK answers to the id of Cancel.
        private const int IdOk = 2;

        private const string Schema = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
            { ""key"": ""bet"", ""default"": 10, ""page"": ""game"", ""label"": ""Bet"", ""min"": 1, ""max"": 100 },
            { ""key"": ""limit"", ""default"": 5, ""kind"": ""int"", ""hidden"": true, ""min"": 1, ""max"": 10 },
            { ""key"": ""balance"", ""default"": 0, ""hidden"": true },
            { ""key"": ""state"", ""default"": null, ""hidden"": true },
            { ""key"": ""words"", ""default"": [], ""kind"": ""list"", ""page"": ""game"", ""label"": ""Words"",
              ""columns"": [ { ""key"": ""word"", ""label"": ""Word"" }, { ""key"": ""points"", ""kind"": ""int"", ""label"": ""Points"" } ] },
            { ""key"": ""bank"", ""default"": [], ""kind"": ""list"", ""page"": ""game"", ""label"": ""Bank"", ""file"": ""bank.json"",
              ""columns"": [ { ""key"": ""word"", ""label"": ""Word"" } ] } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ ""game"", { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";

        private static Action<string> Files(string settings) => folder =>
        {
            File.WriteAllText(Path.Combine(folder, "settings.json"), settings);
            File.WriteAllText(Path.Combine(folder, "bank.json"), @"[ { ""word"": ""kept"" } ]");
        };

        private static string Import(Opened w, string settings, int answer = Opened.IdYes, string head = @"""host"": ""demo"", ")
        {
            string file = Path.Combine(w.Folder, "in.json");
            File.WriteAllText(file, "{ " + head + @"""settings"": " + settings + " }");
            return w.Answering(answer, () => w.Import(file));
        }

        // ---- Export ----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("settings.json")]
        [InlineData("SETTINGS.json")]
        [InlineData("settings.json.bak")]
        [InlineData("bank.json")]
        [InlineData(@"UIFramework\..\settings.json")]
        public void AnExportIsNotWrittenOverAFileOfTheWindow(string name)
        {
            using (var w = new Opened(Schema, folder =>
            {
                Files(@"{ ""bet"": 77 }")(folder);
                File.WriteAllText(Path.Combine(folder, "settings.json.bak"), @"{ ""bet"": 76 }");
            }))
            {
                string path = Path.Combine(w.Folder, name), before = File.ReadAllText(path);
                string said = w.Answering(IdOk, () => w.Export(path));
                Assert.Equal(Text.T("export.ownFile", Path.GetFileName(path)), said);
                Assert.Equal(before, File.ReadAllText(path));
                Assert.True(w.On(() => w.Shows(Text.T("status.notExported"))));
            }
        }

        [Fact]
        public void AnExportBesideTheSettingsFileIsWrittenAndImportsAgain()
        {
            using (var w = new Opened(Schema, Files(@"{ ""bet"": 77, ""balance"": -5, ""words"": [ { ""word"": ""cat"", ""points"": 1, ""by"": ""bob"" } ] }")))
            {
                string file = Path.Combine(w.Folder, "demo-settings.json");
                w.On(() => w.Export(file));
                var exported = JObject.Parse(File.ReadAllText(file))["settings"];
                Assert.Equal(77, (int)exported["bet"]);
                string said = w.Answering(Opened.IdYes, () => w.Import(file));
                Assert.DoesNotContain("•", said);
                Assert.Equal(-5, (int)w.Saved()["balance"]);
                Assert.True(JToken.DeepEquals(exported["words"], w.Saved()["words"]));
            }
        }

        // ---- Import ----------------------------------------------------------------------------------------------

        [Fact]
        public void AHiddenSettingIsHeldToItsDeclaration()
        {
            using (var w = new Opened(Schema, Files("{}")))
            {
                Import(w, @"{ ""limit"": 9999, ""balance"": -5, ""state"": { ""round"": 3 } }");
                Assert.Equal(10, (int)w.Saved()["limit"]);
                // What the declaration does not limit is the project's own: a minus without a min, an object without a default.
                Assert.Equal(-5, (int)w.Saved()["balance"]);
                Assert.Equal(3, (int)w.Saved()["state"]["round"]);

                string said = Import(w, @"{ ""bet"": 50, ""limit"": ""lots"" }");
                Assert.Contains(Text.T("import.why.number"), said);
                Assert.Equal(50, (int)w.Saved()["bet"]);
                Assert.Equal(10, (int)w.Saved()["limit"]);
            }
        }

        [Fact]
        public void AListWithARowItCannotHoldIsNotTakenAndTheDialogNamesTheRow()
        {
            using (var w = new Opened(Schema, Files(@"{ ""words"": [ { ""word"": ""old"", ""points"": 4 } ] }")))
            {
                string said = Import(w, @"{ ""bet"": 50, ""words"": [ { ""word"": ""x"", ""points"": 1 }, { ""word"": ""y"", ""points"": ""abc"" } ] }");
                Assert.Contains(Text.T("import.why.row", 2, "Points", Text.T("import.why.number")), said);
                Assert.Equal("old", (string)w.Saved()["words"][0]["word"]);
                Assert.Equal(50, (int)w.Saved()["bet"]);

                Assert.Contains(Text.T("import.why.rowShape", 1), Import(w, @"{ ""bet"": 51, ""words"": [ 7 ] }"));
                Assert.Contains(Text.T("import.why.row", 1, "Word", Text.T("import.why.text")), Import(w, @"{ ""bet"": 52, ""words"": [ { ""word"": { ""n"": 1 } } ] }"));
                Assert.Equal("old", (string)w.Saved()["words"][0]["word"]);

                // A number written as text is one, as in a number field; a property no column shows comes along.
                Import(w, @"{ ""words"": [ { ""word"": ""new"", ""points"": ""12"", ""by"": ""bob"" } ] }");
                Assert.Equal(@"[{""word"":""new"",""points"":12,""by"":""bob""}]", w.Saved()["words"].ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        [Theory]
        [InlineData(@"""host"": { ""a"": 1 }, ")]
        [InlineData(@"""host"": [ 1 ], ")]
        [InlineData(@"""host"": null, ")]
        public void AHostThatIsNoTextDoesNotStopTheImport(string head)
        {
            using (var w = new Opened(Schema, Files("{}")))
            {
                Assert.StartsWith(Text.T("import.confirm.one", "in.json"), Import(w, @"{ ""bet"": 50 }", head: head));
                Assert.Equal(50, (int)w.Saved()["bet"]);
                Assert.DoesNotContain(w.Log, line => line.StartsWith("error"));
            }
        }

        [Fact]
        public void EveryKindNoFieldShowsIsChecked()
        {
            var options = new List<SettingOption> { new SettingOption { Value = "easy" }, new SettingOption { Value = "hard" } };
            var stops = new List<SettingOption> { new SettingOption { Value = "5" }, new SettingOption { Value = "10" } };
            string Taken(Setting s, JToken value)
            {
                s.Key = "k";
                return FieldBinding.AsSaved(new object(), s, value, out var saved) == null ? saved.ToString(Newtonsoft.Json.Formatting.None) : null;
            }
            Assert.Equal("true", Taken(new Setting { Kind = "bool", Default = false }, "True"));
            Assert.Null(Taken(new Setting { Kind = "bool", Default = false }, "sometimes"));
            Assert.Null(Taken(new Setting { Kind = "int", Default = 1 }, 2.5));
            Assert.Equal("25", Taken(new Setting { Kind = "int", Default = 1 }, "25"));
            Assert.Equal("9007199254740993", Taken(new Setting { Kind = "long", Default = 1, Min = 0 }, 9007199254740993));
            Assert.Equal("2147483647", Taken(new Setting { Kind = "int", Default = 1, Max = 50, UnlimitedAtZero = true }, 0));
            Assert.Equal("0.5", Taken(new Setting { Kind = "percent", Default = 0.1, Factor = 0.01, Max = 50 }, 0.75));
            Assert.Equal("\"hard\"", Taken(new Setting { Kind = "options", Default = "easy", Options = options }, "HARD"));
            Assert.Null(Taken(new Setting { Kind = "options", Default = "easy", Options = options }, "furious"));
            Assert.Equal("\"furious\"", Taken(new Setting { Kind = "options", Default = "easy", OptionsFrom = "" }, "furious"));
            Assert.Equal("10", Taken(new Setting { Kind = "int", Default = 5, Options = stops }, "10"));
            Assert.Null(Taken(new Setting { Kind = "int", Default = 5, Options = stops }, 7));
            Assert.Equal("5", Taken(new Setting { Kind = "slider", Default = 1, Min = 1, Max = 5 }, 9));
            Assert.Equal("\"09:05\"", Taken(new Setting { Kind = "time", Default = "10:00" }, "9:5"));
            Assert.Null(Taken(new Setting { Kind = "time", Default = "10:00" }, "noon"));
            Assert.Null(Taken(new Setting { Kind = "string", Default = "a" }, new JObject()));
            Assert.Null(Taken(new Setting { Kind = "list", Default = new JArray() }, "x"));
        }


        [Theory]
        [InlineData("false")]
        [InlineData("true")]
        public void AListOfPairsIsTakenAsTheTextASettingsFileHolds(string hidden)
        {
            string schema = Schema.Replace(@"{ ""key"": ""state""", @"{ ""key"": ""prices"", ""default"": ""a:1"", ""kind"": ""list"", ""format"": ""pairs"", ""page"": ""game"", ""hidden"": "
                + hidden + @", ""columns"": [ { ""key"": ""name"" }, { ""key"": ""price"", ""kind"": ""int"" } ] }, { ""key"": ""state""");
            using (var w = new Opened(schema, Files("{}")))
            {
                Import(w, @"{ ""prices"": ""x:1,y:2"" }");
                Assert.Equal("x:1,y:2", (string)w.Saved()["prices"]);
                Assert.Contains(Text.T("import.why.number"), Import(w, @"{ ""bet"": 50, ""prices"": ""x:lots"" }"));
                Assert.Equal("x:1,y:2", (string)w.Saved()["prices"]);
            }
        }

        // ---- The .bak --------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("[1,2]")]
        [InlineData("null")]
        [InlineData("{ \"bet\": 4")]
        public void ADamagedFileDoesNotTakeThePlaceOfAGoodBackup(string damaged)
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "bak-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var store = new SettingsStore(Path.Combine(folder, "settings.json"), new JObject { ["bet"] = 10 });
                File.WriteAllText(store.Path, damaged);
                File.WriteAllText(store.BackupPath, @"{""bet"":7}");
                var loaded = store.Load();
                Assert.True(loaded.FromBackup);
                loaded.Settings["bet"] = 8;
                store.Save(loaded.Settings);
                Assert.Equal(@"{""bet"":7}", File.ReadAllText(store.BackupPath));
                Assert.Equal(damaged, File.ReadAllText(store.BrokenPath));

                // A good file still becomes the .bak.
                loaded.Settings["bet"] = 9;
                store.Save(loaded.Settings);
                Assert.Equal(8, (int)JObject.Parse(File.ReadAllText(store.BackupPath))["bet"]);
            }
            finally { Directory.Delete(folder, true); }
        }

        // ---- What no column shows ----------------------------------------------------------------------------------

        [Fact]
        public void EditingOneRowKeepsWhatNoColumnShowsInEveryRow()
        {
            using (var w = new Opened(Schema, Files(@"{ ""words"": [ { ""word"": ""cat"", ""points"": 1, ""by"": ""bob"" }, { ""word"": ""dog"", ""points"": 2, ""by"": ""eve"" } ] }")))
            {
                Assert.True(w.On(() => w.Shows(Text.T("status.clean"))));
                w.On(() =>
                {
                    w.All<TextBox>().First(box => box.Text == "cat").Text = "cow";
                    w.Click(Text.T("btn.save"));
                });
                Assert.Equal(@"[{""word"":""cow"",""points"":1,""by"":""bob""},{""word"":""dog"",""points"":2,""by"":""eve""}]",
                    w.Saved()["words"].ToString(Newtonsoft.Json.Formatting.None));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>A project writes its list file after the window has read it and before the window swaps its own in: the
    /// row stays, however the project writes.</summary>
    public sealed class ListSaveGapTests : IDisposable
    {
        private static readonly Setting Birthdays = new Setting
        {
            Key = "birthdays", Kind = "list", File = "birthdays.json", Field = "birthdays", RowKey = "Date,Name",
            Columns = new List<SettingColumn>
            {
                new SettingColumn { Key = "Date", Label = "Date" },
                new SettingColumn { Key = "Name", Label = "Name" },
                new SettingColumn { Key = "Note", Label = "Note" }
            }
        };

        private const string Anna = "{'Date':'05-01','Name':'anna','Note':''}", AnnaByUser = "{'Date':'05-01','Name':'anna','Note':'cake'}",
            Cleo = "{'Date':'07-03','Name':'cleo','Note':'from chat'}";

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "gap-" + Guid.NewGuid().ToString("N"));

        public ListSaveGapTests() => Directory.CreateDirectory(_folder);

        public void Dispose() => Directory.Delete(_folder, true);

        private string ListPath => Path.Combine(_folder, "birthdays.json");

        /// <summary>The rows the window loaded. A save asks for them once per try, after it has read the file and before
        /// it swaps: the moment the project writes in.</summary>
        private sealed class LoadedRows : Dictionary<string, JArray>, IDictionary<string, JArray>
        {
            private readonly Action<int> _project;

            public LoadedRows(Action<int> project) => _project = project;

            public int Tries { get; private set; }

            bool IDictionary<string, JArray>.TryGetValue(string key, out JArray rows)
            {
                _project(++Tries);
                return TryGetValue(key, out rows);
            }
        }

        private static string FileOf(params string[] rows) => JObject.Parse("{'birthdays':[" + string.Join(",", rows) + "]}").ToString();

        // The user has given anna a note; the window loaded the list with anna alone.
        private JObject Save(LoadedRows loaded)
        {
            loaded["birthdays"] = JArray.Parse("[" + Anna + "]");
            var settings = new JObject { ["birthdays"] = JArray.Parse("[" + AnnaByUser + "]") };
            Sidecars.Split(settings, new[] { Birthdays }, Path.Combine(_folder, "settings.json"), new HashSet<string> { "birthdays" }, null, loaded);
            return settings;
        }

        private JArray Written() => (JArray)JObject.Parse(File.ReadAllText(ListPath))["birthdays"];

        [Theory]
        [InlineData("into the file")]
        [InlineData("replace")]
        [InlineData("replace, keeping a .bak")]
        [InlineData("delete and move")]
        [InlineData("the first file")]
        public void A_row_written_between_the_read_and_the_swap_stays(string how)
        {
            if (how != "the first file")
                File.WriteAllText(ListPath, FileOf(Anna));
            var loaded = new LoadedRows(attempt =>
            {
                if (attempt > 1)
                    return;
                string mine = ListPath + ".new", text = FileOf(Anna, Cleo);
                if (how == "into the file" || how == "the first file")
                {
                    File.WriteAllText(ListPath, text);
                    return;
                }
                File.WriteAllText(mine, text);
                if (how == "delete and move")
                {
                    File.Delete(ListPath);
                    File.Move(mine, ListPath);
                }
                else
                {
                    File.Replace(mine, ListPath, how == "replace" ? null : ListPath + ".bak");
                }
            });

            JObject settings = Save(loaded);

            Assert.Equal(2, loaded.Tries);
            Assert.Equal(new[] { "anna", "cleo" }, Written().Select(row => (string)row["Name"]));
            Assert.Equal("cake", (string)Written()[0]["Note"]);
            Assert.True(JToken.DeepEquals(Written(), settings["birthdays"]), "the window does not get back what was written");
        }

        [Fact]
        public void A_file_nobody_touches_is_written_at_the_first_try()
        {
            File.WriteAllText(ListPath, FileOf(Anna));
            var loaded = new LoadedRows(_ => { });

            Save(loaded);

            Assert.Equal(1, loaded.Tries);
            Assert.Equal("cake", (string)Written()[0]["Note"]);
            Assert.Equal(FileOf(Anna), File.ReadAllText(ListPath + ".bak"));
        }

        [Fact]
        public void The_last_try_still_saves()
        {
            File.WriteAllText(ListPath, FileOf(Anna));
            var loaded = new LoadedRows(attempt =>
            {
                if (attempt < 5)
                    File.WriteAllText(ListPath, FileOf(Anna, Cleo.Replace("from chat", "message " + attempt)));
            });

            Save(loaded);

            Assert.Equal(5, loaded.Tries);
            Assert.Equal(new[] { "cake", "message 4" }, Written().Select(row => (string)row["Note"]));
        }

        [Fact]
        public void A_file_that_changes_on_every_try_stays_the_projects_and_the_save_says_so()
        {
            File.WriteAllText(ListPath, FileOf(Anna));
            var loaded = new LoadedRows(attempt => File.WriteAllText(ListPath, FileOf(Anna, Cleo.Replace("from chat", "message " + attempt))));

            var stopped = Assert.Throws<IOException>(() => Save(loaded));

            Assert.Contains("birthdays.json", stopped.Message);
            Assert.Equal(new[] { "", "message 5" }, Written().Select(row => (string)row["Note"]));
        }

        [Fact]
        public void From_the_check_to_the_swap_the_file_can_be_read_and_swapped_but_not_written()
        {
            string swapped = ListPath + ".tmp";
            File.WriteAllText(ListPath, FileOf(Anna));
            File.WriteAllText(swapped, FileOf(AnnaByUser));
            MethodInfo hold = typeof(SettingsStore).GetMethod("HoldUnchanged", BindingFlags.NonPublic | BindingFlags.Static);

            using ((IDisposable)hold.Invoke(null, new object[] { ListPath, FileOf(Anna) }))
            {
                Assert.Equal(FileOf(Anna), File.ReadAllText(ListPath));
                Assert.Throws<IOException>(() => File.WriteAllText(ListPath, FileOf(Anna, Cleo)));
                File.Replace(swapped, ListPath, null);
            }

            Assert.Equal(FileOf(AnnaByUser), File.ReadAllText(ListPath));
        }
    }
}

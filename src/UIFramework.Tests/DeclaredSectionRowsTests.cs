using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.3.0: a project puts sections side by side (<c>row</c> in <c>window.sections</c>), on one tab of a page
    /// (<c>tab</c>) where two tabs have a section of one name. The user's layout has the last word.</summary>
    public class DeclaredSectionRowsTests : IDisposable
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

        /// <summary>BsA's shape: "Broadcaster" and "Streamer Friends" on two tabs of the bot page, side by side on one of
        /// them; Bot Presence and Bot Profile beside each other; Twitch, YouTube and Kick on the friends page.</summary>
        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""b1"", ""default"": """", ""page"": ""bot"", ""tab"": ""hooks"", ""section"": ""Broadcaster"" },
            { ""key"": ""f1"", ""default"": """", ""page"": ""bot"", ""tab"": ""hooks"", ""section"": ""Streamer Friends"" },
            { ""key"": ""b2"", ""default"": """", ""page"": ""bot"", ""tab"": ""presence"", ""section"": ""Broadcaster"" },
            { ""key"": ""f2"", ""default"": """", ""page"": ""bot"", ""tab"": ""presence"", ""section"": ""Streamer Friends"" },
            { ""key"": ""p1"", ""default"": """", ""page"": ""bot"", ""tab"": ""presence"", ""section"": ""Bot Presence"" },
            { ""key"": ""p2"", ""default"": """", ""page"": ""bot"", ""tab"": ""presence"", ""section"": ""Bot Profile"" },
            { ""key"": ""t1"", ""default"": """", ""page"": ""friends"", ""section"": ""Twitch"" },
            { ""key"": ""y1"", ""default"": """", ""page"": ""friends"", ""section"": ""YouTube"" },
            { ""key"": ""k1"", ""default"": """", ""page"": ""friends"", ""section"": ""Kick"" },
            { ""key"": ""c1"", ""default"": """", ""page"": ""friends"", ""section"": ""Picarto"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [
              { ""id"": ""bot"", ""title"": ""Bot"", ""tabs"": [ { ""id"": ""hooks"", ""title"": ""Webhooks"" }, { ""id"": ""presence"", ""title"": ""Presence"" } ] },
              { ""id"": ""friends"", ""title"": ""Friends"" } ],
              ""sections"": [
                { ""name"": ""Broadcaster"", ""page"": ""bot"", ""tab"": ""hooks"", ""row"": ""hooks"", ""keepFields"": true },
                { ""name"": ""Streamer Friends"", ""page"": ""bot"", ""tab"": ""hooks"", ""row"": ""hooks"" },
                { ""name"": ""Bot Presence"", ""page"": ""bot"", ""row"": ""bot"" },
                { ""name"": ""Bot Profile"", ""page"": ""bot"", ""row"": ""bot"" },
                { ""name"": ""Twitch"", ""row"": ""platforms1"" },
                { ""name"": ""YouTube"", ""row"": ""platforms1"" },
                { ""name"": ""Kick"", ""row"": ""platforms1"" },
                { ""name"": ""Nowhere"", ""row"": ""x"" } ] } }";

        private WindowSpec Window(out Schema schema, bool customizing = true, string json = SchemaJson)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "rows-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(json);
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        private static void Again(WindowSpec spec, Schema schema)
        {
            spec.Layout.Save();
            spec.Layout = null;
            Entry.Prepare(spec, schema);
        }

        /// <summary>The sections of a page (of one tab of it) as the page draws them: a line each, "|" between
        /// sections side by side.</summary>
        private static string Shape(WindowSpec spec, string pageId, string tab = null)
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == pageId).OrderBy(s => s.Order))
                .Where(r => r.Title != null && (tab == null || r.Tab == tab));
            return string.Join("\n", runs.GroupBy(r => r.Line).Select(l => string.Join("|", l.Select(r => r.Title))));
        }

        [Fact]
        public void Declared_rows_put_sections_side_by_side_on_their_tab_only()
        {
            var spec = Window(out _);
            Assert.Equal("Broadcaster|Streamer Friends", Shape(spec, "bot", "hooks"));
            // The same names on the other tab stand one under the other; a row declared for every tab holds there too.
            Assert.Equal("Broadcaster\nStreamer Friends\nBot Presence|Bot Profile", Shape(spec, "bot", "presence"));
            Assert.Equal("Twitch|YouTube|Kick\nPicarto", Shape(spec, "friends"));
            // The tab keeps keepFields to its section as well.
            Assert.True(spec.ResolvedSettings.First(s => s.Key == "b1").SectionKeepsFields);
            Assert.False(spec.ResolvedSettings.First(s => s.Key == "b2").SectionKeepsFields);
            Assert.Contains(spec.Problems, p => p.Contains("'Nowhere' has a row"));
            Assert.DoesNotContain(spec.Problems, p => p.Contains("'Twitch'"));
        }

        [Fact]
        public void The_users_layout_wins_and_a_reset_brings_the_declared_row_back() => Sta(() =>
        {
            var spec = Window(out var schema);
            // On a line of its own: "" against the declared row, the others on a row of the user's.
            Assert.True(Customize.SideSection(Context(spec), "friends", "k1", true));
            Again(spec, schema);
            Assert.Equal("", (string)spec.Layout.Root["sections"]["friends"]["Kick"]["row"]);
            Assert.Equal("Twitch|YouTube\nKick\nPicarto", Shape(spec, "friends"));

            // Back beside the one above: a row of the user's for all three.
            Assert.True(Customize.SideSection(Context(spec), "friends", "k1", false));
            Again(spec, schema);
            Assert.Equal("Twitch|YouTube|Kick\nPicarto", Shape(spec, "friends"));

            // A reset of the three gives each its declared row again.
            foreach (string name in new[] { "Twitch", "YouTube", "Kick" })
                spec.Layout.ResetSection("friends", name);
            Again(spec, schema);
            Assert.Null(spec.Layout.Root["sections"]);
            Assert.Equal("Twitch|YouTube|Kick\nPicarto", Shape(spec, "friends"));
        });

        [Fact]
        public void An_empty_row_in_the_file_is_a_line_of_its_own()
        {
            var spec = Window(out var schema);
            spec.Layout.SetSection("friends", "YouTube", "row", "");
            Again(spec, schema);
            Assert.Equal("Twitch\nYouTube\nKick\nPicarto", Shape(spec, "friends"));
            Assert.True(spec.Layout.SectionOf("friends", "YouTube").OwnLine);
            Assert.Null(spec.Layout.SectionOf("friends", "YouTube").Row);
        }

        [Fact]
        public void A_section_moved_to_another_page_lands_on_a_line_of_its_own() => Sta(() =>
        {
            var spec = Window(out var schema);
            // Kick goes to the bot page, where every tab declares nothing for it; on the friends page the two left keep
            // their line.
            Assert.True(Customize.MoveSectionToPage(Context(spec), "friends", "k1", "bot"));
            Again(spec, schema);
            Assert.Equal("Twitch|YouTube\nPicarto", Shape(spec, "friends"));
            Assert.EndsWith("Kick", Shape(spec, "bot", "hooks"));
        });

        [Fact]
        public void A_section_declared_under_another_stands_in_its_column()
        {
            var spec = Window(out var schema, json: SchemaJson.Replace(@"""Kick"", ""row"": ""platforms1""", @"""Kick"", ""row"": ""platforms1"", ""under"": true"));
            Assert.True(spec.ResolvedSettings.First(s => s.Key == "k1").SectionUnder);
            Assert.False(spec.ResolvedSettings.First(s => s.Key == "y1").SectionUnder);
            Assert.True((bool)LayoutDefault.Of(spec, "en")["sections"]["friends"]["Kick"]["under"]);
            // The user's row has the last word: beside the others again, in a column of its own.
            spec.Layout.SetSection("friends", "Kick", "row", "platforms1");
            Again(spec, schema);
            Assert.False(spec.ResolvedSettings.First(s => s.Key == "k1").SectionUnder);
        }

        [Fact]
        public void The_default_layout_carries_the_declared_rows()
        {
            var spec = Window(out _, customizing: false);
            JObject root = LayoutDefault.Of(spec, "en");
            Assert.Equal("platforms1", (string)root["sections"]["friends"]["Twitch"]["row"]);
            Assert.Equal("", (string)root["sections"]["friends"]["Picarto"]["row"]);
            Assert.Equal("hooks", (string)root["sections"]["bot/hooks"]["Broadcaster"]["row"]);
            Assert.Equal("", (string)root["sections"]["bot/presence"]["Broadcaster"]["row"]);
            Assert.Equal("bot", (string)root["sections"]["bot/presence"]["Bot Profile"]["row"]);
        }

        [Fact]
        public void The_host_blocks_Section_writes_tab_and_row()
        {
            var json = new UiWindow("T").Section("Twitch", page: "friends", tab: "platform", row: "platforms1").Section("IGDB access", "source=igdb").ToJson();
            Assert.Equal("platform", (string)json["sections"][0]["tab"]);
            Assert.Equal("platforms1", (string)json["sections"][0]["row"]);
            Assert.Null(json["sections"][1]["tab"]);
            Assert.Null(json["sections"][1]["row"]);
        }
    }
}

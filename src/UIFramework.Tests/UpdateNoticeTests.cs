using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>One update notice per Streamer.bot start: due shortly after the first game starts, once GitHub's
    /// answers are fresh, naming the games of the run and UIFramework; each game's texts and ways (chat, toast) as its
    /// window declares them; then nothing until the next start.</summary>
    public class UpdateNoticeTests : IDisposable
    {
        private readonly string _folder;
        private DateTime _now = new DateTime(2026, 11, 8, 12, 0, 0, DateTimeKind.Utc);
        private string _session = "run-1";
        private readonly List<string> _fetched = new List<string>();
        private string _minHostStub = "0.1.0";

        public UpdateNoticeTests()
        {
            _folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "notices-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_folder, "lib", "1.2.0"));
            File.WriteAllText(Path.Combine(_folder, "lib", "1.2.0", "UIFramework.dll"), "");
            UpdateNotices.Folder = _folder;
            // Pre-releases too; the tests of the default take the file away.
            File.WriteAllText(LoaderSettings.FilePath, "{ \"stableOnly\": false }");
            UpdateNotices.InBackground = false;
            UpdateNotices.Delay = TimeSpan.FromSeconds(20);
            UpdateNotices.Now = () => _now;
            UpdateNotices.Session = () => _session;
            UpdateNotices.Fetch = url =>
            {
                _fetched.Add(url);
                if (url == UpdateNotices.FrameworkLatestUrl) return "{ \"version\": \"1.3.0\", \"minHostStub\": \"" + _minHostStub + "\" }";
                // The newest published release counts, pre-release or not; a draft does not.
                if (url.Contains("aaskjer/Hangman-Game")) return "[ { \"tag_name\": \"v14.0.0\", \"draft\": true }, { \"tag_name\": \"v13.2.0\", \"prerelease\": true }, { \"tag_name\": \"v13.0.0\" } ]";
                if (url.Contains("aaskjer/Trivia-Game")) return "[ { \"tag_name\": \"v9.1.0\" } ]";
                throw new InvalidOperationException("offline");
            };
        }

        public void Dispose()
        {
            UpdateNotices.Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UIFramework");
            UpdateNotices.InBackground = true;
            UpdateNotices.Delay = TimeSpan.FromSeconds(20);
            UpdateNotices.Now = () => DateTime.UtcNow;
            UpdateNotices.Session = () => "tests";
        }

        private string Settings(string game, string layout = null)
        {
            string dir = Path.Combine(_folder, game);
            Directory.CreateDirectory(dir);
            if (layout != null) File.WriteAllText(Path.Combine(dir, LayoutFile.FileName), layout);
            return Path.Combine(dir, "settings.json");
        }

        private JObject Hangman(string options = null) => Answer(UpdateNotices.DueJson("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", Settings("hangman"), options));
        private JObject Trivia(string options = null) => Answer(UpdateNotices.DueJson("trivia", "Trivia Game", "v9.1.0", "aaskjer/Trivia-Game", Settings("trivia"), options));

        // Null: stop asking; an empty object: not yet; else the notice.
        private static JObject Answer(string json) => json == null ? null : json.Length == 0 ? new JObject() : JObject.Parse(json);
        private static List<string> Chat(JObject notice) => ((JArray)notice["chat"]).Select(l => (string)l).ToList();

        [Fact]
        public void One_notice_shortly_after_the_start_then_nothing_until_the_next_start()
        {
            Assert.Empty(Hangman());                       // the first game of the run: the notice waits for the others
            Assert.Contains(UpdateNotices.FrameworkLatestUrl, _fetched);
            _now = _now.AddSeconds(5);
            Assert.Empty(Trivia());                        // a second game starts with Streamer.bot; still waiting
            _now = _now.AddSeconds(20);
            var notice = Trivia();
            Assert.Equal(new[] { "🔔 Updates are out: Hangman Game v13.2.0 (pre-release), UIFramework v1.3.0. Details are in Streamer.bot's log." }, Chat(notice));
            // In the log each update has its link, after the words of the chat line, so a search for them finds both.
            Assert.Equal(new[]
            {
                "🔔 Updates are out: Hangman Game v13.2.0 (pre-release) - this Streamer.bot runs v13.1.1: https://github.com/aaskjer/Hangman-Game/releases/tag/v13.2.0",
                "🔔 Updates are out: UIFramework v1.3.0 - installed: v1.2.0; open the settings of any extension to update it: https://github.com/aaskjer/UIFramework-Streamer.bot/releases/tag/v1.3.0"
            }, notice["log"].Select(l => (string)l).ToArray());
            var toast = (JObject)notice["toast"].Single();
            Assert.Equal("Updates for Streamer.bot", (string)toast["title"]);
            Assert.Equal("Hangman Game v13.2.0 (pre-release), UIFramework v1.3.0. Details are in Streamer.bot's log.", (string)toast["text"]);
            Assert.False((bool)toast["always"]);           // by default only while no broadcaster account is connected
            Assert.Null(Hangman());                        // said: nothing more in this run
            Assert.Null(Trivia());

            _session = "run-2";                            // Streamer.bot started again
            Assert.Empty(Hangman());
            _now = _now.AddSeconds(30);
            Assert.StartsWith("🔔 Updates are out: Hangman Game v13.2.0", Chat(Hangman())[0]);
        }

        [Fact]
        public void Each_update_is_named_a_pre_release_or_a_stable_release()
        {
            UpdateNotices.Fetch = url => url == UpdateNotices.FrameworkLatestUrl
                ? "{ \"version\": \"1.3.0\", \"prerelease\": true, \"stable\": { \"version\": \"1.2.5\" } }"
                : url.Contains("aaskjer/Hangman-Game") ? "[ { \"tag_name\": \"v13.2.0\", \"prerelease\": true }, { \"tag_name\": \"v13.0.0\", \"prerelease\": false } ]"
                : "[ { \"tag_name\": \"v9.2.0\", \"prerelease\": false } ]";
            Hangman();
            _now = _now.AddSeconds(30);
            Assert.Equal(new[] { "🔔 Updates are out: Hangman Game v13.2.0 (pre-release), Trivia Game v9.2.0 (stable), UIFramework v1.3.0 (pre-release). Details are in Streamer.bot's log." }, Chat(Trivia()));
            Assert.True(UpdateNotices.FrameworkPrerelease(new Version(1, 3, 0)));
            Assert.False(UpdateNotices.FrameworkPrerelease(new Version(1, 2, 5)));
            Assert.Null(UpdateNotices.FrameworkPrerelease(new Version(1, 2, 9)));
        }

        [Fact]
        public void Stable_releases_only_name_the_newest_stable_ones_and_leave_the_rest_out()
        {
            UpdateNotices.Fetch = url => url == UpdateNotices.FrameworkLatestUrl
                ? "{ \"version\": \"1.3.0\", \"prerelease\": true, \"stable\": { \"version\": \"1.2.5\", \"minHostStub\": \"0.1.0\" } }"
                : url.Contains("aaskjer/Hangman-Game") ? "[ { \"tag_name\": \"v13.2.0\", \"prerelease\": true }, { \"tag_name\": \"v13.0.0\", \"prerelease\": false } ]"
                : "[ { \"tag_name\": \"v9.3.0\", \"prerelease\": true }, { \"tag_name\": \"v9.2.0\", \"prerelease\": false } ]";
            File.Delete(LoaderSettings.FilePath);                       // the default
            Hangman();
            _now = _now.AddSeconds(30);
            // Hangman's newest stable release is older than the one running: it is left out.
            Assert.Equal(new[] { "🔔 Updates are out: Trivia Game v9.2.0 (stable), UIFramework v1.2.5 (stable). Details are in Streamer.bot's log." }, Chat(Trivia()));
        }

        [Fact]
        public void The_switch_for_stable_releases_only_keeps_what_else_loader_json_holds()
        {
            File.Delete(LoaderSettings.FilePath);
            Assert.True(LoaderSettings.StableOnly);                     // the default from 4.0.0 on
            File.WriteAllText(LoaderSettings.FilePath, "{ \"skipVersion\": \"1.3.0\" }");
            Assert.True(LoaderSettings.StableOnly);
            Assert.True(LoaderSettings.SetStableOnly(false));
            Assert.False(LoaderSettings.StableOnly);
            Assert.Equal("1.3.0", (string)JObject.Parse(File.ReadAllText(LoaderSettings.FilePath))["skipVersion"]);
            Assert.False((bool)JObject.Parse(File.ReadAllText(LoaderSettings.FilePath))["stableOnly"]);
            Assert.True(LoaderSettings.SetStableOnly(true));
            Assert.True(LoaderSettings.StableOnly);
            Assert.True((bool)JObject.Parse(File.ReadAllText(LoaderSettings.FilePath))["stableOnly"]);

            // One that cannot be read is not written over.
            File.WriteAllText(LoaderSettings.FilePath, "{ \"skipV");
            Assert.False(LoaderSettings.SetStableOnly(false));
            Assert.Equal("{ \"skipV", File.ReadAllText(LoaderSettings.FilePath));
            Assert.True(LoaderSettings.StableOnly);
        }

        [Fact]
        public void A_check_from_before_the_kinds_is_asked_again()
        {
            File.WriteAllText(Path.Combine(_folder, "updates.json"), new JObject
            {
                ["checks"] = new JObject { ["framework"] = new JObject { ["at"] = _now.ToString("o"), ["version"] = "1.3.0" } }
            }.ToString());
            Hangman();
            Assert.Contains(UpdateNotices.FrameworkLatestUrl, _fetched);
        }

        [Fact]
        public void The_newest_release_and_the_newest_stable_one_are_told_apart()
        {
            const string releases = "[ { \"tag_name\": \"v3.5.0\", \"draft\": true }, { \"tag_name\": \"v3.4.0\", \"prerelease\": true }, { \"tag_name\": \"v3.0.1\", \"prerelease\": false }, { \"tag_name\": \"v2.0.0\" } ]";
            ReleaseTag newest = Web.NewestRelease(releases), stable = Web.NewestRelease(releases, true);
            Assert.Equal("v3.4.0", newest.Tag);
            Assert.True(newest.Prerelease);
            Assert.Equal("v3.0.1", stable.Tag);
            Assert.False(stable.Prerelease);
            Assert.Equal("v3.4.0", Web.NewestTag(releases));
            Assert.Null(Web.NewestRelease("[ { \"tag_name\": \"v1.0.0\", \"prerelease\": true } ]", true));
        }

        // With three seconds the window's release check failed ("Version check failed", a task cancelled) when the
        // window was opened in Streamer.bot's first minute after a start, though GitHub answered at once.
        [Fact]
        public void The_window_s_release_check_waits_ten_seconds_for_its_answer()
        {
            Assert.True(Web.ReleaseCheckTimeout >= TimeSpan.FromSeconds(10));
        }

        [Fact]
        public void Each_game_says_it_its_own_way_and_games_with_the_same_texts_share_a_message()
        {
            Hangman("{ \"chat\": true, \"chatText\": \"Hangman news: {updates} ({count})\", \"toast\": true, \"toastAlways\": true, \"toastTitle\": \"Hangman\", \"toastText\": \"{updates}\" }");
            _now = _now.AddSeconds(30);
            var notice = Trivia("{ \"chat\": false, \"toast\": false }");
            // Trivia delivers: UIFramework goes with its texts, which say no chat and no toast; Hangman's own update its way.
            Assert.Equal(new[] { "Hangman news: Hangman Game v13.2.0 (pre-release) (1)" }, Chat(notice));
            // Each line in the log starts with the words its own notice uses; without chat or toast, the framework's.
            Assert.Equal(new[]
            {
                "Hangman news: Hangman Game v13.2.0 (pre-release) - this Streamer.bot runs v13.1.1: https://github.com/aaskjer/Hangman-Game/releases/tag/v13.2.0",
                "🔔 Updates are out: UIFramework v1.3.0 - installed: v1.2.0; open the settings of any extension to update it: https://github.com/aaskjer/UIFramework-Streamer.bot/releases/tag/v1.3.0"
            }, notice["log"].Select(l => (string)l).ToArray());
            // Whose update each line is, whichever game delivers it.
            Assert.Equal(new[] { "Hangman Game", "UIFramework" }, notice["logNames"].Select(l => (string)l).ToArray());
            var toast = (JObject)notice["toast"].Single();
            Assert.Equal("Hangman", (string)toast["title"]);
            Assert.Equal("Hangman Game v13.2.0 (pre-release)", (string)toast["text"]);
            Assert.True((bool)toast["always"]);
        }

        [Fact]
        public void The_checks_are_shared_and_kept_for_twelve_hours()
        {
            Hangman();
            int asked = _fetched.Count;
            _session = "run-2";
            Hangman();
            Assert.Equal(asked, _fetched.Count);           // fresh: GitHub is not asked again
            _now = _now.AddHours(13);
            _session = "run-3";
            Hangman();
            Assert.True(_fetched.Count > asked);
        }

        [Fact]
        public void A_game_with_notices_off_is_left_out_and_does_not_deliver_them()
        {
            Assert.Null(Answer(UpdateNotices.DueJson("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", Settings("hangman", "{ \"updateNotices\": false }"), null)));
            Assert.Empty(Trivia());
            _now = _now.AddSeconds(30);
            Assert.Equal(new[] { "🔔 Updates are out: UIFramework v1.3.0. Details are in Streamer.bot's log." }, Chat(Trivia()));
        }

        [Fact]
        public void Nothing_new_says_nothing_and_ends_the_run()
        {
            Directory.CreateDirectory(Path.Combine(_folder, "lib", "1.3.0"));
            File.WriteAllText(Path.Combine(_folder, "lib", "1.3.0", "UIFramework.dll"), "");
            Assert.Empty(Trivia());
            _now = _now.AddSeconds(30);
            Assert.Null(Trivia());
        }

        [Fact]
        public void A_settings_action_too_old_for_the_newest_release_is_named_in_the_game_language()
        {
            _minHostStub = "0.3.0";
            Settings("trivia", "{ \"language\": \"de\" }");
            UpdateNotices.Register("trivia", "Trivia Game", "v9.1.0", "aaskjer/Trivia-Game", Settings("trivia"), "0.2.0");
            Assert.Empty(Trivia());
            _now = _now.AddSeconds(30);
            var notice = Trivia();
            Assert.Equal(new[] { "🔔 Updates verfügbar: Trivia Game (neu importieren), UIFramework v1.3.0. Details stehen im Log von Streamer.bot." }, Chat(notice));
            // In the log as in chat: the game's language, its words, then what the line adds and the link.
            Assert.Equal(new[]
            {
                "🔔 Updates verfügbar: Trivia Game (neu importieren) - its settings action is v0.2.0, UIFramework v1.3.0 needs v0.3.0: https://github.com/aaskjer/Trivia-Game/releases/tag/v9.1.0",
                "🔔 Updates verfügbar: UIFramework v1.3.0 - installed: v1.2.0; open the settings of any extension to update it: https://github.com/aaskjer/UIFramework-Streamer.bot/releases/tag/v1.3.0"
            }, notice["log"].Select(l => (string)l).ToArray());
        }

        [Fact]
        public void Offline_the_notice_waits_and_a_failed_check_is_tried_again_after_an_hour()
        {
            UpdateNotices.Fetch = url => throw new InvalidOperationException("offline");
            Assert.Empty(Hangman());
            _now = _now.AddMinutes(10);
            Assert.Empty(Hangman());                       // no good answer yet: the notice waits
            UpdateNotices.Fetch = url => url == UpdateNotices.FrameworkLatestUrl ? "{ \"version\": \"1.3.0\" }" : "[ { \"tag_name\": \"v13.2.0\" } ]";
            _now = _now.AddMinutes(50);                    // an hour after the failure it is asked again
            Assert.StartsWith("🔔 Updates are out: Hangman Game v13.2.0", Chat(Hangman())[0]);
        }

        [Fact]
        public void The_1_3_0_host_block_still_gets_its_lines()
        {
            Assert.Empty(UpdateNotices.Due("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", Settings("hangman")));
            _now = _now.AddSeconds(30);
            var lines = UpdateNotices.Due("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", Settings("hangman"));
            Assert.StartsWith("🔔 Updates are out: Hangman Game v13.2.0", lines[0]);
            Assert.Contains(lines, l => l.Contains("releases/tag/v13.2.0"));
        }

        // ---- The project's own Update Available trigger ----

        [Fact]
        public void A_project_hears_of_its_own_release_once_per_run_whoever_delivers_the_notice()
        {
            Assert.Null(UpdateNotices.OwnUpdateJson("hangman"));       // a project this run does not know
            Hangman();
            Trivia();
            _now = _now.AddSeconds(30);
            Assert.NotNull(Trivia());                                  // Trivia delivers the notice

            var update = JObject.Parse(UpdateNotices.OwnUpdateJson("hangman"));
            Assert.Equal("Hangman Game", (string)update["project"]);
            Assert.Equal("v13.2.0", (string)update["version"]);
            Assert.Equal("v13.1.1", (string)update["installed"]);
            Assert.True((bool)update["prerelease"]);
            Assert.Equal("https://github.com/aaskjer/Hangman-Game/releases/tag/v13.2.0", (string)update["url"]);
            Assert.Null(UpdateNotices.OwnUpdateJson("trivia"));        // runs its newest release

            Assert.Null(UpdateNotices.OwnUpdateJson("hangman"));       // told already, also after the window opened
            UpdateNotices.Register("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", Settings("hangman"), "1.1.0");
            Assert.Null(UpdateNotices.OwnUpdateJson("hangman"));

            _session = "run-2";
            Hangman();
            Assert.NotNull(UpdateNotices.OwnUpdateJson("hangman"));
        }

        [Fact]
        public void No_own_update_with_the_notices_off_offline_or_when_only_a_pre_release_is_out()
        {
            string off = Settings("hangman", "{ \"updateNotices\": false }");
            UpdateNotices.DueJson("hangman", "Hangman Game", "v13.1.1", "aaskjer/Hangman-Game", off, null);
            Assert.Null(UpdateNotices.OwnUpdateJson("hangman"));

            _session = "run-2";
            File.Delete(Path.Combine(_folder, "hangman", LayoutFile.FileName));
            File.Delete(LoaderSettings.FilePath);                       // stable releases only: the newest one is older than the one running
            Hangman();
            Assert.Null(UpdateNotices.OwnUpdateJson("hangman"));

            _session = "run-3";
            UpdateNotices.Fetch = url => throw new InvalidOperationException("offline");
            Trivia();
            Assert.Null(UpdateNotices.OwnUpdateJson("trivia"));
        }

        [Fact]
        public void From_Init_the_host_block_fires_the_project_s_update_trigger()
        {
            UpdateNotices.Delay = TimeSpan.Zero;
            var window = new UiWindow("Hangman Game", releases: "aaskjer/Hangman-Game").StandardTriggers("Hangman", "hm");
            StandardTriggerTests.WithWindow(window, () =>
            {
                var cph = new FakeCph { Twitch = new object() };
                typeof(UiUpdateNotice).GetField("_started", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, false);
                typeof(UiUpdateNotice).GetField("_connectTries", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, 1);
                UiUpdateNotice.Startup(cph, "Hangman", "hangman", "v13.1.1", Settings("hangman"));
                for (int i = 0; i < 200 && cph.FiredCount == 0; i++)
                    Thread.Sleep(50);

                var fired = Assert.Single(cph.FiredWith);
                Assert.Equal("hm_onUpdateAvailable", fired.Key);
                Assert.Equal("Hangman Game", fired.Value["updateProject"]);
                Assert.Equal("v13.2.0", fired.Value["updateVersion"]);
                Assert.Equal("v13.1.1", fired.Value["updateInstalled"]);
                Assert.Equal(true, fired.Value["updatePrerelease"]);
                Assert.Equal("https://github.com/aaskjer/Hangman-Game/releases/tag/v13.2.0", fired.Value["updateUrl"]);
                Assert.Single(cph.Sent);                               // the notice itself went out as before
            });
        }

        private static FakeCph Started(FakeCph cph, string settings)
        {
            typeof(UiUpdateNotice).GetField("_started", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, false);
            typeof(UiUpdateNotice).GetField("_connectTries", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, 1);
            UiUpdateNotice.Startup(cph, "Demo Game", "demo", "v1.0.0", settings);
            for (int i = 0; i < 100 && cph.Sent.Count == 0 && cph.Toasts.Count == 0; i++)
                Thread.Sleep(50);
            Thread.Sleep(100);
            return cph;
        }

        [Fact]
        public void From_Init_the_host_block_sends_the_line_to_every_connected_chat()
        {
            UpdateNotices.Delay = TimeSpan.Zero;
            var cph = Started(new FakeCph { Twitch = new object(), Kick = new object() }, Settings("demo"));
            Assert.Equal(new[] { "twitch 🔔 Updates are out: UIFramework v1.3.0. Details are in Streamer.bot's log.", "kick 🔔 Updates are out: UIFramework v1.3.0. Details are in Streamer.bot's log." }, cph.Sent);
            Assert.Empty(cph.Toasts);                      // a broadcaster account is connected: no toast
            Assert.Contains(cph.Log, l => l.StartsWith("info [UIFramework] Update: 🔔 Updates are out: UIFramework v1.3.0 - installed: v1.2.0;") && l.EndsWith("/releases/tag/v1.3.0"));
        }

        [Fact]
        public void Without_a_broadcaster_account_the_notice_is_a_Windows_toast()
        {
            UpdateNotices.Delay = TimeSpan.Zero;
            var cph = Started(new FakeCph(), Settings("demo"));
            Assert.Empty(cph.Sent);
            Assert.Equal(new[] { "Updates for Streamer.bot | UIFramework v1.3.0. Details are in Streamer.bot's log." }, cph.Toasts);
        }
    }
}

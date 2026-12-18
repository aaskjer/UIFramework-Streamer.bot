using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>
    /// One update notice per Streamer.bot start, for streamers who do not open the settings every day.
    ///
    /// A game action with "Precompile on Application Start" calls the host block's <c>UiUpdateNotice.Startup</c> from its
    /// <c>Init()</c>, which asks <see cref="DueJson"/> in the background until it has an answer; the window calls
    /// <see cref="Register"/> when it opens. Each tells which game it is, which version runs, and how its game wants to
    /// be told (<c>UiWindow.Updates</c>: chat or not and with which text, a Windows toast or not, always or only while no
    /// broadcaster account is connected, and with which text). <see cref="Delay"/> after the first game of this
    /// Streamer.bot run, once GitHub's answers are fresh, one game gets the whole notice and delivers it: the games of
    /// this run whose release is newer than the version they run, UIFramework when its newest release is newer than the
    /// newest DLL installed and a game's settings would offer it (not skipped with "No", the release check not switched
    /// off), and a game whose settings action is older than that release needs (latest.json's minHostStub). Games with
    /// the same texts share one message. Then nothing more until Streamer.bot starts again. The links go to
    /// Streamer.bot's log.
    ///
    /// GitHub's answers sit in <c>&lt;Streamer.bot&gt;\UIFramework\updates.json</c>, shared by every game; an answer older
    /// than twelve hours starts a new check in the background. A game whose layout file says
    /// <c>"updateNotices": false</c> (the switch on its About page) is left out and does not deliver it.
    /// </summary>
    public static class UpdateNotices
    {
        /// <summary>How old an answer from GitHub may get before it is asked again.</summary>
        public static readonly TimeSpan CheckEvery = TimeSpan.FromHours(12);
        /// <summary>How long after a failed check it is tried again.</summary>
        public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromHours(1);
        /// <summary>How long after the first game of a Streamer.bot run the notice waits, so every game that starts with
        /// Streamer.bot has told which version it runs.</summary>
        public static TimeSpan Delay = TimeSpan.FromSeconds(20);
        /// <summary>The latest.json this DLL reads for its own update check, the one the settings actions read.</summary>
        public static readonly string FrameworkLatestUrl = LatestUrlOf(typeof(UpdateNotices).Assembly.GetName().Version.Major);

        /// <summary>The last major version with a latest.json of its own (lib/v1, lib/v2, lib/v3). Every later one is
        /// named in lib/v3 too: from 3.0.0 on a release's minHostStub alone says which settings action may take it.</summary>
        public const int LastLine = 3;

        /// <summary>The latest.json of a major version's line: lib/v1, lib/v2, and lib/v3 for 3 and every later one.</summary>
        public static string LatestUrlOf(int major) =>
            "https://raw.githubusercontent.com/" + FrameworkRepo + "/main/lib/v" + Math.Min(major, LastLine) + "/latest.json";

        private const string FrameworkRepo = "aaskjer/UIFramework-Streamer.bot";

        /// <summary>What a notice's text says before its list of updates ("Updates are out: " after the bell), with
        /// {count} filled in; empty when the list comes first.</summary>
        private static string Head(string template, int count)
        {
            int at = (template ?? "").IndexOf("{updates}", StringComparison.Ordinal);
            return at <= 0 ? "" : template.Substring(0, at).Replace("{count}", count.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>A release's page on GitHub; without a tag, the repository's releases.</summary>
        private static string ReleaseUrl(string repo, string tag) =>
            "https://github.com/" + repo + "/releases" + (string.IsNullOrWhiteSpace(tag) ? "" : "/tag/" + tag);

        // ---- What tests change: the shared file's folder, how a URL is fetched, the clock, the run, background checks. ----
        /// <summary>The UIFramework folder in Streamer.bot's: the shared file, loader.json and lib\ lie in it.</summary>
        public static string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UIFramework");
        /// <summary>Fetches a URL's body; throws when it cannot.</summary>
        public static Func<string, string> Fetch = FetchFromWeb;
        /// <summary>The clock, in UTC.</summary>
        public static Func<DateTime> Now = () => DateTime.UtcNow;
        /// <summary>The id of this Streamer.bot run; by default the process id and its start time.</summary>
        public static Func<string> Session = ProcessStart;
        /// <summary>Whether a check runs on its own task; false runs it before the caller goes on.</summary>
        public static bool InBackground = true;

        private static readonly object Gate = new object();
        private static readonly HashSet<string> Running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The shared file, updates.json in <see cref="Folder"/>.</summary>
        public static string StatePath => Path.Combine(Folder, "updates.json");

        /// <summary>
        /// Null: nothing more this Streamer.bot run (said already, nothing new, or this game does not want notices); stop
        /// asking. Empty: not yet; ask again in a few seconds. Otherwise the notice as JSON, for this game to deliver:
        /// <c>{ "chat": [ "line", ... ], "toast": [ { "title", "text", "always" } ], "log": [ "line with link", ... ] }</c>,
        /// in this game's window language unless a game gave texts of its own.
        /// </summary>
        /// <param name="host">The game's host id ("hangman").</param>
        /// <param name="title">The game's name as the notice should read it.</param>
        /// <param name="version">The version that runs ("v13.1.1").</param>
        /// <param name="releases">The game's GitHub repository ("aaskjer/Hangman-Game"); null: no notice for the game itself.</param>
        /// <param name="settingsFile">The settings file, relative to the Streamer.bot folder: its layout file lies in the folder UIFramework next to it.</param>
        /// <param name="options">The game's <c>UiWindow.Updates</c> as JSON (<c>chat</c>, <c>chatText</c>, <c>toast</c>,
        /// <c>toastAlways</c>, <c>toastTitle</c>, <c>toastText</c>); null: chat with the framework's text, a toast only
        /// while no broadcaster account is connected.</param>
        public static string DueJson(string host, string title, string version, string releases, string settingsFile, string options)
        {
            try
            {
                var layout = LayoutOf(settingsFile);
                bool wants = layout == null || layout.UpdateNotices;
                var own = Parse(options);
                var now = Now();
                lock (Gate)
                {
                    var state = Read();
                    var run = ThisRun(state, now);
                    Enter(run, host, title, version, releases, wants, own, layout);
                    Write(state);
                    if ((bool?)run["notified"] == true || !wants)
                        return null;
                    if (now - Time(run["first"]) < Delay)
                    {
                        StartChecks(state, run);
                        return "";
                    }
                }

                lock (Gate)
                {
                    var state = Read();
                    var run = ThisRun(state, now);
                    if ((bool?)run["notified"] == true)
                        return null;
                    if (StartChecks(state, run))
                        return "";   // an answer is not fresh yet: the notice waits for it

                    var checks = Obj(state, "checks");
                    var framework = checks["framework"] as JObject;
                    var latest = Web.ParseVersion((string)framework?["version"]);
                    var needs = Web.ParseVersion((string)framework?["minHostStub"]);
                    var installed = NewestInstalled();
                    // The language the game fixes for its window (InLanguage), as its window told it, else the user's.
                    var lang = Conventions.Load((string)((state["languages"] as JObject)?[host ?? ""] as JValue) ?? layout?.Language ?? "en").Lang;
                    var games = Obj(run, "games");
                    var me = games[host ?? ""] as JObject;
                    // The game whose texts say it, what the notice says, and what its line in the log adds to that.
                    var items = new List<(JObject Game, string Says, string Detail)>();

                    foreach (var game in games.Properties().Select(p => p.Value).OfType<JObject>().Where(g => (bool?)g["wants"] != false))
                    {
                        string name = (string)game["title"] ?? "?", running = (string)game["version"], repo = (string)game["releases"];
                        string tag = string.IsNullOrWhiteSpace(repo) ? null : (string)(checks["game:" + repo] as JObject)?["tag"];
                        if (tag != null && Web.IsNewerVersion(tag, running))
                        {
                            items.Add((game, name + " " + tag, " (this Streamer.bot runs " + running + "): " + ReleaseUrl(repo, tag)));
                        }
                        var stub = Web.ParseVersion((string)Obj(state, "stubs")[(string)game["host"] ?? ""]);
                        if (latest != null && needs != null && stub != null && needs > stub)
                        {
                            items.Add((game, Format(lang, "update.chat.reimport", name), " - its settings action is " + Tag(stub) + ", UIFramework " + Tag(latest)
                                + " needs " + Tag(needs) + (string.IsNullOrWhiteSpace(repo) ? "" : ": " + ReleaseUrl(repo, tag))));
                        }
                    }
                    if (latest != null && installed != null && latest > installed && Offered(latest, games))
                    {
                        items.Add((me, "UIFramework " + Tag(latest), " (installed: " + Tag(installed) + "; open the settings of any extension to update it): "
                            + ReleaseUrl(FrameworkRepo, Tag(latest))));
                    }

                    run["notified"] = true;
                    Write(state);
                    if (items.Count == 0)
                        return null;

                    // Games with the same texts share one message; UIFramework goes with the game that delivers.
                    var chat = new List<KeyValuePair<string, List<string>>>();
                    var toast = new List<KeyValuePair<string, List<string>>>();
                    var toastShape = new Dictionary<string, JObject>(StringComparer.Ordinal);
                    foreach (var item in items)
                    {
                        var o = item.Game?["options"] as JObject;
                        if ((bool?)o?["chat"] != false)
                            Add(chat, (string)o?["chatText"] ?? Text(lang, "update.chat"), item.Says);
                        if ((bool?)o?["toast"] != false)
                        {
                            var shape = new JObject
                            {
                                ["title"] = (string)o?["toastTitle"] ?? Text(lang, "update.toast.title"),
                                ["text"] = (string)o?["toastText"] ?? Text(lang, "update.toast"),
                                ["always"] = (bool?)o?["toastAlways"] == true
                            };
                            string key = shape.ToString(Formatting.None);
                            toastShape[key] = shape;
                            Add(toast, key, item.Says);
                        }
                    }

                    // An update's line in the log starts as the chat line that names it does, in the game's language and
                    // its own words, so a search for them finds the line beside Streamer.bot's copy of the chat message.
                    // What the line adds (the version that runs, the link) is in English, as the rest of the log.
                    string Words((JObject Game, string Says, string Detail) item)
                    {
                        var o = item.Game?["options"] as JObject;
                        if ((bool?)o?["chat"] != false) return (string)o?["chatText"] ?? Text(lang, "update.chat");
                        if ((bool?)o?["toast"] != false) return (string)o?["toastText"] ?? Text(lang, "update.toast");
                        return Text(lang, "update.chat");
                    }
                    var log = new JArray();
                    foreach (var item in items)
                    {
                        string words = Words(item);
                        log.Add(Head(words, items.Count(i => Words(i) == words)) + item.Says + item.Detail);
                    }
                    var answer = new JObject
                    {
                        ["chat"] = new JArray(chat.Select(g => (object)Fill(g.Key, g.Value)).ToArray()),
                        ["toast"] = new JArray(toast.Select(g => (object)new JObject
                        {
                            ["title"] = Fill((string)toastShape[g.Key]["title"], g.Value),
                            ["text"] = Fill((string)toastShape[g.Key]["text"], g.Value),
                            ["always"] = toastShape[g.Key]["always"]
                        }).ToArray()),
                        ["log"] = log
                    };
                    return answer.ToString(Formatting.None);
                }
            }
            catch (IOException)
            {
                return "";   // the shared file is held: asked again in a few seconds
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>As <see cref="DueJson"/> with the framework's texts, for the host block of UIFramework 1.3.0: null,
        /// empty, or the chat line followed by the log lines.</summary>
        public static string[] Due(string host, string title, string version, string releases, string settingsFile)
        {
            string answer = DueJson(host, title, version, releases, settingsFile, null);
            if (answer == null) return null;
            if (answer.Length == 0) return new string[0];
            var json = JObject.Parse(answer);
            var lines = new List<string>();
            lines.AddRange(((JArray)json["chat"]).Select(l => (string)l).Take(1));
            if (lines.Count == 0) lines.Add("");
            lines.AddRange(((JArray)json["log"]).Select(l => (string)l));
            return lines.ToArray();
        }

        private static JObject Parse(string options)
        {
            try { return string.IsNullOrWhiteSpace(options) ? null : JObject.Parse(options); }
            catch (Exception) { return null; }
        }

        private static void Add(List<KeyValuePair<string, List<string>>> groups, string key, string item)
        {
            var group = groups.FirstOrDefault(g => g.Key == key);
            if (group.Value == null)
            {
                group = new KeyValuePair<string, List<string>>(key, new List<string>());
                groups.Add(group);
            }
            group.Value.Add(item);
        }

        /// <summary>A notice's text with its placeholders: {updates} the list, {count} how many.</summary>
        private static string Fill(string template, List<string> updates) =>
            (template ?? "{updates}").Replace("{updates}", string.Join(", ", updates)).Replace("{count}", updates.Count.ToString(CultureInfo.InvariantCulture));

        /// <summary>The window, when it opens: the game and the version that runs, for this run's notice, and the
        /// version of its settings action, so a release that needs a newer one can be said.</summary>
        /// <param name="host">The extension's host id ("hangman"); without one nothing is entered.</param>
        /// <param name="title">Its name as the notice should read it.</param>
        /// <param name="version">The version that runs ("v13.1.1").</param>
        /// <param name="releases">Its GitHub repository; null: no notice for the extension itself.</param>
        /// <param name="settingsFile">Its settings file; the layout file beside it says whether it wants notices.</param>
        /// <param name="stubVersion">The version of its settings action; empty keeps the one entered before.</param>
        /// <param name="options">Its <c>UiWindow.Updates</c> as JSON, as for <see cref="DueJson"/>.</param>
        /// <param name="language">The language the game fixes for its window (<c>UiWindow.InLanguage</c>), null when it
        /// fixes none. The game's notice is in that language, also on later starts: the game's Init() does not say it.</param>
        public static void Register(string host, string title, string version, string releases, string settingsFile, string stubVersion, string options = null, string language = null)
        {
            if (string.IsNullOrWhiteSpace(host)) return;
            try
            {
                var layout = LayoutOf(settingsFile);
                lock (Gate)
                {
                    var state = Read();
                    Enter(ThisRun(state, Now()), host, title, version, releases, layout == null || layout.UpdateNotices, Parse(options), layout);
                    if (!string.IsNullOrWhiteSpace(stubVersion))
                        Obj(state, "stubs")[host] = stubVersion;
                    if (!string.IsNullOrWhiteSpace(language))
                        Obj(state, "languages")[host] = language.Trim();
                    else
                        (state["languages"] as JObject)?.Remove(host);
                    Write(state);
                }
            }
            catch (Exception) { }
        }

        /// <summary>The newest UIFramework.dll under lib\&lt;version&gt;\, or this one's version when none is there.</summary>
        public static Version NewestInstalled()
        {
            Version newest = null;
            string lib = Path.Combine(Folder, "lib");
            if (Directory.Exists(lib))
                foreach (var dir in Directory.GetDirectories(lib))
                {
                    var version = Web.ParseVersion(Path.GetFileName(dir));
                    if (version != null && File.Exists(Path.Combine(dir, "UIFramework.dll")) && (newest == null || version > newest))
                        newest = version;
                }
            return newest ?? Web.ParseVersion(typeof(UpdateNotices).Assembly.GetName().Version.ToString(3));
        }

        // ---- This Streamer.bot run ---------------------------------------------------------------------------------

        /// <summary>The part of the file about this Streamer.bot run; a new run starts it afresh.</summary>
        private static JObject ThisRun(JObject state, DateTime now)
        {
            string id = Session();
            var run = state["run"] as JObject;
            if (run == null || (string)run["id"] != id)
            {
                run = new JObject { ["id"] = id, ["first"] = now.ToString("o", CultureInfo.InvariantCulture), ["games"] = new JObject() };
                state["run"] = run;
            }
            return run;
        }

        private static void Enter(JObject run, string host, string title, string version, string releases, bool wants, JObject options, LayoutFile layout)
        {
            if (string.IsNullOrWhiteSpace(host)) return;
            Obj(run, "games")[host] = new JObject
            {
                ["host"] = host, ["title"] = string.IsNullOrWhiteSpace(title) ? host : title, ["version"] = version,
                ["releases"] = string.IsNullOrWhiteSpace(releases) ? null : releases.Trim(), ["wants"] = wants,
                ["options"] = options,
                // What the game's own layout file says of UIFramework's releases, which its settings action reads too.
                ["autoUpdate"] = layout == null || layout.AutoUpdate,
                ["skipVersion"] = (string)(layout?.Root["skipVersion"] as JValue)
            };
        }

        /// <summary>Whether the settings of some game of this run would offer UIFramework's newest release, as the
        /// settings action decides it: none does when <c>loader.json</c> beside the DLL switches the release check off
        /// or skips that version, and a game does not whose own layout file says so. A <c>loader.json</c> that cannot be
        /// read counts as empty, as there. A release declined with "No" was named in chat on every start, with a log
        /// line that sent the streamer to settings which did not offer it.</summary>
        private static bool Offered(Version latest, JObject games)
        {
            JObject loader;
            string path = Path.Combine(Folder, "loader.json");
            try { loader = File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : new JObject(); }
            catch (Exception) { loader = new JObject(); }
            if (SwitchedOff(loader["autoUpdate"]) || Skips(loader["skipVersion"], latest))
                return false;
            return games.Properties().Select(p => p.Value).OfType<JObject>().Any(g => !SwitchedOff(g["autoUpdate"]) && !Skips(g["skipVersion"], latest));
        }

        private static bool SwitchedOff(JToken token) => token != null && token.Type == JTokenType.Boolean && !(bool)token;

        // A version where one belongs; a list or an object there counts as missing, as in the settings action.
        private static bool Skips(JToken token, Version latest) => token is JValue && Equals(Web.ParseVersion((string)token), latest);

        private static string ProcessStart()
        {
            using (var process = Process.GetCurrentProcess())
                return process.Id.ToString(CultureInfo.InvariantCulture) + "@" + process.StartTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        private static LayoutFile LayoutOf(string settingsFile)
        {
            if (string.IsNullOrWhiteSpace(settingsFile)) return null;
            string path = Path.IsPathRooted(settingsFile) ? settingsFile : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, settingsFile);
            return LayoutFile.Find(path);
        }

        // ---- The checks --------------------------------------------------------------------------------------------

        /// <summary>Starts the checks this run's notice needs whose answer is older than <see cref="CheckEvery"/> (an
        /// hour after a failure), each once at a time. True while any of them has no answer yet, or UIFramework's own has
        /// failed: offline, the notice waits and the check is tried again an hour later (see <see cref="Holds"/>).</summary>
        private static bool StartChecks(JObject state, JObject run)
        {
            var checks = Obj(state, "checks");
            var wanted = new Dictionary<string, Func<JObject>>(StringComparer.OrdinalIgnoreCase) { ["framework"] = CheckFramework };
            foreach (var game in Obj(run, "games").Properties().Select(p => p.Value).OfType<JObject>())
            {
                string repo = (string)game["releases"];
                if (!string.IsNullOrWhiteSpace(repo) && (bool?)game["wants"] != false)
                    wanted["game:" + repo] = () => CheckGame(repo);
            }
            bool waiting = false;
            foreach (var check in wanted)
            {
                var answer0 = checks[check.Key] as JObject;
                if (Holds(check.Key, answer0)) waiting = true;
                if (!Stale(answer0)) continue;
                waiting = true;
                if (!Running.Add(check.Key)) continue;
                var job = check;
                Action work = () =>
                {
                    JObject answer;
                    try { answer = job.Value(); }
                    catch (Exception ex) { answer = new JObject { ["failed"] = ex.Message }; }
                    answer["at"] = Now().ToString("o", CultureInfo.InvariantCulture);
                    try
                    {
                        lock (Gate)
                        {
                            var fresh = Read();
                            Obj(fresh, "checks")[job.Key] = answer;
                            Write(fresh);
                        }
                    }
                    catch (Exception) { }
                    finally { lock (Gate) Running.Remove(job.Key); }
                };
                if (InBackground) Task.Run(work);
                else
                {
                    // Tests: the check runs here, and its answer is in the file before the caller reads it again.
                    System.Threading.Monitor.Exit(Gate);
                    try { work(); }
                    finally { System.Threading.Monitor.Enter(Gate); }
                }
            }
            if (!InBackground && wanted.Count > 0)
            {
                var fresh = Obj(Read(), "checks");
                waiting = wanted.Keys.Any(k => !(fresh[k] is JObject a) || Holds(k, a) || Stale(a));
                foreach (var p in fresh.Properties().ToList()) checks[p.Name] = p.Value.DeepClone();
            }
            return waiting;
        }

        /// <summary>Whether a check that failed keeps the notice waiting. UIFramework's own does: it fails when there is
        /// no network, and then nothing is known. A game's does not: a repository without a release, a renamed one or
        /// GitHub's rate limit left every other game, and UIFramework, without their notice too; that game is left out
        /// of this run's notice and asked again an hour later.</summary>
        private static bool Holds(string check, JObject answer) =>
            answer != null && answer["failed"] != null && string.Equals(check, "framework", StringComparison.OrdinalIgnoreCase);

        private static bool Stale(JObject check)
        {
            if (check == null) return true;
            return Now() - Time(check["at"]) >= (check["failed"] != null ? RetryAfterFailure : CheckEvery);
        }

        private static DateTime Time(JToken value) =>
            DateTime.TryParse((string)value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at) ? at.ToUniversalTime() : DateTime.MinValue;

        private static JObject CheckFramework()
        {
            var latest = JObject.Parse(Fetch(FrameworkLatestUrl));
            return new JObject { ["version"] = (string)latest["version"], ["minHostStub"] = (string)latest["minHostStub"] };
        }

        private static JObject CheckGame(string releases)
        {
            string tag = Web.NewestTag(Fetch(Web.ReleasesUrl(releases)));
            if (tag == null) throw new InvalidOperationException(releases + " has no published release.");
            return new JObject { ["tag"] = tag };
        }

        private static string FetchFromWeb(string url)
        {
            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
            {
                client.DefaultRequestHeaders.Add("User-Agent", "UIFramework-UpdateNotices");
                if (url.StartsWith("https://api.github.com/", StringComparison.OrdinalIgnoreCase))
                    client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
                return client.GetStringAsync(url).GetAwaiter().GetResult();
            }
        }

        // ---- The shared file ---------------------------------------------------------------------------------------

        /// <summary>The shared state. One that does not parse starts afresh; one that cannot be read (another program
        /// holds it) throws, so nothing is written over what every project keeps there.</summary>
        private static JObject Read()
        {
            if (!File.Exists(StatePath))
                return new JObject();
            string json = JsonText.ReadFile(StatePath);
            try { return JsonText.Object(json); }
            catch (Exception) { return new JObject(); }
        }

        private static void Write(JObject state)
        {
            Directory.CreateDirectory(Folder);
            SettingsStore.WriteAllTextAtomic(StatePath, state.ToString(Formatting.Indented));
        }

        private static JObject Obj(JObject parent, string key)
        {
            if (parent[key] is JObject child) return child;
            child = new JObject();
            parent[key] = child;
            return child;
        }

        private static string Tag(Version version) => "v" + version.Major + "." + version.Minor + "." + Math.Max(0, version.Build);

        private static string Text(Lang lang, string key) =>
            lang.Ui.TryGetValue(key, out var own) ? own : Conventions.Default.Lang.Ui.TryGetValue(key, out var english) ? english : key;

        // Filled as the window fills its texts: a language file beside Streamer.bot (UIFramework\lang) with broken braces
        // threw here, and the run's whole notice was lost.
        private static string Format(Lang lang, string key, params object[] args) => UIFramework.Text.Fill(Text(lang, key), args);
    }
}

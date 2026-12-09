using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>
    /// How a host's window is put together: what it is called, where its settings live, which pages it shows.
    /// Phase 1: pages are built by code (the host's or the framework's standard pages). Phase 2 adds pages built
    /// from the host's schema; this class stays the single description the shell reads.
    /// </summary>
    public sealed class WindowSpec
    {
        /// <summary>Shown in the title bar and on the About page: "Blackjack Game".</summary>
        public string Title;

        /// <summary>The host's release tag, "v16.3.1". Compared against GitHub's latest release.</summary>
        public string Version;

        /// <summary>"owner/repo" on GitHub. Gives the repository link, the releases link and the update check.</summary>
        public string GitHubRepo;

        public string LogoUrl;

        /// <summary>Prefix for every log line the framework writes for this host: "[Blackjack Game/Settings]".</summary>
        public string LogPrefix = "[UIFramework]";

        /// <summary>Full path of the host's settings file. The layout file lives next to it.</summary>
        public string SettingsPath;

        /// <summary>Every setting with its default. The window reads a missing key from here, Reset writes these.</summary>
        public JObject Defaults = new JObject();

        public double Width = 620, Height = 720, MinWidth = 560, MinHeight = 560;

        public readonly List<PageSpec> Pages = new List<PageSpec>();

        /// <summary>Pages as the spec JSON names them; <see cref="Resolve"/> turns them into <see cref="Pages"/>.</summary>
        public readonly List<SpecPage> SpecPages = new List<SpecPage>();

        /// <summary>Sections shown only while a condition holds, by their declared (English) name.</summary>
        public readonly Dictionary<string, string> SectionConditions = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Sections whose heading reads otherwise while a condition holds ("Free Game Check and Game Sale
        /// Check" while one switch joins the two).</summary>
        public readonly List<SectionTitle> SectionTitles = new List<SectionTitle>();

        /// <summary>Fixed sample values for the chat preview, by placeholder. Live ones (points name, amounts)
        /// are added by <see cref="Resolve"/>.</summary>
        public readonly Dictionary<string, string> Samples = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Language code for the conventions' labels; null takes the layout file's, then "en".</summary>
        public string Language;

        /// <summary>How the messages write their placeholders (<see cref="TokenStyle"/>): null or "braces" for {name},
        /// "percent" for %name%. A message can say its own.</summary>
        public string PlaceholderStyle;

        /// <summary>Every setting after <see cref="Resolve"/>, completed.</summary>
        public readonly List<Setting> ResolvedSettings = new List<Setting>();

        /// <summary>Old key to canonical key, for the store's migration on load.</summary>
        public readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, double> AliasFactors = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>An old key two or more settings share (one old switch that became two): the further canonical keys.</summary>
        public readonly Dictionary<string, List<string>> AliasesShared = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        /// <summary>The actions a version before this window kept its settings in (<c>window.adopt</c>): while
        /// nothing has been saved yet, their values come into the window as unsaved changes (<see cref="Adoption"/>).</summary>
        public readonly List<AdoptSource> Adopt = new List<AdoptSource>();
        /// <summary>The actions of Streamer.bot the window watches (<c>window.actions</c>): conditions and switches
        /// name them, and follow whether they are there and enabled (<see cref="ActionWatch"/>).</summary>
        public readonly List<WatchedAction> Actions = new List<WatchedAction>();
        /// <summary>What the version before shipped where the user was to put a value (<c>window.adoptExcept</c>,
        /// "&lt;&lt; YOUR_* &gt;&gt;"): an old value that still reads so is left out. <c>*</c> stands for any text.</summary>
        public readonly List<string> AdoptExcept = new List<string>();

        /// <summary>Sample answers for the preview: action key to what the host would answer (text or JSON).</summary>
        public readonly Dictionary<string, string> Answers = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The message templates for the Messages page, in picker order. Empty: no Messages page.</summary>
        public readonly List<MessageDef> Messages = new List<MessageDef>();

        /// <summary>Sample values for the chat preview, read live from the window (points name, separator).</summary>
        public Func<PageContext, Dictionary<string, string>> SampleValues;

        /// <summary>Tooltip for a placeholder chip: (message key, token) to text, or null for none.</summary>
        public Func<string, string, string> TokenHelp;

        /// <summary>The conventions' <see cref="TokenHelp"/> the schema's resolve set: while TokenHelp is still this
        /// one, it is set again for the window's language on every resolve. One the host set itself stays.</summary>
        internal Func<string, string, string> TokenHelpFromConventions;

        /// <summary>The keys of the four sender switches on the Messages page. Defaults are the canonical names;
        /// a host still on its old names sets its own.</summary>
        public SenderKeys Senders = new SenderKeys();

        public AboutSpec About = new AboutSpec();
        public LogSpec Log = new LogSpec();

        /// <summary>Streamer.bot's own log as a page (<c>window.streamerBotLog</c>, <see cref="StreamerBotLogPage"/>),
        /// for a project that logs there instead of writing a file of its own.</summary>
        public readonly StreamerBotLogSpec SbLog = new StreamerBotLogSpec();
        public readonly List<HelpSection> Help = new List<HelpSection>();
        /// <summary>The game's custom triggers (schema: window.triggers): listed on the Help page, each with a button
        /// that has the game fire it with its sample values.</summary>
        public readonly List<Declared> Triggers = new List<Declared>();
        /// <summary>The game action's methods for an Execute C# Method sub-action (window.methods), listed there too.</summary>
        public readonly List<Declared> Methods = new List<Declared>();

        /// <summary>What <see cref="Resolve"/> found wrong with the schema or the spec (an unknown kind, a
        /// requirement on a key that is not there): listed under the red "i" in the header, so the
        /// host's author sees it without reading Streamer.bot's log.</summary>
        /// <summary>Whether the host builds the pages the spec marks as custom (<see cref="IHostHooks.BuildPage"/>): a
        /// host in code does, a game behind the generic settings action cannot, and is told so.</summary>
        public bool HostBuildsPages = true;
        /// <summary>Whether the host reads and writes Streamer.bot's persisted globals for the window
        /// (<see cref="IHostHooks.HasGlobals"/>): the shell says so before it resolves. Without it a setting kept in a
        /// global (<c>global</c>) is shown locked.</summary>
        public bool HostHasGlobals;
        public readonly List<string> Problems = new List<string>();
        /// <summary>What reading the window's declaration found (a tour stop that is none, a help line of no kind):
        /// kept apart, since <see cref="Problems"/> is gathered anew with every resolve, and added to it there.</summary>
        public readonly List<string> ReadProblems = new List<string>();

        /// <summary>The settings behind the header pills, for the checks.</summary>
        public readonly List<string> HeaderPillKeys = new List<string>();

        /// <summary>Pills shown in the header next to the page title, redrawn when any control changes.</summary>
        public readonly List<HeaderPill> HeaderPills = new List<HeaderPill>();
        /// <summary>The pill for a detected points system, so a second resolve replaces it instead of adding one.</summary>
        public HeaderPill CurrencyPill;

        /// <summary>Combinations the window should warn about before saving. Returns the problems, or empty.</summary>
        public Func<JObject, List<string>> Warnings;

        /// <summary>Pulls saved values into range before the file is written.</summary>
        public Action<JObject> Clamp;

        /// <summary>Kept after <see cref="Entry.Prepare"/>, so the shell can resolve again after a layout change.</summary>
        public Schema Schema;
        public Conventions Conventions;
        public LayoutFile Layout;

        /// <summary>The settings action is one from before 0.4.0, which reads the layout file next to the settings
        /// file: the window keeps its files there instead of in the folder UIFramework (<see cref="ProjectFolder"/>).</summary>
        public bool FilesBeside;

        /// <summary>The window as the project declares it, without the user's layout, in the layout file's shape
        /// (<see cref="LayoutDefault"/>): what the shell writes beside the layout file. Null before the first
        /// <see cref="Entry.Prepare"/>.</summary>
        public JObject DeclaredLayout;

        /// <summary>The customise mode is on; survives the reopen that every layout change asks for.</summary>
        public bool Customizing;

        /// <summary>The languages the window offers: English, and every language the game brings texts for
        /// (Lang("de") in its block, even with no texts, offers German from the conventions alone).</summary>
        public List<string> Languages = new List<string> { "en" };

        /// <summary>The languages of the user's own next to the settings file (<see cref="UIFramework.OwnLanguage"/>);
        /// their codes are among <see cref="Languages"/>.</summary>
        public List<OwnLanguage> OwnLanguages = new List<OwnLanguage>();

        /// <summary>The one of them the window is in, or null.</summary>
        public OwnLanguage OwnLanguage;

        /// <summary>The game locked its layout: no customise mode, and the user's renames, moves, hidden fields and
        /// accent colour from uiframework.layout.json are not applied. Theme and language stay the user's.</summary>
        public bool Locked;

        /// <summary>The oldest UIFramework the window works with (<c>requires</c>, "2.1.0"), or null. The settings
        /// action reads it from the schema and offers the update instead of opening the window with an older DLL.</summary>
        public string Requires;

        /// <summary>The groups of pages in the rail as the window declares them (<c>groups</c>), in order.</summary>
        public readonly List<PageGroup> Groups = new List<PageGroup>();

        /// <summary>The groups the rail shows, as <see cref="Resolve"/> leaves them: those of <see cref="Groups"/> that can
        /// work, each with its heading in the window's language (or as the user renamed it) and its pages as the user's
        /// layout has them, in the rail's order. A group left without a page has no heading outside the customise mode.</summary>
        public readonly List<PageGroup> RailGroups = new List<PageGroup>();

        /// <summary>The page to show after a reopen, by id.</summary>
        public string ReopenPageId;

        /// <summary>The tab each page with tabs showed last, by page id, while the window is open: a rebuild (a theme
        /// switch, the customise mode, a reset) comes back to it. A window opened anew starts on every page's first.</summary>
        public readonly Dictionary<string, string> ShownTabs = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The tour of the window, stop by stop: shown on the window's first open (the layout file remembers
        /// it) and again from the header's ? button. Empty: no tour, no button.</summary>
        public readonly List<TourStop> Tour = new List<TourStop>();

        public string RepoUrl => string.IsNullOrEmpty(GitHubRepo) ? null : "https://github.com/" + GitHubRepo;
        public string ReleasesUrl => RepoUrl == null ? null : RepoUrl + "/releases";
    }

    public sealed class PageSpec
    {
        public string Id;
        public string Title;
        /// <summary>An emoji for the rail.</summary>
        public string Glyph;
        /// <summary>Builds the page's content. Standard pages set this to the framework's builder.</summary>
        public Func<PageContext, UIElement> Build;
        /// <summary>Docked at the bottom of the rail, like About.</summary>
        public bool Bottom;
        /// <summary>Hidden by the user's layout; shown dimmed in the customise mode only.</summary>
        public bool Hidden;
        /// <summary>The id of the group the page sits in in the rail, after the user's layout; null: in none.</summary>
        public string Group;
        /// <summary>The group the window declares the page in, whatever the user's layout says; null: in none.</summary>
        public string DeclaredGroup;
        /// <summary>The page's tabs in order, titles in the window's language; empty for a page without tabs.</summary>
        public readonly List<PageTab> Tabs = new List<PageTab>();
        /// <summary>The page's own preview button, shown on a tab without one of its own; null for none.</summary>
        public SpecPreview Preview;

        public PageSpec() { }

        public PageSpec(string id, string title, string glyph, Func<PageContext, UIElement> build, bool bottom = false)
        {
            Id = id; Title = title; Glyph = glyph; Build = build; Bottom = bottom;
        }
    }

    /// <summary>A tab of a page as the window shows it: its id, its title in the window's language, and its preview
    /// button (its own, else the page's), or null.</summary>
    public sealed class PageTab
    {
        public string Id, Title;
        public SpecPreview Preview;
    }

    /// <summary>One stop of the window's tour: what it points at, and what it says there. The target is a setting's
    /// key, "page:&lt;id&gt;" for a page in the rail, a part of the window (<see cref="Parts"/>), or null for a note in the
    /// middle of the window. Title and text null: the framework's own for that part, in the window's language.</summary>
    public sealed class TourStop
    {
        public string Target, Title, Text;
        /// <summary>The user may use the ringed part while the stop is up ("Try it yourself"): press the button,
        /// type into the field. Means nothing for a note in the middle.</summary>
        public bool Act;

        /// <summary>The parts of the window a stop can name. "start" and "end" are notes in the middle with the
        /// framework's welcome and goodbye.</summary>
        public static readonly string[] Parts =
            { "start", "end", "rail", "save", "saveExit", "cancel", "status", "reset", "resetPage", "theme", "customise", "tour", "search" };

        public TourStop() { }
        public TourStop(string target, string title = null, string text = null) { Target = target; Title = title; Text = text; }
    }

    public sealed class SenderKeys
    {
        public string UseBot = "useBot";
        public string SendAction = "sendAction";
        public string CooldownUseBot = "cooldownUseBot";
        public string CooldownSendAction = "cooldownSendAction";
        /// <summary>The group name in <see cref="MessageDef.Group"/> whose messages use the cooldown senders, as the game
        /// declares it.</summary>
        public string CooldownGroup = "Cooldown";
        /// <summary>That group's name in the window's language, set by the schema's resolve: the messages' groups are
        /// translated ("Abklingzeit"), the declared name stays as it is for the next language.</summary>
        public string CooldownGroupShown;

        /// <summary>Whether a message of this group uses the cooldown senders, in the declared or the shown wording.</summary>
        public bool IsCooldownGroup(string group) =>
            group != null && (group == CooldownGroup || (CooldownGroupShown != null && group == CooldownGroupShown));
        /// <summary>The key of the thousands separator setting, shown beside the message picker. Null hides it.</summary>
        public string NumberSeparator = "numberSeparator";
    }

    public sealed class MessageDef
    {
        public string Group, Key, Label, Help;
        public string[] Tokens = new string[0];
        /// <summary>The message writes its placeholders as %name% instead of {name} (placeholderStyle "percent").</summary>
        public bool Percent;
        /// <summary>Why the message is locked (a Set Argument sets it, or the project locks it), or null: its text is
        /// then shown and not edited.</summary>
        public string LockNote;

        /// <summary>A placeholder as this message's text carries it: {user}, or %user%.</summary>
        public string Placeholder(string token) => TokenStyle.Write(token, Percent);

        public MessageDef() { }

        public MessageDef(string group, string key, string label, string help, params string[] tokens)
        {
            Group = group; Key = key; Label = label; Help = help; Tokens = tokens ?? new string[0];
        }
    }

    /// <summary>How a message writes its placeholders: {name}, or %name% where a project's texts have always had it
    /// so (placeholderStyle "percent", on the window or on a single message).</summary>
    public static class TokenStyle
    {
        public const string Braces = "braces", Percent = "percent";

        /// <summary>Whether a declared style is the percent one; anything else, and none, is braces.</summary>
        public static bool IsPercent(string style) => string.Equals((style ?? "").Trim(), Percent, StringComparison.OrdinalIgnoreCase);

        /// <summary>Whether a declared style is one there is: none, braces or percent.</summary>
        public static bool Known(string style) => string.IsNullOrWhiteSpace(style) || IsPercent(style) || string.Equals(style.Trim(), Braces, StringComparison.OrdinalIgnoreCase);

        public static string Write(string token, bool percent) => percent ? "%" + token + "%" : "{" + token + "}";

        /// <summary>The names a text uses as placeholders in its style, each once, in order.</summary>
        public static IEnumerable<string> In(string text, bool percent) =>
            System.Text.RegularExpressions.Regex.Matches(text ?? "", percent ? @"%([A-Za-z][A-Za-z0-9_]*)%" : @"\{([A-Za-z][A-Za-z0-9_]*)\}")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct();
    }

    public sealed class AboutSpec
    {
        /// <summary>The game's credits under its name ("Blackjack by …"); none unless the game says so.</summary>
        public string Credits;
        /// <summary>Sections before the links: a heading, a note, then links.</summary>
        public readonly List<HelpSection> Sections = new List<HelpSection>();
        /// <summary>Extra links under "Links", after the repository and releases links the spec supplies.</summary>
        public readonly List<Link> Links = new List<Link>();
        /// <summary>The links every About page ends with (keys.json's <c>about.links</c>: the framework's page,
        /// Streamer.bot, the issue tracker); false leaves only the game's own.</summary>
        public bool ShowDefaultLinks = true;
        /// <summary>False leaves the Streamer.bot link out of the default links.</summary>
        public bool ShowStreamerBotLink = true;
    }

    public sealed class Link
    {
        public string Text, Url;
        public Link(string text, string url) { Text = text; Url = url; }
    }

    /// <summary>A custom trigger or a method the game declares for the streamer's own actions: its name, for a trigger
    /// the code it fires under, what it is for, and its arguments, each with a sample value (a trigger) or what it is
    /// (a method).</summary>
    public sealed class Declared
    {
        public string Name, Code, What;
        public readonly List<(string Name, string Text)> Args = new List<(string Name, string Text)>();
    }

    /// <summary>A heading with notes, command rows and links, for the Help and About pages.</summary>
    public sealed class HelpSection
    {
        public string Heading;
        public readonly List<HelpLine> Lines = new List<HelpLine>();

        public HelpSection(string heading) { Heading = heading; }

        public HelpSection Note(string text) { Lines.Add(new HelpLine { Note = text }); return this; }
        public HelpSection Command(string command, string what) { Lines.Add(new HelpLine { Command = command, What = what }); return this; }
        public HelpSection Link(string text, string url) { Lines.Add(new HelpLine { LinkText = text, Url = url }); return this; }
        /// <summary>Text redrawn from the live controls whenever the page is shown.</summary>
        public HelpSection Live(Func<PageContext, IEnumerable<string>> notes) { Lines.Add(new HelpLine { Live = notes }); return this; }
    }

    public sealed class HelpLine
    {
        public string Note, Command, What, LinkText, Url;
        public Func<PageContext, IEnumerable<string>> Live;
    }

    /// <summary>What the page of Streamer.bot's log shows: the lines that hold one of <see cref="Match"/> (all of
    /// them when it names none), from the folder Streamer.bot writes its log into.</summary>
    public sealed class StreamerBotLogSpec
    {
        /// <summary>The window declares the page.</summary>
        public bool Declared;
        public readonly List<string> Match = new List<string>();
        /// <summary>False: a line may run past the table's width, under a horizontal scrollbar. Otherwise the columns
        /// stay within it, and a line too long ends in an ellipsis (the box under the list has all of it).</summary>
        public bool? FitWidth;
        /// <summary>Another folder than Streamer.bot's (a test, the preview); null for <c>logs</c> beside Streamer.bot.</summary>
        public string Folder;
        public string FullFolder => Folder ?? System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
    }

    public sealed class LogSpec
    {
        /// <summary>Opened by the folder button, watched for new entries. Null hides the button. Relative to the
        /// Streamer.bot folder (<see cref="FullFolder"/>).</summary>
        public string Folder;
        /// <summary>The log files in the folder, "BJG-log*.txt": what the generic stub reads and the watcher
        /// follows. Null watches every file in the folder.</summary>
        public string Files;

        public string FullFolder
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Folder)) return null;
                try { return System.IO.Path.IsPathRooted(Folder) ? Folder : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Folder); }
                catch (Exception) { return null; }
            }
        }
        /// <summary>Columns after Time and Result: header and the field of <see cref="LogEntry.Fields"/> to show.</summary>
        public readonly List<LogColumn> Columns = new List<LogColumn>();
        /// <summary>Values for the Result filter, in order. Empty: built from the entries.</summary>
        public readonly List<string> Results = new List<string>();
        public readonly List<string> Platforms = new List<string> { "twitch", "youtube", "kick" };
        /// <summary>The bool setting behind "Write a log file per day". Null hides the switch.</summary>
        public string WriteLogKey;
        public string WriteLogLabel = "Write a log file per day";
        public string WriteLogHelp;
        /// <summary>Null: the framework's own text, in its language.</summary>
        public string EmptyText;
        /// <summary>True: the columns stay within the table's width, and a value too long ends in an ellipsis.
        /// Otherwise they are as wide as their contents, under a horizontal scrollbar.</summary>
        public bool? FitWidth;
        /// <summary>What a game declares for its results' colours (log.styles), in order: a result or a pattern with *
        /// ("WIN-*") and success, warning, muted, accent or none. The first that matches wins; a result none names is
        /// coloured by the words in it (<see cref="LogPage.DefaultStyle"/>).</summary>
        public readonly List<KeyValuePair<string, string>> Styles = new List<KeyValuePair<string, string>>();
        /// <summary>What a game declares its results are filtered by (log.outcome), in order: a result or a pattern and
        /// the filter value, "DUEL WIN" to "WIN".</summary>
        public readonly List<KeyValuePair<string, string>> Outcomes = new List<KeyValuePair<string, string>>();
        /// <summary>For a host in code: colours an outcome, ahead of <see cref="Styles"/>.</summary>
        public Func<string, PillStyle> ResultStyle;
        /// <summary>For a host in code: a raw result's filter value, ahead of <see cref="Outcomes"/>.</summary>
        public Func<string, string> Outcome;
    }

    public sealed class LogColumn
    {
        public string Header, Field;
        public LogColumn(string header, string field) { Header = header; Field = field; }
    }

    public enum PillStyle { Success, Warning, Muted, Accent, None, Danger }

    /// <summary>One line of the host's log. <see cref="LogEntry.Parse"/> reads the games' format:
    /// "[yyyy-MM-dd HH:mm:ss] RESULT | User: name | Platform: twitch | Bet: 100 | ...".</summary>
    public sealed class LogEntry
    {
        // Properties, not fields: the Log page's grid binds to them.
        public DateTime Timestamp { get; set; }
        public string Result { get; set; } = "";
        public string User { get; set; } = "";
        public string Platform { get; set; } = "";
        public string Raw { get; set; } = "";
        public Dictionary<string, string> Fields { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>A field by its key; "Word,Word was" names several, and the first one the line has is shown.</summary>
        public string Field(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name.IndexOf(',') >= 0)
            {
                foreach (var one in name.Split(','))
                {
                    string value = Field(one.Trim());
                    if (value.Length > 0) return value;
                }
                return "";
            }
            if (string.Equals(name, "User", StringComparison.OrdinalIgnoreCase)) return User;
            if (string.Equals(name, "Platform", StringComparison.OrdinalIgnoreCase)) return Platform;
            if (string.Equals(name, "Result", StringComparison.OrdinalIgnoreCase)) return Result;
            return Fields.TryGetValue(name, out var found) ? found : "";
        }

        public string SearchBlob
        {
            get
            {
                var parts = new List<string> { Result, User, Platform, Raw };
                parts.AddRange(Fields.Values);
                return string.Join(" ", parts).ToLowerInvariant();
            }
        }

        public static LogEntry Parse(string line)
        {
            var entry = new LogEntry { Timestamp = DateTime.MinValue, Raw = line ?? "" };
            if (string.IsNullOrEmpty(line)) return entry;
            int closeIdx = line[0] != '[' ? -1 : line.IndexOf(']');
            if (closeIdx < 0)
                return ParseColumns(line, entry);
            string payload = line.Substring(closeIdx + 1).TrimStart();
            if (payload.Length == 0)
                return entry;

            if (DateTime.TryParseExact(line.Substring(1, closeIdx - 1), "yyyy-MM-dd HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime stamp))
                entry.Timestamp = stamp;

            var parts = payload.Split(new[] { " | " }, StringSplitOptions.None);
            entry.Result = parts[0].Trim();
            for (int i = 1; i < parts.Length; i++)
                AddField(entry, parts[i]);
            return entry;
        }

        /// <summary>One "Key: value" segment: User and Platform to their own properties, the rest to the fields. A value
        /// in one pair of single quotes ('apfel') loses them.</summary>
        private static void AddField(LogEntry entry, string part)
        {
            int colon = part.IndexOf(':');
            if (colon <= 0) return;
            string key = part.Substring(0, colon).Trim();
            string value = part.Substring(colon + 1).Trim();
            if (value.Length >= 2 && value[0] == '\'' && value[value.Length - 1] == '\'' && value.IndexOf('\'', 1) == value.Length - 1)
                value = value.Substring(1, value.Length - 2);
            if (key.Length == 0) return;
            if (key.Equals("User", StringComparison.OrdinalIgnoreCase)) entry.User = value;
            else if (key.Equals("Platform", StringComparison.OrdinalIgnoreCase)) entry.Platform = value;
            else entry.Fields[key] = value;
        }

        /// <summary>An older line in columns, as games wrote them before the format above:
        /// "yyyy-MM-dd HH:mm:ss RESULT   user   [round] Key: value | Key: value". The result is the first word after the
        /// time, a user is a word followed by a run of spaces, a round sits in brackets; the rest reads as fields.
        /// Anything else stays a raw line without a time.</summary>
        private static LogEntry ParseColumns(string line, LogEntry entry)
        {
            if (line.Length < 21 || line[19] != ' ' ||
                !DateTime.TryParseExact(line.Substring(0, 19), "yyyy-MM-dd HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime stamp))
                return entry;
            entry.Timestamp = stamp;
            string rest = line.Substring(20).TrimStart();
            int space = rest.IndexOf(' ');
            entry.Result = (space < 0 ? rest : rest.Substring(0, space)).Trim();
            rest = space < 0 ? "" : rest.Substring(space).TrimStart();
            // A user: one word, then at least two spaces (the padding of its column), before the round or the details.
            int gap = rest.IndexOf("  ", StringComparison.Ordinal);
            if (gap > 0 && rest.Substring(0, gap).IndexOf(' ') < 0 && rest.Substring(0, gap).IndexOf(':') < 0)
            {
                entry.User = rest.Substring(0, gap);
                rest = rest.Substring(gap).TrimStart();
            }
            if (rest.StartsWith("[", StringComparison.Ordinal) && rest.IndexOf(']') > 0)
            {
                int close = rest.IndexOf(']');
                string round = rest.Substring(1, close - 1);
                int bar = round.IndexOf('|');
                entry.Fields["Round"] = (bar < 0 ? round : round.Substring(0, bar)).TrimStart('R', 'r');
                rest = rest.Substring(close + 1).TrimStart();
            }
            foreach (var part in rest.Split(new[] { " | " }, StringSplitOptions.None))
                AddField(entry, part);
            return entry;
        }
    }

    /// <summary>A pill in the header, redrawn from the live controls on every change.</summary>
    /// <summary>Another heading for a section while a condition holds: the section by its declared name, on one page
    /// or (without a page) wherever a section of that name is.</summary>
    public sealed class SectionTitle
    {
        public string Name, Page, Title, When;
    }

    /// <summary>One thing a header pill can say: its text, its tone (ok, warn, accent, else muted), its tooltip, and
    /// the condition it says it under (none: always).</summary>
    public sealed class PillState
    {
        public string When, Text, Tone, Tooltip;
        public List<Requirement.Part> Parts = new List<Requirement.Part>();

        public PillStyle Style
        {
            get
            {
                switch ((Tone ?? "").Trim().ToLowerInvariant())
                {
                    case "ok": case "success": return PillStyle.Success;
                    case "warn": case "warning": return PillStyle.Warning;
                    case "accent": return PillStyle.Accent;
                    default: return PillStyle.Muted;
                }
            }
        }

        /// <summary>The tones a state can name.</summary>
        public static readonly string[] Tones = { "ok", "warn", "accent", "muted" };
    }

    public sealed class HeaderPill
    {
        /// <summary>For a pill of several states: the states in order, the first that holds is shown. Null for a pill
        /// that follows a switch.</summary>
        public List<PillState> States;
        /// <summary>For a pill of several states: the tooltip of the state it shows now.</summary>
        public Func<PageContext, string> ReadTooltip;
        public string Tooltip;
        /// <summary>The tooltip as declared; <see cref="Tooltip"/> is it in the window's language.</summary>
        public readonly string Declared;
        /// <summary>Returns text and style; null text hides the pill.</summary>
        public Func<PageContext, (string Text, PillStyle Style)> Read;
        public HeaderPill(string tooltip, Func<PageContext, (string, PillStyle)> read) { Tooltip = tooltip; Declared = tooltip; Read = read; }
    }
}

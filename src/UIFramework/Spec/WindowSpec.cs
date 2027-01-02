using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// How a host's window is put together: what it is called, where its settings live, which pages it shows.
/// <see cref="Resolve"/> fills it from the host's schema; a host in code (the preview) builds one itself. It is
/// the single description the shell reads.
/// </summary>
public sealed class WindowSpec
{
    /// <summary>Shown in the title bar and on the About page: "Blackjack Game".</summary>
    public string Title;

    /// <summary>The host's release tag, "v16.3.1". Compared against GitHub's latest release.</summary>
    public string Version;

    /// <summary>"owner/repo" on GitHub. Gives the repository link, the releases link and the update check.</summary>
    public string GitHubRepo;

    /// <summary>The project's logo as a URL (<c>logo</c>): the window's icon and the picture on the About page;
    /// null for none.</summary>
    public string LogoUrl;

    /// <summary>Prefix for every log line the framework writes for this host: "[Blackjack Game/Settings]".</summary>
    public string LogPrefix = "[UIFramework]";

    /// <summary>Full path of the host's settings file. The window's own files lie in the folder UIFramework next to it.</summary>
    public string SettingsPath;

    /// <summary>Every setting with its default. The window reads a missing key from here, Reset writes these.</summary>
    public JObject Defaults = [];

    /// <summary>The window's size as it opens, and the least it can be made.</summary>
    public double Width = 620, Height = 720, MinWidth = 560, MinHeight = 560;

    /// <summary>The largest width the window can be made; infinite where the project sets none. The same as
    /// <see cref="MinWidth"/>: the width is fixed.</summary>
    public double MaxWidth = double.PositiveInfinity;

    /// <summary>The window has one width, and only its height can be changed.</summary>
    public bool FixedWidth => MaxWidth <= MinWidth;

    /// <summary>The pages in the rail's order, each with its builder: what <see cref="Resolve"/> makes of
    /// <see cref="SpecPages"/>, or what a host in code adds itself.</summary>
    public readonly List<PageSpec> Pages = [];

    /// <summary>Pages as the spec JSON names them; <see cref="Resolve"/> turns them into <see cref="Pages"/>.</summary>
    public readonly List<SpecPage> SpecPages = [];

    /// <summary>Sections shown only while a condition holds, by their declared (English) name.</summary>
    public readonly Dictionary<string, string> SectionConditions = new(StringComparer.Ordinal);

    /// <summary>Sections whose heading reads otherwise while a condition holds ("Free Game Check and Game Sale
    /// Check" while one switch joins the two).</summary>
    public readonly List<SectionTitle> SectionTitles = [];

    /// <summary>Sections whose fields stay in them in the customise mode (<c>keepFields</c>): no field leaves such a
    /// section and none joins it, while the section itself still moves as a whole. The user's layout can say
    /// otherwise for each section.</summary>
    public readonly List<KeptSection> KeptSections = [];

    /// <summary>Sections the project puts side by side (<c>row</c>): those naming the same row, one after the other,
    /// share a line, as the layout file's <c>sections.&lt;page&gt;.&lt;name&gt;.row</c> puts them. The user's layout has
    /// the last word.</summary>
    public readonly List<DeclaredRow> SectionRows = [];

    /// <summary>The row the project declares for the section of that name on that page and tab (<paramref name="tab"/>
    /// null: a page without tabs); null where it declares none. The last declaration that fits wins.</summary>
    internal string DeclaredRowOf(string name, string page, string tab) =>
        name == null ? null : SectionRows.LastOrDefault(r => r.Is(name, page, tab))?.Row;

    /// <summary>Whether the project puts that section under the one before it in its row (<c>under</c>).</summary>
    internal bool DeclaredUnder(string name, string page, string tab) =>
        name != null && SectionRows.LastOrDefault(r => r.Is(name, page, tab))?.Under == true;

    /// <summary>Sections the project puts into another one (<c>inside</c>), below that one's heading, as the customise mode
    /// puts them into a section of the user's own. The one around them needs no field. The user's layout has the last
    /// word.</summary>
    public readonly List<NestedSection> NestedSections = [];

    /// <summary>The section the project puts the one of that name into on that page and tab; null where it stands on the
    /// page itself. The last declaration that fits wins.</summary>
    internal string DeclaredInsideOf(string name, string page, string tab) =>
        name == null ? null : NestedSections.LastOrDefault(n => n.Is(name, page, tab))?.Inside;

    /// <summary>Whether the project puts sections into the one of that name on that page and tab.</summary>
    internal bool DeclaredHolder(string name, string page, string tab) => NestedSections.Any(n => n.Inside == name && n.Is(n.Name, page, tab));

    /// <summary>Sections the project pins to a place on their page (<c>pin</c>): to its top, to its bottom, or where
    /// they are. The user's layout has the last word.</summary>
    public readonly List<PinnedSection> PinnedSections = [];

    /// <summary>Sections whose heading the project writes in a style (<c>style</c>). The user's layout has the last
    /// word.</summary>
    public readonly List<StyledSection> StyledSections = [];

    /// <summary>The style the project gives the heading of that section on that page and tab (<see cref="LabelStyle"/>);
    /// null where it gives none. The last declaration that fits wins.</summary>
    internal string DeclaredStyleOf(string name, string page, string tab) =>
        name == null ? null : StyledSections.LastOrDefault(s => s.Is(name, page, tab))?.Style;

    /// <summary>Where the project pins the section of that name on that page and tab (<see cref="PinnedSection.Places"/>);
    /// null where it does not. The last declaration that fits wins.</summary>
    internal string DeclaredPinOf(string name, string page, string tab) =>
        name == null ? null : PinnedSections.LastOrDefault(p => p.Is(name, page, tab))?.Pin;

    /// <summary>The tab a field goes on on a page (by its key and the page's id), as the declaration has it; null on a
    /// page without tabs. Set by <see cref="Resolve"/>.</summary>
    internal Func<string, string, string> TabOf;

    /// <summary>The customise mode's undo: the changes it can take back. Null outside the mode.</summary>
    internal CustomizeHistory History;

    /// <summary>Fixed sample values for the chat preview, by placeholder. Live ones (points name, amounts)
    /// are added by <see cref="Resolve"/>.</summary>
    public readonly Dictionary<string, string> Samples = new(StringComparer.Ordinal);

    /// <summary>Language code for the conventions' labels; null takes the layout file's, then "en".</summary>
    public string Language;

    /// <summary>How the messages write their placeholders (<see cref="TokenStyle"/>): null or "braces" for {name},
    /// "percent" for %name%. A message can say its own.</summary>
    public string PlaceholderStyle;

    /// <summary>Every setting after <see cref="Resolve"/>, completed.</summary>
    public readonly List<Setting> ResolvedSettings = [];

    /// <summary>Old key to canonical key, for the store's migration on load.</summary>
    public readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal);
    /// <summary>Old key to the factor its value is multiplied with on the move: a fraction that became a percent
    /// has 100.</summary>
    public readonly Dictionary<string, double> AliasFactors = new(StringComparer.Ordinal);
    /// <summary>An old key two or more settings share (one old switch that became two): the further canonical keys.</summary>
    public readonly Dictionary<string, List<string>> AliasesShared = new(StringComparer.Ordinal);

    /// <summary>The actions a version before this window kept its settings in (<c>window.adopt</c>): while
    /// nothing has been saved yet, their values come into the window as unsaved changes (<see cref="Adoption"/>).</summary>
    public readonly List<AdoptSource> Adopt = [];
    /// <summary>The actions of Streamer.bot the window watches (<c>window.actions</c>): conditions and switches
    /// name them, and follow whether they are there and enabled (<see cref="ActionWatch"/>).</summary>
    public readonly List<WatchedAction> Actions = [];
    /// <summary>What the version before shipped where the user was to put a value (<c>window.adoptExcept</c>,
    /// "&lt;&lt; YOUR_* &gt;&gt;"): an old value that still reads so is left out. <c>*</c> stands for any text.</summary>
    public readonly List<string> AdoptExcept = [];

    /// <summary>Sample answers for the preview: action key to what the host would answer (text or JSON).</summary>
    public readonly Dictionary<string, string> Answers = new(StringComparer.Ordinal);

    /// <summary>The message templates for the Messages page, in picker order. Empty: no Messages page.</summary>
    public readonly List<MessageDef> Messages = [];

    /// <summary>Sample values for the chat preview, read live from the window (points name, separator).</summary>
    public Func<PageContext, Dictionary<string, string>> SampleValues;

    /// <summary>Tooltip for a placeholder chip: (message key, token) to text, or null for none.</summary>
    public Func<string, string, string> TokenHelp;

    /// <summary>The conventions' <see cref="TokenHelp"/> the schema's resolve set: while TokenHelp is still this
    /// one, it is set again for the window's language on every resolve. One the host set itself stays.</summary>
    internal Func<string, string, string> TokenHelpFromConventions;

    /// <summary>The keys of the four sender switches on the Messages page. Defaults are the canonical names;
    /// a host still on its old names sets its own.</summary>
    public SenderKeys Senders = new();

    /// <summary>The About page's credits, sections and links.</summary>
    public AboutSpec About = new();
    /// <summary>The Log page: the files it reads, its columns, filters and colours.</summary>
    public LogSpec Log = new();

    /// <summary>Streamer.bot's own log as a page (<c>window.streamerBotLog</c>, <see cref="StreamerBotLogPage"/>),
    /// for a project that logs there instead of writing a file of its own.</summary>
    public readonly StreamerBotLogSpec SbLog = new();
    /// <summary>The Help page's sections, in order (<c>window.help</c>). Without a section, a trigger or a method
    /// there is no Help page.</summary>
    public readonly List<HelpSection> Help = [];
    /// <summary>The game's custom triggers (schema: window.triggers): listed on the Help page, each with a button
    /// that has the game fire it with its sample values.</summary>
    public readonly List<Declared> Triggers = [];
    /// <summary>The game action's methods for an Execute C# Method sub-action (window.methods), listed there too.</summary>
    public readonly List<Declared> Methods = [];

    /// <summary>Whether the host builds the pages the spec marks as custom (<see cref="IHostHooks.BuildPage"/>): a
    /// host in code does, a game behind the generic settings action cannot, and is told so.</summary>
    public bool HostBuildsPages = true;
    /// <summary>Whether the host reads and writes Streamer.bot's persisted globals for the window
    /// (<see cref="IHostHooks.HasGlobals"/>): the shell says so before it resolves. Without it a setting kept in a
    /// global (<c>global</c>) is shown locked.</summary>
    public bool HostHasGlobals;
    /// <summary>What <see cref="Resolve"/> found wrong with the schema or the spec (an unknown kind, a
    /// requirement on a key that is not there): listed under the red "i" in the header, so the
    /// host's author sees it without reading Streamer.bot's log.</summary>
    public readonly List<string> Problems = [];
    /// <summary>What reading the window's declaration found (a tour stop that is none, a help line of no kind):
    /// kept apart, since <see cref="Problems"/> is gathered anew with every resolve, and added to it there.</summary>
    public readonly List<string> ReadProblems = [];

    /// <summary>The settings behind the header pills, for the checks.</summary>
    public readonly List<string> HeaderPillKeys = [];

    /// <summary>Pills shown in the header next to the page title, redrawn when any control changes.</summary>
    public readonly List<HeaderPill> HeaderPills = [];
    /// <summary>The pill for a detected points system, so a second resolve replaces it instead of adding one.</summary>
    public HeaderPill CurrencyPill;

    /// <summary>Combinations the window should warn about before saving. Returns the problems, or empty.</summary>
    public Func<JObject, List<string>> Warnings;

    /// <summary>Pulls saved values into range before the file is written.</summary>
    public Action<JObject> Clamp;

    /// <summary>Kept after <see cref="Entry.Prepare"/>, so the shell can resolve again after a layout change.</summary>
    public Schema Schema;
    /// <summary>The conventions in the window's language, the project's and the user's own texts laid over them;
    /// set by <see cref="Entry.Prepare"/>.</summary>
    public Conventions Conventions;
    /// <summary>The user's layout file (uiframework.layout.json), as <see cref="Entry.Prepare"/> or the shell
    /// loaded it.</summary>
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
    public List<string> Languages = ["en"];

    /// <summary>The languages of the user's own next to the settings file (<see cref="UIFramework.OwnLanguage"/>);
    /// their codes are among <see cref="Languages"/>.</summary>
    public List<OwnLanguage> OwnLanguages = [];

    /// <summary>The one of them the window is in, or null.</summary>
    public OwnLanguage OwnLanguage;

    /// <summary>The game locked its layout: no customise mode, and the user's renames, moves, hidden fields and
    /// accent colour from uiframework.layout.json are not applied. Theme and language stay the user's.</summary>
    public bool Locked;

    /// <summary>The oldest UIFramework the window works with (<c>requires</c>, "2.1.0"), or null. The settings
    /// action reads it from the schema and offers the update instead of opening the window with an older DLL.</summary>
    public string Requires;

    /// <summary>The groups of pages in the rail as the window declares them (<c>groups</c>), in order.</summary>
    public readonly List<PageGroup> Groups = [];

    /// <summary>The groups the rail shows, as <see cref="Resolve"/> leaves them: those of <see cref="Groups"/> that can
    /// work, each with its heading in the window's language (or as the user renamed it) and its pages as the user's
    /// layout has them, in the rail's order. A group left without a page has no heading outside the customise mode.</summary>
    public readonly List<PageGroup> RailGroups = [];

    /// <summary>The page to show after a reopen, by id.</summary>
    public string ReopenPageId;

    /// <summary>The tab each page with tabs showed last, by page id, while the window is open: a rebuild (a theme
    /// switch, the customise mode, a reset) comes back to it. A window opened anew starts on every page's first.</summary>
    public readonly Dictionary<string, string> ShownTabs = new(StringComparer.Ordinal);

    /// <summary>The tour of the window, stop by stop: shown on the window's first open (the layout file remembers
    /// it) and again from the header's ? button. Empty: no tour, no button.</summary>
    public readonly List<TourStop> Tour = [];

    /// <summary>The repository on GitHub, from <see cref="GitHubRepo"/>; null without one.</summary>
    public string RepoUrl => string.IsNullOrEmpty(GitHubRepo) ? null : $"https://github.com/{GitHubRepo}";
    /// <summary>The repository's releases page; null without a repository.</summary>
    public string ReleasesUrl => RepoUrl == null ? null : $"{RepoUrl}/releases";
}

/// <summary>A page of the rail as the window shows it: its id, its title and glyph in the window's language, and
/// what builds its content.</summary>
public sealed class PageSpec
{
    /// <summary>The page's id: a standard page's (messages, log, sblog, help, about) or the project's own.</summary>
    public string Id;
    /// <summary>The title in the rail and over the page, in the window's language.</summary>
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
    public readonly List<PageTab> Tabs = [];
    /// <summary>Every tab the window declares for the page, with those left out of <see cref="Tabs"/> because nothing is
    /// on them: what the customise mode can move a field or a section to.</summary>
    public readonly List<PageTab> AllTabs = [];
    /// <summary>The page's own preview button, shown on a tab without one of its own; null for none.</summary>
    public SpecPreview Preview;

    /// <summary>An empty page, to fill field by field.</summary>
    public PageSpec()
    {
    }

    /// <summary>A page with its id, title, rail glyph and builder; <paramref name="bottom"/> docks it at the foot of
    /// the rail.</summary>
    public PageSpec(string id, string title, string glyph, Func<PageContext, UIElement> build, bool bottom = false)
    {
        Id = id;
        Title = title;
        Glyph = glyph;
        Build = build;
        Bottom = bottom;
    }
}

/// <summary>A tab of a page as the window shows it: its id, its title in the window's language, and its preview
/// button (its own, else the page's), or null.</summary>
public sealed class PageTab
{
    /// <summary>The tab's id, and its title in the window's language.</summary>
    public string Id, Title;
    /// <summary>The tab's preview button, else the page's; null for none.</summary>
    public SpecPreview Preview;
}

/// <summary>One stop of the window's tour: what it points at, and what it says there. The target is a setting's
/// key, "page:&lt;id&gt;" for a page in the rail, a part of the window (<see cref="Parts"/>), or null for a note in the
/// middle of the window. Title and text null: the framework's own for that part, in the window's language.</summary>
public sealed class TourStop
{
    /// <summary>What the stop points at, and its title and text as declared (null: the framework's own).</summary>
    public string Target, Title, Text;
    /// <summary>The user may use the ringed part while the stop is up ("Try it yourself"): press the button,
    /// type into the field. Means nothing for a note in the middle.</summary>
    public bool Act;

    /// <summary>The parts of the window a stop can name. "start" and "end" are notes in the middle with the
    /// framework's welcome and goodbye.</summary>
    public static readonly string[] Parts =
        ["start", "end", "rail", "save", "saveExit", "cancel", "status", "reset", "resetPage", "theme", "customise", "tour", "search"];

    /// <summary>An empty stop, to fill field by field.</summary>
    public TourStop()
    {
    }
    /// <summary>A stop at <paramref name="target"/>; a title or text left out is the framework's own.</summary>
    public TourStop(string target, string title = null, string text = null)
    {
        Target = target;
        Title = title;
        Text = text;
    }
}

/// <summary>The setting keys behind the sender switches on the Messages page (<c>window.senders</c>); null takes a
/// switch off the page.</summary>
public sealed class SenderKeys
{
    /// <summary>The switch that sends the messages from the bot account.</summary>
    public string UseBot = "useBot";
    /// <summary>The switch that sends the messages as /me (Twitch only).</summary>
    public string SendAction = "sendAction";
    /// <summary>The bot account switch for the messages of <see cref="CooldownGroup"/>.</summary>
    public string CooldownUseBot = "cooldownUseBot";
    /// <summary>The /me switch for the messages of <see cref="CooldownGroup"/>.</summary>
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

/// <summary>A message template on the Messages page: where it sits in the picker, its setting, and the
/// placeholders it offers.</summary>
public sealed class MessageDef
{
    /// <summary>The group it sits under in the picker, its setting key, its label and its help.</summary>
    public string Group, Key, Label, Help;
    /// <summary>The placeholders it offers as chips, by name ("user", not "{user}").</summary>
    public string[] Tokens = [];
    /// <summary>The message writes its placeholders as %name% instead of {name} (placeholderStyle "percent").</summary>
    public bool Percent;
    /// <summary>Why the message is locked (a Set Argument sets it, or the project locks it), or null: its text is
    /// then shown and not edited.</summary>
    public string LockNote;

    /// <summary>A placeholder as this message's text carries it: {user}, or %user%.</summary>
    public string Placeholder(string token) => TokenStyle.Write(token, Percent);

    /// <summary>An empty message, to fill field by field.</summary>
    public MessageDef()
    {
    }

    /// <summary>A message with its group, key, label, help and placeholders; null placeholders are none.</summary>
    public MessageDef(string group, string key, string label, string help, params string[] tokens)
    {
        Group = group;
        Key = key;
        Label = label;
        Help = help;
        Tokens = tokens ?? [];
    }
}

/// <summary>How a message writes its placeholders: {name}, or %name% where a project's texts have always had it
/// so (placeholderStyle "percent", on the window or on a single message).</summary>
public static class TokenStyle
{
    /// <summary>The two styles as declared: braces for {name}, percent for %name%.</summary>
    public const string Braces = "braces", Percent = "percent";

    /// <summary>Whether a declared style is the percent one; anything else, and none, is braces.</summary>
    public static bool IsPercent(string style) => string.Equals((style ?? "").Trim(), Percent, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a declared style is one there is: none, braces or percent.</summary>
    public static bool Known(string style) => string.IsNullOrWhiteSpace(style) || IsPercent(style) || string.Equals(style.Trim(), Braces, StringComparison.OrdinalIgnoreCase);

    /// <summary>A placeholder in the given style: {token}, or %token% with <paramref name="percent"/>.</summary>
    public static string Write(string token, bool percent) => percent ? $"%{token}%" : $"{{{token}}}";

    /// <summary>The names a text uses as placeholders in its style, each once, in order.</summary>
    public static IEnumerable<string> In(string text, bool percent) =>
        System.Text.RegularExpressions.Regex.Matches(text ?? "", percent ? @"%([A-Za-z][A-Za-z0-9_]*)%" : @"\{([A-Za-z][A-Za-z0-9_]*)\}")
            .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct();
}

/// <summary>What the About page shows besides the project's name, version and logo: a description, credits,
/// sections and links.</summary>
public sealed class AboutSpec
{
    /// <summary>What the project does, in a line under its version; none unless the project says so. A
    /// <c>[text](https://…)</c> in it is a link.</summary>
    public string Description;
    /// <summary>The game's credits under its name ("Blackjack by …"); none unless the game says so.</summary>
    public string Credits;
    /// <summary>Credits as a table in a box under the name: a label, then what it credits, whose
    /// <c>[text](https://…)</c> are links.</summary>
    public readonly List<Credit> CreditRows = [];
    /// <summary>The project's sections: a heading, notes, links. One with more than links stands over the full width
    /// under the credits, one of links only in the left column (<see cref="HelpSection.Wide"/> says either way).</summary>
    public readonly List<HelpSection> Sections = [];
    /// <summary>Extra links under "Project", after the repository and releases links the spec supplies.</summary>
    public readonly List<Link> Links = [];
    /// <summary>The links every About page ends with (keys.json's <c>about.links</c>: the framework's page,
    /// Streamer.bot, the issue tracker); false leaves only the game's own.</summary>
    public bool ShowDefaultLinks = true;
    /// <summary>False leaves the Streamer.bot link out of the default links.</summary>
    public bool ShowStreamerBotLink = true;
}

/// <summary>A line of the About page's credits: a label ("Thanks") and what it credits, whose
/// <c>[text](https://…)</c> are links.</summary>
public sealed class Credit
{
    /// <summary>The label, in the box's grey column; empty: the text takes the whole line.</summary>
    public string Label;
    /// <summary>What it credits.</summary>
    public string Text;
    /// <summary>A line that credits <paramref name="text"/> under <paramref name="label"/>.</summary>
    public Credit(string label, string text)
    {
        Label = label;
        Text = text;
    }
}

/// <summary>A link on the About page: the text it shows and the address it opens.</summary>
public sealed class Link
{
    /// <summary>The text shown and the address it opens.</summary>
    public string Text, Url;
    /// <summary>A link that shows <paramref name="text"/> and opens <paramref name="url"/>.</summary>
    public Link(string text, string url)
    {
        Text = text;
        Url = url;
    }
}

/// <summary>A custom trigger or a method the game declares for the streamer's own actions: its name, for a trigger
/// the code it fires under, what it is for, and its arguments, each with a sample value (a trigger) or what it is
/// (a method).</summary>
public sealed class Declared
{
    /// <summary>Its name, the code a trigger fires under (none for a method), and what it is for.</summary>
    public string Name, Code, What;
    /// <summary>Its arguments in order: each one's name with a sample value (a trigger) or what it is (a
    /// method).</summary>
    public readonly List<(string Name, string Text)> Args = [];
}

/// <summary>A heading with notes, command rows and links, for the Help and About pages.</summary>
public sealed class HelpSection
{
    /// <summary>The heading; null or empty shows none.</summary>
    public string Heading;
    /// <summary>The section's lines, in order.</summary>
    public readonly List<HelpLine> Lines = [];
    /// <summary>On the About page: true over the full width, between the credits and the two columns; false in the
    /// left column, beside the project's links. Null: over the full width when it has more than links (a note, a
    /// command), in the column when it has only links.</summary>
    public bool? Wide;

    /// <summary>A section under <paramref name="heading"/>, without lines yet.</summary>
    public HelpSection(string heading)
    {
        Heading = heading;
    }

    /// <summary>Adds a note; returns the section, for the next line.</summary>
    public HelpSection Note(string text)
    {
        Lines.Add(new HelpLine { Note = text });
        return this;
    }
    /// <summary>Adds a command row: the command, then what it does. Returns the section.</summary>
    public HelpSection Command(string command, string what)
    {
        Lines.Add(new HelpLine { Command = command, What = what });
        return this;
    }
    /// <summary>Adds a link that shows <paramref name="text"/> and opens <paramref name="url"/>. Returns the
    /// section.</summary>
    public HelpSection Link(string text, string url)
    {
        Lines.Add(new HelpLine { LinkText = text, Url = url });
        return this;
    }
    /// <summary>Text redrawn from the live controls whenever the page is shown.</summary>
    public HelpSection Live(Func<PageContext, IEnumerable<string>> notes)
    {
        Lines.Add(new HelpLine { Live = notes });
        return this;
    }
}

/// <summary>One line of a <see cref="HelpSection"/>: a note, a command row, a link or live notes, by which of its
/// fields is set.</summary>
public sealed class HelpLine
{
    /// <summary>A note's text; a command and what it does; a link's text and address. Only those of the line's
    /// kind are set.</summary>
    public string Note, Command, What, LinkText, Url;
    /// <summary>Notes redrawn from the live controls whenever the page is shown.</summary>
    public Func<PageContext, IEnumerable<string>> Live;
}

/// <summary>What the page of Streamer.bot's log shows: the lines that hold one of <see cref="Match"/> (all of
/// them when it names none), from the folder Streamer.bot writes its log into.</summary>
public sealed class StreamerBotLogSpec
{
    /// <summary>The window declares the page.</summary>
    public bool Declared;
    /// <summary>The texts a line has to hold one of, whatever the case; empty takes every line.</summary>
    public readonly List<string> Match = [];
    /// <summary>False: a line may run past the table's width, under a horizontal scrollbar. Otherwise the columns
    /// stay within it, and a line too long ends in an ellipsis (the box under the list has all of it).</summary>
    public bool? FitWidth;
    /// <summary>Another folder than Streamer.bot's (a test, the preview); null for <c>logs</c> beside Streamer.bot.</summary>
    public string Folder;
    /// <summary>The folder the page reads: <see cref="Folder"/>, else <c>logs</c> beside Streamer.bot.</summary>
    public string FullFolder => Folder ?? System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
}

/// <summary>The Log page: the host's log files, the columns and filters the page shows, and how it colours the
/// results.</summary>
public sealed class LogSpec
{
    /// <summary>Opened by the folder button, watched for new entries. Null hides the button. Relative to the
    /// Streamer.bot folder (<see cref="FullFolder"/>).</summary>
    public string Folder;
    /// <summary>The log files in the folder, "BJG-log*.txt": what the generic stub reads and the watcher
    /// follows. Null watches every file in the folder.</summary>
    public string Files;

    /// <summary><see cref="Folder"/> as a full path, a relative one beside Streamer.bot; null when there is none
    /// or it is no path.</summary>
    public string FullFolder
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Folder))
                return null;
            try
            {
                return System.IO.Path.IsPathRooted(Folder) ? Folder : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Folder);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
    /// <summary>Columns after Time and Result: header and the field of <see cref="LogEntry.Fields"/> to show.</summary>
    public readonly List<LogColumn> Columns = [];
    /// <summary>Values for the Result filter, in order. Empty: built from the entries.</summary>
    public readonly List<string> Results = [];
    /// <summary>Values for the Platform filter, in order.</summary>
    public readonly List<string> Platforms = ["twitch", "youtube", "kick"];
    /// <summary>The bool setting behind "Write a log file per day". Null hides the switch.</summary>
    public string WriteLogKey;
    /// <summary>The label of the switch behind <see cref="WriteLogKey"/>.</summary>
    public string WriteLogLabel = "Write a log file per day";
    /// <summary>That switch's help; null for none.</summary>
    public string WriteLogHelp;
    /// <summary>Null: the framework's own text, in its language.</summary>
    public string EmptyText;
    /// <summary>True: the columns stay within the table's width, and a value too long ends in an ellipsis.
    /// Otherwise they are as wide as their contents, under a horizontal scrollbar.</summary>
    public bool? FitWidth;
    /// <summary>What a game declares for its results' colours (log.styles), in order: a result or a pattern with *
    /// ("WIN-*") and success, warning, muted, accent or none. The first that matches wins; a result none names is
    /// coloured by the words in it (<see cref="LogPage.DefaultStyle"/>).</summary>
    public readonly List<KeyValuePair<string, string>> Styles = [];
    /// <summary>What a game declares its results are filtered by (log.outcome), in order: a result or a pattern and
    /// the filter value, "DUEL WIN" to "WIN".</summary>
    public readonly List<KeyValuePair<string, string>> Outcomes = [];
    /// <summary>For a host in code: colours an outcome, ahead of <see cref="Styles"/>.</summary>
    public Func<string, PillStyle> ResultStyle;
    /// <summary>For a host in code: a raw result's filter value, ahead of <see cref="Outcomes"/>.</summary>
    public Func<string, string> Outcome;
}

/// <summary>A column of the Log page after Time and Result: its header and the field of the line it shows.</summary>
public sealed class LogColumn
{
    /// <summary>The header (a declared text, translated), and the field it shows (<see cref="LogEntry.Field"/>:
    /// "Word,Word was" names several, the first the line has is shown).</summary>
    public string Header, Field;
    /// <summary>A column headed <paramref name="header"/> that shows <paramref name="field"/>.</summary>
    public LogColumn(string header, string field)
    {
        Header = header;
        Field = field;
    }
}

/// <summary>The colours of a pill: a result on the Log page, a level in Streamer.bot's log, a pill in the header,
/// the tone of an answer.</summary>
public enum PillStyle
{
    /// <summary>Green: a win, a switch that is on.</summary>
    Success,
    /// <summary>Amber: a push, a tie, something to look at.</summary>
    Warning,
    /// <summary>Grey: a loss, a switch that is off.</summary>
    Muted,
    /// <summary>The theme's accent colour.</summary>
    Accent,
    /// <summary>No ground, the text in grey.</summary>
    None,
    /// <summary>Red: an error.</summary>
    Danger
}

/// <summary>One line of the host's log. <see cref="LogEntry.Parse"/> reads the games' format:
/// "[yyyy-MM-dd HH:mm:ss] RESULT | User: name | Platform: twitch | Bet: 100 | ...".</summary>
public sealed class LogEntry
{
    // Properties, not fields: the Log page's grid binds to them.
    /// <summary>When the line was written; <see cref="DateTime.MinValue"/> where it has no time that reads.</summary>
    public DateTime Timestamp { get; set; }
    /// <summary>The result after the time, "WIN" or "DUEL WIN"; empty for a line not in the format.</summary>
    public string Result { get; set; } = "";
    /// <summary>The user, from "User: name".</summary>
    public string User { get; set; } = "";
    /// <summary>The platform, from "Platform: twitch".</summary>
    public string Platform { get; set; } = "";
    /// <summary>The whole line as read.</summary>
    public string Raw { get; set; } = "";
    /// <summary>Every other "Key: value" segment, by key, whatever the case.</summary>
    public Dictionary<string, string> Fields { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>A field by its key; "Word,Word was" names several, and the first one the line has is shown.</summary>
    public string Field(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "";
        if (name.IndexOf(',') >= 0)
        {
            foreach (string one in name.Split(','))
            {
                string value = Field(one.Trim());
                if (value.Length > 0)
                    return value;
            }
            return "";
        }
        if (string.Equals(name, "User", StringComparison.OrdinalIgnoreCase))
            return User;
        if (string.Equals(name, "Platform", StringComparison.OrdinalIgnoreCase))
            return Platform;
        if (string.Equals(name, "Result", StringComparison.OrdinalIgnoreCase))
            return Result;
        return Fields.TryGetValue(name, out string found) ? found : "";
    }

    /// <summary>Result, user, platform, whole line and fields in lower case, for the Log page's search.</summary>
    public string SearchBlob
    {
        get
        {
            var parts = new List<string> { Result, User, Platform, Raw };
            parts.AddRange(Fields.Values);
            return string.Join(" ", parts).ToLowerInvariant();
        }
    }

    /// <summary>Reads one line. One that does not start with a time in brackets, or has nothing after it, is kept
    /// as <see cref="Raw"/> alone.</summary>
    public static LogEntry Parse(string line)
    {
        var entry = new LogEntry { Timestamp = DateTime.MinValue, Raw = line ?? "" };
        if (string.IsNullOrEmpty(line))
            return entry;
        int closeIdx = line[0] != '[' ? -1 : line.IndexOf(']');
        if (closeIdx < 0)
            return entry;
        string payload = line.Substring(closeIdx + 1).TrimStart();
        if (payload.Length == 0)
            return entry;

        if (DateTime.TryParseExact(line.Substring(1, closeIdx - 1), "yyyy-MM-dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime stamp))
            entry.Timestamp = stamp;

        string[] parts = payload.Split([" | "], StringSplitOptions.None);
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
        if (colon <= 0)
            return;
        string key = part.Substring(0, colon).Trim();
        string value = part.Substring(colon + 1).Trim();
        if (value.Length >= 2 && value[0] == '\'' && value[value.Length - 1] == '\'' && value.IndexOf('\'', 1) == value.Length - 1)
            value = value.Substring(1, value.Length - 2);
        if (key.Length == 0)
            return;
        if (key.Equals("User", StringComparison.OrdinalIgnoreCase))
            entry.User = value;
        else if (key.Equals("Platform", StringComparison.OrdinalIgnoreCase))
            entry.Platform = value;
        else
            entry.Fields[key] = value;
    }
}

/// <summary>Another heading for a section while a condition holds: the section by its declared name, on one page
/// or (without a page) wherever a section of that name is.</summary>
public sealed class SectionTitle
{
    /// <summary>The section's declared name, the page it is kept to (null: every page), the other heading and the
    /// condition it reads so under.</summary>
    public string Name, Page, Title, When;
}

/// <summary>A section whose fields stay in it in the customise mode: the section by its declared name, on one page
/// or (without a page) wherever a section of that name is.</summary>
public sealed class KeptSection
{
    /// <summary>The section's declared name, the page it is kept to (null: every page) and the tab of that page
    /// (null: every tab).</summary>
    public string Name, Page, Tab;

    /// <summary>Whether this is the section of that name on that page.</summary>
    public bool Is(string name, string page) => name == Name && (Page == null || Page == page);

    /// <summary>Whether this is the section of that name on that page and tab.</summary>
    public bool Is(string name, string page, string tab) => Is(name, page) && (Tab == null || Tab == tab);
}

/// <summary>A section the project puts on a line with others (<c>row</c> in <c>window.sections</c>).</summary>
public sealed class DeclaredRow
{
    /// <summary>In the column of the section before it in the row, below that one, instead of a column of its own.</summary>
    public bool Under;
    /// <summary>The section's declared name, the page it is declared for (null: every page), the tab of that page
    /// (null: every tab) and the row: sections naming the same one, one after the other, stand side by side.</summary>
    public string Name, Page, Tab, Row;

    /// <summary>Whether this is the section of that name on that page and tab.</summary>
    public bool Is(string name, string page, string tab) =>
        name == Name && (Page == null || Page == page) && (Tab == null || Tab == tab);
}

/// <summary>A section the project puts into another one (<c>inside</c> in <c>window.sections</c>).</summary>
public sealed class NestedSection
{
    /// <summary>The section's declared name, the page it is declared for (null: every page), the tab of that page
    /// (null: every tab) and the name of the section around it.</summary>
    public string Name, Page, Tab, Inside;

    /// <summary>Whether this is the section of that name on that page and tab.</summary>
    public bool Is(string name, string page, string tab) =>
        name == Name && (Page == null || Page == page) && (Tab == null || Tab == tab);
}

/// <summary>A section whose heading the project writes in a style (<c>style</c> in <c>window.sections</c>).</summary>
public sealed class StyledSection
{
    /// <summary>The section's declared name, the page it is declared for (null: every page), the tab of that page
    /// (null: every tab) and the style (<see cref="LabelStyle"/>).</summary>
    public string Name, Page, Tab, Style;

    /// <summary>Whether this is the section of that name on that page and tab.</summary>
    public bool Is(string name, string page, string tab) =>
        name == Name && (Page == null || Page == page) && (Tab == null || Tab == tab);
}

/// <summary>A section the project pins to a place on its page (<c>pin</c> in <c>window.sections</c>).</summary>
public sealed class PinnedSection
{
    /// <summary>The places a section can be pinned to: the top of its page, its bottom, or the line it is on.</summary>
    public const string Top = "top", Bottom = "bottom", Here = "here";
    /// <summary>What the layout file says for a section the user let go of where the project pins it.</summary>
    internal const string Loose = "none";
    /// <summary>The places a declaration can name.</summary>
    public static readonly string[] Places = [Top, Bottom, Here];

    /// <summary>The section's declared name, the page it is declared for (null: every page), the tab of that page
    /// (null: every tab) and the place, one of <see cref="Places"/>.</summary>
    public string Name, Page, Tab, Pin;

    /// <summary>Whether this is the section of that name on that page and tab.</summary>
    public bool Is(string name, string page, string tab) =>
        name == Name && (Page == null || Page == page) && (Tab == null || Tab == tab);
}

/// <summary>One thing a header pill can say: its text, its tone (ok, warn, error, accent, else muted), its tooltip, and
/// the condition it says it under (none: always).</summary>
public sealed class PillState
{
    /// <summary>The condition (as <c>showWhen</c> writes one; null: always), the text, the tone and the tooltip, as
    /// declared.</summary>
    public string When, Text, Tone, Tooltip;
    /// <summary><see cref="When"/> read into its comparisons (<see cref="Requirement.Parse"/>).</summary>
    public List<Requirement.Part> Parts = [];

    /// <summary>The tone as a style: ok/success green, warn/warning amber, error red, accent; anything else muted.</summary>
    public PillStyle Style
    {
        get
        {
            switch ((Tone ?? "").Trim().ToLowerInvariant())
            {
                case "ok":
                case "success":
                    return PillStyle.Success;
                case "warn":
                case "warning":
                    return PillStyle.Warning;
                case "error":
                    return PillStyle.Danger;
                case "accent":
                    return PillStyle.Accent;
                default:
                    return PillStyle.Muted;
            }
        }
    }

    /// <summary>The tones a state can name.</summary>
    public static readonly string[] Tones = ["ok", "warn", "error", "accent", "muted"];
}

/// <summary>A pill in the header, redrawn from the live controls on every change.</summary>
public sealed class HeaderPill
{
    /// <summary>For a pill of several states: the states in order, the first that holds is shown. Null for a pill
    /// that follows a switch.</summary>
    public List<PillState> States;
    /// <summary>For a pill of several states: the tooltip of the state it shows now.</summary>
    public Func<PageContext, string> ReadTooltip;
    /// <summary>The tooltip in the window's language, as the schema's resolve words <see cref="Declared"/>.</summary>
    public string Tooltip;
    /// <summary>The tooltip as declared; <see cref="Tooltip"/> is it in the window's language.</summary>
    public readonly string Declared;
    /// <summary>Returns text and style; null text hides the pill.</summary>
    public Func<PageContext, (string Text, PillStyle Style)> Read;
    /// <summary>A pill with its tooltip as declared and what it reads from the window (<see cref="Read"/>).</summary>
    public HeaderPill(string tooltip, Func<PageContext, (string, PillStyle)> read)
    {
        Tooltip = tooltip;
        Declared = tooltip;
        Read = read;
    }
}

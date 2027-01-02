using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// uiframework.layout.json in the project's folder (<see cref="ProjectFolder"/>): what the user changed about the
/// window, from the theme (dark, rainbow, accent) to the page, field and section overrides of the customise
/// mode. Theme values that still sit in a host's settings file (DarkMode, Egg) are taken over once and removed
/// there by the shell.
/// </summary>
public sealed class LayoutFile
{
    /// <summary>The file's name, in the project's folder.</summary>
    public const string FileName = "uiframework.layout.json";

    /// <summary>The file's full path: in the project's folder, or beside the settings file itself for a settings
    /// action before 0.4.0.</summary>
    public string Path { get; }
    /// <summary>The folder the file lies in, with the project's other files of the window's.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? ".";
    /// <summary>The file's JSON, which the members here read and write; empty where there is no file or it could
    /// not be read.</summary>
    public JObject Root { get; private set; } = [];

    /// <summary>Why the file could not be read, or null. The window then starts from defaults; the unreadable file
    /// is kept beside it as .broken before anything is written over it.</summary>
    public string Problem { get; private set; }

    /// <summary>The file is there but could not be opened (another program held it while the window read it): the
    /// window starts from defaults and writes nothing over it, since what it holds is fine.</summary>
    public bool Unreadable { get; private set; }

    /// <summary>The file's text as it was last read or written: what the customise mode's undo goes back to
    /// (<see cref="CustomizeHistory"/>).</summary>
    internal string Saved { get; private set; }

    /// <param name="settingsPath">The project's settings file.</param>
    /// <param name="beside">Next to the settings file itself, where a settings action before 0.4.0 looks for it,
    /// instead of in the folder UIFramework there.</param>
    public LayoutFile(string settingsPath, bool beside = false)
    {
        Path = System.IO.Path.Combine(ProjectFolder.Of(settingsPath, beside), FileName);
    }

    /// <summary>The project's layout file, after its files were moved to where they belong
    /// (<see cref="ProjectFolder.Settle"/>).</summary>
    public static LayoutFile Load(string settingsPath, bool beside = false)
    {
        ProjectFolder.Settle(settingsPath, beside);
        return Read(new LayoutFile(settingsPath, beside));
    }

    /// <summary>A project's layout file wherever it lies, in the folder first, with nothing moved: for what only
    /// looks at it, like the update notice, which knows nothing of the project's settings action.</summary>
    public static LayoutFile Find(string settingsPath)
    {
        var file = new LayoutFile(settingsPath);
        var beside = new LayoutFile(settingsPath, true);
        return Read(!File.Exists(file.Path) && File.Exists(beside.Path) ? beside : file);
    }

    private static LayoutFile Read(LayoutFile file)
    {
        try
        {
            if (File.Exists(file.Path))
                file.Root = JObject.Parse(JsonText.ReadFile(file.Path));
        }
        catch (FileNotFoundException)
        {
            // Gone between the look and the read: as if there was none.
            file.Root = [];
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            // Held by another writer (a game's settings action swapping it in) longer than the retries: not broken,
            // only not readable now. Nothing is written over it this time.
            file.Root = [];
            file.Unreadable = true;
            file.Problem = $"{ex.Message} (left as it is; the window does not write it this time)";
        }
        catch (JsonException ex)
        {
            // The user's customisation in a bad moment (a half-written file, a hand edit): kept as .broken, so the
            // next save does not take it with it, and named in the log.
            file.Root = [];
            file.Problem = ex.Message;
            try
            {
                File.Copy(file.Path, $"{file.Path}.broken", true);
                file.Problem += $" (kept as {FileName}.broken)";
            }
            catch (Exception copyFailed) when (copyFailed is IOException || copyFailed is UnauthorizedAccessException)
            {
            }
        }
        file.Saved = file.Root.ToString(Formatting.Indented);
        return file;
    }

    /// <summary>Writes the file, its folder too. Throws where the file could not be opened when it was read
    /// (<see cref="Unreadable"/>), so it is not written over.</summary>
    public void Save()
    {
        if (Unreadable)
            throw new IOException($"{FileName} could not be read when the window opened; it is not written over.");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
        string text = Root.ToString(Formatting.Indented);
        SettingsStore.WriteAllTextAtomic(Path, text);
        Saved = text;
    }

    /// <summary>Takes the layout back to <paramref name="saved"/> (a text <see cref="Saved"/> gave; null: empty) and
    /// writes it. Where it cannot be written, the layout stays as it was and the exception is thrown on.</summary>
    internal void Restore(string saved)
    {
        JObject was = Root;
        Root = string.IsNullOrEmpty(saved) ? [] : JObject.Parse(saved);
        try
        {
            Save();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Root = was;
            throw;
        }
    }

    private JObject ThemeObject => Root["theme"] as JObject ?? (JObject)(Root["theme"] = new JObject());

    // A value of the wrong type (a hand edit: "theme": "dark", "order": "2") reads as not set, never as an error.
    private static JToken At(JToken parent, string key) => (parent as JObject)?[key];
    private static string Str(JToken parent, string key) => At(parent, key)?.Type == JTokenType.String ? (string)At(parent, key) : null;
    private static int? Int(JToken parent, string key)
    {
        JToken token = At(parent, key);
        // A whole number with more digits than a long holds (a hand edit) is read as a BigInteger, which (long) throws
        // on, and the window did not open; as a double it is the largest order.
        if (token?.Type == JTokenType.Integer && !(((JValue)token).Value is long))
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)token));
        if (token?.Type == JTokenType.Integer)
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)token));
        if (token?.Type == JTokenType.Float)
            return (int)Math.Round(Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)token)));
        return null;
    }
    private static bool? Bool(JToken parent, string key) => At(parent, key)?.Type == JTokenType.Boolean ? (bool?)(bool)At(parent, key) : null;

    /// <summary><c>theme.dark</c>: dark (true) or light; null where the file says nothing, which the window takes as
    /// dark. Null removes it.</summary>
    public bool? Dark
    {
        get => Bool(Root["theme"], "dark");
        set
        {
            if (value.HasValue)
                ThemeObject["dark"] = value.Value;
            else
                ThemeObject.Remove("dark");
        }
    }

    /// <summary><c>theme.rainbow</c>: the rainbow mode, for one open only;
    /// the window turns it off when it closes.</summary>
    public bool Rainbow
    {
        get => Bool(Root["theme"], "rainbow") ?? false;
        set => ThemeObject["rainbow"] = value;
    }

    /// <summary><c>theme.accent</c> as typed, a code or a name; "" for the default blue. Empty removes it.</summary>
    public string Accent
    {
        get => Str(Root["theme"], "accent") ?? "";
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                ThemeObject.Remove("accent");
            else
                ThemeObject["accent"] = value.Trim();
        }
    }

    /// <summary><c>language</c>: the code of the window's language, or <c>own:&lt;name&gt;</c> for a language of the
    /// user's own; null where the file names none. Empty removes it.</summary>
    public string Language
    {
        get => Root["language"]?.Type == JTokenType.String ? (string)Root["language"] : null;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                Root.Remove("language");
            else
                Root["language"] = value.Trim();
        }
    }

    /// <summary><c>autoUpdate</c>: false where the loader is not to ask about new versions when this project's
    /// window opens. On where the file says nothing.</summary>
    public bool AutoUpdate
    {
        get => !(Root["autoUpdate"]?.Type == JTokenType.Boolean) || (bool)Root["autoUpdate"];
        set => Root["autoUpdate"] = value;
    }

    /// <summary>Whether this game takes part in the update notice in chat once per Streamer.bot start
    /// (<see cref="UpdateNotices"/>). On by default; false is kept.</summary>
    public bool UpdateNotices
    {
        get => !(Root["updateNotices"]?.Type == JTokenType.Boolean) || (bool)Root["updateNotices"];
        set
        {
            if (value)
                Root.Remove("updateNotices");
            else
                Root["updateNotices"] = false;
        }
    }

    /// <summary>Each field's help as a line under it instead of in its tooltip. Off (and missing): the tooltip.</summary>
    public bool HelpLines
    {
        get => Root["helpLines"]?.Type == JTokenType.Boolean && (bool)Root["helpLines"];
        set
        {
            if (value)
                Root["helpLines"] = true;
            else
                Root.Remove("helpLines");
        }
    }

    /// <summary><c>window.width</c> and <c>window.height</c>: the size the window opens with, kept when it closes and
    /// set in the customise mode's bar, in whole pixels. Null where the file names none (or one of them is missing
    /// or not above 0): the window opens at the size the project declares. Null removes both.</summary>
    public Size? WindowSize
    {
        get
        {
            int? width = Int(Root["window"], "width"), height = Int(Root["window"], "height");
            return width > 0 && height > 0 ? new Size(width.Value, height.Value) : null;
        }
        set
        {
            if (value is Size size && !size.IsEmpty)
            {
                WindowObject["width"] = (int)Math.Round(size.Width);
                WindowObject["height"] = (int)Math.Round(size.Height);
                return;
            }
            (Root["window"] as JObject)?.Remove("width");
            (Root["window"] as JObject)?.Remove("height");
            PruneWindow();
        }
    }

    /// <summary><c>window.maximized</c>: the window was closed maximized and opens so again, at
    /// <see cref="WindowSize"/> once it is made smaller. Off (and missing): it opens at that size.</summary>
    public bool WindowMaximized
    {
        get => Bool(Root["window"], "maximized") == true;
        set
        {
            if (value)
                WindowObject["maximized"] = true;
            else
            {
                (Root["window"] as JObject)?.Remove("maximized");
                PruneWindow();
            }
        }
    }

    /// <summary><c>window.left</c> and <c>window.top</c>: where the window was closed, in whole pixels; left of or
    /// above the main monitor below 0. Null where the file names none (or only one): the window opens in the middle of
    /// the screen. Null removes both.</summary>
    public Point? WindowPlace
    {
        get
        {
            int? left = Int(Root["window"], "left"), top = Int(Root["window"], "top");
            return left != null && top != null ? new Point(left.Value, top.Value) : null;
        }
        set
        {
            if (value is Point place)
            {
                WindowObject["left"] = (int)Math.Round(place.X);
                WindowObject["top"] = (int)Math.Round(place.Y);
                return;
            }
            (Root["window"] as JObject)?.Remove("left");
            (Root["window"] as JObject)?.Remove("top");
            PruneWindow();
        }
    }

    private JObject WindowObject => Root["window"] as JObject ?? (JObject)(Root["window"] = new JObject());

    private void PruneWindow()
    {
        if (Root["window"] is JObject window && !window.HasValues)
            Root.Remove("window");
    }

    /// <summary>The window's tour has been shown here once: it no longer starts by itself (the ? button still
    /// shows it). Set to false, or removed, it starts again on the next open.</summary>
    public bool TourSeen
    {
        get => Root["tourSeen"]?.Type == JTokenType.Boolean && (bool)Root["tourSeen"];
        set
        {
            if (value)
                Root["tourSeen"] = true;
            else
                Root.Remove("tourSeen");
        }
    }

    /// <summary>The loader's note for the window's header pill: a framework release the user put off with "Cancel"
    /// in the update dialog, or whose download failed. Set by the stub then, removed once the release is taken,
    /// skipped with "No" or overtaken.</summary>
    public string FrameworkAvailable { get => Text("frameworkAvailable"); set => SetText("frameworkAvailable", value); }

    private string Text(string key) => Root[key]?.Type == JTokenType.String ? (string)Root[key] : null;
    private void SetText(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            Root.Remove(key);
        else
            Root[key] = value.Trim();
    }

    /// <summary>Puts the stored theme into <see cref="Theme"/>.</summary>
    public void ApplyTheme()
    {
        Theme.IsDark = Dark ?? true;
        Theme.AccentOverride = Colours.TryParseSolid(Accent, out Color accent) ? accent : (System.Windows.Media.Color?)null;
    }

    // ---- The user's layout: what the customise mode writes ------------------------------------------

    private JObject Section(string name) => Root[name] as JObject ?? (JObject)(Root[name] = new JObject());

    private JObject Entry(string section, string id, bool create)
    {
        var list = Root[section] as JObject;
        var entry = list?[id] as JObject;
        if (entry == null && create)
        {
            entry = [];
            Section(section)[id] = entry;
        }
        return entry;
    }

    private void Prune(string section, string id)
    {
        var list = Root[section] as JObject;
        if (list?[id] is JObject entry && !entry.HasValues)
            list.Remove(id);
        if (list != null && !list.HasValues)
            Root.Remove(section);
    }

    /// <summary>A value that takes a property away: null, and a text that is null (a string variable handed over
    /// as a token is one, not null).</summary>
    private static bool Unset(JToken value) => value == null || value.Type == JTokenType.Null || (value is JValue plain && plain.Value == null);

    /// <summary>What the user changed about a page (<c>pages.&lt;id&gt;</c>), or null for none.</summary>
    public LayoutPage Page(string id)
    {
        JObject e = Entry("pages", id, false);
        if (e == null)
            return null;
        return new LayoutPage
        {
            Title = Str(e, "title"),
            Icon = Str(e, "icon"),
            Order = Int(e, "order"),
            Hidden = Bool(e, "hidden"),
            Group = Str(e, "group")
        };
    }

    /// <summary>What the user changed about a group of pages in the rail (<c>groups.&lt;id&gt;</c>): the heading's name
    /// (<c>title</c>, from the customise mode) and whether it is folded (<c>folded</c>, from a click on the heading).</summary>
    public LayoutGroup Group(string id)
    {
        JObject e = Entry("groups", id, false);
        if (e == null)
            return null;
        return new LayoutGroup { Title = Str(e, "title") };
    }

    /// <summary>Whether the user folded a group in the rail. Kept whatever the window locks, like the theme.</summary>
    public bool GroupFolded(string id) => id != null && Bool(Entry("groups", id, false), "folded") == true;

    /// <summary>Sets one property of a group's entry; null removes it. The file is not written here.</summary>
    public void SetGroup(string id, string property, JToken value)
    {
        JObject e = Entry("groups", id, !Unset(value));
        if (e == null)
            return;
        if (Unset(value))
            e.Remove(property);
        else
            e[property] = value;
        Prune("groups", id);
    }

    /// <summary>What the user changed about a field (<c>fields.&lt;key&gt;</c>), or null for none.</summary>
    public LayoutField Field(string key)
    {
        JObject e = Entry("fields", key, false);
        if (e == null)
            return null;
        return new LayoutField
        {
            Page = Str(e, "page"),
            Tab = Str(e, "tab"),
            Label = Str(e, "label"),
            Section = Str(e, "section"),
            Order = Int(e, "order"),
            Row = Str(e, "row"),
            Hidden = Bool(e, "hidden"),
            Shown = Bool(e, "shown"),
            Half = Bool(e, "half") == true,
            FullWidth = Bool(e, "half") == false,
            Column = Int(e, "column"),
            Columns = Int(e, "columns"),
            Style = Str(e, "style")
        };
    }

    /// <summary>Sets one property of a page override; null removes it. The file is not written here.</summary>
    public void SetPage(string id, string property, JToken value)
    {
        JObject e = Entry("pages", id, !Unset(value));
        if (e == null)
            return;
        if (Unset(value))
            e.Remove(property);
        else
            e[property] = value;
        Prune("pages", id);
    }

    /// <summary>Sets one property of a field override; null removes it. The file is not written here.</summary>
    public void SetField(string key, string property, JToken value)
    {
        JObject e = Entry("fields", key, !Unset(value));
        if (e == null)
            return;
        if (Unset(value))
            e.Remove(property);
        else
            e[property] = value;
        Prune("fields", key);
    }

    /// <summary>The key of a page's sections in <c>sections</c>: the page's id, and on a page with tabs the page's and
    /// the tab's (<c>&lt;page&gt;/&lt;tab&gt;</c>), so that a section of the same name on two tabs is two sections.</summary>
    public static string SectionsOf(string page, string tab) => string.IsNullOrEmpty(tab) ? page : $"{page}/{tab}";

    private JObject SectionEntry(string key, string id) => ((Root["sections"] as JObject)?[key] as JObject)?[id] as JObject;

    /// <summary>What the user changed about a section of a page (<c>sections.&lt;page&gt;.&lt;id&gt;</c>, the id being the
    /// name the extension declared): the line it shares with other sections (<c>row</c>), whether it stands under the
    /// section before it in that one's column there (<c>under</c>), whether its fields stay in it (<c>keepFields</c>)
    /// and, in a window that names its own language, the heading (<c>title</c>). Null where the
    /// file says nothing.</summary>
    public LayoutSection SectionOf(string page, string id) => SectionOf(page, null, id);

    /// <summary>What the user changed about a section on a tab of a page (<c>sections.&lt;page&gt;/&lt;tab&gt;.&lt;id&gt;</c>);
    /// where the tab's section has no entry, what the file says about the section by its page alone, as a version
    /// before 3.2.0 wrote it. <paramref name="tab"/> null: a page without tabs.</summary>
    public LayoutSection SectionOf(string page, string tab, string id)
    {
        if (page == null || id == null)
            return null;
        JObject e = SectionEntry(SectionsOf(page, tab), id) ?? (string.IsNullOrEmpty(tab) ? null : SectionEntry(page, id));
        if (e == null)
            return null;
        string row = Str(e, "row");
        return new LayoutSection
        {
            Row = string.IsNullOrEmpty(row) ? null : row,
            OwnLine = row is { Length: 0 },
            Under = Bool(e, "under") == true,
            Half = Bool(e, "half") == true,
            Title = Str(e, "title"),
            KeepFields = Bool(e, "keepFields"),
            Pin = Str(e, "pin"),
            At = Int(e, "at"),
            Column = Int(e, "column"),
            Columns = Int(e, "columns"),
            Depth = Int(e, "depth"),
            Order = Int(e, "order"),
            Style = Str(e, "style"),
            Added = Bool(e, "added") == true,
            Frame = Bool(e, "frame") == true,
            In = Str(e, "in")
        };
    }

    /// <summary>The sections the file has an entry for on a tab of a page (<paramref name="tab"/> null: a page without
    /// tabs), by the names the extension declared.</summary>
    internal List<string> SectionIds(string page, string tab) =>
        ((Root["sections"] as JObject)?[SectionsOf(page, tab)] as JObject)?.Properties().Select(p => p.Name).ToList() ?? [];

    /// <summary>Sets one property of a section's entry; null removes it. The file is not written here.</summary>
    public void SetSection(string page, string id, string property, JToken value) => SetSection(page, null, id, property, value);

    /// <summary>Sets one property of the entry of a section on a tab (<paramref name="tab"/> null: on a page without
    /// tabs, or wherever on the page the section is); null removes it. The file is not written here.</summary>
    public void SetSection(string page, string tab, string id, string property, JToken value)
    {
        if (string.IsNullOrEmpty(page) || string.IsNullOrEmpty(id))
            return;
        string key = SectionsOf(page, tab);
        var sections = Root["sections"] as JObject;
        var onPage = sections?[key] as JObject;
        var e = onPage?[id] as JObject;
        if (Unset(value))
        {
            if (e == null)
                return;
            e.Remove(property);
        }
        else
        {
            if (sections == null)
                Root["sections"] = sections = [];
            if (onPage == null)
                sections[key] = onPage = [];
            if (e == null)
                onPage[id] = e = [];
            e[property] = value;
        }
        if (!e.HasValues)
            onPage.Remove(id);
        if (!onPage.HasValues)
            sections.Remove(key);
        if (!sections.HasValues)
            Root.Remove("sections");
    }

    /// <summary>Takes back the row, the place in a column or in another section, the pin, the heading and the bond to its
    /// fields the user gave a section; one the user added goes. The file is not written here.</summary>
    public void ResetSection(string page, string id) => ResetSection(page, null, id);

    /// <summary>Takes back what the user gave a section on a tab, and what the file says about it by its page alone.
    /// The file is not written here.</summary>
    public void ResetSection(string page, string tab, string id)
    {
        string[] properties = ["row", "under", "half", "title", "keepFields", "pin", "at", "column", "columns", "depth", "order", "style", "added", "frame", "in"];
        foreach (string property in properties)
        {
            SetSection(page, tab, id, property, null);
            if (!string.IsNullOrEmpty(tab))
                SetSection(page, null, id, property, null);
        }
    }

    /// <summary>Gives a section of another page or tab what the file says about this one. The file is not written
    /// here.</summary>
    internal void CopySection(string page, string tab, string id, string toPage, string toTab, string toId)
    {
        JObject from = SectionEntry(SectionsOf(page, tab), id) ?? (string.IsNullOrEmpty(tab) ? null : SectionEntry(page, id));
        foreach (JProperty property in from?.Properties().ToList() ?? [])
            SetSection(toPage, toTab, toId, property.Name, property.Value.DeepClone());
    }

    /// <summary>Hands what the file says about a section by its page alone (<c>sections.&lt;page&gt;.&lt;id&gt;</c>, as a
    /// version before 3.2.0 kept a page's sections whatever tab they were on, or as written by hand) to the section of
    /// that name on each of <paramref name="tabs"/>. A tab whose section has an entry of its own keeps it. The file is
    /// not written here.</summary>
    public void SectionToTabs(string page, string id, IEnumerable<string> tabs)
    {
        if (string.IsNullOrEmpty(page) || string.IsNullOrEmpty(id))
            return;
        var on = (tabs ?? []).Where(t => !string.IsNullOrEmpty(t)).Distinct(StringComparer.Ordinal).ToList();
        var sections = Root["sections"] as JObject;
        var onPage = sections?[page] as JObject;
        if (on.Count == 0 || !(onPage?[id] is JObject entry))
            return;
        foreach (string tab in on)
        {
            string key = SectionsOf(page, tab);
            if (!entry.HasValues || SectionEntry(key, id) != null)
                continue;
            var there = sections[key] as JObject;
            if (there == null)
                sections[key] = there = [];
            there[id] = entry.DeepClone();
        }
        onPage.Remove(id);
        if (!onPage.HasValues)
            sections.Remove(page);
        if (!sections.HasValues)
            Root.Remove("sections");
    }

    private int SectionCount =>
        (Root["sections"] as JObject)?.Properties().Sum(p => (p.Value as JObject)?.Properties().Count(s => s.Value is JObject o && o.HasValues) ?? 0) ?? 0;

    /// <summary>Drops the page's override. The file is not written here.</summary>
    public void ResetPage(string id)
    {
        (Root["pages"] as JObject)?.Remove(id);
        Prune("pages", id);
    }
    /// <summary>Drops the field's override. The file is not written here.</summary>
    public void ResetField(string key)
    {
        (Root["fields"] as JObject)?.Remove(key);
        Prune("fields", key);
    }

    /// <summary>Drops every page, field and section override, the names the user gave the groups in the rail and
    /// the help lines under the fields; the theme, the language (a language of the user's own with its names
    /// too), the update preference and which groups are folded stay.</summary>
    public void ResetLayout()
    {
        Root.Remove("pages");
        Root.Remove("fields");
        Root.Remove("sections");
        Root.Remove("helpLines");
        foreach (string group in (Root["groups"] as JObject)?.Properties().Select(p => p.Name).ToList() ?? [])
            if (Root["groups"]?[group] is JObject)
                SetGroup(group, "title", null);
    }

    /// <summary>How many things the customise mode changed: the pages, fields and sections that carry an override,
    /// and the help lines under the fields when they are on. What <see cref="ResetLayout"/> takes back.</summary>
    public int ChangeCount =>
        ((Root["pages"] as JObject)?.Properties().Count(p => p.Value is JObject o && o.HasValues) ?? 0) +
        ((Root["fields"] as JObject)?.Properties().Count(p => p.Value is JObject o && o.HasValues) ?? 0) +
        ((Root["groups"] as JObject)?.Properties().Count(p => Str(p.Value, "title") != null) ?? 0) +
        SectionCount +
        (HelpLines ? 1 : 0);
}

/// <summary>What the user changed about a page, as <see cref="LayoutFile.Page"/> reads it.</summary>
public sealed class LayoutPage
{
    /// <summary>The title and the icon the user gave the page; null leaves the declared ones.</summary>
    public string Title, Icon;
    /// <summary>The page's place in the top group of the rail; null where the user did not move it.</summary>
    public int? Order;
    /// <summary>True hides the page (never the About page); false or null shows it.</summary>
    public bool? Hidden;
    /// <summary>The group in the rail the user moved the page into, by its id; "" takes it out of every group. Null
    /// leaves it where the window declares it.</summary>
    public string Group;
}

/// <summary>What the user changed about a section, as <see cref="LayoutFile.SectionOf(string, string, string)"/> reads it.</summary>
public sealed class LayoutSection
{
    /// <summary>Row: sections naming the same one, one after the other, stand side by side. Title: the heading,
    /// where the names do not go into a language of the user's own.</summary>
    public string Row, Title;
    /// <summary>The file says <c>"row": ""</c>: the section is on a line of its own, out of a row the extension
    /// declares.</summary>
    public bool OwnLine;
    /// <summary>On a line of sections side by side: the section stands under the one before it, in that one's
    /// column, instead of in a column of its own.</summary>
    public bool Under;
    /// <summary>The section takes half the width of its line with nothing beside it, on the side <see cref="Column"/>
    /// says.</summary>
    public bool Half;
    /// <summary>True: the section's fields stay in it in the customise mode, and no other field joins it; false: they
    /// move freely where the extension binds them. Null leaves it as declared.</summary>
    public bool? KeepFields;
    /// <summary>Where the user pinned the section (<see cref="PinnedSection.Places"/>), or "none" where they let go of
    /// one the extension pins. Null leaves it as declared.</summary>
    public string Pin;
    /// <summary>At: the line a section pinned where it is stays on, counted from 0. Order: the place of a section whose
    /// fields are all gone, or of one the user added, as a field's order.</summary>
    public int? At, Order;
    /// <summary>For a pinned section beside others: the column it stands in, counted from 0, how many columns its line
    /// has, and how many sections may stand above it in its column. Column also for one of half the width: 1 is the right side.</summary>
    public int? Column, Columns, Depth;
    /// <summary>How the heading is written (<see cref="LabelStyle"/>), "" for as usual where the extension gives it a style.
    /// Null leaves it as declared.</summary>
    public string Style;
    /// <summary>The user added the section: it stays without a field, and other sections can stand in it.</summary>
    public bool Added;
    /// <summary>For a section the user added: it has a frame around it in the normal window.</summary>
    public bool Frame;
    /// <summary>The section it stands in, one the user added on the same page and tab. Null, or one that is not there:
    /// on the page itself.</summary>
    public string In;
}

/// <summary>What the user changed about a group of pages, as <see cref="LayoutFile.Group"/> reads it.</summary>
public sealed class LayoutGroup
{
    /// <summary>The user's name for the group's heading; null leaves the declared one.</summary>
    public string Title;
}

/// <summary>What the user changed about a field, as <see cref="LayoutFile.Field"/> reads it.</summary>
public sealed class LayoutField
{
    /// <summary>Row: the line the user put the field on, beside others with the same name; "" puts it on a line
    /// of its own, out of a row the game declared. Null leaves the game's layout.</summary>
    public string Page, Label, Section, Row;
    /// <summary>The tab of its page the user put the field on; null, or one the page does not have, leaves the
    /// project's.</summary>
    public string Tab;
    /// <summary>The field's place on its page; null where the user did not move it.</summary>
    public int? Order;
    /// <summary>True hides the field, false shows one the extension hides; null leaves it as declared.</summary>
    public bool? Hidden;
    /// <summary>The user shows the field while its condition hides it. It counts until the condition shows it too.</summary>
    public bool? Shown;
    /// <summary>The field takes half the width of its line, with nothing beside it.</summary>
    public bool Half;
    /// <summary>A number with no other number beside it takes the whole width of its line, not half of it
    /// (<c>"half": false</c>).</summary>
    public bool FullWidth;
    /// <summary>Column: the place of its line the field stands in, counted from 0. Columns: how many places that line has,
    /// empty ones included; not written for a field of half the width, whose line has two.</summary>
    public int? Column, Columns;
    /// <summary>How the label is written (<see cref="LabelStyle"/>), "" for as usual where the extension gives it a style.
    /// Null leaves it as declared.</summary>
    public string Style;
}

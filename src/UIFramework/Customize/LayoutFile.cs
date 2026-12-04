using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>
    /// uiframework.layout.json in the project's folder (<see cref="ProjectFolder"/>): what the user changed about the
    /// window, from the theme (dark, rainbow, accent) to the page, field and section overrides of the customise
    /// mode. Theme values that still sit in a host's settings file (DarkMode, Egg) are taken over once and removed
    /// there by the shell.
    /// </summary>
    public sealed class LayoutFile
    {
        public const string FileName = "uiframework.layout.json";

        public string Path { get; }
        /// <summary>The folder the file lies in, with the project's other files of the window's.</summary>
        public string Folder => System.IO.Path.GetDirectoryName(Path) ?? ".";
        public JObject Root { get; private set; } = new JObject();

        /// <summary>Why the file could not be read, or null. The window then starts from defaults; the unreadable file
        /// is kept beside it as .broken before anything is written over it.</summary>
        public string Problem { get; private set; }

        /// <summary>The file is there but could not be opened (another program held it while the window read it): the
        /// window starts from defaults and writes nothing over it, since what it holds is fine.</summary>
        public bool Unreadable { get; private set; }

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
                    file.Root = JObject.Parse(ReadWithRetry(file.Path));
            }
            catch (FileNotFoundException)
            {
                file.Root = new JObject();   // gone between the look and the read: as if there was none
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Held by another writer (a game's settings action swapping it in) longer than the retries: not broken,
                // only not readable now. Nothing is written over it this time.
                file.Root = new JObject();
                file.Unreadable = true;
                file.Problem = ex.Message + " (left as it is; the window does not write it this time)";
            }
            catch (Exception ex)
            {
                // The user's customisation in a bad moment (a half-written file, a hand edit): kept as .broken, so the
                // next save does not take it with it, and named in the log.
                file.Root = new JObject();
                file.Problem = ex.Message;
                try
                {
                    File.Copy(file.Path, file.Path + ".broken", true);
                    file.Problem += " (kept as " + FileName + ".broken)";
                }
                catch (Exception) { }
            }
            return file;
        }

        public void Save()
        {
            if (Unreadable)
                throw new IOException(FileName + " could not be read when the window opened; it is not written over.");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            SettingsStore.WriteAllTextAtomic(Path, Root.ToString(Formatting.Indented));
        }

        /// <summary>The file's text, read again a few times while another writer holds it.</summary>
        private static string ReadWithRetry(string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try { return File.ReadAllText(path); }
                catch (IOException ex) when (attempt < 5 && !(ex is FileNotFoundException)) { System.Threading.Thread.Sleep(40); }
            }
        }

        private JObject ThemeObject => Root["theme"] as JObject ?? (JObject)(Root["theme"] = new JObject());

        // A value of the wrong type (a hand edit: "theme": "dark", "order": "2") reads as not set, never as an error.
        private static JToken At(JToken parent, string key) => (parent as JObject)?[key];
        private static string Str(JToken parent, string key) => At(parent, key)?.Type == JTokenType.String ? (string)At(parent, key) : null;
        private static int? Int(JToken parent, string key)
        {
            var token = At(parent, key);
            // A whole number with more digits than a long holds (a hand edit) is read as a BigInteger, which (long) throws
            // on, and the window did not open; as a double it is the largest order.
            if (token?.Type == JTokenType.Integer && !(((JValue)token).Value is long)) return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)token));
            if (token?.Type == JTokenType.Integer) return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)token));
            if (token?.Type == JTokenType.Float) return (int)Math.Round(Math.Max(int.MinValue, Math.Min(int.MaxValue, (double)token)));
            return null;
        }
        private static bool? Bool(JToken parent, string key) => At(parent, key)?.Type == JTokenType.Boolean ? (bool?)(bool)At(parent, key) : null;

        public bool? Dark
        {
            get => Bool(Root["theme"], "dark");
            set { if (value.HasValue) ThemeObject["dark"] = value.Value; else ThemeObject.Remove("dark"); }
        }

        public bool Rainbow
        {
            get => Bool(Root["theme"], "rainbow") ?? false;
            set => ThemeObject["rainbow"] = value;
        }

        public string Accent
        {
            get => Str(Root["theme"], "accent") ?? "";
            set { if (string.IsNullOrWhiteSpace(value)) ThemeObject.Remove("accent"); else ThemeObject["accent"] = value.Trim(); }
        }

        public string Language
        {
            get => Root["language"]?.Type == JTokenType.String ? (string)Root["language"] : null;
            set { if (string.IsNullOrWhiteSpace(value)) Root.Remove("language"); else Root["language"] = value.Trim(); }
        }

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
            set { if (value) Root.Remove("updateNotices"); else Root["updateNotices"] = false; }
        }

        /// <summary>Each field's help as a line under it instead of in its tooltip. Off (and missing): the tooltip.</summary>
        public bool HelpLines
        {
            get => Root["helpLines"]?.Type == JTokenType.Boolean && (bool)Root["helpLines"];
            set { if (value) Root["helpLines"] = true; else Root.Remove("helpLines"); }
        }

        /// <summary>The window's tour has been shown here once: it no longer starts by itself (the ? button still
        /// shows it). Set to false, or removed, it starts again on the next open.</summary>
        public bool TourSeen
        {
            get => Root["tourSeen"]?.Type == JTokenType.Boolean && (bool)Root["tourSeen"];
            set { if (value) Root["tourSeen"] = true; else Root.Remove("tourSeen"); }
        }

        // The loader's note for the window's header pill: a framework release the user put off with "Cancel" in the
        // update dialog, or whose download failed. Set by the stub then, removed once the release is taken, skipped
        // with "No" or overtaken.
        public string FrameworkAvailable { get => Text("frameworkAvailable"); set => SetText("frameworkAvailable", value); }

        private string Text(string key) => Root[key]?.Type == JTokenType.String ? (string)Root[key] : null;
        private void SetText(string key, string value) { if (string.IsNullOrWhiteSpace(value)) Root.Remove(key); else Root[key] = value.Trim(); }

        /// <summary>"0.3.0" or "v0.3.0" as a Version; null when it is neither.</summary>
        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            Version v;
            return Version.TryParse(text.Trim().TrimStart('v', 'V'), out v) ? v : null;
        }

        /// <summary>Takes the theme from a host's settings file when the layout has none yet (the first open after
        /// the host moved to the framework). Returns true when the host settings changed and should be saved.</summary>
        public bool AdoptFromHost(JObject hostSettings, params string[] darkKeys) => AdoptFromHost(hostSettings, null, darkKeys);

        /// <summary>As above, leaving alone a key the game declares as a setting of its own (<paramref name="declared"/>):
        /// a game may have a switch called darkMode or egg, and it is not the window's theme.</summary>
        public bool AdoptFromHost(JObject hostSettings, ISet<string> declared, params string[] darkKeys)
        {
            bool changed = false;
            foreach (var key in darkKeys)
            {
                if (declared != null && declared.Contains(key)) continue;
                if (hostSettings[key]?.Type != JTokenType.Boolean) continue;
                if (!Dark.HasValue)
                    Dark = (bool)hostSettings[key];
                hostSettings.Remove(key);
                changed = true;
            }
            foreach (var key in new[] { "Egg", "egg", "rainbow" })
            {
                if (declared != null && declared.Contains(key)) continue;
                if (hostSettings[key]?.Type != JTokenType.Boolean) continue;
                hostSettings.Remove(key);
                changed = true;
            }
            return changed;
        }

        /// <summary>Puts the stored theme into <see cref="Theme"/>.</summary>
        public void ApplyTheme()
        {
            Theme.IsDark = Dark ?? true;
            Theme.AccentOverride = Colours.TryParseSolid(Accent, out var accent) ? accent : (System.Windows.Media.Color?)null;
        }

        // ---- The user's layout: what the customise mode writes ------------------------------------------

        private JObject Section(string name) => Root[name] as JObject ?? (JObject)(Root[name] = new JObject());

        private JObject Entry(string section, string id, bool create)
        {
            var list = Root[section] as JObject;
            var entry = list?[id] as JObject;
            if (entry == null && create)
            {
                entry = new JObject();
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

        public LayoutPage Page(string id)
        {
            var e = Entry("pages", id, false);
            if (e == null) return null;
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
            var e = Entry("groups", id, false);
            if (e == null) return null;
            return new LayoutGroup { Title = Str(e, "title"), Folded = Bool(e, "folded") == true };
        }

        /// <summary>Whether the user folded a group in the rail. Kept whatever the window locks, like the theme.</summary>
        public bool GroupFolded(string id) => id != null && Bool(Entry("groups", id, false), "folded") == true;

        /// <summary>Sets one property of a group's entry; null removes it. The file is not written here.</summary>
        public void SetGroup(string id, string property, JToken value)
        {
            var e = Entry("groups", id, !Unset(value));
            if (e == null) return;
            if (Unset(value)) e.Remove(property); else e[property] = value;
            Prune("groups", id);
        }

        public LayoutField Field(string key)
        {
            var e = Entry("fields", key, false);
            if (e == null) return null;
            return new LayoutField
            {
                Page = Str(e, "page"),
                Label = Str(e, "label"),
                Section = Str(e, "section"),
                Order = Int(e, "order"),
                Row = Str(e, "row"),
                Hidden = Bool(e, "hidden")
            };
        }

        /// <summary>Sets one property of a page override; null removes it. The file is not written here.</summary>
        public void SetPage(string id, string property, JToken value)
        {
            var e = Entry("pages", id, !Unset(value));
            if (e == null) return;
            if (Unset(value)) e.Remove(property); else e[property] = value;
            Prune("pages", id);
        }

        public void SetField(string key, string property, JToken value)
        {
            var e = Entry("fields", key, !Unset(value));
            if (e == null) return;
            if (Unset(value)) e.Remove(property); else e[property] = value;
            Prune("fields", key);
        }

        /// <summary>What the user changed about a section of a page (<c>sections.&lt;page&gt;.&lt;id&gt;</c>, the id being the
        /// name the extension declared): the line it shares with other sections (<c>row</c>) and, in a window that
        /// names its own language, the heading (<c>title</c>). Null where the file says nothing.</summary>
        public LayoutSection SectionOf(string page, string id)
        {
            if (page == null || id == null) return null;
            var e = ((Root["sections"] as JObject)?[page] as JObject)?[id] as JObject;
            if (e == null) return null;
            string row = Str(e, "row");
            return new LayoutSection { Row = string.IsNullOrEmpty(row) ? null : row, Title = Str(e, "title") };
        }

        /// <summary>Sets one property of a section's entry; null removes it. The file is not written here.</summary>
        public void SetSection(string page, string id, string property, JToken value)
        {
            if (string.IsNullOrEmpty(page) || string.IsNullOrEmpty(id)) return;
            var sections = Root["sections"] as JObject;
            var onPage = sections?[page] as JObject;
            var e = onPage?[id] as JObject;
            if (Unset(value))
            {
                if (e == null) return;
                e.Remove(property);
            }
            else
            {
                if (sections == null) Root["sections"] = sections = new JObject();
                if (onPage == null) sections[page] = onPage = new JObject();
                if (e == null) onPage[id] = e = new JObject();
                e[property] = value;
            }
            if (!e.HasValues) onPage.Remove(id);
            if (!onPage.HasValues) sections.Remove(page);
            if (!sections.HasValues) Root.Remove("sections");
        }

        public void ResetSection(string page, string id)
        {
            SetSection(page, id, "row", null);
            SetSection(page, id, "title", null);
        }

        private int SectionCount =>
            (Root["sections"] as JObject)?.Properties().Sum(p => (p.Value as JObject)?.Properties().Count(s => s.Value is JObject o && o.HasValues) ?? 0) ?? 0;

        public void ResetPage(string id) { (Root["pages"] as JObject)?.Remove(id); Prune("pages", id); }
        public void ResetField(string key) { (Root["fields"] as JObject)?.Remove(key); Prune("fields", key); }

        /// <summary>Drops every page, field and section override, the names the user gave the groups in the rail and
        /// the help lines under the fields; the theme, the language (a language of the user's own with its names
        /// too), the update preference and which groups are folded stay.</summary>
        public void ResetLayout()
        {
            Root.Remove("pages");
            Root.Remove("fields");
            Root.Remove("sections");
            Root.Remove("helpLines");
            foreach (var group in (Root["groups"] as JObject)?.Properties().Select(p => p.Name).ToList() ?? new List<string>())
                if (Root["groups"]?[group] is JObject) SetGroup(group, "title", null);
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

    public sealed class LayoutPage
    {
        public string Title, Icon;
        public int? Order;
        public bool? Hidden;
        /// <summary>The group in the rail the user moved the page into, by its id; "" takes it out of every group. Null
        /// leaves it where the window declares it.</summary>
        public string Group;
    }

    public sealed class LayoutSection
    {
        /// <summary>Row: sections naming the same one, one after the other, stand side by side. Title: the heading,
        /// where the names do not go into a language of the user's own.</summary>
        public string Row, Title;
    }

    public sealed class LayoutGroup
    {
        public string Title;
        public bool Folded;
    }

    public sealed class LayoutField
    {
        /// <summary>Row: the line the user put the field on, beside others with the same name; "" puts it on a line
        /// of its own, out of a row the game declared. Null leaves the game's layout.</summary>
        public string Page, Label, Section, Row;
        public int? Order;
        public bool? Hidden;
    }
}

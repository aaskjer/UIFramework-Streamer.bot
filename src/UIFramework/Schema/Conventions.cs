using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>
    /// The framework's knowledge of well-known keys, standard pages and placeholder texts, read from
    /// conventions/keys.json and conventions/lang/*.json, which are embedded into the DLL at build time. A host
    /// that declares a known key gets page, kind, label and help from here without saying anything.
    /// </summary>
    public sealed class Conventions
    {
        /// <summary>The standard pages by id, with their order and icon (keys.json's <c>pages</c>).</summary>
        public readonly Dictionary<string, PageConvention> Pages = new Dictionary<string, PageConvention>(StringComparer.Ordinal);
        /// <summary>The known keys, each as a setting with what keys.json declares for it (<c>keys</c>).</summary>
        public readonly Dictionary<string, Setting> Keys = new Dictionary<string, Setting>(StringComparer.Ordinal);
        /// <summary>The placeholders the conventions know by name (placeholders.known in keys.json). The window
        /// itself reads none of it: it is there for a host in code.</summary>
        public readonly List<string> KnownPlaceholders = new List<string>();
        /// <summary>The texts in the language these conventions were loaded in, laid over the English ones.</summary>
        public Lang Lang { get; private set; } = new Lang();
        /// <summary>The links every About page ends with (keys.json's <c>about.links</c>): a text (a ui text key or
        /// plain text) and an address, where <c>{issues}</c> stands for the game's issue tracker, else <see cref="FrameworkIssues"/>.</summary>
        public readonly List<Link> AboutLinks = new List<Link>();
        /// <summary>The framework's issue tracker: where <c>{issues}</c> points for a game that names no repository.</summary>
        public string FrameworkIssues = "https://github.com/aaskjer/UIFramework-Streamer.bot/issues";

        private static Conventions _default;

        /// <summary>The embedded conventions with the English texts, as the DLL carries them. Loaded once.</summary>
        public static Conventions Default
        {
            get
            {
                if (_default == null)
                    _default = Load("en", beside: false);
                return _default;
            }
        }

        /// <summary>The conventions with the texts of a language: the DLL's file, with a file of that language in
        /// <see cref="ExternalFolder"/> laid over it. A language there are no texts for reads English.</summary>
        public static Conventions Load(string languageCode) => Load(languageCode, beside: true);

        /// <param name="languageCode">The language's code, matched to one there are texts for as <see cref="Match"/>
        /// does ("pt" reads pt-BR).</param>
        /// <param name="beside">Whether a file in <see cref="ExternalFolder"/> is laid over the DLL's.</param>
        private static Conventions Load(string languageCode, bool beside)
        {
            var conventions = Parse(JObject.Parse(ReadEmbedded("conventions.keys.json")));
            conventions.Lang = Lang.Parse(JObject.Parse(ReadEmbedded("conventions.lang.en.json")));
            // The code as the language files spell it: a layout file's "pt-br", or "pt" where pt-BR is the only
            // Portuguese there is, reads that file and names it pt-BR.
            if (!string.IsNullOrEmpty(languageCode))
                languageCode = Match(languageCode, Available()) ?? languageCode;
            if (!string.IsNullOrEmpty(languageCode) && languageCode != "en")
            {
                string other = TryReadEmbedded("conventions.lang." + languageCode + ".json");
                if (other != null)
                {
                    conventions.Lang.Overlay(JObject.Parse(other));
                    conventions.Lang.Code = languageCode;
                }
            }
            // A file of the same shape in UIFramework\lang beside Streamer.bot: a language the DLL does not carry, or
            // corrections to one it does, English too (a proofreader's en.json), without waiting for a release. It is
            // laid over the DLL's.
            string external = beside && !string.IsNullOrEmpty(languageCode) ? ExternalFile(languageCode) : null;
            if (external != null && File.Exists(external))
            {
                try
                {
                    conventions.Lang.Overlay(JObject.Parse(File.ReadAllText(external)));
                    conventions.Lang.Code = languageCode;
                }
                catch (Exception ex) { conventions.LoadProblem = Path.GetFileName(external) + " could not be read: " + ex.Message; }
            }
            return conventions;
        }

        /// <summary>Why a language file beside Streamer.bot was not used, or null; the window lists it with the
        /// schema's problems.</summary>
        public string LoadProblem;

        /// <summary>The folder for language files beside Streamer.bot: UIFramework\lang, next to UIFramework\lib.</summary>
        public static string ExternalFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UIFramework", "lang");

        private static string ExternalFile(string code) =>
            code.All(c => char.IsLetterOrDigit(c) || c == '-') ? Path.Combine(ExternalFolder, code + ".json") : null;

        /// <summary>Every language there are texts for: English, the files the DLL carries, the files in
        /// <see cref="ExternalFolder"/>. A window offers all of them. A file named like one already listed in
        /// another case (pt-br.json beside the DLL's pt-BR) is that language, not a second one.</summary>
        public static List<string> Available()
        {
            var codes = new List<string> { "en" };
            const string prefix = "conventions.lang.";
            foreach (var name in typeof(Conventions).Assembly.GetManifestResourceNames())
            {
                int at = name.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
                if (at < 0 || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                string code = name.Substring(at + prefix.Length, name.Length - at - prefix.Length - ".json".Length);
                if (code.Length > 0 && !codes.Contains(code, StringComparer.OrdinalIgnoreCase)) codes.Add(code);
            }
            try
            {
                if (Directory.Exists(ExternalFolder))
                    foreach (var file in Directory.GetFiles(ExternalFolder, "*.json"))
                    {
                        string code = Path.GetFileNameWithoutExtension(file);
                        if (code.Length > 0 && code.All(c => char.IsLetterOrDigit(c) || c == '-') && !codes.Contains(code, StringComparer.OrdinalIgnoreCase)) codes.Add(code);
                    }
            }
            catch (Exception) { }
            return codes;
        }

        /// <summary>The code in <paramref name="codes"/> that <paramref name="code"/> stands for, spelt as it is there:
        /// the same code in any case ("pt-br" for pt-BR), else the language a regional code belongs to ("pt" for
        /// pt-BR where only pt is there), else the one regional code of a language ("pt-BR" for pt). Null when none
        /// fits, or when a language has several regional codes and none of its own.</summary>
        public static string Match(string code, IEnumerable<string> codes)
        {
            code = code?.Trim();
            if (string.IsNullOrEmpty(code) || codes == null)
                return null;
            var list = codes.Where(c => !string.IsNullOrEmpty(c)).ToList();
            string same = list.FirstOrDefault(c => c == code) ?? list.FirstOrDefault(c => string.Equals(c, code, StringComparison.OrdinalIgnoreCase));
            if (same != null)
                return same;
            string language = LanguageOf(code);
            if (language != code)
                return list.FirstOrDefault(c => string.Equals(c, language, StringComparison.OrdinalIgnoreCase));
            var regional = list.Where(c => string.Equals(LanguageOf(c), language, StringComparison.OrdinalIgnoreCase)).ToList();
            return regional.Count == 1 ? regional[0] : null;
        }

        /// <summary>"pt" for "pt-BR": the code up to its first '-'.</summary>
        private static string LanguageOf(string code)
        {
            int dash = code.IndexOf('-');
            return dash > 0 ? code.Substring(0, dash) : code;
        }

        /// <summary>Reads keys.json: the standard pages, the known keys and placeholders, the About links and the
        /// framework's issue tracker. The texts are not in it; <see cref="Lang"/> stays empty.</summary>
        public static Conventions Parse(JObject root)
        {
            var conventions = new Conventions();
            if (root["pages"] is JObject pages)
                foreach (var property in pages.Properties().Where(p => !p.Name.StartsWith("$")))
                    conventions.Pages[property.Name] = new PageConvention
                    {
                        Id = property.Name,
                        Order = (int?)property.Value["order"] ?? 50,
                        Icon = (string)property.Value["icon"]
                    };
            if (root["keys"] is JObject keys)
                foreach (var property in keys.Properties().Where(p => !p.Name.StartsWith("$")))
                    conventions.Keys[property.Name] = ParseKey(property.Name, (JObject)property.Value);
            if (root["placeholders"]?["known"] is JArray known)
                conventions.KnownPlaceholders.AddRange(known.Select(k => k.ToString()));
            if (root["about"] is JObject about)
            {
                foreach (var link in (about["links"] as JArray ?? new JArray()).OfType<JObject>())
                    if (!string.IsNullOrWhiteSpace((string)link["url"]))
                        conventions.AboutLinks.Add(new Link((string)link["text"] ?? (string)link["url"], (string)link["url"]));
                if (!string.IsNullOrWhiteSpace((string)about["issues"]))
                    conventions.FrameworkIssues = (string)about["issues"];
            }
            return conventions;
        }

        private static Setting ParseKey(string key, JObject item)
        {
            var copy = (JObject)item.DeepClone();
            copy["key"] = key;
            return Setting.Parse(copy);
        }


        /// <summary>Fills what the host left out from the convention for the key, then from the default.</summary>
        public Setting Complete(Setting declared)
        {
            var setting = declared.Clone();
            if (Keys.TryGetValue(setting.Key, out var known))
            {
                setting.Kind = setting.Kind ?? known.Kind;
                setting.Page = setting.Page ?? known.Page;
                setting.Min = setting.Min ?? known.Min;
                setting.Max = setting.Max ?? known.Max;
                setting.Step = setting.Step ?? known.Step;
                setting.Unit = setting.Unit ?? known.Unit;
                setting.Factor = setting.Factor ?? known.Factor;
                // Copies: the window translates a setting's option labels in place, and the conventions are shared.
                setting.Options = setting.Options ?? known.Options?.Select(o => o.Copy()).ToList();
                setting.Placeholders = setting.Placeholders ?? known.Placeholders?.ToList();
                setting.UnlimitedAtZero = setting.UnlimitedAtZero || known.UnlimitedAtZero;
                // A key that belongs on a line with others (OBS connection, scene, source) sits there unless the game says otherwise.
                setting.Row = setting.Row ?? known.Row;
                // And one that only means something while a switch is on (the timer's intervals) is greyed out with it.
                setting.Requires = setting.Requires ?? known.Requires;
                if (setting.Default == null || setting.Default.Type == JTokenType.Null)
                    setting.Default = known.Default?.DeepClone();
                // An old name the game lists itself is read the way the game reads it: its own reader (UiSettings) knows
                // only the game's factor, so the conventions' factor on it made the window show another number than the
                // game used (an old "AddictedPayoutCut": 50 as 5000 percent).
                var listedByGame = new HashSet<string>(setting.Aliases, StringComparer.Ordinal);
                foreach (var alias in known.Aliases)
                    if (!setting.Aliases.Contains(alias))
                        setting.Aliases.Add(alias);
                foreach (var factor in known.AliasFactors)
                    if (!setting.AliasFactors.ContainsKey(factor.Key) && !listedByGame.Contains(factor.Key))
                        setting.AliasFactors[factor.Key] = factor.Value;
            }
            // The texts the conventions have for the key fill what the game left out, known key or not.
            var text = Lang.Key(setting.Key);
            setting.Label = setting.Label ?? text.Label;
            setting.Help = setting.Help ?? text.Help;
            if (setting.Kind == null)
                setting.Kind = Setting.KindOf(setting.Default);
            // A conventions "int" whose default is beyond an int (a maxBet of 5 billion) becomes a long field, so the
            // value is not cut to 2147483647 on save.
            if (setting.Kind == "int" && !Setting.FitsInt(setting.Default))
                setting.Kind = "long";
            if (setting.Kind == "template" && setting.Page == null)
                setting.Page = "messages";
            setting.Page = setting.Page ?? "game";
            setting.Label = setting.Label ?? Humanize(setting.Key);
            return setting;
        }

        /// <summary>"maxGamesPerHour" to "Max games per hour".</summary>
        public static string Humanize(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            var chars = new List<char>();
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(key[i - 1]))
                {
                    chars.Add(' ');
                    chars.Add(char.ToLowerInvariant(c));
                }
                else if (c == '_' || c == '-')
                    chars.Add(' ');
                else
                    chars.Add(i == 0 ? char.ToUpperInvariant(c) : c);
            }
            return new string(chars.ToArray());
        }

        private static string ReadEmbedded(string suffix) =>
            TryReadEmbedded(suffix) ?? throw new FileNotFoundException("Embedded resource missing: " + suffix);

        private static string TryReadEmbedded(string suffix)
        {
            var assembly = typeof(Conventions).Assembly;
            string name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            if (name == null)
                return null;
            using (var stream = assembly.GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd();
        }
    }

    /// <summary>A standard page as keys.json declares it.</summary>
    public sealed class PageConvention
    {
        /// <summary>The page's id.</summary>
        public string Id;
        /// <summary>Its place in the rail among the pages the window does not put in order, lower first; 50 when
        /// keys.json names none.</summary>
        public int Order;
        /// <summary>The icon's name (gear, dice, coins), or null.</summary>
        public string Icon;
    }

    /// <summary>Labels and help texts: pages, keys, framework keys, placeholders. English as the base, another
    /// language laid over it.</summary>
    public sealed class Lang
    {
        /// <summary>Page titles by page id.</summary>
        public readonly Dictionary<string, string> Pages = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>Label and help by key: the English ones, with what each language laid over them has for the key.</summary>
        public readonly Dictionary<string, (string Label, string Help)> Keys = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        /// <summary>The game's own page titles for this language (UiWindow.Lang's Pg), by page id: they come before a
        /// translation of the declared title's wording, which may mean another thing ("Board": a scoreboard in one
        /// game, the grid in another).</summary>
        public readonly Dictionary<string, string> OwnPages = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>The game's own key texts for this language (UiWindow.Lang's K): they replace whatever the game
        /// declared for the key, where the conventions' replace only what it left out or took from them.</summary>
        public readonly Dictionary<string, (string Label, string Help)> OwnKeys = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        /// <summary>The key texts in English, the language the games declare in: a declared label equal to one is the
        /// conventions' own wording, and another language translates it.</summary>
        public readonly Dictionary<string, (string Label, string Help)> EnglishKeys = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        /// <summary>What each placeholder stands for, by its name without braces: the tooltips of the chips.</summary>
        public readonly Dictionary<string, string> Placeholders = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>The window's own texts by key (<see cref="Text"/>).</summary>
        public readonly Dictionary<string, string> Ui = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>Short declared texts by their English wording: section headings, pill texts, page titles,
        /// option labels, message groups. Read when <see cref="Translates"/>.</summary>
        public readonly Dictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>The language these texts are in; "en" is the language the games declare their texts in.</summary>
        public string Code = "en";
        /// <summary>A language of the user's own (<see cref="OwnLanguage"/>) is laid over these texts.</summary>
        public bool Own;
        /// <summary>Another language than the games', or the user's own names over it: what they declared is
        /// translated where these texts know it.</summary>
        public bool Translates => Code != "en" || Own;
        /// <summary>Section headings by the name the extension declared: they come before <see cref="Texts"/>, which
        /// would word a page title or an option of the same name alike.</summary>
        public readonly Dictionary<string, string> Sections = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>The headings of the groups of pages in the rail, by the group's id.</summary>
        public readonly Dictionary<string, string> Groups = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Reads the English language file; its key texts are also kept as <see cref="EnglishKeys"/>.</summary>
        public static Lang Parse(JObject root)
        {
            var lang = new Lang();
            lang.Overlay(root);
            foreach (var pair in lang.Keys)
                lang.EnglishKeys[pair.Key] = pair.Value;
            return lang;
        }

        /// <summary>Lays another language's texts over these. <paramref name="own"/>: the game's own translations,
        /// whose key texts also go into <see cref="OwnKeys"/>.</summary>
        public void Overlay(JObject root, bool own = false)
        {
            if (root["pages"] is JObject pages)
                foreach (var p in pages.Properties())
                {
                    Pages[p.Name] = p.Value.ToString();
                    if (own) OwnPages[p.Name] = p.Value.ToString();
                }
            Read(root["keys"] as JObject, Keys);
            if (own)
                Read(root["keys"] as JObject, OwnKeys);
            if (root["placeholders"] is JObject placeholders)
                foreach (var p in placeholders.Properties())
                    Placeholders[p.Name] = p.Value.ToString();
            if (root["ui"] is JObject ui)
                foreach (var p in ui.Properties())
                    Ui[p.Name] = p.Value.ToString();
            if (root["texts"] is JObject texts)
                foreach (var p in texts.Properties())
                    Texts[p.Name] = p.Value.ToString();
            if (root["sections"] is JObject sections)
                foreach (var p in sections.Properties())
                    Sections[p.Name] = p.Value.ToString();
            if (root["groups"] is JObject groups)
                foreach (var p in groups.Properties())
                    Groups[p.Name] = p.Value.ToString();
        }

        /// <summary>A declared section's heading in this language: its own entry, else as any declared text.</summary>
        public string Section(string declared) => declared != null && Sections.TryGetValue(declared, out var text) ? text : Text(declared);
        /// <summary>The heading this language has for a group of pages, or null.</summary>
        public string Group(string id) => id != null && Groups.TryGetValue(id, out var text) ? text : null;

        /// <summary>The declared text in this language where the texts know it, else as declared (null stays null).</summary>
        public string Text(string declared) => declared != null && Texts.TryGetValue(declared, out var text) ? text : declared;
        /// <summary>The declared text in this language, or null where the texts do not know it.</summary>
        public string TextOrNull(string declared) => declared != null && Texts.TryGetValue(declared, out var text) ? text : null;

        /// <summary>Label and help each over what is there: a K(key, label) without help keeps the help the
        /// conventions have for the key.</summary>
        private static void Read(JObject section, Dictionary<string, (string Label, string Help)> into)
        {
            if (section == null) return;
            foreach (var p in section.Properties())
            {
                into.TryGetValue(p.Name, out var was);
                if (p.Value is JObject o)
                    into[p.Name] = ((string)o["label"] ?? was.Label, (string)o["help"] ?? was.Help);
                else
                    into[p.Name] = (p.Value.ToString(), was.Help);
            }
        }

        /// <summary>The label and help these texts have for a key; nulls where they have none.</summary>
        public (string Label, string Help) Key(string key) => Keys.TryGetValue(key, out var text) ? text : (null, null);
        /// <summary>The project's own label and help for a key (<see cref="OwnKeys"/>); nulls where it has none.</summary>
        public (string Label, string Help) OwnKey(string key) => OwnKeys.TryGetValue(key, out var text) ? text : (null, null);
        /// <summary>The English label and help of a key (<see cref="EnglishKeys"/>); nulls where there are none.</summary>
        public (string Label, string Help) EnglishKey(string key) => EnglishKeys.TryGetValue(key, out var text) ? text : (null, null);
        /// <summary>A page's title in this language, by the page's id, or null.</summary>
        public string Page(string id) => Pages.TryGetValue(id, out var title) ? title : null;
        /// <summary>The project's own title for a page (<see cref="OwnPages"/>), or null.</summary>
        public string OwnPage(string id) => id != null && OwnPages.TryGetValue(id, out var title) ? title : null;
        /// <summary>What a placeholder (its name without braces) stands for in this language, or null.</summary>
        public string Placeholder(string name) => Placeholders.TryGetValue(name, out var help) ? help : null;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// A language of the user's own: <c>uiframework.lang.&lt;name&gt;.json</c> in the project's folder
/// (<see cref="ProjectFolder"/>), beside the layout file. It has the shape of a conventions language file and is laid over the language it names
/// as its <c>base</c>. The names given in the customise mode go into it (<c>keys</c>, <c>pages</c>,
/// <c>sections</c>, <c>groups</c>), and the window's language picker lists it by its <c>name</c>. The layout file
/// names it as <c>own:&lt;name&gt;</c>.
/// </summary>
public sealed class OwnLanguage
{
    /// <summary>What a layout file's <c>language</c> starts with when it names one of these.</summary>
    public const string CodePrefix = "own:";
    /// <summary>What the file names of these languages start with; the slug and .json follow.</summary>
    public const string FilePrefix = "uiframework.lang.";

    /// <summary>The file's full path; another one after <see cref="Rename"/>.</summary>
    public string Path { get; private set; }
    /// <summary>The name as the file carries it: lower case, letters and digits, '-' for everything else.</summary>
    public string Slug { get; private set; }
    /// <summary>The file's JSON: <c>name</c>, <c>base</c> and the texts.</summary>
    public JObject Root { get; private set; } = [];
    /// <summary>Why the file could not be read, or null. Such a language is not offered.</summary>
    public string Problem { get; private set; }

    /// <summary>How the layout file's <c>language</c> names this one: <c>own:</c> and the slug.</summary>
    public string Code => CodePrefix + Slug;

    /// <summary>The name the picker shows; the file's own where it carries none.</summary>
    public string Name
    {
        get
        {
            string name = Str(Root, "name");
            return string.IsNullOrWhiteSpace(name) ? Slug : name.Trim();
        }
        set => Root["name"] = (value ?? "").Trim();
    }

    /// <summary>The language these texts are laid over ("de"); English where the file names none.</summary>
    public string Base
    {
        get
        {
            string code = Str(Root, "base");
            return string.IsNullOrWhiteSpace(code) ? "en" : code.Trim();
        }
        set => Root["base"] = string.IsNullOrWhiteSpace(value) ? "en" : value.Trim();
    }

    private static string Str(JToken parent, string key) => (parent as JObject)?[key]?.Type == JTokenType.String ? (string)parent[key] : null;

    /// <summary>"Mein Deutsch" as "mein-deutsch"; null for a name with no letter or digit in it.</summary>
    public static string SlugOf(string name)
    {
        var slug = new System.Text.StringBuilder();
        foreach (char c in (name ?? "").Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
                slug.Append(c);
            else if (slug.Length > 0 && slug[slug.Length - 1] != '-')
                slug.Append('-');
        }
        string text = slug.ToString().Trim('-');
        if (text.Length > 40)
            text = text.Substring(0, 40).Trim('-');
        return text.Length == 0 ? null : text;
    }

    /// <summary>Every language file of the project, by name. One that cannot be read is among them with its
    /// <see cref="Problem"/>. <paramref name="beside"/>: next to the settings file itself, as with the layout file.</summary>
    public static List<OwnLanguage> List(string settingsPath, bool beside = false)
    {
        var found = new List<OwnLanguage>();
        if (string.IsNullOrEmpty(settingsPath))
            return found;
        try
        {
            ProjectFolder.Settle(settingsPath, beside);
            string folder = ProjectFolder.Of(settingsPath, beside);
            if (!Directory.Exists(folder))
                return found;
            foreach (string file in Directory.GetFiles(folder, $"{FilePrefix}*.json"))
            {
                string name = System.IO.Path.GetFileName(file);
                string slug = name.Substring(FilePrefix.Length, name.Length - FilePrefix.Length - ".json".Length);
                if (slug.Length == 0 || SlugOf(slug) != slug)
                    // Not one of these: a copy, a backup.
                    continue;
                var language = new OwnLanguage { Path = file, Slug = slug };
                try
                {
                    language.Root = JObject.Parse(File.ReadAllText(file));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
                {
                    language.Problem = $"{name} could not be read: {ex.Message}";
                }
                found.Add(language);
            }
        }
        // A folder that cannot be listed has no languages of the user's.
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
        {
        }
        return found.OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>A new language under this name, laid over <paramref name="baseCode"/>; <paramref name="copy"/>: the
    /// texts it starts with. Not written yet. Null for a name that makes no file name.</summary>
    public static OwnLanguage Create(string settingsPath, string name, string baseCode, JObject copy = null, bool beside = false)
    {
        string slug = SlugOf(name);
        if (slug == null || string.IsNullOrEmpty(settingsPath))
            return null;
        var language = new OwnLanguage
        {
            Path = System.IO.Path.Combine(ProjectFolder.Of(settingsPath, beside), $"{FilePrefix}{slug}.json"),
            Slug = slug,
            Root = [],
            Name = name,
            Base = baseCode
        };
        if (copy != null)
            foreach (JProperty property in copy.Properties().Where(p => p.Name != "name" && p.Name != "base"))
                language.Root[property.Name] = property.Value.DeepClone();
        return language;
    }

    /// <summary>Writes the file, its folder too. Throws for a file that could not be read when the window opened
    /// (<see cref="Problem"/>), so it is not written over.</summary>
    public void Save()
    {
        if (Problem != null)
            throw new IOException($"{System.IO.Path.GetFileName(Path)} could not be read when the window opened; it is not written over.");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
        SettingsStore.WriteAllTextAtomic(Path, Root.ToString(Formatting.Indented));
    }

    /// <summary>Another name, and with it another file. False when a file of that name is there already.</summary>
    public bool Rename(string name)
    {
        string slug = SlugOf(name);
        if (slug == null)
            return false;
        string was = Path;
        string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path), $"{FilePrefix}{slug}.json");
        if (slug != Slug && File.Exists(path))
            return false;
        Name = name;
        Path = path;
        Slug = slug;
        Save();
        if (!string.Equals(was, path, StringComparison.OrdinalIgnoreCase) && File.Exists(was))
            File.Delete(was);
        return true;
    }

    /// <summary>Deletes the file, where it is there.</summary>
    public void Delete()
    {
        if (File.Exists(Path))
            File.Delete(Path);
    }

    // ---- The names the customise mode gives ---------------------------------------------------------

    /// <summary>The label this language has for a key, or null.</summary>
    public string Label(string key)
    {
        JToken entry = (Root["keys"] as JObject)?[key];
        return entry is JObject o ? Str(o, "label") : entry?.Type == JTokenType.String ? (string)entry : null;
    }

    /// <summary>Sets a key's label; null takes it away. A help text the file has for the key stays.</summary>
    public void SetLabel(string key, string label)
    {
        if (string.IsNullOrEmpty(key))
            return;
        var keys = Root["keys"] as JObject;
        JToken entry = keys?[key];
        if (label == null)
        {
            if (entry is JObject has)
                has.Remove("label");
            else if (entry != null)
                keys.Remove(key);
        }
        else
        {
            if (keys == null)
                Root["keys"] = keys = [];
            if (entry is JObject has)
                has["label"] = label;
            else
                keys[key] = new JObject { ["label"] = label };
        }
        if (keys?[key] is JObject left && !left.HasValues)
            keys.Remove(key);
        if (keys != null && !keys.HasValues)
            Root.Remove("keys");
    }

    /// <summary>The text of a part (<c>pages</c>, <c>sections</c>, <c>groups</c>) by its id, or null.</summary>
    public string Text(string part, string id) => id == null ? null : Str(Root[part], id);

    /// <summary>Sets the text of a part by its id; null takes it away.</summary>
    public void SetText(string part, string id, string text)
    {
        if (string.IsNullOrEmpty(id))
            return;
        var texts = Root[part] as JObject;
        if (text == null)
            texts?.Remove(id);
        else
        {
            if (texts == null)
                Root[part] = texts = [];
            texts[id] = text;
        }
        if (texts != null && !texts.HasValues)
            Root.Remove(part);
    }
}

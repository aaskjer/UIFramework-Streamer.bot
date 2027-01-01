using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// Settings that live in a file of their own next to the settings file: a setting with <c>file</c> (and
/// optionally <c>field</c>) in the schema is read from that file on open and written back into it on save,
/// and never lands in the settings file itself. A host keeps its word bank or its question list in the file
/// its game already reads, with the editor the window provides.
/// </summary>
public static class Sidecars
{
    /// <summary>The settings kept in a file of their own (<c>file</c>). Not one that names a global as well: such a
    /// value is in no file (Resolve names the declaration).</summary>
    public static IEnumerable<Setting> Of(IEnumerable<Setting> settings) =>
        (settings ?? []).Where(s => !string.IsNullOrWhiteSpace(s.File) && s.Global == null);

    /// <summary>The setting's file: its <c>file</c> where that is rooted, else next to the settings file.</summary>
    public static string PathOf(Setting setting, string settingsPath)
    {
        string file = setting.File.Trim();
        return Path.IsPathRooted(file) ? file : Path.Combine(Path.GetDirectoryName(settingsPath) ?? "", file);
    }

    /// <summary>Puts each sidecar's value into the settings object. A missing file or field leaves the default
    /// (already in the object) in place; a damaged file is logged and leaves the default too.</summary>
    public static void Load(JObject settings, IEnumerable<Setting> schema, string settingsPath, IHostLog log, string prefix, ISet<string> unreadable = null)
    {
        foreach (Setting setting in Of(schema))
        {
            string path = PathOf(setting, settingsPath);
            if (!File.Exists(path))
                continue;
            try
            {
                JToken root = Read(path);
                JToken token = string.IsNullOrWhiteSpace(setting.Field) ? root : (root as JObject)?[setting.Field];
                if (token != null && token.Type != JTokenType.Null)
                    settings[setting.Key] = token.DeepClone();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                unreadable?.Add(setting.Key);
                log?.Warn($"{prefix} {Path.GetFileName(path)} could not be read; the window shows the defaults for '{setting.Key}': {ex.Message}");
            }
        }
        // A list stored as pairs of text is rows from here on, from the settings file or from its own.
        PairList.ToRows(settings, schema);
    }

    /// <summary>A transient setting is never written: it only exists while the window is open. Neither is a note,
    /// nor a value kept in a global of Streamer.bot (<see cref="Globals"/>), nor a list the project keeps itself
    /// (<see cref="ProjectRows"/>): every write of the settings file and the export come through here, so a secret
    /// reaches neither, and one an older file holds goes with the write.</summary>
    public static void DropTransient(JObject main, IEnumerable<Setting> schema)
    {
        foreach (Setting setting in (schema ?? []).Where(s => s.Transient || s.Kind == "note" || s.Global != null || ProjectRows.Applies(s)))
            main.Remove(setting.Key);
    }

    /// <summary>Writes the sidecar values into their files (keeping whatever else a file holds) and returns the
    /// settings without those keys, for the settings file. With <paramref name="only"/>, a file is written only when
    /// one of its keys is in it (what the user changed), so a list the game filled meanwhile is not overwritten; a
    /// file that is not there yet is written anyway when the settings hold more than the default for it, so a list
    /// moving out of the settings file into its own lands there. A file that cannot be read is kept as .broken
    /// before it is written over; one that is held open by another program (the game writing it) stops the write
    /// with an IOException instead. A file of a key in <paramref name="skip"/> (a list the window could not read when
    /// it opened, so it shows defaults) is never written.
    /// <para>A list with a <c>rowKey</c> whose key is in <paramref name="loaded"/> (the rows the window loaded) is
    /// not put over the file's list: it is merged with it as the file holds it at this moment
    /// (<see cref="ListMerge"/>), and what was written is put back into <paramref name="settings"/> under its key.
    /// A file or a property that is not there, or is no array, has nothing to merge with.</para></summary>
    public static JObject Split(JObject settings, IEnumerable<Setting> schema, string settingsPath, ISet<string> only = null, ISet<string> skip = null,
        IDictionary<string, JArray> loaded = null) => Split(settings, schema, settingsPath, only, skip, loaded, null, null);

    /// <summary>The same; a damaged file that could not be kept as .broken before it is written over is told to
    /// <paramref name="log"/>.</summary>
    public static JObject Split(JObject settings, IEnumerable<Setting> schema, string settingsPath, ISet<string> only, ISet<string> skip,
        IDictionary<string, JArray> loaded, IHostLog log, string prefix)
    {
        var main = (JObject)settings.DeepClone();
        foreach (IGrouping<string, Setting> group in Of(schema).GroupBy(s => PathOf(s, settingsPath), StringComparer.OrdinalIgnoreCase))
        {
            string path = group.Key;
            if (skip != null && group.Any(s => skip.Contains(s.Key)))
            {
                foreach (Setting setting in group)
                    main.Remove(setting.Key);
                continue;
            }
            bool moving = !File.Exists(path) && group.Any(s => settings[s.Key] is JToken v && v.Type != JTokenType.Null && !(v is JContainer c && !c.HasValues) && !JToken.DeepEquals(v, s.Default));
            if (only != null && !moving && !group.Any(s => only.Contains(s.Key)))
            {
                foreach (Setting setting in group)
                    main.Remove(setting.Key);
                continue;
            }
            // What the window holds, taken before a merge puts the file's rows in: a write that is tried again
            // merges these anew with the file as it is then.
            var held = group.Select(s => (Setting: s, Value: settings[s.Key]?.DeepClone() ?? new JArray())).ToList();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            SettingsStore.WriteAllTextAtomic(path, () => Compose(path, held, settings, loaded, log, prefix));
            foreach (Setting setting in group)
                main.Remove(setting.Key);
        }
        DropTransient(main, schema);
        PairList.ToText(main, schema);
        return main;
    }

    /// <summary>Whether a path names a file the window works with: the settings file, a list's own file, the .bak of
    /// either, or the layout file. An export is never written over one of them.</summary>
    internal static bool IsOwnFile(string file, string settingsPath, IEnumerable<Setting> schema, string layoutPath)
    {
        string wanted = Path.GetFullPath(file);
        IEnumerable<string> data = Of(schema).Select(s => PathOf(s, settingsPath)).Concat([settingsPath]);
        return data.SelectMany(path => new[] { path, $"{path}.bak" }).Concat([layoutPath])
            .Any(path => !string.IsNullOrEmpty(path) && string.Equals(Path.GetFullPath(path), wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>One file's text: what it holds now, with the window's values put in. With it, what the file held (null
    /// without a file, or with one that may not be read).</summary>
    private static (string Text, string MadeFrom) Compose(string path, List<(Setting Setting, JToken Value)> held, JObject settings, IDictionary<string, JArray> loaded,
        IHostLog log, string prefix)
    {
        string madeFrom = null;
        JToken root = null;
        if (File.Exists(path))
        {
            try
            {
                madeFrom = JsonText.ReadFile(path);
                root = JsonText.Parse(madeFrom);
            }
            // Held open, not damaged: written over it would lose what the project wrote.
            catch (IOException)
            {
                throw;
            }
            catch (Exception damaged) when (damaged is JsonException || damaged is UnauthorizedAccessException)
            {
                // Damaged: written over from what the window holds, but a copy of it stays beside it.
                try
                {
                    File.Copy(path, $"{path}.broken", true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    log?.Warn($"{prefix} {Path.GetFileName(path)} is damaged and could not be kept as "
                        + $"{Path.GetFileName(path)}.broken ({ex.Message}); it is written over.");
                }
                root = null;
            }
        }
        foreach ((Setting Setting, JToken Value) item in held)
        {
            Setting setting = item.Setting;
            JToken value = item.Value.DeepClone();
            // A list the project writes to as well: the rows it added or removed since the window read the
            // file stay as the project has them, the user's changes go in.
            JToken there = string.IsNullOrWhiteSpace(setting.Field) ? root : (root as JObject)?[setting.Field];
            if (loaded != null && loaded.TryGetValue(setting.Key, out JArray was) && was != null && ListMerge.Applies(setting)
                && value is JArray mine && there is JArray theirs)
            {
                value = ListMerge.Merge(was, mine, theirs, setting);
                settings[setting.Key] = value.DeepClone();
            }
            // A list stored as pairs goes into its file as the line of text.
            if (PairList.Applies(setting) && value is JArray pairs)
                value = PairList.Text(pairs, setting.Columns);
            if (string.IsNullOrWhiteSpace(setting.Field))
                root = value;
            else
            {
                JObject obj = root as JObject ?? [];
                obj[setting.Field] = value;
                root = obj;
            }
        }
        return (root.ToString(Formatting.Indented), madeFrom);
    }

    private static JToken Read(string path)
    {
        return JsonText.Parse(JsonText.ReadFile(path));
    }
}

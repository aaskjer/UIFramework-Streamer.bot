using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>What a load produced: the settings over the defaults, and how it went.</summary>
public sealed class SettingsLoad
{
    /// <summary>The defaults with the file's values on top (or the backup's, or the defaults alone).</summary>
    public JObject Settings;
    /// <summary>Why the live file could not be read, or null.</summary>
    public string Damaged;
    /// <summary>The settings came from the .bak the last save kept.</summary>
    public bool FromBackup;
    /// <summary>Why the damaged file could not be kept as .broken, or null: the next save writes over the only copy.</summary>
    public string NotKept;
}

/// <summary>
/// Reads and writes a host's settings file. Every value in the file is kept, missing keys come from the
/// defaults. A write goes beside the live file and is swapped in, with the replaced file kept as .bak when it
/// parses, so a crash halfway through cannot leave a truncated file. Reads retry briefly: the host's game
/// action reads the file while the window is open, so a locked file is normal rather than an error.
/// </summary>
public sealed class SettingsStore
{
    /// <summary>The settings file.</summary>
    public string Path { get; }
    /// <summary>Every setting's value while the file holds none; never null.</summary>
    public JObject Defaults { get; }
    /// <summary>The copy a write keeps of the file it replaces.</summary>
    public string BackupPath => $"{Path}.bak";
    /// <summary>Where a file whose contents are damaged is copied before the window falls back.</summary>
    public string BrokenPath => $"{Path}.broken";

    /// <summary>Old key to canonical key. A file still carrying an old key has it moved on load; the next
    /// save writes the canonical one. Nobody has to touch a file by hand.</summary>
    public Dictionary<string, string> Aliases { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Old key to the factor its value is multiplied with on the move: a fraction becomes a percent
    /// with 100.</summary>
    public Dictionary<string, double> AliasFactors { get; } = new Dictionary<string, double>(StringComparer.Ordinal);

    /// <summary>Old key to the further canonical keys that take its value too (one old switch that became two).</summary>
    public Dictionary<string, List<string>> AliasesShared { get; } = new Dictionary<string, List<string>>(StringComparer.Ordinal);

    /// <summary>A store for the file at <paramref name="path"/>; null <paramref name="defaults"/> are none.</summary>
    public SettingsStore(string path, JObject defaults)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        Defaults = defaults ?? [];
    }

    /// <summary>Adds old keys (<see cref="Aliases"/>), their factors (<see cref="AliasFactors"/>) and the old keys
    /// further settings share (<see cref="AliasesShared"/>); returns this store.</summary>
    public SettingsStore WithAliases(IDictionary<string, string> aliases, IDictionary<string, double> factors = null, IDictionary<string, List<string>> shared = null)
    {
        if (aliases != null)
            foreach (KeyValuePair<string, string> pair in aliases)
                Aliases[pair.Key] = pair.Value;
        if (factors != null)
            foreach (KeyValuePair<string, double> pair in factors)
                AliasFactors[pair.Key] = pair.Value;
        if (shared != null)
            foreach (KeyValuePair<string, List<string>> pair in shared)
                AliasesShared[pair.Key] = [.. pair.Value];
        return this;
    }

    /// <summary>Throws IOException/UnauthorizedAccessException when the file cannot be opened, so the caller
    /// leaves it alone; falls back to the backup, then the defaults, when its contents are damaged. A file
    /// missing beside its backup is read from the backup too.</summary>
    public SettingsLoad Load()
    {
        var result = new SettingsLoad();
        // Nothing is damaged here, so there is no .broken copy and Damaged stays null: the later loads of a
        // save, an import and Reset all lay their changes over the backup's values, not over the defaults.
        JObject kept = BackupOfMissingFile();
        if (kept != null)
        {
            result.Settings = kept;
            result.FromBackup = true;
            return result;
        }
        try
        {
            result.Settings = LoadFile(Path);
            return result;
        }
        catch (InvalidDataException ex)
        {
            result.Damaged = ex.Message;
            result.NotKept = CopyDamaged();
            JObject backup = LoadBackup();
            result.FromBackup = backup != null;
            result.Settings = backup ?? Merged([]);
            return result;
        }
    }

    /// <summary>Never throws; a damaged file falls back to the backup, then the defaults, and a missing one to
    /// the backup.</summary>
    public JObject LoadOrDefaults(IHostLog log, string prefix)
    {
        JObject kept = BackupOfMissingFile();
        if (kept != null)
        {
            string name = System.IO.Path.GetFileName(Path);
            log?.Warn($"{prefix} {name} is missing; the backup of the last save ({name}.bak) is used.");
            return kept;
        }
        try
        {
            return LoadFile(Path);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
        {
            log?.Warn($"{prefix} {System.IO.Path.GetFileName(Path)} could not be read: {ex.Message}");
            return LoadBackup() ?? Merged([]);
        }
    }

    /// <summary>The backup's values over the defaults, or null when there is no backup or it cannot be read.</summary>
    public JObject LoadBackup()
    {
        try
        {
            return File.Exists(BackupPath) ? LoadFile(BackupPath) : null;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>The backup when the file itself is gone beside it (a swap that was cut off, or the file deleted),
    /// else null. The project's UiSettings.Load reads the backup then and runs on it, so the window shows the
    /// same; with the defaults instead, its first save wrote them over what the project used.</summary>
    private JObject BackupOfMissingFile() => File.Exists(Path) ? null : LoadBackup();

    private JObject LoadFile(string path)
    {
        if (!File.Exists(path))
            return Merged([]);
        string json = JsonText.ReadFile(path);
        JObject parsed;
        try
        {
            parsed = JsonText.Object(json);
        }
        catch (JsonException ex)
        {
            // Told apart from an IOException on purpose: one means the file is unreadable and nothing should be
            // touched, the other that its contents are rubbish and the window can fall back to the backup.
            throw new InvalidDataException($"{System.IO.Path.GetFileName(path)}: {ex.Message}", ex);
        }
        return Merged(parsed);
    }

    /// <summary>The defaults with the file's values on top. Keys the defaults do not know are kept, so a
    /// setting the window has no field for survives a save.</summary>
    public JObject Merged(JObject fromFile) => Merged(fromFile, null);

    /// <summary>The same, and the keys that got their value from the file (through an old key too) go into
    /// <paramref name="provided"/>: what an import brings.</summary>
    public JObject Merged(JObject fromFile, ISet<string> provided)
    {
        var merged = (JObject)Defaults.DeepClone();
        var moved = new HashSet<string>(StringComparer.Ordinal);
        fromFile = (JObject)fromFile.DeepClone();
        // A null where the setting has a default is no value: the game's UiSettings reads the default (or an old key)
        // in its place, so the window does too, instead of showing 0, an empty box or a switch that is off.
        foreach (JProperty empty in fromFile.Properties().Where(p => p.Value.Type == JTokenType.Null && Defaults[p.Name] is JToken d && d.Type != JTokenType.Null).ToList())
            empty.Remove();
        // An alias with a dot names a value inside an object of the old file ("PlatformEmotes.twitch"): it is
        // moved out, to every key that takes it, and the object is dropped once it is empty. The old value goes
        // also when the canonical key is in the file already, so it does not linger there forever.
        foreach (KeyValuePair<string, string> pair in Aliases)
        {
            int dot = pair.Key.IndexOf('.');
            if (dot <= 0)
                continue;
            string outer = pair.Key.Substring(0, dot), name = pair.Key.Substring(dot + 1);
            if (!(fromFile[outer] is JObject holder) || !(holder[name] is JToken inner))
                continue;
            double factor = AliasFactors.TryGetValue(pair.Key, out double f) ? f : 1.0;
            var targets = new List<string> { pair.Value };
            if (AliasesShared.TryGetValue(pair.Key, out List<string> also))
                targets.AddRange(also);
            foreach (string target in targets)
                if (fromFile[target] == null && !moved.Contains(target) && inner.Type != JTokenType.Null)
                {
                    merged[target] = Convert(inner, factor, Defaults[target]);
                    moved.Add(target);
                }
            holder.Remove(name);
            if (!holder.HasValues && Defaults.Property(outer) == null)
                fromFile.Remove(outer);
        }
        foreach (JProperty property in fromFile.Properties())
        {
            // An old key that is a setting of its own again is that setting's value, not one to move.
            if (Aliases.TryGetValue(property.Name, out string canonical) && Defaults.Property(property.Name) == null)
            {
                // A null under an old key is no value either: nothing is moved, and the old key goes.
                if (property.Value.Type == JTokenType.Null)
                    continue;
                double factor = AliasFactors.TryGetValue(property.Name, out double f2) ? f2 : 1.0;
                // The old key may feed further settings too (one switch that became two).
                if (AliasesShared.TryGetValue(property.Name, out List<string> more))
                    foreach (string other in more)
                        if (fromFile[other] == null && !moved.Contains(other))
                        {
                            merged[other] = Convert(property.Value, factor, Defaults[other]);
                            moved.Add(other);
                        }
                // The canonical key in the file wins over an old one left behind.
                if (fromFile[canonical] != null || moved.Contains(canonical))
                    continue;
                merged[canonical] = Convert(property.Value, factor, Defaults[canonical]);
                moved.Add(canonical);
                continue;
            }
            merged[property.Name] = property.Value?.DeepClone();
            provided?.Add(property.Name);
        }
        provided?.UnionWith(moved);
        return merged;
    }

    /// <summary>"Reset all": a copy of the settings with the default of every setting the window shows. Keys it
    /// has no field for (a game's own state in the file), hidden, transient and read-only settings and those kept
    /// in a file of their own or in a global of Streamer.bot keep their values. With <paramref name="shown"/> (the keys the window has a field for), so do settings on a page the
    /// user hid or that no page shows.</summary>
    public static JObject ResetShown(JObject current, JObject defaults, IEnumerable<Setting> settings, ISet<string> shown = null)
    {
        var fresh = (JObject)(current ?? []).DeepClone();
        foreach (Setting setting in settings)
            if (!setting.Hidden && setting.ByHand != true && !setting.Transient && !setting.ReadOnly && !KeptByReset(setting) && setting.Global == null && defaults.Property(setting.Key) != null && (shown == null || shown.Contains(setting.Key)))
                fresh[setting.Key] = defaults[setting.Key].DeepClone();
        return fresh;
    }

    /// <summary>A list a reset leaves as it is: one kept in a file of its own (its editor has Restore defaults), one
    /// with fixed rows, whose rows the project sets (the defaults would add or remove some), and one the project
    /// keeps itself, which has no defaults: a reset would hand the project an empty list to keep.</summary>
    public static bool KeptByReset(Setting setting) =>
        !string.IsNullOrWhiteSpace(setting.File) || (setting.FixedRows && setting.Kind == "list") || ProjectRows.Applies(setting);

    private static JToken Convert(JToken value, double factor, JToken shape)
    {
        if (value == null)
            return JValue.CreateNull();
        if (factor != 1.0 && (value.Type == JTokenType.Integer || value.Type == JTokenType.Float) && FieldBinding.ToDouble(((JValue)value).Value, out double number))
        {
            // Ten decimals, as a number box saves them: 0.29 times 100 is 28.999999999999996, which the box shows as 29.
            double scaled = Math.Round(number * factor, 10);
            if (shape?.Type == JTokenType.Integer && Math.Abs(scaled - Math.Round(scaled)) < 1e-9)
                return (long)Math.Round(scaled);
            return scaled;
        }
        return value.DeepClone();
    }

    /// <summary>Writes the settings to the file, indented, as <see cref="WriteAllTextAtomic(string, string)"/> does; makes its folder
    /// first. The replaced file becomes the .bak only when it holds settings: another JSON value ("null", an array) is
    /// damage to <see cref="Load"/>, which reads the .bak then, so it must not take the .bak's place.</summary>
    public void Save(JObject settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
        string text = settings.ToString(Formatting.Indented);
        Swap(Path, () => (text, null), HoldsObject, false);
    }

    /// <summary>Copies the file to <see cref="BrokenPath"/>, over an older copy; never throws.</summary>
    public void KeepDamagedCopy() => CopyDamaged();

    // Null when the copy is there (or there was nothing to copy), else why not: a full disk, a read-only .broken.
    private string CopyDamaged()
    {
        try
        {
            if (File.Exists(Path))
                File.Copy(Path, BrokenPath, true);
            return null;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }

    /// <summary>What <see cref="WriteAllTextAtomic(string, string)"/> does between a swap that failed and its next
    /// try, given the file's path: it waits 40 ms. Tests put their own in.</summary>
    public static Action<string> BeforeRetry = _ => Thread.Sleep(40);

    /// <summary>Writes the text beside the file (.tmp) and swaps it in, keeping the replaced file as .bak when it
    /// holds JSON. A file another program holds is tried again a few times.</summary>
    public static void WriteAllTextAtomic(string path, string text) => Swap(path, () => (text, null), IsReadable, false);

    /// <summary>The same for a text made from the file itself, a list merged with what its file holds: the text comes
    /// with what the file held when it was made (null: there was no file, or it could not be read). It is swapped in only
    /// while the file still holds that. A row the project wrote since then would be written over, so the text is made
    /// again from the file as it is now, as it is after a swap that failed; a file that changes on every try ends in an
    /// IOException. A text that cannot be made (the file held open) stops the write at once.</summary>
    internal static void WriteAllTextAtomic(string path, Func<(string Text, string MadeFrom)> text) => Swap(path, text, IsReadable, true);

    // worthKeeping says whether the replaced file becomes the .bak.
    private static void Swap(string path, Func<(string Text, string MadeFrom)> text, Func<string, bool> worthKeeping, bool fromFile)
    {
        const int Tries = 5;
        string temp = $"{path}.tmp";
        bool swapFailed = false;
        for (int attempt = 1; ; attempt++)
        {
            (string content, string madeFrom) = text();
            try
            {
                File.WriteAllText(temp, content);
                // Both asked before the check, so that the swap follows it at once: a project that swaps its own file in
                // can still do so in between. A file that turns up after the check makes the move fail.
                bool replaces = File.Exists(path);
                string backup = replaces && worthKeeping(path) ? $"{path}.bak" : null;
                using FileStream held = fromFile ? HoldUnchanged(path, madeFrom) : null;
                // Where a swap failed before, the last try lets go of the file first, for a drive that swaps no file
                // somebody has open.
                if (swapFailed && attempt == Tries)
                    held?.Dispose();
                swapFailed = true;
                if (replaces)
                    File.Replace(temp, path, backup);
                else
                    File.Move(temp, path);
                return;
            }
            catch (IOException) when (attempt < Tries)
            {
                BeforeRetry(path);
            }
        }
    }

    // The file held open, so that nobody writes into it before the swap; reading it and the swap itself go on. Throws
    // an IOException when it no longer holds what the text was made from. Null when there still is no file, or when it
    // may not be read, which the text was made without as well.
    private static FileStream HoldUnchanged(string path, string madeFrom)
    {
        FileStream held;
        try
        {
            held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        }
        catch (FileNotFoundException) when (madeFrom == null)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        try
        {
            // Read as File.ReadAllText reads it, which the text was made from.
            using var reader = new StreamReader(held, Encoding.UTF8, true, 4096, leaveOpen: true);
            if (reader.ReadToEnd() != madeFrom)
                throw new IOException($"{System.IO.Path.GetFileName(path)} was changed while it was being saved.");
            return held;
        }
        catch (IOException)
        {
            held.Dispose();
            throw;
        }
    }

    // Read as LoadFile reads it: what Load would take is what is worth keeping.
    private static bool HoldsObject(string path)
    {
        try
        {
            JsonText.Object(File.ReadAllText(path));
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
        {
            return false;
        }
    }

    /// <summary>Whether the file holds JSON that parses, whatever its shape: one worth keeping as .bak.</summary>
    public static bool IsReadable(string path)
    {
        try
        {
            // Any JSON: a sidecar list file is an array, and it deserves its .bak as much as the settings file.
            JToken.Parse(File.ReadAllText(path));
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException
            || ex is NotSupportedException)
        {
            return false;
        }
    }
}

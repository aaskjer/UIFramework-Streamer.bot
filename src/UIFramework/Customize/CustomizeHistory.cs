using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UIFramework;

/// <summary>
/// The customise mode's way back (Ctrl+Z, the undo button of its bar): before each change the mode wrote, how the
/// layout file and the files of the user's own languages were. It lasts while the mode is on; the window drops it
/// when the mode ends.
/// </summary>
internal sealed class CustomizeHistory
{
    /// <summary>How many changes it goes back at most; the oldest goes first.</summary>
    public const int Most = 50;

    /// <summary>One change: the layout file before it, the language files before it, and the page in front when it
    /// was made, which the window shows again when the change is taken back.</summary>
    public sealed class Step
    {
        /// <summary>The layout file's text (<see cref="LayoutFile.Saved"/>).</summary>
        public string Layout;
        /// <summary>Every language file of the user's, by its full path, with its text.</summary>
        public Dictionary<string, string> Languages;
        /// <summary>The page in front when the change was made; null: the one in front then.</summary>
        public string Page;
    }

    // Null: the window keeps no languages of the user's (it names its own, or has no settings file).
    private readonly string _folder;
    private readonly List<Step> _steps = [];
    // The language files as the last change left them, kept from then on: renaming or removing a language writes
    // its file before the change is committed, so they are read after each change, not before the next.
    private Dictionary<string, string> _languages;

    private CustomizeHistory(string folder)
    {
        _folder = folder;
        _languages = Languages(folder);
    }

    /// <summary>A history from now, with the language files in <paramref name="folder"/> as they are (null: none
    /// are kept).</summary>
    public static CustomizeHistory Begin(string folder) => new(folder);

    /// <summary>How many changes can be taken back.</summary>
    public int Count => _steps.Count;

    /// <summary>The change taken back next, or null.</summary>
    public Step Last => _steps.Count == 0 ? null : _steps[_steps.Count - 1];

    /// <summary>A change was written: the layout file was <paramref name="before"/> and is <paramref name="after"/>
    /// now. Kept unless nothing changed, neither the layout nor a language file.</summary>
    public void Add(string before, string after, string page)
    {
        Dictionary<string, string> now = Languages(_folder);
        if (before == after && Same(_languages, now))
            return;
        _steps.Add(new Step { Layout = before, Languages = _languages, Page = page });
        if (_steps.Count > Most)
            _steps.RemoveAt(0);
        _languages = now;
    }

    /// <summary>Drops <see cref="Last"/> once it was taken back.</summary>
    public void DropLast()
    {
        if (_steps.Count > 0)
            _steps.RemoveAt(_steps.Count - 1);
    }

    /// <summary>Reads the language files again, after a change that could not be written in full or one taken
    /// back.</summary>
    public void Settle() => _languages = Languages(_folder);

    /// <summary>Writes the language files back as <paramref name="step"/> found them: the ones changed or removed
    /// since get their text again, the ones made since are deleted. A file that could not be read then is left as
    /// it is. Throws where a file could not be written.</summary>
    public void PutBack(Step step)
    {
        if (step.Languages == null || _languages == null)
            return;
        foreach (KeyValuePair<string, string> file in step.Languages.Where(f => f.Value != null))
            if (!_languages.TryGetValue(file.Key, out string text) || text != file.Value)
                SettingsStore.WriteAllTextAtomic(file.Key, file.Value);
        foreach (string made in _languages.Keys.Where(path => !step.Languages.ContainsKey(path)).ToList())
            if (File.Exists(made))
                File.Delete(made);
    }

    private static bool Same(Dictionary<string, string> one, Dictionary<string, string> other) =>
        one == null || other == null
            ? one == other
            : one.Count == other.Count && one.All(file => other.TryGetValue(file.Key, out string text) && text == file.Value);

    /// <summary>The language files in the folder as <see cref="OwnLanguage.List"/> finds them, by full path, with
    /// their text (null for one that could not be read); a copy or backup beside them is not one of them. Empty for
    /// no folder, null for one that could not be listed: nothing is put back or deleted then.</summary>
    private static Dictionary<string, string> Languages(string folder)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (folder == null || !Directory.Exists(folder))
            return found;
        string[] files;
        try
        {
            files = Directory.GetFiles(folder, $"{OwnLanguage.FilePrefix}*.json");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            return null;
        }
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            int length = name.Length - OwnLanguage.FilePrefix.Length - ".json".Length;
            string slug = length > 0 ? name.Substring(OwnLanguage.FilePrefix.Length, length) : null;
            if (slug == null || OwnLanguage.SlugOf(slug) != slug)
                continue;
            try
            {
                found[file] = File.ReadAllText(file);
            }
            // Held or gone in the moment: known to be there, so a step back neither writes nor deletes it.
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                found[file] = null;
            }
        }
        return found;
    }
}

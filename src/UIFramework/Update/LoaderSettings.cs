using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// What holds for every extension in this Streamer.bot, kept once beside the shared DLL in <c>loader.json</c>
/// (<see cref="UpdateNotices.Folder"/>): <c>autoUpdate</c> and <c>skipVersion</c>, written by the settings action, and
/// <c>stableOnly</c>, the switch on every About page. The settings action reads the same file.
/// </summary>
public static class LoaderSettings
{
    /// <summary>The file, in <see cref="UpdateNotices.Folder"/>.</summary>
    public static string FilePath => Path.Combine(UpdateNotices.Folder, "loader.json");

    /// <summary>The file; an empty one when there is none, null when it cannot be read (locked, damaged): then it
    /// counts as empty, and nothing is written over it.</summary>
    internal static JObject Read()
    {
        try
        {
            return File.Exists(FilePath) ? JObject.Parse(File.ReadAllText(FilePath)) : [];
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
        {
            return null;
        }
    }

    /// <summary>Whether updates are offered and announced only where they are stable releases: of UIFramework and of
    /// every extension. A window that needs a newer UIFramework than the newest stable one still offers the
    /// pre-release it needs. On where the file says nothing or cannot be read (from 4.0.0; off before).</summary>
    public static bool StableOnly => !(Read()?["stableOnly"] is JValue { Type: JTokenType.Boolean } on && !(bool)on);

    /// <summary>Writes <see cref="StableOnly"/> down where the file says nothing: the settings action 1.1.0 reads the same
    /// file and takes nothing for off. Nothing is written where there is no Streamer.bot with a UIFramework folder (the
    /// preview).</summary>
    internal static void KeepStableOnly()
    {
        if (Directory.Exists(UpdateNotices.Folder) && Read() is { } loader && loader["stableOnly"] == null)
            SetStableOnly(true);
    }

    /// <summary>Switches <see cref="StableOnly"/>. False when the file could not be read (it is not written over then) or
    /// written.</summary>
    public static bool SetStableOnly(bool value)
    {
        JObject loader = Read();
        if (loader == null)
            return false;
        loader["stableOnly"] = value;
        try
        {
            Directory.CreateDirectory(UpdateNotices.Folder);
            SettingsStore.WriteAllTextAtomic(FilePath, loader.ToString(Formatting.Indented));
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            return false;
        }
    }
}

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
    /// pre-release it needs. Off where the file says nothing or cannot be read.</summary>
    public static bool StableOnly => Read()?["stableOnly"] is JValue { Type: JTokenType.Boolean } on && (bool)on;

    /// <summary>Switches <see cref="StableOnly"/>; off takes the key out of the file. False when the file could not be
    /// read (it is not written over then) or written.</summary>
    public static bool SetStableOnly(bool value)
    {
        JObject loader = Read();
        if (loader == null)
            return false;
        if (value)
            loader["stableOnly"] = true;
        else
            loader.Remove("stableOnly");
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

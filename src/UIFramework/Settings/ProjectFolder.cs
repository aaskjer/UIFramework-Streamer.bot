using System;
using System.IO;

namespace UIFramework;

/// <summary>
/// Where the window keeps what it writes for a project: the folder <c>UIFramework</c> next to the project's
/// settings file, with the layout file, the declared layout beside it and the languages of the user's own. A
/// settings action before 0.4.0 reads and writes the layout file next to the settings file itself, so with one of
/// those everything stays there.
/// </summary>
public static class ProjectFolder
{
    /// <summary>The folder's name.</summary>
    public const string Name = "UIFramework";

    /// <summary>The first settings action (its StubVersion) that looks for the layout file in the folder.</summary>
    public const string FirstStub = "0.4.0";

    /// <summary>Whether a settings action of this version keeps the layout file next to the settings file. One that
    /// names no version (the preview, a test, a host that calls the DLL itself) does not.</summary>
    public static bool Beside(string stubVersion)
    {
        Version has = Web.ParseVersion(stubVersion), first = Web.ParseVersion(FirstStub);
        return has != null && has < first;
    }

    /// <summary>The folder of a project's files: <c>UIFramework</c> next to its settings file, or with
    /// <paramref name="beside"/> the settings file's own folder.</summary>
    public static string Of(string settingsPath, bool beside = false)
    {
        string folder = Path.GetDirectoryName(settingsPath) ?? ".";
        return beside ? folder : Path.Combine(folder, Name);
    }

    /// <summary>
    /// Moves the project's files to where they belong from where an earlier version (or a newer settings action)
    /// left them: the layout file with its .broken copy and the languages of the user's own. A file the wanted
    /// place has already stays where it is, and one that cannot be moved is copied. The declared layout is
    /// written anew anyway and only removed from the other place. Nothing here ever fails the open.
    /// </summary>
    public static void Settle(string settingsPath, bool beside = false)
    {
        if (string.IsNullOrEmpty(settingsPath))
            return;
        try
        {
            string wanted = Of(settingsPath, beside), other = Of(settingsPath, !beside);
            if (!Directory.Exists(other))
                return;
            Take(other, wanted, LayoutFile.FileName);
            Take(other, wanted, $"{LayoutFile.FileName}.broken");
            foreach (string file in Directory.GetFiles(other, $"{OwnLanguage.FilePrefix}*.json"))
                Take(other, wanted, Path.GetFileName(file));
            string declared = Path.Combine(other, LayoutDefault.FileName);
            if (File.Exists(declared))
                File.Delete(declared);
            // The folder the files left, when it was theirs alone.
            if (beside && Directory.GetFileSystemEntries(other).Length == 0)
                Directory.Delete(other);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
        {
        }
    }

    private static void Take(string from, string to, string name)
    {
        string source = Path.Combine(from, name), target = Path.Combine(to, name);
        if (!File.Exists(source) || File.Exists(target))
            return;
        Directory.CreateDirectory(to);
        try
        {
            File.Move(source, target);
        }
        catch (Exception moveFailed) when (moveFailed is IOException || moveFailed is UnauthorizedAccessException)
        {
            // Held by another program: a copy is read now, and the file itself stays behind.
            try
            {
                File.Copy(source, target, false);
            }
            catch (Exception copyFailed) when (copyFailed is IOException || copyFailed is UnauthorizedAccessException)
            {
            }
        }
    }
}

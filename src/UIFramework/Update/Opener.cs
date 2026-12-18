using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace UIFramework;

/// <summary>What the window opens for the project: a preview button's answer, <c>open</c> in an action's. A web
/// address (http, https), a file or a folder, by Windows' own choice of program (a page in the browser). A path
/// that is not rooted is read from the Streamer.bot folder. Programs and scripts are not run, and addresses of
/// other kinds (mailto:, ms-settings:, …) are not followed: what the project answers may come from a value the user
/// typed, and the window only shows things.</summary>
public static class Opener
{
    /// <summary>What opens a checked target. Tests put their own in.</summary>
    public static Action<string> Start = target => Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true })?.Dispose();

    /// <summary>The folder a path that is not rooted is read from. Tests put their own in.</summary>
    public static Func<string> BaseFolder = () => AppDomain.CurrentDomain.BaseDirectory;

    // Whatever Windows would run, mount or install rather than show: by its own programs, or by one that is often
    // there (Python, Perl, Ruby, Java, Excel).
    private static readonly HashSet<string> Programs = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".psd1", ".ps1xml", ".ps2", ".ps2xml", ".psc1", ".psc2",
        ".msh", ".msh1", ".msh2", ".mshxml", ".msh1xml", ".msh2xml", ".vb", ".vbs", ".vbe", ".js", ".jse", ".ws", ".wsc",
        ".wsf", ".wsh", ".msi", ".msp", ".mst", ".msu", ".msc", ".scr", ".pif", ".hta", ".chm", ".hlp", ".cpl", ".lnk",
        ".reg", ".jar", ".jnlp", ".url", ".website", ".appref-ms", ".application", ".xbap", ".gadget", ".inf", ".ins",
        ".isp", ".its", ".scf", ".sct", ".shb", ".shs", ".dll", ".ocx", ".sys", ".settingcontent-ms", ".library-ms",
        ".search-ms", ".searchconnector-ms", ".appx", ".msix", ".appxbundle", ".msixbundle", ".appinstaller", ".ppkg",
        ".diagcab", ".diagcfg", ".diagpkg", ".iso", ".img", ".vhd", ".vhdx", ".theme", ".themepack", ".deskthemepack",
        ".rdp", ".wsb", ".xll", ".py", ".pyw", ".pyc", ".pyo", ".pyz", ".pyzw", ".pl", ".rb", ".vsmacros"
    };

    private static readonly Regex Scheme = new(@"^[A-Za-z][A-Za-z0-9+.\-]+:", RegexOptions.CultureInvariant);

    /// <summary>Whether a plain-text answer names something to open rather than saying why there is nothing: a web
    /// address, a file: address, or a rooted path that is there.</summary>
    public static bool LooksOpenable(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;
        string target = Unquoted(text);
        if (target.IndexOf('\n') >= 0)
            return false;
        if (IsWeb(target) || target.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            return true;
        if (IsNetwork(target))
            return false;
        try
        {
            return Path.IsPathRooted(target) && (File.Exists(target) || Directory.Exists(target));
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>A path on another computer (\\server\share, //server/share, a file: address with a host), or one
    /// of Windows' device paths (\\?\, \\.\). Only looking whether a file on another computer is there signs the
    /// user in to that computer with their Windows account.</summary>
    private static bool IsNetwork(string path) =>
        path.Length >= 2 && (path[0] == '\\' || path[0] == '/') && (path[1] == '\\' || path[1] == '/');

    /// <summary>What a target opens as, or null with why it is not opened (in the window's language).</summary>
    public static string Check(string target, out string why)
    {
        why = null;
        string text = Unquoted(target ?? "");
        if (text.Length == 0)
        {
            why = Text.T("open.nothing");
            return null;
        }
        if (IsWeb(text))
        {
            if (Uri.TryCreate(text, UriKind.Absolute, out Uri web) && (web.Scheme == Uri.UriSchemeHttp || web.Scheme == Uri.UriSchemeHttps))
                return web.AbsoluteUri;
            why = Text.T("open.badAddress", text);
            return null;
        }
        string path = text;
        if (text.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri file) || !file.IsFile)
            {
                why = Text.T("open.badAddress", text);
                return null;
            }
            path = file.LocalPath;
        }
        else if (Scheme.IsMatch(text) && !(text.Length >= 2 && char.IsLetter(text[0]) && text[1] == ':' && (text.Length == 2 || text[2] == '\\' || text[2] == '/')))
        {
            // Another kind of address (mailto:, ms-settings:, a program's own); a drive letter is a path.
            why = Text.T("open.scheme", text);
            return null;
        }
        if (IsNetwork(path))
        {
            why = Text.T("open.network", text);
            return null;
        }
        try
        {
            if (!Path.IsPathRooted(path))
                path = Path.Combine(BaseFolder() ?? "", path);
            path = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException || ex is System.Security.SecurityException)
        {
            why = Text.T("open.badPath", text, ex.Message);
            return null;
        }
        if (Directory.Exists(path))
            return path;
        if (!File.Exists(path))
        {
            why = Text.T("open.missing", path);
            return null;
        }
        if (Programs.Contains(Path.GetExtension(path)))
        {
            why = Text.T("open.program", path);
            return null;
        }
        return path;
    }

    /// <summary>Opens a target once it is checked. Null when it opened; else why not, which also goes to the log.</summary>
    public static string Open(string target, IHostLog log, string prefix)
    {
        string checkedTarget = Check(target, out string why);
        if (checkedTarget == null)
        {
            log?.Warn($"{prefix ?? "[UIFramework]"} Not opened: {why}");
            return why;
        }
        try
        {
            Start(checkedTarget);
            return null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException || ex is IOException
            || ex is NotSupportedException || ex is ArgumentException)
        {
            log?.Warn($"{prefix ?? "[UIFramework]"} Could not open {checkedTarget}: {ex.Message}");
            return ex.Message;
        }
    }

    private static bool IsWeb(string text) =>
        text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    private static string Unquoted(string text)
    {
        string trimmed = text.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            trimmed = trimmed.Substring(1, trimmed.Length - 2).Trim();
        return trimmed;
    }
}

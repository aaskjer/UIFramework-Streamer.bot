using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace UIFramework;

/// <summary>
/// What the buttons beside a path field do. The folder button opens the folder the value names, or the folder a
/// named file is in; the browse button lets the user choose with Windows' own dialog, a file dialog for a file and a
/// folder dialog for a folder, starting where the value points. A relative value counts from the Streamer.bot
/// folder, and a choice is written as a full path: a project may read a relative value from a folder of its own.
/// </summary>
public static class PathPicker
{
    /// <summary>The glyph of the browse button: three dots, as Windows draws "choose...".</summary>
    public const string BrowseGlyph = "";

    /// <summary>What the browse button shows: a file or a folder dialog, the folder it starts in and, for a file,
    /// the name filled in.</summary>
    public sealed class Plan
    {
        /// <summary>A file dialog; false: a folder dialog.</summary>
        public bool File;
        /// <summary>The folder the dialog starts in.</summary>
        public string Folder;
        /// <summary>The file's name filled in; null for a folder dialog.</summary>
        public string FileName;
        /// <summary>The kinds of file offered first, before every file: the extensions the setting names
        /// (<c>files</c>), without a dot. Null or empty where it names none.</summary>
        public List<string> Extensions;
    }

    /// <summary>The extensions in a setting's <c>files</c> ("png,jpg"), without dots and stars, each once; empty for "*",
    /// any file.</summary>
    public static List<string> Extensions(string files) =>
        (files ?? "").Split([',', ';', ' ', '|'], StringSplitOptions.RemoveEmptyEntries).Select(e => e.Trim('*', '.').ToLowerInvariant()).Where(e => e.Length > 0).Distinct().ToList();

    /// <summary>The plan for a setting that holds a file (<c>files</c>): always a file dialog. A web address in the field
    /// is no path, so the dialog starts in the base folder then.</summary>
    public static Plan ForFile(string value, string fallback, string baseFolder, string files)
    {
        Plan plan = For(value, fallback, baseFolder);
        plan.File = true;
        plan.Extensions = Extensions(files);
        return plan;
    }

    /// <summary>The file dialog's filter: the kinds the plan offers first, else the kind of the file filled in, then every
    /// file.</summary>
    public static string FilterOf(Plan plan, string allFiles)
    {
        List<string> kinds = plan.Extensions ?? [];
        string own = Path.GetExtension(plan.FileName ?? "").TrimStart('.');
        if (kinds.Count == 0 && own.Length > 0)
            kinds = [own];
        string masks = string.Join(";", kinds.Select(k => $"*.{k}"));
        string first = kinds.Count == 0 ? "" : $"{string.Join(", ", kinds.Select(k => k.ToUpperInvariant()))} ({masks})|{masks}|";
        return $"{first}{allFiles} (*.*)|*.*";
    }

    /// <summary>The value made absolute: without the spaces and quotes around it, a relative one joined to
    /// <paramref name="baseFolder"/>. Null for an empty value or one that is no path.</summary>
    public static string Absolute(string value, string baseFolder)
    {
        string path = (value ?? "").Trim().Trim('"').Trim();
        if (path.Length == 0)
            return null;
        try
        {
            return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(baseFolder ?? "", path));
        }
        // Characters no path may have.
        catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Whether an absolute path names a file: a folder that is there is a folder, a file that is there a
    /// file; what is not there yet is a file when its name has an extension ("state.json").</summary>
    public static bool NamesFile(string path, Func<string, bool> folderExists, Func<string, bool> fileExists)
    {
        if (string.IsNullOrEmpty(path) || folderExists(path))
            return false;
        return fileExists(path) || Path.HasExtension(path);
    }

    /// <summary>The folder the folder button opens: the one the value names, or for a value that names a file the
    /// one the file is in. Null for an empty value.</summary>
    public static string FolderToOpen(string value, string baseFolder) => FolderToOpen(value, baseFolder, Directory.Exists, File.Exists);

    /// <summary><see cref="FolderToOpen(string, string)"/> with the checks for a folder and a file handed in, for
    /// tests.</summary>
    public static string FolderToOpen(string value, string baseFolder, Func<string, bool> folderExists, Func<string, bool> fileExists)
    {
        string path = Absolute(value, baseFolder);
        if (path == null)
            return null;
        return NamesFile(path, folderExists, fileExists) ? Path.GetDirectoryName(path) ?? path : path;
    }

    /// <summary>What the browse button shows for a field's value and its default: a file dialog when either names a
    /// file (the default says what the setting holds while the value is empty or names a folder), else a folder
    /// dialog. The dialog starts where the value points, while it is empty where the default does: in the folder the
    /// path names or is in, or the nearest one above it that is there, else in <paramref name="baseFolder"/>. A
    /// file dialog has the file's name filled in.</summary>
    public static Plan For(string value, string fallback, string baseFolder) => For(value, fallback, baseFolder, Directory.Exists, File.Exists);

    /// <summary><see cref="For(string, string, string)"/> with the checks for a folder and a file handed in, for
    /// tests.</summary>
    public static Plan For(string value, string fallback, string baseFolder, Func<string, bool> folderExists, Func<string, bool> fileExists)
    {
        string path = Absolute(value, baseFolder), declared = Absolute(fallback, baseFolder);
        string start = path ?? declared;
        bool startIsFile = NamesFile(start, folderExists, fileExists);
        var plan = new Plan { File = startIsFile || NamesFile(declared, folderExists, fileExists) };
        string folder = start;
        if (startIsFile)
        {
            plan.FileName = Path.GetFileName(start);
            folder = Path.GetDirectoryName(start);
        }
        else if (plan.File)
            // A folder in a file's setting: the default's file in it.
            plan.FileName = Path.GetFileName(declared);
        while (!string.IsNullOrEmpty(folder) && !folderExists(folder))
            folder = Path.GetDirectoryName(folder);
        plan.Folder = string.IsNullOrEmpty(folder) ? baseFolder : folder;
        return plan;
    }

    /// <summary>A chosen path as the field stores it: always the full path, also under the Streamer.bot folder.
    /// Projects do not agree where a relative value starts (Blackjack and Battleship read their overlay folder from
    /// their own folder), and a full path means the same to every one of them.</summary>
    public static string Stored(string chosen)
    {
        if (string.IsNullOrEmpty(chosen))
            return chosen;
        string full = Path.GetFullPath(chosen);
        // A folder without the separator behind it, as the dialog gives it; a drive's root keeps it ("D:\").
        return full.Length > (Path.GetPathRoot(full) ?? "").Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    /// <summary>Shows the dialog the plan names over <paramref name="owner"/>: the chosen path, or null when the user
    /// cancelled. <paramref name="allFiles"/> names the file dialog's filter for every file.</summary>
    public static string Choose(Plan plan, Window owner, string title, string allFiles)
    {
        if (!plan.File)
            return ChooseFolder(plan.Folder, owner, title);
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = title,
            // A file the project writes itself need not be there yet.
            CheckFileExists = false,
            InitialDirectory = plan.Folder ?? "",
            FileName = plan.FileName ?? "",
            Filter = FilterOf(plan, allFiles)
        };
        bool? chosen = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return chosen == true ? dialog.FileName : null;
    }

    // The folder dialog is the shell's own (IFileOpenDialog with FOS_PICKFOLDERS): WPF has none, and Windows Forms'
    // FolderBrowserDialog would bring System.Windows.Forms into the DLL.
    private static string ChooseFolder(string start, Window owner, string title)
    {
        var dialog = (IFileOpenDialog)new FileOpenDialog();
        try
        {
            dialog.GetOptions(out uint options);
            dialog.SetOptions(options | FosPickFolders | FosForceFileSystem | FosPathMustExist);
            if (!string.IsNullOrEmpty(title))
                dialog.SetTitle(title);
            if (!string.IsNullOrEmpty(start) && SHCreateItemFromParsingName(start, IntPtr.Zero, typeof(IShellItem).GUID, out IShellItem folder) == 0)
                dialog.SetFolder(folder);
            IntPtr parent = owner != null ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
            if (dialog.Show(parent) != 0)
                // Cancelled.
                return null;
            dialog.GetResult(out IShellItem chosen);
            chosen.GetDisplayName(SigdnFileSysPath, out string path);
            return path;
        }
        finally
        {
            Marshal.ReleaseComObject(dialog);
        }
    }

    private const uint FosPickFolders = 0x20, FosForceFileSystem = 0x40, FosPathMustExist = 0x800;
    private const uint SigdnFileSysPath = 0x80058000;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IShellItem item);

    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialog { }

    // IModalWindow's Show, then IFileDialog's methods and IFileOpenDialog's own, in the order of their vtable.
    [ComImport, Guid("D57C7288-D4AD-4768-BE02-9D969532D960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint count, IntPtr filters);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        void GetFolder(out IShellItem folder);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem item);
        void AddPlace(IShellItem item, int place);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
        void Close(int result);
        void SetClientGuid([In] ref Guid guid);
        void ClearClientData();
        void SetFilter(IntPtr filter);
        void GetResults(out IntPtr items);
        void GetSelectedItems(out IntPtr items);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr bindContext, [In] ref Guid handler, [In] ref Guid riid, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }
}

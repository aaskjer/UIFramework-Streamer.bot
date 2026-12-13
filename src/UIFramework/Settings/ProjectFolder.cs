using System;
using System.IO;

namespace UIFramework
{
    /// <summary>
    /// Where the window keeps what it writes for a project: the folder <c>UIFramework</c> next to the project's
    /// settings file, with the layout file, the declared layout beside it and the languages of the user's own.
    /// Before 2.9.0 they lay next to the settings file itself.
    /// </summary>
    public static class ProjectFolder
    {
        public const string Name = "UIFramework";

        /// <summary>The folder of a project's files: <c>UIFramework</c> next to its settings file.</summary>
        public static string Of(string settingsPath) => Path.Combine(Before(settingsPath), Name);

        /// <summary>Where a version before 2.9.0 kept them: the settings file's own folder.</summary>
        public static string Before(string settingsPath) => Path.GetDirectoryName(settingsPath) ?? ".";

        /// <summary>
        /// Moves the project's files into the folder from next to the settings file, where a version before 2.9.0
        /// left them: the layout file with its .broken copy and the languages of the user's own. A file the folder
        /// has already stays where it is, and one that cannot be moved is copied. The declared layout is written
        /// anew anyway and only removed from the old place. Nothing here ever fails the open.
        /// </summary>
        public static void Settle(string settingsPath)
        {
            if (string.IsNullOrEmpty(settingsPath)) return;
            try
            {
                string wanted = Of(settingsPath), other = Before(settingsPath);
                if (!Directory.Exists(other)) return;
                Take(other, wanted, LayoutFile.FileName);
                Take(other, wanted, LayoutFile.FileName + ".broken");
                foreach (var file in Directory.GetFiles(other, OwnLanguage.FilePrefix + "*.json"))
                    Take(other, wanted, Path.GetFileName(file));
                string declared = Path.Combine(other, LayoutDefault.FileName);
                if (File.Exists(declared)) File.Delete(declared);
            }
            catch (Exception) { }
        }

        private static void Take(string from, string to, string name)
        {
            string source = Path.Combine(from, name), target = Path.Combine(to, name);
            if (!File.Exists(source) || File.Exists(target)) return;
            Directory.CreateDirectory(to);
            try { File.Move(source, target); }
            catch (Exception)
            {
                // Held by another program: a copy is read now, and the file itself stays behind.
                try { File.Copy(source, target, false); } catch (Exception) { }
            }
        }
    }
}

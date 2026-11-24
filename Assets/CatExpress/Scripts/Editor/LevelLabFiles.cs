using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using UnityEditor;
using UnityEngine;

namespace CatExpress.EditorTools
{
    internal static class LevelLabFiles
    {
        private const string AssetFolder = "Assets/CatExpress/Data/Levels";
        private static readonly Regex FileName = new Regex(@"^lvl-[0-9]{4}\.json\z", RegexOptions.CultureInvariant);

        internal static string DirectoryPath => Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels");

        internal static string DraftsPath => Path.Combine(DirectoryPath, LabLevelIds.DraftsFolder);

        /// <summary>Where the open panel starts: the Drafts folder when it exists, else the level folder.</summary>
        internal static string OpenPath => Directory.Exists(DraftsPath) ? DraftsPath : DirectoryPath;

        internal static ValidationIssue NextId(out string id) => LabLevelIds.NextIn(DirectoryPath, out id);

        /// <summary>The path of a new level: new levels start in the Drafts folder.</summary>
        internal static string DraftPath(string id) => Path.Combine(DraftsPath, id + ".json");

        internal static bool IsLevelPath(string path)
        {
            var fullPath = Path.GetFullPath(path);
            var folder = Path.GetDirectoryName(fullPath);
            return FileName.IsMatch(Path.GetFileName(fullPath)) && (SamePath(folder, DirectoryPath) || SamePath(folder, DraftsPath));
        }

        internal static string Write(string path, string text, string ownedPath, string savedText)
        {
            if (!IsLevelPath(path))
                return "Choose a lvl-NNNN.json file in CatExpress/Data/Levels or its Drafts folder.";

            var replacing = File.Exists(path);
            if (replacing)
            {
                if (string.IsNullOrEmpty(ownedPath) || !SamePath(path, ownedPath))
                    return "A file already uses this ID. Open that file to edit it.";

                if (!Matches(path, savedText))
                    return "This file changed on disk. Reopen it before saving.";

                if (!EditorUtility.DisplayDialog("Overwrite level?", "Replace " + Path.GetFileName(path) + " with this draft?", "Overwrite", "Cancel"))
                    return "Save cancelled.";
            }

            if (!replacing && ClaimedInOtherFolder(path))
                return "A file already uses this ID in the other level folder. Open that file to edit it.";

            // Stage the content before touching an existing file. Move refuses an ID claimed during a new save.
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tempPath = Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(tempPath, text);
                if (replacing)
                {
                    if (!Matches(path, savedText))
                        return "This file changed on disk. Reopen it before saving.";

                    File.Replace(tempPath, path, null);
                }
                else
                    File.Move(tempPath, path);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }

            return null;
        }

        /// <summary>Imports the file at its real path, in the level folder or in Drafts.</summary>
        internal static void Import(string path)
        {
            var fullPath = Path.GetFullPath(path);
            var relative = fullPath.Substring(Path.GetFullPath(DirectoryPath).Length).TrimStart('\\', '/').Replace('\\', '/');
            AssetDatabase.ImportAsset(AssetFolder + "/" + relative);
        }

        private static bool ClaimedInOtherFolder(string path)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            var other = SamePath(folder, DirectoryPath) ? DraftsPath : DirectoryPath;
            return File.Exists(Path.Combine(other, Path.GetFileName(path)));
        }

        private static bool Matches(string path, string expected) =>
            File.Exists(path) && string.Equals(File.ReadAllText(path), expected, StringComparison.Ordinal);

        private static bool SamePath(string a, string b) => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b),
            Application.platform == RuntimePlatform.WindowsEditor ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }
}

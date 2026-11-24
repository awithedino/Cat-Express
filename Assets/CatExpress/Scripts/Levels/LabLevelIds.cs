using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CatExpress.Core.LevelData;

namespace CatExpress.Levels
{
    /// <summary>Allocates level IDs above the highest known file number.</summary>
    public static class LabLevelIds
    {
        private const int LastNumber = 9999;
        private static readonly Regex FilePattern = new Regex(@"^lvl-([0-9]{4})\.json\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public const string DraftsFolder = "Drafts";

        /// <summary>Allocates above every ID in the level folder, its Drafts folder and the playlist, so no ID is reused.</summary>
        public static ValidationIssue NextIn(string levelsDir, out string id)
        {
            id = null;
            var names = new List<string>(Directory.GetFiles(levelsDir));
            var drafts = Path.Combine(levelsDir, DraftsFolder);
            if (Directory.Exists(drafts))
            {
                names.AddRange(Directory.GetFiles(drafts));
            }

            var issues = new List<ValidationIssue>();
            var playlist = LevelReader.ReadPlaylist(File.ReadAllText(Path.Combine(levelsDir, LevelFolder.PlaylistFileName)), issues);
            if (playlist == null || issues.Any(issue => !issue.IsWarning))
            {
                return new ValidationIssue("V13", LevelFolder.PlaylistFileName, "cannot reserve playlist IDs. " + string.Join(" | ", issues));
            }

            names.AddRange(playlist.Levels.Select(entry => entry.Id + ".json"));
            return Next(names, out id);
        }

        /// <summary>Pass active and retired file names to reserve their numbers.</summary>
        public static ValidationIssue Next(IEnumerable<string> fileNames, out string id)
        {
            id = null;
            if (fileNames == null)
            {
                return new ValidationIssue("V13", "id", "a list of existing file names is required");
            }

            var highest = 0;
            foreach (var entry in fileNames)
            {
                if (string.IsNullOrEmpty(entry))
                {
                    continue;
                }

                var name = entry.Substring(Math.Max(entry.LastIndexOf('/'), entry.LastIndexOf('\\')) + 1);
                var match = FilePattern.Match(name);
                if (match.Success)
                {
                    highest = Math.Max(highest, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
                }
            }

            if (highest == LastNumber)
            {
                return new ValidationIssue("V13", "id", "the four-digit level ID range is exhausted");
            }

            id = "lvl-" + (highest + 1).ToString("D4", CultureInfo.InvariantCulture);
            return null;
        }

        internal static bool IsValid(string id) =>
            id != null && Regex.IsMatch(id, @"^lvl-[0-9]{4}\z", RegexOptions.CultureInvariant);
    }
}

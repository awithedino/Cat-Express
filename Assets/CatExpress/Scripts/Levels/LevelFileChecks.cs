using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CatExpress.Core.LevelData;

namespace CatExpress.Levels
{
    /// <summary>
    /// The file-level checks (docs/LEVEL_DATA_DESIGN.md section 6.2): the format rules V10 to V13, the stage's required
    /// blocks, a pre-simulation sanity check of the solution, and the semantic rules from Core.
    /// Rule V9 proper (the solution replays to a win) needs the simulation and is added with milestone M1.
    /// </summary>
    public static class LevelFileChecks
    {
        private static readonly Regex IdPattern = new Regex(@"^lvl-\d{4}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Checks a level. <paramref name="fileName"/> and <paramref name="fileText"/> are optional: give them to also check
        /// that the file name matches the id (V13) and that the text equals the formatter's output (V11).
        /// </summary>
        public static List<ValidationIssue> Check(LevelDocument d, string fileName = null, string fileText = null)
        {
            var r = new List<ValidationIssue>();

            if (!IdPattern.IsMatch(d.Id))
            {
                r.Add(new ValidationIssue("V13", "id", "an id looks like lvl-0001, was \"" + d.Id + "\""));
            }

            if (fileName != null && Path.GetFileNameWithoutExtension(fileName) != d.Id)
            {
                r.Add(new ValidationIssue("V13", "(file)", "the file name must be " + d.Id + ".json, was " + Path.GetFileName(fileName)));
            }

            r.AddRange(LevelValidator.Validate(d.Def, d.Stage));

            if (d.Stage >= LevelStage.Solved && d.SolutionTaps == null)
            {
                r.Add(new ValidationIssue("V0", "solution", "the solved stage needs a solution"));
            }

            if (d.Stage >= LevelStage.Ready && d.Metrics == null)
            {
                r.Add(new ValidationIssue("V0", "metrics", "the ready stage needs metrics"));
            }

            CheckSolutionSanity(d, r);
            CheckHashes(d, r);

            if (fileText != null)
            {
                var canonical = LevelWriter.ToJson(d);
                // Git may check files out with CRLF line endings, so line-ending style is not compared (the formatter writes LF).
                if (!string.Equals(canonical, fileText.Replace("\r\n", "\n"), StringComparison.Ordinal))
                {
                    r.Add(new ValidationIssue("V11", "(file)", "not in canonical form; run the formatter (CatExpress/Levels/Format all level files)"));
                }
            }

            return r;
        }

        private static void CheckSolutionSanity(LevelDocument d, List<ValidationIssue> r)
        {
            if (d.SolutionTaps == null)
            {
                return;
            }

            var ids = new HashSet<int>(d.Def.Trains.Select(t => t.Id));
            var seen = new HashSet<int>();
            foreach (var tap in d.SolutionTaps)
            {
                if (!ids.Contains(tap))
                {
                    r.Add(new ValidationIssue("V9", "solution.taps", "train id " + tap + " does not exist"));
                }
                else if (!seen.Add(tap))
                {
                    r.Add(new ValidationIssue("V9", "solution.taps", "train id " + tap + " is tapped twice"));
                }
            }

            if (seen.Count != ids.Count)
            {
                r.Add(new ValidationIssue("V9", "solution.taps", "the solution taps " + seen.Count + " of " + ids.Count + " trains; it must tap every train once"));
            }
        }

        private static void CheckHashes(LevelDocument d, List<ValidationIssue> r)
        {
            var hash = LevelHash.Compute(d.Def);
            CheckOneHash(d.SolutionFor, "solution.for", hash, "solution", r);
            CheckOneHash(d.Metrics?.For, "metrics.for", hash, "measurements", r);
        }

        private static void CheckOneHash(string stored, string path, string actual, string what, List<ValidationIssue> r)
        {
            if (stored == null)
            {
                return;
            }

            if (!LevelHash.IsWellFormed(stored))
            {
                r.Add(new ValidationIssue("V10", path, "not a hash: expected sha256: followed by 64 lower-case hex digits"));
            }
            else if (stored != actual)
            {
                r.Add(new ValidationIssue("V10", path, "stale: the playable data changed since the " + what + " was made"));
            }
        }

        /// <summary>Playlist checks: unique ids, and every playlist entry has a level file and every level file is in the playlist (V13).</summary>
        public static List<ValidationIssue> CheckPlaylist(Playlist p, ICollection<string> levelFileIds)
        {
            var r = new List<ValidationIssue>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < p.Levels.Count; i++)
            {
                var id = p.Levels[i].Id;
                if (!seen.Add(id))
                {
                    r.Add(new ValidationIssue("V13", "levels[" + i + "].id", "duplicate id " + id));
                }

                if (!levelFileIds.Contains(id))
                {
                    r.Add(new ValidationIssue("V13", "levels[" + i + "].id", "no level file for " + id));
                }
            }

            foreach (var id in levelFileIds)
            {
                if (!seen.Contains(id))
                {
                    r.Add(new ValidationIssue("V13", "(playlist)", "level file " + id + " is not in the playlist"));
                }
            }

            return r;
        }
    }

    /// <summary>Loads, checks and formats a folder of level files with its playlist.</summary>
    public static class LevelFolder
    {
        public const string PlaylistFileName = "Playlist.json";

        private static readonly Regex LevelFileName = new Regex(@"^lvl-\d{4}\.json$", RegexOptions.CultureInvariant);

        public static List<string> LevelFiles(string dir) =>
            Directory.GetFiles(dir, "lvl-*.json").OrderBy(f => f, StringComparer.Ordinal).ToList();

        private static string ReadText(string path, List<ValidationIssue> issues)
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                issues.Add(new ValidationIssue("V11", Path.GetFileName(path), "starts with a byte-order mark; the formatter writes none"));
            }

            return new UTF8Encoding(false).GetString(bytes).TrimStart('﻿');
        }

        private static void AddAll(List<ValidationIssue> into, string file, IEnumerable<ValidationIssue> from)
        {
            foreach (var i in from)
            {
                into.Add(new ValidationIssue(i.Code, file + ": " + i.Path, i.Message, i.IsWarning));
            }
        }

        /// <summary>Reads and checks every level file and the playlist. Returns the documents by id.</summary>
        public static Dictionary<string, LevelDocument> CheckAll(string dir, List<ValidationIssue> issues, out Playlist playlist)
        {
            var docs = new Dictionary<string, LevelDocument>(StringComparer.Ordinal);

            // A JSON file with any other name would be silently ignored and never shipped, so it is reported.
            foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                var name = Path.GetFileName(file);
                if (name != PlaylistFileName && !LevelFileName.IsMatch(name))
                {
                    issues.Add(new ValidationIssue("V13", name, "not a level file: level files are named lvl-NNNN.json, and the playlist is " + PlaylistFileName));
                }
            }

            foreach (var file in LevelFiles(dir))
            {
                var name = Path.GetFileName(file);
                var local = new List<ValidationIssue>();
                var text = ReadText(file, local);
                var doc = LevelReader.Read(text, local);
                if (doc != null)
                {
                    local.AddRange(LevelFileChecks.Check(doc, file, text));
                    docs[doc.Id] = doc;
                }

                AddAll(issues, name, local);
            }

            playlist = null;
            var playlistPath = Path.Combine(dir, PlaylistFileName);
            if (!File.Exists(playlistPath))
            {
                issues.Add(new ValidationIssue("V13", PlaylistFileName, "missing"));
                return docs;
            }

            var pl = new List<ValidationIssue>();
            var plText = ReadText(playlistPath, pl);
            playlist = LevelReader.ReadPlaylist(plText, pl);
            if (playlist != null)
            {
                pl.AddRange(LevelFileChecks.CheckPlaylist(playlist, docs.Keys));
                if (!string.Equals(LevelWriter.PlaylistToJson(playlist), plText.Replace("\r\n", "\n"), StringComparison.Ordinal))
                {
                    pl.Add(new ValidationIssue("V11", "(file)", "not in canonical form; run the formatter"));
                }
            }

            AddAll(issues, PlaylistFileName, pl);
            return docs;
        }

        /// <summary>
        /// Rewrites every level file and the playlist in canonical form. With <paramref name="write"/> false it only counts
        /// the files that would change. Returns that count.
        /// </summary>
        public static int FormatAll(string dir, List<ValidationIssue> issues, bool write)
        {
            var changed = 0;
            var utf8 = new UTF8Encoding(false);
            foreach (var file in LevelFiles(dir))
            {
                var local = new List<ValidationIssue>();
                var doc = LevelReader.Read(ReadText(file, local), local);
                AddAll(issues, Path.GetFileName(file), local);
                if (doc == null)
                {
                    continue;
                }

                var text = LevelWriter.ToJson(doc);
                if (!string.Equals(text, File.ReadAllText(file).Replace("\r\n", "\n"), StringComparison.Ordinal))
                {
                    changed++;
                    if (write)
                    {
                        File.WriteAllText(file, text, utf8);
                    }
                }
            }

            var playlistPath = Path.Combine(dir, PlaylistFileName);
            if (File.Exists(playlistPath))
            {
                var local = new List<ValidationIssue>();
                var pl = LevelReader.ReadPlaylist(ReadText(playlistPath, local), local);
                AddAll(issues, PlaylistFileName, local);
                if (pl != null)
                {
                    var text = LevelWriter.PlaylistToJson(pl);
                    if (!string.Equals(text, File.ReadAllText(playlistPath).Replace("\r\n", "\n"), StringComparison.Ordinal))
                    {
                        changed++;
                        if (write)
                        {
                            File.WriteAllText(playlistPath, text, utf8);
                        }
                    }
                }
            }

            return changed;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Levels;
using CatExpress.Core.LevelData;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// CI for the committed level files in Assets/CatExpress/Data/Levels: the same checks the menu command runs
    /// (docs/LEVEL_DATA_DESIGN.md sections 6 and 7). Rule V9 proper (the solution replays to a win) arrives with milestone M1.
    /// </summary>
    public class LevelFilesTests
    {
        [Test]
        public void EveryCommittedLevelFileAndThePlaylistPassAllChecks()
        {
            var issues = new List<ValidationIssue>();
            var docs = LevelFolder.CheckAll(TestLevels.LevelsDir, issues, out var playlist);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.IsNotNull(playlist);
            Assert.AreEqual(8, docs.Count);
        }

        [Test]
        public void ThePlaylistListsTheEightLevelsInOrder()
        {
            LevelFolder.CheckAll(TestLevels.LevelsDir, new List<ValidationIssue>(), out var playlist);
            CollectionAssert.AreEqual(
                Enumerable.Range(1, 8).Select(n => "lvl-" + n.ToString("D4")).ToArray(),
                playlist.Levels.Select(e => e.Id).ToArray());
        }

        [Test]
        public void TheFormatterWouldChangeNothing()
        {
            var issues = new List<ValidationIssue>();
            Assert.AreEqual(0, LevelFolder.FormatAll(TestLevels.LevelsDir, issues, false), "run CatExpress/Levels/Format all level files");
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
        }

        [Test]
        public void PrototypeLevelsStillMatchThePinnedPrototype()
        {
            // A level whose origin is "prototype" must keep the playable data and the solution it had in the prototype,
            // because the golden replays of milestone M1 are measured against them. Names, notes, tags and metrics may change.
            // A deliberate change to the playable data makes the level origin "tweaked" (design section 8.4), which leaves this set.
            var issues = new List<ValidationIssue>();
            var converted = LevelMigrations.FromV1File(File.ReadAllText(TestLevels.V1Path), issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            var committed = LevelFolder.CheckAll(TestLevels.LevelsDir, new List<ValidationIssue>(), out _);
            var checkedCount = 0;
            foreach (var expected in converted)
            {
                if (!committed.TryGetValue(expected.Id, out var actual) || actual.Origin != "prototype")
                {
                    continue;
                }

                checkedCount++;
                Assert.AreEqual(LevelHash.Compute(expected.Def), LevelHash.Compute(actual.Def), expected.Id + ": playable data changed");
                CollectionAssert.AreEqual(expected.SolutionTaps, actual.SolutionTaps, expected.Id + ": solution changed");
            }

            Assert.Greater(checkedCount, 0, "no prototype-origin level left to check; if that is intended, remove this test");
        }

        [Test]
        public void V13_AStrayJsonFileInTheLevelFolderIsReported()
        {
            var dir = Path.Combine(Path.GetTempPath(), "catexpress-levels-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "Playlist.json"), LevelWriter.PlaylistToJson(new Playlist()));
                File.WriteAllText(Path.Combine(dir, "level-9.json"), "{}");
                File.WriteAllText(Path.Combine(dir, "Lvl-0009.json"), "{}");
                var issues = new List<ValidationIssue>();
                LevelFolder.CheckAll(dir, issues, out _);
                Assert.AreEqual(2, issues.Count(i => i.Code == "V13" && i.Message.Contains("not a level file")), TestLevels.Codes(issues));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void EveryLevelFileUsesTheDocumentedStructure()
        {
            // A guard against silent drift: the files hold only the blocks the design allows at the ready stage.
            foreach (var file in LevelFolder.LevelFiles(TestLevels.LevelsDir))
            {
                var text = File.ReadAllText(file);
                StringAssert.Contains("\"schema\": 2", text, file);
                StringAssert.Contains("\"stage\": \"ready\"", text, file);
                StringAssert.DoesNotContain("\"dir\"", text, file);
                StringAssert.DoesNotContain("\"rate\"", text, file);
            }
        }
    }
}

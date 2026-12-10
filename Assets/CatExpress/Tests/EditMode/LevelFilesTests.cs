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
            Assert.AreEqual(35, docs.Count);
            Assert.IsTrue(docs.Values.All(doc => doc.Def.EngineCells == 2 && doc.Stage == LevelStage.Ready));
        }

        [Test]
        public void ThePlaylistListsTheThirtyFiveLevelsInOrder()
        {
            LevelFolder.CheckAll(TestLevels.LevelsDir, new List<ValidationIssue>(), out var playlist);
            var expected = new[]
            {
                17, 18, 19, 27, 28, 29, 30, 31, 32, 21, 33, 20, 36, 22, 23, 34, 24, 25, 35, 26,
                38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52
            };
            CollectionAssert.AreEqual(expected.Select(n => "lvl-" + n.ToString("0000")),
                playlist.Levels.Select(e => e.Id));
            CollectionAssert.AreEqual(new[] { 10, 20, 30 }, playlist.Levels.Select((entry, index) => (entry, index))
                .Where(pair => pair.entry.Boss).Select(pair => pair.index + 1));
        }

        [Test]
        public void TheFormatterWouldChangeNothing()
        {
            var issues = new List<ValidationIssue>();
            Assert.AreEqual(0, LevelFolder.FormatAll(TestLevels.LevelsDir, issues, false), "run CatExpress/Levels/Format all level files");
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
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

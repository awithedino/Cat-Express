using System;
using System.IO;
using System.Linq;
using System.Text;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public class LabLevelTests
    {
        [Test]
        public void Gdd_14_1_AllocatesAboveTheHighestKnownFileNumber()
        {
            var names = new[] { "Playlist.json", "lvl-0001.json", @"archive\LVL-0008.JSON", "x/lvl-0005.json", "lvl-9000.json.bak" };
            Assert.IsNull(LabLevelIds.Next(names, out var id));
            Assert.AreEqual("lvl-0009", id);
            Assert.IsNull(LabLevelIds.Next(Array.Empty<string>(), out id));
            Assert.AreEqual("lvl-0001", id);
            Assert.AreEqual("V13", LabLevelIds.Next(new[] { "lvl-9999.json" }, out id).Code);
            Assert.IsNull(id);
        }

        [Test]
        public void Gdd_14_1_NewIdsAreAllocatedAcrossTheLevelFolderDraftsAndPlaylist()
        {
            var dir = Path.Combine(Path.GetTempPath(), "catexpress-ids-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, LabLevelIds.DraftsFolder));
            try
            {
                var playlist = new Playlist();
                playlist.Levels.Add(new PlaylistEntry { Id = "lvl-0003" });
                File.WriteAllText(Path.Combine(dir, LevelFolder.PlaylistFileName), LevelWriter.PlaylistToJson(playlist));
                File.WriteAllText(Path.Combine(dir, "lvl-0003.json"), "{}");
                Assert.IsNull(LabLevelIds.NextIn(dir, out var id));
                Assert.AreEqual("lvl-0004", id, "level folder and playlist only");

                File.WriteAllText(Path.Combine(dir, LabLevelIds.DraftsFolder, "lvl-0009.json"), "{}");
                Assert.IsNull(LabLevelIds.NextIn(dir, out id));
                Assert.AreEqual("lvl-0010", id, "a draft number is never reused");

                playlist.Levels.Add(new PlaylistEntry { Id = "lvl-0012" });
                File.WriteAllText(Path.Combine(dir, LevelFolder.PlaylistFileName), LevelWriter.PlaylistToJson(playlist));
                Assert.IsNull(LabLevelIds.NextIn(dir, out id));
                Assert.AreEqual("lvl-0013", id, "a playlist ID without a file is reserved");

                Directory.Delete(Path.Combine(dir, LabLevelIds.DraftsFolder), true);
                Assert.IsNull(LabLevelIds.NextIn(dir, out id));
                Assert.AreEqual("lvl-0013", id, "a missing Drafts folder is fine");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void Gdd_5_5_TwoEngineCellsTakeOneMoreCellAndOneFewerCarriage()
        {
            var lab = NewDraft(2, 8);
            Assert.AreEqual(1, lab.Document.Def.EngineCells);
            Assert.AreEqual("V1", lab.SetEngineCells(0).Code);
            Assert.AreEqual("V1", lab.SetEngineCells(3).Code);
            Assert.IsNull(lab.AddTrain(new Cell(0, 0), out var train));
            for (var y = 1; y < LevelValidator.MaxCells(1); y++)
                Assert.IsNull(lab.AppendCell(train, new Cell(0, y)), "cell " + y);
            Assert.AreEqual(LevelValidator.MaxCells(1) - 1, lab.TotalCarriages);
            Assert.AreEqual("V3", lab.AppendCell(train, new Cell(0, LevelValidator.MaxCells(1))).Code, "a seventh cell is too long for one engine cell");

            Assert.IsNull(lab.SetEngineCells(2));
            Assert.AreEqual(LevelValidator.MaxCells(1) - 2, lab.TotalCarriages, "the second engine cell carries no cats");
            Assert.IsNull(lab.AppendCell(train, new Cell(0, LevelValidator.MaxCells(1))), "the paint limit grows by one cell");
            Assert.AreEqual("V3", lab.AppendCell(train, new Cell(0, LevelValidator.MaxCells(2))).Code);
            Assert.AreEqual(LevelValidator.MaxCells(2) - 2, lab.TotalCarriages);
            Assert.AreEqual(lab.TotalCarriages + 1, lab.Document.Def.Trains[0].Carriages(1));

            Assert.AreEqual("V3", lab.SetEngineCells(1).Code, "one engine cell would leave this train too long");
            Assert.AreEqual(2, lab.Document.Def.EngineCells);
            Assert.IsNull(lab.RemoveLastCell(train));
            Assert.IsNull(lab.SetEngineCells(1));
            Assert.AreEqual(LevelValidator.MaxCells(1) - 1, lab.TotalCarriages);

            lab.Document.Def.Cap = lab.TotalCarriages + 1;
            Assert.IsNull(lab.CheckCapacity(), "a capacity above the carriage total is allowed");
            Assert.AreEqual(lab.Document.Def.Cap, lab.MaxCapacity);
            lab.Document.Def.Cap = 0;
            Assert.AreEqual(lab.TotalCarriages, lab.MaxCapacity, "the field ceiling follows the engine size");
        }

        [Test]
        public void Gdd_14_1_NewDraftValidatesItsIdentityAndGrid()
        {
            Assert.AreEqual("V13", LabLevel.Create("009", "Lab", 3, 4, out var lab).Code);
            Assert.IsNull(lab);
            Assert.AreEqual("grid.w", LabLevel.Create("lvl-0009", "Lab", 0, 4, out _).Path);
            Assert.AreEqual("grid.h", LabLevel.Create("lvl-0009", "Lab", 3, LevelValidator.MaxGrid + 1, out _).Path);
            Assert.AreEqual("name", LabLevel.Create("lvl-0009", " ", 3, 4, out _).Path);

            lab = NewDraft();
            Assert.AreEqual("lvl-0009", lab.Document.Id);
            Assert.AreEqual(lab.Document.Id, lab.Document.Def.Id);
            Assert.AreEqual((3, 4), (lab.Document.Def.W, lab.Document.Def.H));
            Assert.AreEqual("hand", lab.Document.Origin);
            Assert.IsEmpty(lab.Document.Def.Trains);
            Assert.AreEqual(LevelStage.Layout, lab.Document.Stage);
        }

        [Test]
        public void Gdd_5_2_PaintRejectsInvalidCellsAndSupportsUndoAndDelete()
        {
            var lab = NewDraft();
            Assert.IsNull(lab.AddTrain(new Cell(1, 0), out var front));
            Assert.IsNull(lab.AddTrain(new Cell(1, 2), out var back));
            Assert.AreNotEqual(front, back);

            Assert.AreEqual("V2", lab.AppendCell(front, new Cell(-1, 0)).Code);
            Assert.AreEqual("V2", lab.AppendCell(front, new Cell(1, 2)).Code);
            Assert.AreEqual("V2", lab.AddTrain(new Cell(1, 0), out _).Code);
            Assert.AreEqual("V3", lab.AppendCell(front, new Cell(2, 1)).Code);
            Assert.AreEqual(1, lab.Document.Def.Trains[0].Cells.Count);
            Assert.IsNull(lab.AppendCell(front, new Cell(1, 1)));
            Assert.AreEqual((0, -1), lab.Document.Def.Trains[0].Direction);
            Assert.IsNull(lab.RemoveLastCell(front));
            Assert.IsNull(lab.AppendCell(back, new Cell(1, 1)), "the undone cell is available");
            Assert.IsNull(lab.DeleteTrain(back));
            Assert.AreEqual(1, lab.Document.Def.Trains.Count);
            Assert.AreEqual("V1", lab.RemoveLastCell(back).Code);
            Assert.IsNull(lab.RemoveLastCell(front));
            Assert.AreEqual("V3", lab.RemoveLastCell(front).Code);
        }

        [Test]
        public void Gdd_5_4_SettingsRejectBadInputsAndKeepOrderedTimetable()
        {
            var lab = NewDraft();
            Assert.IsNull(lab.AddTrain(new Cell(0, 0), out var train));
            Assert.AreEqual("V4", lab.SetColour(train, Palette.ColourCount).Code);
            Assert.IsNull(lab.SetColour(train, 1));
            Assert.AreEqual("V1", lab.SetCap(-1).Code);
            Assert.IsNull(lab.SetCap(2));
            Assert.AreEqual("V1", lab.SetName(" ").Code);
            Assert.IsNull(lab.SetName("New name"));

            var entries = new[] { new TimetableEntry { Color = 1 }, new TimetableEntry { Color = 0, Count = 2 } };
            Assert.IsNull(lab.SetTimetable(entries));
            entries[0].Count = 0;
            Assert.AreEqual("timetable[0].count", lab.SetTimetable(entries).Path);
            Assert.AreEqual("New name", lab.Document.Name);
            Assert.AreEqual(2, lab.Document.Def.Cap);
            Assert.AreEqual(1, lab.Document.Def.Trains[0].Color);
            CollectionAssert.AreEqual(new[] { (1, 3), (0, 2) }, lab.Document.Def.Timetable.Select(entry => (entry.Color, entry.Count)));
        }

        [Test]
        public void Gdd_14_1_OpeningAndResavingEveryPrototypePreservesItsBytes()
        {
            var files = LevelFolder.LevelFiles(TestLevels.PrototypeDir);
            Assert.AreEqual(8, files.Count);
            foreach (var file in files)
            {
                var bytes = File.ReadAllBytes(file);
                var text = Encoding.UTF8.GetString(bytes);
                Assert.IsEmpty(LabLevel.Open(text, out var lab), file);
                Assert.AreEqual(LevelStage.Ready, lab.RefreshStage(out var issues), TestLevels.Codes(issues));
                var saveText = lab.GetSaveText(out var needsWrite);

                Assert.AreEqual(LevelWriter.ToJson(lab.Document), saveText, file);
                Assert.AreEqual(text.Replace("\r\n", "\n"), saveText, file);
                var bytesAfterSave = needsWrite ? Encoding.UTF8.GetBytes(saveText) : bytes;
                CollectionAssert.AreEqual(bytes, bytesAfterSave, file);
                Assert.IsFalse(needsWrite, file);
            }
        }

        [Test]
        public void Gdd_14_1_EveryLevelAndDraftOpensPlayableAndResavesUnchanged()
        {
            // Level 1 and its two-cell draft carry a capacity above their carriage total; the Lab must not refuse them.
            var files = LevelFolder.LevelFiles(TestLevels.LevelsDir)
                .Concat(LevelFolder.LevelFiles(Path.Combine(TestLevels.LevelsDir, LabLevelIds.DraftsFolder))).ToList();
            Assert.GreaterOrEqual(files.Count, 16);
            var overCapacity = 0;
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                Assert.IsEmpty(LabLevel.Open(text, out var lab), file);
                if (lab.Document.Def.Cap > lab.TotalCarriages)
                {
                    overCapacity++;
                }

                Assert.IsNull(lab.CheckCapacity(), file);
                Assert.GreaterOrEqual(lab.MaxCapacity, lab.Document.Def.Cap, file);
                Assert.IsEmpty(lab.CheckPlayable(), file);
                Assert.AreEqual(text.Replace("\r\n", "\n"), lab.GetSaveText(out var needsWrite), file);
                Assert.IsFalse(needsWrite, file);
            }

            Assert.GreaterOrEqual(overCapacity, 1, "no level over its carriage total left; if intended, drop this guard");
        }

        [Test]
        public void Gdd_14_1_OpeningBadJsonReportsIssuesAndFormattingUsesTheWriter()
        {
            Assert.IsNotEmpty(LabLevel.Open("{", out var lab));
            Assert.IsNull(lab);

            var json = LevelWriter.ToJson(TestLevels.Level3Doc());
            var oversized = json.Replace("\"w\": 4", "\"w\": 9999999999999999999999999999");
            Assert.AreNotEqual(json, oversized);
            Assert.IsTrue(LabLevel.Open(oversized, out lab).Any(issue => issue.Code == "V1"));
            Assert.IsNull(lab);

            Assert.IsEmpty(LabLevel.Open(json + "\n", out lab));
            Assert.AreEqual(json, lab.GetSaveText(out var needsWrite));
            Assert.IsTrue(needsWrite);
        }

        [Test]
        public void Gdd_14_1_DraftReloadRetainsTheLastSavedBaseline()
        {
            var original = LevelWriter.ToJson(TestLevels.Level3Doc());
            Assert.IsEmpty(LabLevel.Open(original, out var lab));
            Assert.IsNull(lab.SetName("Edited name"));
            var draft = lab.GetSaveText(out var needsWrite);
            Assert.IsTrue(needsWrite);

            Assert.IsEmpty(LabLevel.Open(draft, out var reloaded));
            reloaded.MarkSaved(original);
            Assert.AreEqual(draft, reloaded.GetSaveText(out needsWrite));
            Assert.IsTrue(needsWrite);

            reloaded.MarkSaved(draft);
            reloaded.GetSaveText(out needsWrite);
            Assert.IsFalse(needsWrite);
        }

        internal static LabLevel NewDraft(int width = 3, int height = 4)
        {
            Assert.IsNull(LabLevel.Create("lvl-0009", "Lab", width, height, out var lab));
            return lab;
        }
    }
}

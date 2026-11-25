using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>Reader, formatter, hash and format rules V10 to V13 (docs/LEVEL_DATA_DESIGN.md sections 3 and 6).</summary>
    public class LevelFormatTests
    {
        // Computed with Python on the same normalised data:
        // hashlib.sha256(json.dumps(playable, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode()).hexdigest()
        private const string SampleLevelHash = "sha256:f73d9f90d015bf57543d50aa2ff58d4d517dd69ef02d9f34fd6737ca148ad7cd";

        private const string SampleLevelCompactText =
            "{\"blockers\":[],\"grid\":{\"h\":6,\"w\":5},\"rules\":{\"cap\":5,\"engineCells\":2,\"stations\":3},\"timetable\":[{\"color\":1,\"count\":3},{\"color\":2,\"count\":3},{\"color\":1,\"count\":3},{\"color\":0,\"count\":3}],\"trains\":["
            + "{\"cells\":[[1,1],[0,1],[0,2],[0,3],[0,4]],\"color\":2,\"id\":0},"
            + "{\"cells\":[[1,0],[2,0],[2,1],[3,1]],\"color\":0,\"id\":1},"
            + "{\"cells\":[[1,2],[1,3],[2,3],[3,3],[4,3]],\"color\":1,\"id\":2},"
            + "{\"cells\":[[2,4],[3,4],[4,4]],\"color\":0,\"id\":3},"
            + "{\"cells\":[[0,5],[1,5],[2,5],[3,5],[4,5]],\"color\":1,\"id\":4}]}";

        private static LevelDocument ReadOk(string json)
        {
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(json, issues);
            Assert.IsNotNull(doc, TestLevels.Codes(issues));
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            return doc;
        }

        private static List<ValidationIssue> ReadIssues(string json)
        {
            var issues = new List<ValidationIssue>();
            LevelReader.Read(json, issues);
            return issues;
        }

        private static string Canonical() => LevelWriter.ToJson(TestLevels.SampleLevelDoc());

        // ---- hash ----

        [Test]
        public void HashMatchesThePythonReference()
        {
            Assert.AreEqual(SampleLevelCompactText, LevelHash.CompactSortedText(TestLevels.SampleLevel()));
            Assert.AreEqual(SampleLevelHash, LevelHash.Compute(TestLevels.SampleLevel()));
        }

        [Test]
        public void HashIgnoresNamesSolutionAndMetrics()
        {
            var a = TestLevels.SampleLevelDoc();
            var b = TestLevels.SampleLevelDoc();
            b.Name = "Something else";
            b.SolutionTaps = new List<int> { 0, 1, 2, 3, 4 };
            b.Metrics.EscapeRounds = 99;
            Assert.AreEqual(LevelHash.Compute(a.Def), LevelHash.Compute(b.Def));
        }

        [Test]
        public void HashChangesWhenThePlayableDataChanges()
        {
            var a = TestLevels.SampleLevel();
            var b = TestLevels.SampleLevel();
            b.Trains[3].Cells[1] = new Cell(3, 4);   // same cell as before
            Assert.AreEqual(LevelHash.Compute(a), LevelHash.Compute(b));
            b.Trains[0].Color = 3;
            Assert.AreNotEqual(LevelHash.Compute(a), LevelHash.Compute(b));
            var c = TestLevels.SampleLevel();
            c.Cap = 6;
            Assert.AreNotEqual(LevelHash.Compute(a), LevelHash.Compute(c));
        }

        [Test]
        public void HashDoesNotDependOnTrainListOrder()
        {
            var a = TestLevels.SampleLevel();
            var b = TestLevels.SampleLevel();
            b.Trains.Reverse();
            Assert.AreEqual(LevelHash.Compute(a), LevelHash.Compute(b));
        }

        [Test]
        public void HashDependsOnTimetableOrder()
        {
            var a = TestLevels.SampleLevel();
            var b = TestLevels.SampleLevel();
            b.Timetable.Reverse();
            Assert.AreNotEqual(LevelHash.Compute(a), LevelHash.Compute(b));
        }

        [Test]
        public void AnExplicitDefaultAndAnOmittedDefaultHashAlike()
        {
            var plain = Canonical();
            Assert.IsFalse(plain.Contains("\"count\""), "defaults are omitted in files");
            var explicitDefaults = plain.Replace("{ \"color\": 1 }", "{ \"color\": 1, \"count\": 3 }");
            Assert.AreNotEqual(plain, explicitDefaults);
            var a = ReadOk(plain);
            var b = ReadOk(explicitDefaults);
            Assert.AreEqual(LevelHash.Compute(a.Def), LevelHash.Compute(b.Def));
            Assert.AreEqual(plain, LevelWriter.ToJson(b), "the formatter writes the omitted form");
        }

        [Test]
        public void HashShapeIsChecked()
        {
            Assert.IsTrue(LevelHash.IsWellFormed(SampleLevelHash));
            Assert.IsFalse(LevelHash.IsWellFormed("sha256:ABC"));
            Assert.IsFalse(LevelHash.IsWellFormed(null));
            Assert.IsFalse(LevelHash.IsWellFormed(SampleLevelHash.ToUpperInvariant()));
        }

        // ---- formatter ----

        [Test]
        public void FormatterIsIdempotent()
        {
            var once = Canonical();
            var twice = LevelWriter.ToJson(ReadOk(once));
            Assert.AreEqual(once, twice);
        }

        [Test]
        public void FormatterWritesLfOnlyAndATrailingNewline()
        {
            var text = Canonical();
            Assert.IsFalse(text.Contains("\r"));
            Assert.IsTrue(text.EndsWith("}\n"));
        }

        [Test]
        public void FormatterKeepsEveryLineWithinWidthExceptLongHashes()
        {
            foreach (var line in Canonical().Split('\n'))
            {
                if (line.Contains("sha256:"))
                {
                    continue;
                }

                Assert.LessOrEqual(line.Length, 100, line);
            }
        }

        [Test]
        public void FormatterSortsTrainsByIdAndKeepsTimetableOrder()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Def.Trains.Reverse();
            var text = LevelWriter.ToJson(doc);
            var back = ReadOk(text);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, back.Def.Trains.Select(t => t.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 0 }, back.Def.Timetable.Select(e => e.Color).ToArray());
        }

        [Test]
        public void ReadingThenWritingKeepsEverything()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Tags.Add("tutorial");
            doc.Note = "note.level3";
            doc.Gen = new GenDoc { SpecId = "spec-3", SpecHash = SampleLevelHash, Seed = 12345, Generator = "levellab", Version = "0.1" };
            doc.Metrics.MinSolvableCap = 5;
            doc.Extensions["x-comment"] = "kept";
            var text = LevelWriter.ToJson(doc);
            var back = ReadOk(text);
            Assert.AreEqual(text, LevelWriter.ToJson(back));
            Assert.AreEqual("kept", (string)back.Extensions["x-comment"]);
            Assert.AreEqual(12345L, back.Gen.Seed);
            Assert.AreEqual(265, back.Metrics.Rates["randomWinRate"].Wins);
        }

        [Test]
        public void StagedLevelsRoundTripWithoutLaterBlocks()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Stage = LevelStage.Layout;
            doc.SolutionTaps = null;
            doc.SolutionFor = null;
            doc.Metrics = null;
            doc.Def.Cap = 0;
            doc.Def.Timetable.Clear();
            foreach (var t in doc.Def.Trains)
            {
                t.Color = -1;
            }

            var text = LevelWriter.ToJson(doc);
            Assert.IsFalse(text.Contains("timetable") || text.Contains("solution") || text.Contains("metrics") || text.Contains("color"));
            var back = ReadOk(text);
            Assert.AreEqual(LevelStage.Layout, back.Stage);
            Assert.IsEmpty(LevelFileChecks.Check(back), "a layout-stage level needs no later blocks");
        }

        // ---- reader strictness (V1, V12) ----

        [Test]
        public void ReaderRejectsAnUnknownField()
        {
            var json = Canonical().Replace("\"origin\"", "\"surprise\": 1,\n  \"origin\"");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V12" && i.Path == "surprise"));
        }

        [Test]
        public void ReaderAcceptsAndKeepsRootFieldsStartingWithX()
        {
            var json = Canonical().Replace("\"origin\"", "\"x-note\": \"hi\",\n  \"origin\"");
            var doc = ReadOk(json);
            Assert.AreEqual("hi", (string)doc.Extensions["x-note"]);
        }

        [Test]
        public void ReaderRejectsAFloatWhereAnIntegerBelongs()
        {
            var json = Canonical().Replace("\"w\": 5", "\"w\": 5.0");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V1" && i.Path == "grid.w"));
        }

        [Test]
        public void ReaderRejectsADuplicateKey()
        {
            var json = Canonical().Replace("\"stage\": \"ready\"", "\"stage\": \"ready\",\n  \"stage\": \"layout\"");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V0"));
        }

        [Test]
        public void ReaderRejectsABrokenFile()
        {
            Assert.IsTrue(ReadIssues("{ not json").Any(i => i.Code == "V0"));
            Assert.IsTrue(ReadIssues("[1, 2]").Any(i => i.Code == "V1"));
            Assert.IsTrue(ReadIssues(Canonical() + "{}").Any(i => i.Code == "V0"));
        }

        [Test]
        public void ReaderRejectsAnUnsupportedSchema()
        {
            var json = Canonical().Replace("\"schema\": 2", "\"schema\": 3");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V12" && i.Path == "schema"));
        }

        [Test]
        public void ReaderRejectsBlockersUntilTheirMilestone()
        {
            var json = Canonical().Replace("\"trains\"", "\"blockers\": [{ \"type\": \"crate\", \"cell\": [2, 1] }],\n  \"trains\"");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V12" && i.Path == "blockers"));
        }

        [Test]
        public void ReaderRejectsABadStageOrOriginOrMissingField()
        {
            Assert.IsTrue(ReadIssues(Canonical().Replace("\"ready\"", "\"almost\"")).Any(i => i.Path == "stage"));
            Assert.IsTrue(ReadIssues(Canonical().Replace("\"hand\"", "\"magic\"")).Any(i => i.Path == "origin"));
            Assert.IsTrue(ReadIssues(Canonical().Replace("\"name\": \"Test yard\",\n  ", "")).Any(i => i.Path == "name"));
        }

        [Test]
        public void ReaderSortsTrainsById()
        {
            var doc = ReadOk(Canonical());
            doc.Def.Trains.Reverse();
            var text = LevelWriter.ToJson(doc);
            Assert.AreEqual(0, ReadOk(text).Def.Trains[0].Id);
        }

        [Test]
        public void ReaderReportsAnImpossibleRate()
        {
            var json = Canonical().Replace("\"wins\": 265", "\"wins\": 401");
            Assert.IsTrue(ReadIssues(json).Any(i => i.Code == "V1" && i.Path.EndsWith("wins")));
        }

        // ---- file checks (V9 sanity, V10, V11, V13) ----

        [Test]
        public void ACleanLevelHasNoIssues()
        {
            var text = Canonical();
            Assert.IsEmpty(LevelFileChecks.Check(ReadOk(text), "lvl-9003.json", text));
        }

        [Test]
        public void V10_StaleSolutionAndMetricsAreReported()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Def.Cap = 6;   // playable data changed, hashes did not
            var issues = LevelFileChecks.Check(doc);
            Assert.IsTrue(issues.Any(i => i.Code == "V10" && i.Path == "solution.for"), TestLevels.Codes(issues));
            Assert.IsTrue(issues.Any(i => i.Code == "V10" && i.Path == "metrics.for"), TestLevels.Codes(issues));
        }

        [Test]
        public void V10_AMalformedHashIsReported()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.SolutionFor = "sha256:nope";
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V10" && i.Path == "solution.for"));
        }

        [Test]
        public void V11_ANonCanonicalFileIsReported()
        {
            var text = Canonical().Replace("\"w\": 5", "\"w\":5");
            var issues = LevelFileChecks.Check(ReadOk(text), "lvl-9003.json", text);
            Assert.IsTrue(issues.Any(i => i.Code == "V11"), TestLevels.Codes(issues));
        }

        [Test]
        public void V11_LineEndingStyleIsNotCompared()
        {
            var text = Canonical().Replace("\n", "\r\n");
            Assert.IsEmpty(LevelFileChecks.Check(ReadOk(text), "lvl-9003.json", text));
        }

        [Test]
        public void V13_IdFormatAndFileNameAreChecked()
        {
            var doc = TestLevels.SampleLevelDoc();
            Assert.IsTrue(LevelFileChecks.Check(doc, "lvl-0004.json").Any(i => i.Code == "V13"));
            doc.Id = "level3";
            doc.Def.Id = "level3";
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V13"));
        }

        [Test]
        public void V9Sanity_TheSolutionMustTapEveryTrainOnce()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.SolutionTaps = new List<int> { 1, 4, 0, 2 };
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V9"), "a missing train");
            doc.SolutionTaps = new List<int> { 1, 4, 0, 2, 2 };
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V9"), "a repeated train");
            doc.SolutionTaps = new List<int> { 1, 4, 0, 2, 9 };
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V9"), "an unknown train");
        }

        [Test]
        public void StageNeedsItsBlocks()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.SolutionTaps = null;
            doc.SolutionFor = null;
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V0" && i.Path == "solution"));
            doc = TestLevels.SampleLevelDoc();
            doc.Metrics = null;
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V0" && i.Path == "metrics"));
        }

        [Test]
        public void SemanticRulesRunThroughTheFileCheck()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Def.Cap = 2;
            Assert.IsTrue(LevelFileChecks.Check(doc).Any(i => i.Code == "V8"));
        }

        // ---- playlist ----

        [Test]
        public void PlaylistRoundTripsAndIsChecked()
        {
            var p = new Playlist();
            p.Levels.Add(new PlaylistEntry { Id = "lvl-0001", Section = "core" });
            p.Levels.Add(new PlaylistEntry { Id = "lvl-0002", Section = "core", Boss = true, Introduces = "crate" });
            var text = LevelWriter.PlaylistToJson(p);
            var issues = new List<ValidationIssue>();
            var back = LevelReader.ReadPlaylist(text, issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.AreEqual(text, LevelWriter.PlaylistToJson(back));
            Assert.IsTrue(back.Levels[1].Boss);
            Assert.IsFalse(back.Levels[0].Boss);

            Assert.IsEmpty(LevelFileChecks.CheckPlaylist(back, new[] { "lvl-0001", "lvl-0002" }));
            Assert.IsTrue(LevelFileChecks.CheckPlaylist(back, new[] { "lvl-0001" }).Any(i => i.Code == "V13"), "an entry without a file");
            Assert.IsTrue(LevelFileChecks.CheckPlaylist(back, new[] { "lvl-0001", "lvl-0002", "lvl-0009" }).Any(i => i.Code == "V13"), "a file without an entry");
            back.Levels.Add(new PlaylistEntry { Id = "lvl-0001" });
            Assert.IsTrue(LevelFileChecks.CheckPlaylist(back, new[] { "lvl-0001", "lvl-0002" }).Any(i => i.Code == "V13"), "a duplicate");
        }
    }
}

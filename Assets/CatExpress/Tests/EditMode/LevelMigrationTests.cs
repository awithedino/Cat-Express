using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// v1 to v2 (docs/LEVEL_DATA_DESIGN.md section 11). The v1 file is the prototype's data as extracted in milestone M0.
    /// </summary>
    public class LevelMigrationTests
    {
        private static string ReadV1() => File.ReadAllText(TestLevels.V1Path);

        private static List<LevelDocument> Convert(out List<ValidationIssue> issues)
        {
            issues = new List<ValidationIssue>();
            return LevelMigrations.FromV1File(ReadV1(), issues);
        }

        /// <summary>Expands a v2 document back to the v1 shape, to prove nothing was lost.</summary>
        private static JObject ToV1(LevelDocument d)
        {
            var trains = new JArray();
            foreach (var t in d.Def.Trains.OrderBy(x => x.Id))
            {
                var cells = new JArray();
                foreach (var c in t.Cells)
                {
                    cells.Add(new JArray(c.X, c.Y));
                }

                trains.Add(new JObject
                {
                    { "cells", cells },
                    { "dir", new JArray(t.Direction.Dx, t.Direction.Dy) },
                    { "color", t.Color },
                });
            }

            var rate = d.Metrics.Rates["randomWinRate"];
            return new JObject
            {
                { "name", d.Name },
                { "w", d.Def.W },
                { "h", d.Def.H },
                { "trains", trains },
                { "queue", new JArray(d.Def.Timetable.Select(e => e.Color)) },
                { "cap", d.Def.Cap },
                { "rate", (double)rate.Wins / rate.Games },
                { "rounds", d.Metrics.EscapeRounds },
                { "solution", new JArray(d.SolutionTaps) },
            };
        }

        [Test]
        public void TheEightPrototypeLevelsConvertWithoutIssues()
        {
            var docs = Convert(out var issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.AreEqual(8, docs.Count);
            CollectionAssert.AreEqual(
                Enumerable.Range(1, 8).Select(n => "lvl-" + n.ToString("D4")).ToArray(),
                docs.Select(d => d.Id).ToArray());
        }

        [Test]
        public void EveryConvertedLevelPassesAllChecks()
        {
            foreach (var d in Convert(out _))
            {
                var issues = LevelFileChecks.Check(d);
                Assert.IsEmpty(issues, d.Id + ": " + TestLevels.Codes(issues));
            }
        }

        [Test]
        public void ConversionIsLossless()
        {
            var original = (JArray)JObject.Parse(ReadV1())["levels"];
            var docs = Convert(out _);
            for (var i = 0; i < docs.Count; i++)
            {
                var expanded = ToV1(docs[i]);
                Assert.IsTrue(JToken.DeepEquals(original[i], expanded), docs[i].Id + " changed.\nv1:       " + original[i] + "\nexpanded: " + expanded);
            }
        }

        [Test]
        public void ConvertedLevelsCarryProvenance()
        {
            var d = Convert(out _)[3];
            Assert.AreEqual("prototype", d.Origin);
            Assert.AreEqual(LevelStage.Ready, d.Stage);
            var rate = d.Metrics.Rates["randomWinRate"];
            Assert.AreEqual("instant", rate.Model);
            Assert.AreEqual(400, rate.Games);
            Assert.IsTrue(rate.Inferred);
            Assert.AreEqual(LevelHash.Compute(d.Def), d.SolutionFor);
            Assert.AreEqual(LevelHash.Compute(d.Def), d.Metrics.For);
        }

        [Test]
        public void ADirThatDisagreesWithTheCellsIsReported()
        {
            var v1 = JObject.Parse(ReadV1());
            ((JArray)v1["levels"][0]["trains"][0]["dir"])[0] = -1;   // the engine really faces +x
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V3"), TestLevels.Codes(issues));
        }

        [Test]
        public void ARateThatIsNotAWholeNumberOfWinsIsReported()
        {
            var v1 = JObject.Parse(ReadV1());
            v1["levels"][2]["rate"] = 0.66251;
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V1" && i.Path.EndsWith("rate")), TestLevels.Codes(issues));
        }

        [Test]
        public void AnUnknownV1FieldIsReported()
        {
            var v1 = JObject.Parse(ReadV1());
            v1["levels"][0]["extra"] = 1;
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V12"), TestLevels.Codes(issues));
        }
    }
}

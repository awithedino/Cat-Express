using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// v1 to v2 migration with a synthetic input document.
    /// </summary>
    public class LevelMigrationTests
    {
        private const string V1Json = @"{ ""levels"": [{
            ""name"": ""Migration example"", ""w"": 4, ""h"": 4, ""cap"": 3,
            ""trains"": [{ ""cells"": [[3,0],[2,0],[1,0],[0,0]], ""dir"": [1,0], ""color"": 0 }],
            ""queue"": [0], ""rate"": 0.5, ""rounds"": 1, ""solution"": [0]
        }] }";

        private static List<LevelDocument> Convert(out List<ValidationIssue> issues)
        {
            issues = new List<ValidationIssue>();
            return LevelMigrations.FromV1File(V1Json, issues);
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
        public void TheSampleLevelConvertsWithoutIssues()
        {
            var docs = Convert(out var issues);
            Assert.IsEmpty(issues, TestLevels.Codes(issues));
            Assert.AreEqual("lvl-0001", docs.Single().Id);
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
            var original = (JArray)JObject.Parse(V1Json)["levels"];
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
            var d = Convert(out _).Single();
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
            var v1 = JObject.Parse(V1Json);
            ((JArray)v1["levels"][0]["trains"][0]["dir"])[0] = -1;   // the engine really faces +x
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V3"), TestLevels.Codes(issues));
        }

        [Test]
        public void ARateThatIsNotAWholeNumberOfWinsIsReported()
        {
            var v1 = JObject.Parse(V1Json);
            v1["levels"][0]["rate"] = 0.66251;
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V1" && i.Path.EndsWith("rate")), TestLevels.Codes(issues));
        }

        [Test]
        public void AnUnknownV1FieldIsReported()
        {
            var v1 = JObject.Parse(V1Json);
            v1["levels"][0]["extra"] = 1;
            var issues = new List<ValidationIssue>();
            LevelMigrations.FromV1File(v1.ToString(), issues);
            Assert.IsTrue(issues.Any(i => i.Code == "V12"), TestLevels.Codes(issues));
        }
    }
}

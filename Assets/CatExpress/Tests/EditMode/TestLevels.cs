using System.Collections.Generic;
using System.IO;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>Shared fixtures for the level tests.</summary>
    internal static class TestLevels
    {
        public static string LevelsDir => Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels");

        public static IEnumerable<LevelDocument> ProductionLevels()
        {
            var issues = new List<ValidationIssue>();
            var documents = LevelFolder.CheckAll(LevelsDir, issues, out var playlist);
            NUnit.Framework.Assert.IsEmpty(issues, Codes(issues));
            foreach (var entry in playlist.Levels)
                yield return documents[entry.Id];
        }

        /// <summary>Synthetic level with two-cell engines and four station requests.</summary>
        public static LevelDef SampleLevel()
        {
            var d = new LevelDef { Id = "lvl-9003", W = 5, H = 6, Cap = 5, EngineCells = 2 };
            d.Trains.Add(Train(0, 2, 1, 1, 0, 1, 0, 2, 0, 3, 0, 4));
            d.Trains.Add(Train(1, 0, 1, 0, 2, 0, 2, 1, 3, 1));
            d.Trains.Add(Train(2, 1, 1, 2, 1, 3, 2, 3, 3, 3, 4, 3));
            d.Trains.Add(Train(3, 0, 2, 4, 3, 4, 4, 4));
            d.Trains.Add(Train(4, 1, 0, 5, 1, 5, 2, 5, 3, 5, 4, 5));
            foreach (var c in new[] { 1, 2, 1, 0 })
            {
                d.Timetable.Add(new TimetableEntry { Color = c });
            }

            return d;
        }

        /// <summary>Synthetic level as a finished ("ready") document with a valid solution and metrics.</summary>
        public static LevelDocument SampleLevelDoc()
        {
            var def = SampleLevel();
            var hash = LevelHash.Compute(def);
            var doc = new LevelDocument
            {
                Id = def.Id,
                Name = "Test yard",
                Origin = "hand",
                Stage = LevelStage.Ready,
                Def = def,
                SolutionTaps = new List<int> { 1, 4, 0, 2, 3 },
                SolutionFor = hash,
                Metrics = new MetricsDoc { For = hash, SimVersion = "test-instant", EscapeRounds = 3 },
            };
            doc.Metrics.Rates["randomWinRate"] = new RateDoc
            {
                Model = "instant",
                Bot = "test-bot",
                Wins = 265,
                Games = 400,
                Inferred = true,
            };
            return doc;
        }

        /// <summary>A train from its id, colour and a flat list x0,y0,x1,y1,... (engine first).</summary>
        public static TrainDef Train(int id, int color, params int[] xy)
        {
            var t = new TrainDef { Id = id, Color = color };
            for (var i = 0; i < xy.Length; i += 2)
            {
                t.Cells.Add(new Cell(xy[i], xy[i + 1]));
            }

            return t;
        }

        public static string Codes(IEnumerable<ValidationIssue> issues) => string.Join(", ", System.Linq.Enumerable.Select(issues, i => i.ToString()));
    }
}

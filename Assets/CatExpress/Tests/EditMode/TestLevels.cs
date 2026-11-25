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

        public static string PrototypeDir => Path.Combine(LevelsDir, "Regression");

        public static string V1Path => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "reference", "levels-v1.json"));

        /// <summary>Prototype level 3, "Two platforms", built by hand (the numbers come from the prototype's LEVELS array).</summary>
        public static LevelDef Level3()
        {
            var d = new LevelDef { Id = "lvl-0003", W = 4, H = 5, Cap = 5 };
            d.Trains.Add(Train(0, 2, 1, 1, 0, 1, 0, 2, 0, 3));
            d.Trains.Add(Train(1, 0, 1, 0, 2, 0, 2, 1));
            d.Trains.Add(Train(2, 1, 1, 2, 1, 3, 2, 3, 3, 3));
            d.Trains.Add(Train(3, 0, 2, 4, 3, 4));
            d.Trains.Add(Train(4, 1, 3, 0, 3, 1, 3, 2, 2, 2));
            foreach (var c in new[] { 1, 2, 1, 0 })
            {
                d.Timetable.Add(new TimetableEntry { Color = c });
            }

            return d;
        }

        /// <summary>Level 3 as a finished ("ready") document with a valid solution and metrics.</summary>
        public static LevelDocument Level3Doc()
        {
            var def = Level3();
            var hash = LevelHash.Compute(def);
            var doc = new LevelDocument
            {
                Id = def.Id,
                Name = "Two platforms",
                Origin = "prototype",
                Stage = LevelStage.Ready,
                Def = def,
                SolutionTaps = new List<int> { 1, 4, 0, 2, 3 },
                SolutionFor = hash,
                Metrics = new MetricsDoc { For = hash, SimVersion = "proto-instant-1", EscapeRounds = 3 },
            };
            doc.Metrics.Rates["randomWinRate"] = new RateDoc
            {
                Model = "instant",
                Bot = "prototype-offline",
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

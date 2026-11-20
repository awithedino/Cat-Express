using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>
    /// Converts the v1 level data (the prototype's shape, as extracted in milestone M0) to v2
    /// (docs/LEVEL_DATA_DESIGN.md section 11).
    /// </summary>
    public static class LevelMigrations
    {
        /// <summary>The prototype's offline tool measured every rate over this many games (inferred from the values).</summary>
        public const int PrototypeGames = 400;

        public const string PrototypeSimVersion = "proto-instant-1";
        public const string PrototypeBot = "prototype-offline";

        /// <summary>Converts a whole v1 file (<c>{ "levels": [ ... ] }</c>). Level numbers follow the order in the file.</summary>
        public static List<LevelDocument> FromV1File(string json, List<ValidationIssue> issues)
        {
            var docs = new List<LevelDocument>();
            JToken root;
            try
            {
                root = LevelReader.Parse(json);
            }
            catch (JsonException e)
            {
                issues.Add(new ValidationIssue("V0", "(v1 file)", "invalid JSON: " + e.Message));
                return docs;
            }

            if (!(root is JObject o) || !(o["levels"] is JArray levels))
            {
                issues.Add(new ValidationIssue("V1", "(v1 file)", "expected an object with a \"levels\" array"));
                return docs;
            }

            for (var i = 0; i < levels.Count; i++)
            {
                var doc = FromV1(levels[i], i + 1, issues);
                if (doc != null)
                {
                    docs.Add(doc);
                }
            }

            return docs;
        }

        /// <summary>Converts one v1 level. Reports a problem for anything v1 holds that v2 cannot carry unchanged.</summary>
        public static LevelDocument FromV1(JToken token, int number, List<ValidationIssue> issues)
        {
            var path = "levels[" + (number - 1) + "]";
            var o = JsonObj.From(token, path, issues);
            if (o == null)
            {
                return null;
            }

            var d = new LevelDocument
            {
                Id = "lvl-" + number.ToString("D4"),
                Name = o.Str("name", true) ?? "",
                Origin = "prototype",
                Stage = LevelStage.Ready,
            };
            d.Def.Id = d.Id;
            d.Def.W = o.Int("w", true) ?? 0;
            d.Def.H = o.Int("h", true) ?? 0;
            d.Def.Cap = o.Int("cap", true) ?? 0;

            var trains = o.Arr("trains", true);
            if (trains != null)
            {
                for (var i = 0; i < trains.Count; i++)
                {
                    var t = JsonObj.From(trains[i], o.Sub("trains[" + i + "]"), issues);
                    if (t == null)
                    {
                        continue;
                    }

                    // v1 identified trains by position, so the position becomes the id.
                    var train = new TrainDef { Id = i, Color = t.Int("color", true) ?? -1 };
                    var cells = t.Arr("cells", true);
                    if (cells != null)
                    {
                        foreach (var c in cells)
                        {
                            if (c is JArray a && a.Count == 2 && a[0].Type == JTokenType.Integer && a[1].Type == JTokenType.Integer)
                            {
                                train.Cells.Add(new Cell((int)(long)a[0], (int)(long)a[1]));
                            }
                            else
                            {
                                issues.Add(new ValidationIssue("V1", t.Sub("cells"), "a cell is an array of two integers"));
                            }
                        }
                    }

                    var dir = t.Arr("dir", true);
                    if (dir != null && train.Cells.Count >= 2)
                    {
                        var want = train.Direction;
                        if (dir.Count != 2 || (long)dir[0] != want.Dx || (long)dir[1] != want.Dy)
                        {
                            issues.Add(new ValidationIssue("V3", t.Sub("dir"),
                                "v1 dir does not equal the engine cell minus the first carriage cell, so it cannot be dropped"));
                        }
                    }

                    t.Finish();
                    d.Def.Trains.Add(train);
                }
            }

            var queue = o.Arr("queue", true);
            if (queue != null)
            {
                foreach (var q in queue)
                {
                    d.Def.Timetable.Add(new TimetableEntry { Color = (int)(long)q });
                }
            }

            var solution = o.Arr("solution", true);
            if (solution != null)
            {
                d.SolutionTaps = new List<int>();
                foreach (var s in solution)
                {
                    d.SolutionTaps.Add((int)(long)s);
                }
            }

            var hash = LevelHash.Compute(d.Def);
            d.SolutionFor = hash;
            var metrics = new MetricsDoc { For = hash, SimVersion = PrototypeSimVersion };
            var rounds = o.Int("rounds");
            if (rounds.HasValue)
            {
                metrics.EscapeRounds = rounds;
            }

            var rateToken = o.TakeRaw("rate");
            if (rateToken != null && (rateToken.Type == JTokenType.Float || rateToken.Type == JTokenType.Integer))
            {
                var rate = (double)rateToken;
                var wins = (int)Math.Round(rate * PrototypeGames);
                if (Math.Abs((double)wins / PrototypeGames - rate) > 1e-12)
                {
                    issues.Add(new ValidationIssue("V1", o.Sub("rate"), "rate " + rate + " is not a whole number of wins out of " + PrototypeGames));
                }

                metrics.Rates["randomWinRate"] = new RateDoc
                {
                    Model = "instant",
                    Bot = PrototypeBot,
                    Wins = wins,
                    Games = PrototypeGames,
                    Inferred = true,
                };
            }
            else if (rateToken != null)
            {
                issues.Add(new ValidationIssue("V1", o.Sub("rate"), "expected a number"));
            }

            d.Metrics = metrics;
            o.Finish();
            return d;
        }

        /// <summary>The playlist for converted prototype levels: the file order, all in the "core" section.</summary>
        public static Playlist PlaylistFor(IEnumerable<LevelDocument> docs)
        {
            var p = new Playlist();
            foreach (var d in docs)
            {
                p.Levels.Add(new PlaylistEntry { Id = d.Id, Section = "core" });
            }

            return p;
        }
    }
}

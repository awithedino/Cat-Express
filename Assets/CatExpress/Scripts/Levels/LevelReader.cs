using System;
using System.Collections.Generic;
using System.IO;
using CatExpress.Core.LevelData;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>
    /// Reads level and playlist files. It parses with <see cref="JToken"/> and builds the model in explicit code, so it
    /// uses no reflection and survives IL2CPP code stripping (docs/LEVEL_DATA_DESIGN.md section 9.1).
    /// Reading is strict: an unknown field, a float where an integer belongs, or a duplicate key is an error.
    /// </summary>
    public static class LevelReader
    {
        /// <summary>Parses JSON text. Throws <see cref="JsonReaderException"/> on malformed input.</summary>
        internal static JToken Parse(string json)
        {
            using (var sr = new StringReader(json))
            using (var jr = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
            {
                var token = JToken.ReadFrom(jr, new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                    CommentHandling = CommentHandling.Ignore,
                });
                while (jr.Read())
                {
                    if (jr.TokenType != JsonToken.Comment)
                    {
                        throw new JsonReaderException("unexpected content after the JSON value");
                    }
                }

                return token;
            }
        }

        /// <summary>Reads one level file. Returns null when the file cannot be read at all; issues explain why.</summary>
        public static LevelDocument Read(string json, List<ValidationIssue> issues)
        {
            JToken root;
            try
            {
                root = Parse(json);
            }
            catch (JsonException e)
            {
                issues.Add(new ValidationIssue("V0", "(file)", "invalid JSON: " + e.Message));
                return null;
            }

            var o = JsonObj.From(root, "", issues);
            if (o == null)
            {
                return null;
            }

            var schema = o.Int("schema", true);
            if (schema != LevelDocument.CurrentSchema)
            {
                if (schema.HasValue)
                {
                    o.Error("V12", "schema", "unsupported schema " + schema + " (this reader reads " + LevelDocument.CurrentSchema + ")");
                }

                return null;
            }

            var d = new LevelDocument();
            d.Id = o.Str("id", true) ?? "";
            d.Def.Id = d.Id;
            d.Name = o.Str("name", true) ?? "";
            d.Note = o.Str("note");
            ReadTags(o, d);
            ReadOriginAndStage(o, d);
            ReadGrid(o, d);
            ReadRules(o, d);
            ReadTrains(o, d);
            ReadBlockers(o);
            ReadTimetable(o, d);
            ReadSolution(o, d);
            ReadGen(o, d);
            ReadMetrics(o, d);
            o.Finish(d.Extensions);
            return d;
        }

        private static void ReadTags(JsonObj o, LevelDocument d)
        {
            var tags = o.Arr("tags");
            if (tags == null)
            {
                return;
            }

            for (var i = 0; i < tags.Count; i++)
            {
                if (tags[i].Type == JTokenType.String)
                {
                    d.Tags.Add((string)tags[i]);
                }
                else
                {
                    o.Error("V1", "tags[" + i + "]", "expected a string");
                }
            }
        }

        private static void ReadOriginAndStage(JsonObj o, LevelDocument d)
        {
            var origin = o.Str("origin", true);
            if (origin != null)
            {
                if (Array.IndexOf(LevelNames.Origins, origin) < 0)
                {
                    o.Error("V1", "origin", "must be one of " + string.Join(", ", LevelNames.Origins) + ", was \"" + origin + "\"");
                }
                else
                {
                    d.Origin = origin;
                }
            }

            var stage = o.Str("stage", true);
            if (stage != null)
            {
                if (LevelNames.TryStage(stage, out var s))
                {
                    d.Stage = s;
                }
                else
                {
                    o.Error("V1", "stage", "must be one of " + string.Join(", ", LevelNames.Stages) + ", was \"" + stage + "\"");
                }
            }
        }

        private static void ReadGrid(JsonObj o, LevelDocument d)
        {
            var g = o.Child("grid", true);
            if (g == null)
            {
                return;
            }

            d.Def.W = g.Int("w", true) ?? 0;
            d.Def.H = g.Int("h", true) ?? 0;
            g.Finish();
        }

        private static void ReadRules(JsonObj o, LevelDocument d)
        {
            var r = o.Child("rules");
            if (r == null)
            {
                return;
            }

            d.Def.Cap = r.Int("cap") ?? 0;
            d.Def.Stations = r.Int("stations") ?? LevelDef.DefaultStations;
            d.Def.EngineCells = r.Int("engineCells") ?? LevelDef.DefaultEngineCells;
            r.Finish();
        }

        private static void ReadTrains(JsonObj o, LevelDocument d)
        {
            var arr = o.Arr("trains", true);
            if (arr == null)
            {
                return;
            }

            for (var i = 0; i < arr.Count; i++)
            {
                var t = JsonObj.From(arr[i], o.Sub("trains[" + i + "]"), o.Issues);
                if (t == null)
                {
                    continue;
                }

                var train = new TrainDef
                {
                    Id = t.Int("id", true) ?? -1,
                    Color = t.Int("color") ?? -1,
                    LockedBy = t.Int("lockedBy") ?? TrainDef.NoKey,
                };
                var cells = t.Arr("cells", true);
                if (cells != null)
                {
                    for (var j = 0; j < cells.Count; j++)
                    {
                        var c = ReadCell(cells[j], t.Sub("cells[" + j + "]"), o.Issues);
                        if (c.HasValue)
                        {
                            train.Cells.Add(c.Value);
                        }
                    }
                }

                t.Finish();
                d.Def.Trains.Add(train);
            }

            d.Def.Trains.Sort((a, b) => a.Id.CompareTo(b.Id));
        }

        private static Cell? ReadCell(JToken token, string path, List<ValidationIssue> issues)
        {
            if (token is JArray a && a.Count == 2 && a[0].Type == JTokenType.Integer && a[1].Type == JTokenType.Integer)
            {
                return new Cell((int)(long)a[0], (int)(long)a[1]);
            }

            issues.Add(new ValidationIssue("V1", path, "a cell is an array of two integers: [x, y]"));
            return null;
        }

        private static void ReadBlockers(JsonObj o)
        {
            var arr = o.Arr("blockers");
            if (arr != null && arr.Count > 0)
            {
                o.Error("V12", "blockers", "blocker types are not supported yet; they arrive with their milestone (plan M6)");
            }
        }

        private static void ReadTimetable(JsonObj o, LevelDocument d)
        {
            var arr = o.Arr("timetable");
            if (arr == null)
            {
                return;
            }

            for (var i = 0; i < arr.Count; i++)
            {
                var e = JsonObj.From(arr[i], o.Sub("timetable[" + i + "]"), o.Issues);
                if (e == null)
                {
                    continue;
                }

                d.Def.Timetable.Add(new TimetableEntry
                {
                    Color = e.Int("color", true) ?? -1,
                    Count = e.Int("count") ?? LevelDef.DefaultCount,
                });
                e.Finish();
            }
        }

        private static void ReadSolution(JsonObj o, LevelDocument d)
        {
            var s = o.Child("solution");
            if (s == null)
            {
                return;
            }

            var taps = s.Arr("taps", true);
            if (taps != null)
            {
                d.SolutionTaps = new List<int>();
                for (var i = 0; i < taps.Count; i++)
                {
                    if (taps[i].Type == JTokenType.Integer)
                    {
                        d.SolutionTaps.Add((int)(long)taps[i]);
                    }
                    else
                    {
                        s.Error("V1", "taps[" + i + "]", "expected an integer train id");
                    }
                }
            }

            d.SolutionFor = s.Str("for", true);
            s.Finish();
        }

        private static void ReadGen(JsonObj o, LevelDocument d)
        {
            var g = o.Child("gen");
            if (g == null)
            {
                return;
            }

            d.Gen = new GenDoc
            {
                SpecId = g.Str("specId"),
                SpecHash = g.Str("specHash"),
                Seed = g.Long("seed"),
                Generator = g.Str("generator"),
                Version = g.Str("version"),
            };
            g.Finish();
        }

        private static void ReadMetrics(JsonObj o, LevelDocument d)
        {
            var m = o.Child("metrics");
            if (m == null)
            {
                return;
            }

            var doc = new MetricsDoc
            {
                For = m.Str("for", true),
                SimVersion = m.Str("simVersion"),
                EscapeRounds = m.Int("escapeRounds"),
                MinSolvableCap = m.Int("minSolvableCap"),
            };
            foreach (var key in m.UnusedKeys())
            {
                if (!key.EndsWith("WinRate", StringComparison.Ordinal))
                {
                    continue;
                }

                var r = m.Child(key);
                if (r == null)
                {
                    continue;
                }

                var rate = new RateDoc
                {
                    Model = r.Str("model", true),
                    Bot = r.Str("bot", true),
                    BotVersion = r.Str("botVersion"),
                    Seed = r.Long("seed"),
                    Wins = r.Int("wins", true) ?? 0,
                    Games = r.Int("games", true) ?? 0,
                    Inferred = r.Bool("inferred") ?? false,
                };
                if (rate.Model != null && Array.IndexOf(LevelNames.RateModels, rate.Model) < 0)
                {
                    r.Error("V1", "model", "must be \"instant\" or \"realtime\", was \"" + rate.Model + "\"");
                }

                if (rate.Games < 1 || rate.Wins < 0 || rate.Wins > rate.Games)
                {
                    r.Error("V1", "wins", "needs 0 <= wins <= games and games >= 1, was " + rate.Wins + " of " + rate.Games);
                }

                r.Finish();
                doc.Rates[key] = rate;
            }

            m.Finish();
            d.Metrics = doc;
        }

        /// <summary>Reads the playlist file.</summary>
        public static Playlist ReadPlaylist(string json, List<ValidationIssue> issues)
        {
            JToken root;
            try
            {
                root = Parse(json);
            }
            catch (JsonException e)
            {
                issues.Add(new ValidationIssue("V0", "(file)", "invalid JSON: " + e.Message));
                return null;
            }

            var o = JsonObj.From(root, "", issues);
            if (o == null)
            {
                return null;
            }

            var schema = o.Int("schema", true);
            if (schema != Playlist.CurrentSchema)
            {
                if (schema.HasValue)
                {
                    o.Error("V12", "schema", "unsupported schema " + schema + " (this reader reads " + Playlist.CurrentSchema + ")");
                }

                return null;
            }

            var list = new Playlist();
            var arr = o.Arr("levels", true);
            if (arr != null)
            {
                for (var i = 0; i < arr.Count; i++)
                {
                    var e = JsonObj.From(arr[i], "levels[" + i + "]", issues);
                    if (e == null)
                    {
                        continue;
                    }

                    list.Levels.Add(new PlaylistEntry
                    {
                        Id = e.Str("id", true) ?? "",
                        Section = e.Str("section"),
                        Boss = e.Bool("boss") ?? false,
                        Hard = e.Bool("hard") ?? false,
                        Introduces = e.Str("introduces"),
                        Note = e.Str("note"),
                    });
                    e.Finish();
                }
            }

            o.Finish();
            return list;
        }
    }
}

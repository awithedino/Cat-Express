using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CatExpress.Core.LevelData;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>
    /// The formatter: writes the one canonical layout of a level or playlist file (docs/LEVEL_DATA_DESIGN.md section 3,
    /// principle 7). Fixed key order, defaults omitted, trains sorted by id, timetable order kept, 2-space indent, LF line
    /// endings, a trailing newline, and any value that fits in 100 columns on one line. Tools in any language write
    /// valid JSON and run this before committing.
    /// </summary>
    public static class LevelWriter
    {
        public static string ToJson(LevelDocument d) => CanonPrinter.Print(ToToken(d));

        public static string PlaylistToJson(Playlist p) => CanonPrinter.Print(PlaylistToken(p));

        internal static JObject ToToken(LevelDocument d)
        {
            var o = new JObject
            {
                { "schema", LevelDocument.CurrentSchema },
                { "id", d.Id },
                { "name", d.Name },
            };
            if (!string.IsNullOrEmpty(d.Note))
            {
                o["note"] = d.Note;
            }

            if (d.Tags.Count > 0)
            {
                o["tags"] = new JArray(d.Tags);
            }

            o["origin"] = d.Origin;
            o["stage"] = LevelNames.StageName(d.Stage);
            o["grid"] = new JObject { { "w", d.Def.W }, { "h", d.Def.H } };

            var rules = new JObject();
            if (d.Def.Cap != 0)
            {
                rules["cap"] = d.Def.Cap;
            }

            if (d.Def.Stations != LevelDef.DefaultStations)
            {
                rules["stations"] = d.Def.Stations;
            }

            if (d.Def.EngineCells != LevelDef.DefaultEngineCells)
            {
                rules["engineCells"] = d.Def.EngineCells;
            }

            if (rules.Count > 0)
            {
                o["rules"] = rules;
            }

            var trains = new JArray();
            foreach (var t in d.Def.Trains.OrderBy(x => x.Id))
            {
                var tj = new JObject { { "id", t.Id } };
                if (t.Color >= 0)
                {
                    tj["color"] = t.Color;
                }

                if (t.LockedBy != TrainDef.NoKey)
                {
                    tj["lockedBy"] = t.LockedBy;
                }

                var cells = new JArray();
                foreach (var c in t.Cells)
                {
                    cells.Add(new JArray(c.X, c.Y));
                }

                tj["cells"] = cells;
                trains.Add(tj);
            }

            o["trains"] = trains;

            if (d.Def.Timetable.Count > 0)
            {
                var tt = new JArray();
                foreach (var e in d.Def.Timetable)
                {
                    var ej = new JObject { { "color", e.Color } };
                    if (e.Count != LevelDef.DefaultCount)
                    {
                        ej["count"] = e.Count;
                    }

                    tt.Add(ej);
                }

                o["timetable"] = tt;
            }

            if (d.SolutionTaps != null)
            {
                o["solution"] = new JObject { { "taps", new JArray(d.SolutionTaps) }, { "for", d.SolutionFor } };
            }

            if (d.Gen != null)
            {
                var g = new JObject();
                AddIfSet(g, "specId", d.Gen.SpecId);
                AddIfSet(g, "specHash", d.Gen.SpecHash);
                if (d.Gen.Seed.HasValue)
                {
                    g["seed"] = d.Gen.Seed.Value;
                }

                AddIfSet(g, "generator", d.Gen.Generator);
                AddIfSet(g, "version", d.Gen.Version);
                o["gen"] = g;
            }

            if (d.Metrics != null)
            {
                var m = new JObject { { "for", d.Metrics.For } };
                AddIfSet(m, "simVersion", d.Metrics.SimVersion);
                if (d.Metrics.EscapeRounds.HasValue)
                {
                    m["escapeRounds"] = d.Metrics.EscapeRounds.Value;
                }

                if (d.Metrics.MinSolvableCap.HasValue)
                {
                    m["minSolvableCap"] = d.Metrics.MinSolvableCap.Value;
                }

                foreach (var kv in d.Metrics.Rates)
                {
                    var r = kv.Value;
                    var rj = new JObject { { "model", r.Model }, { "bot", r.Bot } };
                    AddIfSet(rj, "botVersion", r.BotVersion);
                    if (r.Seed.HasValue)
                    {
                        rj["seed"] = r.Seed.Value;
                    }

                    rj["wins"] = r.Wins;
                    rj["games"] = r.Games;
                    if (r.Inferred)
                    {
                        rj["inferred"] = true;
                    }

                    m[kv.Key] = rj;
                }

                o["metrics"] = m;
            }

            foreach (var p in d.Extensions.Properties().OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                o[p.Name] = p.Value.DeepClone();
            }

            return o;
        }

        internal static JObject PlaylistToken(Playlist p)
        {
            var levels = new JArray();
            foreach (var e in p.Levels)
            {
                var ej = new JObject { { "id", e.Id } };
                AddIfSet(ej, "section", e.Section);
                if (e.Boss)
                {
                    ej["boss"] = true;
                }

                if (e.Hard)
                {
                    ej["hard"] = true;
                }

                AddIfSet(ej, "introduces", e.Introduces);
                AddIfSet(ej, "note", e.Note);
                levels.Add(ej);
            }

            return new JObject { { "schema", Playlist.CurrentSchema }, { "levels", levels } };
        }

        private static void AddIfSet(JObject o, string key, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                o[key] = value;
            }
        }
    }

    /// <summary>The pretty-printer behind <see cref="LevelWriter"/>.</summary>
    internal static class CanonPrinter
    {
        private const int Width = 100;

        public static string Print(JObject root)
        {
            var sb = new StringBuilder();
            WriteObjectLines(root, sb, 0);
            sb.Append('\n');
            return sb.ToString();
        }

        private static void WriteValue(JToken t, StringBuilder sb, int indent, int used)
        {
            if (t is JValue v)
            {
                sb.Append(Scalar(v));
                return;
            }

            if (t is JArray a)
            {
                if (a.Count == 0)
                {
                    sb.Append("[]");
                    return;
                }

                // An array of objects always gets one element per line; anything else is inline when it fits.
                if (!a.All(x => x is JObject))
                {
                    var compact = Compact(a);
                    if (used + compact.Length + 1 <= Width)
                    {
                        sb.Append(compact);
                        return;
                    }
                }

                sb.Append("[\n");
                for (var i = 0; i < a.Count; i++)
                {
                    sb.Append(' ', indent + 2);
                    WriteValue(a[i], sb, indent + 2, indent + 2);
                    sb.Append(i < a.Count - 1 ? ",\n" : "\n");
                }

                sb.Append(' ', indent).Append(']');
                return;
            }

            var o = (JObject)t;
            if (o.Count == 0)
            {
                sb.Append("{}");
                return;
            }

            var inline = Compact(o);
            if (used + inline.Length + 1 <= Width)
            {
                sb.Append(inline);
                return;
            }

            WriteObjectLines(o, sb, indent);
        }

        private static void WriteObjectLines(JObject o, StringBuilder sb, int indent)
        {
            sb.Append("{\n");
            var props = o.Properties().ToList();
            for (var i = 0; i < props.Count; i++)
            {
                var key = Quote(props[i].Name) + ": ";
                sb.Append(' ', indent + 2).Append(key);
                WriteValue(props[i].Value, sb, indent + 2, indent + 2 + key.Length);
                sb.Append(i < props.Count - 1 ? ",\n" : "\n");
            }

            sb.Append(' ', indent).Append('}');
        }

        private static string Compact(JToken t)
        {
            if (t is JValue v)
            {
                return Scalar(v);
            }

            if (t is JArray a)
            {
                return "[" + string.Join(", ", a.Select(Compact)) + "]";
            }

            var o = (JObject)t;
            return "{ " + string.Join(", ", o.Properties().Select(p => Quote(p.Name) + ": " + Compact(p.Value))) + " }";
        }

        internal static string Scalar(JValue v)
        {
            switch (v.Type)
            {
                case JTokenType.Integer:
                    return Convert.ToInt64(v.Value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                case JTokenType.String:
                    return JsonConvert.ToString((string)v.Value);
                case JTokenType.Boolean:
                    return (bool)v.Value ? "true" : "false";
                case JTokenType.Null:
                    return "null";
                default:
                    throw new InvalidOperationException(
                        "level files hold integers, strings and booleans only, not " + v.Type + " (docs/LEVEL_DATA_DESIGN.md section 3)");
            }
        }

        private static string Quote(string s) => JsonConvert.ToString(s);
    }
}

using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CatExpress.Core.LevelData;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>
    /// The hash that ties a solution and its measurements to the playable data (docs/LEVEL_DATA_DESIGN.md section 6.3).
    /// It is the SHA-256 of the normalised playable blocks (defaults filled in, trains sorted by id, timetable order kept)
    /// written as compact JSON with sorted keys and no whitespace.
    /// <para>
    /// <b>Stability rule for later schemas.</b> The defaults of schema 2 (<c>count</c>, <c>stations</c>) are filled in. A field
    /// added later (<c>engineCells</c>, <c>cats</c>, <c>lock</c>, <c>kind</c>, blocker types) enters the hash input <b>only when it
    /// differs from its default</b>, so a schema bump never makes a stored solution or metrics hash stale.
    /// </para>
    /// In Python:
    /// <c>hashlib.sha256(json.dumps(playable, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode()).hexdigest()</c>.
    /// </summary>
    public static class LevelHash
    {
        public const string Prefix = "sha256:";

        public static string Compute(LevelDef d)
        {
            var sb = new StringBuilder();
            WriteSorted(Normalised(d), sb);
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(new UTF8Encoding(false).GetBytes(sb.ToString()));
                var hex = new StringBuilder(Prefix, Prefix.Length + 64);
                foreach (var b in bytes)
                {
                    hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
        }

        /// <summary>True when the text looks like "sha256:" followed by 64 lower-case hex digits.</summary>
        public static bool IsWellFormed(string s)
        {
            if (s == null || s.Length != Prefix.Length + 64 || !s.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return false;
            }

            return s.Skip(Prefix.Length).All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));
        }

        /// <summary>The normalised playable blocks as a token. The compact sorted text of this token is what is hashed.</summary>
        internal static JObject Normalised(LevelDef d)
        {
            var trains = new JArray();
            foreach (var t in d.Trains.OrderBy(x => x.Id))
            {
                var cells = new JArray();
                foreach (var c in t.Cells)
                {
                    cells.Add(new JArray(c.X, c.Y));
                }

                var train = new JObject { { "id", t.Id }, { "color", t.Color }, { "cells", cells } };

                // Only when set, so hashes stored before locks existed stay valid (design section 6.3).
                if (t.LockedBy != TrainDef.NoKey)
                {
                    train["lockedBy"] = t.LockedBy;
                }

                trains.Add(train);
            }

            var timetable = new JArray();
            foreach (var e in d.Timetable)
            {
                timetable.Add(new JObject { { "color", e.Color }, { "count", e.Count } });
            }

            var rules = new JObject { { "cap", d.Cap }, { "stations", d.Stations } };
            if (d.EngineCells != LevelDef.DefaultEngineCells)
            {
                rules["engineCells"] = d.EngineCells;
            }

            return new JObject
            {
                { "blockers", new JArray() },
                { "grid", new JObject { { "w", d.W }, { "h", d.H } } },
                { "rules", rules },
                { "timetable", timetable },
                { "trains", trains },
            };
        }

        /// <summary>The exact text that is hashed. Public so another language's tool can be checked against it.</summary>
        public static string CompactSortedText(LevelDef d)
        {
            var sb = new StringBuilder();
            WriteSorted(Normalised(d), sb);
            return sb.ToString();
        }

        private static void WriteSorted(JToken t, StringBuilder sb)
        {
            if (t is JObject o)
            {
                sb.Append('{');
                var first = true;
                foreach (var p in o.Properties().OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    if (!first)
                    {
                        sb.Append(',');
                    }

                    first = false;
                    sb.Append(JsonConvert.ToString(p.Name)).Append(':');
                    WriteSorted(p.Value, sb);
                }

                sb.Append('}');
            }
            else if (t is JArray a)
            {
                sb.Append('[');
                for (var i = 0; i < a.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }

                    WriteSorted(a[i], sb);
                }

                sb.Append(']');
            }
            else
            {
                sb.Append(CanonPrinter.Scalar((JValue)t));
            }
        }
    }
}

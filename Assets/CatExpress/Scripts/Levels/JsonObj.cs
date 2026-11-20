using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>
    /// A strict reader over a JSON object. Every field that is read is marked as used; <see cref="Finish"/> reports
    /// the rest as unknown fields (rule V12). It never throws: problems become <see cref="ValidationIssue"/>s with the JSON path.
    /// </summary>
    internal sealed class JsonObj
    {
        private readonly JObject _o;
        private readonly List<ValidationIssue> _issues;
        private readonly HashSet<string> _used = new HashSet<string>(StringComparer.Ordinal);

        public string Path { get; }

        public List<ValidationIssue> Issues => _issues;

        private JsonObj(JObject o, string path, List<ValidationIssue> issues)
        {
            _o = o;
            Path = path;
            _issues = issues;
        }

        /// <summary>Wraps a token as an object, or reports that it is not one and returns null.</summary>
        public static JsonObj From(JToken token, string path, List<ValidationIssue> issues)
        {
            if (token is JObject o)
            {
                return new JsonObj(o, path, issues);
            }

            issues.Add(new ValidationIssue("V1", path.Length == 0 ? "(root)" : path, "expected an object"));
            return null;
        }

        public string Sub(string key) => Path.Length == 0 ? key : Path + "." + key;

        public void Error(string code, string key, string message) => _issues.Add(new ValidationIssue(code, Sub(key), message));

        private JToken Take(string key, bool required)
        {
            _used.Add(key);
            var p = _o.Property(key);
            if (p == null)
            {
                if (required)
                {
                    Error("V1", key, "missing required field");
                }

                return null;
            }

            return p.Value;
        }

        public int? Int(string key, bool required = false)
        {
            var t = Take(key, required);
            if (t == null)
            {
                return null;
            }

            if (t.Type != JTokenType.Integer)
            {
                Error("V1", key, "expected an integer");
                return null;
            }

            var v = (long)t;
            if (v < int.MinValue || v > int.MaxValue)
            {
                Error("V1", key, "integer out of range");
                return null;
            }

            return (int)v;
        }

        public long? Long(string key, bool required = false)
        {
            var t = Take(key, required);
            if (t == null)
            {
                return null;
            }

            if (t.Type != JTokenType.Integer)
            {
                Error("V1", key, "expected an integer");
                return null;
            }

            return (long)t;
        }

        public string Str(string key, bool required = false)
        {
            var t = Take(key, required);
            if (t == null)
            {
                return null;
            }

            if (t.Type != JTokenType.String)
            {
                Error("V1", key, "expected a string");
                return null;
            }

            return (string)t;
        }

        public bool? Bool(string key, bool required = false)
        {
            var t = Take(key, required);
            if (t == null)
            {
                return null;
            }

            if (t.Type != JTokenType.Boolean)
            {
                Error("V1", key, "expected true or false");
                return null;
            }

            return (bool)t;
        }

        public JArray Arr(string key, bool required = false)
        {
            var t = Take(key, required);
            if (t == null)
            {
                return null;
            }

            if (t is JArray a)
            {
                return a;
            }

            Error("V1", key, "expected an array");
            return null;
        }

        public JsonObj Child(string key, bool required = false)
        {
            var t = Take(key, required);
            return t == null ? null : From(t, Sub(key), _issues);
        }

        /// <summary>The names of the remaining fields, so a caller can read pattern-named fields such as "...WinRate".</summary>
        public List<string> UnusedKeys()
        {
            var names = new List<string>();
            foreach (var p in _o.Properties())
            {
                if (!_used.Contains(p.Name))
                {
                    names.Add(p.Name);
                }
            }

            return names;
        }

        /// <summary>Marks a field as handled by the caller.</summary>
        public JToken TakeRaw(string key) => Take(key, false);

        /// <summary>Reports every field that was not read. Root-level "x-" fields are kept when an extensions object is given.</summary>
        public void Finish(JObject extensionsOut = null)
        {
            foreach (var p in _o.Properties())
            {
                if (_used.Contains(p.Name))
                {
                    continue;
                }

                if (extensionsOut != null && p.Name.StartsWith("x-", StringComparison.Ordinal))
                {
                    extensionsOut[p.Name] = p.Value.DeepClone();
                    continue;
                }

                Error("V12", p.Name, "unknown field");
            }
        }
    }
}

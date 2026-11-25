using System.IO;
using System.Text.RegularExpressions;
using CatExpress.Core.LevelData;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>
    /// Guards against drift between the JSON Schema files in Docs/reference (which a Python tool can use) and what the
    /// reader and writer in C# really accept and produce. It checks that every key is declared, not the value rules.
    /// </summary>
    public class LevelSchemaTests
    {
        private static JObject LoadSchema(string fileName)
        {
            var path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Docs", "reference", fileName));
            return JObject.Parse(File.ReadAllText(path));
        }

        private static JObject Resolve(JObject node, JObject root)
        {
            while (node["$ref"] != null)
            {
                var name = ((string)node["$ref"]).Replace("#/definitions/", "");
                node = (JObject)root["definitions"][name];
            }

            return node;
        }

        private static void AssertKeysDeclared(JToken value, JObject node, JObject root, string path)
        {
            node = Resolve(node, root);
            if (value is JObject o)
            {
                var props = node["properties"] as JObject;
                var patterns = node["patternProperties"] as JObject;
                foreach (var p in o.Properties())
                {
                    var child = props?[p.Name] as JObject;
                    if (child == null && patterns != null)
                    {
                        foreach (var pattern in patterns.Properties())
                        {
                            if (Regex.IsMatch(p.Name, pattern.Name))
                            {
                                child = pattern.Value as JObject;
                            }
                        }
                    }

                    Assert.IsNotNull(child, path + "." + p.Name + " is not declared in the schema");
                    AssertKeysDeclared(p.Value, child, root, path + "." + p.Name);
                }
            }
            else if (value is JArray a && node["items"] is JObject items)
            {
                for (var i = 0; i < a.Count; i++)
                {
                    AssertKeysDeclared(a[i], items, root, path + "[" + i + "]");
                }
            }
        }

        private static LevelDocument EverythingSet()
        {
            var doc = TestLevels.SampleLevelDoc();
            doc.Note = "note.key";
            doc.Tags.Add("tutorial");
            doc.Def.Stations = 4;
            doc.Def.Timetable[0].Count = 6;
            doc.Gen = new GenDoc { SpecId = "s", SpecHash = "h", Seed = 1, Generator = "g", Version = "v" };
            doc.Metrics.MinSolvableCap = 5;
            doc.Metrics.Rates["smartWinRate"] = new RateDoc { Model = "realtime", Bot = "b", BotVersion = "1", Seed = 2, Wins = 1, Games = 2, Inferred = true };
            doc.Extensions["x-note"] = "tool note";
            return doc;
        }

        [Test]
        public void EveryKeyInTheCommittedLevelsIsDeclaredInTheSchema()
        {
            var schema = LoadSchema("level-v2.schema.json");
            foreach (var file in LevelFolder.LevelFiles(TestLevels.LevelsDir))
            {
                AssertKeysDeclared(JObject.Parse(File.ReadAllText(file)), schema, schema, Path.GetFileName(file));
            }
        }

        [Test]
        public void EveryKeyTheWriterCanEmitIsDeclaredInTheSchema()
        {
            var schema = LoadSchema("level-v2.schema.json");
            AssertKeysDeclared(JObject.Parse(LevelWriter.ToJson(EverythingSet())), schema, schema, "(all blocks set)");
        }

        [Test]
        public void ThePlaylistKeysAreDeclaredInItsSchema()
        {
            var schema = LoadSchema("playlist-v1.schema.json");
            var p = new Playlist();
            p.Levels.Add(new PlaylistEntry { Id = "lvl-0001", Section = "core", Boss = true, Hard = true, Introduces = "crate", Note = "k" });
            AssertKeysDeclared(JObject.Parse(LevelWriter.PlaylistToJson(p)), schema, schema, "(all fields set)");
            AssertKeysDeclared(
                JObject.Parse(File.ReadAllText(Path.Combine(TestLevels.LevelsDir, LevelFolder.PlaylistFileName))), schema, schema, "Playlist.json");
        }

        [Test]
        public void TheSchemaAndTheValidatorAgreeOnTheLimits()
        {
            var schema = LoadSchema("level-v2.schema.json");
            Assert.AreEqual(LevelValidator.MaxGrid, (int)schema["properties"]["grid"]["properties"]["w"]["maximum"]);
            Assert.AreEqual(LevelValidator.MaxStations, (int)schema["properties"]["rules"]["properties"]["stations"]["maximum"]);
            Assert.AreEqual(Palette.ColourCount - 1, (int)schema["definitions"]["train"]["properties"]["color"]["maximum"]);
            Assert.AreEqual(LevelValidator.MaxTrainLength, (int)schema["definitions"]["train"]["properties"]["cells"]["maxItems"]);
            Assert.AreEqual(LevelValidator.MinTrainLength, (int)schema["definitions"]["train"]["properties"]["cells"]["minItems"]);
        }
    }
}

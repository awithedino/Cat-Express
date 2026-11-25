using System;
using System.IO;
using CatExpress.Core.Flow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Game
{
    public sealed class JsonFileSave : ISaveService
    {
        private readonly string path;
        private readonly EconomyTuning tuning;
        public JsonFileSave(string path, EconomyTuning tuning = null)
        {
            this.path = path ?? throw new ArgumentNullException(nameof(path));
            this.tuning = tuning ?? EconomyTuning.Defaults();
        }

        public SaveData Load()
        {
            if (!File.Exists(path)) return tuning.NewSave();
            var text = File.ReadAllText(path);
            try
            {
                var json = JObject.Parse(text);
                var version = json["version"];
                if (version == null || version.Type != JTokenType.Integer) throw new FormatException("Missing save version.");
                var number = (int)version;
                if (number > SaveData.CurrentVersion) throw new NotSupportedException("Save was written by a newer version.");
                if (number < 0) throw new FormatException("Invalid save version.");
                if (number < 1) json["version"] = 1;
                if (number < 2)
                {
                    json["coins"] = tuning.StartingCoins;
                    json["hearts"] = tuning.MaxHearts;
                    json["nextHeartUtc"] = 0;
                    json["firstRefillFree"] = true;
                    json["crane"] = tuning.StartingCrane;
                    json["extraLoop"] = tuning.StartingExtraLoop;
                    json["soundEnabled"] = true;
                    json["musicEnabled"] = true;
                    json["hapticsEnabled"] = true;
                    json["reducedMotion"] = false;
                    json["version"] = 2;
                }
                if ((json["hasLaunched"] != null && json["hasLaunched"].Type != JTokenType.Boolean) ||
                    (json["currentLevelId"] != null && json["currentLevelId"].Type != JTokenType.String) ||
                    (json["playlistCompleted"] != null && json["playlistCompleted"].Type != JTokenType.Boolean))
                    throw new FormatException("Invalid save fields.");
                foreach (var key in new[] { "coins", "hearts", "nextHeartUtc", "crane", "extraLoop" })
                    if (json[key] == null || json[key].Type != JTokenType.Integer) throw new FormatException("Invalid economy field: " + key);
                foreach (var key in new[] { "firstRefillFree", "soundEnabled", "musicEnabled", "hapticsEnabled", "reducedMotion" })
                    if (json[key] == null || json[key].Type != JTokenType.Boolean) throw new FormatException("Invalid economy field: " + key);
                var result = json.ToObject<SaveData>();
                if (result == null || result.currentLevelId == null || result.coins < 0 || result.hearts < 0 ||
                    result.nextHeartUtc < 0 || result.crane < 0 || result.extraLoop < 0)
                    throw new FormatException("Invalid save data.");
                return result;
            }
            catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is OverflowException || ex is ArgumentException)
            {
                File.Copy(path, path + ".corrupt", true);
                return tuning.NewSave();
            }
        }

        public void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(data));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}

using System;
using CatExpress.Core.Flow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Game
{
    /// <summary>Encodes and validates the versioned progress save for both storage adapters.</summary>
    internal static class SaveJson
    {
        internal static SaveData Decode(string text, EconomyTuning tuning)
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

        internal static string Encode(SaveData data) => JsonConvert.SerializeObject(data);

        internal static bool IsCorrupt(Exception ex) =>
            ex is JsonException || ex is FormatException || ex is OverflowException || ex is ArgumentException;
    }
}

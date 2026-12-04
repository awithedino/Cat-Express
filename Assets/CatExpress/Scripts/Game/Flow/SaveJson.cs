using System;
using System.Collections.Generic;
using CatExpress.Core.Flow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CatExpress.Game
{
    /// <summary>Encodes and validates the versioned progress save for PlayerPrefsSave.</summary>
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
                json["extraLoop"] = tuning.StartingStationBell;
                json["soundEnabled"] = true;
                json["musicEnabled"] = true;
                json["hapticsEnabled"] = true;
                json["reducedMotion"] = false;
                json["version"] = 2;
            }
            if (number < 3)
            {
                var legacyLoop = json["extraLoop"];
                if (legacyLoop != null && legacyLoop.Type != JTokenType.Integer)
                    throw new FormatException("Invalid economy field: extraLoop");
                json["stationBell"] = legacyLoop ?? tuning.StartingStationBell;
                json.Remove("extraLoop");
                json["treat"] = tuning.StartingTreat;
                json["firstCraneFree"] = true;
                json["firstStationBellFree"] = true;
                json["firstTreatFree"] = true;
                json["version"] = 3;
            }
            if (number < 4)
            {
                json["craneUnlocked"] = false;
                json["stationBellUnlocked"] = false;
                json["treatUnlocked"] = false;
                json["tutorialCraneDone"] = false;
                json["tutorialStationBellDone"] = false;
                json["tutorialTreatDone"] = false;
                json["version"] = 4;
            }
            if (number < 5)
            {
                json["completedTutorials"] = new JArray();
                json["version"] = 5;
            }
            if ((json["hasLaunched"] != null && json["hasLaunched"].Type != JTokenType.Boolean) ||
                (json["currentLevelId"] != null && json["currentLevelId"].Type != JTokenType.String) ||
                (json["playlistCompleted"] != null && json["playlistCompleted"].Type != JTokenType.Boolean))
                throw new FormatException("Invalid save fields.");
            foreach (var key in new[] { "coins", "hearts", "nextHeartUtc", "crane", "stationBell", "treat" })
                if (json[key] == null || json[key].Type != JTokenType.Integer) throw new FormatException("Invalid economy field: " + key);
            foreach (var key in new[] { "firstRefillFree", "firstCraneFree", "firstStationBellFree", "firstTreatFree",
                "craneUnlocked", "stationBellUnlocked", "treatUnlocked", "tutorialCraneDone", "tutorialStationBellDone", "tutorialTreatDone",
                "soundEnabled", "musicEnabled", "hapticsEnabled", "reducedMotion" })
                if (json[key] == null || json[key].Type != JTokenType.Boolean) throw new FormatException("Invalid economy field: " + key);
            if (json["completedTutorials"] is not JArray completedTutorialsArray)
                throw new FormatException("Invalid save field: completedTutorials");
            foreach (var entry in completedTutorialsArray)
                if (entry == null || entry.Type != JTokenType.String)
                    throw new FormatException("Invalid save field: completedTutorials");
            var result = json.ToObject<SaveData>();
            if (result == null || result.currentLevelId == null || result.coins < 0 || result.hearts < 0 ||
                result.nextHeartUtc < 0 || result.crane < 0 || result.stationBell < 0 || result.treat < 0)
                throw new FormatException("Invalid save data.");
            result.completedTutorials = result.completedTutorials ?? new List<string>();
            return result;
        }

        internal static string Encode(SaveData data) => JsonConvert.SerializeObject(data);

        internal static bool IsCorrupt(Exception ex) =>
            ex is JsonException || ex is FormatException || ex is OverflowException || ex is ArgumentException;
    }
}

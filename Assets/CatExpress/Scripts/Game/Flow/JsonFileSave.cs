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
        public JsonFileSave(string path) { this.path = path ?? throw new ArgumentNullException(nameof(path)); }

        public SaveData Load()
        {
            if (!File.Exists(path)) return new SaveData();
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
                if ((json["hasLaunched"] != null && json["hasLaunched"].Type != JTokenType.Boolean) ||
                    (json["currentLevelId"] != null && json["currentLevelId"].Type != JTokenType.String) ||
                    (json["playlistCompleted"] != null && json["playlistCompleted"].Type != JTokenType.Boolean))
                    throw new FormatException("Invalid save fields.");
                var result = json.ToObject<SaveData>();
                if (result == null || result.currentLevelId == null) throw new FormatException("Invalid save data.");
                return result;
            }
            catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is OverflowException || ex is ArgumentException)
            {
                File.Copy(path, path + ".corrupt", true);
                return new SaveData();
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

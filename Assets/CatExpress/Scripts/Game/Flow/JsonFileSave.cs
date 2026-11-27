using System;
using System.IO;
using CatExpress.Core.Flow;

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
                return SaveJson.Decode(text, tuning);
            }
            catch (Exception ex) when (SaveJson.IsCorrupt(ex))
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
            File.WriteAllText(temp, SaveJson.Encode(data));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}

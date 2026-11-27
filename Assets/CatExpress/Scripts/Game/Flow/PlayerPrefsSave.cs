using System;
using CatExpress.Core.Flow;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Stores the versioned progress save as a single PlayerPrefs string.</summary>
    public sealed class PlayerPrefsSave : ISaveService
    {
        public const string DefaultKey = "cat-express.save";
        private const string CorruptSuffix = ".corrupt";

        private readonly string key;
        private readonly EconomyTuning tuning;

        public PlayerPrefsSave(string key = DefaultKey, EconomyTuning tuning = null)
        {
            this.key = key ?? throw new ArgumentNullException(nameof(key));
            this.tuning = tuning ?? EconomyTuning.Defaults();
        }

        public SaveData Load()
        {
            if (!PlayerPrefs.HasKey(key)) return tuning.NewSave();
            var text = PlayerPrefs.GetString(key);
            try
            {
                return SaveJson.Decode(text, tuning);
            }
            catch (Exception ex) when (SaveJson.IsCorrupt(ex))
            {
                PlayerPrefs.SetString(key + CorruptSuffix, text);
                PlayerPrefs.Save();
                return tuning.NewSave();
            }
        }

        public void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            PlayerPrefs.SetString(key, SaveJson.Encode(data));
            PlayerPrefs.Save();
        }

        public static void Clear(string key = DefaultKey)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key + CorruptSuffix);
            PlayerPrefs.Save();
        }
    }
}

using System;

namespace CatExpress.Core.Flow
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public bool hasLaunched;
        public string currentLevelId = "";
        public bool playlistCompleted;
        public bool tutorialLevel1Done;
        public int coins = 1000;
        public int hearts = 5;
        public long nextHeartUtc;
        public bool firstRefillFree = true;
        public int crane = 1;
        public int extraLoop = 1;
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool hapticsEnabled = true;
        public bool reducedMotion;

        public SaveData Copy() => new SaveData
        {
            version = version, hasLaunched = hasLaunched,
            currentLevelId = currentLevelId, playlistCompleted = playlistCompleted, tutorialLevel1Done = tutorialLevel1Done,
            coins = coins, hearts = hearts, nextHeartUtc = nextHeartUtc, firstRefillFree = firstRefillFree,
            crane = crane, extraLoop = extraLoop, soundEnabled = soundEnabled, musicEnabled = musicEnabled,
            hapticsEnabled = hapticsEnabled, reducedMotion = reducedMotion
        };
    }
}

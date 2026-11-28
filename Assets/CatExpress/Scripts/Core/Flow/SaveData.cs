using System;

namespace CatExpress.Core.Flow
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;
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
        public int stationBell = 1;
        public int treat = 1;
        public bool firstCraneFree = true;
        public bool firstStationBellFree = true;
        public bool firstTreatFree = true;
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool hapticsEnabled = true;
        public bool reducedMotion;

        public SaveData Copy() => new SaveData
        {
            version = version, hasLaunched = hasLaunched,
            currentLevelId = currentLevelId, playlistCompleted = playlistCompleted, tutorialLevel1Done = tutorialLevel1Done,
            coins = coins, hearts = hearts, nextHeartUtc = nextHeartUtc, firstRefillFree = firstRefillFree,
            crane = crane, stationBell = stationBell, treat = treat,
            firstCraneFree = firstCraneFree, firstStationBellFree = firstStationBellFree, firstTreatFree = firstTreatFree,
            soundEnabled = soundEnabled, musicEnabled = musicEnabled,
            hapticsEnabled = hapticsEnabled, reducedMotion = reducedMotion
        };
    }
}

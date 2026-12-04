using System;
using System.Collections.Generic;

namespace CatExpress.Core.Flow
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 5;
        public int version = CurrentVersion;
        public bool hasLaunched;
        public string currentLevelId = "";
        public bool playlistCompleted;
        public bool tutorialLevel1Done;
        public int coins = 1000;
        public int hearts = 5;
        public long nextHeartUtc;
        public bool firstRefillFree = true;
        public int crane = 0;
        public int stationBell = 0;
        public int treat = 0;
        public bool firstCraneFree = false;
        public bool firstStationBellFree = false;
        public bool firstTreatFree = false;
        public bool craneUnlocked = false;
        public bool stationBellUnlocked = false;
        public bool treatUnlocked = false;
        public bool tutorialCraneDone = false;
        public bool tutorialStationBellDone = false;
        public bool tutorialTreatDone = false;
        public List<string> completedTutorials = new List<string>();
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
            craneUnlocked = craneUnlocked, stationBellUnlocked = stationBellUnlocked, treatUnlocked = treatUnlocked,
            tutorialCraneDone = tutorialCraneDone, tutorialStationBellDone = tutorialStationBellDone, tutorialTreatDone = tutorialTreatDone,
            completedTutorials = completedTutorials == null ? new List<string>() : new List<string>(completedTutorials),
            soundEnabled = soundEnabled, musicEnabled = musicEnabled,
            hapticsEnabled = hapticsEnabled, reducedMotion = reducedMotion
        };
    }
}

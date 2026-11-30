using System;
using System.Collections.Generic;

namespace CatExpress.Core.Flow
{
    /// <summary>Level-unlock progression, pricing, and tutorial state helpers for boosters.</summary>
    public static class BoosterRules
    {
        public static int UnlockLevel(BoosterType booster, EconomyTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            switch (booster)
            {
                case BoosterType.Crane: return tuning.CraneUnlockLevel;
                case BoosterType.StationBell: return tuning.StationBellUnlockLevel;
                case BoosterType.Treat: return tuning.TreatUnlockLevel;
                default: throw new ArgumentOutOfRangeException(nameof(booster));
            }
        }

        public static int SinglePrice(BoosterType booster, EconomyTuning tuning)
        {
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            switch (booster)
            {
                case BoosterType.Crane: return tuning.CranePrice;
                case BoosterType.StationBell: return tuning.StationBellPrice;
                case BoosterType.Treat: return tuning.TreatPrice;
                default: throw new ArgumentOutOfRangeException(nameof(booster));
            }
        }

        public static string DisplayName(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.Crane: return "Crane";
                case BoosterType.StationBell: return "Station Bell";
                case BoosterType.Treat: return "Treat";
                default: return booster.ToString();
            }
        }

        public static string Description(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.Crane: return "Lift any train straight onto the loop";
                case BoosterType.StationBell: return "Switch open stations to match your trains";
                case BoosterType.Treat: return "Fill any open station with matching cats";
                default: return string.Empty;
            }
        }

        public static int UnlockedLevelNumber(SaveData save, IReadOnlyList<string> ids)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (ids == null || ids.Count == 0) throw new ArgumentException("Playlist is empty.", nameof(ids));
            if (FlowRules.IsPlaylistComplete(save, ids))
                return ids.Count + 1;
            return FlowRules.StartingLevelIndex(save, ids) + 1;
        }

        public static bool IsUnlocked(BoosterType booster, int levelNumber, EconomyTuning tuning) =>
            levelNumber >= UnlockLevel(booster, tuning);

        public static bool IsUnlocked(SaveData save, BoosterType booster, int levelNumber, EconomyTuning tuning) =>
            IsGrantRecorded(save, booster) || IsUnlocked(booster, levelNumber, tuning);

        public static bool IsGrantRecorded(SaveData save, BoosterType booster)
        {
            if (save == null) return false;
            switch (booster)
            {
                case BoosterType.Crane: return save.craneUnlocked;
                case BoosterType.StationBell: return save.stationBellUnlocked;
                case BoosterType.Treat: return save.treatUnlocked;
                default: return false;
            }
        }

        public static bool EnsureUnlockedForLevel(SaveData save, int levelNumber, EconomyTuning tuning)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));

            var changed = false;
            if (!save.craneUnlocked && levelNumber >= tuning.CraneUnlockLevel)
            {
                save.craneUnlocked = true;
                save.firstCraneFree = true;
                save.crane = AddCapped(save.crane, tuning.UnlockGrantStock);
                changed = true;
            }
            if (!save.stationBellUnlocked && levelNumber >= tuning.StationBellUnlockLevel)
            {
                save.stationBellUnlocked = true;
                save.firstStationBellFree = true;
                save.stationBell = AddCapped(save.stationBell, tuning.UnlockGrantStock);
                changed = true;
            }
            if (!save.treatUnlocked && levelNumber >= tuning.TreatUnlockLevel)
            {
                save.treatUnlocked = true;
                save.firstTreatFree = true;
                save.treat = AddCapped(save.treat, tuning.UnlockGrantStock);
                changed = true;
            }
            return changed;
        }

        public static bool IsTutorialDone(SaveData save, BoosterType booster)
        {
            if (save == null) return false;
            switch (booster)
            {
                case BoosterType.Crane: return save.tutorialCraneDone;
                case BoosterType.StationBell: return save.tutorialStationBellDone;
                case BoosterType.Treat: return save.tutorialTreatDone;
                default: return false;
            }
        }

        public static bool MarkTutorialDone(SaveData save, BoosterType booster)
        {
            if (save == null) return false;
            switch (booster)
            {
                case BoosterType.Crane:
                    if (save.tutorialCraneDone) return false;
                    save.tutorialCraneDone = true;
                    return true;
                case BoosterType.StationBell:
                    if (save.tutorialStationBellDone) return false;
                    save.tutorialStationBellDone = true;
                    return true;
                case BoosterType.Treat:
                    if (save.tutorialTreatDone) return false;
                    save.tutorialTreatDone = true;
                    return true;
                default:
                    return false;
            }
        }

        private static int AddCapped(int current, int delta) =>
            delta <= 0 ? current : (int)Math.Min(int.MaxValue, (long)current + delta);
    }
}

using System.Collections.Generic;

namespace CatExpress.Core.Flow
{
    /// <summary>Checks whether the first playlist level or a booster-unlock level needs its tutorial.</summary>
    public static class TutorialRules
    {
        public static bool ShouldRun(bool appSession, int levelIndex, bool done) =>
            appSession && levelIndex == 0 && !done;

        public static bool TryPendingBooster(bool appSession, int levelNumber, EconomyTuning tuning, SaveData save, out BoosterType booster)
        {
            booster = BoosterType.Crane;
            if (!appSession || save == null || tuning == null)
                return false;

            if (levelNumber == tuning.CraneUnlockLevel && !save.tutorialCraneDone)
            {
                booster = BoosterType.Crane;
                return true;
            }
            if (levelNumber == tuning.StationBellUnlockLevel && !save.tutorialStationBellDone)
            {
                booster = BoosterType.StationBell;
                return true;
            }
            if (levelNumber == tuning.TreatUnlockLevel && !save.tutorialTreatDone)
            {
                booster = BoosterType.Treat;
                return true;
            }

            return false;
        }

        public static bool IsTutorialDone(SaveData save, string tutorialId)
        {
            if (save == null || string.IsNullOrWhiteSpace(tutorialId) || save.completedTutorials == null)
                return false;
            return save.completedTutorials.Contains(tutorialId);
        }

        public static bool MarkTutorialDone(SaveData save, string tutorialId)
        {
            if (save == null || string.IsNullOrWhiteSpace(tutorialId))
                return false;
            if (save.completedTutorials == null)
                save.completedTutorials = new List<string>();
            if (save.completedTutorials.Contains(tutorialId))
                return false;
            save.completedTutorials.Add(tutorialId);
            return true;
        }

        public static bool ShouldRunTutorial(bool appSession, SaveData save, string tutorialId) =>
            appSession && save != null && !string.IsNullOrWhiteSpace(tutorialId) && !IsTutorialDone(save, tutorialId);
    }
}

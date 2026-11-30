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
    }
}

namespace CatExpress.Core.Flow
{
    /// <summary>Checks whether the first playlist level needs its tutorial.</summary>
    public static class TutorialRules
    {
        public static bool ShouldRun(bool appSession, int levelIndex, bool done) =>
            appSession && levelIndex == 0 && !done;
    }
}

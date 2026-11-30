namespace CatExpress.Core.Flow
{
    /// <summary>Steps of an in-game booster unlock tutorial. Append new values only.</summary>
    public enum BoosterTutorialStep
    {
        Inactive = 0,
        Intro = 1,
        TapBooster = 2,
        TapTarget = 3,
        Celebrate = 4,
        Done = 5
    }
}

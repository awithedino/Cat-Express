namespace CatExpress.Core.Flow
{
    /// <summary>Chooses Mochi's up-right pose at or above the bubble because screen Y grows upward.</summary>
    public static class TutorialLayout
    {
        public static bool PointUp(double targetCenterY, double bubbleCenterY) => targetCenterY >= bubbleCenterY;
    }
}

using System;

namespace CatExpress.Game.Feedback
{
    /// <summary>Visual cues one event asks for. Append only.</summary>
    [Flags]
    public enum FeedbackVisuals
    {
        None = 0,
        SteamBurst = 1 << 0,
        WiggleTrain = 1 << 1,
        BubbleToot = 1 << 2,
        BubbleBlocker = 1 << 3,
        BubbleNoRoom = 1 << 4,
        FlashMeterRed = 1 << 5,
        FlashLoopRed = 1 << 6,
        SparklesLanding = 1 << 7,
        SparklesStation = 1 << 8,
        StationThanks = 1 << 9,
        WiggleBlocker = 1 << 10,
        JiggleLock = 1 << 11,
    }
}

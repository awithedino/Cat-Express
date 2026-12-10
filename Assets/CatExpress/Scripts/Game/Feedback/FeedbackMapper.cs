using CatExpress.Core.Sim;

namespace CatExpress.Game.Feedback
{
    /// <summary>Maps a simulation event to its feedback (GDD 12.1, plan M4 event map). Pure: no state, no randomness.</summary>
    public static class FeedbackMapper
    {
        /// <summary>Returns false for events without feedback.</summary>
        public static bool TryMap(SimEvent e, out FeedbackRequest request)
        {
            switch (e.Kind)
            {
                case SimEventKind.TrainDeparted:
                    request = Make(e, CueKeys.Whistle, FeedbackVisuals.SteamBurst, HapticMoment.ClicketyClack, e.Subject);
                    return true;
                case SimEventKind.Toot:
                    request = new FeedbackRequest(e, CueKeys.Brake,
                        FeedbackVisuals.WiggleTrain | FeedbackVisuals.BubbleToot | FeedbackVisuals.BubbleBlocker | FeedbackVisuals.WiggleBlocker,
                        HapticMoment.Warning, e.Subject, e.Other, -1);
                    return true;
                case SimEventKind.TrainLocked:
                    request = Make(e, CueKeys.LockedTap, FeedbackVisuals.JiggleLock, HapticMoment.Warning, e.Subject);
                    return true;
                case SimEventKind.TrainUnlocked:
                    // The second sound plays from the board, when the flying key reaches the padlock.
                    request = Make(e, CueKeys.KeyFly, FeedbackVisuals.None, HapticMoment.LightClick, e.Subject);
                    return true;
                case SimEventKind.CraneLifted:
                    // The prototype plays the departure whistle for a crane lift.
                    request = Make(e, CueKeys.Whistle, FeedbackVisuals.None, HapticMoment.None, e.Subject);
                    return true;
                case SimEventKind.LoopExtended:
                    // The prototype plays the bell for the loop capacity extension.
                    request = Make(e, CueKeys.Bell, FeedbackVisuals.None, HapticMoment.None, -1);
                    return true;
                case SimEventKind.StationBellUsed:
                    request = Make(e, CueKeys.Bell, FeedbackVisuals.None, HapticMoment.LightClick, -1);
                    return true;
                case SimEventKind.NoRoom:
                    request = Make(e, CueKeys.Brake,
                        FeedbackVisuals.WiggleTrain | FeedbackVisuals.FlashMeterRed | FeedbackVisuals.FlashLoopRed,
                        HapticMoment.Warning, e.Subject);
                    return true;
                case SimEventKind.TrainEmerged:
                    request = Make(e, CueKeys.Chuff, FeedbackVisuals.None, HapticMoment.ClicketyClack, e.Subject);
                    return true;
                case SimEventKind.TrainOnLoop:
                    request = Make(e, CueKeys.Clack, FeedbackVisuals.None, HapticMoment.LightClick, e.Subject);
                    return true;
                case SimEventKind.CatHopped:
                    // The prototype plays "mew" for the first, third, ... cat of a station request: slot 0 is the first.
                    request = new FeedbackRequest(e, (e.Value & 1) == 0 ? CueKeys.Mew : CueKeys.Mew2,
                        FeedbackVisuals.None, HapticMoment.Soft, e.Subject, -1, e.Other);
                    return true;
                case SimEventKind.CatLanded:
                    request = new FeedbackRequest(e, null, FeedbackVisuals.SparklesLanding, HapticMoment.None, e.Other, -1, e.Subject);
                    return true;
                case SimEventKind.StationDone:
                    request = new FeedbackRequest(e, CueKeys.Bell, FeedbackVisuals.SparklesStation | FeedbackVisuals.StationThanks,
                        HapticMoment.Medium, -1, -1, e.Subject);
                    return true;
                case SimEventKind.TrainHome:
                    request = Make(e, CueKeys.Home, FeedbackVisuals.None, HapticMoment.None, e.Subject);
                    return true;
                case SimEventKind.Won:
                    request = Make(e, CueKeys.Win, FeedbackVisuals.None, HapticMoment.Success, -1);
                    return true;
                case SimEventKind.OutOfMoves:
                    request = Make(e, CueKeys.Jam, FeedbackVisuals.FlashLoopRed, HapticMoment.Failure, -1);
                    return true;
                default:
                    request = default;
                    return false;
            }
        }

        private static FeedbackRequest Make(SimEvent e, string sound, FeedbackVisuals visuals, HapticMoment haptic, int trainId) =>
            new FeedbackRequest(e, sound, visuals, haptic, trainId, -1, -1);
    }
}

namespace CatExpress.Core.Flow
{
    /// <summary>Runs the scripted unlock tutorial for one booster using simulation events and elapsed time.</summary>
    public sealed class BoosterTutorialFlow
    {
        private readonly double hintDelaySeconds;
        private readonly double celebrateSeconds;
        private double secondsInStep;

        public BoosterTutorialFlow(BoosterType booster, int targetTrainId, int targetStationIndex,
            double hintDelaySeconds, double celebrateSeconds)
        {
            Booster = booster;
            TargetTrainId = targetTrainId;
            TargetStationIndex = targetStationIndex;
            this.hintDelaySeconds = hintDelaySeconds;
            this.celebrateSeconds = celebrateSeconds;
        }

        public BoosterType Booster { get; }
        public int TargetTrainId { get; }
        public int TargetStationIndex { get; }
        public BoosterTutorialStep Step { get; private set; }
        public bool IsActive => Step >= BoosterTutorialStep.Intro && Step <= BoosterTutorialStep.Celebrate;
        public bool Finished => Step == BoosterTutorialStep.Done;
        public bool GameFrozen => Step == BoosterTutorialStep.Intro;
        public bool BubbleVisible => IsActive && !BubbleTextHidden;
        public bool BubbleTextHidden { get; private set; }
        public bool HintVisible => Step == BoosterTutorialStep.Intro && secondsInStep >= hintDelaySeconds;
        public bool HandVisible => Step == BoosterTutorialStep.TapBooster || Step == BoosterTutorialStep.TapTarget;
        public bool SpotlightBooster => Step == BoosterTutorialStep.Intro || Step == BoosterTutorialStep.TapBooster;
        public bool SpotlightTrain => Step == BoosterTutorialStep.TapTarget && Booster == BoosterType.Crane;
        public bool SpotlightStation => Step == BoosterTutorialStep.TapTarget && Booster == BoosterType.Treat;
        public BoosterType? AllowedBooster =>
            Step == BoosterTutorialStep.TapBooster || Step == BoosterTutorialStep.TapTarget ? Booster : (BoosterType?)null;

        public TutorialTaps Taps
        {
            get
            {
                if (Step == BoosterTutorialStep.TapTarget)
                {
                    if (Booster == BoosterType.Crane) return TutorialTaps.OnlyTrain;
                    if (Booster == BoosterType.Treat) return TutorialTaps.OnlyStation;
                }
                return IsActive ? TutorialTaps.None : TutorialTaps.Any;
            }
        }

        public int AllowedTrainId => Step == BoosterTutorialStep.TapTarget && Booster == BoosterType.Crane ? TargetTrainId : -1;
        public int AllowedStationIndex => Step == BoosterTutorialStep.TapTarget && Booster == BoosterType.Treat ? TargetStationIndex : -1;
        public bool ProudPose => Step == BoosterTutorialStep.Celebrate;

        public void Begin()
        {
            if (Step == BoosterTutorialStep.Inactive)
                Enter(BoosterTutorialStep.TapBooster);
        }

        public void Tap()
        {
            switch (Step)
            {
                case BoosterTutorialStep.Intro:
                    Enter(BoosterTutorialStep.TapBooster);
                    break;
                case BoosterTutorialStep.TapBooster:
                case BoosterTutorialStep.TapTarget:
                    BubbleTextHidden = true;
                    break;
                case BoosterTutorialStep.Celebrate:
                    Enter(BoosterTutorialStep.Done);
                    break;
            }
        }

        public void BoosterArmedChanged(BoosterType booster, bool armed)
        {
            if (booster != Booster)
                return;

            if (Step == BoosterTutorialStep.TapBooster && armed)
                Enter(BoosterTutorialStep.TapTarget);
            else if (Step == BoosterTutorialStep.TapTarget && !armed)
                Enter(BoosterTutorialStep.TapBooster);
        }

        public void BoosterUsed(BoosterType booster)
        {
            if (booster == Booster && (Step == BoosterTutorialStep.TapBooster || Step == BoosterTutorialStep.TapTarget))
                Enter(BoosterTutorialStep.Celebrate);
        }

        public void Tick(double seconds)
        {
            if (!IsActive || !(seconds > 0))
                return;

            secondsInStep += seconds;
            if (Step == BoosterTutorialStep.Celebrate && secondsInStep >= celebrateSeconds)
                Enter(BoosterTutorialStep.Done);
        }

        private void Enter(BoosterTutorialStep step)
        {
            Step = step;
            secondsInStep = 0;
            BubbleTextHidden = false;
        }
    }
}

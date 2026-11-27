using System;

namespace CatExpress.Core.Flow
{
    /// <summary>Runs the level-one tutorial from simulation events and caller-supplied elapsed time.</summary>
    public sealed class TutorialFlow
    {
        /// <summary>Target highlighted through the dim. Append new values only.</summary>
        public enum DimKind
        {
            None = 0,
            Train = 1,
            LoopSign = 2
        }

        private readonly int firstTrainId;
        private readonly int lastTrainId;
        private readonly double hintDelaySeconds;
        private readonly double goodJobSeconds;
        private double secondsInStep;

        public TutorialFlow(int firstTrainId, int lastTrainId, double hintDelaySeconds, double goodJobSeconds)
        {
            this.firstTrainId = firstTrainId;
            this.lastTrainId = lastTrainId;
            this.hintDelaySeconds = hintDelaySeconds;
            this.goodJobSeconds = goodJobSeconds;
        }

        public TutorialStep Step { get; private set; }
        public bool IsActive => Step >= TutorialStep.TapTrain && Step <= TutorialStep.GoodJob;
        public bool GameFrozen => Step == TutorialStep.LoopLimit;
        public bool BubbleVisible => IsActive && Step != TutorialStep.Ride && !BubbleTextHidden;
        public bool BubbleTextHidden { get; private set; }
        public bool HintVisible => Step == TutorialStep.LoopLimit && secondsInStep >= hintDelaySeconds;
        public DimKind DimTarget => Step switch
        {
            TutorialStep.TapTrain => DimKind.Train,
            TutorialStep.LoopLimit => DimKind.LoopSign,
            _ => DimKind.None
        };

        public int TargetTrainId => Step switch
        {
            TutorialStep.TapTrain => firstTrainId,
            TutorialStep.TapLastTrain => lastTrainId,
            _ => -1
        };

        public bool HandVisible => Step == TutorialStep.TapTrain || Step == TutorialStep.TapLastTrain;
        public TutorialTaps Taps => Step switch
        {
            TutorialStep.TapTrain or TutorialStep.TapLastTrain => TutorialTaps.OnlyTrain,
            TutorialStep.Ride or TutorialStep.LoopLimit => TutorialTaps.None,
            _ => TutorialTaps.Any
        };

        public int AllowedTrainId => TargetTrainId;
        public bool HidesBoosters => IsActive;
        public bool Finished => Step == TutorialStep.Done;
        public bool ProudPose => Step == TutorialStep.GoodJob;

        public void Begin()
        {
            if (Step == TutorialStep.Inactive)
                Enter(TutorialStep.TapTrain);
        }

        public void TrainDeparted(int id)
        {
            if (Step == TutorialStep.TapTrain && id == firstTrainId)
                Enter(TutorialStep.Ride);
        }

        public void TrainOnLoop(int id)
        {
            if (Step == TutorialStep.Ride && id == firstTrainId)
                Enter(TutorialStep.LoopLimit);
            else if (Step == TutorialStep.TapLastTrain && id == lastTrainId)
                Enter(TutorialStep.GoodJob);
        }

        public void Tap()
        {
            switch (Step)
            {
                case TutorialStep.TapTrain:
                case TutorialStep.TapLastTrain:
                    BubbleTextHidden = true;
                    break;
                case TutorialStep.LoopLimit:
                    Enter(TutorialStep.TapLastTrain);
                    break;
                case TutorialStep.GoodJob:
                    Enter(TutorialStep.Done);
                    break;
            }
        }

        public void Tick(double seconds)
        {
            if (!IsActive || !(seconds > 0))
                return;

            secondsInStep += seconds;
            if (Step == TutorialStep.GoodJob && secondsInStep >= goodJobSeconds)
                Enter(TutorialStep.Done);
        }

        public static int SlotsNeeded(int load, int cap, int carriages) => Math.Max(0, load + carriages - cap);

        private void Enter(TutorialStep step)
        {
            Step = step;
            secondsInStep = 0;
            BubbleTextHidden = false;
        }
    }
}

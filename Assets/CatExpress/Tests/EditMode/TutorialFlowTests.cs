using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class TutorialFlowTests
    {
        private const int FirstTrain = 4;
        private const int LastTrain = 9;
        private const double HintDelay = 2;
        private const double GoodJobDuration = 1.5;

        [Test]
        public void TutorialShowsTheExpectedControlsAndTargetsAtEachStep()
        {
            var flow = CreateFlow();
            AssertState(flow, TutorialStep.Inactive);

            flow.Begin();
            AssertState(flow, TutorialStep.TapTrain, active: true, bubble: true,
                dim: TutorialFlow.DimKind.Train, target: FirstTrain, taps: TutorialTaps.OnlyTrain);

            flow.TrainDeparted(FirstTrain);
            AssertState(flow, TutorialStep.Ride, active: true, taps: TutorialTaps.None);
            flow.Tick(HintDelay);
            Assert.That(flow.HintVisible, Is.False);

            flow.TrainOnLoop(FirstTrain);
            AssertState(flow, TutorialStep.LoopLimit, active: true, frozen: true, bubble: true,
                dim: TutorialFlow.DimKind.LoopSign, taps: TutorialTaps.None);
            flow.Tick(HintDelay - 0.25);
            Assert.That(flow.HintVisible, Is.False);
            flow.Tick(0.25);
            AssertState(flow, TutorialStep.LoopLimit, active: true, frozen: true, bubble: true, hint: true,
                dim: TutorialFlow.DimKind.LoopSign, taps: TutorialTaps.None);

            flow.Tap();
            AssertState(flow, TutorialStep.TapLastTrain, active: true, bubble: true,
                target: LastTrain, taps: TutorialTaps.OnlyTrain);
            flow.TrainDeparted(LastTrain);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.TapLastTrain));
            flow.Tick(GoodJobDuration);
            Assert.That(flow.HintVisible, Is.False);

            flow.TrainOnLoop(LastTrain);
            AssertState(flow, TutorialStep.GoodJob, active: true, bubble: true, proud: true);
            flow.Tick(GoodJobDuration - 0.25);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.GoodJob));
            flow.Tick(0.25);
            AssertState(flow, TutorialStep.Done, finished: true);
        }

        [Test]
        public void ScreenTapsHideTrainDialogueAdvanceTheLoopAndFinishGoodJobEarly()
        {
            var flow = CreateFlow();
            flow.Begin();
            flow.Tap();
            AssertState(flow, TutorialStep.TapTrain, active: true, textHidden: true,
                dim: TutorialFlow.DimKind.Train, target: FirstTrain, taps: TutorialTaps.OnlyTrain);

            flow.Begin();
            Assert.That(flow.BubbleTextHidden, Is.True, "A second Begin must leave the current step intact.");
            flow.TrainDeparted(FirstTrain);
            flow.Tap();
            AssertState(flow, TutorialStep.Ride, active: true, taps: TutorialTaps.None);

            flow.TrainOnLoop(FirstTrain);
            Assert.That(flow.HintVisible, Is.False);
            flow.Tap();
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.TapLastTrain));
            flow.Tap();
            AssertState(flow, TutorialStep.TapLastTrain, active: true, textHidden: true,
                target: LastTrain, taps: TutorialTaps.OnlyTrain);

            flow.TrainOnLoop(LastTrain);
            AssertState(flow, TutorialStep.GoodJob, active: true, bubble: true, proud: true);
            flow.Tap();
            AssertState(flow, TutorialStep.Done, finished: true);
        }

        [Test]
        public void WrongTrainAndOutOfOrderEventsAreIgnored()
        {
            var flow = CreateFlow();
            SendTrainEvents(flow);
            flow.Tap();
            flow.Tick(HintDelay);
            AssertState(flow, TutorialStep.Inactive);

            flow.Begin();
            flow.TrainDeparted(LastTrain);
            flow.TrainOnLoop(FirstTrain);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.TapTrain));

            flow.TrainDeparted(FirstTrain);
            flow.TrainDeparted(FirstTrain);
            flow.TrainOnLoop(LastTrain);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Ride));

            flow.TrainOnLoop(FirstTrain);
            SendTrainEvents(flow);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.LoopLimit));

            flow.Tap();
            flow.TrainOnLoop(FirstTrain);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.TapLastTrain));
            flow.TrainOnLoop(LastTrain);
            SendTrainEvents(flow);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.GoodJob));

            flow.Tap();
            flow.Begin();
            SendTrainEvents(flow);
            flow.Tap();
            flow.Tick(HintDelay);
            AssertState(flow, TutorialStep.Done, finished: true);
        }

        [Test]
        public void NonpositiveTicksDoNotChangeEitherTimer()
        {
            var flow = CreateFlow();
            flow.Begin();
            flow.TrainDeparted(FirstTrain);
            flow.TrainOnLoop(FirstTrain);
            flow.Tick(HintDelay - 0.25);
            flow.Tick(0);
            flow.Tick(-1);
            Assert.That(flow.HintVisible, Is.False);
            flow.Tick(0.25);
            Assert.That(flow.HintVisible, Is.True);

            flow.Tap();
            flow.TrainOnLoop(LastTrain);
            flow.Tick(GoodJobDuration - 0.25);
            flow.Tick(0);
            flow.Tick(-1);
            Assert.That(flow.Finished, Is.False);
            flow.Tick(0.25);
            Assert.That(flow.Finished, Is.True);
        }

        [TestCase(0, 3, 2, 0)]
        [TestCase(1, 3, 2, 0)]
        [TestCase(2, 3, 2, 1)]
        [TestCase(3, 3, 3, 3)]
        [TestCase(3, 3, 0, 0)]
        public void SlotsNeededOnlyGrantsTheShortfall(int load, int cap, int carriages, int expected)
        {
            Assert.That(TutorialFlow.SlotsNeeded(load, cap, carriages), Is.EqualTo(expected));
        }

        private static TutorialFlow CreateFlow() => new TutorialFlow(FirstTrain, LastTrain, HintDelay, GoodJobDuration);

        private static void SendTrainEvents(TutorialFlow flow)
        {
            flow.TrainDeparted(FirstTrain);
            flow.TrainDeparted(LastTrain);
            flow.TrainOnLoop(FirstTrain);
            flow.TrainOnLoop(LastTrain);
        }

        private static void AssertState(TutorialFlow flow, TutorialStep step, bool active = false, bool frozen = false,
            bool bubble = false, bool textHidden = false, bool hint = false, TutorialFlow.DimKind dim = TutorialFlow.DimKind.None,
            int target = -1, TutorialTaps taps = TutorialTaps.Any, bool finished = false, bool proud = false)
        {
            Assert.That(flow.Step, Is.EqualTo(step));
            Assert.That(flow.IsActive, Is.EqualTo(active), nameof(flow.IsActive));
            Assert.That(flow.GameFrozen, Is.EqualTo(frozen), nameof(flow.GameFrozen));
            Assert.That(flow.BubbleVisible, Is.EqualTo(bubble), nameof(flow.BubbleVisible));
            Assert.That(flow.BubbleTextHidden, Is.EqualTo(textHidden), nameof(flow.BubbleTextHidden));
            Assert.That(flow.HintVisible, Is.EqualTo(hint), nameof(flow.HintVisible));
            Assert.That(flow.DimTarget, Is.EqualTo(dim), nameof(flow.DimTarget));
            Assert.That(flow.TargetTrainId, Is.EqualTo(target), nameof(flow.TargetTrainId));
            Assert.That(flow.HandVisible, Is.EqualTo(target != -1), nameof(flow.HandVisible));
            Assert.That(flow.Taps, Is.EqualTo(taps), nameof(flow.Taps));
            Assert.That(flow.AllowedTrainId, Is.EqualTo(target), nameof(flow.AllowedTrainId));
            Assert.That(flow.HidesBoosters, Is.EqualTo(active), nameof(flow.HidesBoosters));
            Assert.That(flow.Finished, Is.EqualTo(finished), nameof(flow.Finished));
            Assert.That(flow.ProudPose, Is.EqualTo(proud), nameof(flow.ProudPose));
        }
    }
}

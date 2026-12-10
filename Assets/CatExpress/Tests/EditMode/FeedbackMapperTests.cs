using CatExpress.Core.Sim;
using CatExpress.Game.Feedback;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>One test per moment of GDD 12.1 and the plan's M4 event map.</summary>
    public class FeedbackMapperTests
    {
        static FeedbackRequest Map(SimEventKind kind, int subject = -1, int other = -1, int value = 0)
        {
            Assert.IsTrue(FeedbackMapper.TryMap(new SimEvent(kind, 10, subject, other, value), out var request), kind + " should map");
            return request;
        }

        [Test]
        public void Gdd12_1_Departure_WhistleSteamBurstClicketyClack()
        {
            var r = Map(SimEventKind.TrainDeparted, subject: 3);
            Assert.AreEqual(CueKeys.Whistle, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.SteamBurst, r.Visuals);
            Assert.AreEqual(HapticMoment.ClicketyClack, r.Haptic);
            Assert.AreEqual(3, r.TrainId);
        }

        [Test]
        public void Gdd12_1_BlockedTap_BrakeWiggleBubblesOnBothTrainsWarning()
        {
            var r = Map(SimEventKind.Toot, subject: 3, other: 5);
            Assert.AreEqual(CueKeys.Brake, r.SoundKey);
            Assert.AreEqual(
                FeedbackVisuals.WiggleTrain | FeedbackVisuals.BubbleToot | FeedbackVisuals.BubbleBlocker | FeedbackVisuals.WiggleBlocker,
                r.Visuals);
            Assert.AreEqual(HapticMoment.Warning, r.Haptic);
            Assert.AreEqual(3, r.TrainId);
            Assert.AreEqual(5, r.BlockerId, "the blocker comes from SimEvent.Other");
        }

        [Test]
        public void Gdd12_1_NoRoom_BrakeWiggleMeterAndLoopFlashWarning()
        {
            var r = Map(SimEventKind.NoRoom, subject: 2);
            Assert.AreEqual(CueKeys.Brake, r.SoundKey);
            Assert.AreEqual(
                FeedbackVisuals.WiggleTrain | FeedbackVisuals.FlashMeterRed | FeedbackVisuals.FlashLoopRed,
                r.Visuals);
            Assert.AreEqual(0, (int)(r.Visuals & FeedbackVisuals.BubbleNoRoom));
            Assert.AreEqual(HapticMoment.Warning, r.Haptic);
            Assert.AreEqual(2, r.TrainId);
            Assert.AreEqual(-1, r.BlockerId);
        }

        [Test]
        public void PrototypeParity_CraneLift_PlaysTheDepartureWhistleOnly()
        {
            var r = Map(SimEventKind.CraneLifted, subject: 2);
            Assert.AreEqual(CueKeys.Whistle, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.None, r.Haptic);
            Assert.AreEqual(2, r.TrainId);
        }

        [Test]
        public void PrototypeParity_ExtraLoopBooster_PlaysTheBellOnly()
        {
            var r = Map(SimEventKind.LoopExtended, value: 12);
            Assert.AreEqual(CueKeys.Bell, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.None, r.Haptic);
        }

        [Test]
        public void StationBellUsed_PlaysTheBellWithLightHaptic()
        {
            var r = Map(SimEventKind.StationBellUsed, subject: 2);
            Assert.AreEqual(CueKeys.Bell, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.LightClick, r.Haptic);
        }

        [Test]
        public void Gdd12_1_EmergingFromPortal_ChuffClicketyClack()
        {
            var r = Map(SimEventKind.TrainEmerged, subject: 1);
            Assert.AreEqual(CueKeys.Chuff, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.ClicketyClack, r.Haptic);
        }

        [Test]
        public void Gdd12_1_JoiningLoop_ClackLightClick()
        {
            var r = Map(SimEventKind.TrainOnLoop, subject: 1);
            Assert.AreEqual(CueKeys.Clack, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.LightClick, r.Haptic);
        }

        [Test]
        public void Gdd12_1_CatHops_MewAndMew2AlternateByPlatformSlotWithSoftHaptic()
        {
            var keys = new string[4];
            for (var slot = 0; slot < keys.Length; slot++)
            {
                var r = Map(SimEventKind.CatHopped, subject: 4, other: 1, value: slot);
                keys[slot] = r.SoundKey;
                Assert.AreEqual(FeedbackVisuals.None, r.Visuals, "the hop arc is drawn from sim state");
                Assert.AreEqual(HapticMoment.Soft, r.Haptic);
                Assert.AreEqual(4, r.TrainId);
                Assert.AreEqual(1, r.StationIndex);
            }

            CollectionAssert.AreEqual(new[] { CueKeys.Mew, CueKeys.Mew2, CueKeys.Mew, CueKeys.Mew2 }, keys);
        }

        [Test]
        public void Gdd12_1_CatLands_TwoSparklesAndNoSoundOrHaptic()
        {
            var r = Map(SimEventKind.CatLanded, subject: 1, other: 4, value: 2);
            Assert.IsNull(r.SoundKey);
            Assert.IsFalse(r.HasSound);
            Assert.AreEqual(FeedbackVisuals.SparklesLanding, r.Visuals);
            Assert.AreEqual(HapticMoment.None, r.Haptic);
            Assert.AreEqual(1, r.StationIndex);
            Assert.AreEqual(4, r.TrainId);
        }

        [Test]
        public void Gdd12_1_StationDone_BellSparklesThanksSignMedium()
        {
            var r = Map(SimEventKind.StationDone, subject: 2);
            Assert.AreEqual(CueKeys.Bell, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.SparklesStation | FeedbackVisuals.StationThanks, r.Visuals);
            Assert.AreEqual(HapticMoment.Medium, r.Haptic);
            Assert.AreEqual(2, r.StationIndex);
        }

        [Test]
        public void Gdd12_1_GoingHome_HomeSoundOnly()
        {
            var r = Map(SimEventKind.TrainHome, subject: 1);
            Assert.AreEqual(CueKeys.Home, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.None, r.Haptic);
        }

        [Test]
        public void Gdd12_1_Win_WinSoundSuccessHaptic()
        {
            var r = Map(SimEventKind.Won);
            Assert.AreEqual(CueKeys.Win, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
            Assert.AreEqual(HapticMoment.Success, r.Haptic);
        }

        [Test]
        public void Gdd12_1_OutOfMoves_JamLoopFlashFailureHaptic()
        {
            var r = Map(SimEventKind.OutOfMoves);
            Assert.AreEqual(CueKeys.Jam, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.FlashLoopRed, r.Visuals);
            Assert.AreEqual(HapticMoment.Failure, r.Haptic);
        }

        [Test]
        public void Gdd12_1_EventsWithoutFeedback_AreNotMapped()
        {
            foreach (var kind in new[]
            {
                SimEventKind.TrainInTunnel, SimEventKind.StationOpened, SimEventKind.StationClosed, SimEventKind.TrainGone,
                SimEventKind.StuckHint, SimEventKind.CraneArmed, SimEventKind.Hint, SimEventKind.TreatArmed, SimEventKind.TreatUsed,
            })
            {
                Assert.IsFalse(FeedbackMapper.TryMap(new SimEvent(kind, 0, 0), out _), kind + " has no feedback");
            }
        }

        [Test]
        public void EveryMappedSoundKeyIsAKnownCue()
        {
            foreach (SimEventKind kind in System.Enum.GetValues(typeof(SimEventKind)))
            {
                for (var value = 0; value < 2; value++)
                {
                    if (FeedbackMapper.TryMap(new SimEvent(kind, 0, 0, 0, value), out var r) && r.HasSound)
                        CollectionAssert.Contains(CueKeys.All, r.SoundKey, kind.ToString());
                }
            }
        }

        [Test]
        public void LockedTap_JigglesTheLockOnly()
        {
            var r = Map(SimEventKind.TrainLocked, subject: 2, other: 0);
            Assert.AreEqual(CueKeys.LockedTap, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.JiggleLock, r.Visuals);
            Assert.AreEqual(HapticMoment.Warning, r.Haptic);
            Assert.AreEqual(2, r.TrainId);
        }

        [Test]
        public void Unlock_PlaysTheKeyFlightCue()
        {
            var r = Map(SimEventKind.TrainUnlocked, subject: 2, other: 0);
            Assert.AreEqual(CueKeys.KeyFly, r.SoundKey);
            Assert.AreEqual(FeedbackVisuals.None, r.Visuals);
        }

        [Test]
        public void MappingIsPure_TheSameEventGivesTheSameRequest()
        {
            var e = new SimEvent(SimEventKind.CatHopped, 7, 2, 1, 3);
            FeedbackMapper.TryMap(e, out var a);
            FeedbackMapper.TryMap(e, out var b);
            Assert.AreEqual(a.SoundKey, b.SoundKey);
            Assert.AreEqual(a.Visuals, b.Visuals);
            Assert.AreEqual(a.Haptic, b.Haptic);
            Assert.AreEqual(a.StationIndex, b.StationIndex);
        }
    }
}

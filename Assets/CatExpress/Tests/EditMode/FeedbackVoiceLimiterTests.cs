using CatExpress.Game.Feedback;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>Voice limits and cooldowns (plan M4: up to 3 sim ticks per rendered frame, so limits apply per frame).</summary>
    public class FeedbackVoiceLimiterTests
    {
        [Test]
        public void FamilyLimit_AppliesPerFrame_ThreeTickBurst()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("mew", "cat", 2, 0, 1.0));
            Assert.IsTrue(limiter.TryAcquire("mew2", "cat", 2, 0, 1.0));
            Assert.IsFalse(limiter.TryAcquire("mew", "cat", 2, 0, 1.0), "third cat in one frame is dropped");
        }

        [Test]
        public void NextFrame_ResetsTheFamilyCount()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("bell", "result", 1, 0, 1.0));
            Assert.IsFalse(limiter.TryAcquire("win", "result", 1, 0, 1.0));
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("win", "result", 1, 0, 1.016));
        }

        [Test]
        public void Families_AreIndependent()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("bell", "result", 1, 0, 1.0));
            Assert.IsTrue(limiter.TryAcquire("mew", "cat", 1, 0, 1.0));
            Assert.IsTrue(limiter.TryAcquire("whistle", "train", 1, 0, 1.0));
        }

        [Test]
        public void Cooldown_BlocksTheSameCueUntilItHasPassed()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 3, 0.05, 1.0));
            limiter.BeginFrame();
            Assert.IsFalse(limiter.TryAcquire("clack", "train", 3, 0.05, 1.03));
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 3, 0.05, 1.05));
        }

        [Test]
        public void Cooldown_InOneFrameBlocksASecondPlayOfTheSameCue()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 3, 0.05, 1.0));
            Assert.IsFalse(limiter.TryAcquire("clack", "train", 3, 0.05, 1.0));
        }

        [Test]
        public void Cooldown_IsPerCue_AnotherCueOfTheFamilyIsNotBlocked()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 3, 0.05, 1.0));
            Assert.IsTrue(limiter.TryAcquire("chuff", "train", 3, 0.05, 1.0));
        }

        [Test]
        public void ARefusedCue_DoesNotUseAVoiceOrRestartItsCooldown()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 1, 0.1, 1.0));
            Assert.IsFalse(limiter.TryAcquire("clack", "train", 1, 0.1, 1.05));
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 1, 0.1, 1.1), "cooldown counts from the last accepted play");
        }

        [Test]
        public void Reset_ForgetsCooldownsAndCounts()
        {
            var limiter = new CueVoiceLimiter();
            limiter.BeginFrame();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 1, 10, 1.0));
            limiter.Reset();
            Assert.IsTrue(limiter.TryAcquire("clack", "train", 1, 10, 1.0));
        }
    }
}

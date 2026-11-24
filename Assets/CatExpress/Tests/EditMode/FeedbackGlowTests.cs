using CatExpress.Game.Feedback;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>GDD 12.1 "Loop filling" (green, amber, red; pulse when full) and the red flashes.</summary>
    public class FeedbackGlowTests
    {
        const float Amber = 0.7f;

        [TestCase(0, 10, LoopBand.Green)]
        [TestCase(7, 10, LoopBand.Green)]
        [TestCase(8, 10, LoopBand.Amber)]
        [TestCase(9, 10, LoopBand.Amber)]
        [TestCase(10, 10, LoopBand.Red)]
        [TestCase(12, 10, LoopBand.Red)]
        [TestCase(0, 0, LoopBand.Green)]
        public void Gdd12_1_LoopFilling_GoesGreenAmberRed(int load, int capacity, LoopBand expected)
        {
            Assert.AreEqual(expected, LoopGlowMath.Band(load, capacity, Amber));
        }

        [Test]
        public void Gdd12_1_LoopFilling_GlowIsOffWhenEmptyAndPulsesOnlyWhenFull()
        {
            Assert.AreEqual(0f, LoopGlowMath.GlowAlpha(0, 10, 1f, 0.18f, 0.4f, 0.25f));
            Assert.AreEqual(0.18f + 0.4f * 0.5f, LoopGlowMath.GlowAlpha(5, 10, 1f, 0.18f, 0.4f, 0.25f), 1e-6f, "no pulse below full");
            Assert.AreEqual(0.18f + 0.4f + 0.25f, LoopGlowMath.GlowAlpha(10, 10, 1f, 0.18f, 0.4f, 0.25f), 1e-6f);
            Assert.AreEqual(0.18f + 0.4f, LoopGlowMath.GlowAlpha(10, 10, 0f, 0.18f, 0.4f, 0.25f), 1e-6f);
        }

        [Test]
        public void Gdd12_1_AFlashRaisesTheGlowAlphaButNeverLowersIt()
        {
            Assert.AreEqual(0.3f, LoopGlowMath.FlashedAlpha(0f, 0.6f, 0.5f), 1e-6f, "an empty loop still flashes");
            Assert.AreEqual(0.58f, LoopGlowMath.FlashedAlpha(0.58f, 0.6f, 0.5f), 1e-6f, "the fill glow is already stronger");
            Assert.AreEqual(0.5f, LoopGlowMath.FlashedAlpha(0f, 1f, 0.5f), 1e-6f);
            Assert.AreEqual(0.4f, LoopGlowMath.FlashedAlpha(0.4f, 0f, 0.5f), 1e-6f, "no flash, no change");
            Assert.AreEqual(0.5f, LoopGlowMath.FlashedAlpha(0f, 3f, 0.5f), 1e-6f, "the flash is clamped to 1");
            Assert.AreEqual(0f, LoopGlowMath.FlashedAlpha(0f, -1f, 0.5f), 1e-6f, "a negative flash is ignored");
        }

        [Test]
        public void PulseCyclesOnceEveryPeriodBetween0And1()
        {
            Assert.AreEqual(0.5f, LoopGlowMath.Pulse(0f, 1f), 1e-5f);
            Assert.AreEqual(1f, LoopGlowMath.Pulse(0.25f, 1f), 1e-5f);
            Assert.AreEqual(0f, LoopGlowMath.Pulse(0.75f, 1f), 1e-5f);
            Assert.AreEqual(LoopGlowMath.Pulse(0.1f, 1f), LoopGlowMath.Pulse(1.1f, 1f), 1e-4f);
            Assert.AreEqual(LoopGlowMath.Pulse(0.1f, 2f), LoopGlowMath.Pulse(2.1f, 2f), 1e-4f);
        }

        [Test]
        public void MeterOutline_ShowsWhenFullOrFlashing()
        {
            Assert.AreEqual(0f, LoopGlowMath.MeterOutlineAlpha(false, 1f, 0f, 0.4f, 0.6f));
            Assert.AreEqual(0.4f, LoopGlowMath.MeterOutlineAlpha(true, 0f, 0f, 0.4f, 0.6f), 1e-6f);
            Assert.AreEqual(1f, LoopGlowMath.MeterOutlineAlpha(true, 1f, 0f, 0.4f, 0.6f), 1e-6f);
            Assert.AreEqual(0.9f, LoopGlowMath.MeterOutlineAlpha(false, 1f, 0.9f, 0.4f, 0.6f), 1e-6f, "a flash without a full loop ignores the pulse");
            Assert.AreEqual(0.4f, LoopGlowMath.MeterOutlineAlpha(false, 1f, 0.1f, 0.4f, 0.6f), 1e-6f);
        }

        [Test]
        public void Flash_FadesLinearlyToZero()
        {
            var flash = new FlashState();
            flash.Trigger(0.6f);
            flash.Advance(0.5f, 0.8f);
            Assert.AreEqual(0.2f, flash.Value, 1e-6f);
            flash.Advance(1f, 0.8f);
            Assert.AreEqual(0f, flash.Value);
        }

        [Test]
        public void Flash_AWeakerTriggerDoesNotCutAStrongerFlashShort()
        {
            var flash = new FlashState();
            flash.Trigger(1f);
            flash.Trigger(0.6f);
            Assert.AreEqual(1f, flash.Value);
            flash.Clear();
            Assert.AreEqual(0f, flash.Value);
        }
    }
}

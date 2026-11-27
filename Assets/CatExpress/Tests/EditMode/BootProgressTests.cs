using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class BootProgressTests
    {
        [TestCase(0.45f, 3f, 2f, 0.5f)]
        [TestCase(0.9f, 1f, 4f, 0.25f)]
        [TestCase(0.9f, 2f, 2f, 1f)]
        [TestCase(0.45f, 0f, 0f, 0.5f)]
        [TestCase(2f, 3f, 2f, 1f)]
        [TestCase(-0.5f, 1f, 2f, 0f)]
        [TestCase(0.9f, -1f, 2f, 0f)]
        public void TargetUsesTheSlowerOfPreloadAndMinimumTime(float load, float elapsed, float minimum, float expected)
        {
            Assert.That(BootProgress.Target(load, elapsed, minimum), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(0.25f, 0.9f, 0.5f, 0.5f, 0.5f)]
        [TestCase(0.25f, 0.4f, 0.5f, 1f, 0.4f)]
        [TestCase(0.75f, 0.25f, 1f, 1f, 0.75f)]
        [TestCase(-1f, 2f, 2f, 1f, 1f)]
        [TestCase(2f, -1f, 2f, 1f, 1f)]
        [TestCase(-1f, -1f, 2f, 1f, 0f)]
        [TestCase(0.25f, 1f, -1f, 1f, 0.25f)]
        [TestCase(0.25f, 1f, 1f, 0f, 0.25f)]
        public void StepClampsAndNeverMovesBackOrExceedsTheSpeedCap(float shown, float target, float seconds,
            float speed, float expected)
        {
            Assert.That(BootProgress.Step(shown, target, seconds, speed), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(false, 1f, 1f, false)]
        [TestCase(true, 1f, 0f, true)]
        [TestCase(true, 0.8f, 0.59f, false)]
        [TestCase(true, 0.8f, 0.6f, true)]
        [TestCase(true, 0.8f, 0.61f, true)]
        public void ActivationRequiresPreloadAndEitherArrivalOrTheWaitCap(bool ready, float shown, float waited, bool expected)
        {
            Assert.That(BootProgress.CanActivate(ready, shown, waited, 0.6f), Is.EqualTo(expected));
        }
    }
}

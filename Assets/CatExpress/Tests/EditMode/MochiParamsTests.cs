using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class MochiParamsTests
    {
        [TestCase(-3f, 12, 0)]
        [TestCase(0f, 12, 0)]
        [TestCase(2.49f, 12, 2)]
        [TestCase(2.5f, 12, 3)]
        [TestCase(2.51f, 12, 3)]
        [TestCase(11f, 12, 11)]
        [TestCase(19f, 12, 11)]
        [TestCase(19f, 4, 3)]
        [TestCase(19f, 1, 0)]
        public void ExpressionRoundsHalfUpAndClampsToAtlas(float raw, int cells, int expected)
        {
            Assert.That(MochiParams.ExpressionIndex(raw, cells), Is.EqualTo(expected));
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(0.25f, 0.25f)]
        [TestCase(1.5f, 1f)]
        public void PopperScaleClampsToUnitRange(float raw, float expected)
        {
            Assert.That(MochiParams.PopperScale(raw), Is.EqualTo(expected));
        }

        [Test]
        public void BurstStartsEachTimeTheChannelCrossesFromNegativeToZero()
        {
            Assert.That(MochiParams.BurstStarted(-1f, -1f), Is.False);
            Assert.That(MochiParams.BurstStarted(-1f, 0f), Is.True);
            Assert.That(MochiParams.BurstStarted(0f, 0.5f), Is.False);
            Assert.That(MochiParams.BurstStarted(0.5f, -1f), Is.False);
            Assert.That(MochiParams.BurstStarted(-1f, 0f), Is.True);
            Assert.That(MochiParams.BurstStarted(-1f, 0.5f), Is.True);
        }

        [TestCase(0, false, 2f)]
        [TestCase(0, true, -2f)]
        [TestCase(1, false, -3f)]
        [TestCase(1, true, 3f)]
        [TestCase(2, false, 5f)]
        [TestCase(2, true, -5f)]
        public void ComponentSelectsAndOptionallyNegatesAnAxis(int axis, bool flip, float expected)
        {
            Assert.That(MochiParams.Component(new Vector3(2f, -3f, 5f), axis, flip), Is.EqualTo(expected));
        }
    }
}

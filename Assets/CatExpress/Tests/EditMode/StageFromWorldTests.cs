using CatExpress.Core.Layout;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class StageFromWorldTests
    {
        [Test]
        public void StagePointsRoundTripAcrossTheBoardAtDifferentHeights()
        {
            const double tolerance = 0.0001;
            foreach (var x in new[] { -24.5, 0.0, ReferenceLayout.StageWidth / 2, ReferenceLayout.StageWidth, ReferenceLayout.StageWidth + 18.25 })
            foreach (var y in new[] { -16.25, 0.0, ReferenceLayout.StageHeight / 2, ReferenceLayout.StageHeight, ReferenceLayout.StageHeight + 24.5 })
            foreach (var height in new[] { -0.25f, 0f, 0.87f })
            {
                var (stageX, stageY) = BoardProjection.StageFromWorld(BoardProjection.World(x, y, height));
                Assert.That(stageX, Is.EqualTo(x).Within(tolerance), $"X for ({x}, {y}, {height})");
                Assert.That(stageY, Is.EqualTo(y).Within(tolerance), $"Y for ({x}, {y}, {height})");
            }
        }

        [Test]
        public void StageCentreIsAtTheBoardPlaneOriginRegardlessOfHeight()
        {
            const float height = 0.87f;
            var centreX = ReferenceLayout.StageWidth / 2;
            var centreY = ReferenceLayout.StageHeight / 2;
            var world = BoardProjection.World(centreX, centreY, height);
            Assert.That(world, Is.EqualTo(new Vector3(0f, height, 0f)));
            Assert.That(BoardProjection.StageFromWorld(world), Is.EqualTo((centreX, centreY)));
        }
    }
}

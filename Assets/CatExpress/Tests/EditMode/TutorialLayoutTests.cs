using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class TutorialLayoutTests
    {
        [TestCase(450, 200, true)]
        [TestCase(150, 200, false)]
        [TestCase(200, 200, true)]
        public void MochiPointsUpAtOrAboveTheBubble(double targetY, double bubbleY, bool expected)
        {
            Assert.That(TutorialLayout.PointUp(targetY, bubbleY), Is.EqualTo(expected));
        }
    }
}

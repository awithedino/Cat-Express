using CatExpress.Core.Flow;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>The debug cheat panel's level resolver.</summary>
    public sealed class LevelJumpTests
    {
        private static readonly string[] Ids = { "lvl-0017", "lvl-0018", "lvl-0027", "lvl-0128" };

        [Test]
        public void ANumberIsThePlaylistPosition()
        {
            Assert.That(LevelJump.TryResolve(" 3 ", Ids, out var index, out _), Is.True);
            Assert.That(index, Is.EqualTo(2));
        }

        [TestCase("0")]
        [TestCase("5")]
        [TestCase("-1")]
        public void ANumberOutsideThePlaylistIsRefused(string text)
        {
            Assert.That(LevelJump.TryResolve(text, Ids, out var index, out var error), Is.False);
            Assert.That(index, Is.EqualTo(-1));
            Assert.That(error, Is.Not.Null);
        }

        [Test]
        public void DigitsWithALeadingZeroAreAPartOfAnIdNotANumber()
        {
            Assert.That(LevelJump.IsNumber("12", out var number), Is.True);
            Assert.That(number, Is.EqualTo(12));
            Assert.That(LevelJump.IsNumber("0019", out _), Is.False);
            Assert.That(LevelJump.IsNumber("-1", out _), Is.True);
            Assert.That(LevelJump.TryResolve("0018", Ids, out var index, out _), Is.True);
            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void AnExactIdWinsEvenWhenItIsAlsoAPartOfAnother()
        {
            Assert.That(LevelJump.TryResolve("LVL-0018", Ids, out var index, out _), Is.True);
            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void AUniquePartOfAnIdResolves()
        {
            Assert.That(LevelJump.TryResolve("0128", Ids, out var index, out _), Is.True);
            Assert.That(index, Is.EqualTo(3));
        }

        [Test]
        public void ASharedPartIsAmbiguousAndAnUnknownPartIsRefused()
        {
            Assert.That(LevelJump.TryResolve("lvl", Ids, out _, out var many), Is.False);
            StringAssert.Contains("4 levels", many);
            Assert.That(LevelJump.TryResolve("zzz", Ids, out _, out var none), Is.False);
            StringAssert.Contains("No level", none);
            Assert.That(LevelJump.TryResolve("", Ids, out _, out var empty), Is.False);
            Assert.That(empty, Is.Not.Null);
        }

        [Test]
        public void FilterNeedsEveryWord()
        {
            Assert.That(LevelJump.Filter(Ids, "lvl 00"), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(LevelJump.Filter(Ids, "lvl 17"), Is.EqualTo(new[] { 0 }));
            Assert.That(LevelJump.Filter(Ids, null), Has.Count.EqualTo(4));
        }

        [Test]
        public void StepsStopAtBothEnds()
        {
            Assert.That(LevelJump.Step(2, -10, 20), Is.EqualTo(0));
            Assert.That(LevelJump.Step(15, 10, 20), Is.EqualTo(19));
            Assert.That(LevelJump.Step(5, 1, 20), Is.EqualTo(6));
            Assert.That(LevelJump.Step(0, 1, 0), Is.EqualTo(0));
        }
    }
}

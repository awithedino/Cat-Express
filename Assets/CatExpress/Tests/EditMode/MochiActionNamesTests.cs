using System;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class MochiActionNamesTests
    {
        [Test]
        public void AllActionsHaveDistinctNonEmptyStateNames()
        {
            var actions = (MochiAction[])Enum.GetValues(typeof(MochiAction));
            var names = Array.ConvertAll(actions, MochiActionNames.GetName);

            Assert.That(names, Is.All.Not.Empty);
            Assert.That(names, Is.Unique);
        }

        [TestCase(MochiAction.TalkPointUpRight, "Guide - Talk and point up-right")]
        [TestCase(MochiAction.TalkPointDownRight, "Guide - Talk and point down-right")]
        [TestCase(MochiAction.WinPaperPopper, "Win - Paper popper")]
        [TestCase(MochiAction.LoseSitAndCry, "Lose - Sit and cry")]
        [TestCase(MochiAction.ReviveCoverMouth, "Revive - Cover mouth")]
        [TestCase(MochiAction.ToastProudHands, "Toast - Proud hands on hips")]
        public void StateNameMatchesTheAnimator(MochiAction action, string expected)
        {
            Assert.That(MochiActionNames.GetName(action), Is.EqualTo(expected));
        }
    }
}

using System;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class PaletteBakeMathTests
    {
        private delegate Color32 BakePixel(Color32 mask, Color red, Color green, Color blue, Color neutral,
            Color linework, int neutralTolerance, int lineworkCutoff, float valuePower);

        private BakePixel bake;

        [SetUp]
        public void LoadEditorMath()
        {
            // Keep the test assembly independent from the Editor tooling assembly.
            var type = Type.GetType("CatExpress.EditorTools.Art.PaletteBakeMath, CatExpress.Editor", true);
            bake = (BakePixel)type.GetMethod("Apply").CreateDelegate(typeof(BakePixel));
        }

        [TestCase(255, 0, 0)]
        [TestCase(0, 255, 0)]
        [TestCase(0, 0, 255)]
        public void FullMaskCoverageUsesItsPaletteColor(int r, int g, int b)
        {
            var result = Map(new Color32((byte)r, (byte)g, (byte)b, 91));
            Assert.That(result, Is.EqualTo(new Color32((byte)r, (byte)g, (byte)b, 91)));
        }

        [Test]
        public void AntiAliasedBoundaryMixesBothColorsAtFullCoverageInLinearLight()
        {
            var result = Map(new Color32(127, 128, 0, 255));
            Assert.That(result.r, Is.EqualTo(187).Within(1));
            Assert.That(result.g, Is.EqualTo(188).Within(1));
            Assert.That(result.b, Is.Zero);
        }

        [Test]
        public void NearNeutralDetailUsesTheNeutralColor()
        {
            var result = Map(new Color32(126, 128, 127, 255));
            Assert.That(result, Is.EqualTo(new Color32(128, 128, 128, 255)));
        }

        [Test]
        public void DarkPassesPreserveInkAndOriginalAlpha()
        {
            var result = bake(new Color32(5, 1, 0, 32), Color.red, Color.green, Color.blue, Color.white,
                ((Color)new Color32(28, 19, 30, 255)).linear, 3, 9, 1);
            Assert.That(result, Is.EqualTo(new Color32(28, 19, 30, 32)));
        }

        [Test]
        public void ValueCurveCanLiftDarkChromaticDetailWithoutChangingItsHue()
        {
            var dark = new Color32(130, 0, 0, 255);
            var normal = Map(dark);
            var lifted = bake(dark, Color.red, Color.green, Color.blue, Color.white, Color.black, 3, 0, 0.5f);
            Assert.That(normal.r, Is.EqualTo(130));
            Assert.That(lifted.r, Is.GreaterThan(normal.r));
            Assert.That(lifted.g, Is.Zero);
            Assert.That(lifted.b, Is.Zero);
        }

        [TestCase(1f, 1f)]
        [TestCase(0f, 0.7f)]
        [TestCase(-1f, 0.45f)]
        public void TrainRoofSideAndUndersideUseTheAuthoredGrayLadder(float up, float gray)
        {
            var type = Type.GetType("CatExpress.EditorTools.Art.TrainNormalPaletteBake, CatExpress.Editor", true);
            var tone = (Func<float, float, float, float>)type.GetMethod("GrayForUp").CreateDelegate(typeof(Func<float, float, float, float>));
            Assert.That(tone(up, 0.7f, 0.45f), Is.EqualTo(gray).Within(0.001f));
        }

        private Color32 Map(Color32 mask) => bake(mask, Color.red, Color.green, Color.blue, Color.white,
            Color.black, 3, 0, 1);
    }
}

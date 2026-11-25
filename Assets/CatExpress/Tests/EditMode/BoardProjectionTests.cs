using System.Text.RegularExpressions;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class BoardProjectionTests
    {
        [TestCase(9f / 16)]
        [TestCase(9f / 19.5f)]
        [TestCase(9f / 21)]
        [TestCase(4f / 3)]
        public void Gdd11_2_CameraFitsReferenceWidthInsideCenteredColumn(float aspect)
        {
            var column = Mathf.Min(aspect, BoardProjection.ColumnAspect);
            var config = AssetDatabase.LoadAssetAtPath<CameraLayoutConfig>("Assets/CatExpress/Data/Config/CameraLayout.asset");
            Assert.That(config.IsValid, Is.True);
            var halfHeight = config.SizeFor(aspect);
            Assert.That(2 * halfHeight * column, Is.GreaterThan(ReferenceLayout.StageWidth * BoardProjection.WorldUnitsPerPixel));
            Assert.That(2 * halfHeight, Is.GreaterThan(ReferenceLayout.StageHeight * BoardProjection.WorldUnitsPerPixel));
        }

        [Test]
        public void Gdd11_2_HudStaysInTheCenteredColumnAndBelowTheNotch()
        {
            var size = new Vector2Int(1200, 900);
            var anchors = BoardProjection.SafeColumnAnchors(Rect.MinMaxRect(30, 20, 1200, 850), size);
            Assert.That(anchors.xMin, Is.EqualTo(0.26f).Within(0.00001f));
            Assert.That(anchors.xMax, Is.EqualTo(0.74f).Within(0.00001f));
            Assert.That(anchors.yMin, Is.EqualTo(20f / 900f).Within(0.00001f));
            Assert.That(anchors.yMax, Is.EqualTo(850f / 900f).Within(0.00001f));
        }

        [Test]
        public void Gdd11_2_FrameFollowsTheSafeAreaAndTheAnchorLandsWhereAsked()
        {
            var size = new Vector2Int(1080, 2400);
            var frame = BoardProjection.FrameFor(Rect.MinMaxRect(0, 96, 1080, 2280), size);
            Assert.That(frame.Bottom, Is.EqualTo(96f / 2400f).Within(0.00001f));
            Assert.That(frame.Height, Is.EqualTo(2184f / 2400f).Within(0.00001f));
            Assert.That(frame.Aspect, Is.EqualTo(1080f / 2184f).Within(0.00001f));

            foreach (var orthographicSize in new[] { 4f, 4.7f, 5.6f })
            {
                foreach (var viewportY in new[] { 0.05f, 0.2f })
                {
                    const float anchorAlongUp = 3.1f;
                    var shift = BoardProjection.AnchorShift(anchorAlongUp, orthographicSize, viewportY);
                    var landed = 0.5f + (anchorAlongUp - shift) / (2f * orthographicSize);
                    Assert.That(landed, Is.EqualTo(viewportY).Within(0.00001f));
                }
            }
        }

        [TestCase("pitch", 30f, TestName = "CameraLayout_PitchTooLow_IsInvalid")]
        [TestCase("pitch", 85f, TestName = "CameraLayout_PitchTooHigh_IsInvalid")]
        [TestCase("distance", 0.5f, TestName = "CameraLayout_DistanceBelowOne_IsInvalid")]
        [TestCase("pickHeight", 1.5f, TestName = "CameraLayout_PickHeightAboveOne_IsInvalid")]
        [TestCase("bottomViewport", -0.1f, TestName = "CameraLayout_NegativeBottomViewport_IsInvalid")]
        [TestCase("bottomViewport", 0.5f, TestName = "CameraLayout_BottomViewportAboveLimit_IsInvalid")]
        public void CameraLayoutRejectsOutOfRangeValues(string field, float value)
        {
            var config = ScriptableObject.CreateInstance<CameraLayoutConfig>();
            try
            {
                var serialized = new SerializedObject(config);
                Assert.That(config.IsValid, Is.True, "the defaults are valid");
                serialized.FindProperty(field).floatValue = value;
                LogAssert.Expect(LogType.Error, new Regex("needs finite camera values"));
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(config.IsValid, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [TestCase(1)]
        [TestCase(8)]
        public void Gdd10_CellCentresRoundTripAndBorderOutsideIsIgnored(int number)
        {
            var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/CatExpress/Data/LevelDatabase.asset");
            var level = database.Load(number - 1).Def;
            var layout = ReferenceLayout.ComputePaired(level);
            for (var y = 0; y < level.H; y++)
            {
                for (var x = 0; x < level.W; x++)
                {
                    var centre = layout.CellCentre(x, y);
                    Assert.That(BoardProjection.TryCell(BoardProjection.World(centre.X, centre.Y), layout, level, out var cell));
                    Assert.That(cell, Is.EqualTo(new Cell(x, y)));
                }
            }

            Assert.That(BoardProjection.TryCell(BoardProjection.World(layout.OriginX - 1, layout.OriginY), layout, level, out _), Is.False);
            Assert.That(BoardProjection.TryCell(BoardProjection.World(layout.OriginX + layout.Cs * level.W + 1, layout.OriginY),
                layout, level, out _), Is.False);
        }
    }
}

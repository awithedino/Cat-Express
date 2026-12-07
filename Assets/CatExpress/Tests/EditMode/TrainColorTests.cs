using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>
    /// The five coat colours must stay tellable apart and readable against the board (GDD 3.3), and each coat has one emblem.
    /// The thresholds are acceptance limits for Ari's current palette, not game tuning: a palette edit that breaks one should fail here.
    /// </summary>
    public class TrainColorTests
    {
        private const string BoardPrefab = "Assets/CatExpress/Prefabs/Game/Board.prefab";
        private const string StationPrefab = "Assets/CatExpress/Prefabs/Game/Station.prefab";
        private const double MaxSignAgainstRoof = 6;
        private const int Loop = 0;
        private const int Yard = 1;
        // Greys of the baked train ladder (up-facing paint 1.0, sides, underside), as the sRGB texture holds them.
        private const double RoofGrey = 1.0;
        private const double SideGrey = 0.70;
        private const double SkirtGrey = 0.45;
        private const double MinCoatSeparation = 30;
        private const double MinRoofAgainstFloor = 20;
        private const double MinLadderStep = 8;
        private const double MinDarkestTone = 8;

        private static (double R, double G, double B)[] Palette;
        private static (double R, double G, double B)[] Floors;

        [OneTimeSetUp]
        public void LoadBoardColors()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefab);
            Assert.That(prefab, Is.Not.Null, BoardPrefab);
            var board = new SerializedObject(prefab.GetComponent<BoardView>());
            Palette = ReadColors(board.FindProperty("palette"));
            Floors = ReadColors(board.FindProperty("surfaceColors"));
            Assert.That(Palette, Has.Length.EqualTo(5), "five coats");
            Assert.That(Floors.Length, Is.GreaterThanOrEqualTo(2), "loop and yard floors");
        }

        private static (double, double, double)[] ReadColors(SerializedProperty list)
        {
            var colors = new List<(double, double, double)>();
            for (var i = 0; i < list.arraySize; i++)
            {
                var color = list.GetArrayElementAtIndex(i).colorValue;
                colors.Add((color.r, color.g, color.b));
            }

            return colors.ToArray();
        }

        [Test]
        public void ColorMetrics_KnownValues()
        {
            Assert.AreEqual(100, ColorMetrics.Lightness(1, 1, 1), 1e-3);
            Assert.AreEqual(0, ColorMetrics.Lightness(0, 0, 0), 1e-6);
            Assert.AreEqual(53.39, ColorMetrics.Lightness(0.5, 0.5, 0.5), 0.01);
            Assert.AreEqual(100, ColorMetrics.DeltaE76((1, 1, 1), (0, 0, 0)), 1e-3);
            Assert.AreEqual(0, ColorMetrics.DeltaE76((0.2, 0.4, 0.6), (0.2, 0.4, 0.6)), 1e-9);
        }

        [Test]
        public void ColorMetrics_ShadeWithGreyOneIsTheTintItself()
        {
            var (r, g, b) = ColorMetrics.Shade((0.6, 0.4, 0.2), 1.0);
            Assert.AreEqual(0.6, r, 1e-9);
            Assert.AreEqual(0.4, g, 1e-9);
            Assert.AreEqual(0.2, b, 1e-9);
        }

        [Test]
        public void Gdd3_3_EveryPairOfCoatRoofColoursIsFarEnoughApart()
        {
            for (var i = 0; i < Palette.Length; i++)
            {
                for (var j = i + 1; j < Palette.Length; j++)
                    Assert.That(ColorMetrics.DeltaE76(Palette[i], Palette[j]), Is.GreaterThanOrEqualTo(MinCoatSeparation), $"coats {i} and {j}");
            }
        }

        [Test]
        public void EveryCoatRoofStandsOutFromTheLoopAndYardFloors()
        {
            for (var coat = 0; coat < Palette.Length; coat++)
            {
                Assert.That(ColorMetrics.DeltaE76(Palette[coat], Floors[Loop]), Is.GreaterThanOrEqualTo(MinRoofAgainstFloor), $"coat {coat} on the loop floor");
                Assert.That(ColorMetrics.DeltaE76(Palette[coat], Floors[Yard]), Is.GreaterThanOrEqualTo(MinRoofAgainstFloor), $"coat {coat} on the yard floor");
            }
        }

        [Test]
        public void TheRoofIsTheExactCoatColourAndEveryShadeIsDarkerWithAReadableStep()
        {
            for (var coat = 0; coat < Palette.Length; coat++)
            {
                var roof = ColorMetrics.Shade(Palette[coat], RoofGrey);
                Assert.AreEqual(Palette[coat].R, roof.R, 1e-9, $"coat {coat} roof is the gameplay colour");
                var roofL = ColorMetrics.Lightness(roof.R, roof.G, roof.B);
                var side = ColorMetrics.Shade(Palette[coat], SideGrey);
                var sideL = ColorMetrics.Lightness(side.R, side.G, side.B);
                var skirt = ColorMetrics.Shade(Palette[coat], SkirtGrey);
                var skirtL = ColorMetrics.Lightness(skirt.R, skirt.G, skirt.B);
                Assert.That(roofL - sideL, Is.GreaterThanOrEqualTo(MinLadderStep), $"coat {coat} roof to side");
                Assert.That(sideL - skirtL, Is.GreaterThanOrEqualTo(MinLadderStep), $"coat {coat} side to skirt");
                Assert.That(skirtL, Is.GreaterThanOrEqualTo(MinDarkestTone), $"coat {coat} skirt stays above the black linework");
            }
        }

        private static (double R, double G, double B) StationSignPaint()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefab);
            Assert.That(prefab, Is.Not.Null, StationPrefab);
            var panel = (Renderer)new SerializedObject(prefab.GetComponent<StationView>()).FindProperty("signPanel").objectReferenceValue;
            Assert.That(panel, Is.Not.Null, "Station.signPanel");
            var material = panel.sharedMaterial;
            Assert.That(!material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null, Is.True,
                "a texture on the sign face would shift the coat colour");
            var paint = material.GetColor("_BaseColor");
            return (paint.r, paint.g, paint.b);
        }

        [Test]
        public void Gdd3_3_EachStationSignIsTheSameColourAsTheRoofOfItsCoat()
        {
            var paint = StationSignPaint();
            for (var coat = 0; coat < Palette.Length; coat++)
            {
                var sign = ColorMetrics.Multiply(Palette[coat], paint);
                Assert.That(ColorMetrics.DeltaE76(sign, Palette[coat]), Is.LessThanOrEqualTo(MaxSignAgainstRoof),
                    $"coat {coat}: the sign face must be neutral white so the tint is the roof colour");
            }
        }

        [Test]
        public void Gdd5_3_EveryStationWearsItsCoatOnTheSignAndKeepsANeutralDeck()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefab);
            var board = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefab).GetComponent<BoardView>();
            var palette = new SerializedObject(board).FindProperty("palette");
            for (var coat = 0; coat < palette.arraySize; coat++)
            {
                var instance = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    var station = instance.GetComponent<StationView>();
                    var so = new SerializedObject(station);
                    var deck = (Renderer)so.FindProperty("platform").objectReferenceValue;
                    var panel = (Renderer)so.FindProperty("signPanel").objectReferenceValue;
                    var sign = (GameObject)so.FindProperty("sign").objectReferenceValue;
                    var deckColor = so.FindProperty("deckColor").colorValue;
                    var brightness = so.FindProperty("signBrightness").floatValue;
                    var color = palette.GetArrayElementAtIndex(coat).colorValue;

                    station.SetEmblem(coat);
                    station.Draw(color, 3, 0);
                    Assert.IsTrue(sign.activeSelf, $"coat {coat}: an open station shows its sign");
                    AssertTint(color * brightness, panel, $"coat {coat} sign");
                    AssertTint(deckColor, deck, $"coat {coat} deck");

                    station.Draw(Color.gray, 0, 0);
                    Assert.IsFalse(sign.activeSelf, $"coat {coat}: a closed station hides its sign");
                    AssertTint(deckColor, deck, $"coat {coat} closed deck");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
        }

        private static void AssertTint(Color expected, Renderer renderer, string message)
        {
            var actual = CatExpress.Game.SharedColorMaterials.ReadColor(renderer);
            Assert.AreEqual(expected.r, actual.r, 1e-3f, message);
            Assert.AreEqual(expected.g, actual.g, 1e-3f, message);
            Assert.AreEqual(expected.b, actual.b, 1e-3f, message);
        }

        [TestCase(0, 5, 0)]
        [TestCase(4, 5, 4)]
        public void Gdd3_3_EachCoatHasItsOwnEmblem(int coat, int count, int expected)
        {
            Assert.AreEqual(expected, EmblemIndex.For(coat, count));
        }

        [TestCase(-1, 5)]
        [TestCase(5, 5)]
        [TestCase(0, 0)]
        public void ACoatWithoutAnEmblemThrows(int coat, int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EmblemIndex.For(coat, count));
        }

        [Test]
        public void TheFiveCoatsAreDistinctColours()
        {
            Assert.AreEqual(Palette.Length, Palette.Distinct().Count());
        }
    }
}

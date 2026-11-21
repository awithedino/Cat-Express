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
        private const string StationBakeSpec = "Assets/CatExpress/Art/Textures/Palettes/StationPlatform.asset";
        private const double MaxDeckAgainstRoof = 6;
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

        private static (double R, double G, double B) StationDeckPaint()
        {
            var spec = AssetDatabase.LoadAssetAtPath<ScriptableObject>(StationBakeSpec);
            Assert.That(spec, Is.Not.Null, StationBakeSpec);
            // The deck is the 'blue' mask region of the platform bake (checked against a render: deck pixels = tint x this paint).
            var rgba = (uint)new SerializedObject(spec).FindProperty("blue.rgba").intValue;
            return ((rgba & 255) / 255.0, ((rgba >> 8) & 255) / 255.0, ((rgba >> 16) & 255) / 255.0);
        }

        [Test]
        public void Gdd3_3_EachStationDeckIsTheSameColourAsTheRoofOfItsCoat()
        {
            var paint = StationDeckPaint();
            for (var coat = 0; coat < Palette.Length; coat++)
            {
                var deck = ColorMetrics.Multiply(Palette[coat], paint);
                Assert.That(ColorMetrics.DeltaE76(deck, Palette[coat]), Is.LessThanOrEqualTo(MaxDeckAgainstRoof),
                    $"coat {coat}: the baked deck paint must be neutral white so the tint is the roof colour");
            }
        }

        [Test]
        public void Gdd3_3_EachStationDeckIsNearestToItsOwnCoatAndNoOther()
        {
            var paint = StationDeckPaint();
            for (var coat = 0; coat < Palette.Length; coat++)
            {
                var deck = ColorMetrics.Multiply(Palette[coat], paint);
                var own = ColorMetrics.DeltaE76(deck, Palette[coat]);
                for (var other = 0; other < Palette.Length; other++)
                {
                    if (other != coat)
                        Assert.That(ColorMetrics.DeltaE76(deck, Palette[other]), Is.GreaterThan(own), $"deck {coat} looks more like coat {other}");
                }
            }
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

using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.LevelData;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    public class TrainToneTests
    {
        private const string BoardPrefabPath = "Assets/CatExpress/Prefabs/Game/Board.prefab";

        [Test]
        public void SingleTrainOfColor_GetsBaseToneZero()
        {
            var trains = new List<TrainDef>
            {
                TestLevels.Train(0, 1, 0, 0, 1, 0)
            };

            var assigned = TrainToneUtility.AssignTones(trains, 3);
            Assert.AreEqual(0, assigned[0]);
        }

        [Test]
        public void TwoTouchingSameColorTrains_GetDistinctTones()
        {
            var trains = new List<TrainDef>
            {
                TestLevels.Train(0, 1, 0, 0, 1, 0),
                TestLevels.Train(1, 1, 0, 1, 1, 1)
            };

            var assigned = TrainToneUtility.AssignTones(trains, 3);
            Assert.AreNotEqual(assigned[0], assigned[1]);
        }

        [Test]
        public void ThreeMutuallyTouchingSameColorTrains_GetAllThreeDistinctTones()
        {
            var trains = new List<TrainDef>
            {
                TestLevels.Train(0, 1, 0, 0, 0, 1),
                TestLevels.Train(1, 1, 1, 0, 2, 0),
                TestLevels.Train(2, 1, 1, 1, 2, 1)
            };

            var assigned = TrainToneUtility.AssignTones(trains, 3);
            var distinct = new HashSet<int> { assigned[0], assigned[1], assigned[2] };
            Assert.AreEqual(3, distinct.Count);
        }

        [Test]
        public void DifferentColorTouchingTrains_DoNotConflictWithEachOther()
        {
            var trains = new List<TrainDef>
            {
                TestLevels.Train(0, 0, 0, 0, 1, 0),
                TestLevels.Train(1, 1, 0, 1, 1, 1)
            };

            var assigned = TrainToneUtility.AssignTones(trains, 3);
            Assert.AreEqual(0, assigned[0]);
            Assert.AreEqual(0, assigned[1]);
        }

        [Test]
        public void RealLevel4_TouchingSameColorTrainsHaveDistinctTones()
        {
            var level4Doc = TestLevels.ProductionLevels().ElementAt(3);
            var trains = level4Doc.Def.Trains;
            var assigned = TrainToneUtility.AssignTones(trains, 3);

            for (var i = 0; i < trains.Count; i++)
            {
                for (var j = i + 1; j < trains.Count; j++)
                {
                    if (trains[i].Color != trains[j].Color)
                        continue;

                    if (TouchOrthogonally(trains[i], trains[j]))
                    {
                        Assert.AreNotEqual(assigned[trains[i].Id], assigned[trains[j].Id],
                            $"{level4Doc.Id} trains {trains[i].Id} and {trains[j].Id} touch orthogonally and share coat {trains[i].Color}");
                    }
                }
            }
        }

        [Test]
        public void ApplyTone_PreservesHdrIntensityAndAlpha()
        {
            var hdrGinger = new Color(1.32f, 0.65f, 0.29f, 0.85f);
            var tones = TrainToneUtility.DefaultTones();

            var baseTone = TrainToneUtility.ApplyTone(hdrGinger, tones[0]);
            Assert.AreEqual(hdrGinger.r, baseTone.r, 1e-5f);
            Assert.AreEqual(hdrGinger.g, baseTone.g, 1e-5f);
            Assert.AreEqual(hdrGinger.b, baseTone.b, 1e-5f);
            Assert.AreEqual(hdrGinger.a, baseTone.a, 1e-5f);

            var lighterTone = TrainToneUtility.ApplyTone(hdrGinger, tones[1]);
            Assert.Greater(lighterTone.r, 1.32f);
            Assert.AreEqual(hdrGinger.a, lighterTone.a, 1e-5f);
        }

        [Test]
        public void BoardPrefab_EveryToneOfEveryCoat_StaysCloserToOwnCoatThanAnyOtherCoat()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoardPrefabPath);
            Assert.That(prefab, Is.Not.Null, BoardPrefabPath);

            var board = new SerializedObject(prefab.GetComponent<BoardView>());
            var paletteProp = board.FindProperty("palette");
            var tonesProp = board.FindProperty("trainTones");
            var couplerWidthProp = board.FindProperty("couplerWidthShare");

            Assert.AreEqual(5, paletteProp.arraySize, "expected 5 base coat colors on Board.prefab");
            Assert.AreEqual(3, tonesProp.arraySize, "expected 3 train tones on Board.prefab");
            Assert.GreaterOrEqual(couplerWidthProp.floatValue, 0.14f, "couplerWidthShare should be thickened");

            var palette = new Color[paletteProp.arraySize];
            for (var i = 0; i < palette.Length; i++)
                palette[i] = paletteProp.GetArrayElementAtIndex(i).colorValue;

            var tones = new TrainToneOffset[tonesProp.arraySize];
            for (var i = 0; i < tones.Length; i++)
            {
                var elem = tonesProp.GetArrayElementAtIndex(i);
                tones[i] = new TrainToneOffset(
                    elem.FindPropertyRelative("brightnessScale").floatValue,
                    elem.FindPropertyRelative("liftTowardWhite").floatValue,
                    elem.FindPropertyRelative("saturationBoost").floatValue);
            }

            for (var coat = 0; coat < palette.Length; coat++)
            {
                var ownBase = ToTuple(palette[coat]);
                for (var toneIdx = 0; toneIdx < tones.Length; toneIdx++)
                {
                    var tonedColor = TrainToneUtility.ApplyTone(palette[coat], tones[toneIdx]);
                    var tonedTuple = ToTuple(tonedColor);
                    var ownDelta = ColorMetrics.DeltaE76(tonedTuple, ownBase);

                    if (toneIdx > 0)
                    {
                        Assert.GreaterOrEqual(ownDelta, 4.0,
                            $"coat {coat} tone {toneIdx} is too subtle (DeltaE76={ownDelta:F2})");
                    }

                    for (var other = 0; other < palette.Length; other++)
                    {
                        if (other == coat)
                            continue;

                        var otherDelta = ColorMetrics.DeltaE76(tonedTuple, ToTuple(palette[other]));
                        Assert.Less(ownDelta, otherDelta,
                            $"coat {coat} tone {toneIdx} (dE_own={ownDelta:F2}) is not closer to coat {coat} than coat {other} (dE_other={otherDelta:F2})");
                    }
                }
            }
        }

        private static bool TouchOrthogonally(TrainDef a, TrainDef b)
        {
            for (var i = 0; i < a.Cells.Count; i++)
            {
                for (var j = 0; j < b.Cells.Count; j++)
                {
                    if (Cell.Distance(a.Cells[i], b.Cells[j]) == 1)
                        return true;
                }
            }

            return false;
        }

        private static (double R, double G, double B) ToTuple(Color c) => (c.r, c.g, c.b);
    }
}

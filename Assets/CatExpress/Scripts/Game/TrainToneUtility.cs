using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Per-train subtle shade adjustment that preserves HDR peak channels.</summary>
    [Serializable]
    public struct TrainToneOffset
    {
        [Tooltip("Multiplier applied to each RGB channel (1 = unchanged).")]
        public float brightnessScale;

        [Range(0f, 0.5f), Tooltip("Blends channels below 1.0 toward 1.0 without dimming HDR peaks.")]
        public float liftTowardWhite;

        [Range(-0.5f, 0.5f), Tooltip("Adjusts chroma around Rec.709 luminance (0 = unchanged).")]
        public float saturationBoost;

        public TrainToneOffset(float brightnessScale, float liftTowardWhite, float saturationBoost)
        {
            this.brightnessScale = brightnessScale;
            this.liftTowardWhite = liftTowardWhite;
            this.saturationBoost = saturationBoost;
        }
    }

    /// <summary>Assigns subtle per-train tone variations using yard adjacency so touching same-coat trains stay visually separate.</summary>
    public static class TrainToneUtility
    {
        public static TrainToneOffset[] DefaultTones()
        {
            return new[]
            {
                new TrainToneOffset(1.00f, 0.00f, 0.00f),
                new TrainToneOffset(1.15f, 0.14f, -0.05f),
                new TrainToneOffset(0.78f, 0.00f, 0.18f)
            };
        }

        public static Color ApplyTone(Color baseColor, TrainToneOffset tone)
        {
            var lum = 0.2126f * baseColor.r + 0.7152f * baseColor.g + 0.0722f * baseColor.b;
            var sat = Mathf.Max(0f, 1f + tone.saturationBoost);

            var r = Mathf.Max(0f, lum + (baseColor.r - lum) * sat);
            var g = Mathf.Max(0f, lum + (baseColor.g - lum) * sat);
            var b = Mathf.Max(0f, lum + (baseColor.b - lum) * sat);

            var scale = Mathf.Max(0f, tone.brightnessScale);
            r *= scale;
            g *= scale;
            b *= scale;

            var lift = Mathf.Clamp01(tone.liftTowardWhite);
            if (lift > 0f)
            {
                if (r < 1f) r = Mathf.Lerp(r, 1f, lift);
                if (g < 1f) g = Mathf.Lerp(g, 1f, lift);
                if (b < 1f) b = Mathf.Lerp(b, 1f, lift);
            }

            return new Color(r, g, b, baseColor.a);
        }

        public static Dictionary<int, int> AssignTones(IReadOnlyList<Train> trains, int toneCount)
        {
            if (trains == null || trains.Count == 0)
                return new Dictionary<int, int>();

            var defs = new List<TrainDef>(trains.Count);
            for (var i = 0; i < trains.Count; i++)
            {
                var train = trains[i];
                if (train != null && train.Def != null)
                    defs.Add(train.Def);
            }

            return AssignTones(defs, toneCount);
        }

        public static Dictionary<int, int> AssignTones(IReadOnlyList<TrainDef> trains, int toneCount)
        {
            var result = new Dictionary<int, int>();
            if (trains == null || trains.Count == 0)
                return result;

            if (toneCount <= 1)
            {
                for (var i = 0; i < trains.Count; i++)
                {
                    if (trains[i] != null)
                        result[trains[i].Id] = 0;
                }

                return result;
            }

            var byColor = new Dictionary<int, List<TrainDef>>();
            for (var i = 0; i < trains.Count; i++)
            {
                var train = trains[i];
                if (train == null)
                    continue;

                if (!byColor.TryGetValue(train.Color, out var group))
                {
                    group = new List<TrainDef>();
                    byColor.Add(train.Color, group);
                }

                group.Add(train);
            }

            foreach (var group in byColor.Values)
            {
                if (group.Count == 1)
                {
                    result[group[0].Id] = 0;
                    continue;
                }

                AssignGroupTones(group, toneCount, result);
            }

            return result;
        }

        private static void AssignGroupTones(List<TrainDef> group, int toneCount, Dictionary<int, int> result)
        {
            var n = group.Count;
            var orthoNeighbors = new List<int>[n];
            var diagNeighbors = new List<int>[n];
            for (var i = 0; i < n; i++)
            {
                orthoNeighbors[i] = new List<int>();
                diagNeighbors[i] = new List<int>();
            }

            for (var i = 0; i < n; i++)
            {
                for (var j = i + 1; j < n; j++)
                {
                    var relation = CellAdjacency(group[i], group[j]);
                    if (relation == 1)
                    {
                        orthoNeighbors[i].Add(j);
                        orthoNeighbors[j].Add(i);
                    }
                    else if (relation == 2)
                    {
                        diagNeighbors[i].Add(j);
                        diagNeighbors[j].Add(i);
                    }
                }
            }

            var order = new int[n];
            for (var i = 0; i < n; i++)
                order[i] = i;

            Array.Sort(order, (a, b) =>
            {
                var orthoCmp = orthoNeighbors[b].Count.CompareTo(orthoNeighbors[a].Count);
                if (orthoCmp != 0)
                    return orthoCmp;

                var diagCmp = diagNeighbors[b].Count.CompareTo(diagNeighbors[a].Count);
                if (diagCmp != 0)
                    return diagCmp;

                return group[a].Id.CompareTo(group[b].Id);
            });

            var assigned = new int[n];
            for (var i = 0; i < n; i++)
                assigned[i] = -1;

            var usageCount = new int[toneCount];

            for (var k = 0; k < n; k++)
            {
                var u = order[k];
                var bestTone = 0;
                var bestOrthoConflicts = int.MaxValue;
                var bestDiagConflicts = int.MaxValue;
                var bestUsage = int.MaxValue;

                for (var t = 0; t < toneCount; t++)
                {
                    var orthoConflicts = CountConflicts(orthoNeighbors[u], assigned, t);
                    var diagConflicts = CountConflicts(diagNeighbors[u], assigned, t);
                    var usage = usageCount[t];

                    if (orthoConflicts < bestOrthoConflicts ||
                        (orthoConflicts == bestOrthoConflicts &&
                         (diagConflicts < bestDiagConflicts ||
                          (diagConflicts == bestDiagConflicts &&
                           (usage < bestUsage || (usage == bestUsage && t < bestTone))))))
                    {
                        bestTone = t;
                        bestOrthoConflicts = orthoConflicts;
                        bestDiagConflicts = diagConflicts;
                        bestUsage = usage;
                    }
                }

                assigned[u] = bestTone;
                usageCount[bestTone]++;
                result[group[u].Id] = bestTone;
            }
        }

        private static int CountConflicts(List<int> neighbors, int[] assigned, int candidateTone)
        {
            var count = 0;
            for (var i = 0; i < neighbors.Count; i++)
            {
                if (assigned[neighbors[i]] == candidateTone)
                    count++;
            }

            return count;
        }

        // Returns 1 if any cells touch orthogonally, 2 if diagonally only, 0 otherwise.
        private static int CellAdjacency(TrainDef a, TrainDef b)
        {
            if (a.Cells == null || b.Cells == null)
                return 0;

            var diagonal = false;
            for (var i = 0; i < a.Cells.Count; i++)
            {
                var ca = a.Cells[i];
                for (var j = 0; j < b.Cells.Count; j++)
                {
                    var cb = b.Cells[j];
                    var dx = Math.Abs(ca.X - cb.X);
                    var dy = Math.Abs(ca.Y - cb.Y);
                    if (dx + dy == 1)
                        return 1;
                    if (dx == 1 && dy == 1)
                        diagonal = true;
                }
            }

            return diagonal ? 2 : 0;
        }
    }
}

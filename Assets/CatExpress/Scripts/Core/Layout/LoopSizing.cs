using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;

namespace CatExpress.Core.Layout
{
    /// <summary>
    /// Sizes the loop so the longest set of trains the capacity allows still fits (prototype layout(), the knapsack).
    /// Lengths are in car lengths. A train of n cells takes n + 1.6 cars of track, including the engine.
    /// </summary>
    public static class LoopSizing
    {
        /// <summary>Extra track the prototype keeps free in front of the first train, in cars.</summary>
        public const double SpareCars = 1.0;

        /// <summary>Gap a train needs behind it on the loop, in cars.</summary>
        public const double GapCars = 1.6;

        /// <summary>
        /// The most track the loop can ever hold at once: the best set of trains whose carriages sum to at most
        /// <paramref name="capMax"/>, plus <see cref="SpareCars"/>. Every train must have at least one carriage.
        /// </summary>
        public static double MaxPhysicalLength(IReadOnlyList<int> cellCounts, int capMax, int engineCells = LevelDef.DefaultEngineCells)
        {
            if (capMax < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capMax));
            }

            var best = new double[capMax + 1];
            for (var t = 0; t < cellCounts.Count; t++)
            {
                var cells = cellCounts[t];
                var units = TrainDef.CountCarriages(cells, engineCells);
                var length = cells + GapCars;
                for (var c = capMax; c >= units; c--)
                {
                    best[c] = Math.Max(best[c], best[c - units] + length);
                }
            }

            var max = best[0];
            for (var c = 1; c < best.Length; c++)
            {
                max = Math.Max(max, best[c]);
            }

            return max + SpareCars;
        }
    }
}

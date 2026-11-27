using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Maps Mochi actions to Animator state names and builds their layer-qualified hashes.</summary>
    public static class MochiActionNames
    {
        private static readonly string[] Names =
        {
            "Guide - Talk and point up-right",
            "Guide - Talk and point down-right",
            "Win - Paper popper",
            "Lose - Sit and cry",
            "Revive - Cover mouth",
            "Toast - Proud hands on hips"
        };

        public static string GetName(MochiAction action) => Names[IndexOf(action)];

        internal static int[] BuildLayerHashes(string layerName) =>
            Array.ConvertAll(Names, stateName => Animator.StringToHash(layerName + "." + stateName));

        internal static int IndexOf(MochiAction action)
        {
            var index = (int)action;
            if ((uint)index >= (uint)Names.Length)
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown Mochi action.");

            return index;
        }
    }
}

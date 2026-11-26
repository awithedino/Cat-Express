using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>The hand-modelled mountain the loop, the arches and the yard stand on. When set it replaces the generated plateau.</summary>
    [Serializable]
    public sealed class TerrainKitSettings
    {
        [SerializeField, Tooltip("One terrain mesh in board coordinates: a terrace for the loop, the feet for the lower arches and the rock faces. Needs Read/Write enabled. Empty keeps the generated terrain.")]
        private GameObject mountain;
        [SerializeField, Min(0f), Tooltip("Terrace height above the yard, in world units. Takes the place of the plateau height while the mountain is used.")]
        private float terraceHeight = 0.87f;
        [SerializeField, Range(0.01f, 0.2f), Tooltip("Size of one square of the height lookup built from the mountain mesh, in world units.")]
        private float heightCell = 0.04f;
        [SerializeField, Range(5f, 80f), Tooltip("Steepest ground that still gets trees, bushes and rocks, in degrees.")]
        private float maxDressingSlope = 28f;

        public GameObject Mountain => mountain;
        public float TerraceHeight => terraceHeight;
        public float HeightCell => heightCell;
        public float MaxDressingSlope => maxDressingSlope;
        public bool IsComplete => mountain != null;
    }
}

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
        [SerializeField, Tooltip("Optional base material cloned for the mountain terrain slots and open field. Empty falls back to blockPrefab's material.")]
        private Material terrainMaterial;
        [SerializeField, Tooltip("Optional base material cloned for the Rock cliff slot (e.g. triplanar striations). Empty uses terrainMaterial.")]
        private Material rockMaterial;
        [SerializeField, Tooltip("Nearest world Z on the back of the mountain where extra decors can spawn (behind upper tunnels).")]
        private float mountainDecorMinZ = 3.92f;
        [SerializeField, Tooltip("Farthest world Z on the back of the mountain where extra decors can spawn.")]
        private float mountainDecorMaxZ = 4.65f;
        [SerializeField, Min(0.5f), Tooltip("Half-width in world X across the back of the mountain for extra decors.")]
        private float mountainDecorHalfWidth = 2.60f;
        [SerializeField, Range(5f, 80f), Tooltip("Steepest slope in degrees for rocks, bushes and grass on the mountain back.")]
        private float mountainMaxSlopeDecor = 72f;
        [SerializeField, Min(0f), Tooltip("World-space sink applied to mountain back decors on steep slopes so edges stay embedded.")]
        private float mountainSlopeSink = 0.03f;
        [SerializeField, Min(0), Tooltip("Maximum trees scattered across the flat shoulders and meadow on the back of the mountain.")]
        private int mountainTreeCount = 8;
        [SerializeField, Min(0), Tooltip("Maximum bushes scattered across the back of the mountain.")]
        private int mountainBushCount = 10;
        [SerializeField, Min(0), Tooltip("Maximum rocks scattered across the back of the mountain.")]
        private int mountainRockCount = 12;
        [SerializeField, Min(0), Tooltip("Maximum grass tufts scattered across the back of the mountain.")]
        private int mountainGrassCount = 14;
        [SerializeField, Min(0), Tooltip("Maximum flowers scattered across the flat shelves on the back of the mountain.")]
        private int mountainFlowerCount = 8;

        public GameObject Mountain => mountain;
        public float TerraceHeight => terraceHeight;
        public float HeightCell => heightCell;
        public float MaxDressingSlope => maxDressingSlope;
        public Material TerrainMaterial => terrainMaterial;
        public Material RockMaterial => rockMaterial;
        public float MountainDecorMinZ => mountainDecorMinZ;
        public float MountainDecorMaxZ => mountainDecorMaxZ;
        public float MountainDecorHalfWidth => mountainDecorHalfWidth;
        public float MountainMaxSlopeDecor => mountainMaxSlopeDecor;
        public float MountainSlopeSink => mountainSlopeSink;
        public int MountainTreeCount => mountainTreeCount;
        public int MountainBushCount => mountainBushCount;
        public int MountainRockCount => mountainRockCount;
        public int MountainGrassCount => mountainGrassCount;
        public int MountainFlowerCount => mountainFlowerCount;
        public bool IsComplete => mountain != null;
    }
}

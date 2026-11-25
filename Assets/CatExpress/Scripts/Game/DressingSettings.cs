using System;
using CatExpress.Core.Layout;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>One kind of nature dressing: its prefab variants, counts per zone and footprint.</summary>
    [Serializable]
    public sealed class DressingKindSettings
    {
        [SerializeField, Tooltip("Prefab variants, picked by the placement's variant index.")]
        private GameObject[] prefabs = Array.Empty<GameObject>();
        [SerializeField, Min(0), Tooltip("Most pieces on the plateau top, outside the rails.")]
        private int plateauCount;
        [SerializeField, Min(0), Tooltip("Most pieces on the back hill.")]
        private int ridgeCount;
        [SerializeField, Min(0), Tooltip("Most pieces in the open field around the board.")]
        private int fieldCount;
        [SerializeField, Min(0), Tooltip("Most pieces along the cliff faces and their foot.")]
        private int cliffCount;
        [SerializeField, Min(1f), Tooltip("Footprint radius in stage pixels at scale 1.")]
        private float radius = 10f;

        public GameObject[] Prefabs => prefabs;

        public DressingKindSettings() { }

        public DressingKindSettings(int plateauCount, int ridgeCount, int fieldCount, int cliffCount, float radius)
        {
            this.plateauCount = plateauCount;
            this.ridgeCount = ridgeCount;
            this.fieldCount = fieldCount;
            this.cliffCount = cliffCount;
            this.radius = radius;
        }

        public DressingSpec.KindSpec ToSpec() => new DressingSpec.KindSpec(plateauCount, ridgeCount, fieldCount,
            radius, Mathf.Max(1, prefabs.Length), cliffCount);

        /// <summary>The prefab for a placement variant, or null when none are set.</summary>
        public GameObject Pick(int variant) => prefabs.Length == 0 ? null : prefabs[variant % prefabs.Length];
    }

    /// <summary>Trees, bushes, rocks, grass and flowers scattered around the board, seeded by level id.</summary>
    [Serializable]
    public sealed class DressingSettings
    {
        [SerializeField, Tooltip("Mixed with the level id so the same level always gets the same scatter.")]
        private uint seed = 4721;
        [SerializeField, Tooltip("Open-field limits beside, above and below the stage, in stage pixels.")]
        private Vector4 fieldMargin = new Vector4(30f, 60f, 30f, 40f);
        [SerializeField, Min(0f), Tooltip("Gap between two pieces, in stage pixels.")]
        private float minSpacing = 2f;
        [SerializeField, Min(0f), Tooltip("Gap kept clear around rails, arches, yard and stations, in stage pixels.")]
        private float clearance = 4f;
        [SerializeField, Min(0.1f), Tooltip("Smallest random size multiplier.")]
        private float minScale = 0.8f;
        [SerializeField, Min(0.1f), Tooltip("Largest random size multiplier.")]
        private float maxScale = 1.25f;
        [SerializeField, Min(1), Tooltip("Placement tries per piece before it is skipped.")]
        private int attemptsPerItem = 96;
        [SerializeField, Min(0f), Tooltip("How far the cliff zone reaches past the slope toward the yard, in stage pixels.")]
        private float cliffApron = 12f;
        [SerializeField, Min(0f), Tooltip("Extra depth of the back-wall cliff zone beyond the wall itself, in stage pixels.")]
        private float cliffWallExtra = 12f;
        [SerializeField] private DressingKindSettings trees = new DressingKindSettings(0, 3, 6, 0, 20f);
        [SerializeField] private DressingKindSettings bushes = new DressingKindSettings(2, 3, 6, 4, 13f);
        [SerializeField] private DressingKindSettings rocks = new DressingKindSettings(2, 4, 5, 6, 10f);
        [SerializeField] private DressingKindSettings grass = new DressingKindSettings(6, 6, 10, 6, 7f);
        [SerializeField] private DressingKindSettings flowers = new DressingKindSettings(5, 4, 10, 0, 6f);

        public DressingKindSettings For(DressKind kind)
        {
            switch (kind)
            {
                case DressKind.Tree: return trees;
                case DressKind.Bush: return bushes;
                case DressKind.Rock: return rocks;
                case DressKind.Grass: return grass;
                default: return flowers;
            }
        }

        public DressingSpec ToSpec(float sideSlope, float wallDepth) => new DressingSpec(seed,
            new PlateauLayout.Rect(-fieldMargin.x, -fieldMargin.y, ReferenceLayout.StageWidth + fieldMargin.z,
                ReferenceLayout.StageHeight + fieldMargin.w),
            sideSlope, minSpacing, clearance, minScale, maxScale, attemptsPerItem,
            trees.ToSpec(), bushes.ToSpec(), rocks.ToSpec(), grass.ToSpec(), flowers.ToSpec(),
            cliffApron, wallDepth + cliffWallExtra);
    }
}

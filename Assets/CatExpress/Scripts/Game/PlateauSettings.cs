using System;
using CatExpress.Core.Layout;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Tunable size, shape and colours of the raised grass plateau under the station loop.</summary>
    [Serializable]
    public sealed class PlateauSettings
    {
        [SerializeField, Min(0f), Tooltip("Plateau height above the yard, in world units.")]
        private float height = 0.5f;
        [SerializeField, Min(0f), Tooltip("Longest slope between the yard and the plateau top, in stage pixels. Shortened to fit the gap behind the yard arches.")]
        private float rampDepth = 32f;
        [SerializeField, Min(0f), Tooltip("Shortest slope the layout accepts, in stage pixels.")]
        private float minRampDepth = 12f;
        [SerializeField, Min(0f), Tooltip("Clear space between the yard arches and the foot of the slope, in stage pixels.")]
        private float frontMargin = 2f;
        [SerializeField, Min(0f), Tooltip("Plateau overhang beyond the loop rails on each side, in stage pixels.")]
        private float sideMargin = 8f;
        [SerializeField, Min(0f), Tooltip("Hillside depth behind the output arches, in stage pixels.")]
        private float backDepth = 40f;
        [SerializeField, Min(0f), Tooltip("How far the back hill rises above the plateau, in world units. Higher than the output arches' stone shells.")]
        private float ridgeHeight = 1.0f;
        [SerializeField, Min(1f), Tooltip("Run of the back hill's front slope from the plateau to the hill top, in stage pixels.")]
        private float faceDepth = 16f;
        [SerializeField, Min(0f), Tooltip("Length of the flat hill top before it falls away, in stage pixels.")]
        private float ridgeTop = 20f;
        [SerializeField, Min(0f), Tooltip("Height above the plateau up to which an output tunnel's back wall is dark, in world units. 0 turns it off: the game camera sees the wall above the stone roof, not through the opening.")]
        private float tunnelDarkHeight = 0f;
        [SerializeField, Min(0f), Tooltip("How far the hill around a yard arch rises above the plateau top, in world units. The plateau plus this must be higher than the arch roof.")]
        private float yardHillHeight = 0.4f;
        [SerializeField, Min(1f), Tooltip("Run over which the yard arch hill rises behind the mouth line and beside the shell, in stage pixels.")]
        private float yardHillRise = 14f;
        [SerializeField, Min(1f), Tooltip("Run over which the yard arch hill falls away to the plain slope on each side, in stage pixels.")]
        private float yardHillFlank = 36f;
        [SerializeField, Min(0f), Tooltip("Height up to which the back wall of a yard arch's niche is dark, in world units above the yard. 0 turns it off.")]
        private float yardTunnelDarkHeight = 0f;
        [SerializeField, Tooltip("Back wall of a tunnel, seen inside an output arch.")]
        private Color tunnelDarkColor = new Color(0.09f, 0.09f, 0.11f);
        [SerializeField, Min(1f), Tooltip("Horizontal run of the plateau's side slopes, in stage pixels.")]
        private float sideSlope = 56f;
        [SerializeField, Min(0f), Tooltip("How far the edge noise can push the slopes outward, in stage pixels.")]
        private float edgeWobble = 16f;
        [SerializeField, Min(1f), Tooltip("Length of one edge-noise wave, in stage pixels.")]
        private float edgeWavelength = 90f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much the front cliff face breaks up, as a share of its depth.")]
        private float cliffJitter = 0.2f;
        [SerializeField, Min(1f), Tooltip("Length of one cliff facet, in stage pixels.")]
        private float cliffFacet = 30f;
        [SerializeField, Min(0f), Tooltip("Extra width of the bank on each side of a yard arch, in stage pixels.")]
        private float shoulderMargin = 4f;
        [SerializeField, Min(1f), Tooltip("Run over which the bank beside a yard arch fades back to the plain slope, in stage pixels.")]
        private float shoulderBlend = 14f;
        [SerializeField, Min(2f), Tooltip("Terrain mesh grid step, in stage pixels.")]
        private float gridStep = 4f;
        [SerializeField, Min(1f), Tooltip("Half size of the open field quad, in world units.")]
        private float fieldHalfExtent = 30f;
        [SerializeField, Tooltip("Open field around the board.")]
        private Color fieldColor = new Color(0.55f, 0.72f, 0.40f);
        [SerializeField, Tooltip("Grass on the plateau top and the hill.")]
        private Color grassColor = new Color(0.60f, 0.78f, 0.38f);
        [SerializeField, Tooltip("Rock on the cliff faces.")]
        private Color rockColor = new Color(0.52f, 0.47f, 0.40f);
        [SerializeField, Tooltip("Bright grass along the top edge of a cliff.")]
        private Color lipColor = new Color(0.72f, 0.88f, 0.45f);
        [SerializeField, Tooltip("Dark grass at the foot of a cliff.")]
        private Color footColor = new Color(0.36f, 0.54f, 0.27f);
        [SerializeField, Tooltip("Cooler, deeper TCP2 shadow colour used for the Rock and Scree cliff slots.")]
        private Color rockShadowColor = new Color(0.56f, 0.43f, 0.34f, 1f);
        [SerializeField, Tooltip("Warm TCP2 rim highlight applied to the upper plateau Lip edge.")]
        private Color lipRimColor = new Color(0.95f, 1.00f, 0.75f, 0.65f);
        [SerializeField, Range(0f, 1f), Tooltip("Share of the foot colour in the mountain's verge band; the rest is grass.")]
        private float vergeFootShare = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("Share of the rock colour in the mountain's scree band; the rest is foot.")]
        private float screeRockShare = 0.5f;
        [SerializeField, Range(0.3f, 0.99f), Tooltip("Surface normal height below which a cliff band shows rock instead of grass.")]
        private float rockBelowNormalY = 0.93f;
        [SerializeField, Range(0.5f, 1f), Tooltip("Share of the cliff height above which the bright grass lip starts.")]
        private float lipFromShare = 0.82f;
        [SerializeField, Range(0f, 0.5f), Tooltip("Share of the cliff height below which the dark foot band ends.")]
        private float footToShare = 0.14f;

        public float Height => height;
        public float RidgeHeight => ridgeHeight;
        public float FaceDepth => faceDepth;
        public float YardHillHeight => yardHillHeight;
        public float YardHillRise => yardHillRise;
        public float YardHillFlank => yardHillFlank;
        public float YardTunnelDarkHeight => yardTunnelDarkHeight;
        public Color TunnelDarkColor => tunnelDarkColor;
        public float TunnelDarkHeight => tunnelDarkHeight;
        public float SideSlope => sideSlope;
        public float BackDepth => backDepth;
        public float EdgeWobble => edgeWobble;
        public float EdgeWavelength => edgeWavelength;
        public float CliffJitter => cliffJitter;
        public float CliffFacet => cliffFacet;
        public float ShoulderMargin => shoulderMargin;
        public float ShoulderBlend => shoulderBlend;
        public float GridStep => gridStep;
        public float FieldHalfExtent => fieldHalfExtent;
        public Color FieldColor => fieldColor;
        public Color GrassColor => grassColor;
        public Color RockColor => rockColor;
        public Color LipColor => lipColor;
        public Color FootColor => footColor;
        public Color RockShadowColor => rockShadowColor;
        public Color LipRimColor => lipRimColor;
        public Color VergeColor => Color.Lerp(grassColor, footColor, vergeFootShare);
        public Color ScreeColor => Color.Lerp(footColor, rockColor, screeRockShare);
        public float RockBelowNormalY => rockBelowNormalY;
        public float LipFromShare => lipFromShare;
        public float FootToShare => footToShare;

        public PlateauSpec ToSpec(double yardArchRearOffset, double archHalfWidth, double outputArchRearOffset,
            double depotWidth, double depotDepth, float? heightOverride = null) => new PlateauSpec(heightOverride ?? height, rampDepth, minRampDepth, frontMargin,
            sideMargin, backDepth + faceDepth + ridgeTop, yardArchRearOffset, archHalfWidth, outputArchRearOffset, depotWidth, depotDepth);
    }
}

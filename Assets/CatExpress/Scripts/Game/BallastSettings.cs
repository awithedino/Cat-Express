using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>The concrete bed under the rails: colour, width, uneven edge and grass fringe.</summary>
    [Serializable]
    public sealed class BallastSettings
    {
        [SerializeField, Tooltip("Solid concrete colour of the bed.")]
        private Color concreteColor = new Color(0.50f, 0.52f, 0.55f);
        [SerializeField, Range(0.5f, 1.4f), Tooltip("Bed width as a share of the rail tile width.")]
        private float widthShare = 0.82f;
        [SerializeField, Tooltip("Bed height above the plateau or the yard level, in world units. Under the rails and the loop glow.")]
        private float height = -0.05f;
        [SerializeField, Range(0f, 0.4f), Tooltip("How much each edge wanders in and out, as a share of the half width.")]
        private float edgeJitter = 0.14f;
        [SerializeField, Min(0.02f), Tooltip("Length of one edge wave, in world units.")]
        private float edgeWavelength = 0.22f;
        [SerializeField, Min(0f), Tooltip("Width of the grass line around the bed, in world units.")]
        private float fringeWidth = 0.05f;
        [SerializeField, Tooltip("Dark grass line around the bed.")]
        private Color fringeColor = new Color(0.36f, 0.55f, 0.28f);
        [SerializeField, Min(0.01f), Tooltip("Spacing of the points the bed is built from, in world units.")]
        private float sampleSpacing = 0.06f;
        [SerializeField, Tooltip("Mixed into the edge noise so every bed edge is different.")]
        private int seed = 17;

        public Color ConcreteColor => concreteColor;
        public float WidthShare => widthShare;
        public float Height => height;
        public float EdgeJitter => edgeJitter;
        public float EdgeWavelength => edgeWavelength;
        public float FringeWidth => fringeWidth;
        public Color FringeColor => fringeColor;
        public float SampleSpacing => sampleSpacing;
        public int Seed => seed;
    }
}

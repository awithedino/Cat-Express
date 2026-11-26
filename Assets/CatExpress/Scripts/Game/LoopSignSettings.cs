using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>The sign under the loop that shows how many carriage spaces are taken.</summary>
    [Serializable]
    public sealed class LoopSignSettings
    {
        [SerializeField, Tooltip("The sign. Empty means no sign.")]
        private LoopSignView prefab;
        [SerializeField, Tooltip("Distance below the loop's lower rail edge, in stage pixels (the same units as the layout).")]
        private float gap = 26f;
        [SerializeField, Range(0f, 80f), Tooltip("How far the sign leans back toward the camera, in degrees.")]
        private float tiltDegrees = 35f;
        [SerializeField, Tooltip("Half the width and depth of the ground kept free of trees, bushes and rocks around the sign, in world units.")]
        private Vector2 clearHalfSize = new Vector2(0.5f, 0.3f);
        [SerializeField, Tooltip("How far the sign sinks into the ground, in world units.")]
        private float sink = 0.02f;

        public LoopSignView Prefab => prefab;
        public float Gap => gap;
        public float TiltDegrees => tiltDegrees;
        public Vector2 ClearHalfSize => clearHalfSize;
        public float Sink => sink;
    }
}

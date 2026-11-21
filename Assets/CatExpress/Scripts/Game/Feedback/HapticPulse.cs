using System;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>One transient of a haptic pattern.</summary>
    [Serializable]
    public struct HapticPulse
    {
        [SerializeField, Min(0), Tooltip("Seconds after the start of the pattern.")]
        private float time;
        [SerializeField, Range(0, 1), Tooltip("Strength of the transient.")]
        private float amplitude;

        public HapticPulse(float time, float amplitude)
        {
            this.time = time;
            this.amplitude = amplitude;
        }

        public float Time => time;

        public float Amplitude => amplitude;
    }
}

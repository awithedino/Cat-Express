using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Where the loop and the yard sit on screen, the same for every level.</summary>
    [Serializable]
    public sealed class StageMapSettings
    {
        [SerializeField, Tooltip("Stage x the loop is centred on, in stage pixels. The stage centre puts the loop in the middle of the screen.")]
        private float loopCentreX = 195.2f;
        [SerializeField, Tooltip("Stage y the loop is centred on, in stage pixels. Lower values leave more room above it; higher values shorten the ramp to the yard.")]
        private float loopCentreY = 102f;
        [SerializeField, Min(1f), Tooltip("Outer width of the loop including its rounded ends, in stage pixels. Every level's loop is scaled to this.")]
        private float loopWidth = 275f;
        [SerializeField, Tooltip("Stage y the bottom edge of the yard lane lands on, in stage pixels.")]
        private float yardBottom = 698f;

        public float LoopCentreX => loopCentreX;
        public float LoopCentreY => loopCentreY;
        public float LoopWidth => loopWidth;
        public float YardBottom => yardBottom;
    }
}

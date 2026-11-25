using UnityEngine;

namespace SandDrop
{
    public sealed class FeelConfig : ScriptableObject
    {
        [Tooltip("Lane to stash slot.")] [Min(0.05f)] public float walk = 0.35f;
        public float pressPunchScale = 1.12f;
        [Min(0.02f)] public float pressPunchDuration = 0.09f;
        [Min(0.1f)] public float invalidShakeDuration = 0.5f;
        [Min(0f)] public float invalidShakeStrength = 0.18f;
        [Min(0f)] public float anticipationDip = 0.12f;
        [Min(0f)] public float anticipationDuration = 0.06f;
        [Min(0f)] public float arcHeight = 0.6f;
        public Vector2 landSquash = new Vector2(0.9f, 1.1f);
        [Min(0.02f)] public float landSquashDuration = 0.12f;
        [Tooltip("A shooter that lands from a hover (or from wherever it is when its landing is due) drops into the slot in this time.")] [Min(0f)] public float landDropDuration = 0.1f;
        [Tooltip("Emptied shooter: how long its legs take to pop out before it runs off.")] [Min(0.02f)] public float exitPopDuration = 0.18f;
        [Tooltip("Emptied shooter: how far it steps towards the camera while its legs pop out, so it runs past the neighbouring stash cubes instead of through them.")] [Min(0f)] public float exitStepOut = 1.5f;
        [Tooltip("Emptied shooter: run speed along the floor, in world units per second. Keep it near the legs' step cycle or the feet slide.")] [Min(0.5f)] public float exitRunSpeed = 5.5f;
        [Tooltip("A secret shooter that reaches the front: scale punch strength and time.")] public float secretRevealPunch = 0.25f;
        [Min(0.02f)] public float secretRevealDuration = 0.25f;
        [Tooltip("The ice melts to its next step in this time when a count drops.")] [Min(0.02f)] public float iceStepMelt = 0.25f;
        [Tooltip("The light flash (a ring) at each count.")] [Min(0.02f)] public float iceStepFlash = 0.25f;
        [Tooltip("The ice slabs scatter and shrink away over this time when the ice breaks.")] [Min(0.05f)] public float iceShatterDuration = 0.4f;
        [Tooltip("Snow flakes when the ice breaks (a few per count).")] [Range(0, 30)] public int iceFlakeCount = 12;
        [Tooltip("The splash on the floor under the ice: its size on a full block, as a share of the size it reaches when the ice is gone.")] [Range(0.05f, 1f)] public float iceSplashStart = 0.45f;
        [Tooltip("The splash grows to its next size in this time when a count drops.")] [Min(0.05f)] public float iceSplashGrow = 0.6f;
        [Min(0.05f)] public float mergeCountUp = 0.6f;
        public Vector2 mergeImpactStretch = new Vector2(0.88f, 1.18f);
        [Min(0.02f)] public float mergeImpactDuration = 0.2f;
        [Min(0.1f)] public float zzzPerSecond = 2.5f;
        [Min(0.2f)] public float zzzLife = 2f;
        [Min(0f)] public float zzzRise = 1.5f;
        [Min(0.05f)] public float zzzSize = 0.5f;
        [Min(0.02f)] public float sandDrainTime = 0.12f;
        [Min(0f)] public float sandEmptyHold = 0.15f;
        [Min(0.1f)] public float grabHold = 1.333f;
        [Min(0.1f)] public float grabCarry = 1f;
        [Min(0f)] public float grabArcHeight = 2f;
        [Min(1f)] public float grabScaleUp = 1.5f;
        [Min(0f)] public float grabScaleDelay = 0.85f;
        [Min(0.02f)] public float grabScaleBackSeconds = 0.1f;
        [Range(0.1f, 1f)] public float pickDimBrightness = 0.45f;
    }
}

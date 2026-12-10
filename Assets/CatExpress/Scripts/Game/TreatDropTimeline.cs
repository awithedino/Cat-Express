using System;

namespace CatExpress.Game
{
    /// <summary>Timing of the Treat fish: it falls, bounces, releases the Treat, waits for the cats to land and fades.</summary>
    public sealed class TreatDropTimeline
    {
        private const float FadeInShare = 0.25f;
        private readonly float fallSeconds;
        private readonly float releaseSeconds;
        private readonly float fadeSeconds;
        private float elapsed;
        private float fadeElapsed;
        private bool fading;

        public TreatDropTimeline(float fallSeconds, float bounceSeconds, float stillSeconds, float fadeSeconds,
            bool reducedMotion)
        {
            this.fallSeconds = reducedMotion ? 0f : Math.Max(0f, fallSeconds);
            releaseSeconds = reducedMotion ? Math.Max(0f, stillSeconds) : this.fallSeconds + Math.Max(0f, bounceSeconds);
            this.fadeSeconds = Math.Max(0.01f, fadeSeconds);
            ReducedMotion = reducedMotion;
        }

        public bool ReducedMotion { get; }

        /// <summary>True once the fish has finished arriving and the Treat may be applied.</summary>
        public bool Released { get; private set; }

        public bool Done => fading && fadeElapsed >= fadeSeconds;

        /// <summary>Share of the fall still ahead: 1 at the top, 0 once the fish has landed.</summary>
        public float Height
        {
            get
            {
                if (fallSeconds <= 0f)
                    return 0f;

                var t = Clamp01(elapsed / fallSeconds);
                return 1f - t * t;
            }
        }

        /// <summary>Progress through the bounce after landing, 0 to 1; 0 while falling and under Reduced Motion.</summary>
        public float Bounce =>
            ReducedMotion || releaseSeconds <= fallSeconds
                ? 0f
                : Clamp01((elapsed - fallSeconds) / (releaseSeconds - fallSeconds));

        public float Alpha
        {
            get
            {
                if (fading)
                    return 1f - Clamp01(fadeElapsed / fadeSeconds);

                return fallSeconds <= 0f ? 1f : Clamp01(elapsed / (fallSeconds * FadeInShare));
            }
        }

        /// <summary>Advances the fish. Returns true only on the call that releases the Treat.</summary>
        public bool Advance(float seconds, bool catsLanded)
        {
            seconds = Math.Max(0f, seconds);
            if (!Released)
            {
                elapsed = Math.Min(releaseSeconds, elapsed + seconds);
                Released = elapsed >= releaseSeconds;
                return Released;
            }

            if (catsLanded)
            {
                fading = true;
                fadeElapsed += seconds;
            }

            return false;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}

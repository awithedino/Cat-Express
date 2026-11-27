using System;

namespace CatExpress.Core.Flow
{
    /// <summary>Combines preload and presentation progress and caps the train's extra arrival time.</summary>
    public static class BootProgress
    {
        public const float ReadyLoadProgress = 0.9f;

        public static float Target(float loadProgress01, float elapsedSeconds, float minimumSeconds)
        {
            var load = Clamp01(loadProgress01 / ReadyLoadProgress);
            var time = minimumSeconds <= 0f ? 1f : Clamp01(elapsedSeconds / minimumSeconds);
            return Math.Min(load, time);
        }

        public static float Step(float displayed, float target, float seconds, float maxPerSecond)
        {
            var current = Clamp01(displayed);
            var destination = Clamp01(target);
            if (destination <= current || !(seconds > 0f) || !(maxPerSecond > 0f))
                return current;

            return Math.Min(destination, current + seconds * maxPerSecond);
        }

        public static bool CanActivate(bool loadReady, float displayed, float secondsSinceReady, float maxWaitSeconds) =>
            loadReady && (displayed >= 1f || secondsSinceReady >= maxWaitSeconds);

        private static float Clamp01(float value) => !(value > 0f) ? 0f : Math.Min(value, 1f);
    }
}

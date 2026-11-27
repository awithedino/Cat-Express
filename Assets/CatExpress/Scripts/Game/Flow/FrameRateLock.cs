using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Asks for 60 frames per second on every platform; phones otherwise default to 30.</summary>
    public static class FrameRateLock
    {
        /// <summary>Matches the simulation's fixed 60 Hz tick.</summary>
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply() => Application.targetFrameRate = TargetFrameRate;
    }
}

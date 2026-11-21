using System.Collections.Generic;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// Caps how many cues of one family start in a frame (up to three sim ticks can land in one frame) and spaces repeats of one cue.
    /// A refused cue changes nothing.
    /// </summary>
    public sealed class CueVoiceLimiter
    {
        private readonly Dictionary<string, int> familyCounts = new Dictionary<string, int>();
        private readonly Dictionary<string, double> lastPlayed = new Dictionary<string, double>();

        /// <summary>Call once per rendered frame, before the frame's cues.</summary>
        public void BeginFrame() => familyCounts.Clear();

        /// <summary>Forgets everything, for a new attempt.</summary>
        public void Reset()
        {
            familyCounts.Clear();
            lastPlayed.Clear();
        }

        /// <param name="key">Cue key.</param>
        /// <param name="family">Voice family of the cue.</param>
        /// <param name="familyVoiceLimit">Most cues of the family that may start in one frame.</param>
        /// <param name="cooldownSeconds">Least time between two starts of this cue.</param>
        /// <param name="now">Unscaled time in seconds.</param>
        public bool TryAcquire(string key, string family, int familyVoiceLimit, double cooldownSeconds, double now)
        {
            familyCounts.TryGetValue(family, out var used);
            if (used >= familyVoiceLimit)
                return false;

            if (cooldownSeconds > 0 && lastPlayed.TryGetValue(key, out var last) && now - last < cooldownSeconds)
                return false;

            familyCounts[family] = used + 1;
            lastPlayed[key] = now;
            return true;
        }
    }
}

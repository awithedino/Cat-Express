using System.Collections.Generic;
using CatExpress.Core.Sim;

namespace CatExpress.Game.Feedback
{
    /// <summary>Per-train timers for the steam puffs of moving engines (GDD 12.1).</summary>
    public sealed class SteamSchedule
    {
        private readonly Dictionary<int, float> remaining = new Dictionary<int, float>();

        /// <summary>Whether an engine in this state may puff. Parked, queued, lifted and finished trains do not.</summary>
        public static bool Steams(TrainState state, bool lifted)
        {
            switch (state)
            {
                case TrainState.Exit:
                    return !lifted;
                case TrainState.Emerge:
                case TrainState.Loop:
                case TrainState.Depot:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>As <see cref="Steams(TrainState,bool)"/>, and no engine puffs once the level has ended.</summary>
        public static bool Steams(TrainState state, bool lifted, bool ended) => !ended && Steams(state, lifted);

        /// <summary>
        /// Counts the timer down and returns true when a puff is due. The first call for a train is due at once.
        /// Call only while <see cref="Steams"/> holds, so the timer waits while a train does not puff.
        /// </summary>
        /// <param name="random01">A random number from 0 to 1 that picks the next interval.</param>
        public bool Advance(int trainId, float deltaSeconds, float intervalMin, float intervalMax, float random01)
        {
            remaining.TryGetValue(trainId, out var left);
            left -= deltaSeconds;
            if (left > 0)
            {
                remaining[trainId] = left;
                return false;
            }

            remaining[trainId] = intervalMin + (intervalMax - intervalMin) * random01;
            return true;
        }

        public void Clear() => remaining.Clear();
    }
}

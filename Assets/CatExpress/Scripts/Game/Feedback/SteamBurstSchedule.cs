using System.Collections.Generic;

namespace CatExpress.Game.Feedback
{
    /// <summary>Departure bursts, one per train, so two departures in the same window never cancel each other (GDD 12.1).</summary>
    public sealed class SteamBurstSchedule
    {
        private readonly Dictionary<int, (int Left, float Wait)> bursts = new Dictionary<int, (int, float)>();
        private readonly List<int> trainIds = new List<int>();

        public int ActiveCount => bursts.Count;

        /// <summary>Starts a burst for the train; the first puff is due on the next <see cref="Advance"/>. Restarts that train's own burst.</summary>
        public void Start(int trainId, int puffs)
        {
            if (puffs > 0)
                bursts[trainId] = (puffs, 0f);
        }

        /// <summary>
        /// Counts every burst down and appends the train id once for each burst whose puff is due.
        /// A burst with no puffs left is dropped.
        /// </summary>
        public void Advance(float deltaSeconds, float spacingSeconds, List<int> due)
        {
            trainIds.Clear();
            trainIds.AddRange(bursts.Keys);
            for (var i = 0; i < trainIds.Count; i++)
            {
                var id = trainIds[i];
                var (left, wait) = bursts[id];
                wait -= deltaSeconds;
                if (wait > 0)
                {
                    bursts[id] = (left, wait);
                    continue;
                }

                due.Add(id);
                if (left <= 1)
                    bursts.Remove(id);
                else
                    bursts[id] = (left - 1, spacingSeconds);
            }
        }

        public void Clear() => bursts.Clear();
    }
}

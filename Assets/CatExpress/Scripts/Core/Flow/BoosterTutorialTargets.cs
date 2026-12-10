using System;
using CatExpress.Core.Sim;

namespace CatExpress.Core.Flow
{
    /// <summary>Picks valid board targets for booster unlock tutorials against the live simulation.</summary>
    public static class BoosterTutorialTargets
    {
        public static int FindCraneTargetTrainId(Simulation sim)
        {
            if (sim == null) return -1;

            var firstBlockedMatch = -1;
            var firstBlockedAny = -1;
            var firstFittingAny = -1;
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                var t = sim.Trains[i];
                if (t.State != TrainState.Idle || t.WaitingForTreatCats || sim.IsLocked(t) || sim.Load + t.LoopCost > sim.Cap)
                    continue;

                if (firstFittingAny < 0)
                    firstFittingAny = t.Id;

                var blocked = !sim.Probe(t, out _);
                if (!blocked)
                    continue;

                if (firstBlockedAny < 0)
                    firstBlockedAny = t.Id;
                if (firstBlockedMatch < 0 && WantsColourOpen(sim, t.Color))
                    firstBlockedMatch = t.Id;
            }

            if (firstBlockedMatch >= 0) return firstBlockedMatch;
            if (firstBlockedAny >= 0) return firstBlockedAny;
            return firstFittingAny;
        }

        public static bool CanRunStationBell(Simulation sim) => sim != null && sim.CanSwapStationBellNow();

        public static int FindTreatTargetStationIndex(Simulation sim)
        {
            if (sim == null) return -1;

            var fallbackOpen = -1;
            for (var i = 0; i < sim.Stations.Count; i++)
            {
                var st = sim.Stations[i];
                if (st.State != StationState.Open || st.Need <= 0 || sim.IsTreatBlockedByLocks(i))
                    continue;

                var hasMatchingTrain = false;
                for (var t = 0; t < sim.Trains.Count; t++)
                {
                    var train = sim.Trains[t];
                    if (train.Color != st.Color || train.Pass <= 0 || sim.IsLocked(train))
                        continue;

                    if (train.State == TrainState.Idle && !sim.Probe(train, out _))
                        return i;
                    hasMatchingTrain = true;
                }

                if (hasMatchingTrain && fallbackOpen < 0)
                    fallbackOpen = i;
            }

            return fallbackOpen;
        }

        private static bool WantsColourOpen(Simulation sim, int color)
        {
            for (var i = 0; i < sim.Stations.Count; i++)
            {
                var st = sim.Stations[i];
                if (st.State == StationState.Open && st.Color == color)
                    return true;
            }
            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using CatExpress.Core.Sim;

namespace CatExpress.Core.Bots
{
    /// <summary>When the replay bot taps its next solution train.</summary>
    public enum TapPolicy
    {
        /// <summary>
        /// Only when the simulation is settled: no cat in flight, no station in its done pause, nothing in exit, tunnel,
        /// emerge or depot, and no loop train that can unload or is about to go home. This is what the solver assumes.
        /// </summary>
        Settled = 0,

        /// <summary>As soon as the train fits the loop and its path is free.</summary>
        Asap = 1,
    }

    /// <summary>Replays a level's stored solution (a list of train ids) through the real simulation (GDD 19.5).</summary>
    public sealed class ReplayBot
    {
        readonly IReadOnlyList<int> _solution;
        readonly TapPolicy _policy;
        int _next;

        public ReplayBot(IReadOnlyList<int> solution, TapPolicy policy)
        {
            _solution = solution ?? throw new ArgumentNullException(nameof(solution));
            _policy = policy;
        }

        /// <summary>How many solution taps have been made.</summary>
        public int TapsMade => _next;

        public bool Finished => _next >= _solution.Count;

        /// <summary>True if the last tap was refused (locked, no room or blocked): the stored solution does not work.</summary>
        public bool Refused { get; private set; }

        /// <summary>Taps the next solution train if the policy allows it now. Returns its id, or -1 if it did not tap.</summary>
        public int TryTap(Simulation sim)
        {
            if (Finished || Refused)
            {
                return -1;
            }

            var id = _solution[_next];
            Train t = null;
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                if (sim.Trains[i].Id == id)
                {
                    t = sim.Trains[i];
                    break;
                }
            }

            if (t == null)
            {
                Refused = true;
                return -1;
            }

            bool go;
            if (_policy == TapPolicy.Settled)
            {
                go = IsSettled(sim);
            }
            else
            {
                go = sim.Load + t.Carriages <= sim.Cap && !sim.IsLocked(t) && sim.Probe(t, out _);
            }

            if (!go)
            {
                return -1;
            }

            var result = sim.Tap(id);
            if (result != TapResult.Departed && result != TapResult.CraneLifted)
            {
                Refused = true;
                return -1;
            }

            _next++;
            return id;
        }

        /// <summary>Nothing can change on its own: the state the solver assumes between taps.</summary>
        public static bool IsSettled(Simulation sim)
        {
            if (sim.Flyers.Count > 0)
            {
                return false;
            }

            for (var i = 0; i < sim.Stations.Count; i++)
            {
                if (sim.Stations[i].State == StationState.Done)
                {
                    return false;
                }
            }

            for (var i = 0; i < sim.Trains.Count; i++)
            {
                var t = sim.Trains[i];
                switch (t.State)
                {
                    case TrainState.Exit:
                    case TrainState.Tunnel:
                    case TrainState.Emerge:
                    case TrainState.Depot:
                        return false;
                    case TrainState.Loop:
                        if (t.Pass == 0 || Wants(sim, t.Color))
                        {
                            return false;
                        }

                        break;
                }
            }

            return true;
        }

        static bool Wants(Simulation sim, int colour)
        {
            for (var i = 0; i < sim.Stations.Count; i++)
            {
                var st = sim.Stations[i];
                if (st.State == StationState.Open && st.Need > 0 && st.Color == colour)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

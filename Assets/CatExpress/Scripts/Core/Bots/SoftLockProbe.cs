using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;

namespace CatExpress.Core.Bots
{
    /// <summary>How a probe game ended.</summary>
    public enum ProbeOutcome
    {
        Win = 0,
        OutOfMoves = 1,
        Timeout = 2,

        /// <summary>Nothing can move and the stuck check knows it (a booster toast or the fail state follows).</summary>
        Stuck = 3,

        /// <summary>Nothing changed for the quiet time, the stuck check did not fire, and a train waits in the tunnel.</summary>
        SoftLockTunnel = 4,

        /// <summary>The same without a tunnel train.</summary>
        SoftLockOther = 5,
    }

    /// <summary>Which trains the probe bot taps.</summary>
    public enum ProbePolicy
    {
        /// <summary>A random parked train, about once every 25 ticks.</summary>
        Random = 0,

        /// <summary>Prefers trains no station wants and the longest ones: the way to fill the loop with useless cars.</summary>
        Adversarial = 1,
    }

    /// <summary>
    /// The prototype's soft-lock probe (__probe): random or adversarial play with a quiet-time watchdog, ported with its
    /// random number generator so a seed plays the same game. Used by tests to hunt for states where nothing happens and
    /// nothing is reported.
    /// </summary>
    public static class SoftLockProbe
    {
        public const int MaxTicks = 60 * 240;
        public const int QuietLimitTicks = 60 * 25;

        public sealed class Result
        {
            public ProbeOutcome Outcome;
            public int Ticks;
            public Simulation Sim;
        }

        /// <summary>The prototype's mulberry32 generator.</summary>
        sealed class Rng
        {
            uint _s;

            public Rng(uint seed)
            {
                _s = seed;
            }

            public double Next()
            {
                unchecked
                {
                    _s += 0x6D2B79F5u;
                    var t = (_s ^ (_s >> 15)) * (1u | _s);
                    t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }

        /// <summary>Plays one game. <paramref name="capBonus"/> raises the capacity after the start without resizing the loop, as the +2 booster does.</summary>
        public static Result Play(LevelDef level, ProbePolicy policy, uint seed, int capBonus = 0, ReferenceLayout layout = null)
        {
            var sim = new Simulation(level, layout);
            sim.RaiseCapacity(capBonus);
            var rng = new Rng(seed);
            var quiet = 0;
            var previous = Signature(sim);

            while (sim.Ticks < MaxTicks && !sim.Ended)
            {
                if (rng.Next() < 1.0 / 25.0)
                {
                    Tap(sim, policy, rng);
                }

                sim.Tick();
                var current = Signature(sim);
                if (current == previous)
                {
                    quiet++;
                }
                else
                {
                    quiet = 0;
                    previous = current;
                }

                if (quiet > QuietLimitTicks)
                {
                    break;
                }
            }

            ProbeOutcome outcome;
            if (sim.Won)
            {
                outcome = ProbeOutcome.Win;
            }
            else if (sim.Ended)
            {
                outcome = ProbeOutcome.OutOfMoves;
            }
            else if (sim.Ticks >= MaxTicks)
            {
                outcome = ProbeOutcome.Timeout;
            }
            else if (sim.IsStuck())
            {
                outcome = ProbeOutcome.Stuck;
            }
            else
            {
                outcome = sim.TunnelQueue.Count > 0 ? ProbeOutcome.SoftLockTunnel : ProbeOutcome.SoftLockOther;
            }

            return new Result { Outcome = outcome, Ticks = sim.Ticks, Sim = sim };
        }

        static void Tap(Simulation sim, ProbePolicy policy, Rng rng)
        {
            var idle = new List<Train>();
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                if (sim.Trains[i].State == TrainState.Idle)
                {
                    idle.Add(sim.Trains[i]);
                }
            }

            if (idle.Count == 0)
            {
                return;
            }

            Train pick = null;
            if (policy == ProbePolicy.Adversarial)
            {
                var load = sim.Load;
                var legal = new List<Train>();
                for (var i = 0; i < idle.Count; i++)
                {
                    if (sim.CanLeaveYard(idle[i]) && load + idle[i].Carriages <= sim.Cap)
                    {
                        legal.Add(idle[i]);
                    }
                }

                // OrderByDescending is stable, like the prototype's sort, so equal lengths keep their order.
                var unwanted = legal.Where(t => !Wants(sim, t.Color)).OrderByDescending(t => t.Length).ToList();
                if (unwanted.Count > 0)
                {
                    pick = unwanted[0];
                }
                else if (legal.Count > 0)
                {
                    pick = legal.OrderByDescending(t => t.Length).First();
                }
            }

            if (pick == null)
            {
                pick = idle[(int)Math.Floor(rng.Next() * idle.Count)];
            }

            sim.Tap(pick.Id);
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

        // Anything the player could see change: train states, station states and counts, cats in flight.
        static string Signature(Simulation sim)
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                sb.Append((int)sim.Trains[i].State).Append(',');
            }

            sb.Append('|');
            for (var i = 0; i < sim.Stations.Count; i++)
            {
                var st = sim.Stations[i];
                sb.Append((int)st.State).Append(':').Append(st.Have).Append(':').Append(st.Need).Append(',');
            }

            sb.Append('|').Append(sim.Flyers.Count);
            return sb.ToString();
        }
    }
}

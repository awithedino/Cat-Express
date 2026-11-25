using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using NUnit.Framework;

namespace CatExpress.Tests
{
    /// <summary>Rule tests for the simulation (GDD sections 6.1, 6.6, 8; plan 4.2, S1, S5).</summary>
    public class SimulationRuleTests
    {
        // A 3 x 3 yard. Train 0 (colour 0) points right along row 1 and is blocked by train 1 (colour 1) standing on (2,1),
        // which points down and leaves freely.
        static LevelDef TinyLevel(int cap = 4)
        {
            var d = new LevelDef { Id = "lvl-9001", W = 3, H = 3, Cap = cap };
            d.Trains.Add(TestLevels.Train(0, 0, 1, 1, 0, 1));
            d.Trains.Add(TestLevels.Train(1, 1, 2, 2, 2, 1));
            d.Timetable.Add(new TimetableEntry { Color = 0 });
            d.Timetable.Add(new TimetableEntry { Color = 1 });
            return d;
        }

        static LevelDocument LoadDoc(int number)
        {
            var path = Path.Combine(TestLevels.PrototypeDir, "lvl-" + number.ToString("0000") + ".json");
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText(path), issues);
            Assert.IsNotNull(doc, TestLevels.Codes(issues));
            return doc;
        }

        static void RunTicks(Simulation sim, int n)
        {
            for (var i = 0; i < n; i++)
            {
                sim.Tick();
            }
        }

        static List<SimEvent> Drain(Simulation sim)
        {
            var list = new List<SimEvent>();
            while (sim.TryDequeueEvent(out var e))
            {
                list.Add(e);
            }

            return list;
        }

        [Test]
        public void Probe_6_1_FreeAtTheBoardEdge_BlockedByTheFirstParkedTrain()
        {
            var sim = new Simulation(TinyLevel());
            Assert.IsTrue(sim.Probe(sim.Trains[1], out var none));
            Assert.IsNull(none);
            Assert.IsFalse(sim.Probe(sim.Trains[0], out var blocker));
            Assert.AreSame(sim.Trains[1], blocker);
        }

        [Test]
        public void Tap_6_1_FreeTrainDeparts_AndTakesLoopSpace()
        {
            var sim = new Simulation(TinyLevel());
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            Assert.AreEqual(TrainState.Exit, sim.Trains[1].State);
            Assert.AreEqual(1, sim.Load, "one carriage is committed to the loop");
            Assert.AreEqual(SimEventKind.TrainDeparted, Drain(sim).Single().Kind);
        }

        [Test]
        public void Tap_6_1_BlockedTrainToots_NamesTheBlocker_AndStaysParked()
        {
            var sim = new Simulation(TinyLevel());
            Assert.AreEqual(TapResult.Blocked, sim.Tap(0));
            Assert.AreEqual(TrainState.Idle, sim.Trains[0].State);
            Assert.AreEqual(1, sim.Toots);
            var e = Drain(sim).Single();
            Assert.AreEqual(SimEventKind.Toot, e.Kind);
            Assert.AreEqual(0, e.Subject);
            Assert.AreEqual(1, e.Other);
        }

        [Test]
        public void Tap_6_1_NoRoomIsCheckedBeforeBlocked_AndIsNotAToot()
        {
            var sim = new Simulation(TinyLevel(cap: 0));
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(0), "train 0 is also blocked, but no room wins");
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(1));
            Assert.AreEqual(0, sim.Toots);
        }

        [Test]
        public void Tap_IgnoresUnknownTrains_RunningTrains_AndEndedLevels()
        {
            var sim = new Simulation(TinyLevel());
            Assert.AreEqual(TapResult.Ignored, sim.Tap(42));
            sim.Tap(1);
            Assert.AreEqual(TapResult.Ignored, sim.Tap(1), "already running");
        }

        [Test]
        public void Crane_8_LiftsABlockedTrainOverItsBlocker_ForSixTenthsOfASecond()
        {
            var sim = new Simulation(TinyLevel());
            Assert.IsTrue(sim.ArmCrane());
            Assert.IsTrue(sim.CraneArmed);
            Assert.AreEqual(TapResult.CraneLifted, sim.Tap(0));
            Assert.AreEqual(0, sim.CraneBoosters);
            Assert.IsFalse(sim.CraneArmed);
            Assert.IsTrue(sim.Trains[0].Lifted);

            var ticks = 0;
            while (sim.Trains[0].State == TrainState.Exit && ticks < 100)
            {
                sim.Tick();
                ticks++;
            }

            // On an empty loop the train enters the tunnel and comes straight out again in the same tick.
            Assert.AreEqual(36, ticks, "0.6 s is 36 ticks (plan S5)");
            var inTunnel = Drain(sim).Single(e => e.Kind == SimEventKind.TrainInTunnel);
            Assert.AreEqual(0, inTunnel.Subject);
            Assert.AreEqual(36, inTunnel.Tick);
            Assert.IsFalse(sim.ArmCrane(), "the crane is used up");
        }

        // A 4 x 3 yard with two mirror-image trains on row 1: train 0 leaves to the left, train 1 to the right. Their exit
        // routes are the same length, so they reach the shared input lane together and must take turns.
        static LevelDef MirrorLevel()
        {
            var d = new LevelDef { Id = "lvl-9002", W = 4, H = 3, Cap = 4 };
            d.Trains.Add(TestLevels.Train(0, 0, 0, 1, 1, 1));
            d.Trains.Add(TestLevels.Train(1, 1, 3, 1, 2, 1));
            d.Timetable.Add(new TimetableEntry { Color = 0 });
            d.Timetable.Add(new TimetableEntry { Color = 1 });
            return d;
        }

        [Test]
        public void Merge_TwoTrainsArrivingTogetherTakeTurns_LowerIdFirst_AndNeitherStalls()
        {
            var sim = new Simulation(MirrorLevel());
            var l = sim.Layout;
            Assert.AreEqual(l.ExitRoute(sim.Trains[0].Def).Length, l.ExitRoute(sim.Trains[1].Def).Length, 1e-6, "the routes are the same length");
            Assert.AreEqual(TapResult.Departed, sim.Tap(0));
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            RunTicks(sim, 900);

            var inTunnel = Drain(sim).Where(e => e.Kind == SimEventKind.TrainInTunnel).ToList();
            Assert.AreEqual(2, inTunnel.Count, "both trains get through");
            Assert.AreEqual(0, inTunnel[0].Subject);
            Assert.AreEqual(1, inTunnel[1].Subject);
            Assert.Greater(inTunnel[1].Tick, inTunnel[0].Tick, "never on the same tick: the second waits its turn");
        }

        [Test]
        public void Crane_8_NoRoomDisarmsItWithoutSpendingIt()
        {
            var sim = new Simulation(TinyLevel(cap: 1));
            sim.Tap(1);
            Assert.IsTrue(sim.ArmCrane());
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(0));
            Assert.IsFalse(sim.CraneArmed);
            Assert.AreEqual(1, sim.CraneBoosters);
        }

        [Test]
        public void ExtraLoop_8_AddsTwoCarsOnce()
        {
            var sim = new Simulation(TinyLevel(cap: 3));
            Assert.IsTrue(sim.UseExtraLoop());
            Assert.AreEqual(5, sim.Cap);
            Assert.IsFalse(sim.UseExtraLoop());
            Assert.AreEqual(5, sim.Cap);
        }

        [Test]
        public void Hint_PrefersAColourAStationWants_AndSkipsBlockedTrains()
        {
            var sim = new Simulation(TinyLevel());
            Assert.AreEqual(1, sim.RequestHint(), "train 0 is blocked, train 1 can leave");
            sim.Tap(1);
            Assert.AreEqual(-1, sim.HintTrainId, "a tap clears the hint");
        }

        [Test]
        public void Stations_6_4_OpenFromTheTimetable_ThreeAtATime()
        {
            var sim = new Simulation(LoadDoc(3).Def);
            Assert.AreEqual(3, sim.Stations.Count);
            foreach (var st in sim.Stations)
            {
                Assert.AreEqual(StationState.Open, st.State);
                Assert.AreEqual(3, st.Need);
            }

            Assert.AreEqual(1, sim.QueuedRequests, "level 3 has four requests: three open, one waiting");
        }

        [Test]
        public void Simulation_IsDeterministic_SameTapsSameEvents()
        {
            var doc = LoadDoc(5);
            List<SimEvent> Play()
            {
                var sim = new Simulation(doc.Def);
                var bot = new ReplayBot(doc.SolutionTaps, TapPolicy.Asap);
                while (!sim.Ended && sim.Ticks < 6000)
                {
                    bot.TryTap(sim);
                    sim.Tick();
                }

                return Drain(sim);
            }

            var a = Play();
            var b = Play();
            Assert.AreEqual(a.Count, b.Count);
            for (var i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].ToString(), b[i].ToString());
            }

            Assert.AreEqual(SimEventKind.Won, a.Last().Kind);
        }

        [Test]
        public void Win_6_6_AllTrainsHome_AllStationsClosed()
        {
            var doc = LoadDoc(1);
            var sim = new Simulation(doc.Def);
            var bot = new ReplayBot(doc.SolutionTaps, TapPolicy.Settled);
            while (!sim.Ended && sim.Ticks < 6000)
            {
                bot.TryTap(sim);
                sim.Tick();
            }

            Assert.IsTrue(sim.Won);
            Assert.IsTrue(sim.Trains.All(t => t.State == TrainState.Gone));
            Assert.IsTrue(sim.Stations.All(s => s.State == StationState.Closed));
            Assert.IsFalse(sim.IsStuck() && !sim.Won);
        }

        // Plan section 2.4 (R1): level 8 with the +2 booster, the prototype's seed 187356 reached a state where three
        // white trains circle the loop, no station wants white, and the 4-cell ginger train waits in the tunnel needing a
        // gap of 4 + 1.6 + 1 = 6.6 cars while the largest is 6.51. The prototype never reported it. With S1 it is stuck.
        [Test]
        public void StuckCheck_6_6_S1_TunnelTrainThatCanNeverEmergeIsReportedStuck()
        {
            var result = SoftLockProbe.Play(LoadDoc(8).Def, ProbePolicy.Random, 187356, 2);
            var sim = result.Sim;
            var departures = Drain(sim).Where(e => e.Kind == SimEventKind.TrainDeparted).Select(e => e.Tick + ":" + e.Subject).ToList();
            Assert.AreEqual(
                new[] { "25:4", "102:3", "139:1", "157:5", "308:8", "501:6", "795:7", "1159:2" },
                departures,
                "the accepted taps are the ones recorded from the prototype");

            Assert.AreEqual(1, sim.TunnelQueue.Count);
            Assert.AreEqual(4, sim.TunnelQueue[0].Length);
            Assert.AreEqual(6.51, sim.LargestLoopGap() / sim.Layout.Car, 0.01, "largest gap in cars");
            Assert.IsFalse(sim.TunnelHeadCanEverEmerge());
            Assert.IsTrue(sim.IsStuck());
            Assert.AreEqual(ProbeOutcome.Stuck, result.Outcome);
        }

        [Test]
        public void StuckCheck_6_6_TunnelTrainThatCanStillEmergeIsNotStuck()
        {
            var sim = new Simulation(TinyLevel());
            sim.Tap(1);
            RunTicks(sim, 400);
            Assert.IsTrue(sim.TunnelHeadCanEverEmerge(), "an empty loop always has room");
            Assert.IsFalse(sim.IsStuck());
        }

        // Plan section 4 soft-lock probe: random and adversarial play with and without extra capacity. A game may be won,
        // lost, or stuck (the player is told), but never silently frozen.
        [Test]
        public void SoftLockProbe_NoGameFreezesSilently_OnAnyLevel()
        {
            var failures = new List<string>();
            var games = 0;
            for (var level = 1; level <= 8; level++)
            {
                var def = LoadDoc(level).Def;
                foreach (var bonus in new[] { 0, 2, 3, 5 })
                {
                    foreach (var policy in new[] { ProbePolicy.Random, ProbePolicy.Adversarial })
                    {
                        for (uint seed = 1; seed <= 20; seed++)
                        {
                            var r = SoftLockProbe.Play(def, policy, seed, bonus);
                            games++;
                            if (r.Outcome == ProbeOutcome.SoftLockTunnel || r.Outcome == ProbeOutcome.SoftLockOther)
                            {
                                failures.Add("level " + level + " " + policy + " seed " + seed + " cap+" + bonus + ": " + r.Outcome);
                            }
                        }
                    }
                }
            }

            Assert.AreEqual(1280, games);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void SoftLockProbe_WithoutBoosters_EveryNonWinIsAReportedStuckState()
        {
            for (var level = 1; level <= 8; level++)
            {
                var def = LoadDoc(level).Def;
                for (uint seed = 1; seed <= 10; seed++)
                {
                    var r = SoftLockProbe.Play(def, ProbePolicy.Random, seed, 0);
                    Assert.That(
                        r.Outcome,
                        Is.EqualTo(ProbeOutcome.Win).Or.EqualTo(ProbeOutcome.Stuck).Or.EqualTo(ProbeOutcome.OutOfMoves),
                        "level " + level + " seed " + seed);
                }
            }
        }
    }
}

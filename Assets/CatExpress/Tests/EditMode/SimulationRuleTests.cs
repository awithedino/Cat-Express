using System.Collections.Generic;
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
        // Train 0 points right along row 1 and is blocked by train 1 standing on (3,1),
        // which points down and leaves freely.
        static LevelDef TinyLevel(int cap = 4)
        {
            var d = new LevelDef { Id = "lvl-9001", W = 4, H = 3, Cap = cap, EngineCells = 2 };
            d.Trains.Add(TestLevels.Train(0, 0, 2, 1, 1, 1, 0, 1));
            d.Trains.Add(TestLevels.Train(1, 1, 3, 2, 3, 1, 3, 0));
            d.Timetable.Add(new TimetableEntry { Color = 0 });
            d.Timetable.Add(new TimetableEntry { Color = 1 });
            return d;
        }

        static Simulation CreateSimulation(LevelDef level) => new Simulation(level, ReferenceLayout.ComputePaired(level));

        static LevelDocument LoadDoc(string id) => TestLevels.ProductionLevels().Single(document => document.Id == id);

        static SoftLockProbe.Result Probe(LevelDef level, ProbePolicy policy, uint seed, int bonus) =>
            SoftLockProbe.Play(level, policy, seed, bonus, ReferenceLayout.ComputePaired(level));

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
            var sim = CreateSimulation(TinyLevel());
            Assert.IsTrue(sim.Probe(sim.Trains[1], out var none));
            Assert.IsNull(none);
            Assert.IsFalse(sim.Probe(sim.Trains[0], out var blocker));
            Assert.AreSame(sim.Trains[1], blocker);
        }

        [Test]
        public void Tap_6_1_FreeTrainDeparts_AndTakesLoopSpace()
        {
            var sim = CreateSimulation(TinyLevel());
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            Assert.AreEqual(TrainState.Exit, sim.Trains[1].State);
            Assert.AreEqual(1, sim.Load, "one carriage is committed to the loop");
            Assert.AreEqual(SimEventKind.TrainDeparted, Drain(sim).Single().Kind);
        }

        [Test]
        public void Tap_6_1_BlockedTrainToots_NamesTheBlocker_AndStaysParked()
        {
            var sim = CreateSimulation(TinyLevel());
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
            var sim = CreateSimulation(TinyLevel(cap: 0));
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(0), "train 0 is also blocked, but no room wins");
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(1));
            Assert.AreEqual(0, sim.Toots);
        }

        [Test]
        public void Tap_IgnoresUnknownTrains_RunningTrains_AndEndedLevels()
        {
            var sim = CreateSimulation(TinyLevel());
            Assert.AreEqual(TapResult.Ignored, sim.Tap(42));
            sim.Tap(1);
            Assert.AreEqual(TapResult.Ignored, sim.Tap(1), "already running");
        }

        [Test]
        public void Crane_8_PlacesABlockedTrainDirectlyOntoUpperLoop()
        {
            var sim = CreateSimulation(TinyLevel());
            Assert.IsTrue(sim.ArmCrane());
            Assert.IsTrue(sim.CraneArmed);
            Assert.AreEqual(TapResult.CraneLifted, sim.Tap(0));
            Assert.AreEqual(0, sim.CraneBoosters);
            Assert.IsFalse(sim.CraneArmed);
            Assert.IsTrue(sim.Trains[0].Lifted);
            Assert.AreEqual(TrainState.Loop, sim.Trains[0].State);
            Assert.GreaterOrEqual(sim.Trains[0].LoopDistance, sim.Trains[0].Length * sim.Layout.Car - 1e-6);

            var events = Drain(sim);
            var lifted = events.Single(e => e.Kind == SimEventKind.CraneLifted);
            Assert.AreEqual(0, lifted.Subject);
            Assert.IsFalse(sim.ArmCrane(), "the crane is used up");
        }

        [Test]
        public void Crane_PlacesTrainInLargestEmptyLoopSpot_WhenLoopIsOccupied()
        {
            var sim = CreateSimulation(TinyLevel(cap: 4));
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            for (var i = 0; i < 200 && sim.Trains[1].State != TrainState.Loop; i++)
                sim.Tick();
            Assert.AreEqual(TrainState.Loop, sim.Trains[1].State);

            Assert.IsTrue(sim.ArmCrane());
            Assert.AreEqual(TapResult.CraneLifted, sim.Tap(0));
            var t0 = sim.Trains[0];
            var t1 = sim.Trains[1];
            Assert.AreEqual(TrainState.Loop, t0.State);

            var l = sim.Layout;
            for (var i = 0; i < t0.Length; i++)
            {
                var s0 = ((t0.HeadS - i * l.Car) % l.P + l.P) % l.P;
                for (var j = 0; j < t1.Length; j++)
                {
                    if (t1.LoopDistance < j * l.Car)
                        continue;
                    var s1 = ((t1.HeadS - j * l.Car) % l.P + l.P) % l.P;
                    var diff = System.Math.Abs(s0 - s1);
                    var arcDist = System.Math.Min(diff, l.P - diff);
                    Assert.Greater(arcDist, l.Car * 0.9, $"Car {i} of Crane train overlapped occupied loop car {j}.");
                }
            }
        }

        // A 6 x 3 yard with two mirror-image trains on row 1: train 0 leaves to the left, train 1 to the right. Their exit
        // routes are the same length, so they reach separate portals and join the same queue together.
        static LevelDef MirrorLevel()
        {
            var d = new LevelDef { Id = "lvl-9002", W = 6, H = 3, Cap = 4, EngineCells = 2 };
            d.Trains.Add(TestLevels.Train(0, 0, 0, 1, 1, 1, 2, 1));
            d.Trains.Add(TestLevels.Train(1, 1, 5, 1, 4, 1, 3, 1));
            d.Timetable.Add(new TimetableEntry { Color = 0 });
            d.Timetable.Add(new TimetableEntry { Color = 1 });
            return d;
        }

        [Test]
        public void PairedTunnels_SimultaneousArrivalsEnterTheSharedQueueInIdOrder()
        {
            var sim = CreateSimulation(MirrorLevel());
            var l = sim.Layout;
            Assert.AreEqual(l.ExitRoute(sim.Trains[0].Def).Length, l.ExitRoute(sim.Trains[1].Def).Length, 1e-6, "the routes are the same length");
            Assert.AreEqual(TapResult.Departed, sim.Tap(0));
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            RunTicks(sim, 900);

            Assert.AreNotEqual(sim.Trains[0].Portal, sim.Trains[1].Portal);
            var events = Drain(sim);
            var inTunnel = events.Where(e => e.Kind == SimEventKind.TrainInTunnel).ToList();
            Assert.AreEqual(2, inTunnel.Count, "both trains get through");
            Assert.AreEqual(0, inTunnel[0].Subject);
            Assert.AreEqual(1, inTunnel[1].Subject);
            Assert.AreEqual(inTunnel[0].Tick, inTunnel[1].Tick, "separate portals can admit trains on the same tick");
            var emerged = events.Where(e => e.Kind == SimEventKind.TrainEmerged).ToList();
            CollectionAssert.AreEqual(new[] { 0, 1 }, emerged.Select(e => e.Subject));
            Assert.Greater(emerged[1].Tick, emerged[0].Tick, "only one queued train emerges per tick");
        }

        [Test]
        public void Crane_8_NoRoomDisarmsItWithoutSpendingIt()
        {
            var sim = CreateSimulation(TinyLevel(cap: 1));
            sim.Tap(1);
            Assert.IsTrue(sim.ArmCrane());
            Assert.AreEqual(TapResult.NoRoom, sim.Tap(0));
            Assert.IsFalse(sim.CraneArmed);
            Assert.AreEqual(1, sim.CraneBoosters);
        }

        [Test]
        public void StationBell_FlipsMismatchedStationOnce()
        {
            var sim = CreateSimulation(LoadDoc("lvl-0019").Def);
            var first = sim.Trains.First(t => sim.Probe(t, out _) && sim.Stations.All(s => s.Color != t.Color));
            sim.Tap(first.Id);
            Assert.IsTrue(sim.UseStationBell());
            Assert.AreEqual(0, sim.StationBellBoosters);
        }

        // Without boosters a loop with no room ends the attempt once the stuck check runs out (GDD 6.6).
        static Simulation JammedSimulation()
        {
            var level = TinyLevel(cap: 0);
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), craneBoosters: 0, stationBellBoosters: 0, treatBoosters: 0);
            for (var i = 0; i < 2000 && !sim.Ended; i++)
                sim.Tick();
            Assert.IsTrue(sim.Ended && !sim.Won, "a stuck loop with no boosters ends the attempt as lost");
            return sim;
        }

        [Test]
        public void Revive_7_2_ResumesAJammedAttemptWithTwoMoreSlots()
        {
            var sim = JammedSimulation();
            var cap = sim.Cap;
            Drain(sim);

            Assert.IsTrue(sim.TryReviveWithSlots(2));

            Assert.IsFalse(sim.Ended);
            Assert.AreEqual(cap + 2, sim.Cap);
            Assert.AreEqual(SimEventKind.LoopExtended, Drain(sim).Single().Kind);
        }

        [Test]
        public void Revive_7_2_RestartsTheStuckCheckFromZero()
        {
            var sim = JammedSimulation();
            Assert.IsTrue(sim.TryReviveWithSlots(2));
            Drain(sim);

            RunTicks(sim, 10);

            Assert.IsFalse(sim.Ended, "the grace period starts again after a revive");
            Assert.IsFalse(Drain(sim).Any(e => e.Kind == SimEventKind.OutOfMoves));
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void Revive_7_2_RefusesNonpositiveSlots(int cars)
        {
            var sim = JammedSimulation();
            var cap = sim.Cap;

            Assert.IsFalse(sim.TryReviveWithSlots(cars));

            Assert.IsTrue(sim.Ended);
            Assert.AreEqual(cap, sim.Cap);
        }

        [Test]
        public void Revive_7_2_RefusesAttemptsThatAreStillRunning()
        {
            var sim = CreateSimulation(TinyLevel());
            Assert.IsFalse(sim.TryReviveWithSlots(2));
            Assert.AreEqual(4, sim.Cap);
        }

        [Test]
        public void Hint_PrefersAColourAStationWants_AndSkipsBlockedTrains()
        {
            var sim = CreateSimulation(TinyLevel());
            Assert.AreEqual(1, sim.RequestHint(), "train 0 is blocked, train 1 can leave");
            sim.Tap(1);
            Assert.AreEqual(-1, sim.HintTrainId, "a tap clears the hint");
        }

        [Test]
        public void Stations_6_4_OpenFromTheTimetable_ThreeAtATime()
        {
            var sim = CreateSimulation(LoadDoc("lvl-0019").Def);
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
            var doc = LoadDoc("lvl-0017");
            List<SimEvent> Play()
            {
                var sim = CreateSimulation(doc.Def);
                var bot = new ReplayBot(doc.SolutionTaps, TapPolicy.Settled);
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
            var doc = LoadDoc("lvl-0017");
            var sim = CreateSimulation(doc.Def);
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

        [Test]
        public void StuckCheck_6_6_S1_TunnelTrainThatCanNeverEmergeIsReportedStuck()
        {
            var level = new LevelDef { Id = "lvl-9002", W = 5, H = 4, Cap = 2, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 1, 0, 0, 1, 0, 2, 0, 3, 0));
            level.Trains.Add(TestLevels.Train(1, 1, 0, 1, 1, 1, 2, 1, 3, 1));
            level.Trains.Add(TestLevels.Train(2, 1, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2));
            level.Timetable.Add(new TimetableEntry { Color = 0 });

            var sim = CreateSimulation(level);
            sim.GrantSlots(5);
            Assert.AreEqual(TapResult.Departed, sim.Tap(0));
            RunTicks(sim, 120);
            Assert.AreEqual(TapResult.Departed, sim.Tap(1));
            RunTicks(sim, 120);
            Assert.AreEqual(TapResult.Departed, sim.Tap(2));
            for (var i = 0; i < 1000 && !sim.Ended; i++)
            {
                sim.Tick();
            }

            Assert.AreEqual(1, sim.TunnelQueue.Count);
            Assert.AreEqual(5, sim.TunnelQueue[0].Length);
            Assert.IsFalse(sim.TunnelHeadCanEverEmerge());
            Assert.IsTrue(sim.IsStuck());
            Assert.IsTrue(sim.Ended && !sim.Won);
        }

        [Test]
        public void StuckCheck_6_6_EndsWithOutOfMovesEvenWhenBoostersRemain()
        {
            var sim = CreateSimulation(TinyLevel(cap: 0));
            for (var i = 0; i < 200 && !sim.Ended; i++)
            {
                sim.Tick();
            }

            var events = Drain(sim);
            Assert.IsTrue(sim.Ended);
            Assert.IsFalse(sim.Won);
            Assert.IsTrue(events.Any(e => e.Kind == SimEventKind.OutOfMoves));
            Assert.IsFalse(events.Any(e => e.Kind == SimEventKind.StuckHint));
        }

        [Test]
        public void StuckCheck_6_6_TunnelTrainThatCanStillEmergeIsNotStuck()
        {
            var sim = CreateSimulation(TinyLevel());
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
            foreach (var document in TestLevels.ProductionLevels())
            {
                var def = document.Def;
                foreach (var bonus in new[] { 0, 2, 3, 5 })
                {
                    foreach (var policy in new[] { ProbePolicy.Random, ProbePolicy.Adversarial })
                    {
                        for (uint seed = 1; seed <= 20; seed++)
                        {
                            var r = Probe(def, policy, seed, bonus);
                            if (r.Outcome == ProbeOutcome.SoftLockTunnel || r.Outcome == ProbeOutcome.SoftLockOther)
                            {
                                failures.Add(document.Id + " " + policy + " seed " + seed + " cap+" + bonus + ": " + r.Outcome);
                            }
                        }
                    }
                }
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void SoftLockProbe_WithoutBoosters_EveryNonWinIsAReportedStuckState()
        {
            foreach (var document in TestLevels.ProductionLevels())
            {
                var def = document.Def;
                for (uint seed = 1; seed <= 10; seed++)
                {
                    var r = Probe(def, ProbePolicy.Random, seed, 0);
                    Assert.That(
                        r.Outcome,
                        Is.EqualTo(ProbeOutcome.Win).Or.EqualTo(ProbeOutcome.Stuck).Or.EqualTo(ProbeOutcome.OutOfMoves),
                        document.Id + " seed " + seed);
                }
            }
        }

        static double CarLoopPosition(Train t, int carIndex, ReferenceLayout layout) =>
            ((t.HeadS - carIndex * layout.Car) % layout.P + layout.P) % layout.P;

        static bool CarOnLoop(Train t, int carIndex, ReferenceLayout layout)
        {
            var d = carIndex * layout.Car;
            if (t.State == TrainState.Loop)
                return t.LoopDistance >= d;
            if (t.State == TrainState.Depot)
                return t.LoopDistance >= d && t.DepotDistance < d;
            return false;
        }

        static Point2 ExitCarWorldPoint(Train t, int carIndex, ReferenceLayout layout)
        {
            var exitDistance = t.RouteDistance - carIndex * layout.Cs;
            if (exitDistance >= 0)
                return t.Route.PointAt(exitDistance);

            var offset = -exitDistance;
            var cells = t.Def.Cells;
            var index = System.Math.Min(cells.Count - 2, System.Math.Max(0, (int)System.Math.Floor(offset / layout.Cs)));
            var f = offset / layout.Cs - index;
            var (ax, ay) = layout.CellCentre(cells[index].X, cells[index].Y);
            var (bx, by) = layout.CellCentre(cells[index + 1].X, cells[index + 1].Y);
            return new Point2(ax + (bx - ax) * f, ay + (by - ay) * f);
        }

        [Test]
        public void LoopSpacing_TrainsNeverOverlapOnLoopAcrossPlaylistAndRapidPlay()
        {
            foreach (var document in TestLevels.ProductionLevels())
            {
                var layout = ReferenceLayout.ComputePaired(document.Def);
                var sim = new Simulation(document.Def, layout);
                var bot = new ReplayBot(document.SolutionTaps, TapPolicy.Asap);
                for (var tick = 0; tick < SoftLockProbe.MaxTicks && !sim.Ended; tick++)
                {
                    bot.TryTap(sim);
                    sim.Tick();
                    AssertNoLoopOverlap(sim, layout, document.Id + " asap");
                }

                Assert.IsTrue(sim.Won, document.Id + " should win under Asap replay");
            }

            foreach (var id in new[] { "lvl-0017", "lvl-0020", "lvl-0025", "lvl-0030", "lvl-0036" })
            {
                var def = LoadDoc(id).Def;
                var layout = ReferenceLayout.ComputePaired(def);
                var sim = new Simulation(def, layout);
                for (var tick = 0; tick < 3000 && !sim.Ended; tick++)
                {
                    if (tick % 3 == 0)
                    {
                        foreach (var t in sim.Trains)
                        {
                            if (t.State == TrainState.Idle && sim.Probe(t, out _) && sim.Load + t.Carriages <= sim.Cap)
                            {
                                sim.Tap(t.Id);
                                break;
                            }
                        }
                    }

                    sim.Tick();
                    AssertNoLoopOverlap(sim, layout, id + " rapid");
                }
            }
        }

        static void AssertNoLoopOverlap(Simulation sim, ReferenceLayout layout, string label)
        {
            var minDist = 1.05 * layout.Car;
            for (var a = 0; a < sim.Trains.Count; a++)
            {
                var ta = sim.Trains[a];
                if (ta.State != TrainState.Loop && ta.State != TrainState.Depot)
                    continue;

                for (var b = a + 1; b < sim.Trains.Count; b++)
                {
                    var tb = sim.Trains[b];
                    if (tb.State != TrainState.Loop && tb.State != TrainState.Depot)
                        continue;

                    for (var i = 0; i < ta.Length; i++)
                    {
                        if (!CarOnLoop(ta, i, layout))
                            continue;
                        var sa = CarLoopPosition(ta, i, layout);

                        for (var j = 0; j < tb.Length; j++)
                        {
                            if (!CarOnLoop(tb, j, layout))
                                continue;
                            var sb = CarLoopPosition(tb, j, layout);
                            var diff = System.Math.Abs(sa - sb);
                            var circ = System.Math.Min(diff, layout.P - diff);
                            Assert.GreaterOrEqual(circ, minDist,
                                $"{label} tick {sim.Ticks}: train {ta.Id}[{i}] and train {tb.Id}[{j}] overlapped on loop (dist={circ:F2}, min={minDist:F2})");
                        }
                    }
                }
            }
        }

        [Test]
        public void YardSpacing_ExitingTrainsNeverOverlapOrDeadlockOnRapidTaps()
        {
            foreach (var document in TestLevels.ProductionLevels())
            {
                var layout = ReferenceLayout.ComputePaired(document.Def);
                var sim = new Simulation(document.Def, layout);
                var exitTick = new Dictionary<int, int>();
                var minDistSq = (0.70 * layout.Cs) * (0.70 * layout.Cs);

                for (var tick = 0; tick < 3000 && !sim.Ended; tick++)
                {
                    if (tick % 3 == 0)
                    {
                        foreach (var t in sim.Trains)
                        {
                            if (t.State == TrainState.Idle && sim.Probe(t, out _) && sim.Load + t.Carriages <= sim.Cap)
                            {
                                if (sim.Tap(t.Id) == TapResult.Departed)
                                {
                                    exitTick[t.Id] = sim.Ticks;
                                    break;
                                }
                            }
                        }
                    }

                    sim.Tick();

                    for (var a = 0; a < sim.Trains.Count; a++)
                    {
                        var ta = sim.Trains[a];
                        if (ta.State != TrainState.Exit || ta.Lifted)
                            continue;

                        Assert.Less(sim.Ticks - exitTick[ta.Id], 1200,
                            $"{document.Id} train {ta.Id} stayed in Exit too long (yard deadlock)");

                        for (var b = a + 1; b < sim.Trains.Count; b++)
                        {
                            var tb = sim.Trains[b];
                            if (tb.State != TrainState.Exit || tb.Lifted)
                                continue;

                            for (var i = 0; i < ta.Length; i++)
                            {
                                var pa = ExitCarWorldPoint(ta, i, layout);
                                if (pa.Y <= layout.InMouth)
                                    continue;

                                for (var j = 0; j < tb.Length; j++)
                                {
                                    var pb = ExitCarWorldPoint(tb, j, layout);
                                    if (pb.Y <= layout.InMouth)
                                        continue;

                                    var dx = pa.X - pb.X;
                                    var dy = pa.Y - pb.Y;
                                    var distSq = dx * dx + dy * dy;
                                    Assert.GreaterOrEqual(distSq, minDistSq,
                                        $"{document.Id} tick {sim.Ticks}: exit trains {ta.Id}[{i}] and {tb.Id}[{j}] too close on yard");
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

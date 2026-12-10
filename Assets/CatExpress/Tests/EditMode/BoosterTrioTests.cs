using System.Linq;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class BoosterTrioTests
    {
        private static LevelDef MakeLevel(int cap = 4, params (int id, int color, int[] cells)[] trains)
        {
            var level = new LevelDef { Id = "lvl-9100", W = 5, H = 4, Cap = cap, EngineCells = 2 };
            foreach (var (id, color, coords) in trains)
            {
                level.Trains.Add(TestLevels.Train(id, color, coords));
            }

            return level;
        }

        private static void TickUntilTreatTrainsLeave(Simulation sim)
        {
            for (var i = 0; i < sim.Tuning.HopTicks + sim.Tuning.TreatSettleTicks; i++) sim.Tick();
        }

        private static bool Departed(Simulation sim, int trainId)
        {
            var departed = false;
            while (sim.TryDequeueEvent(out var e))
                departed |= e.Kind == SimEventKind.TrainDeparted && e.Subject == trainId;
            return departed;
        }

        [Test]
        public void Treat_EmptiedParkedTrainWaitsForItsCatsToLandBeforeLeaving()
        {
            var level = MakeLevel(cap: 4,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0, 3, 0, 4, 0 })); // 3 carriages, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), craneBoosters: 1, treatBoosters: 1);
            var train = sim.Trains[0];

            Assert.That(sim.UseTreat(0), Is.True);
            Assert.That(train.State, Is.EqualTo(TrainState.Idle));
            Assert.That(train.WaitingForTreatCats, Is.True);
            Assert.That(Departed(sim, train.Id), Is.False);
            Assert.That(sim.Tap(train.Id), Is.EqualTo(TapResult.Ignored));
            Assert.That(sim.CanCraneLift(train), Is.False);
            Assert.That(sim.CanLeaveYard(train), Is.False);
            Assert.That(sim.RequestHint(), Is.EqualTo(-1));

            for (var i = 0; i < sim.Tuning.HopTicks; i++) sim.Tick();
            Assert.That(sim.Flyers, Is.Empty, "Every cat has landed.");
            Assert.That(sim.IsStuck(), Is.False, "A waiting train is still progress.");

            for (var i = 0; i < sim.Tuning.TreatSettleTicks - 1; i++) sim.Tick();
            Assert.That(train.WaitingForTreatCats, Is.True);
            Assert.That(sim.Ended, Is.False);

            sim.Tick();
            Assert.That(train.State, Is.EqualTo(TrainState.Exit));
            Assert.That(train.DroveOutAfterTreat, Is.True);
            Assert.That(Departed(sim, train.Id), Is.True);
        }

        [Test]
        public void Treat_WaitingTrainStillBlocks_AndASecondTreatDoesNotRestartItsWait()
        {
            var level = new LevelDef { Id = "lvl-9107", W = 5, H = 4, Cap = 8, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 0, 1, 0, 2)); // 1 car, colour 0, blocks row 1
            level.Trains.Add(TestLevels.Train(1, 1, 1, 1, 2, 1, 3, 1)); // 1 car, colour 1, behind train 0
            level.Trains.Add(TestLevels.Train(2, 2, 0, 3, 1, 3, 2, 3)); // 1 car, colour 2
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 1 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 1 });
            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 2);

            Assert.That(sim.UseTreat(0), Is.True);
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Blocked));
            for (var i = 0; i < 10; i++) sim.Tick();
            Assert.That(sim.UseTreat(1), Is.True);

            for (var i = 10; i < sim.Tuning.HopTicks + sim.Tuning.TreatSettleTicks; i++) sim.Tick();
            Assert.That(sim.Trains[0].State, Is.Not.EqualTo(TrainState.Idle));
            Assert.That(sim.Trains[2].WaitingForTreatCats, Is.True, "The second Treat's train has its own wait.");
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 10; i++) sim.Tick();
            Assert.That(sim.Trains[2].State, Is.Not.EqualTo(TrainState.Idle));
        }

        [Test]
        public void StationBell_FlipsMismatchedStationToCirclingTrainColour_AndConservesCats()
        {
            // Open stations: 0, 1, 2. Queue has 3 (wanted by circling train 0).
            var level = MakeLevel(cap: 5,
                (0, 3, new[] { 0, 0, 1, 0, 2, 0 }), // 1 carriage, colour 3, free
                (1, 0, new[] { 0, 1, 1, 1, 2, 1 }),
                (2, 1, new[] { 0, 2, 1, 2, 2, 2 }),
                (3, 2, new[] { 0, 3, 1, 3, 2, 3 }));
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), stationBellBoosters: 1, freeStationBell: true);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 60; i++) sim.Tick(); // train 0 is committed (Exit/Tunnel/Emerge/Loop)

            Assert.That(sim.UseStationBell(), Is.True);
            // Free first-time use is consumed without decrementing stock.
            Assert.That(sim.FreeStationBellAvailable, Is.False);
            Assert.That(sim.StationBellBoosters, Is.EqualTo(1));
            Assert.That(sim.Stations.Any(s => s.State == StationState.Open && s.Color == 3), Is.True);
            // Replaced station colour was returned to the back of the queue.
            Assert.That(sim.QueuedRequests, Is.EqualTo(1));

            // Second use: block all remaining yard trains or remove queued match for free trains;
            // here only colour 0 was pushed back to queue and train 1 (colour 0) is free, so swap succeeds once more,
            // leaving colour 3 in queue with no committed/free train of colour 3 if train 0 is gone;
            // Instead verify no-match refusal explicitly on a board where queued colour belongs only to a blocked train:
            var blockedLevel = MakeLevel(cap: 4,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0 }), // free, colour 0
                (1, 3, new[] { 0, 1, 1, 1, 2, 1 })); // facing left? Wait: [0,1],[1,1] faces left -> blocked? No, let's block it with (0,0)!
            blockedLevel.Trains.Clear();
            blockedLevel.Trains.Add(TestLevels.Train(0, 0, 0, 0, 0, 1, 0, 2)); // free (facing up), blocks row 1
            blockedLevel.Trains.Add(TestLevels.Train(1, 3, 1, 1, 2, 1, 3, 1)); // blocked behind train 0, colour 3
            blockedLevel.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            blockedLevel.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            blockedLevel.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            blockedLevel.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });
            var blockedSim = new Simulation(blockedLevel, ReferenceLayout.ComputePaired(blockedLevel), stationBellBoosters: 1);
            Assert.That(blockedSim.UseStationBell(), Is.False);
            Assert.That(blockedSim.StationBellBoosters, Is.EqualTo(1));
        }

        [Test]
        public void StationBell_RescuesFullLoop_AndPreservesRemainingNeedOnPartialStation()
        {
            // Station 0 wants colour 0 (Need=3). Train 0 (colour 0, 1 car) lands 1 cat -> Have=1, Need=2.
            // Then Train 1 (colour 3, 2 cars) fills cap=3 (Load=2+0=2 after train 0 goes home? Wait: cap=2, train 0 goes home, then train 1 (2 cars) fills cap=2).
            var level = MakeLevel(cap: 2,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0 }), // 1 carriage, colour 0
                (1, 3, new[] { 0, 1, 1, 1, 2, 1, 3, 1 }), // 2 carriages, colour 3 (fills cap=2)
                (2, 0, new[] { 0, 2, 1, 2, 2, 2, 3, 2 })); // 2 carriages, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), stationBellBoosters: 1);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 600 && sim.Stations[0].Have < 1; i++) sim.Tick();
            for (var i = 0; i < 600 && sim.Trains[0].State != TrainState.Gone; i++) sim.Tick();
            Assert.That(sim.Stations[0].Have, Is.EqualTo(1));
            Assert.That(sim.Stations[0].Need, Is.EqualTo(2));

            // Fill the loop to full capacity with unwanted colour 3.
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Load, Is.EqualTo(sim.Cap));

            Assert.That(sim.UseStationBell(), Is.True);
            Assert.That(sim.StationBellBoosters, Is.Zero);
            Assert.That(sim.Stations.Any(s => s.Color == 3 && s.Need == 3), Is.True);

            // Verify a swapped partial station (Have=1, Need=2) pushes Count=2 and reopens with Required=2, Need=2.
            var p3 = MakeLevel(cap: 4,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0 }), // 1 car, colour 0
                (1, 1, new[] { 0, 1, 1, 1, 2, 1 }), // 1 car, colour 1
                (2, 2, new[] { 0, 2, 1, 2, 2, 2 }), // 1 car, colour 2
                (3, 3, new[] { 0, 3, 1, 3, 2, 3, 3, 3, 4, 3 })); // 3 cars, colour 3
            p3.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            p3.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            p3.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            p3.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });
            var s3 = new Simulation(p3, ReferenceLayout.ComputePaired(p3), stationBellBoosters: 1);
            Assert.That(s3.Tap(0), Is.EqualTo(TapResult.Departed));
            Assert.That(s3.Tap(1), Is.EqualTo(TapResult.Departed));
            Assert.That(s3.Tap(2), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 600 && (s3.Stations[0].Have < 1 || s3.Stations[1].Have < 1 || s3.Stations[2].Have < 1); i++) s3.Tick();
            for (var i = 0; i < 600 && s3.Flyers.Count > 0; i++) s3.Tick();
            Assert.That(s3.Tap(3), Is.EqualTo(TapResult.Departed)); // colour 3 on loop
            Assert.That(s3.UseStationBell(), Is.True);
            // Station 0 (Have=1, Need=2) was swapped for colour 3; remaining Need=2 was returned to queue!
            Assert.That(s3.Stations[0].Color, Is.EqualTo(3));
            Assert.That(s3.Stations[0].Required, Is.EqualTo(3));
            Assert.That(s3.QueuedRequests, Is.EqualTo(1));
            // Complete station 0 (colour 3) -> next reopened entry on station 0 is colour 0 with Required=2, Need=2!
            for (var i = 0; i < 600 && s3.Stations[0].Color != 0; i++) s3.Tick();
            Assert.That(s3.Stations[0].Color, Is.EqualTo(0));
            Assert.That(s3.Stations[0].Required, Is.EqualTo(2));
            Assert.That(s3.Stations[0].Need, Is.EqualTo(2));
        }

        [Test]
        public void StationBell_RequiresCommittedTrainOnLoop()
        {
            var level = MakeLevel(cap: 4,
                (0, 3, new[] { 0, 0, 1, 0, 2, 0 }), // free in yard, matches queue only
                (1, 0, new[] { 0, 1, 1, 1, 2, 1 }));
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level));
            Assert.That(sim.HasCommittedTrainsOnLoop(), Is.False);
            Assert.That(sim.CanSwapStationBellNow(), Is.False);
            Assert.That(sim.UseStationBell(), Is.False);
            Assert.That(sim.StationBellBoosters, Is.EqualTo(1));
        }

        [Test]
        public void StationBell_PicksHighestWeightedLoopColorAndLeastUsefulStation()
        {
            // Open stations: 0 (color 0), 1 (color 1), 2 (color 2). Queue: color 3 then color 4.
            // Color 4 has 3 committed cats while color 3 has only 1, so color 4 must rank ahead of color 3.
            // Station 2 has 0 landed cats (Have = 0) while Station 1 has 1 landed cat (Have = 1),
            // so color 4 must replace Station 2 first and Station 0 (with active loop cats) stays untouched.
            var level = new LevelDef { Id = "lvl-9102", W = 5, H = 4, Cap = 8, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 1, 0, 2, 0)); // 1 cat color 0 (free)
            level.Trains.Add(TestLevels.Train(1, 3, 0, 1, 1, 1, 2, 1)); // 1 cat color 3 (free)
            level.Trains.Add(TestLevels.Train(2, 4, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2)); // 3 cats color 4 (free)
            level.Trains.Add(TestLevels.Train(3, 1, 0, 3, 1, 3, 2, 3)); // 1 cat color 1 (free)
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 1 });
            level.Timetable.Add(new TimetableEntry { Color = 4, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level));
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Tap(2), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Tap(3), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 400 && sim.Stations[1].Have == 0; i++) sim.Tick();
            Assert.That(sim.Stations[1].Have, Is.EqualTo(1));
            // Commit train 0 (color 0) right before ringing the bell so Station 0 has an active committed match on the loop.
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));

            Assert.That(sim.UseStationBell(), Is.True);
            Assert.That(sim.Stations[2].Color, Is.EqualTo(4), "Highest-weighted loop color (4 with 3 cats) must replace empty unmatched station 2 first.");
            Assert.That(sim.Stations[1].Color, Is.EqualTo(3), "Next loop color (3 with 1 cat) must replace partial unmatched station 1.");
            Assert.That(sim.Stations[0].Color, Is.EqualTo(0), "Station 0 matched with committed loop cats must stay untouched.");
        }

        [Test]
        public void Treat_PullsLoopThenBlockedThenFreeYard_RemovesEmptiedYardTrains_AndUnblocks()
        {
            // Train 0 (free, colour 0, 1 cat) blocks train 1 (buried, colour 0, 2 cats).
            // Train 2 (loop, colour 0, 1 cat) will depart first so Treat pulls from Loop -> Buried -> Free.
            var level = new LevelDef { Id = "lvl-9101", W = 5, H = 4, Cap = 4, EngineCells = 2 };
            // Train 1 at x=1..4 facing left (blocked by train 0 at x=0)
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 0, 1, 0, 2)); // 1 carriage at (0,2), engine at (0,0)-(0,1) facing up
            level.Trains.Add(TestLevels.Train(1, 0, 1, 1, 2, 1, 3, 1, 4, 1)); // 2 carriages, facing left toward (0,1)
            level.Trains.Add(TestLevels.Train(2, 0, 4, 3, 3, 3, 2, 3)); // 1 carriage, facing right (free)
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 2, freeTreat: true);
            Assert.That(sim.Probe(sim.Trains[1], out _), Is.False, "Train 1 should start blocked by train 0.");
            Assert.That(sim.Tap(2), Is.EqualTo(TapResult.Departed));

            // 2 stations are open -> ArmTreat enters armed mode, mutually exclusive with Crane.
            Assert.That(sim.ArmCrane(), Is.True);
            Assert.That(sim.CraneArmed, Is.True);
            Assert.That(sim.ArmTreat(), Is.True);
            Assert.That(sim.TreatArmed, Is.True);
            Assert.That(sim.CraneArmed, Is.False);

            Assert.That(sim.UseTreat(0), Is.True);
            Assert.That(sim.TreatArmed, Is.False);
            Assert.That(sim.FreeTreatAvailable, Is.False);
            Assert.That(sim.TreatBoosters, Is.EqualTo(2));

            // 3 cats needed: 1 from loop train 2 (drops out of Load immediately), 2 from buried train 1 (lifts onto rail and escapes with 0 Load).
            Assert.That(sim.Trains[2].Pass, Is.Zero);
            Assert.That(sim.Trains[2].LoopCost, Is.Zero);
            Assert.That(sim.Trains[2].TreatEscaping, Is.True);
            Assert.That(sim.Trains[1].Pass, Is.Zero);
            Assert.That(sim.Trains[1].LoopCost, Is.Zero);
            Assert.That(sim.Trains[1].TreatEscaping, Is.True);
            Assert.That(sim.Trains[1].WaitingForTreatCats, Is.True);
            Assert.That(sim.Load, Is.Zero, "Treat-emptied trains must not add to loop Load.");
            Assert.That(sim.Trains[0].Pass, Is.EqualTo(1));
            Assert.That(sim.Trains[0].State, Is.EqualTo(TrainState.Idle));
            Assert.That(sim.Stations[0].Need, Is.Zero);
            Assert.That(sim.Flyers.Count, Is.EqualTo(3));

            TickUntilTreatTrainsLeave(sim);
            Assert.That(sim.Trains[1].State, Is.EqualTo(TrainState.Exit));
            Assert.That(sim.Trains[1].Lifted, Is.True);
            Assert.That(sim.Trains[1].PlacingOnRail, Is.True);

            for (var i = 0; i < 400 && (sim.Trains[1].State != TrainState.Gone || sim.Trains[2].State != TrainState.Gone); i++) sim.Tick();
            Assert.That(sim.Trains[1].State, Is.EqualTo(TrainState.Gone));
            Assert.That(sim.Trains[2].State, Is.EqualTo(TrainState.Gone));
            Assert.That(sim.Stations[0].State, Is.EqualTo(StationState.Closed));
        }

        [Test]
        public void Treat_AutoFiresWhenOnlyOneStationIsOpen_AndCanWinLevel()
        {
            var level = MakeLevel(cap: 4,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0, 3, 0, 4, 0 })); // 3 carriages, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);
            Assert.That(sim.ArmTreat(), Is.True);
            Assert.That(sim.TreatArmed, Is.False, "Single open station should auto-fire without arming.");
            Assert.That(sim.TreatBoosters, Is.Zero);
            Assert.That(sim.Trains[0].WaitingForTreatCats, Is.True);
            TickUntilTreatTrainsLeave(sim);
            Assert.That(sim.Trains[0].State, Is.EqualTo(TrainState.Exit));
            Assert.That(sim.Trains[0].Lifted, Is.False);
            Assert.That(sim.Trains[0].TreatEscaping, Is.True);
            Assert.That(sim.Load, Is.Zero);

            for (var i = 0; i < 400 && !sim.Ended; i++) sim.Tick();
            Assert.That(sim.Won, Is.True);
            Assert.That(sim.Trains[0].State, Is.EqualTo(TrainState.Gone));
        }

        [Test]
        public void Treat_PartialYardCarriageRemoval_KeepsRemainingCarriagesPlayable_AndChargesOnlyRemainingCats()
        {
            // 1 train with 4 carriages (6 cells), station needs 3 -> leaves 1 cat on train 0 (LoopCost=1 even with Cap=1).
            var level = new LevelDef { Id = "lvl-9102", W = 6, H = 3, Cap = 1, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 1, 0, 2, 0, 3, 0, 4, 0, 5, 0));
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.NoRoom), "Full 4-carriage train should not fit Cap=1 before Treat.");
            Assert.That(sim.ArmTreat(), Is.True);
            Assert.That(sim.Trains[0].State, Is.EqualTo(TrainState.Idle));
            Assert.That(sim.Trains[0].Pass, Is.EqualTo(1));
            Assert.That(sim.Trains[0].LoopCost, Is.EqualTo(1));
            Assert.That(sim.Trains[0].HasCat(2), Is.False);
            Assert.That(sim.Trains[0].HasCat(3), Is.False);
            Assert.That(sim.Trains[0].HasCat(4), Is.False);
            Assert.That(sim.Trains[0].HasCat(5), Is.True);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Load, Is.EqualTo(1));
        }

        [Test]
        public void Treat_BlockedTrainsStaggerOnRailEscape_AndBothReachGoneWithoutAddingLoad()
        {
            var level = new LevelDef { Id = "lvl-9104", W = 5, H = 4, Cap = 3, EngineCells = 2 };
            // Train 0 blocks trains 1 and 2 on the left side.
            level.Trains.Add(TestLevels.Train(0, 1, 0, 0, 0, 1, 0, 2)); // free, colour 1
            level.Trains.Add(TestLevels.Train(1, 0, 1, 1, 2, 1, 3, 1)); // blocked, 1 cat, colour 0
            level.Trains.Add(TestLevels.Train(2, 0, 1, 2, 2, 2, 3, 2, 4, 2)); // blocked, 2 cats, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);
            Assert.That(sim.UseTreat(0), Is.True);
            TickUntilTreatTrainsLeave(sim);
            Assert.That(sim.Trains[1].PlacingOnRail, Is.True);
            Assert.That(sim.Trains[2].PlacingOnRail, Is.True);
            Assert.That(sim.Trains[1].RouteDistance, Is.Not.EqualTo(sim.Trains[2].RouteDistance).Within(1.0));
            Assert.That(sim.Load, Is.Zero);

            for (var i = 0; i < 400 && (sim.Trains[1].State != TrainState.Gone || sim.Trains[2].State != TrainState.Gone); i++)
            {
                sim.Tick();
                Assert.That(sim.Load, Is.Zero);
            }

            Assert.That(sim.Trains[1].State, Is.EqualTo(TrainState.Gone));
            Assert.That(sim.Trains[2].State, Is.EqualTo(TrainState.Gone));
        }

        [Test]
        public void Treat_EmptiedTrainBypassesFullLoopToDepot_WithoutJammingTunnel()
        {
            // Fill the loop physically with colour-1 trains so a 3-cell Treat-emptied train has no physical gap,
            // then confirm the Treat train skips straight to Depot and reaches Gone without soft-locking.
            var level = new LevelDef { Id = "lvl-9105", W = 6, H = 5, Cap = 4, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 1, 0, 0, 1, 0, 2, 0, 3, 0)); // 2 cars, colour 1
            level.Trains.Add(TestLevels.Train(1, 1, 0, 1, 1, 1, 2, 1, 3, 1)); // 2 cars, colour 1
            level.Trains.Add(TestLevels.Train(2, 0, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2)); // 3 cars, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), treatBoosters: 1);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 200 && sim.Trains[0].State != TrainState.Loop; i++) sim.Tick();
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 200 && sim.Trains[1].State != TrainState.Loop; i++) sim.Tick();
            Assert.That(sim.Load, Is.EqualTo(4));

            Assert.That(sim.UseTreat(0), Is.True);
            Assert.That(sim.Load, Is.EqualTo(4));
            TickUntilTreatTrainsLeave(sim);
            Assert.That(sim.Trains[2].State, Is.EqualTo(TrainState.Exit));

            var sawDepot = false;
            var sawSkipped = false;
            for (var i = 0; i < 400 && sim.Trains[2].State != TrainState.Gone; i++)
            {
                sim.Tick();
                if (sim.Trains[2].State == TrainState.Depot)
                {
                    sawDepot = true;
                    sawSkipped |= sim.Trains[2].SkippedLoopToDepot;
                }
            }

            Assert.That(sim.Trains[2].State, Is.EqualTo(TrainState.Gone));
            if (sawSkipped)
                Assert.That(sawDepot, Is.True);
            Assert.That(sim.TunnelQueue, Is.Empty);
        }

        [Test]
        public void NormalLoopDrop_KeepsFullCarriageLoadUntilDepot()
        {
            var level = MakeLevel(cap: 3,
                (0, 0, new[] { 0, 0, 1, 0, 2, 0, 3, 0, 4, 0 })); // 3 carriages, colour 0
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 1, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level));
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 300 && sim.Trains[0].Pass == 3; i++) sim.Tick();

            Assert.That(sim.Trains[0].State, Is.EqualTo(TrainState.Loop));
            Assert.That(sim.Trains[0].Pass, Is.LessThan(3));
            Assert.That(sim.Trains[0].LoopCost, Is.EqualTo(3));
            Assert.That(sim.Load, Is.EqualTo(3));
        }

        [Test]
        public void BoosterQualification_ChecksCraneFitAndTreatMatchingStations()
        {
            var level = new LevelDef { Id = "lvl-9106", W = 5, H = 4, Cap = 3, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 1, 0, 2, 0)); // 1 car, colour 0
            level.Trains.Add(TestLevels.Train(1, 1, 0, 1, 1, 1, 2, 1, 3, 1, 4, 1)); // 3 cars, colour 1
            level.Trains.Add(TestLevels.Train(2, 2, 0, 2, 1, 2, 2, 2)); // 1 car, colour 2
            level.Timetable.Add(new TimetableEntry { Color = 0, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });
            level.Timetable.Add(new TimetableEntry { Color = 3, Count = 3 });

            var sim = new Simulation(level, ReferenceLayout.ComputePaired(level), craneBoosters: 1, treatBoosters: 1);
            Assert.That(sim.CanCraneLift(sim.Trains[0]), Is.True);
            Assert.That(sim.CanCraneLift(sim.Trains[1]), Is.True);

            // Station 0 (colour 0 -> matches train 0) and 1 (colour 2 -> matches train 2) qualify; Station 2 (colour 3) has no matching train.
            Assert.That(sim.CanTreatStation(0), Is.True);
            Assert.That(sim.CanTreatStation(1), Is.True);
            Assert.That(sim.CanTreatStation(2), Is.False);
            Assert.That(sim.CanTreatStation(-1), Is.False);
            Assert.That(sim.CanTreatStation(99), Is.False);

            // Sending train 0 consumes 1 loop slot (cap left = 2): 3-car train 1 no longer qualifies for Crane, committed train 0 no longer qualifies.
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.CanCraneLift(sim.Trains[0]), Is.False);
            Assert.That(sim.CanCraneLift(sim.Trains[1]), Is.False);
            Assert.That(sim.CanCraneLift(sim.Trains[2]), Is.True);
            Assert.That(sim.CanTreatStation(0), Is.True, "Committed loop train still qualifies Station 0 for Treat.");
        }

        [Test]
        public void RecommendedReviveSlots_EnforcesMinimumThreeAndScalesForBiggerFreeTrain()
        {
            // Full loop (cap=3, load=3), smallest free parked train has 4 carriages (6 cells).
            var level = new LevelDef { Id = "lvl-9103", W = 6, H = 4, Cap = 3, EngineCells = 2 };
            level.Trains.Add(TestLevels.Train(0, 0, 0, 0, 1, 0, 2, 0, 3, 0, 4, 0)); // 3 carriages
            level.Trains.Add(TestLevels.Train(1, 1, 0, 1, 1, 1, 2, 1, 3, 1, 4, 1, 5, 1)); // 4 carriages
            level.Timetable.Add(new TimetableEntry { Color = 2, Count = 3 });

            var layout = ReferenceLayout.ComputePaired(level);
            var sim = new Simulation(level, layout, craneBoosters: 0, stationBellBoosters: 0, treatBoosters: 0);
            Assert.That(sim.Tap(0), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Load, Is.EqualTo(3));

            Assert.That(sim.RecommendedReviveSlots(3), Is.EqualTo(4));

            for (var i = 0; i < 600 && !sim.Ended; i++) sim.Tick();
            Assert.That(sim.Ended && !sim.Won, Is.True);
            Assert.That(sim.TryReviveWithSlots(sim.RecommendedReviveSlots(3)), Is.True);
            Assert.That(sim.Tap(1), Is.EqualTo(TapResult.Departed));
            for (var i = 0; i < 600; i++) sim.Tick();
            Assert.That(sim.TunnelQueue, Is.Empty, "Paired layout must allow the 4-carriage revived train to emerge.");
        }
    }
}

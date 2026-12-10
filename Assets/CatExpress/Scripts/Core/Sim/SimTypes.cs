using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;

namespace CatExpress.Core.Sim
{
    /// <summary>Where a train is in its journey. Append only: values may be stored in replays.</summary>
    public enum TrainState
    {
        /// <summary>Parked in the yard.</summary>
        Idle = 0,

        /// <summary>Riding the yard lane to the input portal (or being lifted by the crane).</summary>
        Exit = 1,

        /// <summary>Waiting in the tunnel queue for a gap on the loop.</summary>
        Tunnel = 2,

        /// <summary>Coming out of the output portal onto the loop.</summary>
        Emerge = 3,

        /// <summary>Circling the loop.</summary>
        Loop = 4,

        /// <summary>Empty and heading home along the depot branch.</summary>
        Depot = 5,

        /// <summary>In the cat house; done.</summary>
        Gone = 6,
    }

    /// <summary>State of one station.</summary>
    public enum StationState
    {
        Closed = 0,
        Open = 1,
        Done = 2,
    }

    /// <summary>What a tap did.</summary>
    public enum TapResult
    {
        /// <summary>The level has ended, or the train is unknown or not parked.</summary>
        Ignored = 0,

        /// <summary>Not enough loop space ("No room!").</summary>
        NoRoom = 1,

        /// <summary>The crane lifted the train over the blockers.</summary>
        CraneLifted = 2,

        /// <summary>A train blocks the way ("Toot!").</summary>
        Blocked = 3,

        /// <summary>The train left the yard.</summary>
        Departed = 4,

        /// <summary>The train's padlock is shut: its key train is still parked.</summary>
        Locked = 5,
    }

    /// <summary>Kinds of events the simulation queues for the views. Append only.</summary>
    public enum SimEventKind
    {
        TrainDeparted = 0,
        Toot = 1,
        NoRoom = 2,
        CraneLifted = 3,
        TrainInTunnel = 4,
        TrainEmerged = 5,
        TrainOnLoop = 6,
        CatHopped = 7,
        CatLanded = 8,
        StationDone = 9,
        StationOpened = 10,
        StationClosed = 11,
        TrainHome = 12,
        TrainGone = 13,
        StuckHint = 14,
        OutOfMoves = 15,
        Won = 16,
        LoopExtended = 17,
        CraneArmed = 18,
        Hint = 19,
        StationBellUsed = 20,
        TreatArmed = 21,
        TreatUsed = 22,

        /// <summary>A locked train was tapped. Subject is that train, Other its key train.</summary>
        TrainLocked = 23,

        /// <summary>A key train left the yard. Subject is the train that is now unlocked, Other the key train.</summary>
        TrainUnlocked = 24,
    }

    /// <summary>One event. The meaning of <see cref="Other"/> and <see cref="Value"/> depends on the kind.</summary>
    public readonly struct SimEvent
    {
        public readonly SimEventKind Kind;

        /// <summary>The tick the event happened on.</summary>
        public readonly int Tick;

        /// <summary>Train id, station index, or -1.</summary>
        public readonly int Subject;

        /// <summary>A second id (the blocking train, the station a cat hops to), or -1.</summary>
        public readonly int Other;

        /// <summary>A number (the slot a cat takes, the carriage index), or 0.</summary>
        public readonly int Value;

        public SimEvent(SimEventKind kind, int tick, int subject, int other = -1, int value = 0)
        {
            Kind = kind;
            Tick = tick;
            Subject = subject;
            Other = other;
            Value = value;
        }

        public override string ToString() => Tick + ":" + Kind + "(" + Subject + "," + Other + "," + Value + ")";
    }

    /// <summary>Timings of the simulation, in ticks at 60 Hz, rounded up from the GDD's seconds.</summary>
    public sealed class SimTuning
    {
        /// <summary>A cat's flight to its platform, 0.38 s.</summary>
        public int HopTicks = 23;

        /// <summary>How long a finished station stays "done" before it reopens, 0.7 s.</summary>
        public int DonePauseTicks = 42;

        /// <summary>How long the level must be stuck before the hint or fail state shows, 0.9 s.</summary>
        public int StuckGraceTicks = 54;

        /// <summary>The crane lifts a train for this many seconds.</summary>
        public double CraneLiftSeconds = 0.6;

        /// <summary>How long the "stuck" hint stays before it may show again, 2.5 s.</summary>
        public int StuckHintTicks = 150;

        /// <summary>Loop cars the +2 loop booster adds.</summary>
        public int ExtraLoopCars = 2;

        /// <summary>How long a Treat-emptied parked train still waits after its cats have landed, 0.25 s.</summary>
        public int TreatSettleTicks = 15;

        /// <summary>Seconds for Treat to lift a blocked emptied train onto the yard rail.</summary>
        public double TreatRailPlaceSeconds = 0.45;

        /// <summary>Speed multiplier for Treat-emptied trains escaping along clear tracks.</summary>
        public double TreatEscapeSpeedMultiplier = 1.8;
    }

    /// <summary>A train in play. Read it; only <see cref="Simulation"/> changes it.</summary>
    public sealed class Train
    {
        internal Train(TrainDef def, int engineCells)
        {
            Def = def;
            Id = def.Id;
            Color = def.Color;
            Length = def.Cells.Count;
            EngineCells = engineCells;
            Carriages = def.Carriages(engineCells);
            LoopCost = Carriages;
            Pass = Carriages;
            CarHasCat = new bool[Length];
            for (var j = EngineCells; j < Length; j++)
            {
                CarHasCat[j] = true;
            }
        }

        public TrainDef Def { get; }

        public int Id { get; }

        public int Color { get; }

        /// <summary>The left or right tunnel assigned when the train departs.</summary>
        public int Portal { get; internal set; }

        /// <summary>Cells including the engine.</summary>
        public int Length { get; }

        public int EngineCells { get; }

        /// <summary>Passenger carriages. Only these count toward loop capacity.</summary>
        public int Carriages { get; }

        /// <summary>Effective loop-capacity cost; reduced by Treat cat extractions.</summary>
        public int LoopCost { get; internal set; }

        public TrainState State { get; internal set; }

        /// <summary>Carriages that still hold a cat.</summary>
        public int Pass { get; internal set; }

        /// <summary>Engine slots never hold cats.</summary>
        internal bool[] CarHasCat { get; }

        public bool Lifted { get; internal set; }

        /// <summary>True while a blocked Treat-emptied yard train arcs from its parked cells onto the yard rail.</summary>
        public bool PlacingOnRail { get; internal set; }

        /// <summary>True when this train was emptied by Treat and escapes swiftly with zero loop cost.</summary>
        public bool TreatEscaping { get; internal set; }

        /// <summary>True while a Treat-emptied train is still parked, waiting for its cats to land. It cannot be tapped.</summary>
        public bool WaitingForTreatCats => State == TrainState.Idle && TreatEscaping;

        /// <summary>The tick a waiting Treat-emptied train leaves its cells.</summary>
        internal int TreatDepartTick { get; set; }

        /// <summary>True when that train had a clear path and drove out, so it packs up like any departure.</summary>
        public bool DroveOutAfterTreat { get; internal set; }

        /// <summary>True when a Treat-emptied train bypassed a physically full loop straight into the depot.</summary>
        public bool SkippedLoopToDepot { get; internal set; }

        /// <summary>Crane lift progress, 0 to 1.</summary>
        public double Lift { get; internal set; }

        public Route Route { get; internal set; }

        /// <summary>Distance along <see cref="Route"/> (exit or emerge).</summary>
        public double RouteDistance { get; internal set; }

        public double MergeAt { get; internal set; }

        /// <summary>Head position along the loop, and how far the train has travelled since it joined (the tail follows).</summary>
        public double HeadS { get; internal set; }

        public double LoopDistance { get; internal set; }

        public double DepotDistance { get; internal set; }

        public bool HasCat(int carIndex) => CarHasCat[carIndex];
    }

    /// <summary>A station on the loop.</summary>
    public sealed class Station
    {
        internal Station(int index)
        {
            Index = index;
            Color = -1;
        }

        public int Index { get; }

        /// <summary>Colour it wants, or -1 while closed.</summary>
        public int Color { get; internal set; }

        /// <summary>Cats still to arrive (still on the loop or in flight not counted).</summary>
        public int Need { get; internal set; }

        /// <summary>Cats on the platform.</summary>
        public int Have { get; internal set; }

        /// <summary>Cats this request needs in total.</summary>
        public int Required { get; internal set; }

        public StationState State { get; internal set; }

        public int DoneAtTick { get; internal set; }
    }

    /// <summary>A cat in flight from a carriage to its platform.</summary>
    public sealed class Flyer
    {
        internal Flyer(Station station, int slot, int landTick, int fromTrain, int fromCar)
        {
            Station = station;
            Slot = slot;
            LandTick = landTick;
            FromTrain = fromTrain;
            FromCar = fromCar;
        }

        public Station Station { get; }

        public int Slot { get; }

        public int LandTick { get; }

        public int FromTrain { get; }

        public int FromCar { get; }
    }
}

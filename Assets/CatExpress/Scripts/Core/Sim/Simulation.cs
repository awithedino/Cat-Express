using System;
using System.Collections.Generic;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;

namespace CatExpress.Core.Sim
{
    /// <summary>
    /// The whole game state of one level and the rules that move it (GDD sections 5, 6, 19.3; plan 4.2).
    /// Pure C#: no engine types, no clock, no randomness. Time is the tick counter, 60 per second.
    /// Call <see cref="Tap"/> between ticks and <see cref="Tick"/> to advance; read state and drain events.
    /// It is a literal port of the prototype's update(): same order, same expressions, in reference-stage pixels.
    /// The one approved change is the tunnel-stuck rule (plan S1) in <see cref="IsStuck"/>.
    /// </summary>
    public sealed class Simulation
    {
        /// <summary>Seconds per tick.</summary>
        public const double Dt = 1.0 / 60.0;

        const double CraneStartLift = 0.001;

        readonly ReferenceLayout _layout;
        readonly SimTuning _tuning;
        readonly List<Train> _trains = new List<Train>();
        readonly List<Station> _stations = new List<Station>();
        readonly List<Flyer> _flyers = new List<Flyer>();
        readonly List<Train> _tunnelQueue = new List<Train>();
        readonly List<TimetableEntry> _queue = new List<TimetableEntry>();
        readonly Queue<SimEvent> _events = new Queue<SimEvent>();
        readonly double[] _prevCarS;
        readonly bool[] _hasPrevCarS;

        int _stuckSince = -1;
        bool _craneArmed;
        bool _treatArmed;
        int _craneBoosters;
        int _stationBellBoosters;
        int _treatBoosters;
        bool _freeCrane;
        bool _freeStationBell;
        bool _freeTreat;
        int _hintTrain = -1;

        public Simulation(LevelDef level, ReferenceLayout layout = null, SimTuning tuning = null,
            int craneBoosters = 1, int stationBellBoosters = 1, int treatBoosters = 1,
            bool freeCrane = false, bool freeStationBell = false, bool freeTreat = false)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            Level = level;
            _layout = layout ?? ReferenceLayout.Compute(level);
            _tuning = tuning ?? new SimTuning();

            Cap = level.Cap;
            if (craneBoosters < 0) throw new ArgumentOutOfRangeException(nameof(craneBoosters));
            if (stationBellBoosters < 0) throw new ArgumentOutOfRangeException(nameof(stationBellBoosters));
            if (treatBoosters < 0) throw new ArgumentOutOfRangeException(nameof(treatBoosters));
            _craneBoosters = craneBoosters;
            _stationBellBoosters = stationBellBoosters;
            _treatBoosters = treatBoosters;
            _freeCrane = freeCrane;
            _freeStationBell = freeStationBell;
            _freeTreat = freeTreat;

            for (var i = 0; i < level.Timetable.Count; i++)
            {
                _queue.Add(level.Timetable[i]);
            }

            for (var k = 0; k < LevelDef.DefaultStations; k++)
            {
                var st = new Station(k);
                if (_queue.Count > 0)
                {
                    Open(st, DequeueTimetable());
                }

                _stations.Add(st);
            }

            var longest = 0;
            for (var i = 0; i < level.Trains.Count; i++)
            {
                _trains.Add(new Train(level.Trains[i], level.EngineCells));
                longest = Math.Max(longest, level.Trains[i].Cells.Count);
            }

            _prevCarS = new double[longest];
            _hasPrevCarS = new bool[longest];
        }

        public LevelDef Level { get; }

        public ReferenceLayout Layout => _layout;

        public SimTuning Tuning => _tuning;

        /// <summary>Ticks run so far.</summary>
        public int Ticks { get; private set; }

        /// <summary>Loop capacity in carriages (malleable revive raises it).</summary>
        public int Cap { get; private set; }

        public int CraneBoosters => _craneBoosters;

        public int StationBellBoosters => _stationBellBoosters;

        public int TreatBoosters => _treatBoosters;

        public bool FreeCraneAvailable => _freeCrane;

        public bool FreeStationBellAvailable => _freeStationBell;

        public bool FreeTreatAvailable => _freeTreat;

        public bool CanUseCrane => _craneBoosters > 0 || _freeCrane;

        public bool CanUseStationBell => _stationBellBoosters > 0 || _freeStationBell;

        public bool CanUseTreat => _treatBoosters > 0 || _freeTreat;

        public bool CraneArmed => _craneArmed;

        public bool TreatArmed => _treatArmed;

        /// <summary>True once the level is won or out of moves.</summary>
        public bool Ended { get; private set; }

        public bool Won { get; private set; }

        /// <summary>Taps that bumped into another train ("Toot!"). Not counted for "No room!".</summary>
        public int Toots { get; private set; }

        public IReadOnlyList<Train> Trains => _trains;

        public IReadOnlyList<Station> Stations => _stations;

        public IReadOnlyList<Flyer> Flyers => _flyers;

        /// <summary>Trains waiting in the tunnel, the next one to emerge first.</summary>
        public IReadOnlyList<Train> TunnelQueue => _tunnelQueue;

        /// <summary>Colours still waiting to be given to a station.</summary>
        public int QueuedRequests => _queue.Count;

        /// <summary>The train the last hint pointed at, or -1. Cleared by a tap.</summary>
        public int HintTrainId => _hintTrain;

        /// <summary>Loop capacity cost of the trains committed to the loop (exit, tunnel, emerge, loop). Depot and Treat-emptied trains cost 0.</summary>
        public int Load
        {
            get
            {
                var sum = 0;
                for (var i = 0; i < _trains.Count; i++)
                {
                    if (Committed(_trains[i]))
                    {
                        sum += _trains[i].LoopCost;
                    }
                }

                return sum;
            }
        }

        public bool TryDequeueEvent(out SimEvent e)
        {
            if (_events.Count > 0)
            {
                e = _events.Dequeue();
                return true;
            }

            e = default;
            return false;
        }

        public int PendingEvents => _events.Count;

        static bool Committed(Train t) =>
            t.State == TrainState.Exit || t.State == TrainState.Tunnel || t.State == TrainState.Emerge || t.State == TrainState.Loop;

        void Emit(SimEventKind kind, int subject, int other = -1, int value = 0) =>
            _events.Enqueue(new SimEvent(kind, Ticks, subject, other, value));

        TimetableEntry DequeueTimetable()
        {
            var next = _queue[0];
            _queue.RemoveAt(0);
            return next;
        }

        void Open(Station st, TimetableEntry entry)
        {
            st.Color = entry.Color;
            st.Required = entry.Count;
            st.Need = entry.Count;
            st.Have = 0;
            st.State = StationState.Open;
        }

        Train Find(int id)
        {
            for (var i = 0; i < _trains.Count; i++)
            {
                if (_trains[i].Id == id)
                {
                    return _trains[i];
                }
            }

            return null;
        }

        // ---------------------------------------------------------------- yard: probe and tap

        /// <summary>Walks from the engine in its direction. Free if it leaves the board; otherwise the first parked train in the way.</summary>
        public bool Probe(Train t, out Train blocker)
        {
            var (dx, dy) = t.Def.Direction;
            var x = t.Def.Cells[0].X;
            var y = t.Def.Cells[0].Y;
            while (true)
            {
                x += dx;
                y += dy;
                if (x < 0 || y < 0 || x >= Level.W || y >= Level.H)
                {
                    blocker = null;
                    return true;
                }

                for (var i = 0; i < _trains.Count; i++)
                {
                    var o = _trains[i];
                    if (o.State != TrainState.Idle)
                    {
                        continue;
                    }

                    for (var c = 0; c < o.Def.Cells.Count; c++)
                    {
                        if (o.Def.Cells[c].X == x && o.Def.Cells[c].Y == y)
                        {
                            blocker = o;
                            return false;
                        }
                    }
                }
            }
        }

        /// <summary>True while this parked train has a padlock and its key train is still parked too.</summary>
        public bool IsLocked(Train t)
        {
            if (t == null || t.State != TrainState.Idle || t.Def.LockedBy == TrainDef.NoKey)
            {
                return false;
            }

            var key = Find(t.Def.LockedBy);
            return key != null && key.State == TrainState.Idle;
        }

        /// <summary>True if this parked train could drive out now: no padlock holds it and its path is clear. Loop room is separate.</summary>
        public bool CanLeaveYard(Train t) =>
            t != null && t.State == TrainState.Idle && !t.WaitingForTreatCats && !IsLocked(t) && Probe(t, out _);

        /// <summary>Every way out of the yard calls this once the key train is no longer parked.</summary>
        void AnnounceUnlocks(Train key)
        {
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.State == TrainState.Idle && t.Def.LockedBy == key.Id)
                {
                    Emit(SimEventKind.TrainUnlocked, t.Id, key.Id);
                }
            }
        }

        /// <summary>A tap on a parked train (GDD 6.1): locked, no room, crane lift, blocked, or departure, in that order.</summary>
        public TapResult Tap(int trainId)
        {
            var t = Find(trainId);
            if (Ended || t == null || t.State != TrainState.Idle || t.WaitingForTreatCats)
            {
                return TapResult.Ignored;
            }

            // Before anything else, so a locked tap spends nothing and leaves boosters and the hint as they were.
            if (IsLocked(t))
            {
                Emit(SimEventKind.TrainLocked, t.Id, t.Def.LockedBy);
                return TapResult.Locked;
            }

            _hintTrain = -1;
            if (_treatArmed)
            {
                _treatArmed = false;
                Emit(SimEventKind.TreatArmed, -1, -1, 0);
            }

            if (Load + t.LoopCost > Cap)
            {
                _craneArmed = false;
                Emit(SimEventKind.NoRoom, t.Id);
                return TapResult.NoRoom;
            }

            if (_craneArmed)
            {
                _craneArmed = false;
                ConsumeBooster(ref _craneBoosters, ref _freeCrane);
                t.Portal = _layout.PortalFor(t.Def);
                t.State = TrainState.Loop;
                t.Lifted = true;
                t.PlacingOnRail = false;
                t.Lift = 1;
                t.Route = null;
                t.RouteDistance = 0;
                t.HeadS = FindEmptyLoopSpot(t);
                t.LoopDistance = t.Length * _layout.Car;
                Emit(SimEventKind.CraneLifted, t.Id);
                AnnounceUnlocks(t);
                return TapResult.CraneLifted;
            }

            if (!Probe(t, out var blocker))
            {
                Toots++;
                Emit(SimEventKind.Toot, t.Id, blocker.Id);
                return TapResult.Blocked;
            }

            StartExit(t, false);
            Emit(SimEventKind.TrainDeparted, t.Id);
            AnnounceUnlocks(t);
            return TapResult.Departed;
        }

        void StartExit(Train t, bool lifted)
        {
            t.State = TrainState.Exit;
            t.Lifted = lifted;
            t.Portal = _layout.PortalFor(t.Def);
            if (!lifted)
            {
                t.Route = _layout.ExitRoute(t.Def);
                t.RouteDistance = 0;
                t.MergeAt = _layout.MergeAt(t.Route, t.Length);
            }
        }

        // ---------------------------------------------------------------- boosters and hint

        static void ConsumeBooster(ref int stock, ref bool free)
        {
            if (free)
            {
                free = false;
                return;
            }

            stock--;
        }

        void DisarmBoosters()
        {
            if (_craneArmed)
            {
                _craneArmed = false;
                Emit(SimEventKind.CraneArmed, -1, -1, 0);
            }

            if (_treatArmed)
            {
                _treatArmed = false;
                Emit(SimEventKind.TreatArmed, -1, -1, 0);
            }
        }

        /// <summary>True if Crane can lift this parked train right now (idle, no padlock and loop has space).</summary>
        public bool CanCraneLift(Train train) =>
            !Ended && train != null && train.State == TrainState.Idle && !train.WaitingForTreatCats && !IsLocked(train) &&
            Load + train.LoopCost <= Cap;

        /// <summary>
        /// True if Treat must refuse this station: the cats it may take cannot finish it and a locked train holds some of
        /// that colour. Without locks Treat serves what it can, as before.
        /// </summary>
        public bool IsTreatBlockedByLocks(int stationIndex)
        {
            if (Ended || stationIndex < 0 || stationIndex >= _stations.Count)
            {
                return false;
            }

            var st = _stations[stationIndex];
            if (st.State != StationState.Open || st.Need <= 0)
            {
                return false;
            }

            var available = 0;
            var locked = 0;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.Color != st.Color || t.Pass <= 0)
                {
                    continue;
                }

                if (IsLocked(t))
                {
                    locked += t.Pass;
                }
                else if (Committed(t) || t.State == TrainState.Idle)
                {
                    available += t.Pass;
                }
            }

            return locked > 0 && available < st.Need;
        }

        /// <summary>True if Treat can currently complete at least part of this open station from any committed or idle train.</summary>
        public bool CanTreatStation(int stationIndex)
        {
            if (Ended || stationIndex < 0 || stationIndex >= _stations.Count)
            {
                return false;
            }

            var st = _stations[stationIndex];
            if (st.State != StationState.Open || st.Need <= 0 || IsTreatBlockedByLocks(stationIndex))
            {
                return false;
            }

            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.Color == st.Color && t.Pass > 0 && !IsLocked(t) && (Committed(t) || t.State == TrainState.Idle))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Arms or disarms the crane. The next tap lifts that train over its blockers.</summary>
        public bool ArmCrane()
        {
            if (Ended || !CanUseCrane)
            {
                return false;
            }

            if (!_craneArmed && _treatArmed)
            {
                _treatArmed = false;
                Emit(SimEventKind.TreatArmed, -1, -1, 0);
            }

            _craneArmed = !_craneArmed;
            _stuckSince = -1;
            Emit(SimEventKind.CraneArmed, -1, -1, _craneArmed ? 1 : 0);
            return true;
        }

        /// <summary>True when at least one train with passengers is committed on or heading onto the loop.</summary>
        public bool HasCommittedTrainsOnLoop()
        {
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (Committed(t) && t.Pass > 0)
                    return true;
            }

            return false;
        }

        /// <summary>True if Station Bell can swap at least one open station with a queued colour right now.</summary>
        public bool CanSwapStationBellNow() => TryFindStationBellPlan(out _, out _);

        /// <summary>Grants additional in-attempt booster charges (for example after an in-level purchase).</summary>
        public void AddBoosters(int crane, int stationBell, int treat)
        {
            if (crane < 0) throw new ArgumentOutOfRangeException(nameof(crane));
            if (stationBell < 0) throw new ArgumentOutOfRangeException(nameof(stationBell));
            if (treat < 0) throw new ArgumentOutOfRangeException(nameof(treat));

            _craneBoosters += crane;
            _stationBellBoosters += stationBell;
            _treatBoosters += treat;
            if (crane > 0 || stationBell > 0 || treat > 0)
            {
                _stuckSince = -1;
            }
        }

        /// <summary>Swaps mismatched open stations with queued colours that match committed or free trains.</summary>
        public bool UseStationBell()
        {
            if (Ended || !CanUseStationBell || !TryFindStationBellPlan(out var targetColors, out var swappable))
            {
                return false;
            }

            DisarmBoosters();

            var swapCount = Math.Min(targetColors.Count, swappable.Count);
            for (var i = 0; i < swapCount; i++)
            {
                var pulledIndex = FindQueuedColour(targetColors[i]);
                var pulled = _queue[pulledIndex];
                _queue.RemoveAt(pulledIndex);

                var st = swappable[i];
                _queue.Add(new TimetableEntry { Color = st.Color, Count = st.Need });
                Open(st, pulled);
                Emit(SimEventKind.StationOpened, st.Index, st.Color);
            }

            ConsumeBooster(ref _stationBellBoosters, ref _freeStationBell);
            _stuckSince = -1;
            _hintTrain = -1;
            Emit(SimEventKind.StationBellUsed, swapCount);
            return true;
        }

        bool TryFindStationBellPlan(out List<int> targetColors, out List<Station> swappable)
        {
            targetColors = null;
            swappable = null;
            if (_queue.Count == 0)
            {
                return false;
            }

            var catsByColor = new Dictionary<int, int>();
            var trainsByColor = new Dictionary<int, int>();
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (Committed(t) && t.Pass > 0 && !WantsColour(t.Color) && QueuedHasColour(t.Color))
                {
                    catsByColor.TryGetValue(t.Color, out var cats);
                    catsByColor[t.Color] = cats + t.Pass;
                    trainsByColor.TryGetValue(t.Color, out var count);
                    trainsByColor[t.Color] = count + 1;
                }
            }

            if (catsByColor.Count == 0)
            {
                return false;
            }

            targetColors = new List<int>(catsByColor.Keys);
            targetColors.Sort((a, b) =>
            {
                var cmp = catsByColor[b].CompareTo(catsByColor[a]);
                if (cmp != 0) return cmp;
                cmp = trainsByColor[b].CompareTo(trainsByColor[a]);
                if (cmp != 0) return cmp;
                cmp = FindQueuedColour(a).CompareTo(FindQueuedColour(b));
                return cmp != 0 ? cmp : a.CompareTo(b);
            });

            swappable = CollectSwappableStations();
            return swappable.Count > 0;
        }

        /// <summary>The station <see cref="ArmTreat"/> would serve at once without arming; -1 when it would arm or do nothing.</summary>
        public int AutoTreatStationIndex()
        {
            if (Ended || !CanUseTreat || _treatArmed)
            {
                return -1;
            }

            return CountStationsNeedingCats(out var onlyOpen) == 1 ? onlyOpen : -1;
        }

        int CountStationsNeedingCats(out int lastIndex)
        {
            var count = 0;
            lastIndex = -1;
            for (var i = 0; i < _stations.Count; i++)
            {
                var st = _stations[i];
                if (st.State == StationState.Open && st.Need > 0)
                {
                    count++;
                    lastIndex = st.Index;
                }
            }

            return count;
        }

        /// <summary>Arms or disarms Treat; auto-fires immediately when only one station is open.</summary>
        public bool ArmTreat()
        {
            if (Ended || !CanUseTreat)
            {
                return false;
            }

            if (_treatArmed)
            {
                _treatArmed = false;
                Emit(SimEventKind.TreatArmed, -1, -1, 0);
                return true;
            }

            var openCount = CountStationsNeedingCats(out var onlyOpen);
            if (openCount == 0)
            {
                return false;
            }

            if (openCount == 1)
            {
                return UseTreat(onlyOpen);
            }

            if (_craneArmed)
            {
                _craneArmed = false;
                Emit(SimEventKind.CraneArmed, -1, -1, 0);
            }

            _treatArmed = true;
            _stuckSince = -1;
            Emit(SimEventKind.TreatArmed, -1, -1, 1);
            return true;
        }

        /// <summary>Pulls matching cats from committed and parked trains to complete the chosen open station.</summary>
        public bool UseTreat(int stationIndex)
        {
            if (Ended || !CanUseTreat || stationIndex < 0 || stationIndex >= _stations.Count)
            {
                return false;
            }

            var st = _stations[stationIndex];
            if (st.State != StationState.Open || st.Need <= 0 || IsTreatBlockedByLocks(stationIndex))
            {
                return false;
            }

            var committed = new List<Train>();
            var blockedYard = new List<Train>();
            var freeYard = new List<Train>();
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.Color != st.Color || t.Pass <= 0 || IsLocked(t))
                {
                    continue;
                }

                if (Committed(t))
                {
                    committed.Add(t);
                }
                else if (t.State == TrainState.Idle)
                {
                    if (Probe(t, out _))
                    {
                        freeYard.Add(t);
                    }
                    else
                    {
                        blockedYard.Add(t);
                    }
                }
            }

            committed.Sort((a, b) =>
            {
                var rank = CommittedRank(a.State).CompareTo(CommittedRank(b.State));
                if (rank != 0) return rank;
                var pass = a.Pass.CompareTo(b.Pass);
                return pass != 0 ? pass : a.Id.CompareTo(b.Id);
            });

            var pulled = 0;
            for (var i = 0; i < committed.Count && st.Need > 0; i++)
            {
                pulled += PullCatsForStation(committed[i], st);
            }

            pulled += PullCatsFromYardGroup(blockedYard, st);
            pulled += PullCatsFromYardGroup(freeYard, st);

            if (pulled == 0)
            {
                return false;
            }

            // Emptied parked trains stay put until their cats have landed.
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.State == TrainState.Idle && t.Pass == 0 && !t.TreatEscaping)
                {
                    t.TreatEscaping = true;
                    t.TreatDepartTick = Ticks + _tuning.HopTicks + _tuning.TreatSettleTicks;
                }
            }

            DisarmBoosters();
            ConsumeBooster(ref _treatBoosters, ref _freeTreat);
            _stuckSince = -1;
            _hintTrain = -1;
            Emit(SimEventKind.TreatUsed, st.Index, -1, pulled);
            return true;
        }

        // All due trains are probed before any leaves, so one emptied train still counts as blocking another.
        void SendOutTreatTrains()
        {
            List<(Train Train, bool IsFree)> due = null;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.WaitingForTreatCats && Ticks >= t.TreatDepartTick)
                {
                    (due ??= new List<(Train, bool)>()).Add((t, Probe(t, out _)));
                }
            }

            if (due == null)
            {
                return;
            }

            var staggerLeft = 0.0;
            var staggerRight = 0.0;
            for (var i = 0; i < due.Count; i++)
            {
                var (t, isFree) = due[i];
                if (isFree)
                {
                    t.DroveOutAfterTreat = true;
                    StartExit(t, false);
                    Emit(SimEventKind.TrainDeparted, t.Id);
                }
                else
                {
                    t.State = TrainState.Exit;
                    t.Lifted = true;
                    t.PlacingOnRail = true;
                    t.Lift = CraneStartLift;
                    t.Portal = _layout.PortalFor(t.Def);
                    var stagger = t.Portal == 0 ? staggerLeft : staggerRight;
                    t.Route = _layout.RailEscapeRoute(t.Def, t.Portal, stagger, out var landingDistance);
                    var stepStagger = (t.Length + 0.8) * _layout.Cs;
                    if (t.Portal == 0)
                        staggerLeft += stepStagger;
                    else
                        staggerRight += stepStagger;
                    t.RouteDistance = landingDistance;
                    t.MergeAt = _layout.MergeAt(t.Route, t.Length);
                }

                AnnounceUnlocks(t);
            }
        }

        int PullCatsFromYardGroup(List<Train> group, Station st)
        {
            var pulled = 0;
            while (st.Need > 0)
            {
                Train best = null;
                for (var i = 0; i < group.Count; i++)
                {
                    var candidate = group[i];
                    if (candidate.Pass <= 0)
                    {
                        continue;
                    }

                    if (best == null || CompareYardTreatCandidate(candidate, best, st.Need) < 0)
                    {
                        best = candidate;
                    }
                }

                if (best == null)
                {
                    break;
                }

                pulled += PullCatsForStation(best, st);
            }

            return pulled;
        }

        static int CompareYardTreatCandidate(Train a, Train b, int need)
        {
            var aFits = a.Pass <= need ? 0 : 1;
            var bFits = b.Pass <= need ? 0 : 1;
            var fitCmp = aFits.CompareTo(bFits);
            if (fitCmp != 0) return fitCmp;
            var passCmp = a.Pass.CompareTo(b.Pass);
            return passCmp != 0 ? passCmp : a.Id.CompareTo(b.Id);
        }

        int PullCatsForStation(Train t, Station st)
        {
            var pulled = 0;
            for (var i = t.EngineCells; i < t.Length && st.Need > 0; i++)
            {
                if (!t.CarHasCat[i])
                {
                    continue;
                }

                st.Need--;
                t.CarHasCat[i] = false;
                t.Pass--;
                t.LoopCost = Math.Max(0, Math.Min(t.LoopCost - 1, t.Pass));
                var slot = st.Required - st.Need - 1;
                _flyers.Add(new Flyer(st, slot, Ticks + _tuning.HopTicks, t.Id, i));
                Emit(SimEventKind.CatHopped, t.Id, st.Index, slot);
                pulled++;
            }

            if (t.Pass == 0 && Committed(t))
            {
                t.TreatEscaping = true;
            }

            return pulled;
        }

        static int CommittedRank(TrainState state)
        {
            switch (state)
            {
                case TrainState.Loop: return 0;
                case TrainState.Emerge: return 1;
                case TrainState.Tunnel: return 2;
                default: return 3;
            }
        }

        bool QueuedHasColour(int color) => FindQueuedColour(color) >= 0;

        int FindQueuedColour(int color)
        {
            for (var i = 0; i < _queue.Count; i++)
            {
                if (_queue[i].Color == color)
                {
                    return i;
                }
            }

            return -1;
        }

        bool HasFlyerFor(Station st)
        {
            for (var i = 0; i < _flyers.Count; i++)
            {
                if (_flyers[i].Station == st)
                {
                    return true;
                }
            }

            return false;
        }

        int CommittedCatsOfColor(int color)
        {
            var sum = 0;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (Committed(t) && t.Pass > 0 && t.Color == color)
                {
                    sum += t.Pass;
                }
            }

            return sum;
        }

        int FreeYardCatsOfColor(int color)
        {
            var sum = 0;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.Pass > 0 && t.Color == color && CanLeaveYard(t))
                {
                    sum += t.Pass;
                }
            }

            return sum;
        }

        List<Station> CollectSwappableStations()
        {
            var list = new List<Station>(_stations.Count);
            for (var i = 0; i < _stations.Count; i++)
            {
                var st = _stations[i];
                if (st.State != StationState.Open || st.Need <= 0 || HasFlyerFor(st))
                {
                    continue;
                }

                list.Add(st);
            }

            list.Sort((a, b) =>
            {
                var cmp = CommittedCatsOfColor(a.Color).CompareTo(CommittedCatsOfColor(b.Color));
                if (cmp != 0) return cmp;
                cmp = a.Have.CompareTo(b.Have);
                if (cmp != 0) return cmp;
                cmp = FreeYardCatsOfColor(a.Color).CompareTo(FreeYardCatsOfColor(b.Color));
                return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
            });
            return list;
        }

        /// <summary>Slot count needed for Revive so at least one free parked train can depart immediately.</summary>
        public int RecommendedReviveSlots(int minSlots = 3)
        {
            var minFreeCarriages = int.MaxValue;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (CanLeaveYard(t))
                {
                    minFreeCarriages = Math.Min(minFreeCarriages, t.LoopCost);
                }
            }

            if (minFreeCarriages == int.MaxValue)
            {
                return Math.Max(1, minSlots);
            }

            var freeSpace = Math.Max(0, Cap - Load);
            var needed = Math.Max(0, minFreeCarriages - freeSpace);
            return Math.Max(minSlots, needed);
        }

        /// <summary>Raises the capacity without using a booster and without resizing the loop (for probes that model the booster).</summary>
        internal void RaiseCapacity(int cars)
        {
            Cap += cars;
        }

        /// <summary>Adds loop slots and announces the new capacity without consuming a booster.</summary>
        public void GrantSlots(int cars)
        {
            if (cars <= 0)
            {
                return;
            }

            RaiseCapacity(cars);
            _stuckSince = -1;
            Emit(SimEventKind.LoopExtended, -1, -1, Cap);
        }

        /// <summary>Resumes a failed attempt with extra loop capacity and a fresh stuck check.</summary>
        public bool TryReviveWithSlots(int cars)
        {
            if (!Ended || Won || cars <= 0)
                return false;

            Ended = false;
            GrantSlots(cars);
            return true;
        }

        /// <summary>The prototype's hint (plan S4): a train that can leave now, preferring a colour a station wants. Returns its id or -1.</summary>
        public int RequestHint()
        {
            if (Ended)
            {
                return -1;
            }

            var load = Load;
            Train first = null;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (!CanLeaveYard(t) || load + t.LoopCost > Cap)
                {
                    continue;
                }

                if (first == null)
                {
                    first = t;
                }

                if (WantsColour(t.Color))
                {
                    first = t;
                    break;
                }
            }

            _hintTrain = first == null ? -1 : first.Id;
            if (first != null)
            {
                Emit(SimEventKind.Hint, first.Id);
            }

            return _hintTrain;
        }

        bool WantsColour(int colour)
        {
            for (var i = 0; i < _stations.Count; i++)
            {
                if (_stations[i].State == StationState.Open && _stations[i].Need > 0 && _stations[i].Color == colour)
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------------------------------------------------------- loop geometry helpers

        static double Mod(double a, double m) => ((a % m) + m) % m;

        /// <summary>Loop position of carriage <paramref name="i"/>, or false while it has not entered yet or has left for the depot.</summary>
        bool TryCarLoopS(Train t, int i, out double s)
        {
            var d = i * _layout.Car;
            if (t.LoopDistance < d || (t.State == TrainState.Depot && t.DepotDistance >= d))
            {
                s = 0;
                return false;
            }

            s = Mod(t.HeadS - d, _layout.P);
            return true;
        }

        /// <summary>Can this train come out of the output portal now? Needs a free window on the loop at arrival time and nobody else emerging.</summary>
        bool GapFree(Train t)
        {
            for (var n = 0; n < _trains.Count; n++)
            {
                if (_trains[n] != t && _trains[n].State == TrainState.Emerge)
                {
                    return false;
                }
            }

            var emergeLen = _layout.EmergeRoute(t.Length, t.Portal).Length;
            var join = _layout.LoopJoin(t.Portal);
            var frontClear = _layout.Car * LoopSizing.GapCars;
            var backClear = (t.Length + LoopSizing.SpareCars) * _layout.Car;

            for (var n = 0; n < _trains.Count; n++)
            {
                var o = _trains[n];
                if (o == t || (o.State != TrainState.Loop && o.State != TrainState.Depot))
                {
                    continue;
                }

                for (var i = 0; i < o.Length; i++)
                {
                    var d = i * _layout.Car;
                    if (o.State == TrainState.Depot && o.DepotDistance + emergeLen >= d)
                    {
                        continue;
                    }

                    var sFuture = Mod(o.HeadS + emergeLen - d, _layout.P);
                    var ahead = Mod(sFuture - join, _layout.P);
                    if (ahead < frontClear || ahead > _layout.P - backClear)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Keeps exiting trains spaced along the perimeter ring and tunnel mouths so rapid taps never stack cars.
        /// Trains with less remaining route distance (or lower id on a tie) win mutual conflicts.
        /// </summary>
        bool MergeClear(Train t, double step)
        {
            var currHead = t.Route.PointAt(t.RouteDistance);
            if (currHead.Y <= _layout.InMouth)
            {
                return true;
            }

            var nextHead = t.Route.PointAt(t.RouteDistance + step);
            var dx = nextHead.X - currHead.X;
            var dy = nextHead.Y - currHead.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9)
            {
                return true;
            }

            var ux = dx / len;
            var uy = dy / len;
            var minFwd = -0.2 * _layout.Cs;
            var maxFwd = 1.25 * _layout.Cs;
            var maxLat = 0.72 * _layout.Cs;
            var tRem = t.Route.Length - t.RouteDistance;

            for (var n = 0; n < _trains.Count; n++)
            {
                var o = _trains[n];
                if (o == t || o.State != TrainState.Exit || o.Lifted || o.Route == null)
                {
                    continue;
                }

                var blockedByO = false;
                for (var i = 0; i < o.Length; i++)
                {
                    var oCar = ExitCarPoint(o, i);
                    if (oCar.Y <= _layout.InMouth)
                    {
                        continue;
                    }

                    if (IsInForwardCone(nextHead, ux, uy, oCar, minFwd, maxFwd, maxLat))
                    {
                        blockedByO = true;
                        break;
                    }
                }

                if (!blockedByO)
                {
                    continue;
                }

                var oCurr = o.Route.PointAt(o.RouteDistance);
                if (oCurr.Y > _layout.InMouth)
                {
                    var oNext = o.Route.PointAt(o.RouteDistance + step);
                    var odx = oNext.X - oCurr.X;
                    var ody = oNext.Y - oCurr.Y;
                    var olen = Math.Sqrt(odx * odx + ody * ody);
                    if (olen >= 1e-9)
                    {
                        var oux = odx / olen;
                        var ouy = ody / olen;
                        if (IsInForwardCone(oNext, oux, ouy, currHead, minFwd, maxFwd, maxLat)
                            || IsInForwardCone(oNext, oux, ouy, nextHead, minFwd, maxFwd, maxLat))
                        {
                            var oRem = o.Route.Length - o.RouteDistance;
                            if (tRem < oRem - 1e-6 || (Math.Abs(tRem - oRem) <= 1e-6 && t.Id < o.Id))
                            {
                                continue;
                            }
                        }
                    }
                }

                return false;
            }

            return true;
        }

        static bool IsInForwardCone(Point2 head, double dirX, double dirY, Point2 target, double minFwd, double maxFwd, double maxLat)
        {
            var vx = target.X - head.X;
            var vy = target.Y - head.Y;
            var fwd = vx * dirX + vy * dirY;
            var lat = Math.Abs(vx * dirY - vy * dirX);
            return fwd > minFwd && fwd < maxFwd && lat < maxLat;
        }

        Point2 ExitCarPoint(Train train, int carIndex)
        {
            var exitDistance = train.RouteDistance - carIndex * _layout.Cs;
            if (exitDistance >= 0)
            {
                return train.Route.PointAt(exitDistance);
            }

            var offset = -exitDistance;
            var cells = train.Def.Cells;
            if (cells.Count < 2)
            {
                var (cx, cy) = _layout.CellCentre(cells[0].X, cells[0].Y);
                return new Point2(cx, cy);
            }

            var index = Math.Min(cells.Count - 2, Math.Max(0, (int)Math.Floor(offset / _layout.Cs)));
            var f = offset / _layout.Cs - index;
            var (ax, ay) = _layout.CellCentre(cells[index].X, cells[index].Y);
            var (bx, by) = _layout.CellCentre(cells[index + 1].X, cells[index + 1].Y);
            return new Point2(ax + (bx - ax) * f, ay + (by - ay) * f);
        }

        // ---------------------------------------------------------------- the tick

        /// <summary>Advances the game by one tick (1/60 s), in the prototype's update() order.</summary>
        public void Tick()
        {
            Ticks++;
            var step = _layout.YardSpeed * Dt;
            var lstep = _layout.LoopSpeed * Dt;

            SendOutTreatTrains();

            for (var n = 0; n < _trains.Count; n++)
            {
                var t = _trains[n];
                switch (t.State)
                {
                    case TrainState.Exit:
                        MoveExit(t, step);
                        break;
                    case TrainState.Loop:
                        MoveLoop(t, TreatLoopStep(t, lstep, includeLoop: true));
                        break;
                    case TrainState.Depot:
                        MoveDepot(t, TreatLoopStep(t, lstep, includeLoop: false));
                        break;
                    case TrainState.Emerge:
                        MoveEmerge(t, TreatLoopStep(t, lstep, includeLoop: true));
                        break;
                }
            }

            // The tunnel queue: the next train comes out when the loop has a gap.
            if (_tunnelQueue.Count > 0 && GapFree(_tunnelQueue[0]))
            {
                var t = _tunnelQueue[0];
                _tunnelQueue.RemoveAt(0);
                t.State = TrainState.Emerge;
                t.Route = _layout.EmergeRoute(t.Length, t.Portal);
                t.RouteDistance = 0;
                Emit(SimEventKind.TrainEmerged, t.Id);
            }

            // Treat-emptied trains skip straight to the depot if the loop has no physical gap for them.
            for (var i = _tunnelQueue.Count - 1; i >= 0; i--)
            {
                var t = _tunnelQueue[i];
                if (t.TreatEscaping && t.Pass == 0 && !CanFitAnyLoopGap(t))
                {
                    _tunnelQueue.RemoveAt(i);
                    t.State = TrainState.Depot;
                    t.SkippedLoopToDepot = true;
                    t.DepotDistance = 0;
                    t.HeadS = _layout.Sw;
                    t.LoopDistance = _layout.P;
                    Emit(SimEventKind.TrainHome, t.Id);
                }
            }

            for (var i = _flyers.Count - 1; i >= 0; i--)
            {
                var f = _flyers[i];
                if (Ticks >= f.LandTick)
                {
                    _flyers.RemoveAt(i);
                    f.Station.Have++;
                    Emit(SimEventKind.CatLanded, f.Station.Index, f.FromTrain, f.Slot);
                }
            }

            for (var k = 0; k < _stations.Count; k++)
            {
                var st = _stations[k];
                if (st.State == StationState.Open && st.Need == 0 && st.Have >= st.Required)
                {
                    st.State = StationState.Done;
                    st.DoneAtTick = Ticks;
                    Emit(SimEventKind.StationDone, st.Index);
                }
                else if (st.State == StationState.Done && Ticks - st.DoneAtTick >= _tuning.DonePauseTicks)
                {
                    if (_queue.Count > 0)
                    {
                        Open(st, DequeueTimetable());
                        Emit(SimEventKind.StationOpened, st.Index, st.Color);
                    }
                    else
                    {
                        st.State = StationState.Closed;
                        st.Color = -1;
                        Emit(SimEventKind.StationClosed, st.Index);
                    }
                }
            }

            if (!Ended && AnyTrainLeft())
            {
                if (IsStuck())
                {
                    if (_stuckSince < 0)
                    {
                        _stuckSince = Ticks;
                    }
                    else if (Ticks - _stuckSince >= _tuning.StuckGraceTicks)
                    {
                        Ended = true;
                        Emit(SimEventKind.OutOfMoves, -1);
                    }
                }
                else
                {
                    _stuckSince = -1;
                }
            }

            if (!Ended && !AnyTrainLeft() && AllStationsClosed() && _flyers.Count == 0)
            {
                Ended = true;
                Won = true;
                Emit(SimEventKind.Won, -1);
            }
        }

        bool AnyTrainLeft()
        {
            for (var i = 0; i < _trains.Count; i++)
            {
                if (_trains[i].State != TrainState.Gone)
                {
                    return true;
                }
            }

            return false;
        }

        bool AllStationsClosed()
        {
            for (var i = 0; i < _stations.Count; i++)
            {
                if (_stations[i].State != StationState.Closed)
                {
                    return false;
                }
            }

            return true;
        }

        double TreatLoopStep(Train t, double lstep, bool includeLoop)
        {
            if (!t.TreatEscaping || t.Pass > 0)
            {
                return lstep;
            }

            for (var i = 0; i < _trains.Count; i++)
            {
                var o = _trains[i];
                if (o == t)
                {
                    continue;
                }

                if (o.State == TrainState.Depot || (includeLoop && (o.State == TrainState.Loop || o.State == TrainState.Emerge)))
                {
                    return lstep;
                }
            }

            return lstep * _tuning.TreatEscapeSpeedMultiplier;
        }

        void MoveExit(Train t, double step)
        {
            if (t.Lifted)
            {
                if (t.PlacingOnRail)
                {
                    t.Lift += Dt / _tuning.TreatRailPlaceSeconds;
                    if (t.Lift >= 1)
                    {
                        t.Lift = 0;
                        t.Lifted = false;
                        t.PlacingOnRail = false;
                        Emit(SimEventKind.TrainDeparted, t.Id);
                    }

                    return;
                }

                // Crane: lift the train off the board, then drop it into the tunnel queue.
                t.Lift += Dt / _tuning.CraneLiftSeconds;
                if (t.Lift >= 1)
                {
                    EnterTunnel(t);
                }

                return;
            }

            var moveStep = t.TreatEscaping ? step * _tuning.TreatEscapeSpeedMultiplier : step;
            if (!MergeClear(t, moveStep))
            {
                return;
            }

            t.RouteDistance += moveStep;
            if (t.RouteDistance >= t.Route.Length)
            {
                EnterTunnel(t);
            }
        }

        void EnterTunnel(Train t)
        {
            t.State = TrainState.Tunnel;
            _tunnelQueue.Add(t);
            Emit(SimEventKind.TrainInTunnel, t.Id);
        }

        void MoveLoop(Train t, double lstep)
        {
            var hasPrev = _hasPrevCarS;
            for (var i = 0; i < t.Length; i++)
            {
                hasPrev[i] = TryCarLoopS(t, i, out _prevCarS[i]);
            }

            var prevHead = Mod(t.HeadS, _layout.P);
            t.HeadS += lstep;
            t.LoopDistance += lstep;

            for (var i = t.EngineCells; i < t.Length; i++)
            {
                if (!hasPrev[i] || !TryCarLoopS(t, i, out var b) || !t.CarHasCat[i])
                {
                    continue;
                }

                var a = _prevCarS[i];
                for (var k = 0; k < _stations.Count; k++)
                {
                    var st = _stations[k];
                    if (st.State != StationState.Open || st.Color != t.Color || st.Need <= 0)
                    {
                        continue;
                    }

                    if (Crossed(a, b, _layout.StationTop[k]) || Crossed(a, b, _layout.StationBottom[k]))
                    {
                        st.Need--;
                        t.CarHasCat[i] = false;
                        t.Pass--;
                        var slot = st.Required - st.Need - 1;
                        _flyers.Add(new Flyer(st, slot, Ticks + _tuning.HopTicks, t.Id, i));
                        Emit(SimEventKind.CatHopped, t.Id, st.Index, slot);
                        break;
                    }
                }
            }

            var hs = Mod(t.HeadS, _layout.P);
            if (prevHead < _layout.Sw && hs >= _layout.Sw && t.Pass == 0)
            {
                t.State = TrainState.Depot;
                t.DepotDistance = 0;
                t.HeadS = _layout.Sw;
                Emit(SimEventKind.TrainHome, t.Id);
            }
        }

        // Did the carriage cross the point s0 between its previous position a and its new position b? Handles the wrap round the loop.
        static bool Crossed(double a, double b, double s0) => a <= b ? (a < s0 && b >= s0) : (a < s0 || b >= s0);

        void MoveDepot(Train t, double lstep)
        {
            t.DepotDistance += lstep;
            t.LoopDistance += lstep;
            t.HeadS = _layout.Sw + t.DepotDistance;
            var headX = _layout.X1 + _layout.R + t.DepotDistance;
            if (headX - (t.Length - 1) * _layout.Car > _layout.HouseIn + _layout.Car)
            {
                t.State = TrainState.Gone;
                Emit(SimEventKind.TrainGone, t.Id);
            }
        }

        void MoveEmerge(Train t, double lstep)
        {
            t.RouteDistance += lstep;
            if (t.RouteDistance >= t.Route.Length)
            {
                t.State = TrainState.Loop;
                t.HeadS = _layout.LoopJoin(t.Portal);
                t.LoopDistance = 0;
                Emit(SimEventKind.TrainOnLoop, t.Id);
            }
        }

        // ---------------------------------------------------------------- stuck

        /// <summary>
        /// Nothing can move any more (GDD 6.6) with the approved tunnel-stuck rule S1: a train in the tunnel only counts as
        /// progress while it can still come out at some rotation of the loop. The prototype counted any tunnel train.
        /// </summary>
        public bool IsStuck()
        {
            if (_flyers.Count > 0)
            {
                return false;
            }

            for (var i = 0; i < _stations.Count; i++)
            {
                if (_stations[i].State == StationState.Done)
                {
                    return false;
                }
            }

            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (t.State == TrainState.Exit || t.State == TrainState.Emerge || t.State == TrainState.Depot ||
                    t.WaitingForTreatCats)
                {
                    return false;
                }

                if (t.State == TrainState.Loop && (t.Pass == 0 || WantsColour(t.Color)))
                {
                    return false;
                }
            }

            if (_tunnelQueue.Count > 0 && TunnelHeadCanEverEmerge())
            {
                return false;
            }

            var load = Load;
            for (var i = 0; i < _trains.Count; i++)
            {
                var t = _trains[i];
                if (CanLeaveYard(t) && load + t.LoopCost <= Cap)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The loop turns as one rigid body, so the gaps between its cars never change while nobody unloads. True if the biggest one fits the tunnel head's entry window (length + 1.6 + 1 cars).</summary>
        public bool TunnelHeadCanEverEmerge()
        {
            if (_tunnelQueue.Count == 0)
            {
                return true;
            }

            return CanFitAnyLoopGap(_tunnelQueue[0]);
        }

        bool CanFitAnyLoopGap(Train t)
        {
            var window = (t.Length + LoopSizing.GapCars + LoopSizing.SpareCars) * _layout.Car;
            return LargestLoopGap() >= window;
        }

        /// <summary>Finds the centre of the largest unoccupied loop span so a Crane-lifted train fits cleanly without overlapping active cars.</summary>
        double FindEmptyLoopSpot(Train t)
        {
            var positions = new List<double>();
            for (var n = 0; n < _trains.Count; n++)
            {
                var o = _trains[n];
                if (o == t)
                {
                    continue;
                }

                if (o.State == TrainState.Loop || o.State == TrainState.Depot)
                {
                    for (var i = 0; i < o.Length; i++)
                    {
                        if (TryCarLoopS(o, i, out var s))
                        {
                            positions.Add(s);
                        }
                    }
                }
                else if (o.State == TrainState.Emerge)
                {
                    var joinS = _layout.LoopJoin(o.Portal);
                    for (var i = 0; i < o.Length; i++)
                    {
                        positions.Add(Mod(joinS - i * _layout.Car, _layout.P));
                    }
                }
            }

            if (positions.Count == 0)
            {
                return Mod(_layout.LoopJoin(t.Portal), _layout.P);
            }

            positions.Sort();
            var gapStart = positions[positions.Count - 1];
            var gapLen = positions[0] + _layout.P - gapStart;
            for (var i = 0; i + 1 < positions.Count; i++)
            {
                var len = positions[i + 1] - positions[i];
                if (len > gapLen)
                {
                    gapLen = len;
                    gapStart = positions[i];
                }
            }

            var trainSpan = Math.Max(0, t.Length - 1) * _layout.Car;
            var margin = Math.Max(0.0, (gapLen - trainSpan) * 0.5);
            return Mod(gapStart + margin + trainSpan, _layout.P);
        }

        /// <summary>The largest gap between consecutive cars round the loop, in pixels (the whole loop if it is empty).</summary>
        public double LargestLoopGap()
        {
            var positions = new List<double>();
            for (var n = 0; n < _trains.Count; n++)
            {
                var o = _trains[n];
                if (o.State != TrainState.Loop && o.State != TrainState.Depot)
                {
                    continue;
                }

                for (var i = 0; i < o.Length; i++)
                {
                    if (TryCarLoopS(o, i, out var s))
                    {
                        positions.Add(s);
                    }
                }
            }

            if (positions.Count == 0)
            {
                return _layout.P;
            }

            positions.Sort();
            var largest = positions[0] + _layout.P - positions[positions.Count - 1];
            for (var i = 1; i < positions.Count; i++)
            {
                largest = Math.Max(largest, positions[i] - positions[i - 1]);
            }

            return largest;
        }
    }
}

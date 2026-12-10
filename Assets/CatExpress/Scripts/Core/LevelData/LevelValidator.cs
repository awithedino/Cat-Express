using System.Collections.Generic;

namespace CatExpress.Core.LevelData
{
    /// <summary>
    /// The semantic rules for a level (docs/LEVEL_DATA_DESIGN.md section 6.2, rules V0 to V8 and V14).
    /// It works on a <see cref="LevelDef"/>, so it needs no JSON. Rules V5 (cats per carriage) and V7 (lock colours)
    /// belong to elements that are not built yet and are added with them (plan M6).
    /// </summary>
    public static class LevelValidator
    {
        public const int MaxGrid = 12;
        private const int MinCarriages = 1;
        private const int MaxCarriages = 5;
        public const int MinTrainLength = MinCarriages + LevelDef.DefaultEngineCells;
        public const int MaxTrainLength = MaxCarriages + LevelDef.MaxEngineCells;
        public const int MaxStations = 6;

        /// <summary>The most cells a train may have with the given engine size.</summary>
        public static int MaxCells(int engineCells) => MaxCarriages + engineCells;

        public static List<ValidationIssue> Validate(LevelDef def, LevelStage stage)
        {
            var issues = new List<ValidationIssue>();
            var engineCellsValid = def.EngineCells >= LevelDef.DefaultEngineCells && def.EngineCells <= LevelDef.MaxEngineCells;
            CheckRanges(def, issues, engineCellsValid);                 // V1
            CheckCellsAndPaths(def, issues, engineCellsValid);          // V2, V3
            CheckLocks(def, issues);                                    // V14
            if (stage >= LevelStage.Coloured)
            {
                CheckColours(def, issues);                              // V4
            }

            if (stage >= LevelStage.Timetabled)
            {
                CheckTimetable(def, issues, engineCellsValid);          // V0, V4, V6, V8
            }

            return issues;
        }

        private static void CheckRanges(LevelDef d, List<ValidationIssue> r, bool engineCellsValid)
        {
            if (d.W < 1 || d.W > MaxGrid)
            {
                r.Add(new ValidationIssue("V1", "grid.w", "must be 1 to " + MaxGrid + ", was " + d.W));
            }

            if (d.H < 1 || d.H > MaxGrid)
            {
                r.Add(new ValidationIssue("V1", "grid.h", "must be 1 to " + MaxGrid + ", was " + d.H));
            }

            if (d.Cap < 0)
            {
                r.Add(new ValidationIssue("V1", "rules.cap", "must not be negative, was " + d.Cap));
            }

            if (d.Stations < 1 || d.Stations > MaxStations)
            {
                r.Add(new ValidationIssue("V1", "rules.stations", "must be 1 to " + MaxStations + ", was " + d.Stations));
            }

            if (!engineCellsValid)
            {
                r.Add(new ValidationIssue("V1", "rules.engineCells", "must be 1 or 2, was " + d.EngineCells));
            }

            if (d.Trains.Count == 0)
            {
                r.Add(new ValidationIssue("V0", "trains", "a level needs at least one train"));
            }

            var ids = new HashSet<int>();
            for (var i = 0; i < d.Trains.Count; i++)
            {
                var id = d.Trains[i].Id;
                if (id < 0)
                {
                    r.Add(new ValidationIssue("V1", "trains[" + i + "].id", "must not be negative, was " + id));
                }

                if (!ids.Add(id))
                {
                    r.Add(new ValidationIssue("V1", "trains[" + i + "].id", "duplicate train id " + id));
                }
            }

            for (var i = 0; i < d.Timetable.Count; i++)
            {
                if (d.Timetable[i].Count < 1)
                {
                    r.Add(new ValidationIssue("V1", "timetable[" + i + "].count", "must be at least 1, was " + d.Timetable[i].Count));
                }
            }
        }

        private static void CheckCellsAndPaths(LevelDef d, List<ValidationIssue> r, bool engineCellsValid)
        {
            var engineCells = engineCellsValid ? d.EngineCells : LevelDef.DefaultEngineCells;
            var minCells = engineCells + MinCarriages;
            var maxCells = engineCells + MaxCarriages;
            var owner = new Dictionary<Cell, int>();
            for (var i = 0; i < d.Trains.Count; i++)
            {
                var t = d.Trains[i];
                var path = "trains[" + i + "].cells";
                if (engineCellsValid && (t.Cells.Count < minCells || t.Cells.Count > maxCells))
                {
                    r.Add(new ValidationIssue("V3", path,
                        "a train has " + minCells + " to " + maxCells + " cells, this one has " + t.Cells.Count));
                }

                for (var j = 0; j < t.Cells.Count; j++)
                {
                    var c = t.Cells[j];
                    if (c.X < 0 || c.Y < 0 || c.X >= d.W || c.Y >= d.H)
                    {
                        r.Add(new ValidationIssue("V2", path + "[" + j + "]", "cell " + c + " is outside the " + d.W + "x" + d.H + " yard"));
                    }

                    if (owner.TryGetValue(c, out var other))
                    {
                        var who = other == t.Id ? "the same train" : "train " + other;
                        r.Add(new ValidationIssue("V2", path + "[" + j + "]", "cell " + c + " is already used by " + who));
                    }
                    else
                    {
                        owner[c] = t.Id;
                    }

                    if (j > 0 && Cell.Distance(t.Cells[j - 1], c) != 1)
                    {
                        r.Add(new ValidationIssue("V3", path + "[" + j + "]",
                            "cell " + c + " does not touch the previous cell " + t.Cells[j - 1]));
                    }
                }
            }
        }

        private static void CheckLocks(LevelDef d, List<ValidationIssue> r)
        {
            var keyOf = new Dictionary<int, int>();
            foreach (var t in d.Trains)
            {
                keyOf[t.Id] = t.LockedBy;
            }

            var usedKeys = new HashSet<int>();
            for (var i = 0; i < d.Trains.Count; i++)
            {
                var t = d.Trains[i];
                if (t.LockedBy == TrainDef.NoKey)
                {
                    continue;
                }

                var path = "trains[" + i + "].lockedBy";
                if (t.LockedBy == t.Id)
                {
                    r.Add(new ValidationIssue("V14", path, "train " + t.Id + " cannot hold its own key"));
                    continue;
                }

                if (!keyOf.ContainsKey(t.LockedBy))
                {
                    r.Add(new ValidationIssue("V14", path, "key train " + t.LockedBy + " does not exist"));
                    continue;
                }

                if (!usedKeys.Add(t.LockedBy))
                {
                    r.Add(new ValidationIssue("V14", path, "key train " + t.LockedBy + " already opens another lock"));
                }

                // Follow the keys: coming back to this train within the train count means a cycle.
                var next = t.LockedBy;
                for (var step = 0; step < d.Trains.Count && next != TrainDef.NoKey; step++)
                {
                    if (next == t.Id)
                    {
                        r.Add(new ValidationIssue("V14", path, "the locks form a cycle, so train " + t.Id + " could never leave"));
                        break;
                    }

                    next = keyOf.TryGetValue(next, out var after) ? after : TrainDef.NoKey;
                }
            }
        }

        private static void CheckColours(LevelDef d, List<ValidationIssue> r)
        {
            for (var i = 0; i < d.Trains.Count; i++)
            {
                var c = d.Trains[i].Color;
                if (c < 0 || c >= Palette.ColourCount)
                {
                    r.Add(new ValidationIssue("V4", "trains[" + i + "].color",
                        "colour id must be 0 to " + (Palette.ColourCount - 1) + ", was " + c));
                }
            }
        }

        private static void CheckTimetable(LevelDef d, List<ValidationIssue> r, bool engineCellsValid)
        {
            if (d.Cap <= 0)
            {
                r.Add(new ValidationIssue("V0", "rules.cap", "the timetabled stage needs a loop capacity"));
            }

            if (d.Timetable.Count == 0)
            {
                r.Add(new ValidationIssue("V0", "timetable", "the timetabled stage needs at least one request"));
            }

            var requested = new int[Palette.ColourCount];
            for (var i = 0; i < d.Timetable.Count; i++)
            {
                var c = d.Timetable[i].Color;
                if (c < 0 || c >= Palette.ColourCount)
                {
                    r.Add(new ValidationIssue("V4", "timetable[" + i + "].color",
                        "colour id must be 0 to " + (Palette.ColourCount - 1) + ", was " + c));
                }
                else
                {
                    requested[c] += d.Timetable[i].Count;
                }
            }

            if (!engineCellsValid)
            {
                return;
            }

            var carried = new int[Palette.ColourCount];
            var longest = 0;
            foreach (var t in d.Trains)
            {
                var carriages = t.Carriages(d.EngineCells);
                if (t.Color >= 0 && t.Color < Palette.ColourCount)
                {
                    carried[t.Color] += carriages;
                }

                if (carriages > longest)
                {
                    longest = carriages;
                }
            }

            for (var c = 0; c < Palette.ColourCount; c++)
            {
                if (carried[c] != requested[c])
                {
                    r.Add(new ValidationIssue("V6", "timetable",
                        "colour " + c + ": trains carry " + carried[c] + " cats but the timetable asks for " + requested[c]));
                }
            }

            if (d.Cap > 0 && d.Cap < longest)
            {
                r.Add(new ValidationIssue("V8", "rules.cap",
                    "capacity " + d.Cap + " is smaller than the longest train (" + longest + " carriages), so it could never leave"));
            }
        }
    }
}

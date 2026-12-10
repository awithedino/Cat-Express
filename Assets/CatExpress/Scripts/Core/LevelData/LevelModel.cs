using System;
using System.Collections.Generic;

namespace CatExpress.Core.LevelData
{
    /// <summary>A grid cell. x grows to the right, y grows downward, (0,0) is the top-left cell.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(Cell other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        public override int GetHashCode() => unchecked((X * 397) ^ Y);

        public override string ToString() => "[" + X + "," + Y + "]";

        /// <summary>Manhattan distance between two cells.</summary>
        public static int Distance(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    /// <summary>
    /// How far a level has been built (docs/LEVEL_DATA_DESIGN.md section 6.1).
    /// Only <see cref="Ready"/> levels ship. The order of the values is the order of the stages.
    /// </summary>
    public enum LevelStage
    {
        Layout = 0,
        Coloured = 1,
        Timetabled = 2,
        Solved = 3,
        Ready = 4,
    }

    /// <summary>Colour ids from GDD section 3.3: 0 ginger, 1 sky, 2 black, 3 white, 4 cocoa.</summary>
    public static class Palette
    {
        public const int ColourCount = 5;
    }

    /// <summary>One parked train. <see cref="Cells"/> lists the engine first, then each carriage.</summary>
    public sealed class TrainDef
    {
        /// <summary>Unique within the level. Trains are processed in ascending id (design section 3).</summary>
        public int Id;

        /// <summary>Colour id, or -1 while the level has not reached the coloured stage.</summary>
        public int Color = -1;

        public List<Cell> Cells = new List<Cell>();

        /// <summary>The value of <see cref="LockedBy"/> for a train without a padlock.</summary>
        public const int NoKey = -1;

        /// <summary>Id of the key train. This train cannot leave while that train is parked (Key &amp; Padlock).</summary>
        public int LockedBy = NoKey;

        /// <summary>Passenger carriages. The engine carries no cat and takes no loop space (GDD section 5.5).</summary>
        public int Carriages(int engineCells) => CountCarriages(Cells.Count, engineCells);

        internal static int CountCarriages(int cells, int engineCells) => Math.Max(0, cells - engineCells);

        /// <summary>Direction of travel: the first cell minus the second cell. Derived, never stored.</summary>
        public (int Dx, int Dy) Direction =>
            Cells.Count >= 2 ? (Cells[0].X - Cells[1].X, Cells[0].Y - Cells[1].Y) : (0, 0);
    }

    /// <summary>One station request. <see cref="Count"/> is 3 unless the level uses a busy platform (GDD section 9.3).</summary>
    public sealed class TimetableEntry
    {
        public int Color;
        public int Count = LevelDef.DefaultCount;
    }

    /// <summary>The playable data of one level: everything the rules need, nothing measured and nothing derived.</summary>
    public sealed class LevelDef
    {
        public const int DefaultStations = 3;
        public const int DefaultCount = 3;
        public const int DefaultEngineCells = 1;
        public const int MaxEngineCells = 2;

        public string Id = "";
        public int W;
        public int H;

        /// <summary>Loop capacity in carriages, or 0 while the level has not reached the timetabled stage.</summary>
        public int Cap;

        public int Stations = DefaultStations;
        public int EngineCells = DefaultEngineCells;
        public List<TrainDef> Trains = new List<TrainDef>();
        public List<TimetableEntry> Timetable = new List<TimetableEntry>();
    }

    /// <summary>One finding from a validator. Codes V0 to V13 are listed in docs/LEVEL_DATA_DESIGN.md section 6.2.</summary>
    public sealed class ValidationIssue
    {
        public readonly string Code;
        public readonly string Path;
        public readonly string Message;
        public readonly bool IsWarning;

        public ValidationIssue(string code, string path, string message, bool isWarning = false)
        {
            Code = code;
            Path = path;
            Message = message;
            IsWarning = isWarning;
        }

        public override string ToString() =>
            (IsWarning ? "warning " : "error ") + Code + " " + Path + ": " + Message;
    }
}

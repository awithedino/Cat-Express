using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.LevelData;

namespace CatExpress.Levels
{
    /// <summary>An editable draft that saves through the canonical level writer.</summary>
    public sealed class LabLevel
    {
        private string _savedText;

        private LabLevel(LevelDocument doc, string openedText = null)
        {
            Document = doc;
            MarkSaved(openedText);
        }

        /// <summary>Current draft for inspection. Apply changes through the edit methods.</summary>
        public LevelDocument Document { get; }

        public static ValidationIssue Create(string id, string name, int width, int height, out LabLevel lab)
        {
            lab = null;
            if (!LabLevelIds.IsValid(id))
            {
                return new ValidationIssue("V13", "id", "an id looks like lvl-0001");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationIssue("V1", "name", "enter a level name");
            }

            if (width < 1 || width > LevelValidator.MaxGrid)
            {
                return GridRange("grid.w", width);
            }

            if (height < 1 || height > LevelValidator.MaxGrid)
            {
                return GridRange("grid.h", height);
            }

            lab = new LabLevel(new LevelDocument
            {
                Id = id,
                Name = name,
                Def = new LevelDef { Id = id, W = width, H = height },
            });
            return null;
        }

        public static IReadOnlyList<ValidationIssue> Open(string json, out LabLevel lab)
        {
            lab = null;
            var issues = new List<ValidationIssue>();
            if (json == null)
            {
                issues.Add(new ValidationIssue("V0", "(file)", "level text is required"));
                return issues;
            }

            try
            {
                var doc = LevelReader.Read(json, issues);
                if (doc != null && issues.All(issue => issue.IsWarning))
                {
                    doc.Def.Trains.Sort((a, b) => a.Id.CompareTo(b.Id));
                    lab = new LabLevel(doc, json);
                }
            }
            catch (OverflowException)
            {
                issues.Add(new ValidationIssue("V1", "(file)", "a number is outside the range supported by the level reader"));
            }

            return issues;
        }

        public ValidationIssue AddTrain(Cell engine, out int trainId)
        {
            trainId = -1;
            var trains = Document.Def.Trains;
            var issue = CheckCell(engine, "trains[" + trains.Count + "].cells[0]");
            if (issue != null)
            {
                return issue;
            }

            var highest = trains.Count == 0 ? -1 : trains.Max(train => train.Id);
            if (highest == int.MaxValue)
            {
                return new ValidationIssue("V1", "trains", "the train ID range is exhausted");
            }

            trainId = highest + 1;
            var train = new TrainDef { Id = trainId };
            train.Cells.Add(engine);
            trains.Add(train);
            MarkPlayableEdit();
            return null;
        }

        public ValidationIssue AppendCell(int trainId, Cell cell)
        {
            var index = FindTrain(trainId);
            if (index < 0)
            {
                return MissingTrain(trainId);
            }

            var cells = Document.Def.Trains[index].Cells;
            var path = "trains[" + index + "].cells";
            var maxCells = LevelValidator.MaxCells(Document.Def.EngineCells);
            if (cells.Count >= maxCells)
            {
                return new ValidationIssue("V3", path, "a train can have at most " + maxCells + " cells");
            }

            var cellPath = path + "[" + cells.Count + "]";
            var issue = CheckCell(cell, cellPath);
            if (issue != null)
            {
                return issue;
            }

            if (cells.Count > 0)
            {
                var previous = cells[cells.Count - 1];
                if (Math.Abs((long)previous.X - cell.X) + Math.Abs((long)previous.Y - cell.Y) != 1)
                {
                    return new ValidationIssue("V3", cellPath, "cell " + cell + " does not touch " + previous);
                }
            }

            cells.Add(cell);
            MarkPlayableEdit();
            return null;
        }

        public ValidationIssue RemoveLastCell(int trainId)
        {
            var index = FindTrain(trainId);
            if (index < 0)
            {
                return MissingTrain(trainId);
            }

            var cells = Document.Def.Trains[index].Cells;
            if (cells.Count == 0)
            {
                return new ValidationIssue("V3", "trains[" + index + "].cells", "the train has no cells to remove");
            }

            cells.RemoveAt(cells.Count - 1);
            MarkPlayableEdit();
            return null;
        }

        public ValidationIssue DeleteTrain(int trainId)
        {
            var index = FindTrain(trainId);
            if (index < 0)
            {
                return MissingTrain(trainId);
            }

            Document.Def.Trains.RemoveAt(index);

            // A padlock whose key is gone would leave the draft invalid.
            foreach (var other in Document.Def.Trains)
            {
                if (other.LockedBy == trainId)
                {
                    other.LockedBy = TrainDef.NoKey;
                }
            }

            MarkPlayableEdit();
            return null;
        }

        public ValidationIssue SetColour(int trainId, int colour)
        {
            var index = FindTrain(trainId);
            if (index < 0)
            {
                return MissingTrain(trainId);
            }

            // -1 keeps a train in the layout stage while its colour is undecided.
            if (colour < -1 || colour >= Palette.ColourCount)
            {
                return new ValidationIssue("V4", "trains[" + index + "].color", "unknown colour " + colour);
            }

            var train = Document.Def.Trains[index];
            if (train.Color != colour)
            {
                train.Color = colour;
                MarkPlayableEdit();
            }

            return null;
        }

        public ValidationIssue SetCap(int cap)
        {
            if (cap < 0)
            {
                return new ValidationIssue("V1", "rules.cap", "capacity must not be negative");
            }

            if (Document.Def.Cap != cap)
            {
                Document.Def.Cap = cap;
                MarkPlayableEdit();
            }

            return null;
        }

        /// <summary>Sets how many cells the engine of every train takes (1 or 2).</summary>
        public ValidationIssue SetEngineCells(int engineCells)
        {
            if (engineCells < LevelDef.DefaultEngineCells || engineCells > LevelDef.MaxEngineCells)
            {
                return new ValidationIssue("V1", "rules.engineCells", "must be 1 or 2, was " + engineCells);
            }

            var maxCells = LevelValidator.MaxCells(engineCells);
            for (var i = 0; i < Document.Def.Trains.Count; i++)
            {
                if (Document.Def.Trains[i].Cells.Count > maxCells)
                {
                    return new ValidationIssue("V3", "trains[" + i + "].cells",
                        "a train can have at most " + maxCells + " cells with " + engineCells + " engine cell(s)");
                }
            }

            if (Document.Def.EngineCells != engineCells)
            {
                Document.Def.EngineCells = engineCells;
                MarkPlayableEdit();
            }

            return null;
        }

        public ValidationIssue SetTimetable(IReadOnlyList<TimetableEntry> entries)
        {
            if (entries == null)
            {
                return new ValidationIssue("V0", "timetable", "a timetable list is required");
            }

            var copy = new List<TimetableEntry>(entries.Count);
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var path = "timetable[" + i + "]";
                if (entry == null)
                {
                    return new ValidationIssue("V0", path, "a timetable entry is required");
                }

                if (entry.Color < 0 || entry.Color >= Palette.ColourCount)
                {
                    return new ValidationIssue("V4", path + ".color", "unknown colour " + entry.Color);
                }

                if (entry.Count < 1)
                {
                    return new ValidationIssue("V1", path + ".count", "count must be at least 1");
                }

                copy.Add(new TimetableEntry { Color = entry.Color, Count = entry.Count });
            }

            var previous = Document.Def.Timetable;
            if (!copy.Select(entry => (entry.Color, entry.Count)).SequenceEqual(previous.Select(entry => (entry.Color, entry.Count))))
            {
                Document.Def.Timetable = copy;
                MarkPlayableEdit();
            }

            return null;
        }

        public ValidationIssue SetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationIssue("V1", "name", "enter a level name");
            }

            Document.Name = name;
            return null;
        }

        /// <summary>Updates the stage and returns any issues blocking the next stage.</summary>
        public LevelStage? RefreshStage(out IReadOnlyList<ValidationIssue> issues)
        {
            var stage = LabAnalysis.InferStage(Document, out issues);
            Document.Stage = stage ?? LevelStage.Layout;
            return stage;
        }

        public int TotalCarriages => Document.Def.Trains.Sum(train => train.Carriages(Document.Def.EngineCells));

        /// <summary>The largest capacity the Lab field offers: the carriage total, or the level's own capacity when that is higher.</summary>
        public int MaxCapacity => Math.Max(TotalCarriages, Document.Def.Cap);

        /// <summary>Checks the capacity before a playtest. A capacity above the carriage total is valid: the loop just never fills.</summary>
        public ValidationIssue CheckCapacity() =>
            Document.Def.Cap < 1 ? new ValidationIssue("V8", "rules.cap", "capacity must be at least 1") : null;

        public IReadOnlyList<ValidationIssue> CheckPlayable() => LabAnalysis.CheckPlayable(Document);

        public IReadOnlyList<ValidationIssue> RecordSolution(IReadOnlyList<int> acceptedTaps) =>
            LabAnalysis.RecordSolution(Document, acceptedTaps);

        public IReadOnlyList<ValidationIssue> Measure(int games, uint seed, string simVersion,
            out IReadOnlyDictionary<ProbePolicy, int> softLocks) =>
            LabAnalysis.Measure(Document, games, seed, simVersion, out softLocks);

        /// <summary>Returns canonical text. Skip writing when needsWrite is false to preserve file bytes.</summary>
        public string GetSaveText(out bool needsWrite)
        {
            var canonical = LevelWriter.ToJson(Document);
            needsWrite = !string.Equals(canonical, _savedText, StringComparison.Ordinal);
            return canonical;
        }

        /// <summary>Sets the comparison text after a successful save or draft reload.</summary>
        public void MarkSaved(string savedText) => _savedText = savedText?.Replace("\r\n", "\n");

        private static ValidationIssue GridRange(string path, int size) =>
            new ValidationIssue("V1", path, "must be 1 to " + LevelValidator.MaxGrid + ", was " + size);

        private int FindTrain(int id) => Document.Def.Trains.FindIndex(train => train.Id == id);

        private static ValidationIssue MissingTrain(int id) =>
            new ValidationIssue("V1", "trains", "train id " + id + " does not exist");

        private ValidationIssue CheckCell(Cell cell, string path)
        {
            var def = Document.Def;
            if (cell.X < 0 || cell.X >= def.W || cell.Y < 0 || cell.Y >= def.H)
            {
                return new ValidationIssue("V2", path, "cell " + cell + " is outside the yard");
            }

            foreach (var train in def.Trains)
            {
                if (train.Cells.Contains(cell))
                {
                    return new ValidationIssue("V2", path, "cell " + cell + " is already occupied by train " + train.Id);
                }
            }

            return null;
        }

        private void MarkPlayableEdit()
        {
            if (Document.Origin == "generated" || Document.Origin == "prototype")
            {
                Document.Origin = "tweaked";
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.LevelData;
using CatExpress.Game;
using CatExpress.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatExpress.EditorTools
{
    public sealed class LevelLabWindow : EditorWindow
    {
        private const int NewTrain = -1;
        private const string SimVersion = "reference-layout-1";
        private const string FirstReviewLevelId = "lvl-0017";
        private static readonly string[] Colours = { "Ginger", "Sky", "Black", "White", "Cocoa" };
        private static readonly string[] TrainColours = { "Unassigned", "Ginger", "Sky", "Black", "White", "Cocoa" };
        private static readonly string[] EngineCellLabels = { "1", "2" };
        private static readonly int[] EngineCellValues = { 1, 2 };

        [SerializeField, Tooltip("Current draft in canonical level format.")]
        private string draftJson;
        [SerializeField, Tooltip("Path of the file opened or created by this window.")]
        private string ownedPath;
        [SerializeField, Tooltip("File text from the last open or successful save.")]
        private string savedJson;
        [SerializeField, Tooltip("Train selected for painting.")]
        private int painting = NewTrain;
        [SerializeField, Tooltip("Show the new level form.")]
        private bool creating;
        [SerializeField, Tooltip("Name of a new draft.")]
        private string newName = "New Level";
        [SerializeField, Tooltip("Width of a new yard.")]
        private int newWidth = 6;
        [SerializeField, Tooltip("Height of a new yard.")]
        private int newHeight = 7;
        [SerializeField, Tooltip("Games per measurement bot.")]
        private int games = 20;
        [SerializeField, Tooltip("Seed of the first measurement game.")]
        private long seed = 1;
        [SerializeField, Tooltip("Last action result.")]
        private string message;
        [SerializeField, Tooltip("Severity of the last action result.")]
        private MessageType messageType;
        [SerializeField, Tooltip("Position of the draft form.")]
        private Vector2 scroll;

        private LabLevel lab;
        private string liveOwnedPath;
        private string liveSavedJson;
        private IReadOnlyList<ValidationIssue> issues = Array.Empty<ValidationIssue>();
        private string[] draftPaths = Array.Empty<string>();
        private string[] draftLabels = { "Choose a level…" };

        [MenuItem("CatExpress/Levels/Level Lab")]
        public static void ShowWindow() => GetWindow<LevelLabWindow>("Level Lab");

        [MenuItem("CatExpress/Levels/Play Two-Tile Review")]
        public static void PlayTwoTileReview()
        {
            var window = GetWindow<LevelLabWindow>("Level Lab");
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                window.TryOpenLevel(Path.Combine(LevelLabFiles.DirectoryPath, FirstReviewLevelId + ".json")))
                window.Play();
        }

        private void OnEnable()
        {
            SetSavedFile(ownedPath, savedJson);
            Undo.undoRedoPerformed += RestoreUndo;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            RestoreDraft();
            RefreshDraftPicker();
            EditorApplication.delayCall += ReadRecording;
        }

        private void OnFocus() => RefreshDraftPicker();

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= RestoreUndo;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.delayCall -= ReadRecording;
        }

        private void PlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall -= ReadRecording;
                EditorApplication.delayCall += ReadRecording;
            }

            Repaint();
        }

        private void OnGUI()
        {
            var busy = EditorApplication.isPlayingOrWillChangePlaymode;
            DrawToolbar(busy);
            if (!string.IsNullOrEmpty(message))
                EditorGUILayout.HelpBox(message, messageType);

            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                using (new EditorGUI.DisabledScope(busy))
                {
                    DrawDraftPicker();
                    if (creating)
                        DrawNewForm();

                    if (lab != null)
                        DrawDraft();
                }
            }
        }

        private void DrawToolbar(bool busy)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using (new EditorGUI.DisabledScope(busy))
                {
                    if (GUILayout.Button("New", EditorStyles.toolbarButton))
                        creating = !creating;

                    if (GUILayout.Button("Open", EditorStyles.toolbarButton))
                        OpenLevel();

                    using (new EditorGUI.DisabledScope(lab == null))
                    {
                        if (GUILayout.Button("Save", EditorStyles.toolbarButton))
                            Save();

                        if (GUILayout.Button("Check", EditorStyles.toolbarButton))
                        {
                            RefreshDraft();
                            SetMessage(issues.Count == 0 ? "All stage checks passed." : "Stage checks completed.");
                        }

                        if (GUILayout.Button("Play", EditorStyles.toolbarButton))
                            Play();
                    }
                }

                using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || !LevelLabPlaySession.CanRecord))
                {
                    if (GUILayout.Button(new GUIContent("Record", "Exit the playtest and record its winning taps."), EditorStyles.toolbarButton))
                        EditorApplication.ExitPlaymode();
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawNewForm()
        {
            newName = EditorGUILayout.TextField("Name", newName);
            newWidth = EditorGUILayout.IntSlider("Width", newWidth, 1, LevelValidator.MaxGrid);
            newHeight = EditorGUILayout.IntSlider("Height", newHeight, 1, LevelValidator.MaxGrid);
            if (GUILayout.Button("Create Draft"))
                CreateDraft();
        }

        private void DrawDraft()
        {
            var doc = lab.Document;
            EditorGUILayout.LabelField(doc.Id, LevelNames.StageName(doc.Stage));
            var name = EditorGUILayout.DelayedTextField("Name", doc.Name);
            if (name != doc.Name)
                Edit("Rename level", () => lab.SetName(name));

            DrawYard(doc.Def);
            DrawTrains(doc.Def);
            DrawTimetable(doc.Def);
            DrawMeasurements();
            foreach (var issue in issues)
                EditorGUILayout.HelpBox(issue.ToString(), issue.IsWarning ? MessageType.Warning : MessageType.Error);
        }

        private void DrawYard(LevelDef def)
        {
            if (def.W < 1 || def.W > LevelValidator.MaxGrid || def.H < 1 || def.H > LevelValidator.MaxGrid)
                return;

            EditorGUILayout.LabelField(painting == NewTrain ? "Yard · New Train" : "Yard · Train " + painting, EditorStyles.boldLabel);
            var occupied = new Dictionary<Cell, string>();
            foreach (var train in def.Trains)
            {
                for (var i = 0; i < train.Cells.Count; i++)
                    occupied[train.Cells[i]] = i == 0 ? train.Id + "E" : train.Id.ToString();
            }

            var width = Mathf.Clamp((position.width - 40) / def.W, 24f, 48f);
            for (var y = 0; y < def.H; y++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (var x = 0; x < def.W; x++)
                    {
                        var cell = new Cell(x, y);
                        occupied.TryGetValue(cell, out var text);
                        if (GUILayout.Button(new GUIContent(text ?? "·", cell.ToString()), GUILayout.Width(width)))
                            Paint(cell);
                    }
                }
            }
        }

        private void DrawTrains(LevelDef def)
        {
            EditorGUILayout.LabelField("Trains", EditorStyles.boldLabel);
            if (GUILayout.Button("Paint New Train"))
                painting = NewTrain;

            foreach (var train in def.Trains.ToArray())
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var colour = EditorGUILayout.Popup("Train " + train.Id, train.Color + 1, TrainColours) - 1;
                    if (colour != train.Color)
                        Edit("Set train colour", () => lab.SetColour(train.Id, colour));

                    if (GUILayout.Button("Paint", GUILayout.Width(58)))
                        painting = train.Id;

                    using (new EditorGUI.DisabledScope(train.Cells.Count == 0))
                    {
                        if (GUILayout.Button("Undo Cell", GUILayout.Width(76)))
                            Edit("Remove last train cell", () => lab.RemoveLastCell(train.Id));
                    }

                    if (GUILayout.Button("Delete", GUILayout.Width(60)) &&
                        Edit("Delete train", () => lab.DeleteTrain(train.Id)) && painting == train.Id)
                        painting = NewTrain;
                }
            }

            var engineCells = EditorGUILayout.IntPopup("Engine cells", def.EngineCells, EngineCellLabels, EngineCellValues);
            if (engineCells != def.EngineCells)
                Edit("Set engine cells", () => lab.SetEngineCells(engineCells));

            using (new EditorGUI.DisabledScope(lab.TotalCarriages == 0))
            {
                var cap = EditorGUILayout.DelayedIntField("Capacity", def.Cap);
                if (cap != def.Cap)
                    Edit("Set loop capacity", () => lab.SetCap(Mathf.Clamp(cap, 1, lab.MaxCapacity)));
            }
        }

        private void DrawTimetable(LevelDef def)
        {
            EditorGUILayout.LabelField("Timetable", EditorStyles.boldLabel);
            var entries = def.Timetable.ToList();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    var colour = EditorGUILayout.Popup((i + 1).ToString(), entry.Color, Colours);
                    var count = EditorGUILayout.DelayedIntField(entry.Count, GUILayout.Width(55));
                    if (GUILayout.Button("Remove", GUILayout.Width(70)))
                    {
                        entries.RemoveAt(i);
                        Edit("Remove timetable request", () => lab.SetTimetable(entries));
                        break;
                    }

                    if (colour != entry.Color || count != entry.Count)
                    {
                        entries[i] = new TimetableEntry { Color = colour, Count = count };
                        Edit("Edit timetable request", () => lab.SetTimetable(entries));
                    }
                }
            }

            if (GUILayout.Button("Add Request"))
            {
                entries = def.Timetable.ToList();
                entries.Add(new TimetableEntry());
                Edit("Add timetable request", () => lab.SetTimetable(entries));
            }
        }

        private void DrawMeasurements()
        {
            EditorGUILayout.LabelField("Measurements", EditorStyles.boldLabel);
            games = Mathf.Max(1, EditorGUILayout.DelayedIntField("Games per bot", games));
            seed = Math.Max(0, Math.Min(uint.MaxValue, EditorGUILayout.LongField("Seed", seed)));
            if (GUILayout.Button("Measure"))
                Measure();

            if (lab.Document.Metrics == null)
                return;

            foreach (var rate in lab.Document.Metrics.Rates.Values)
                EditorGUILayout.LabelField(rate.Bot, rate.Wins + " wins / " + rate.Games + " games");
        }

        private void Paint(Cell cell)
        {
            if (painting == NewTrain)
            {
                var id = NewTrain;
                if (Edit("Place train engine", () => lab.AddTrain(cell, out id)))
                    painting = id;
            }
            else
                Edit("Append train cell", () => lab.AppendCell(painting, cell));
        }

        private bool Edit(string title, Func<ValidationIssue> change)
        {
            Undo.RecordObject(this, title);
            var issue = change();
            if (issue != null)
            {
                SetMessage(issue.ToString(), MessageType.Error);
                return false;
            }

            RefreshDraft();
            SetMessage(null);
            return true;
        }

        private void CreateDraft()
        {
            try
            {
                var issue = LevelLabFiles.NextId(out var id);
                LabLevel next = null;
                if (issue == null)
                    issue = LabLevel.Create(id, newName, newWidth, newHeight, out next);
                if (issue != null)
                {
                    SetMessage(issue.ToString(), MessageType.Error);
                    return;
                }

                if (!ConfirmReplaceDraft())
                    return;

                SetDraft(next, null, null);
            }
            catch (IOException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
            catch (UnauthorizedAccessException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
        }

        private void OpenLevel()
        {
            var path = EditorUtility.OpenFilePanel("Open Cat Express level", LevelLabFiles.OpenPath, "json");
            if (!string.IsNullOrEmpty(path))
                TryOpenLevel(path);
        }

        private void DrawDraftPicker()
        {
            if (draftPaths.Length == 0)
                return;

            var selected = Array.IndexOf(draftPaths, ownedPath) + 1;
            var next = EditorGUILayout.Popup("Level to play", selected, draftLabels);
            if (next > 0 && next != selected)
                TryOpenLevel(draftPaths[next - 1]);
        }

        private void RefreshDraftPicker()
        {
            var paths = new List<string>();
            var labels = new List<string> { "Choose a level…" };
            try
            {
                foreach (var folder in new[] { LevelLabFiles.DirectoryPath, LevelLabFiles.DraftsPath })
                {
                    if (!Directory.Exists(folder))
                        continue;

                    foreach (var path in LevelFolder.LevelFiles(folder))
                    {
                        LabLevel.Open(File.ReadAllText(path), out var draft);
                        if (draft == null)
                            continue;

                        paths.Add(Path.GetFullPath(path));
                        labels.Add($"{draft.Document.Id} · {draft.Document.Name}");
                    }
                }
            }
            catch (IOException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
            catch (UnauthorizedAccessException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }

            draftPaths = paths.ToArray();
            draftLabels = labels.ToArray();
        }

        private bool TryOpenLevel(string path)
        {
            try
            {
                if (!LevelLabFiles.IsLevelPath(path))
                {
                    SetMessage("Choose a lvl-NNNN.json file in CatExpress/Data/Levels or its Drafts folder.", MessageType.Error);
                    return false;
                }

                var text = File.ReadAllText(path);
                var found = LabLevel.Open(text, out var next);
                if (next == null || next.Document.Id + ".json" != Path.GetFileName(path))
                {
                    issues = found;
                    SetMessage(next == null ? string.Join("\n", found) : "The file name must match the level ID.", MessageType.Error);
                    return false;
                }

                if (!ConfirmReplaceDraft())
                    return false;

                SetDraft(next, Path.GetFullPath(path), text);
                return true;
            }
            catch (IOException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
            catch (UnauthorizedAccessException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }

            return false;
        }

        private void SetDraft(LabLevel next, string path, string original)
        {
            Undo.ClearUndo(this);
            lab = next;
            SetSavedFile(path, original);
            painting = NewTrain;
            creating = false;
            UpdateIssues();
            CacheDraft();
            SetMessage(null);
        }

        private bool ConfirmReplaceDraft() =>
            lab == null || !NeedsWrite() || EditorUtility.DisplayDialog("Discard draft?",
                "The current draft has unsaved changes.", "Discard", "Keep Editing");

        private bool NeedsWrite()
        {
            lab.GetSaveText(out var needsWrite);
            return needsWrite;
        }

        private void Save()
        {
            RefreshDraft();
            var text = lab.GetSaveText(out var needsWrite);
            if (!needsWrite)
            {
                SetMessage("The file is unchanged.");
                return;
            }

            // A file opened from either folder saves back to its own path; a new level starts in Drafts.
            var path = !string.IsNullOrEmpty(ownedPath) && LevelLabFiles.IsLevelPath(ownedPath)
                ? ownedPath
                : LevelLabFiles.DraftPath(lab.Document.Id);
            try
            {
                var error = LevelLabFiles.Write(path, text, ownedPath, savedJson);
                if (error != null)
                {
                    SetMessage(error, MessageType.Warning);
                    return;
                }

                SetSavedFile(path, text);
                lab.MarkSaved(text);
                LevelLabFiles.Import(path);
                RefreshDraftPicker();
                SetMessage("Saved " + Path.GetFileName(path) + ".");
            }
            catch (IOException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
            catch (UnauthorizedAccessException error)
            {
                SetMessage(error.Message, MessageType.Error);
            }
        }

        private void Measure()
        {
            if (!CheckPlayable())
                return;

            Undo.RecordObject(this, "Measure level");
            issues = lab.Measure(games, (uint)seed, SimVersion, out var softLocks);
            if (issues.Count == 0)
            {
                RefreshDraft();
                SetMessage("Soft-locks — random " + softLocks[ProbePolicy.Random] +
                    ", adversarial " + softLocks[ProbePolicy.Adversarial] + ".");
            }
        }

        private bool CheckPlayable()
        {
            var capIssue = lab.CheckCapacity();
            issues = capIssue == null ? lab.CheckPlayable() : new[] { capIssue };
            if (issues.Count == 0)
                return true;

            SetMessage("Fix the playable level issues first.", MessageType.Error);
            return false;
        }

        private void Play()
        {
            if (!CheckPlayable())
                return;

            var gameScene = SceneManager.GetSceneByPath(LevelLabPlaySession.ScenePath);
            if (gameScene.isLoaded && gameScene.isDirty)
            {
                SetMessage("Game.unity has unsaved changes. Resolve them before starting the playtest.", MessageType.Warning);
                return;
            }

            var gameAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelLabPlaySession.ScenePath);
            if (gameAsset == null)
            {
                SetMessage("Could not find Game.unity.", MessageType.Error);
                return;
            }

            var startScene = EditorSceneManager.playModeStartScene;
            if (startScene != null && startScene != gameAsset)
            {
                SetMessage("Clear the custom Play Mode Start Scene or set it to Game.unity before testing.", MessageType.Warning);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            RefreshDraft();
            try
            {
                EditorSceneManager.OpenScene(LevelLabPlaySession.ScenePath, OpenSceneMode.Single);
                LevelLabPlaySession.Begin(draftJson, lab.Document.Id, LevelHash.Compute(lab.Document.Def));
                SetMessage("Play the draft. After a win, use Record or exit Play mode to check the solution.");
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) when (error is IOException || error is ArgumentException || error is InvalidOperationException)
            {
                LevelLabPlaySession.Cancel();
                SetMessage(error.Message, MessageType.Error);
            }
        }

        private void ReadRecording()
        {
            if (lab == null || !LevelLabPlaySession.TakeResult(out var id, out var hash, out var taps, out var failure))
                return;

            Repaint();

            if (!string.IsNullOrEmpty(failure))
                SetMessage(failure, MessageType.Warning);
            else if (id != lab.Document.Id || hash != LevelHash.Compute(lab.Document.Def))
                SetMessage("The recorded playtest belongs to a different draft.", MessageType.Warning);
            else
            {
                Undo.RecordObject(this, "Record level solution");
                issues = lab.RecordSolution(taps);
                if (issues.Count == 0)
                {
                    RefreshDraft();
                    SetMessage("Solution recorded and verified with a settled replay.");
                }
                else
                    SetMessage("The settled replay rejected the recording.", MessageType.Error);
            }
        }

        private void RestoreDraft()
        {
            lab = null;
            if (!string.IsNullOrEmpty(draftJson))
            {
                issues = LabLevel.Open(draftJson, out lab);
                if (lab != null)
                {
                    lab.MarkSaved(string.IsNullOrEmpty(ownedPath) ? null : savedJson);
                    if (painting != NewTrain && !lab.Document.Def.Trains.Any(train => train.Id == painting))
                        painting = NewTrain;

                    UpdateIssues();
                }
                else
                    SetMessage(string.Join("\n", issues), MessageType.Error);
            }

            Repaint();
        }

        private void RefreshDraft()
        {
            UpdateIssues();
            CacheDraft();
        }

        private void UpdateIssues()
        {
            lab.RefreshStage(out issues);
        }

        private void SetSavedFile(string path, string text)
        {
            liveOwnedPath = ownedPath = path;
            liveSavedJson = savedJson = text;
        }

        private void RestoreUndo()
        {
            // Undo restores the draft but the disk still holds the latest successful save.
            ownedPath = liveOwnedPath;
            savedJson = liveSavedJson;
            RestoreDraft();
        }

        private void CacheDraft() => draftJson = lab.GetSaveText(out _);

        private void SetMessage(string text, MessageType type = MessageType.Info)
        {
            message = text;
            messageType = type;
        }
    }
}

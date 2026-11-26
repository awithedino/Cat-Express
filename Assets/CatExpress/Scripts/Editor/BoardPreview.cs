using System;
using CatExpress.Core.Layout;
using CatExpress.Core.Sim;
using CatExpress.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatExpress.EditorTools
{
    /// <summary>Builds the board for one level in Edit mode so the scene can be arranged without Play. The preview is never saved.</summary>
    [InitializeOnLoad]
    public static class BoardPreview
    {
        private const string EnabledKey = "CatExpress.BoardPreview.Enabled";
        private const string LevelKey = "CatExpress.BoardPreview.Level";
        private const string MenuPath = "CatExpress/Board/";
        private const double SettleSeconds = 0.25;

        private static int anchorSignature;
        private static double anchorChangedAt = -1;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set => EditorPrefs.SetBool(EnabledKey, value);
        }

        /// <summary>Zero-based playlist index of the level shown in Edit mode.</summary>
        public static int Level
        {
            get => Mathf.Max(0, EditorPrefs.GetInt(LevelKey, 0));
            set => EditorPrefs.SetInt(LevelKey, Mathf.Max(0, value));
        }

        static BoardPreview()
        {
            EditorApplication.delayCall += Refresh;
            EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += Refresh;
            EditorSceneManager.sceneSaving += (scene, path) => ClearAll();
            EditorSceneManager.sceneSaved += scene => EditorApplication.delayCall += Refresh;
            EditorSceneManager.sceneClosing += (scene, removing) => ClearAll();
            AssemblyReloadEvents.beforeAssemblyReload += ClearAll;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += WatchAnchors;
        }

        // Rebuilds once the markers stop moving, so dragging one shows the result without a build per frame.
        private static void WatchAnchors()
        {
            if (!Enabled || !CanBuild())
                return;

            var signature = 0;
            foreach (var board in UnityEngine.Object.FindObjectsOfType<BoardView>())
                signature = signature * 31 + board.AnchorSignature();

            if (signature != anchorSignature)
            {
                anchorSignature = signature;
                anchorChangedAt = EditorApplication.timeSinceStartup;
            }
            else if (anchorChangedAt >= 0 && EditorApplication.timeSinceStartup - anchorChangedAt > SettleSeconds)
            {
                anchorChangedAt = -1;
                Refresh(true);
            }
        }

        [MenuItem(MenuPath + "Show preview in Edit mode")]
        private static void Toggle()
        {
            Enabled = !Enabled;
            if (Enabled)
                Refresh();
            else
                ClearAll();
        }

        [MenuItem(MenuPath + "Show preview in Edit mode", true)]
        private static bool ToggleChecked()
        {
            Menu.SetChecked(MenuPath + "Show preview in Edit mode", Enabled);
            return true;
        }

        [MenuItem(MenuPath + "Rebuild preview")]
        public static void Rebuild() => Refresh(true);

        [MenuItem(MenuPath + "Preview next level")]
        private static void Next()
        {
            Level++;
            Refresh(true);
        }

        [MenuItem(MenuPath + "Preview previous level")]
        private static void Previous()
        {
            Level--;
            Refresh(true);
        }

        public static void ClearAll()
        {
            foreach (var board in UnityEngine.Object.FindObjectsOfType<BoardView>())
            {
                var scene = board.gameObject.scene;
                board.ClearBuilt();
            }
        }

        private static void Refresh() => Refresh(false);

        private static void Refresh(bool force)
        {
            if ((!Enabled && !force) || !CanBuild())
                return;

            foreach (var board in UnityEngine.Object.FindObjectsOfType<BoardView>())
            {
                var scene = board.gameObject.scene;
                if (!scene.isLoaded)
                    continue;

                try
                {
                    board.ClearBuilt();
                    var simulation = MakeSimulation(scene);
                    if (simulation != null)
                    {
                        board.BuildPreview(simulation);
                        ShowCount(board, simulation, scene);
                    }
                }
                catch (Exception error)
                {
                    board.ClearBuilt();
                    Debug.LogWarning($"Board preview failed for level {Level + 1}: {error.Message}");
                }
            }
        }

        private static bool CanBuild() =>
            !Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
            !EditorApplication.isUpdating && !BuildPipeline.isBuildingPlayer && StageUtility.GetCurrentStage() is MainStage;

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                ClearAll();
            else if (change == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += Refresh;
        }

        // The feedback director is what drives the sign in Play; here it shows the starting count once.
        private static void ShowCount(BoardView board, Simulation simulation, UnityEngine.SceneManagement.Scene scene)
        {
            if (board.LoopSign == null)
                return;

            foreach (var director in UnityEngine.Object.FindObjectsOfType<Game.Feedback.FeedbackDirector>())
            {
                if (director.gameObject.scene != scene)
                    continue;

                var config = new SerializedObject(director).FindProperty("config").objectReferenceValue as Game.Feedback.FeedbackConfig;
                if (config == null)
                    return;

                board.LoopSign.Show(simulation.Load, simulation.Cap, config.GreenColor, config.RedColor, 0f);
                return;
            }
        }

        private static Simulation MakeSimulation(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var controller in UnityEngine.Object.FindObjectsOfType<GameController>())
            {
                if (controller.gameObject.scene != scene)
                    continue;

                var serialized = new SerializedObject(controller);
                var database = serialized.FindProperty("database").objectReferenceValue as LevelDatabase;
                if (database == null || database.Count == 0)
                    return null;

                var paired = serialized.FindProperty("pairedTunnels").boolValue;
                var index = Mathf.Clamp(Level, 0, database.Count - 1);
                var def = database.Load(index).Def;
                return new Simulation(def, paired ? ReferenceLayout.ComputePaired(def) : null);
            }

            return null;
        }
    }
}

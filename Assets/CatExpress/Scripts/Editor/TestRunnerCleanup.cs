using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatExpress.EditorTools
{
    /// <summary>
    /// Removes orphaned Unity Test Framework 1.1.33 PlayMode runner objects in Edit mode so
    /// PlaymodeLauncher.BackgroundWatcher does not throw NullReferenceException on ordinary Play exits.
    /// </summary>
    [InitializeOnLoad]
    internal static class TestRunnerCleanup
    {
        private const string RunnerObjectName = "Code-based tests runner";
        private const string RunnerComponentName = "PlaymodeTestsController";
        private const string TestHostScenePrefix = "InitTestScene";

        static TestRunnerCleanup()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += CleanupOrphanedRunners;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall -= CleanupOrphanedRunners;
                EditorApplication.delayCall += CleanupOrphanedRunners;
            }
            else if (state == PlayModeStateChange.ExitingEditMode)
            {
                CleanupOrphanedRunners();
            }
        }

        private static void CleanupOrphanedRunners()
        {
            if (EditorApplication.isPlaying)
                return;

            if (SceneManager.GetActiveScene().name.StartsWith(TestHostScenePrefix, StringComparison.Ordinal))
                return;

            var objects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (var i = 0; i < objects.Length; i++)
            {
                var go = objects[i];
                if (go == null || EditorUtility.IsPersistent(go) || go.name != RunnerObjectName)
                    continue;

                if (go.GetComponent(RunnerComponentName) == null)
                    continue;

                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}

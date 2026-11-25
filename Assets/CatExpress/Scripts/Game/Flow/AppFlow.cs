using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CatExpress.Core.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace CatExpress.Game
{
    public static class AppFlow
    {
        private const string SplashScene = "Splash";
        private const string MenuScene = "MainMenu";
        private const string GameScene = "Game";
        private static ISaveService saves;
#if UNITY_EDITOR
        private static ISaveService editorSaveOverride;
#endif
        private static SaveData progress;
        private static TransitionScreen screen;
        public static bool IsSessionActive { get; private set; }
        public static bool IsTransitioning { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            saves = null;
#if UNITY_EDITOR
            editorSaveOverride = null;
#endif
            progress = null;
            screen = null;
            IsSessionActive = false;
            IsTransitioning = false;
        }

        internal static void BeginSession(TransitionScreen prefab)
        {
            if (IsSessionActive) return;
            var transition = TransitionScreen.Ensure(prefab);
            ISaveService service = new JsonFileSave(Path.Combine(Application.persistentDataPath, "cat-express-save.json"));
#if UNITY_EDITOR
            if (editorSaveOverride != null)
                service = editorSaveOverride;
#endif
            var loaded = service.Load();
            screen = transition;
            saves = service;
            progress = loaded;
            IsSessionActive = true;
        }

        public static int StartingLevelIndex(LevelDatabase database)
        {
            if (!IsSessionActive) return 0;
            return FlowRules.StartingLevelIndex(progress, LevelIds(database));
        }

        public static void RecordWin(LevelDatabase database, int levelIndex)
        {
            if (!IsSessionActive) return;
#if UNITY_EDITOR
            if (LevelLabPlaySession.IsActive) return;
#endif
            var updated = progress.Copy();
            FlowRules.RecordWin(updated, LevelIds(database), levelIndex);
            if (updated.currentLevelId == progress.currentLevelId && updated.playlistCompleted == progress.playlistCompleted) return;
            try { saves.Save(updated); progress = updated; }
            catch (Exception ex) { Debug.LogError("Could not save level progress: " + ex.Message); }
        }

        public static bool HasCompletedPlaylist(LevelDatabase database) =>
            IsSessionActive && FlowRules.IsPlaylistComplete(progress, LevelIds(database));

        public static bool GoHome() => IsSessionActive && LoadScene(MenuScene, false);

        public static bool ReplaceLevel(Action load)
        {
            if (!IsSessionActive || IsTransitioning || screen == null || load == null) return false;
            IsTransitioning = true;
            screen.StartCoroutine(ReplaceRoutine(load));
            return true;
        }

        internal static bool OpenSplash() => LoadScene(SplashScene, false);
        internal static bool EnterGame() => LoadScene(GameScene, true);
        internal static bool RouteFromSplash() => FlowRules.StartsAtGame(progress) ? EnterGame() : LoadScene(MenuScene, false);

        internal static void RevealIfReady()
        {
            if (!IsTransitioning && screen != null)
            {
                IsTransitioning = true;
                screen.StartCoroutine(RevealRoutine());
            }
        }

        private static List<string> LevelIds(LevelDatabase database)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            var ids = new List<string>(database.Count);
            for (var i = 0; i < database.Count; i++) ids.Add(database.LevelIdAt(i));
            return ids;
        }

        private static bool LoadScene(string name, bool markLaunched)
        {
            if (!IsSessionActive || IsTransitioning || screen == null) return false;
            IsTransitioning = true;
            screen.StartCoroutine(LoadRoutine(name, markLaunched));
            return true;
        }

        private static IEnumerator LoadRoutine(string name, bool markLaunched)
        {
            yield return screen.Hide();
            AsyncOperation operation = null;
            try
            {
                if (Application.CanStreamedLevelBeLoaded(name)) operation = SceneManager.LoadSceneAsync(name, LoadSceneMode.Single);
#if UNITY_EDITOR
                else operation = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/CatExpress/Scenes/" + name + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
                if (operation == null) Debug.LogError("Could not load scene " + name + ". Check the scene path or Build Settings.");
            }
            catch (Exception ex) { Debug.LogError("Could not load scene " + name + ": " + ex.Message); }
            if (operation != null)
            {
                yield return operation;
                yield return null;
                if (SceneManager.GetActiveScene().name == name && markLaunched && !progress.hasLaunched)
                {
                    var updated = progress.Copy();
                    updated.hasLaunched = true;
                    try { saves.Save(updated); progress = updated; }
                    catch (Exception ex) { Debug.LogError("Could not save launch state: " + ex.Message); }
                }
            }
            yield return screen.Reveal();
            IsTransitioning = false;
        }

        private static IEnumerator ReplaceRoutine(Action load)
        {
            yield return screen.Hide();
            try { load(); }
            catch (Exception ex) { Debug.LogError("Could not load level: " + ex.Message); }
            yield return null;
            yield return screen.Reveal();
            IsTransitioning = false;
        }

        private static IEnumerator RevealRoutine()
        {
            yield return screen.Reveal();
            IsTransitioning = false;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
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
        private const string MenuScene = "Assets/CatExpress/Scenes/MainMenu.unity";
        private const string GameScene = "Assets/CatExpress/Scenes/Game.unity";
        private static ISaveService saves;
#if UNITY_EDITOR
        private static ISaveService editorSaveOverride;
#endif
        private static SaveData progress;
        private static TransitionScreen screen;
        private static EconomyTuning economyTuning = EconomyTuning.Defaults();
        public static bool IsSessionActive { get; private set; }
        public static bool IsTransitioning { get; private set; }
        internal static float BootLoadProgress { get; private set; }
        internal static Func<bool> BootGate { get; set; }
        internal static bool RefillRequested { get; set; }
        internal static int RefillPrice => Economy.FirstRefillFree ? 0 : economyTuning.RefillPrice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            saves = null;
#if UNITY_EDITOR
            editorSaveOverride = null;
#endif
            progress = null;
            screen = null;
            economyTuning = EconomyTuning.Defaults();
            IsSessionActive = false;
            IsTransitioning = false;
            BootLoadProgress = 0f;
            BootGate = null;
            RefillRequested = false;
        }

        internal static void BeginSession(TransitionScreen prefab)
        {
            if (IsSessionActive) return;
            var transition = TransitionScreen.Ensure(prefab);
            ISaveService service = new PlayerPrefsSave(PlayerPrefsSave.DefaultKey, economyTuning);
#if UNITY_EDITOR
            if (editorSaveOverride != null)
                service = editorSaveOverride;
#endif
            var loaded = service.Load();
            EconomyRules.Refresh(loaded, economyTuning, UtcNow());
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

        public static void RecordWin(LevelDatabase database, int levelIndex, int toots = 0)
        {
            if (!IsSessionActive) return;
#if UNITY_EDITOR
            if (LevelLabPlaySession.IsActive) return;
#endif
            var ids = LevelIds(database);
            Commit(updated =>
            {
                var beforeId = updated.currentLevelId;
                var beforeCompleted = updated.playlistCompleted;
                FlowRules.RecordWin(updated, ids, levelIndex);
                if (updated.currentLevelId == beforeId && updated.playlistCompleted == beforeCompleted) return false;
                var reward = (long)economyTuning.WinCoins + (toots == 0 ? economyTuning.PerfectCoins : 0);
                updated.coins = (int)Math.Min(int.MaxValue, (long)updated.coins + reward);
                BoosterRules.EnsureUnlockedForLevel(updated, BoosterRules.UnlockedLevelNumber(updated, ids), economyTuning);
                return true;
            });
        }

        public static void ConfigureEconomy(EconomyConfig config)
        {
            if (IsSessionActive) return;
            economyTuning = config == null ? EconomyTuning.Defaults() : config.ToTuning();
        }

        public static EconomySnapshot Economy => new EconomySnapshot(progress ?? economyTuning.NewSave(), economyTuning, UtcNow());
        public static bool SoundEnabled => progress == null || progress.soundEnabled;
        public static bool MusicEnabled => progress == null || progress.musicEnabled;
        public static bool HapticsEnabled => progress == null || progress.hapticsEnabled;
        public static bool ReducedMotion => progress != null && progress.reducedMotion;

        public static bool TryRefillHearts() => Commit(data => EconomyRules.Refill(data, economyTuning, UtcNow()));
        public static bool GrantHeart() => Commit(data => EconomyRules.GrantHeart(data, economyTuning, UtcNow()));
        public static bool TryBuyBoosters(int price, int crane, int stationBell, int treat) => Commit(data => EconomyRules.Buy(data, price, crane, stationBell, treat));
        public static bool GrantDemoPurchase(int coins, int crane, int stationBell, int treat) => Commit(data => EconomyRules.Grant(data, coins, crane, stationBell, treat));
        public static bool SpendBooster(BoosterType booster) => Commit(data => EconomyRules.SpendBooster(data, booster));
        public static bool LoseHeart() => Commit(data => EconomyRules.LoseHeart(data, economyTuning, UtcNow()));

        public static void SetSettings(bool sound, bool music, bool haptics, bool reducedMotion)
        {
            Commit(data =>
            {
                if (data.soundEnabled == sound && data.musicEnabled == music && data.hapticsEnabled == haptics && data.reducedMotion == reducedMotion) return false;
                data.soundEnabled = sound; data.musicEnabled = music;
                data.hapticsEnabled = haptics; data.reducedMotion = reducedMotion;
                return true;
            });
        }

        private static long UtcNow() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private static bool Commit(Func<SaveData, bool> mutate)
        {
            if (!IsSessionActive) return false;
            var updated = progress.Copy();
            EconomyRules.Refresh(updated, economyTuning, UtcNow());
            if (!mutate(updated)) return false;
            try { saves.Save(updated); progress = updated; return true; }
            catch (Exception ex) { Debug.LogError("Could not save progress: " + ex.Message); return false; }
        }

        public static bool HasCompletedPlaylist(LevelDatabase database) =>
            IsSessionActive && FlowRules.IsPlaylistComplete(progress, LevelIds(database));

        public static int UnlockedLevelNumber(LevelDatabase database)
        {
            if (!IsSessionActive || database == null || database.Count == 0) return 1;
            return BoosterRules.UnlockedLevelNumber(progress, LevelIds(database));
        }

        public static int BoosterUnlockLevel(BoosterType booster) => BoosterRules.UnlockLevel(booster, economyTuning);

        public static int BoosterSinglePrice(BoosterType booster) => BoosterRules.SinglePrice(booster, economyTuning);

        public static bool IsBoosterUnlocked(BoosterType booster, int levelNumber) =>
            BoosterRules.IsUnlocked(progress, booster, levelNumber, economyTuning);

        public static bool EnsureBoostersUnlocked(LevelDatabase database, int levelNumber = 0)
        {
            if (!IsSessionActive) return false;
            var target = levelNumber;
            if (database != null && database.Count > 0)
                target = Math.Max(target, BoosterRules.UnlockedLevelNumber(progress, LevelIds(database)));
            return Commit(data => BoosterRules.EnsureUnlockedForLevel(data, target, economyTuning));
        }

        public static bool TryBuySingleBooster(BoosterType booster)
        {
            var price = BoosterSinglePrice(booster);
            var crane = booster == BoosterType.Crane ? 1 : 0;
            var bell = booster == BoosterType.StationBell ? 1 : 0;
            var treat = booster == BoosterType.Treat ? 1 : 0;
            return TryBuyBoosters(price, crane, bell, treat);
        }

        public static bool GrantFreeBooster(BoosterType booster)
        {
            var crane = booster == BoosterType.Crane ? 1 : 0;
            var bell = booster == BoosterType.StationBell ? 1 : 0;
            var treat = booster == BoosterType.Treat ? 1 : 0;
            return GrantDemoPurchase(0, crane, bell, treat);
        }

        public static bool TutorialPending(int levelIndex) =>
            TutorialRules.ShouldRun(IsSessionActive, levelIndex, progress != null && progress.tutorialLevel1Done);

        internal static bool CompleteTutorial() => Commit(data =>
        {
            if (data.tutorialLevel1Done) return false;
            data.tutorialLevel1Done = true;
            return true;
        });

        public static bool BoosterTutorialPending(int levelNumber, out BoosterType booster) =>
            TutorialRules.TryPendingBooster(IsSessionActive, levelNumber, economyTuning, progress, out booster);

        internal static bool CompleteBoosterTutorial(BoosterType booster) =>
            Commit(data => BoosterRules.MarkTutorialDone(data, booster));

        public static bool IsTutorialDone(string tutorialId) =>
            TutorialRules.IsTutorialDone(progress, tutorialId);

        public static bool NamedTutorialPending(string tutorialId) =>
            TutorialRules.ShouldRunTutorial(IsSessionActive, progress, tutorialId);

        public static bool CompleteNamedTutorial(string tutorialId) =>
            Commit(data => TutorialRules.MarkTutorialDone(data, tutorialId));

        public static bool GoHome() => IsSessionActive && LoadScene(MenuScene, false);

        public static bool ReplaceLevel(Action load)
        {
            if (!IsSessionActive || IsTransitioning || screen == null || load == null) return false;
            IsTransitioning = true;
            screen.StartCoroutine(ReplaceRoutine(load));
            return true;
        }

        internal static bool EnterGame() => LoadScene(GameScene, true);

        internal static bool OpenFromBoot(float startedAt, float minimumSeconds)
        {
            if (!IsSessionActive || IsTransitioning || screen == null) return false;
            var startsAtGame = FlowRules.StartsAtGame(progress);
            IsTransitioning = true;
            screen.ShowClear();
            screen.StartCoroutine(BootRoutine(startsAtGame ? GameScene : MenuScene, startsAtGame, startedAt, minimumSeconds));
            return true;
        }

        internal static void RevealIfReady()
        {
            if (!IsTransitioning && screen != null && !screen.IsClear)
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

        private static bool LoadScene(string path, bool markLaunched)
        {
            if (!IsSessionActive || IsTransitioning || screen == null) return false;
            IsTransitioning = true;
            screen.StartCoroutine(LoadRoutine(path, markLaunched));
            return true;
        }

        private static IEnumerator BootRoutine(string path, bool markLaunched, float startedAt, float minimumSeconds)
        {
            BootLoadProgress = 0f;
            var operation = StartSceneLoad(path);
            if (operation != null)
            {
                operation.allowSceneActivation = false;
                while (true)
                {
                    BootLoadProgress = Mathf.Clamp01(operation.progress);
                    if (BootLoadProgress >= BootProgress.ReadyLoadProgress &&
                        Time.unscaledTime - startedAt >= minimumSeconds &&
                        (BootGate == null || BootGate()))
                        break;

                    yield return null;
                }

                operation.allowSceneActivation = true;
                yield return operation;
                BootLoadProgress = Mathf.Clamp01(operation.progress);
                yield return null;
                MarkLaunchedIfArrived(path, markLaunched);
            }
            IsTransitioning = false;
        }

        private static IEnumerator LoadRoutine(string path, bool markLaunched)
        {
            yield return screen.Hide(path != MenuScene);
            var operation = StartSceneLoad(path);
            if (operation != null)
            {
                yield return operation;
                yield return null;
                MarkLaunchedIfArrived(path, markLaunched);
            }
            yield return screen.Reveal();
            IsTransitioning = false;
        }

        private static AsyncOperation StartSceneLoad(string path)
        {
            AsyncOperation operation = null;
            try
            {
                var buildIndex = SceneUtility.GetBuildIndexByScenePath(path);
                if (buildIndex >= 0) operation = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
#if UNITY_EDITOR
                else operation = EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
                if (operation == null) Debug.LogError("Could not load scene " + path + ". Check the scene path or Build Settings.");
            }
            catch (Exception ex) { Debug.LogError("Could not load scene " + path + ": " + ex.Message); }
            return operation;
        }

        private static void MarkLaunchedIfArrived(string path, bool markLaunched)
        {
            if (!markLaunched || progress.hasLaunched || SceneManager.GetActiveScene().path != path) return;
            var updated = progress.Copy();
            updated.hasLaunched = true;
            try { saves.Save(updated); progress = updated; }
            catch (Exception ex) { Debug.LogError("Could not save launch state: " + ex.Message); }
        }

        private static IEnumerator ReplaceRoutine(Action load)
        {
            yield return screen.Hide(nightToDay: true);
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

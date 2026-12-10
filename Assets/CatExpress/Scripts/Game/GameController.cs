using System;
using CatExpress.Core.Bots;
using CatExpress.Core.Flow;
using CatExpress.Core.Layout;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField, Tooltip("Ready level assets generated from the canonical playlist.")]
        private LevelDatabase database;
        [SerializeField, Tooltip("The board and train views for the current attempt.")]
        private BoardView board;
        [SerializeField, Tooltip("Orthographic camera used to resolve taps onto the board plane.")]
        private BoardCamera boardCamera;
        [SerializeField, Tooltip("The gameplay HUD and outcome panel.")]
        private GameHud hud;
        [SerializeField, Tooltip("Scene EventSystem used to keep UI taps off the board.")]
        private EventSystem eventSystem;
        [SerializeField, Min(1), Tooltip("One-based playlist position when the scene starts.")]
        private int startingLevel = 1;
        [SerializeField, Tooltip("Use left and right tunnel routes instead of the prototype's single route.")]
        private bool pairedTunnels = true;
        [SerializeField, Min(0), Tooltip("Seconds to show short tap and booster feedback.")]
        private float feedbackSeconds = 1.6f;
        [SerializeField, Min(0), Tooltip("Seconds between a win and its panel.")]
        private float winPanelDelay = 0.25f;
        [SerializeField, Min(0), Tooltip("Seconds between an unrecoverable loss and its panel.")]
        private float failPanelDelay = 0.7f;
        [SerializeField, Min(0), Tooltip("Total seconds stuck before the revive offer, including the simulation grace period.")]
        private float reviveAfterStuckSeconds = 1f;
        [SerializeField, Min(0), Tooltip("Seconds of inactivity before pulsing a free train hint (0 disables).")]
        private float idleHintSeconds = 10f;

        private const int TicksPerFrame = 3;
        private const int MinReviveSlots = 3;
        private const string LockedTreatMessage = "Locked trains hold those cats.";
        private LevelDocument document;
        private ReplayBot autoplay;
#if UNITY_EDITOR
        private LevelLabPlaySession labPlay;
#endif
        private double accumulated;
        private double feedbackRemaining;
        private double resultRemaining;
        private double idleSeconds;
        private int levelIndex;
        private int pendingReviveSlots = MinReviveSlots;
        private int displayedCrane = -1;
        private int displayedBell = -1;
        private int displayedTreat = -1;
        private bool displayedCraneFree;
        private bool displayedBellFree;
        private bool displayedTreatFree;
        private bool displayedCraneArmed;
        private bool displayedTreatArmed;
        private bool displayedCraneUnlocked = true;
        private bool displayedBellUnlocked = true;
        private bool displayedTreatUnlocked = true;
        private bool displayedCanBuy;
        private bool craneUnlocked = true;
        private bool bellUnlocked = true;
        private bool treatUnlocked = true;
        private bool appSession;
        private bool attemptInteracted;
        private bool reviveUsed;
        private bool awaitingRevive;
        private bool finalLossRecorded;
        private bool previewingOutcome;
        private Action pendingExit;
        private TutorialTaps tapPolicy;
        private int allowedTrainId = -1;
        private int allowedStationIndex = -1;
        private BoosterType? allowedTutorialBooster;
        private LevelDocument debugDocument;

        public Simulation CurrentSimulation { get; private set; }
        public int LevelIndex => levelIndex;
        public int LevelCount => database.Count;
        public bool IsPaused { get; private set; }
        public bool TutorialHold { get; set; }
        public bool HoldResult { get; set; }
        internal bool IsTutorialEligibleAttempt => appSession && autoplay == null;
        public event Action<Simulation> LevelLoaded;
        public event Action<SimEvent> EventDispatched;
        public event Action<Simulation> TickCompleted;
        public event Action<BoosterType, bool> BoosterArmedChanged;
        public event Action<int, int> AutoplayTapped;
        /// <summary>Raised with the station index when the Treat fish starts falling, before the Treat is applied.</summary>
        public event Action<int> TreatDropStarted;

        private bool IsCraneAnimating => board != null && board.IsCraneAnimating;
        public bool IsTreatDropping => board != null && board.IsTreatDropping;
        private bool Frozen => pendingExit != null || IsPaused || TutorialHold || previewingOutcome || IsCraneAnimating ||
            IsTreatDropping;
        private bool CanOpenSettings => CurrentSimulation != null && !CurrentSimulation.Ended &&
            !Frozen && !AppFlow.IsTransitioning && !hud.ResultVisible && !hud.SettingsOpen && !hud.HasOpenPopup;

        private void Awake()
        {
            if (database == null || board == null || boardCamera == null || hud == null || eventSystem == null)
                throw new InvalidOperationException("GameController requires database, board, boardCamera, hud and eventSystem.");

            if (database.Count == 0)
                throw new InvalidOperationException("GameController requires a nonempty level database.");
        }

        private void OnEnable()
        {
            hud.RestartRequested += RestartWithTransition;
            hud.CraneRequested += ArmCrane;
            hud.StationBellRequested += UseStationBell;
            hud.TreatRequested += ArmTreat;
            hud.ResultAccepted += AcceptResult;
            hud.ReviveRequested += ReviveAttempt;
            hud.GiveUpRequested += GiveUp;
            hud.HomeRequested += GoHome;
            hud.SettingsRequested += OpenSettings;
            hud.CoinShopRequested += OpenCoinShop;
        }

        private void OnDisable()
        {
            hud.RestartRequested -= RestartWithTransition;
            hud.CraneRequested -= ArmCrane;
            hud.StationBellRequested -= UseStationBell;
            hud.TreatRequested -= ArmTreat;
            hud.ResultAccepted -= AcceptResult;
            hud.ReviveRequested -= ReviveAttempt;
            hud.GiveUpRequested -= GiveUp;
            hud.HomeRequested -= GoHome;
            hud.SettingsRequested -= OpenSettings;
            hud.CoinShopRequested -= OpenCoinShop;
        }

        private void Start()
        {
            appSession = AppFlow.IsSessionActive;
            LoadLevel(appSession ? AppFlow.StartingLevelIndex(database) : Mathf.Clamp(startingLevel - 1, 0, LevelCount - 1));
        }

        private void Update()
        {
            if (CurrentSimulation == null)
                return;

            if (pendingExit != null && Input.GetKeyDown(KeyCode.Escape))
                CancelExit();
            else if (previewingOutcome && Input.GetKeyDown(KeyCode.Escape))
                CloseOutcomePreview();
            ReadPointer();
            AdvanceFrame(Time.unscaledDeltaTime);
            hud.SetSettingsAvailable(CanOpenSettings);
        }

        public void LoadLevel(int index)
        {
            debugDocument = null;
#if UNITY_EDITOR
            var next = LevelLabPlaySession.LoadOverride(gameObject.scene.path);
            labPlay = next == null ? null : new LevelLabPlaySession(next.Def.Trains.Count);
            if (labPlay != null)
                appSession = false;
            next ??= database.Load(index);
#else
            var next = database.Load(index);
#endif
            LoadDocument(next, index);
        }

        private void LoadDocument(LevelDocument next, int index)
        {
            document = next;
            levelIndex = index;
            accumulated = 0;
            feedbackRemaining = 0;
            resultRemaining = 0;
            idleSeconds = 0;
            pendingReviveSlots = MinReviveSlots;
            autoplay = null;
            attemptInteracted = false;
            reviveUsed = false;
            awaitingRevive = false;
            finalLossRecorded = false;
            previewingOutcome = false;
            pendingExit = null;
            IsPaused = false;
            TutorialHold = false;
            HoldResult = false;
            allowedTutorialBooster = null;
            SetTapPolicy(TutorialTaps.Any, -1, -1);
            var layout = pairedTunnels ? ReferenceLayout.ComputePaired(document.Def) : null;
            if (appSession)
            {
                var levelNum = index + 1;
                AppFlow.EnsureBoostersUnlocked(database, levelNum);
                craneUnlocked = AppFlow.IsBoosterUnlocked(BoosterType.Crane, levelNum);
                bellUnlocked = AppFlow.IsBoosterUnlocked(BoosterType.StationBell, levelNum);
                treatUnlocked = AppFlow.IsBoosterUnlocked(BoosterType.Treat, levelNum);
                var economy = AppFlow.Economy;
                CurrentSimulation = new Simulation(document.Def, layout,
                    craneBoosters: craneUnlocked ? economy.Crane : 0,
                    stationBellBoosters: bellUnlocked ? economy.StationBell : 0,
                    treatBoosters: treatUnlocked ? economy.Treat : 0,
                    freeCrane: craneUnlocked && economy.FirstCraneFree,
                    freeStationBell: bellUnlocked && economy.FirstStationBellFree,
                    freeTreat: treatUnlocked && economy.FirstTreatFree);
            }
            else
            {
                craneUnlocked = true;
                bellUnlocked = true;
                treatUnlocked = true;
                CurrentSimulation = new Simulation(document.Def, layout);
            }
            board.Build(CurrentSimulation);
            boardCamera.FrameBottom(board.FrameAnchor);
            hud.ResetForLevel(index + 1, LevelCount, document.Name);
            hud.SetBoostersVisible(true);
            hud.SetHomeAvailable(appSession && FlowRules.AllowsExitButtons(index));
            displayedCrane = -1;
            RefreshHud();
            hud.SetSettingsAvailable(CanOpenSettings);
            LevelLoaded?.Invoke(CurrentSimulation);
        }

        public void SetTapPolicy(TutorialTaps taps, int allowedTrainId, int allowedStationIndex = -1)
        {
            tapPolicy = taps;
            this.allowedTrainId = allowedTrainId;
            this.allowedStationIndex = allowedStationIndex;
        }

        public void SetAllowedTutorialBooster(BoosterType? booster) => allowedTutorialBooster = booster;

        public void SetPaused(bool paused)
        {
            if (this == null)
                return;

            IsPaused = paused;
            if (hud != null)
                hud.SetSettingsAvailable(CanOpenSettings);
        }

        private void OpenSettings()
        {
            if (!CanOpenSettings)
                return;

            SetPaused(true);
            var opened = false;
            try
            {
                var allowExit = FlowRules.AllowsExitButtons(levelIndex);
                opened = hud.OpenSettings(
                    onRestart: allowExit ? RestartWithTransition : null,
                    onHome: allowExit && appSession ? GoHome : null,
                    onClosed: () => SetPaused(false));
            }
            finally
            {
                if (!opened)
                    SetPaused(false);
            }
        }

        public void Restart()
        {
            if (debugDocument != null)
                LoadDocument(debugDocument, levelIndex);
            else
                LoadLevel(levelIndex);
        }

        private void RestartWithTransition()
        {
            if (appSession)
                RequestExit(() => OpenAttempt(levelIndex), restarting: true);
            else
                Restart();
        }

        private void GoHome()
        {
            if (!appSession || AppFlow.IsTransitioning)
                return;
            if (pendingExit != null)
                CancelExit();
            else
                RequestExit(() => AppFlow.GoHome(), restarting: false);
        }

        private void RequestExit(Action action, bool restarting)
        {
            if (AppFlow.IsTransitioning || pendingExit != null)
                return;
            if (attemptInteracted && !CurrentSimulation.Ended)
            {
                pendingExit = action;
                hud.ShowExitConfirmation(restarting);
            }
            else
                action();
        }

        private void CancelExit()
        {
            pendingExit = null;
            hud.HideResult();
        }

        private void OpenAttempt(int index)
        {
            if (AppFlow.Economy.Hearts > 0)
                AppFlow.ReplaceLevel(() => LoadLevel(index));
            else if (AppFlow.GoHome())
                AppFlow.RefillRequested = true;
        }

        private void AcceptResult()
        {
            if (!hud.ResultVisible || awaitingRevive || AppFlow.IsTransitioning)
                return;
            if (previewingOutcome)
            {
                CloseOutcomePreview();
                return;
            }

            if (pendingExit != null)
            {
                var exit = pendingExit;
                if (!AppFlow.LoseHeart())
                    return;
                CancelExit();
                exit();
                return;
            }

            if (appSession && CurrentSimulation.Won && levelIndex + 1 == LevelCount)
            {
                GoHome();
                return;
            }

            if (!CurrentSimulation.Won && debugDocument != null)
            {
                Restart();
                return;
            }

            var next = CurrentSimulation.Won ? (levelIndex + 1) % LevelCount : levelIndex;
            if (appSession)
                OpenAttempt(next);
            else
                LoadLevel(next);
        }

        private void ReviveAttempt()
        {
            if (previewingOutcome)
            {
                CloseOutcomePreview();
                return;
            }
            if (!awaitingRevive || AppFlow.IsTransitioning || !CurrentSimulation.TryReviveWithSlots(pendingReviveSlots))
                return;

            // The rewarded action is simulated locally, as with the current lives offer.
            reviveUsed = true;
            awaitingRevive = false;
            accumulated = 0;
            idleSeconds = 0;
            hud.HideResult();
            DrainEvents();
            RefreshHud();
        }

        private void GiveUp()
        {
            if (previewingOutcome)
            {
                hud.ShowResult(false, false);
                return;
            }
            if (!awaitingRevive || AppFlow.IsTransitioning)
                return;

            awaitingRevive = false;
            RecordFinalLoss();
            ShowOutcome();
        }

        private void RecordFinalLoss()
        {
            if (finalLossRecorded)
                return;

            finalLossRecorded = true;
            if (appSession && autoplay == null)
                AppFlow.LoseHeart();
        }

        private void ShowOutcome() => hud.ShowResult(CurrentSimulation.Won, levelIndex + 1 == LevelCount,
            appSession && AppFlow.Economy.Hearts == 0);

        private void CloseOutcomePreview()
        {
            previewingOutcome = false;
            hud.HideResult();
        }

        private void ReadPointer()
        {
            if (Frozen || AppFlow.IsTransitioning || autoplay != null || CurrentSimulation.Ended)
                return;

            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began && !eventSystem.IsPointerOverGameObject(touch.fingerId))
                    TapScreenPoint(touch.position);

                return;
            }

            if (Input.GetMouseButtonDown(0) && !eventSystem.IsPointerOverGameObject())
                TapScreenPoint(Input.mousePosition);
        }

        public TapResult TapScreenPoint(Vector2 position)
        {
            var sim = CurrentSimulation;
            if (sim == null || Frozen || AppFlow.IsTransitioning || autoplay != null || sim.Ended)
                return TapResult.Ignored;

            if (sim.TreatArmed)
            {
                idleSeconds = 0;
                var stationAllowed = tapPolicy == TutorialTaps.Any || tapPolicy == TutorialTaps.OnlyStation;
                if (stationAllowed && board.TryStation(position, boardCamera, out var stationIndex))
                {
                    if (tapPolicy == TutorialTaps.OnlyStation && stationIndex != allowedStationIndex)
                        return TapResult.Ignored;

                    if (sim.CanUseTreat && sim.CanTreatStation(stationIndex))
                    {
                        StartTreatDrop(stationIndex);
                    }
                    else if (sim.IsTreatBlockedByLocks(stationIndex))
                    {
                        ShowFeedback(LockedTreatMessage);
                    }
                }
                else if (tapPolicy == TutorialTaps.Any)
                {
                    sim.ArmTreat();
                    BoosterArmedChanged?.Invoke(BoosterType.Treat, sim.TreatArmed);
                    DrainEvents();
                    RefreshHud();
                }

                return TapResult.Ignored;
            }

            if (!boardCamera.TryBoardPoint(position, out var point) || !board.TryCell(point, out var cell))
                return TapResult.Ignored;

            if (tapPolicy == TutorialTaps.None)
                return TapResult.Ignored;

            foreach (var train in sim.Trains)
            {
                if (train.State == TrainState.Idle && train.Def.Cells.Contains(cell))
                {
                    if (tapPolicy == TutorialTaps.OnlyTrain && train.Id != allowedTrainId)
                        return TapResult.Ignored;

                    idleSeconds = 0;
                    attemptInteracted = true;
                    var result = sim.Tap(train.Id);
#if UNITY_EDITOR
                    labPlay?.YardTap(train.Id, result);
#endif
                    DrainEvents();
                    RefreshHud();
                    return result;
                }
            }

            return TapResult.Ignored;
        }

        private void ArmCrane()
        {
            if (Frozen || AppFlow.IsTransitioning || autoplay != null || CurrentSimulation.Ended)
                return;
            if (allowedTutorialBooster.HasValue && allowedTutorialBooster.Value != BoosterType.Crane)
                return;
            if (!craneUnlocked)
            {
                ShowFeedback($"{BoosterRules.DisplayName(BoosterType.Crane)} unlocks at Level {AppFlow.BoosterUnlockLevel(BoosterType.Crane)}!");
                return;
            }
            if (!CurrentSimulation.CanUseCrane && !CurrentSimulation.CraneArmed)
            {
                if (appSession) OpenBoosterPurchase(BoosterType.Crane);
                return;
            }

            idleSeconds = 0;
            var wasCraneArmed = CurrentSimulation.CraneArmed;
            var wasTreatArmed = CurrentSimulation.TreatArmed;
            CurrentSimulation.ArmCrane();
            DrainEvents();
            RefreshHud();
            if (wasTreatArmed != CurrentSimulation.TreatArmed)
                BoosterArmedChanged?.Invoke(BoosterType.Treat, CurrentSimulation.TreatArmed);
            if (wasCraneArmed != CurrentSimulation.CraneArmed)
                BoosterArmedChanged?.Invoke(BoosterType.Crane, CurrentSimulation.CraneArmed);
        }

        private void UseStationBell()
        {
            if (Frozen || AppFlow.IsTransitioning || autoplay != null || CurrentSimulation.Ended)
                return;
            if (allowedTutorialBooster.HasValue && allowedTutorialBooster.Value != BoosterType.StationBell)
                return;
            if (!bellUnlocked)
            {
                ShowFeedback($"{BoosterRules.DisplayName(BoosterType.StationBell)} unlocks at Level {AppFlow.BoosterUnlockLevel(BoosterType.StationBell)}!");
                return;
            }
            if (!CurrentSimulation.CanUseStationBell)
            {
                if (appSession) OpenBoosterPurchase(BoosterType.StationBell);
                return;
            }

            idleSeconds = 0;
            if (!CurrentSimulation.HasCommittedTrainsOnLoop())
            {
                ShowFeedback("Send a train to the loop first!");
            }
            else if (CurrentSimulation.UseStationBell())
            {
                ShowFeedback("Stations switched!");
                attemptInteracted = true;
                if (appSession)
                    AppFlow.SpendBooster(BoosterType.StationBell);
            }
            else
            {
                ShowFeedback(CurrentSimulation.QueuedRequests > 0
                    ? "Loop trains already have matching stations!"
                    : "No stations left in the timetable!");
            }

            DrainEvents();
            RefreshHud();
        }

        private void ArmTreat()
        {
            if (Frozen || AppFlow.IsTransitioning || autoplay != null || CurrentSimulation.Ended)
                return;
            if (allowedTutorialBooster.HasValue && allowedTutorialBooster.Value != BoosterType.Treat)
                return;
            if (!treatUnlocked)
            {
                ShowFeedback($"{BoosterRules.DisplayName(BoosterType.Treat)} unlocks at Level {AppFlow.BoosterUnlockLevel(BoosterType.Treat)}!");
                return;
            }
            if (!CurrentSimulation.CanUseTreat && !CurrentSimulation.TreatArmed)
            {
                if (appSession) OpenBoosterPurchase(BoosterType.Treat);
                return;
            }

            idleSeconds = 0;
            var autoStation = CurrentSimulation.AutoTreatStationIndex();
            if (autoStation >= 0 && CurrentSimulation.CanTreatStation(autoStation))
            {
                // With one open station Treat fires without arming, so the fish drops there first.
                if (CurrentSimulation.CraneArmed)
                {
                    CurrentSimulation.ArmCrane();
                    DrainEvents();
                    RefreshHud();
                    BoosterArmedChanged?.Invoke(BoosterType.Crane, CurrentSimulation.CraneArmed);
                }

                StartTreatDrop(autoStation);
                return;
            }

            var wasCraneArmed = CurrentSimulation.CraneArmed;
            var wasTreatArmed = CurrentSimulation.TreatArmed;
            // With one open station Treat fires at once, so a refusal for locked cats shows up here.
            var refusedByLocks = !CurrentSimulation.ArmTreat() && AnyStationBlockedByLocks(CurrentSimulation);
            DrainEvents();
            RefreshHud();
            if (refusedByLocks)
                ShowFeedback(LockedTreatMessage);
            if (wasCraneArmed != CurrentSimulation.CraneArmed)
                BoosterArmedChanged?.Invoke(BoosterType.Crane, CurrentSimulation.CraneArmed);
            if (wasTreatArmed != CurrentSimulation.TreatArmed)
                BoosterArmedChanged?.Invoke(BoosterType.Treat, CurrentSimulation.TreatArmed);
        }

        // The Treat itself is applied when the fish lands; until then nothing is spent and the board holds still.
        private void StartTreatDrop(int stationIndex)
        {
            idleSeconds = 0;
            board.StartTreatDrop(stationIndex);
            if (board.IsTreatDropping)
                TreatDropStarted?.Invoke(stationIndex);
        }

        private static bool AnyStationBlockedByLocks(Simulation sim)
        {
            for (var i = 0; i < sim.Stations.Count; i++)
            {
                if (sim.IsTreatBlockedByLocks(i))
                    return true;
            }

            return false;
        }

        private void OpenCoinShop()
        {
            if (!appSession || !CanOpenSettings)
                return;

            OpenShopOverlay(scrollToCoins: false, managePause: true);
        }

        private void OpenShopOverlay(bool scrollToCoins, bool managePause)
        {
            var before = AppFlow.Economy;
            if (managePause)
                SetPaused(true);
            var opened = false;
            try
            {
                opened = hud.OpenShop(AppFlow.UnlockedLevelNumber(database), scrollToCoins, onClosed: () =>
                {
                    SyncAddedBoosters(before);
                    if (managePause && !hud.HasOpenPopup)
                        SetPaused(false);
                });
            }
            finally
            {
                if (managePause && !opened)
                    SetPaused(false);
            }
        }

        private void SyncAddedBoosters(EconomySnapshot before)
        {
            if (CurrentSimulation == null)
                return;

            var after = AppFlow.Economy;
            var addCrane = Math.Max(0, after.Crane - before.Crane);
            var addBell = Math.Max(0, after.StationBell - before.StationBell);
            var addTreat = Math.Max(0, after.Treat - before.Treat);
            if (addCrane == 0 && addBell == 0 && addTreat == 0)
                return;

            CurrentSimulation.AddBoosters(addCrane, addBell, addTreat);
            RefreshHud();
        }

        private void OpenBoosterPurchase(BoosterType booster)
        {
            if (!appSession || hud.HasOpenPopup)
                return;

            var price = AppFlow.BoosterSinglePrice(booster);
            var productName = BoosterRules.DisplayName(booster);
            SetPaused(true);
            var opened = false;
            try
            {
                opened = hud.OpenBoosterPurchase(booster, price,
                    onBuyWithCoins: () => GrantPurchasedBooster(booster, productName, AppFlow.TryBuySingleBooster),
                    onFreeAd: () => GrantPurchasedBooster(booster, productName, AppFlow.GrantFreeBooster),
                    onNotEnoughCoins: () => OpenShopOverlay(scrollToCoins: true, managePause: false),
                    onClosed: () =>
                    {
                        if (!hud.HasOpenPopup)
                            SetPaused(false);
                    });
            }
            finally
            {
                if (!opened)
                    SetPaused(false);
            }
        }

        private void GrantPurchasedBooster(BoosterType booster, string productName, Func<BoosterType, bool> commit)
        {
            if (!commit(booster) || CurrentSimulation == null)
                return;

            CurrentSimulation.AddBoosters(
                booster == BoosterType.Crane ? 1 : 0,
                booster == BoosterType.StationBell ? 1 : 0,
                booster == BoosterType.Treat ? 1 : 0);
            RefreshHud();
            ShowFeedback($"{productName} +1!");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [ContextMenu("Autoplay Stored Solution")]
        public void StartAutoplay()
        {
            if (!Application.isPlaying || CurrentSimulation == null || AppFlow.IsTransitioning)
                return;

#if UNITY_EDITOR
            if (labPlay != null)
                return;
#endif

            Restart();
            autoplay = new ReplayBot(document.SolutionTaps, TapPolicy.Settled);
        }

        public string LevelIdAt(int index) => database.LevelIdAt(index);

        public string CurrentLevelId => document != null ? document.Id : null;

        public bool IsAutoplaying => autoplay != null;

        /// <summary>Debug jump: plays this level outside the app session, so no heart, booster or progress changes. Returns a refusal text, or null.</summary>
        public string DebugLoad(int index)
        {
            var refusal = DebugRefusal();
            if (refusal != null)
                return refusal;

            appSession = false;
            LoadLevel(Mathf.Clamp(index, 0, LevelCount - 1));
            return null;
        }

        /// <summary>Debug jump: loads a standalone serialized level asset outside the app session with ready checks. Returns a refusal text, or null.</summary>
        public string DebugLoadAsset(TextAsset file)
        {
            var refusal = DebugRefusal();
            if (refusal != null)
                return refusal;
            if (file == null)
                return "Missing trial level asset.";

            LevelDocument loaded;
            try
            {
                loaded = LevelDatabase.LoadAsset(file);
            }
            catch (Exception ex)
            {
                return ex.Message;
            }

            appSession = false;
            debugDocument = loaded;
            LoadDocument(loaded, levelIndex);
            return null;
        }

        /// <summary>Debug restart: reloads the active trial asset if one is open, or reloads the current playlist index.</summary>
        public string DebugRestart()
        {
            var refusal = DebugRefusal();
            if (refusal != null)
                return refusal;

            appSession = false;
            Restart();
            return null;
        }

        /// <summary>Debug: leaves a debug level and loads the level the save is on (the first level without a session).</summary>
        public string DebugLoadProgress()
        {
            var refusal = DebugRefusal();
            if (refusal != null)
                return refusal;

            appSession = AppFlow.IsSessionActive;
            LoadLevel(appSession ? AppFlow.StartingLevelIndex(database) : 0);
            return null;
        }

        /// <summary>Shows an outcome while preserving the current attempt and save.</summary>
        public string DebugPreviewOutcome(MochiAction pose)
        {
            var refusal = DebugRefusal();
            if (refusal != null)
                return refusal;
            if (!hud.HasRevivePanel)
                return "This scene has no Mochi outcome panel.";
            if (TutorialHold || HoldResult)
                return "Finish the tutorial or jump to a debug level before previewing an outcome.";
            if (CurrentSimulation.Ended || pendingExit != null || IsPaused)
                return "Close the current popup or start a new attempt before previewing an outcome.";

            switch (pose)
            {
                case MochiAction.WinPaperPopper:
                    hud.ShowResult(true, levelIndex + 1 == LevelCount);
                    break;
                case MochiAction.LoseSitAndCry:
                    hud.ShowResult(false, false);
                    break;
                case MochiAction.ReviveCoverMouth:
                    hud.ShowRevive(CurrentSimulation.RecommendedReviveSlots(MinReviveSlots));
                    break;
                default:
                    return "Choose Win, Lose or Revive.";
            }

            previewingOutcome = true;
            return null;
        }

        private string DebugRefusal()
        {
            if (!Application.isPlaying || CurrentSimulation == null)
                return "Not in a running game.";
            if (AppFlow.IsTransitioning)
                return "A scene transition is running; try again in a moment.";
#if UNITY_EDITOR
            if (labPlay != null)
                return "A Level Lab play session is running; it always reloads its own level.";
#endif
            return null;
        }
#endif

        public void AdvanceFrame(double seconds)
        {
            if (CurrentSimulation == null || pendingExit != null || IsPaused || TutorialHold || previewingOutcome || AppFlow.IsTransitioning)
                return;

            if (IsCraneAnimating)
            {
                board.TickCraneCarry(seconds, CurrentSimulation);
                board.Draw(CurrentSimulation, 1f);
                RefreshHud();
                return;
            }

            if (IsTreatDropping)
            {
                var station = board.TreatDropStation;
                if (board.TickTreatDrop(seconds, CurrentSimulation))
                {
                    if (CurrentSimulation.UseTreat(station))
                        DrainEvents();
                    else
                        board.CancelTreatDrop();
                }

                board.Draw(CurrentSimulation, Mathf.Clamp01((float)(accumulated / Simulation.Dt)));
                RefreshHud();
                return;
            }

            // After release the fish waits for the cats and fades, including on the frames after a win.
            board.TickTreatDrop(seconds, CurrentSimulation);

            if (feedbackRemaining > 0)
            {
                feedbackRemaining -= seconds;
                if (feedbackRemaining <= 0)
                    hud.SetFeedback(string.Empty);
            }

            var sim = CurrentSimulation;
            if (sim.Ended)
            {
                resultRemaining -= seconds;
                if (!HoldResult && resultRemaining <= 0 && !hud.ResultVisible)
                {
                    if (awaitingRevive)
                        hud.ShowRevive(pendingReviveSlots);
                    else
                        ShowOutcome();
                }

                return;
            }

            accumulated += Math.Min(seconds, TicksPerFrame * Simulation.Dt);
            for (var i = 0; i < TicksPerFrame && accumulated >= Simulation.Dt && !sim.Ended && !TutorialHold; i++)
            {
                accumulated -= Simulation.Dt;
                if (autoplay != null)
                {
                    var id = autoplay.TryTap(sim);
                    if (id >= 0)
                        AutoplayTapped?.Invoke(sim.Ticks, id);
                    else if (autoplay.Refused)
                    {
                        autoplay = null;
                        ShowFeedback("Stored solution was refused.");
                    }
                }

                board.CaptureTick(sim);
                sim.Tick();
                board.CaptureHops(sim);
                DrainEvents();
                TickCompleted?.Invoke(sim);
            }

            UpdateIdleHint(sim, seconds);
            var alpha = sim.Ended || TutorialHold ? 1f : Mathf.Clamp01((float)(accumulated / Simulation.Dt));
            board.Draw(sim, alpha);
            RefreshHud();
        }

        private void UpdateIdleHint(Simulation sim, double seconds)
        {
            if (sim.Ended || TutorialHold || tapPolicy != TutorialTaps.Any || autoplay != null || idleHintSeconds <= 0f)
            {
                idleSeconds = 0;
                return;
            }

            if (sim.Flyers.Count > 0 || sim.CraneArmed || sim.TreatArmed || sim.HintTrainId >= 0 || AnyTrainMoving(sim))
            {
                idleSeconds = 0;
                return;
            }

            idleSeconds += seconds;
            if (idleSeconds >= idleHintSeconds)
            {
                idleSeconds = 0;
                sim.RequestHint();
                DrainEvents();
            }
        }

        private static bool AnyTrainMoving(Simulation sim)
        {
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                var state = sim.Trains[i].State;
                if (state == TrainState.Exit || state == TrainState.Emerge || state == TrainState.Depot)
                    return true;
            }

            return false;
        }

        private void DrainEvents()
        {
            while (CurrentSimulation.TryDequeueEvent(out var cue))
            {
                switch (cue.Kind)
                {
                    case SimEventKind.Toot:
                        ShowFeedback("Toot! Another train is in the way.");
                        break;
                    case SimEventKind.CraneLifted:
                        attemptInteracted = true;
                        if (autoplay == null)
                            board.StartCraneCarry(cue.Subject, CurrentSimulation);
                        if (appSession && autoplay == null)
                            AppFlow.SpendBooster(BoosterType.Crane);
                        break;
                    case SimEventKind.TreatUsed:
                        attemptInteracted = true;
                        ShowFeedback("Treat served!");
                        if (appSession && autoplay == null)
                            AppFlow.SpendBooster(BoosterType.Treat);
                        break;
                    case SimEventKind.Won:
                        resultRemaining = winPanelDelay;
                        if (appSession && autoplay == null)
                            AppFlow.RecordWin(database, levelIndex, CurrentSimulation.Toots);
                        break;
                    case SimEventKind.OutOfMoves:
                        awaitingRevive = hud.HasRevivePanel && !reviveUsed && autoplay == null;
                        if (awaitingRevive)
                        {
                            pendingReviveSlots = CurrentSimulation.RecommendedReviveSlots(MinReviveSlots);
                            var graceSeconds = CurrentSimulation.Tuning.StuckGraceTicks * Simulation.Dt;
                            resultRemaining = Math.Max(0d, reviveAfterStuckSeconds - graceSeconds);
                        }
                        else
                        {
                            resultRemaining = failPanelDelay;
                            RecordFinalLoss();
                        }
                        break;
                }
#if UNITY_EDITOR
                labPlay?.Observe(cue);
#endif
                EventDispatched?.Invoke(cue);
            }
        }

        private void RefreshHud()
        {
            var sim = CurrentSimulation;
            if (sim.CraneBoosters != displayedCrane ||
                sim.StationBellBoosters != displayedBell ||
                sim.TreatBoosters != displayedTreat ||
                sim.FreeCraneAvailable != displayedCraneFree ||
                sim.FreeStationBellAvailable != displayedBellFree ||
                sim.FreeTreatAvailable != displayedTreatFree ||
                sim.CraneArmed != displayedCraneArmed ||
                sim.TreatArmed != displayedTreatArmed ||
                craneUnlocked != displayedCraneUnlocked ||
                bellUnlocked != displayedBellUnlocked ||
                treatUnlocked != displayedTreatUnlocked ||
                appSession != displayedCanBuy)
            {
                hud.SetBoosters(
                    new GameHud.BoosterSlotView(craneUnlocked, AppFlow.BoosterUnlockLevel(BoosterType.Crane),
                        sim.CraneBoosters, sim.FreeCraneAvailable, sim.CraneArmed, appSession),
                    new GameHud.BoosterSlotView(bellUnlocked, AppFlow.BoosterUnlockLevel(BoosterType.StationBell),
                        sim.StationBellBoosters, sim.FreeStationBellAvailable, false, appSession),
                    new GameHud.BoosterSlotView(treatUnlocked, AppFlow.BoosterUnlockLevel(BoosterType.Treat),
                        sim.TreatBoosters, sim.FreeTreatAvailable, sim.TreatArmed, appSession));
                displayedCrane = sim.CraneBoosters;
                displayedBell = sim.StationBellBoosters;
                displayedTreat = sim.TreatBoosters;
                displayedCraneFree = sim.FreeCraneAvailable;
                displayedBellFree = sim.FreeStationBellAvailable;
                displayedTreatFree = sim.FreeTreatAvailable;
                displayedCraneArmed = sim.CraneArmed;
                displayedTreatArmed = sim.TreatArmed;
                displayedCraneUnlocked = craneUnlocked;
                displayedBellUnlocked = bellUnlocked;
                displayedTreatUnlocked = treatUnlocked;
                displayedCanBuy = appSession;
            }
        }

        private void ShowFeedback(string message)
        {
            feedbackRemaining = feedbackSeconds;
            hud.SetFeedback(message);
        }
    }
}

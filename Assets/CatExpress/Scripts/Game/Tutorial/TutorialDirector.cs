using System;
using System.Collections.Generic;
using CatExpress.Core.Flow;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Connects the first-level tutorial to the current attempt, board and overlay.</summary>
    [DisallowMultipleComponent]
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField, Tooltip("Game controller for level loads, train events and input gating.")]
        private GameController game;
        [SerializeField, Tooltip("Board containing the current trains and loop sign.")]
        private BoardView board;
        [SerializeField, Tooltip("Camera used to project tutorial targets to the overlay.")]
        private BoardCamera boardCamera;
        [SerializeField, Tooltip("HUD whose boosters are hidden during the tutorial.")]
        private GameHud hud;
        [SerializeField, Tooltip("Optional 3D stage for Mochi's fallback. Empty while the avatar uses the 2D poses.")]
        private MochiStage stage;
        [SerializeField, Tooltip("Tutorial canvas that stays inactive until the tutorial begins.")]
        private GameObject overlay;
        [SerializeField, Tooltip("Full-screen dim and spotlight view.")]
        private TutorialDimView dim;
        [SerializeField, Tooltip("Hand that points at the active train.")]
        private PointerHandView hand;
        [SerializeField, Tooltip("Mochi dialogue bubble and tap handler.")]
        private MochiBubbleView bubble;
        [SerializeField, Tooltip("Tutorial dialogue, timing and placement.")]
        private TutorialSettings settings;

        private readonly Rect[] hole = new Rect[1];
        private readonly List<Rect> boosterHoles = new List<Rect>(2);
        private TutorialFlow flow;
        private BoosterTutorialFlow boosterFlow;
        private bool waitingForStationBellTutorial;
        private TutorialStep presentedStep;
        private BoosterTutorialStep presentedBoosterStep;
        private int stepFrame;
        private bool configured;
        private bool started;
        private bool finishing;
        private bool handShown;
        // The tick the Treat's cats land, while the celebration waits for them; -1 otherwise.
        private int treatCatsLandTick = -1;

        public TutorialStep Step => presentedStep;
        public BoosterTutorialStep BoosterStep => presentedBoosterStep;

        private void Awake()
        {
            Require(game, nameof(game));
            Require(board, nameof(board));
            Require(boardCamera, nameof(boardCamera));
            Require(hud, nameof(hud));
            Require(overlay, nameof(overlay));
            Require(dim, nameof(dim));
            Require(hand, nameof(hand));
            Require(bubble, nameof(bubble));
            Require(settings, nameof(settings));
            configured = true;
        }

        private void OnEnable()
        {
            if (!configured)
                return;

            game.LevelLoaded += OnLevelLoaded;
            game.EventDispatched += OnGameEvent;
            game.BoosterArmedChanged += OnBoosterArmedChanged;
            game.TreatDropStarted += OnTreatDropStarted;
            bubble.Tapped += OnTapped;
            dim.Tapped += OnTapped;

            if (started && game.CurrentSimulation != null)
                OnLevelLoaded(game.CurrentSimulation);
        }

        private void Start()
        {
            if (!configured)
                return;

            bubble.Bind(stage);
            started = true;
            if (game.CurrentSimulation != null)
                OnLevelLoaded(game.CurrentSimulation);
        }

        private void OnDisable()
        {
            if (game != null)
            {
                game.LevelLoaded -= OnLevelLoaded;
                game.EventDispatched -= OnGameEvent;
                game.BoosterArmedChanged -= OnBoosterArmedChanged;
                game.TreatDropStarted -= OnTreatDropStarted;
            }

            if (bubble != null) bubble.Tapped -= OnTapped;
            if (dim != null) dim.Tapped -= OnTapped;
            ResetTutorial();
        }

        private void OnDestroy() => ResetTutorial();

        private void OnLevelLoaded(Simulation sim)
        {
            ResetTutorial();
            if (!started || !game.IsTutorialEligibleAttempt)
                return;

            if (AppFlow.TutorialPending(game.LevelIndex))
            {
                if (sim.Trains.Count < 2)
                    return;

                flow = new TutorialFlow(sim.Trains[0].Id, sim.Trains[sim.Trains.Count - 1].Id,
                    settings.HintDelaySeconds, settings.GoodJobSeconds);
                // Protect the frame between the cover clearing and the director entering its first step.
                game.SetTapPolicy(TutorialTaps.None, -1);
                return;
            }

            var levelNumber = game.LevelIndex + 1;
            if (!AppFlow.BoosterTutorialPending(levelNumber, out var booster))
                return;

            var trainId = -1;
            var stationIndex = -1;
            var canStart = false;
            switch (booster)
            {
                case BoosterType.Crane:
                    trainId = BoosterTutorialTargets.FindCraneTargetTrainId(sim);
                    canStart = sim.CanUseCrane && trainId >= 0;
                    break;
                case BoosterType.StationBell:
                    if (sim.CanUseStationBell && sim.QueuedRequests > 0)
                    {
                        if (BoosterTutorialTargets.CanRunStationBell(sim))
                            canStart = true;
                        else
                        {
                            waitingForStationBellTutorial = true;
                            return;
                        }
                    }
                    break;
                case BoosterType.Treat:
                    stationIndex = BoosterTutorialTargets.FindTreatTargetStationIndex(sim);
                    canStart = sim.CanUseTreat && stationIndex >= 0;
                    break;
            }

            if (!canStart)
            {
                AppFlow.CompleteBoosterTutorial(booster);
                return;
            }

            boosterFlow = new BoosterTutorialFlow(booster, trainId, stationIndex,
                settings.HintDelaySeconds, settings.GoodJobSeconds);
            game.SetTapPolicy(TutorialTaps.None, -1, -1);
        }

        private void Update()
        {
            if (flow != null)
            {
                if (!game.IsTutorialEligibleAttempt)
                {
                    ResetTutorial();
                    return;
                }

                if (flow.Step == TutorialStep.Inactive)
                {
                    if (AppFlow.IsTransitioning)
                        return;

                    flow.Begin();
                }
                else if (!game.IsPaused && stepFrame != Time.frameCount)
                    flow.Tick(Time.unscaledDeltaTime);

                ApplyStep();
                if (flow.Step == TutorialStep.LoopLimit)
                    bubble.SetHint(flow.HintVisible);
                return;
            }

            if (flow == null && boosterFlow == null && waitingForStationBellTutorial)
            {
                if (!game.IsTutorialEligibleAttempt)
                {
                    waitingForStationBellTutorial = false;
                    return;
                }

                var sim = game.CurrentSimulation;
                if (sim != null && !sim.Ended && sim.CanUseStationBell && BoosterTutorialTargets.CanRunStationBell(sim))
                {
                    waitingForStationBellTutorial = false;
                    boosterFlow = new BoosterTutorialFlow(BoosterType.StationBell, -1, -1,
                        settings.HintDelaySeconds, settings.GoodJobSeconds);
                    game.SetTapPolicy(TutorialTaps.None, -1, -1);
                    if (!AppFlow.IsTransitioning)
                    {
                        boosterFlow.Begin();
                        ApplyBoosterStep();
                    }
                }
                return;
            }

            if (boosterFlow == null)
                return;
            if (!game.IsTutorialEligibleAttempt)
            {
                ResetTutorial();
                return;
            }

            if (boosterFlow.Step == BoosterTutorialStep.Inactive)
            {
                if (AppFlow.IsTransitioning)
                    return;

                boosterFlow.Begin();
            }
            else if (!game.IsPaused && stepFrame != Time.frameCount)
                boosterFlow.Tick(Time.unscaledDeltaTime);

            if (treatCatsLandTick >= 0)
            {
                var sim = game.CurrentSimulation;
                if (!sim.Ended && sim.Ticks < treatCatsLandTick)
                    return;

                treatCatsLandTick = -1;
                boosterFlow.BoosterUsed(BoosterType.Treat);
            }

            ApplyBoosterStep();
            if (boosterFlow != null && boosterFlow.Step == BoosterTutorialStep.Intro)
                bubble.SetHint(boosterFlow.HintVisible);
        }

        private void LateUpdate()
        {
            if (flow != null)
            {
                if (!flow.IsActive || !TryTarget(out var target))
                    return;

                if (flow.DimTarget != TutorialFlow.DimKind.None)
                {
                    hole[0] = target;
                    var visualDim = flow.DimTarget != TutorialFlow.DimKind.Train;
                    if (dim.IsShowing)
                        dim.SetHoles(hole);
                    else
                        dim.Show(hole, visualDim);
                }

                if (flow.HandVisible)
                {
                    TryTrainHandPoint(flow.TargetTrainId, target, out var handPoint);
                    PointHand(handPoint);
                }
                return;
            }

            if (boosterFlow == null || !boosterFlow.IsActive || game.IsTreatDropping || treatCatsLandTick >= 0 ||
                !TryBoosterHoles(out var bTarget))
                return;

            if (boosterFlow.SpotlightBooster || boosterFlow.SpotlightTrain || boosterFlow.SpotlightStation)
            {
                var visualDim = !boosterFlow.SpotlightTrain && !boosterFlow.SpotlightStation;
                var tightCircle = boosterFlow.SpotlightBooster;
                if (dim.IsShowing)
                    dim.SetHoles(boosterHoles);
                else
                    dim.Show(boosterHoles, visualDim, tightCircle);
            }

            if (boosterFlow.HandVisible)
            {
                if (boosterFlow.SpotlightTrain)
                {
                    TryTrainHandPoint(boosterFlow.TargetTrainId, bTarget, out var handPoint);
                    PointHand(handPoint);
                }
                else
                {
                    PointHand(bTarget.center);
                }
            }
        }

        private void OnGameEvent(SimEvent cue)
        {
            if (flow != null)
            {
                switch (cue.Kind)
                {
                    case SimEventKind.TrainDeparted:
                        if (flow.Step == TutorialStep.TapLastTrain && cue.Subject == flow.TargetTrainId)
                        {
                            board.ClearTutorialHighlight();
                            HideHand();
                            bubble.Hide();
                        }
                        flow.TrainDeparted(cue.Subject);
                        break;
                    case SimEventKind.TrainOnLoop: flow.TrainOnLoop(cue.Subject); break;
                    default: return;
                }

                ApplyStep();
                return;
            }

            if (boosterFlow == null)
                return;

            switch (cue.Kind)
            {
                case SimEventKind.CraneLifted:
                    boosterFlow.BoosterUsed(BoosterType.Crane);
                    break;
                case SimEventKind.StationBellUsed:
                    boosterFlow.BoosterUsed(BoosterType.StationBell);
                    break;
                case SimEventKind.TreatUsed:
                    WaitForTreatCats(cue.Tick);
                    return;
                default:
                    return;
            }

            ApplyBoosterStep();
        }

        private void OnBoosterArmedChanged(BoosterType booster, bool armed)
        {
            if (boosterFlow == null || treatCatsLandTick >= 0)
                return;

            boosterFlow.BoosterArmedChanged(booster, armed);
            ApplyBoosterStep();
        }

        // The hand, bubble and screen dim would cover the fish and the cats; the board keeps the station spotlit.
        private void OnTreatDropStarted(int stationIndex)
        {
            if (boosterFlow == null || !boosterFlow.IsActive || boosterFlow.Booster != BoosterType.Treat)
                return;

            HideHand();
            dim.Hide();
            bubble.Hide();
            board.SetTutorialStationHighlight(stationIndex, dimBackground: true);
        }

        private void WaitForTreatCats(int treatTick)
        {
            if (!boosterFlow.IsActive || boosterFlow.Booster != BoosterType.Treat)
                return;

            treatCatsLandTick = treatTick + game.CurrentSimulation.Tuning.HopTicks;
            game.SetTapPolicy(TutorialTaps.None, -1, -1);
            board.ClearTutorialHighlight();
            dim.Hide();
            HideHand();
            bubble.Hide();
        }

        private void OnTapped()
        {
            if (flow != null)
            {
                var wasTextHidden = flow.BubbleTextHidden;
                flow.Tap();
                if (!wasTextHidden && flow.BubbleTextHidden)
                    bubble.HideText();
                ApplyStep();
                return;
            }

            if (boosterFlow != null)
            {
                var wasTextHidden = boosterFlow.BubbleTextHidden;
                boosterFlow.Tap();
                if (!wasTextHidden && boosterFlow.BubbleTextHidden)
                    bubble.HideText();
                ApplyBoosterStep();
            }
        }

        private void ApplyStep()
        {
            if (presentedStep == flow.Step)
                return;
            if (flow.Finished)
            {
                FinishTutorial();
                return;
            }

            presentedStep = flow.Step;
            stepFrame = Time.frameCount;
            if (presentedStep == TutorialStep.TapTrain)
                overlay.SetActive(true);
            game.SetTapPolicy(flow.Taps, flow.AllowedTrainId);
            game.TutorialHold = flow.GameFrozen;
            game.HoldResult = flow.IsActive;

            switch (presentedStep)
            {
                case TutorialStep.TapTrain:
                    hud.SetBoostersVisible(false);
                    ShowTrainPrompt(settings.TapTrainText, spotlight: true);
                    break;
                case TutorialStep.Ride:
                    HideViews();
                    break;
                case TutorialStep.LoopLimit:
                    ShowLoopPrompt();
                    break;
                case TutorialStep.TapLastTrain:
                    var sim = game.CurrentSimulation;
                    var lastTrain = sim.Trains[sim.Trains.Count - 1];
                    var need = TutorialFlow.SlotsNeeded(sim.Load, sim.Cap, lastTrain.Carriages);
                    if (need > 0) sim.GrantSlots(need);
                    ShowTrainPrompt(settings.TapLastTrainText, spotlight: false);
                    break;
                case TutorialStep.GoodJob:
                    board.ClearTutorialHighlight();
                    HideHand();
                    bubble.PlaceAtScreenFraction(settings.BubbleCenterY(presentedStep));
                    bubble.ShowProud(settings.GoodJobText);
                    break;
            }
        }

        private void ShowTrainPrompt(string line, bool spotlight)
        {
            var hasTarget = TryTarget(out var target);
            dim.SetPassThrough(true);
            if (hasTarget)
            {
                board.SetTutorialHighlight(flow.TargetTrainId, dimBackground: spotlight);
                if (spotlight)
                {
                    hole[0] = target;
                    dim.Show(hole, visualDim: false);
                }
                else
                    dim.Hide();

                TryTrainHandPoint(flow.TargetTrainId, target, out var handPoint);
                PointHand(handPoint);
            }
            else
            {
                board.ClearTutorialHighlight();
                dim.Hide();
            }

            ShowBubble(line, hasTarget, target);
        }

        private void ShowLoopPrompt()
        {
            board.ClearTutorialHighlight();
            var hasTarget = TryTarget(out var target);
            hole[0] = target;
            dim.SetPassThrough(false);
            dim.Show(hasTarget ? hole : null);
            HideHand();
            ShowBubble(string.Format(settings.LoopLimitText, game.CurrentSimulation.Cap), hasTarget, target);
        }

        private void ShowBubble(string line, bool hasTarget, Rect target, float centerY)
        {
            var pointUp = !hasTarget ||
                TutorialLayout.PointUp(target.center.y, bubble.ScreenYForFraction(centerY));
            bubble.PlaceAtScreenFraction(centerY);
            bubble.Show(line, pointUp);
        }

        private void ShowBubble(string line, bool hasTarget, Rect target) =>
            ShowBubble(line, hasTarget, target, settings.BubbleCenterY(presentedStep));

        private void ApplyBoosterStep()
        {
            if (boosterFlow == null)
                return;
            if (presentedBoosterStep == boosterFlow.Step)
                return;
            if (boosterFlow.Finished)
            {
                FinishBoosterTutorial();
                return;
            }

            presentedBoosterStep = boosterFlow.Step;
            stepFrame = Time.frameCount;
            if (!overlay.activeSelf)
                overlay.SetActive(true);
            game.SetTapPolicy(boosterFlow.Taps, boosterFlow.AllowedTrainId, boosterFlow.AllowedStationIndex);
            game.SetAllowedTutorialBooster(boosterFlow.AllowedBooster);
            game.TutorialHold = boosterFlow.GameFrozen;
            game.HoldResult = boosterFlow.IsActive;

            switch (presentedBoosterStep)
            {
                case BoosterTutorialStep.Intro:
                {
                    board.ClearTutorialHighlight();
                    var hasTarget = TryBoosterTarget(out var target);
                    hole[0] = target;
                    dim.SetPassThrough(false);
                    dim.Show(hasTarget ? hole : null);
                    HideHand();
                    ShowBubble(settings.BoosterIntroText(boosterFlow.Booster), hasTarget, target,
                        settings.BoosterBubbleCenterY(presentedBoosterStep));
                    break;
                }
                case BoosterTutorialStep.TapBooster:
                {
                    board.ClearTutorialHighlight();
                    var hasTarget = TryBoosterHoles(out var target);
                    dim.SetPassThrough(true);
                    dim.Show(hasTarget ? boosterHoles : null, visualDim: true, tightCircle: hasTarget);
                    if (hasTarget) PointHand(target.center);
                    else HideHand();
                    ShowBubble(settings.BoosterTapText(boosterFlow.Booster), hasTarget, target,
                        settings.BoosterBubbleCenterY(presentedBoosterStep));
                    break;
                }
                case BoosterTutorialStep.TapTarget:
                {
                    var hasTarget = TryBoosterTarget(out var target);
                    hole[0] = target;
                    dim.SetPassThrough(true);
                    if (boosterFlow.SpotlightTrain)
                    {
                        if (hasTarget)
                        {
                            board.SetTutorialHighlight(boosterFlow.TargetTrainId, dimBackground: true);
                            dim.Show(hole, visualDim: false);
                            TryTrainHandPoint(boosterFlow.TargetTrainId, target, out var handPoint);
                            PointHand(handPoint);
                        }
                        else
                        {
                            board.ClearTutorialHighlight();
                            dim.Hide();
                            HideHand();
                        }
                    }
                    else if (boosterFlow.SpotlightStation)
                    {
                        if (hasTarget)
                        {
                            board.SetTutorialStationHighlight(boosterFlow.TargetStationIndex, dimBackground: true);
                            dim.Show(hole, visualDim: false);
                            PointHand(target.center);
                        }
                        else
                        {
                            board.ClearTutorialHighlight();
                            dim.Hide();
                            HideHand();
                        }
                    }
                    else
                    {
                        board.ClearTutorialHighlight();
                        dim.Show(hasTarget ? hole : null);
                        if (hasTarget) PointHand(target.center);
                        else HideHand();
                    }
                    ShowBubble(settings.BoosterTargetText(boosterFlow.Booster), hasTarget, target,
                        settings.BoosterBubbleCenterY(presentedBoosterStep, boosterFlow.Booster));
                    break;
                }
                case BoosterTutorialStep.Celebrate:
                {
                    board.ClearTutorialHighlight();
                    dim.SetPassThrough(false);
                    dim.Hide();
                    HideHand();
                    bubble.PlaceAtScreenFraction(settings.BoosterBubbleCenterY(presentedBoosterStep));
                    bubble.ShowProud(settings.BoosterCelebrateText);
                    break;
                }
            }
        }

        private bool TryBoosterHoles(out Rect primaryTarget)
        {
            boosterHoles.Clear();
            if (!TryBoosterTarget(out primaryTarget))
                return false;

            boosterHoles.Add(primaryTarget);
            if (boosterFlow.SpotlightBooster)
            {
                var badgeRect = hud.GetBoosterBadgeRect(boosterFlow.Booster);
                if (badgeRect != null && TutorialTargets.TryRectTransformRect(badgeRect, out var badgeScreenRect))
                    boosterHoles.Add(badgeScreenRect);
            }

            return true;
        }

        private bool TryBoosterTarget(out Rect target)
        {
            if (boosterFlow == null)
            {
                target = default;
                return false;
            }

            if (boosterFlow.SpotlightBooster)
                return TutorialTargets.TryRectTransformRect(hud.GetBoosterRect(boosterFlow.Booster), out target);
            if (boosterFlow.SpotlightTrain)
            {
                var sim = game.CurrentSimulation;
                if (sim != null)
                    return TutorialTargets.TryTrainRect(board, boardCamera, sim, boosterFlow.TargetTrainId, out target);
            }
            if (boosterFlow.SpotlightStation)
                return TutorialTargets.TryStationRect(board, boardCamera, boosterFlow.TargetStationIndex, out target);

            target = default;
            return false;
        }

        private void FinishBoosterTutorial()
        {
            if (!finishing)
            {
                finishing = true;
                HideViews();
            }

            if (!bubble.IsFullyHidden)
                return;

            var doneBooster = boosterFlow.Booster;
            overlay.SetActive(false);
            RestoreGame();
            AppFlow.CompleteBoosterTutorial(doneBooster);
            boosterFlow = null;
            presentedBoosterStep = BoosterTutorialStep.Done;
            finishing = false;
        }

        private bool TryTarget(out Rect target)
        {
            if (flow.DimTarget == TutorialFlow.DimKind.LoopSign)
                return TutorialTargets.TryLoopSignRect(board, boardCamera, out target);
            if (flow.HandVisible)
            {
                var sim = game.CurrentSimulation;
                var trainIndex = flow.Step == TutorialStep.TapTrain ? 0 : sim.Trains.Count - 1;
                if (sim.Trains[trainIndex].State == TrainState.Idle)
                    return TutorialTargets.TryTrainRect(board, boardCamera, sim, flow.TargetTrainId, out target);
            }

            target = default;
            return false;
        }

        private void FinishTutorial()
        {
            if (!finishing)
            {
                finishing = true;
                HideViews();
            }

            if (!bubble.IsFullyHidden)
                return;

            overlay.SetActive(false);
            RestoreGame();
            AppFlow.CompleteTutorial();
            presentedStep = TutorialStep.Done;
        }

        private void ResetTutorial()
        {
            waitingForStationBellTutorial = false;
            treatCatsLandTick = -1;
            if (flow == null && boosterFlow == null)
                return;

            flow = null;
            boosterFlow = null;
            presentedStep = TutorialStep.Inactive;
            presentedBoosterStep = BoosterTutorialStep.Inactive;
            finishing = false;
            HideViews();
            if (overlay != null) overlay.SetActive(false);
            RestoreGame();
        }

        private void TryTrainHandPoint(int trainId, Rect fallbackTarget, out Vector2 point)
        {
            if (!TutorialTargets.TryEnginePoint(board, boardCamera, trainId, out point))
                point = fallbackTarget.center;
        }

        private void HideViews()
        {
            if (board != null) board.ClearTutorialHighlight();
            if (dim != null) dim.Hide();
            HideHand();
            if (bubble != null) bubble.Hide();
        }

        private void PointHand(Vector2 point)
        {
            if (handShown)
                hand.Move(point);
            else
            {
                hand.Show(point);
                handShown = true;
            }
        }

        private void HideHand()
        {
            handShown = false;
            if (hand != null) hand.Hide();
        }

        private void RestoreGame()
        {
            if (board != null)
                board.ClearTutorialHighlight();
            if (game != null)
            {
                game.SetTapPolicy(TutorialTaps.Any, -1, -1);
                game.SetAllowedTutorialBooster(null);
                game.TutorialHold = false;
                game.HoldResult = false;
            }
            if (hud != null) hud.SetBoostersVisible(true);
        }

        private void Require(UnityEngine.Object reference, string field)
        {
            if (reference == null)
                throw new InvalidOperationException($"{nameof(TutorialDirector)} on {name} requires {field}.");
        }
    }
}

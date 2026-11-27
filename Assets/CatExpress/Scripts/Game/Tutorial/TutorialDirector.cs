using System;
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
        [SerializeField, Tooltip("Scene stage used by the tutorial's Mochi avatar.")]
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
        private TutorialFlow flow;
        private TutorialStep presentedStep;
        private int stepFrame;
        private bool configured;
        private bool started;
        private bool finishing;
        private bool handShown;

        public TutorialStep Step => presentedStep;

        private void Awake()
        {
            Require(game, nameof(game));
            Require(board, nameof(board));
            Require(boardCamera, nameof(boardCamera));
            Require(hud, nameof(hud));
            Require(stage, nameof(stage));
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
            }

            if (bubble != null) bubble.Tapped -= OnTapped;
            if (dim != null) dim.Tapped -= OnTapped;
            ResetTutorial();
        }

        private void OnDestroy() => ResetTutorial();

        private void OnLevelLoaded(Simulation sim)
        {
            ResetTutorial();
            if (!started || !game.IsTutorialEligibleAttempt || !AppFlow.TutorialPending(game.LevelIndex) || sim.Trains.Count < 2)
                return;

            flow = new TutorialFlow(sim.Trains[0].Id, sim.Trains[sim.Trains.Count - 1].Id,
                settings.HintDelaySeconds, settings.GoodJobSeconds);
            // Protect the frame between the cover clearing and the director entering its first step.
            game.SetTapPolicy(TutorialTaps.None, -1);
        }

        private void Update()
        {
            if (flow == null)
                return;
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
            else if (stepFrame != Time.frameCount)
                flow.Tick(Time.unscaledDeltaTime);

            ApplyStep();
            if (flow.Step == TutorialStep.LoopLimit)
                bubble.SetHint(flow.HintVisible);
        }

        private void LateUpdate()
        {
            if (flow == null || !flow.IsActive || !TryTarget(out var target))
                return;

            if (flow.DimTarget != TutorialFlow.DimKind.None)
            {
                hole[0] = target;
                if (dim.IsShowing)
                    dim.SetHoles(hole);
                else
                    dim.Show(hole);
            }

            if (flow.HandVisible)
                PointHand(target.center);
        }

        private void OnGameEvent(SimEvent cue)
        {
            if (flow == null)
                return;

            switch (cue.Kind)
            {
                case SimEventKind.TrainDeparted:
                    if (flow.Step == TutorialStep.TapLastTrain && cue.Subject == flow.TargetTrainId)
                    {
                        HideHand();
                        bubble.Hide();
                    }
                    flow.TrainDeparted(cue.Subject);
                    break;
                case SimEventKind.TrainOnLoop: flow.TrainOnLoop(cue.Subject); break;
                default: return;
            }

            ApplyStep();
        }

        private void OnTapped()
        {
            if (flow == null)
                return;

            var wasTextHidden = flow.BubbleTextHidden;
            flow.Tap();
            if (!wasTextHidden && flow.BubbleTextHidden)
                bubble.HideText();
            ApplyStep();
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
            if (hasTarget && spotlight)
            {
                hole[0] = target;
                dim.Show(hole);
            }
            else
                dim.Hide();

            if (hasTarget)
                PointHand(target.center);
            ShowBubble(line, hasTarget, target);
        }

        private void ShowLoopPrompt()
        {
            var hasTarget = TryTarget(out var target);
            hole[0] = target;
            dim.SetPassThrough(false);
            dim.Show(hasTarget ? hole : null);
            HideHand();
            ShowBubble(string.Format(settings.LoopLimitText, game.CurrentSimulation.Cap), hasTarget, target);
        }

        private void ShowBubble(string line, bool hasTarget, Rect target)
        {
            var centerY = settings.BubbleCenterY(presentedStep);
            var pointUp = !hasTarget ||
                TutorialLayout.PointUp(target.center.y, bubble.ScreenYForFraction(centerY));
            bubble.PlaceAtScreenFraction(centerY);
            bubble.Show(line, pointUp);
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
            if (flow == null)
                return;

            flow = null;
            presentedStep = TutorialStep.Inactive;
            finishing = false;
            HideViews();
            if (overlay != null) overlay.SetActive(false);
            RestoreGame();
        }

        private void HideViews()
        {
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
            if (game != null)
            {
                game.SetTapPolicy(TutorialTaps.Any, -1);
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

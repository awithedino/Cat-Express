using System;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// Plays sound, visuals and haptics for the simulation's events (GDD 12.1). It listens to the controller and never writes
    /// to the simulation or the board's state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField, Tooltip("Source of simulation events and the current simulation.")]
        private GameController controller;
        [SerializeField, Tooltip("Board that draws trains and stations; used to find where cues belong.")]
        private BoardView board;
        [SerializeField, Tooltip("Steam, sparkle, bubble, wiggle, glow, meter, sound and haptic settings.")]
        private FeedbackConfig config;
        [SerializeField, Tooltip("Pooled sound player.")]
        private AudioCuePlayer audioPlayer;
        [SerializeField, Tooltip("Haptic player.")]
        private HapticPlayer hapticPlayer;
        [SerializeField, Tooltip("Steam puffs and bursts.")]
        private SteamEmitter steam;
        [SerializeField, Tooltip("Sparkles at landings and finished stations.")]
        private SparkleEmitter sparkles;
        [SerializeField, Tooltip("Train and station bubbles.")]
        private TrainBubbles bubbles;
        [SerializeField, Tooltip("Blocked-tap wiggle.")]
        private TrainWiggler wiggler;
        [SerializeField, Tooltip("Loop rail glow and flash.")]
        private LoopGlow loopGlow;
        [SerializeField, Tooltip("Loop count sign colour, pulse and flash.")]
        private LoopMeterFx meterFx;

        private readonly FlashState loopFlash = new FlashState();
        private readonly FlashState meterFlash = new FlashState();
        private Simulation current;
        private int frame = -1;

        /// <summary>Raised for each event that has feedback, after it was played.</summary>
        public event Action<FeedbackRequest> Handled;

        private void Awake()
        {
            if (controller == null || board == null || config == null || audioPlayer == null || hapticPlayer == null ||
                steam == null || sparkles == null || bubbles == null || wiggler == null || loopGlow == null || meterFx == null)
                throw new InvalidOperationException("FeedbackDirector requires every serialized reference to be set.");

            var errors = new System.Collections.Generic.List<string>();
            if (!config.Validate(errors))
                throw new InvalidOperationException("The feedback config is invalid: " + string.Join(" ", errors));

            audioPlayer.Configure(config);
            hapticPlayer.Configure(config);
            steam.Configure(config);
            bubbles.Configure(config);
            wiggler.Configure(config);
            loopGlow.Configure(config);
            meterFx.Configure(config);
        }

        private void OnEnable()
        {
            controller.EventDispatched += OnEvent;
            controller.TickCompleted += OnTick;
            board.LidPopped += OnLidPopped;
            board.LockOpened += OnLockOpened;
        }

        private void OnDisable()
        {
            controller.EventDispatched -= OnEvent;
            controller.TickCompleted -= OnTick;
            board.LidPopped -= OnLidPopped;
            board.LockOpened -= OnLockOpened;
            ResetAttempt();
            current = null;
        }

        private void LateUpdate()
        {
            SyncSimulation();
            var simulation = current;
            if (simulation == null)
                return;

            var delta = Time.unscaledDeltaTime;
            var time = Time.unscaledTime;
            loopFlash.Advance(delta, config.FlashDecayPerSecond);
            meterFlash.Advance(delta, config.FlashDecayPerSecond);
            if (!ReducedMotion)
                steam.Tick(simulation, delta);
            loopGlow.Tick(simulation, time, loopFlash.Value);
            meterFx.Tick(simulation, time, meterFlash.Value, board.LoopSign);
        }

        private void OnTick(Simulation simulation) => SyncSimulation();

        private void OnLidPopped(Vector3 position, float carScale)
        {
            if (ReducedMotion)
                return;

            steam.PopBurst(position, carScale, 5);
            sparkles.Emit(position, 6);
        }

        private void OnLockOpened()
        {
            if (!AppFlow.IsSessionActive || AppFlow.SoundEnabled)
                audioPlayer.Play(CueKeys.LockOpen);
        }

        private void OnEvent(SimEvent e)
        {
            SyncSimulation();
            if (Time.frameCount != frame)
            {
                frame = Time.frameCount;
                audioPlayer.BeginFrame();
            }

            if (!FeedbackMapper.TryMap(e, out var request))
                return;

            if (request.HasSound && (!AppFlow.IsSessionActive || AppFlow.SoundEnabled))
                audioPlayer.Play(request.SoundKey);

            if (!AppFlow.IsSessionActive || AppFlow.HapticsEnabled)
                hapticPlayer.Play(request.Haptic);
            ShowVisuals(request);
            Handled?.Invoke(request);
        }

        private void ShowVisuals(FeedbackRequest request)
        {
            var visuals = request.Visuals;
            if (visuals == FeedbackVisuals.None)
                return;

            var motion = !ReducedMotion;
            if (motion && (visuals & FeedbackVisuals.SteamBurst) != 0)
                steam.Burst(request.TrainId);

            if (motion && (visuals & FeedbackVisuals.WiggleTrain) != 0)
                wiggler.Wiggle(request.TrainId, 1f);

            if (motion && (visuals & FeedbackVisuals.JiggleLock) != 0)
                board.JiggleLock(request.TrainId);

            if (motion && (visuals & FeedbackVisuals.WiggleBlocker) != 0)
                wiggler.Wiggle(request.BlockerId, config.BlockerWiggleStrength);

            if ((visuals & FeedbackVisuals.BubbleToot) != 0)
                bubbles.ShowOnTrain(request.TrainId, config.TootText, config.TootBubbleSeconds);

            if ((visuals & FeedbackVisuals.BubbleBlocker) != 0)
                bubbles.ShowOnTrain(request.BlockerId, config.BlockerText, config.BlockerBubbleSeconds);

            if ((visuals & FeedbackVisuals.BubbleNoRoom) != 0)
                bubbles.ShowOnTrain(request.TrainId, config.NoRoomText, config.NoRoomBubbleSeconds);

            var strength = request.Source.Kind == SimEventKind.OutOfMoves ? config.OutOfMovesFlashStrength : config.NoRoomFlashStrength;
            if (motion && (visuals & FeedbackVisuals.FlashLoopRed) != 0)
                loopFlash.Trigger(strength);

            if ((visuals & FeedbackVisuals.FlashMeterRed) != 0)
            {
                if (motion)
                    meterFlash.Trigger(strength);
                if (board.LoopSign != null)
                    board.LoopSign.Emphasize(motion);
            }

            if (motion && (visuals & FeedbackVisuals.SparklesLanding) != 0 && board.TryGetStation(request.StationIndex, out var landing))
                sparkles.Emit(landing.Spot(request.Source.Value, current.Stations[request.StationIndex].Required), config.LandingSparkles);

            if (motion && (visuals & FeedbackVisuals.SparklesStation) != 0 && board.TryGetStation(request.StationIndex, out var done))
                sparkles.Emit(done.transform.position, config.StationSparkles);

            if ((visuals & FeedbackVisuals.StationThanks) != 0)
                bubbles.ShowAtStation(request.StationIndex, config.ThanksText, config.ThanksSignSeconds);
        }

        private static bool ReducedMotion => AppFlow.IsSessionActive && AppFlow.ReducedMotion;

        private void SyncSimulation()
        {
            var simulation = controller.CurrentSimulation;
            if (ReferenceEquals(simulation, current))
                return;

            ResetAttempt();
            current = simulation;
        }

        private void ResetAttempt()
        {
            loopFlash.Clear();
            meterFlash.Clear();
            if (board != null && board.LoopSign != null)
                board.LoopSign.StopEmphasis();
            audioPlayer.Stop();
            hapticPlayer.Stop();
            steam.Clear();
            sparkles.Clear();
            bubbles.Clear();
            wiggler.Clear();
            loopGlow.Clear();
        }
    }
}

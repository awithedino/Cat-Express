using System;
using System.Collections.Generic;
using CatExpress.Core.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// Steam puffs from moving engines and the departure burst. Puffs are placed from the engine the board draws, so they follow
    /// simulation state. An engine hidden in a portal or the cat house does not puff.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SteamEmitter : MonoBehaviour
    {
        [SerializeField, Tooltip("World-space particle system with the steam sprites. Emission rate 0; size and fade over lifetime on the system.")]
        private ParticleSystem steam;
        [SerializeField, Tooltip("Board that draws the engines.")]
        private BoardView board;

        private readonly SteamSchedule schedule = new SteamSchedule();
        private readonly SteamBurstSchedule bursts = new SteamBurstSchedule();
        private readonly List<int> dueBursts = new List<int>();
        private FeedbackConfig config;

        private void Awake()
        {
            if (steam == null || board == null)
                throw new InvalidOperationException("SteamEmitter requires a particle system and the board view.");
        }

        private void OnDisable() => Clear();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <summary>Call once per frame after the board has drawn.</summary>
        public void Tick(Simulation simulation, float deltaSeconds)
        {
            var ended = simulation.Ended;
            if (ended)
                bursts.Clear();
            else
                EmitDueBursts(deltaSeconds);

            var trains = simulation.Trains;
            for (var i = 0; i < trains.Count; i++)
            {
                var train = trains[i];
                if (!SteamSchedule.Steams(train.State, train.Lifted, ended))
                    continue;

                if (!schedule.Advance(train.Id, deltaSeconds, config.SteamIntervalMin, config.SteamIntervalMax, Random.value))
                    continue;

                if (board.TryGetEngineView(train.Id, out var engine))
                    Puff(engine);
            }
        }

        /// <summary>The departure burst: the configured number of puffs, spaced by the configured seconds.</summary>
        public void Burst(int trainId)
        {
            if (config.BurstSpacing <= 0)
            {
                for (var i = 0; i < config.BurstPuffs; i++)
                    PuffFrom(trainId);

                return;
            }

            bursts.Start(trainId, config.BurstPuffs);
            EmitDueBursts(0f);
        }

        public void Clear()
        {
            schedule.Clear();
            bursts.Clear();
            if (steam != null)
            {
                steam.Clear(true);
                steam.gameObject.SetActive(false);
            }
        }

        private void EmitDueBursts(float deltaSeconds)
        {
            dueBursts.Clear();
            bursts.Advance(deltaSeconds, config.BurstSpacing, dueBursts);
            for (var i = 0; i < dueBursts.Count; i++)
                PuffFrom(dueBursts[i]);
        }

        private void PuffFrom(int trainId)
        {
            if (board.TryGetEngineView(trainId, out var engine))
                Puff(engine);
        }

        private void Puff(TrainCarView engineView)
        {
            var engine = engineView.transform;
            var car = engine.lossyScale.x;
            var velocity = -engine.forward * (car * config.PuffBackScale) + Vector3.up * (car * config.PuffRiseScale);
            steam.gameObject.SetActive(true);
            steam.Emit(new ParticleSystem.EmitParams
            {
                position = engineView.SteamOrigin + Vector3.up * (car * config.PuffHeightScale),
                velocity = velocity,
                startSize = car * config.PuffSizeScale,
                startLifetime = config.PuffLifetime,
            }, 1);
        }
    }
}

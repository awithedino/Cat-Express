using System;
using CatExpress.Core.Flow;
using UnityEngine;

namespace CatExpress.Game
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Shared starting wallet and lives tuning.")]
        private EconomyConfig economyConfig;
        [SerializeField, Min(0), Tooltip("Minimum seconds the Boot art stays visible, using unscaled time.")]
        private float minimumSeconds = 1.5f;
        [SerializeField, Tooltip("Optional Boot graphic that displays the preload progress.")]
        private BootScreenGraphic screen;
        [SerializeField, Min(0), Tooltip("Maximum extra unscaled seconds the train can delay a ready scene.")]
        private float maxArrivalWaitSeconds = 0.6f;

        private float startedAt;
        private float readyAt = -1f;
        private Func<bool> arrivalGate;

        private void Start()
        {
            startedAt = Time.unscaledTime;
            if (!AppFlow.IsSessionActive)
                AppFlow.ConfigureEconomy(economyConfig);
            AppFlow.BeginSession(transitionPrefab);
            if (screen != null)
            {
                screen.SetReducedMotion(AppFlow.ReducedMotion);
                arrivalGate = CanActivate;
                AppFlow.BootGate = arrivalGate;
            }
            Retry();
        }

        private void Update()
        {
            if (screen != null)
                screen.SetProgress(BootProgress.Target(AppFlow.BootLoadProgress, Time.unscaledTime - startedAt, minimumSeconds));
        }

        public void Retry()
        {
            if (AppFlow.IsTransitioning)
                return;

            readyAt = -1f;
            AppFlow.OpenFromBoot(startedAt, minimumSeconds);
        }

        private bool CanActivate()
        {
            if (screen == null)
                return true;

            // The flow calls the gate once preload and the minimum display time are ready.
            var now = Time.unscaledTime;
            if (readyAt < 0f)
                readyAt = now;
            return BootProgress.CanActivate(AppFlow.BootLoadProgress >= BootProgress.ReadyLoadProgress,
                screen.DisplayedProgress, now - readyAt, maxArrivalWaitSeconds);
        }

        private void OnDestroy()
        {
            if (AppFlow.BootGate == arrivalGate)
                AppFlow.BootGate = null;
        }
    }
}

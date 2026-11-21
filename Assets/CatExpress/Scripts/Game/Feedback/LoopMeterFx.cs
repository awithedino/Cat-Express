using System;
using CatExpress.Core.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game.Feedback
{
    /// <summary>Red outline over the HUD loop meter: it pulses while the loop is full and flashes on No room. The HUD's own fill is not touched.</summary>
    [DisallowMultipleComponent]
    public sealed class LoopMeterFx : MonoBehaviour
    {
        [SerializeField, Tooltip("Outline graphic laid over the loop meter. Raycast Target off.")]
        private Graphic outline;

        private FeedbackConfig config;
        private float appliedAlpha = -1f;

        private void Awake()
        {
            if (outline == null)
                throw new InvalidOperationException("LoopMeterFx requires an outline graphic.");

            outline.raycastTarget = false;
        }

        private void OnDisable() => Clear();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <param name="flash">Red flash strength of the loop, 0 to 1; the meter shows it with the configured gain.</param>
        public void Tick(Simulation simulation, float timeSeconds, float flash)
        {
            var full = LoopGlowMath.IsFull(simulation.Load, simulation.Cap);
            var pulse = LoopGlowMath.Pulse(timeSeconds, config.MeterPulsePeriod);
            var flashed = Mathf.Min(1f, flash * config.MeterFlashGain);
            Apply(LoopGlowMath.MeterOutlineAlpha(full, pulse, flashed, config.MeterOutlineBaseAlpha, config.MeterOutlinePulseAlpha));
        }

        public void Clear()
        {
            if (outline != null)
                Apply(0f);
        }

        private void Apply(float alpha)
        {
            if (Mathf.Approximately(alpha, appliedAlpha))
                return;

            appliedAlpha = alpha;
            var colour = config != null ? config.RedColor : outline.color;
            colour.a = alpha;
            outline.color = colour;
            outline.enabled = alpha > 0f;
        }
    }
}

using System;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// Lights the glow strip under the loop rails green, amber or red by how full the loop is, pulsing when full, plus the red flash.
    /// The strip is its own renderer, so the rails keep their baked look. Uses a MaterialPropertyBlock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoopGlow : MonoBehaviour
    {
        [SerializeField, Tooltip("Board that owns the glow strip.")]
        private BoardView board;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private FeedbackConfig config;
        private Color applied = Color.clear;
        private Renderer appliedTo;

        private void Awake()
        {
            if (board == null)
                throw new InvalidOperationException("LoopGlow requires the board view.");

            properties = new MaterialPropertyBlock();
        }

        private void OnDisable() => Clear();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <param name="flash">Red flash strength, 0 to 1.</param>
        public void Tick(Simulation simulation, float timeSeconds, float flash)
        {
            var load = simulation.Load;
            var capacity = simulation.Cap;
            var band = LoopGlowMath.Band(load, capacity, config.AmberFill);
            var colour = band == LoopBand.Red ? config.RedColor : band == LoopBand.Amber ? config.AmberColor : config.GreenColor;
            var pulse = LoopGlowMath.Pulse(timeSeconds, config.MeterPulsePeriod);
            var glow = LoopGlowMath.GlowAlpha(load, capacity, pulse, config.GlowBaseAlpha, config.GlowFillAlpha, config.GlowPulseAlpha);
            var rgb = Color.Lerp(colour, config.RedColor, Mathf.Clamp01(flash));
            var alpha = LoopGlowMath.FlashedAlpha(glow, flash, config.FlashAlpha);
            Apply(new Color(rgb.r, rgb.g, rgb.b, alpha));
        }

        /// <summary>Hides the glow.</summary>
        public void Clear()
        {
            if (board == null)
                return;

            var glow = board.GlowRenderer;
            if (glow != null)
            {
                glow.SetPropertyBlock(null);
                glow.gameObject.SetActive(false);
            }

            applied = Color.clear;
            appliedTo = null;
        }

        private void Apply(Color colour)
        {
            var glow = board.GlowRenderer;
            if (glow == null)
                return;

            glow.gameObject.SetActive(colour.a > 0f);
            if (glow == appliedTo && colour == applied)
                return;

            properties.Clear();
            properties.SetColor(BaseColor, colour);
            glow.SetPropertyBlock(properties);
            applied = colour;
            appliedTo = glow;
        }
    }
}

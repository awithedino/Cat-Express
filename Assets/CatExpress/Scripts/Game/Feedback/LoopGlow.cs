using System;
using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Tints the loop rails green, amber or red by how full the loop is, pulsing when full, plus the red flash. Uses a MaterialPropertyBlock.</summary>
    [DisallowMultipleComponent]
    public sealed class LoopGlow : MonoBehaviour
    {
        [SerializeField, Tooltip("Board that owns the loop rail renderers.")]
        private BoardView board;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private FeedbackConfig config;
        private Color applied = Color.white;
        private int appliedCount = -1;
        private int appliedFirst;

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
            var tint = Color.Lerp(Color.white, colour, glow);
            tint = Color.Lerp(tint, config.RedColor, flash * config.FlashAlpha);
            Apply(tint);
        }

        /// <summary>Removes the tint from the rails.</summary>
        public void Clear()
        {
            if (board == null)
                return;

            var renderers = board.LoopRenderers;
            for (var i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null)
                    renderers[i].SetPropertyBlock(null);
            }

            applied = Color.white;
            appliedCount = -1;
        }

        private void Apply(Color tint)
        {
            var renderers = board.LoopRenderers;
            var first = renderers.Count > 0 && renderers[0] != null ? renderers[0].GetInstanceID() : 0;
            if (renderers.Count == appliedCount && first == appliedFirst && tint == applied)
                return;

            properties.Clear();
            properties.SetColor(BaseColor, tint);
            for (var i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null)
                    renderers[i].SetPropertyBlock(properties);
            }

            applied = tint;
            appliedCount = renderers.Count;
            appliedFirst = first;
        }
    }
}

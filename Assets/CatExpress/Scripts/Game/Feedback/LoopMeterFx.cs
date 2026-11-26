using CatExpress.Core.Sim;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Drives the loop count sign: band colour by how full the loop is, a red pulse while it is full and a red flash on No room.</summary>
    [DisallowMultipleComponent]
    public sealed class LoopMeterFx : MonoBehaviour
    {
        private FeedbackConfig config;

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <param name="flash">Red flash strength of the loop, 0 to 1; the sign shows it with the configured gain.</param>
        public void Tick(Simulation simulation, float timeSeconds, float flash, LoopSignView sign)
        {
            if (sign == null)
                return;

            var load = simulation.Load;
            var cap = simulation.Cap;
            var full = LoopGlowMath.IsFull(load, cap);
            var pulse = LoopGlowMath.Pulse(timeSeconds, config.MeterPulsePeriod);
            var flashed = Mathf.Min(1f, flash * config.MeterFlashGain);
            var alert = LoopGlowMath.MeterOutlineAlpha(full, pulse, flashed, config.MeterOutlineBaseAlpha, config.MeterOutlinePulseAlpha);
            var band = LoopGlowMath.Band(load, cap, config.AmberFill);
            var color = band == LoopBand.Red ? config.RedColor : band == LoopBand.Amber ? config.AmberColor : config.GreenColor;
            sign.Show(load, cap, color, config.RedColor, alert);
        }
    }
}

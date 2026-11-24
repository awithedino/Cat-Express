using System;

namespace CatExpress.Game.Feedback
{
    /// <summary>Colour band of the loop meter and glow.</summary>
    public enum LoopBand
    {
        Green = 0,
        Amber = 1,
        Red = 2,
    }

    /// <summary>The loop meter and glow arithmetic (GDD 12.1 "Loop filling"; prototype loopColour and glow).</summary>
    public static class LoopGlowMath
    {
        public static float Fill(int load, int capacity) => capacity > 0 ? Math.Min(1f, Math.Max(0f, (float)load / capacity)) : 0f;

        public static bool IsFull(int load, int capacity) => capacity > 0 && load >= capacity;

        public static LoopBand Band(int load, int capacity, float amberFill)
        {
            if (IsFull(load, capacity))
                return LoopBand.Red;

            return Fill(load, capacity) > amberFill ? LoopBand.Amber : LoopBand.Green;
        }

        /// <summary>0 to 1, one cycle every <paramref name="period"/> seconds.</summary>
        public static float Pulse(float timeSeconds, float period) =>
            0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * timeSeconds / period);

        /// <summary>Glow strength of the loop. Zero while the loop is empty; pulses while it is full.</summary>
        public static float GlowAlpha(int load, int capacity, float pulse, float baseAlpha, float fillAlpha, float pulseAlpha)
        {
            var fill = Fill(load, capacity);
            if (fill <= 0)
                return 0f;

            return baseAlpha + fillAlpha * fill + (IsFull(load, capacity) ? pulse * pulseAlpha : 0f);
        }

        /// <summary>Alpha of the loop glow while a red flash runs: the flash can raise it but never lowers the fill glow.</summary>
        public static float FlashedAlpha(float glowAlpha, float flash01, float flashAlpha) =>
            Math.Max(glowAlpha, Math.Max(0f, Math.Min(1f, flash01)) * flashAlpha);

        /// <summary>Alpha of the red meter outline: it shows while the loop is full or a flash is running.</summary>
        public static float MeterOutlineAlpha(bool full, float pulse, float flash01, float baseAlpha, float pulseAlpha)
        {
            if (!full && flash01 <= 0)
                return 0f;

            return Math.Max(flash01, baseAlpha + (full ? pulse : 0f) * pulseAlpha);
        }
    }
}

using System;

namespace SandDrop
{
    /// <summary>Small text formatting shared by the UI. Pure, so it is tested without Unity.</summary>
    public static class UiFormat
    {
        /// <summary>The life timer: "29m 59s", or "1h 05m" past an hour.</summary>
        public static string Duration(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            int totalSeconds = (int)Math.Ceiling(t.TotalSeconds);
            int h = totalSeconds / 3600, m = totalSeconds % 3600 / 60, s = totalSeconds % 60;
            return h > 0 ? h + "h " + m.ToString("00") + "m" : m + "m " + s.ToString("00") + "s";
        }

        public static string Coins(int coins) => Math.Max(0, coins).ToString();
    }
}

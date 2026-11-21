using System.Collections.Generic;

namespace CatExpress.Game.Feedback
{
    /// <summary>Keys of the ten sound cues in the audio cue table (GDD 12.1).</summary>
    public static class CueKeys
    {
        public const string Whistle = "whistle";
        public const string Chuff = "chuff";
        public const string Clack = "clack";
        public const string Bell = "bell";
        public const string Mew = "mew";
        public const string Mew2 = "mew2";
        public const string Brake = "brake";
        public const string Home = "home";
        public const string Win = "win";
        public const string Jam = "jam";

        public static readonly IReadOnlyList<string> All = new[]
        {
            Whistle, Chuff, Clack, Bell, Mew, Mew2, Brake, Home, Win, Jam,
        };
    }
}

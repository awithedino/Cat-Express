using CatExpress.Core.Sim;

namespace CatExpress.Game.Feedback
{
    /// <summary>What one simulation event asks the feedback layer to play: a sound, visuals and a haptic moment.</summary>
    public readonly struct FeedbackRequest
    {
        public FeedbackRequest(SimEvent source, string soundKey, FeedbackVisuals visuals, HapticMoment haptic,
            int trainId, int blockerId, int stationIndex)
        {
            Source = source;
            SoundKey = soundKey;
            Visuals = visuals;
            Haptic = haptic;
            TrainId = trainId;
            BlockerId = blockerId;
            StationIndex = stationIndex;
        }

        public SimEvent Source { get; }

        /// <summary>Cue key in the audio cue table, or null for no sound.</summary>
        public string SoundKey { get; }

        public FeedbackVisuals Visuals { get; }

        public HapticMoment Haptic { get; }

        /// <summary>The train the cue belongs to, or -1.</summary>
        public int TrainId { get; }

        /// <summary>The train that blocks <see cref="TrainId"/> (Toot only), or -1.</summary>
        public int BlockerId { get; }

        /// <summary>The station the cue belongs to, or -1.</summary>
        public int StationIndex { get; }

        public bool HasSound => SoundKey != null;
    }
}

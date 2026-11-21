using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CatExpress.Game.Feedback
{
    /// <summary>Plays sound cues from a fixed pool of voices, with per-frame family limits and per-cue cooldowns.</summary>
    [DisallowMultipleComponent]
    public sealed class AudioCuePlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("Clip, gain, pitch range, family limit and cooldown for each cue.")]
        private AudioCueTable table;

        private readonly CueVoiceLimiter limiter = new CueVoiceLimiter();
        private AudioSource[] voices;
        private FeedbackConfig config;

        /// <summary>Raised for each cue the limiter accepts, also when its clip is empty (silent).</summary>
        public event Action<string> CuePlayed;

        private void Awake()
        {
            if (table == null)
                throw new InvalidOperationException("AudioCuePlayer requires an audio cue table.");

            var errors = new System.Collections.Generic.List<string>();
            if (!AudioCueTable.Validate(table.VoicePoolSize, table.Entries, errors))
                throw new InvalidOperationException("The audio cue table is invalid: " + string.Join(" ", errors));

            var missing = table.MissingKeys();
            if (missing.Count > 0)
                throw new InvalidOperationException("The audio cue table has no row for: " + string.Join(", ", missing));

            voices = new AudioSource[table.VoicePoolSize];
            for (var i = 0; i < voices.Length; i++)
            {
                var voice = new GameObject("Voice" + (i + 1)).AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voices[i] = voice;
            }
        }

        private void OnDisable() => Stop();

        /// <summary>Silences every voice and forgets cooldowns, for a new attempt.</summary>
        public void Stop()
        {
            if (voices != null)
            {
                foreach (var voice in voices)
                    voice.Stop();
            }

            limiter.Reset();
        }

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <summary>Call once per rendered frame before that frame's cues.</summary>
        public void BeginFrame() => limiter.BeginFrame();

        /// <summary>Starts a cue. False when sound is off, the limiter refuses it or every voice is busy.</summary>
        public bool Play(string key)
        {
            if (config == null)
                throw new InvalidOperationException("AudioCuePlayer was not configured.");

            if (!config.SoundEnabled)
                return false;

            if (!table.TryGet(key, out var cue))
                throw new InvalidOperationException("The audio cue table has no cue \"" + key + "\".");

            if (!limiter.TryAcquire(key, cue.Family, cue.FamilyVoiceLimit, cue.CooldownSeconds, Time.unscaledTimeAsDouble))
                return false;

            CuePlayed?.Invoke(key);
            if (cue.Clip == null)
                return true;

            foreach (var voice in voices)
            {
                if (voice.isPlaying)
                    continue;

                voice.clip = cue.Clip;
                voice.volume = cue.Volume;
                voice.pitch = Mathf.Lerp(cue.PitchMin, cue.PitchMax, Random.value);
                voice.Play();
                return true;
            }

            return false;
        }
    }
}

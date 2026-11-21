using System;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>One row of the audio cue table.</summary>
    [Serializable]
    public struct AudioCueEntry
    {
        [SerializeField, Tooltip("Cue key the feedback mapper asks for. Unique in the table.")]
        private string key;
        [SerializeField, Tooltip("Clip to play. Empty means the cue is silent.")]
        private AudioClip clip;
        [SerializeField, Range(0, 1), Tooltip("Gain of the cue.")]
        private float volume;
        [SerializeField, Min(0.01f), Tooltip("Lowest pitch. Each play picks a pitch between the minimum and the maximum.")]
        private float pitchMin;
        [SerializeField, Min(0.01f), Tooltip("Highest pitch. Equal to the minimum for a fixed pitch.")]
        private float pitchMax;
        [SerializeField, Tooltip("Voice family. All cues of a family share one per-frame limit.")]
        private string family;
        [SerializeField, Min(1), Tooltip("Most cues of this family that may start in one frame. The same on every cue of the family.")]
        private int familyVoiceLimit;
        [SerializeField, Min(0), Tooltip("Least seconds between two plays of this cue.")]
        private float cooldownSeconds;

        public AudioCueEntry(string key, AudioClip clip, float volume, float pitchMin, float pitchMax, string family,
            int familyVoiceLimit, float cooldownSeconds)
        {
            this.key = key;
            this.clip = clip;
            this.volume = volume;
            this.pitchMin = pitchMin;
            this.pitchMax = pitchMax;
            this.family = family;
            this.familyVoiceLimit = familyVoiceLimit;
            this.cooldownSeconds = cooldownSeconds;
        }

        public string Key => key;

        public AudioClip Clip => clip;

        public float Volume => volume;

        public float PitchMin => pitchMin;

        public float PitchMax => pitchMax;

        public string Family => family;

        public int FamilyVoiceLimit => familyVoiceLimit;

        public float CooldownSeconds => cooldownSeconds;
    }
}

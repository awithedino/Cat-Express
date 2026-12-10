using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Audio cue table: clip, gain, pitch range, family voice limit and cooldown per cue, plus the fixed voice pool.</summary>
    [CreateAssetMenu(menuName = "CatExpress/Config/Audio Cue Table")]
    public sealed class AudioCueTable : ScriptableObject
    {
        private const string TrainFamily = "train";
        private const string CatFamily = "cat";
        private const string ResultFamily = "result";
        private const string LockFamily = "lock";

        [SerializeField, Min(1), Tooltip("Number of audio voices created once and reused. A cue is dropped when all are busy.")]
        private int voicePoolSize = 12;
        [SerializeField, Tooltip("One row per cue key. Gains and pitches start from the prototype; limits and cooldowns are placeholders.")]
        private List<AudioCueEntry> entries = CreateDefaultEntries();

        public int VoicePoolSize => voicePoolSize;

        public IReadOnlyList<AudioCueEntry> Entries => entries;

        public bool IsValid => Validate(voicePoolSize, entries, null);

        public bool TryGet(string key, out AudioCueEntry entry)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].Key, key, StringComparison.Ordinal))
                {
                    entry = entries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        /// <summary>Checks the rules of CF-7 and CF-12. Writes one line per problem to <paramref name="errors"/> when it is not null.</summary>
        public static bool Validate(int poolSize, IReadOnlyList<AudioCueEntry> rows, List<string> errors)
        {
            var ok = true;
            void Fail(string message)
            {
                ok = false;
                errors?.Add(message);
            }

            if (poolSize < 1)
                Fail("Voice pool size must be at least 1.");

            var keys = new HashSet<string>(StringComparer.Ordinal);
            var familyLimits = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var label = "Row " + i + " (" + row.Key + ")";
                if (string.IsNullOrWhiteSpace(row.Key))
                    Fail("Row " + i + " has an empty key.");
                else if (!keys.Add(row.Key))
                    Fail(label + " repeats a key.");

                if (!IsFinite(row.Volume) || row.Volume < 0 || row.Volume > 1)
                    Fail(label + " needs a volume from 0 to 1.");

                if (!IsFinite(row.PitchMin) || !IsFinite(row.PitchMax) || row.PitchMin <= 0 || row.PitchMin > row.PitchMax)
                    Fail(label + " needs 0 < pitch min <= pitch max.");

                if (!IsFinite(row.CooldownSeconds) || row.CooldownSeconds < 0)
                    Fail(label + " needs a cooldown of 0 or more.");

                if (string.IsNullOrWhiteSpace(row.Family))
                {
                    Fail(label + " has an empty family.");
                    continue;
                }

                if (row.FamilyVoiceLimit < 1)
                    Fail(label + " needs a family voice limit of at least 1.");
                else if (!familyLimits.TryGetValue(row.Family, out var limit))
                    familyLimits[row.Family] = row.FamilyVoiceLimit;
                else if (limit != row.FamilyVoiceLimit)
                    Fail(label + " has a voice limit that differs from the rest of family " + row.Family + ".");
            }

            return ok;
        }

        /// <summary>The keys of <see cref="CueKeys.All"/> that this table has no row for.</summary>
        public List<string> MissingKeys()
        {
            var missing = new List<string>();
            foreach (var key in CueKeys.All)
            {
                if (!TryGet(key, out _))
                    missing.Add(key);
            }

            return missing;
        }

        private static List<AudioCueEntry> CreateDefaultEntries() => new List<AudioCueEntry>
        {
            new AudioCueEntry(CueKeys.Whistle, null, 0.45f, 1f, 1f, TrainFamily, 2, 0f),
            new AudioCueEntry(CueKeys.Chuff, null, 0.45f, 1f, 1f, TrainFamily, 2, 0f),
            new AudioCueEntry(CueKeys.Clack, null, 0.4f, 1f, 1f, TrainFamily, 2, 0.05f),
            new AudioCueEntry(CueKeys.Brake, null, 0.5f, 1f, 1f, TrainFamily, 2, 0.05f),
            new AudioCueEntry(CueKeys.Home, null, 0.35f, 1f, 1f, TrainFamily, 2, 0f),
            new AudioCueEntry(CueKeys.Mew, null, 0.35f, 0.95f, 1.1f, CatFamily, 2, 0.05f),
            new AudioCueEntry(CueKeys.Mew2, null, 0.35f, 0.95f, 1.1f, CatFamily, 2, 0.05f),
            new AudioCueEntry(CueKeys.Bell, null, 0.5f, 1f, 1f, ResultFamily, 2, 0f),
            new AudioCueEntry(CueKeys.Win, null, 0.55f, 1f, 1f, ResultFamily, 2, 0f),
            new AudioCueEntry(CueKeys.Jam, null, 0.5f, 1f, 1f, ResultFamily, 2, 0f),
            new AudioCueEntry(CueKeys.KeyFly, null, 0.5f, 1f, 1f, LockFamily, 2, 0f),
            new AudioCueEntry(CueKeys.LockOpen, null, 0.5f, 1f, 1f, LockFamily, 2, 0f),
            new AudioCueEntry(CueKeys.LockedTap, null, 0.5f, 1f, 1f, LockFamily, 2, 0.05f),
        };

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void OnValidate()
        {
            var errors = new List<string>();
            if (!Validate(voicePoolSize, entries, errors))
                Debug.LogError($"{name} is invalid: {string.Join(" ", errors)}", this);
        }
    }
}

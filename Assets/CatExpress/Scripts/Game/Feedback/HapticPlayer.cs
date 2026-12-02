using System;
using System.Collections;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
using MoreMountains.FeedbacksForThirdParty;
#endif
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Plays haptic moments through Feel emphasis transients with intensity scaling, patterns, and cooldown throttling.</summary>
    [DisallowMultipleComponent]
    public sealed class HapticPlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("Holds ONE Haptic Emphasis feedback; ClicketyClack replays it on the config's timings and amplitudes.")]
        private MMF_Player clicketyClack;
        [SerializeField, Tooltip("Blocked tap and no room.")]
        private MMF_Player warning;
        [SerializeField, Tooltip("A train joins the loop or station bell used.")]
        private MMF_Player lightClick;
        [SerializeField, Tooltip("A cat hops off.")]
        private MMF_Player soft;
        [SerializeField, Tooltip("A station is done.")]
        private MMF_Player medium;
        [SerializeField, Tooltip("The level is won.")]
        private MMF_Player success;
        [SerializeField, Tooltip("The level is lost.")]
        private MMF_Player failure;

        private FeedbackConfig config;
        private Coroutine pattern;
        private float lastPlayedAt = float.NegativeInfinity;

#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
        private struct EmphasisSlot
        {
            public MMF_NVEmphasis Emphasis;
            public float BaseAmplitude;
        }

        private EmphasisSlot clicketyClackSlot;
        private EmphasisSlot warningSlot;
        private EmphasisSlot lightClickSlot;
        private EmphasisSlot softSlot;
        private EmphasisSlot mediumSlot;
        private EmphasisSlot successSlot;
        private EmphasisSlot failureSlot;
#endif

        private void Awake()
        {
            if (clicketyClack == null || warning == null || lightClick == null || soft == null ||
                medium == null || success == null || failure == null)
                throw new InvalidOperationException("HapticPlayer requires a Feel player for every haptic moment.");

#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
            clicketyClackSlot = CacheEmphasis(clicketyClack, required: true);
            warningSlot = CacheEmphasis(warning, required: false);
            lightClickSlot = CacheEmphasis(lightClick, required: false);
            softSlot = CacheEmphasis(soft, required: false);
            mediumSlot = CacheEmphasis(medium, required: false);
            successSlot = CacheEmphasis(success, required: false);
            failureSlot = CacheEmphasis(failure, required: false);
#endif
        }

        private void OnDisable() => Stop();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <summary>Stops any running pattern and clears the cooldown throttle, for a fresh attempt.</summary>
        public void Stop()
        {
            StopPattern();
            lastPlayedAt = float.NegativeInfinity;
        }

        /// <summary>False when haptics are off, intensity is zero, throttled, or the moment is <see cref="HapticMoment.None"/>.</summary>
        public bool Play(HapticMoment moment)
        {
            if (config == null)
                throw new InvalidOperationException("HapticPlayer was not configured.");

            if (!config.HapticsEnabled || config.HapticIntensityScale <= 0f || moment == HapticMoment.None)
                return false;

            var now = Time.unscaledTime;
            switch (moment)
            {
                case HapticMoment.Warning:
                    return PlayHighPriorityPattern(warning, SlotFor(moment), config.WarningPattern, now);
                case HapticMoment.Success:
                    return PlayHighPriorityPattern(success, SlotFor(moment), config.SuccessPattern, now);
                case HapticMoment.Failure:
                    return PlayHighPriorityPattern(failure, SlotFor(moment), config.FailurePattern, now);
                case HapticMoment.Medium:
                    StopPattern();
                    lastPlayedAt = now;
                    return PlayScaledSingle(medium, SlotFor(moment));
                case HapticMoment.ClicketyClack:
                    if (now - lastPlayedAt < config.HapticMinIntervalSeconds)
                        return false;
                    StopPattern();
                    lastPlayedAt = now;
                    pattern = StartCoroutine(PlayPattern(clicketyClack, SlotFor(moment), config.ClicketyClack));
                    return true;
                case HapticMoment.LightClick:
                case HapticMoment.Soft:
                    if (pattern != null || now - lastPlayedAt < config.HapticMinIntervalSeconds)
                        return false;
                    lastPlayedAt = now;
                    return PlayScaledSingle(PlayerFor(moment), SlotFor(moment));
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment), moment, "No Feel player for this haptic moment.");
            }
        }

        private bool PlayHighPriorityPattern(MMF_Player player, object slot, IReadOnlyList<HapticPulse> pulses, float now)
        {
            StopPattern();
            lastPlayedAt = now;
            pattern = StartCoroutine(PlayPattern(player, slot, pulses));
            return true;
        }

        private void StopPattern()
        {
            if (pattern != null)
            {
                StopCoroutine(pattern);
                pattern = null;
            }
        }

        private MMF_Player PlayerFor(HapticMoment moment)
        {
            switch (moment)
            {
                case HapticMoment.Warning: return warning;
                case HapticMoment.LightClick: return lightClick;
                case HapticMoment.Soft: return soft;
                case HapticMoment.Medium: return medium;
                case HapticMoment.Success: return success;
                case HapticMoment.Failure: return failure;
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment), moment, "No Feel player for this haptic moment.");
            }
        }

        private object SlotFor(HapticMoment moment)
        {
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
            switch (moment)
            {
                case HapticMoment.ClicketyClack: return clicketyClackSlot;
                case HapticMoment.Warning: return warningSlot;
                case HapticMoment.LightClick: return lightClickSlot;
                case HapticMoment.Soft: return softSlot;
                case HapticMoment.Medium: return mediumSlot;
                case HapticMoment.Success: return successSlot;
                case HapticMoment.Failure: return failureSlot;
                default: return default(EmphasisSlot);
            }
#else
            return null;
#endif
        }

        private bool PlayScaledSingle(MMF_Player player, object slot)
        {
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
            var empSlot = (EmphasisSlot)slot;
            if (empSlot.Emphasis != null)
            {
                var amplitude = Mathf.Clamp01(empSlot.BaseAmplitude * config.HapticIntensityScale);
                if (amplitude <= 0f)
                    return false;
                empSlot.Emphasis.MinAmplitude = amplitude;
                empSlot.Emphasis.MaxAmplitude = amplitude;
            }
#endif
            player.PlayFeedbacks();
            return true;
        }

        private IEnumerator PlayPattern(MMF_Player player, object slot, IReadOnlyList<HapticPulse> pulses)
        {
            var elapsed = 0f;
            for (var i = 0; i < pulses.Count; i++)
            {
                var wait = pulses[i].Time - elapsed;
                if (wait > 0f)
                {
                    yield return new WaitForSecondsRealtime(wait);
                    elapsed = pulses[i].Time;
                }

                var amplitude = Mathf.Clamp01(pulses[i].Amplitude * config.HapticIntensityScale);
                if (amplitude > 0f)
                {
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
                    var empSlot = (EmphasisSlot)slot;
                    if (empSlot.Emphasis != null)
                    {
                        empSlot.Emphasis.MinAmplitude = amplitude;
                        empSlot.Emphasis.MaxAmplitude = amplitude;
                    }
#endif
                    lastPlayedAt = Time.unscaledTime;
                    player.PlayFeedbacks();
                }
            }

            pattern = null;
        }

#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
        private static EmphasisSlot CacheEmphasis(MMF_Player player, bool required)
        {
            var emphasis = player.GetFeedbackOfType<MMF_NVEmphasis>();
            if (required && emphasis == null)
                throw new InvalidOperationException("The clickety-clack Feel player needs a Haptic Emphasis feedback.");
            return new EmphasisSlot
            {
                Emphasis = emphasis,
                BaseAmplitude = emphasis != null ? emphasis.MinAmplitude : 0f,
            };
        }
#endif
    }
}

using System;
using System.Collections;
using MoreMountains.Feedbacks;
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
using MoreMountains.FeedbacksForThirdParty;
#endif
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Plays a haptic moment through its Feel player. The clickety-clack replays one emphasis on the config's timings and amplitudes.</summary>
    [DisallowMultipleComponent]
    public sealed class HapticPlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("Holds ONE Haptic Emphasis feedback; the config's pattern replays it, setting its amplitude for each pulse.")]
        private MMF_Player clicketyClack;
        [SerializeField, Tooltip("Blocked tap and no room.")]
        private MMF_Player warning;
        [SerializeField, Tooltip("A train joins the loop.")]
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
#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
        private MMF_NVEmphasis emphasis;
#endif

        private void Awake()
        {
            if (clicketyClack == null || warning == null || lightClick == null || soft == null ||
                medium == null || success == null || failure == null)
                throw new InvalidOperationException("HapticPlayer requires a Feel player for every haptic moment.");

#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
            emphasis = clicketyClack.GetFeedbackOfType<MMF_NVEmphasis>();
            if (emphasis == null)
                throw new InvalidOperationException("The clickety-clack Feel player needs a Haptic Emphasis feedback.");
#endif
        }

        private void OnDisable() => Stop();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <summary>Stops a running pattern, for a new attempt.</summary>
        public void Stop()
        {
            if (pattern != null)
            {
                StopCoroutine(pattern);
                pattern = null;
            }
        }

        /// <summary>False when haptics are off or the moment is <see cref="HapticMoment.None"/>.</summary>
        public bool Play(HapticMoment moment)
        {
            if (config == null)
                throw new InvalidOperationException("HapticPlayer was not configured.");

            if (!config.HapticsEnabled || moment == HapticMoment.None)
                return false;

            if (moment == HapticMoment.ClicketyClack)
            {
                Stop();
                pattern = StartCoroutine(PlayPattern());
                return true;
            }

            var player = PlayerFor(moment);
            player.PlayFeedbacks();
            return true;
        }

        private MMF_Player PlayerFor(HapticMoment moment)
        {
            switch (moment)
            {
                case HapticMoment.Warning:
                    return warning;
                case HapticMoment.LightClick:
                    return lightClick;
                case HapticMoment.Soft:
                    return soft;
                case HapticMoment.Medium:
                    return medium;
                case HapticMoment.Success:
                    return success;
                case HapticMoment.Failure:
                    return failure;
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment), moment, "No Feel player for this haptic moment.");
            }
        }

        private IEnumerator PlayPattern()
        {
            var elapsed = 0f;
            var pulses = config.ClicketyClack;
            for (var i = 0; i < pulses.Count; i++)
            {
                var wait = pulses[i].Time - elapsed;
                if (wait > 0)
                {
                    yield return new WaitForSecondsRealtime(wait);
                    elapsed = pulses[i].Time;
                }

#if MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED
                emphasis.MinAmplitude = pulses[i].Amplitude;
                emphasis.MaxAmplitude = pulses[i].Amplitude;
#endif
                clicketyClack.PlayFeedbacks();
            }

            pattern = null;
        }
    }
}

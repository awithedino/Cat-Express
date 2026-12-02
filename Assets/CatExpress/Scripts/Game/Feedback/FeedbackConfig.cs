using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Feel of the feedback layer: steam, sparkles, bubbles, meter and loop glow, the clickety-clack pattern and the two switches.</summary>
    [CreateAssetMenu(menuName = "CatExpress/Config/Feedback")]
    public sealed class FeedbackConfig : ScriptableObject
    {
        [Header("Switches")]
        [SerializeField, Tooltip("Plays sound cues.")]
        private bool soundEnabled = true;
        [SerializeField, Tooltip("Plays haptic moments.")]
        private bool hapticsEnabled = true;

        [Header("Steam")]
        [SerializeField, Min(0.01f), Tooltip("Shortest seconds between puffs of a moving engine.")]
        private float steamIntervalMin = 0.26f;
        [SerializeField, Min(0.01f), Tooltip("Longest seconds between puffs of a moving engine.")]
        private float steamIntervalMax = 0.34f;
        [SerializeField, Min(0.01f), Tooltip("Seconds a puff drifts and fades.")]
        private float puffLifetime = 0.85f;
        [SerializeField, Min(1), Tooltip("Puffs in the steam burst when a train departs.")]
        private int burstPuffs = 3;
        [SerializeField, Min(0), Tooltip("Seconds between the puffs of a burst. Placeholder: the prototype emits them together.")]
        private float burstSpacing = 0.06f;
        [SerializeField, Min(0.01f), Tooltip("Puff size as a multiple of one car length.")]
        private float puffSizeScale = 0.8f;
        [SerializeField, Min(0), Tooltip("Upward drift of a puff in car lengths per second.")]
        private float puffRiseScale = 0.8f;
        [SerializeField, Min(0), Tooltip("Backward drift of a puff in car lengths per second.")]
        private float puffBackScale = 0.6f;
        [SerializeField, Min(0), Tooltip("Height above the engine where a puff starts, in car lengths. Placeholder.")]
        private float puffHeightScale = 0.3f;

        [Header("Sparkles")]
        [SerializeField, Min(0), Tooltip("Sparkles when a cat lands on its platform.")]
        private int landingSparkles = 2;
        [SerializeField, Min(0), Tooltip("Sparkles when a station is done.")]
        private int stationSparkles = 8;

        [Header("Bubbles")]
        [SerializeField, Min(0.01f), Tooltip("Seconds the 'Toot!' bubble shows on the tapped train.")]
        private float tootBubbleSeconds = 0.9f;
        [SerializeField, Min(0.01f), Tooltip("Seconds the '!' bubble shows on the blocking train.")]
        private float blockerBubbleSeconds = 0.6f;
        [SerializeField, Min(0.01f), Tooltip("Seconds the 'No room!' bubble shows.")]
        private float noRoomBubbleSeconds = 1f;
        [SerializeField, Min(0.01f), Tooltip("Seconds the station sign shows its thanks text (a finished station waits 0.7 s).")]
        private float thanksSignSeconds = 0.7f;
        [SerializeField, Range(0.01f, 1f), Tooltip("Scale a bubble pops in from, relative to full size. Placeholder: the prototype has no pop.")]
        private float bubbleStartScale = 0.6f;
        [SerializeField, Min(0.01f), Tooltip("Seconds a bubble takes to pop in. Placeholder.")]
        private float bubblePopSeconds = 0.12f;
        [SerializeField, Min(0.01f), Tooltip("Seconds a bubble takes to fade out at the end of its time. Placeholder.")]
        private float bubbleFadeSeconds = 0.2f;
        [SerializeField, Tooltip("Text of the bubble on a blocked train.")]
        private string tootText = "Toot!";
        [SerializeField, Tooltip("Text of the bubble on the blocking train.")]
        private string blockerText = "!";
        [SerializeField, Tooltip("Text of the bubble when the loop has no room.")]
        private string noRoomText = "No room!";
        [SerializeField, Tooltip("Text of the sign on a finished station. The GDD's check mark is left out: Lato has no glyph for it; restore it with the M5 font.")]
        private string thanksText = "thanks!";

        [Header("Wiggle")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a full-strength wiggle takes to die out.")]
        private float wiggleSeconds = 0.4f;
        [SerializeField, Range(0, 1), Tooltip("Strength of the blocking train's wiggle relative to the tapped train.")]
        private float blockerWiggleStrength = 0.7f;
        [SerializeField, Min(0), Tooltip("Sideways shake of a full-strength wiggle, in cell widths.")]
        private float wiggleAmplitude = 0.06f;
        [SerializeField, Min(0.01f), Tooltip("Shakes per second.")]
        private float wiggleFrequency = 7.2f;

        [Header("Loop meter and glow")]
        [SerializeField, Min(0.01f), Tooltip("Seconds of one pulse while the loop is full.")]
        private float meterPulsePeriod = 1f;
        [SerializeField, Range(0, 1), Tooltip("Fill fraction above which the loop turns amber. Full turns it red.")]
        private float amberFill = 0.7f;
        [SerializeField, Tooltip("Meter and loop colour while there is room.")]
        private Color greenColor = new Color(0.427f, 0.745f, 0.353f, 1f);
        [SerializeField, Tooltip("Meter and loop colour when nearly full.")]
        private Color amberColor = new Color(0.949f, 0.639f, 0.227f, 1f);
        [SerializeField, Tooltip("Meter and loop colour when full, and the flash colour.")]
        private Color redColor = new Color(0.941f, 0.384f, 0.478f, 1f);
        [SerializeField, Range(0, 1), Tooltip("Loop glow alpha with an empty-looking loop, before the fill term.")]
        private float glowBaseAlpha = 0.18f;
        [SerializeField, Range(0, 1), Tooltip("Loop glow alpha added at full fill, scaled by the fill fraction.")]
        private float glowFillAlpha = 0.4f;
        [SerializeField, Range(0, 1), Tooltip("Loop glow alpha added at the peak of the full-loop pulse.")]
        private float glowPulseAlpha = 0.25f;
        [SerializeField, Range(0, 1), Tooltip("Loop glow alpha at the start of a red flash.")]
        private float flashAlpha = 0.5f;
        [SerializeField, Range(0, 1), Tooltip("Red meter outline alpha while the loop is full, before the pulse.")]
        private float meterOutlineBaseAlpha = 0.4f;
        [SerializeField, Range(0, 1), Tooltip("Red meter outline alpha added at the peak of the full-loop pulse.")]
        private float meterOutlinePulseAlpha = 0.6f;
        [SerializeField, Min(0), Tooltip("Meter flash strength gained over the loop flash, before the limit of 1.")]
        private float meterFlashGain = 1.5f;
        [SerializeField, Range(0, 1), Tooltip("Flash strength right after No room.")]
        private float noRoomFlashStrength = 0.6f;
        [SerializeField, Range(0, 1), Tooltip("Flash strength right after Out of moves.")]
        private float outOfMovesFlashStrength = 1f;
        [SerializeField, Min(0.01f), Tooltip("Flash strength lost per second.")]
        private float flashDecayPerSecond = 0.8f;

        [Header("Haptics")]
        [SerializeField, Range(0f, 1f), Tooltip("Master multiplier applied to every haptic pulse amplitude.")]
        private float hapticIntensityScale = 1f;
        [SerializeField, Min(0f), Tooltip("Minimum unscaled seconds between low-priority haptic ticks to prevent overlapping buzzes.")]
        private float hapticMinIntervalSeconds = 0.065f;
        [SerializeField, Tooltip("Light transients of the clickety-clack, in a rail-joint rhythm. Times ascend.")]
        private List<HapticPulse> clicketyClack = new List<HapticPulse>
        {
            new HapticPulse(0f, 0.24f),
            new HapticPulse(0.085f, 0.15f),
            new HapticPulse(0.21f, 0.10f),
        };
        [SerializeField, Tooltip("Crisp two-tap warning pattern when a tap is blocked or there is no room.")]
        private List<HapticPulse> warningPattern = new List<HapticPulse>
        {
            new HapticPulse(0f, 0.36f),
            new HapticPulse(0.095f, 0.26f),
        };
        [SerializeField, Tooltip("Rising two-pulse celebratory pattern when winning a level.")]
        private List<HapticPulse> successPattern = new List<HapticPulse>
        {
            new HapticPulse(0f, 0.26f),
            new HapticPulse(0.11f, 0.44f),
        };
        [SerializeField, Tooltip("Settling two-pulse thud when out of moves.")]
        private List<HapticPulse> failurePattern = new List<HapticPulse>
        {
            new HapticPulse(0f, 0.38f),
            new HapticPulse(0.14f, 0.24f),
        };

        public bool SoundEnabled => soundEnabled;
        public bool HapticsEnabled => hapticsEnabled;
        public float SteamIntervalMin => steamIntervalMin;
        public float SteamIntervalMax => steamIntervalMax;
        public float PuffLifetime => puffLifetime;
        public int BurstPuffs => burstPuffs;
        public float BurstSpacing => burstSpacing;
        public float PuffSizeScale => puffSizeScale;
        public float PuffRiseScale => puffRiseScale;
        public float PuffBackScale => puffBackScale;
        public float PuffHeightScale => puffHeightScale;
        public int LandingSparkles => landingSparkles;
        public int StationSparkles => stationSparkles;
        public float TootBubbleSeconds => tootBubbleSeconds;
        public float BlockerBubbleSeconds => blockerBubbleSeconds;
        public float NoRoomBubbleSeconds => noRoomBubbleSeconds;
        public float ThanksSignSeconds => thanksSignSeconds;
        public float BubbleStartScale => bubbleStartScale;
        public float BubblePopSeconds => bubblePopSeconds;
        public float BubbleFadeSeconds => bubbleFadeSeconds;
        public string TootText => tootText;
        public string BlockerText => blockerText;
        public string NoRoomText => noRoomText;
        public string ThanksText => thanksText;
        public float WiggleSeconds => wiggleSeconds;
        public float BlockerWiggleStrength => blockerWiggleStrength;
        public float WiggleAmplitude => wiggleAmplitude;
        public float WiggleFrequency => wiggleFrequency;
        public float MeterPulsePeriod => meterPulsePeriod;
        public float AmberFill => amberFill;
        public Color GreenColor => greenColor;
        public Color AmberColor => amberColor;
        public Color RedColor => redColor;
        public float GlowBaseAlpha => glowBaseAlpha;
        public float GlowFillAlpha => glowFillAlpha;
        public float GlowPulseAlpha => glowPulseAlpha;
        public float FlashAlpha => flashAlpha;
        public float MeterOutlineBaseAlpha => meterOutlineBaseAlpha;
        public float MeterOutlinePulseAlpha => meterOutlinePulseAlpha;
        public float MeterFlashGain => meterFlashGain;
        public float NoRoomFlashStrength => noRoomFlashStrength;
        public float OutOfMovesFlashStrength => outOfMovesFlashStrength;
        public float FlashDecayPerSecond => flashDecayPerSecond;
        public float HapticIntensityScale => hapticIntensityScale;
        public float HapticMinIntervalSeconds => hapticMinIntervalSeconds;
        public IReadOnlyList<HapticPulse> ClicketyClack => clicketyClack;
        public IReadOnlyList<HapticPulse> WarningPattern => warningPattern;
        public IReadOnlyList<HapticPulse> SuccessPattern => successPattern;
        public IReadOnlyList<HapticPulse> FailurePattern => failurePattern;

        public bool IsValid => Validate(null);

        /// <summary>Checks every range and cross-field rule. Writes one line per problem to <paramref name="errors"/> when it is not null.</summary>
        public bool Validate(List<string> errors)
        {
            var ok = true;
            void Fail(string message)
            {
                ok = false;
                errors?.Add(message);
            }

            bool Positive(float value) => IsFinite(value) && value > 0;
            bool Unit(float value) => IsFinite(value) && value >= 0 && value <= 1;

            if (!Positive(steamIntervalMin) || !Positive(steamIntervalMax) || steamIntervalMin > steamIntervalMax)
                Fail("Steam interval needs 0 < min <= max.");
            if (!Positive(puffLifetime))
                Fail("Puff lifetime must be positive.");
            if (burstPuffs < 1)
                Fail("The burst needs at least 1 puff.");
            if (!IsFinite(burstSpacing) || burstSpacing < 0)
                Fail("Burst spacing cannot be negative.");
            if (!Positive(puffSizeScale) || !IsFinite(puffRiseScale) || puffRiseScale < 0 || !IsFinite(puffBackScale) || puffBackScale < 0
                || !IsFinite(puffHeightScale) || puffHeightScale < 0)
                Fail("Puff size must be positive and the drifts and height cannot be negative.");
            if (landingSparkles < 0 || stationSparkles < 0)
                Fail("Sparkle counts cannot be negative.");
            if (!Positive(tootBubbleSeconds) || !Positive(blockerBubbleSeconds) || !Positive(noRoomBubbleSeconds) || !Positive(thanksSignSeconds))
                Fail("Bubble and sign durations must be positive.");
            if (!Positive(bubblePopSeconds) || !Positive(bubbleFadeSeconds))
                Fail("Bubble pop and fade seconds must be positive.");
            if (!IsFinite(bubbleStartScale) || bubbleStartScale <= 0 || bubbleStartScale > 1)
                Fail("Bubble start scale must be above 0 and at most 1.");
            if (string.IsNullOrWhiteSpace(tootText) || string.IsNullOrWhiteSpace(blockerText) ||
                string.IsNullOrWhiteSpace(noRoomText) || string.IsNullOrWhiteSpace(thanksText))
                Fail("Bubble and sign texts cannot be empty.");
            if (!Positive(wiggleSeconds) || !Positive(wiggleFrequency) || !IsFinite(wiggleAmplitude) || wiggleAmplitude < 0 || !Unit(blockerWiggleStrength))
                Fail("Wiggle needs positive seconds and frequency, a non-negative amplitude and a blocker strength from 0 to 1.");
            if (!Positive(meterPulsePeriod))
                Fail("Meter pulse period must be positive.");
            if (!Unit(amberFill))
                Fail("Amber fill must be from 0 to 1.");
            if (!Unit(glowBaseAlpha) || !Unit(glowFillAlpha) || !Unit(glowPulseAlpha) || !Unit(flashAlpha))
                Fail("Glow and flash alphas must be from 0 to 1.");
            if (!Unit(meterOutlineBaseAlpha) || !Unit(meterOutlinePulseAlpha) || !IsFinite(meterFlashGain) || meterFlashGain < 0)
                Fail("Meter outline alphas must be from 0 to 1 and the flash gain cannot be negative.");
            if (!Unit(noRoomFlashStrength) || !Unit(outOfMovesFlashStrength) || !Positive(flashDecayPerSecond))
                Fail("Flash strengths must be from 0 to 1 and the decay positive.");
            if (!Unit(hapticIntensityScale) || !IsFinite(hapticMinIntervalSeconds) || hapticMinIntervalSeconds < 0f)
                Fail("Haptic intensity scale must be from 0 to 1 and the minimum interval cannot be negative.");

            ValidatePattern(clicketyClack, "Clickety-clack pulse ", "The clickety-clack needs at least one pulse.", Fail);
            ValidatePattern(warningPattern, "Warning pulse ", "Warning pattern needs at least one pulse.", Fail);
            ValidatePattern(successPattern, "Success pulse ", "Success pattern needs at least one pulse.", Fail);
            ValidatePattern(failurePattern, "Failure pulse ", "Failure pattern needs at least one pulse.", Fail);

            return ok;
        }

        private static void ValidatePattern(IReadOnlyList<HapticPulse> pulses, string pulsePrefix, string emptyMessage, System.Action<string> fail)
        {
            if (pulses == null || pulses.Count == 0)
            {
                fail(emptyMessage);
                return;
            }

            var previous = -1f;
            for (var i = 0; i < pulses.Count; i++)
            {
                var pulse = pulses[i];
                if (!IsFinite(pulse.Time) || pulse.Time < 0f || pulse.Time < previous)
                    fail(pulsePrefix + i + " needs a time that does not go back.");
                else
                    previous = pulse.Time;

                if (!IsFinite(pulse.Amplitude) || pulse.Amplitude < 0f || pulse.Amplitude > 1f)
                    fail(pulsePrefix + i + " needs an amplitude from 0 to 1.");
            }
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void OnValidate()
        {
            var errors = new List<string>();
            if (!Validate(errors))
                Debug.LogError($"{name} is invalid: {string.Join(" ", errors)}", this);
        }
    }
}

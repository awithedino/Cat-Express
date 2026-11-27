using CatExpress.Core.Flow;
using UnityEngine;
using UnityEngine.Serialization;

namespace CatExpress.Game
{
    /// <summary>Stores tutorial text, timing and view tuning.</summary>
    [CreateAssetMenu(menuName = "CatExpress/Tutorial/Settings")]
    public sealed class TutorialSettings : ScriptableObject
    {
        [SerializeField, Tooltip("Line shown while asking the player to dispatch the first train.")]
        private string tapTrainText = "Tap the train to send it to the loop!";
        [SerializeField, Tooltip("Loop-limit line passed to string.Format. Use {0} for the capacity and double any literal braces.")]
        private string loopLimitText = "The loop only holds {0} trains. Don't let it fill up!";
        [SerializeField, Tooltip("Line shown while asking the player to dispatch the last train.")]
        private string tapLastTrainText = "Now tap the last train!";
        [SerializeField, Tooltip("Line shown when the last train reaches the loop.")]
        private string goodJobText = "Good Job!";
        [SerializeField, Tooltip("Hint shown when a tutorial step waits for confirmation.")]
        private string hintText = "Tap to continue";
        [SerializeField, Min(0), Tooltip("Unscaled seconds before showing the continue hint.")]
        private float hintDelaySeconds = 2f;
        [SerializeField, Min(0), Tooltip("Unscaled seconds to hold the Good Job line.")]
        private float goodJobSeconds = 2.2f;
        [SerializeField, Min(0), Tooltip("Unscaled seconds to fade the bubble or hint.")]
        private float bubbleFadeSeconds = 0.2f;
        [FormerlySerializedAs("bubbleCenterY")]
        [SerializeField, Range(0, 1), Tooltip("First-train bubble centre. 0 is the bottom of the safe area and 1 is the top.")]
        private float tapTrainBubbleCenterY = 0.56f;
        [SerializeField, Range(0, 1), Tooltip("Loop-limit bubble centre. 0 is the bottom of the safe area and 1 is the top.")]
        private float loopLimitBubbleCenterY = 0.56f;
        [SerializeField, Range(0, 1), Tooltip("Last-train bubble centre. 0 is the bottom of the safe area and 1 is the top.")]
        private float tapLastTrainBubbleCenterY = 0.56f;
        [SerializeField, Range(0, 1), Tooltip("Good Job bubble centre. 0 is the bottom of the safe area and 1 is the top.")]
        private float goodJobBubbleCenterY = 0.56f;
        [SerializeField, Tooltip("Colour and opacity of the dim over the screen.")]
        private Color dimColor = new Color(0f, 0f, 0f, 0.7f);
        [SerializeField, Min(0), Tooltip("Unscaled seconds to fade the dim.")]
        private float dimFadeSeconds = 0.25f;
        [SerializeField, Min(0), Tooltip("Extra space on each side of a spotlight hole, in canvas units.")]
        private float holePadding = 12f;
        [SerializeField, Min(0), Tooltip("Width of the soft edge inside a spotlight hole, in canvas units.")]
        private float holeFeather = 6f;
        [SerializeField, Min(0), Tooltip("Radius of a spotlight hole's rounded corners, in canvas units.")]
        private float holeCornerRadius = 14f;
        [SerializeField, Min(0), Tooltip("Distance the hand bobs down, in canvas units.")]
        private float handBobDistance = 8f;
        [SerializeField, Min(0), Tooltip("Unscaled seconds for one direction of the hand bob.")]
        private float handBobSeconds = 0.45f;

        public string TapTrainText => tapTrainText;
        public string LoopLimitText => loopLimitText;
        public string TapLastTrainText => tapLastTrainText;
        public string GoodJobText => goodJobText;
        public string HintText => hintText;
        public float HintDelaySeconds => hintDelaySeconds;
        public float GoodJobSeconds => goodJobSeconds;
        public float BubbleFadeSeconds => bubbleFadeSeconds;
        public float BubbleCenterY(TutorialStep step) => step switch
        {
            TutorialStep.LoopLimit => loopLimitBubbleCenterY,
            TutorialStep.TapLastTrain => tapLastTrainBubbleCenterY,
            TutorialStep.GoodJob => goodJobBubbleCenterY,
            _ => tapTrainBubbleCenterY
        };
        public Color DimColor => dimColor;
        public float DimFadeSeconds => dimFadeSeconds;
        public float HolePadding => holePadding;
        public float HoleFeather => holeFeather;
        public float HoleCornerRadius => holeCornerRadius;
        public float HandBobDistance => handBobDistance;
        public float HandBobSeconds => handBobSeconds;

        private void OnValidate()
        {
            hintDelaySeconds = Mathf.Max(0f, hintDelaySeconds);
            goodJobSeconds = Mathf.Max(0f, goodJobSeconds);
            bubbleFadeSeconds = Mathf.Max(0f, bubbleFadeSeconds);
            tapTrainBubbleCenterY = Mathf.Clamp01(tapTrainBubbleCenterY);
            loopLimitBubbleCenterY = Mathf.Clamp01(loopLimitBubbleCenterY);
            tapLastTrainBubbleCenterY = Mathf.Clamp01(tapLastTrainBubbleCenterY);
            goodJobBubbleCenterY = Mathf.Clamp01(goodJobBubbleCenterY);
            dimColor.a = Mathf.Clamp01(dimColor.a);
            dimFadeSeconds = Mathf.Max(0f, dimFadeSeconds);
            holePadding = Mathf.Max(0f, holePadding);
            holeFeather = Mathf.Max(0f, holeFeather);
            holeCornerRadius = Mathf.Max(0f, holeCornerRadius);
            handBobDistance = Mathf.Max(0f, handBobDistance);
            handBobSeconds = Mathf.Max(0f, handBobSeconds);
        }
    }
}

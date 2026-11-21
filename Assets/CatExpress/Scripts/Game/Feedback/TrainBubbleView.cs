using System;
using TMPro;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// One pooled bubble on the Overlay canvas. The root is positioned only; the pop (scale) and the fade act on the inner Visual.
    /// Raycast Target is off on its graphics.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainBubbleView : MonoBehaviour
    {
        [SerializeField, Tooltip("Inner RectTransform that holds the bubble graphics and text, stretched to fill the root. Scaled for the pop.")]
        private RectTransform visual;
        [SerializeField, Tooltip("CanvasGroup on the Visual, faded at the end of the bubble's time.")]
        private CanvasGroup group;
        [SerializeField, Tooltip("Bubble text, under the Visual.")]
        private TMP_Text label;
        [SerializeField, Tooltip("Canvas units from the projected anchor to the bubble centre.")]
        private Vector2 anchorOffset = new Vector2(0f, 90f);

        /// <summary>The root: placed by <see cref="TrainBubbles"/>, never scaled or faded.</summary>
        public RectTransform Rect { get; private set; }

        public RectTransform Visual => visual;

        public CanvasGroup Group => group;

        public Vector2 AnchorOffset => anchorOffset;

        private void Awake()
        {
            if (visual == null || group == null || label == null)
                throw new InvalidOperationException("TrainBubbleView requires the visual, its canvas group and a text label.");

            Rect = (RectTransform)transform;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public void SetText(string text) => label.text = text;
    }
}

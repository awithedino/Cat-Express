using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One slot of the main menu's nav bar. Selected: the highlight shows, the icon rises and grows, and the slot takes a wider share of the bar.</summary>
    public sealed class NavItem : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] LayoutElement layoutElement;
        [SerializeField] GameObject highlight;
        [Tooltip("The icon moves and scales; it is a child of this slot, never of the layout group, so the tween does not fight the layout.")]
        [SerializeField] RectTransform icon;
        [Header("Selected look")]
        [SerializeField] float iconRise = 50f;
        [SerializeField] float iconScale = 1.1f;
        [SerializeField, Min(0f)] float seconds = 0.2f;
        [Tooltip("Share of the bar's width this slot takes while selected; a slot that is not selected takes 1.")]
        [SerializeField, Min(1f)] float selectedWidth = 1.5f;

        float _restY;
        bool _ready;
        Tween _tween;

        public void Setup(Action onPress)
        {
            UiParts.Need(button, this, nameof(button)).onClick.AddListener(() => onPress());
            UiParts.Need(layoutElement, this, nameof(layoutElement));
            UiParts.Need(highlight, this, nameof(highlight));
            UiParts.Need(icon, this, nameof(icon));
            _restY = icon.anchoredPosition.y;
            _ready = true;
        }

        public void SetSelected(bool selected, bool instant)
        {
            if (!_ready) throw new InvalidOperationException(name + " (NavItem): Setup was not called.");
            highlight.SetActive(selected);
            float y = selected ? _restY + iconRise : _restY, scale = selected ? iconScale : 1f, width = selected ? selectedWidth : 1f;
            _tween?.Kill();
            if (instant || seconds <= 0f)
            {
                icon.anchoredPosition = new Vector2(icon.anchoredPosition.x, y);
                icon.localScale = Vector3.one * scale;
                layoutElement.flexibleWidth = width;
                return;
            }
            float fromY = icon.anchoredPosition.y, fromScale = icon.localScale.x, fromWidth = layoutElement.flexibleWidth, x = icon.anchoredPosition.x;
            _tween = DOVirtual.Float(0f, 1f, seconds, k =>
            {
                icon.anchoredPosition = new Vector2(x, Mathf.LerpUnclamped(fromY, y, k));
                icon.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, scale, k);
                layoutElement.flexibleWidth = Mathf.LerpUnclamped(fromWidth, width, k);
            }).SetEase(selected ? Ease.OutBack : Ease.OutCubic).SetUpdate(true);
        }

        void OnDestroy() => _tween?.Kill();
    }
}

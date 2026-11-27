using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatExpress.Game
{
    /// <summary>Shows one tutorial line with Mochi, an optional hint and a click to dismiss.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiBubbleView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField, Tooltip("CanvasGroup controlling visibility and pointer input for the bubble.")]
        private CanvasGroup group;
        [SerializeField, Tooltip("Main dialogue label.")]
        private TMP_Text text;
        [SerializeField, Tooltip("Tap to continue label below the bubble.")]
        private TMP_Text hint;
        [SerializeField, Tooltip("Mochi avatar bound to the scene's stage by the tutorial director.")]
        private MochiAvatarView avatar;
        [SerializeField, Tooltip("RectTransform of the whole bubble panel used for safe-area placement.")]
        private RectTransform placement;
        [SerializeField, Tooltip("Bubble text and fade settings.")]
        private TutorialSettings settings;

        private readonly Vector3[] corners = new Vector3[4];
        private Tween bubbleFade;
        private Tween hintFade;
        private bool hintVisible;

        public event Action Tapped;
        public bool IsVisible { get; private set; }
        internal bool IsFullyHidden => group.alpha == 0f;

        public void Bind(MochiStage stage) => avatar.Bind(stage);

        private void Awake()
        {
            if (group == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(group)}.");
            if (text == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(text)}.");
            if (hint == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(hint)}.");
            if (avatar == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(avatar)}.");
            if (placement == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(placement)}.");
            if (settings == null) throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires {nameof(settings)}.");

            group.alpha = 0f;
            SetRaycasts(false);
            hint.text = settings.HintText;
            ClearHint();
        }

        public void Show(string line, bool pointUp) =>
            Present(line, pointUp ? MochiAction.TalkPointUpRight : MochiAction.TalkPointDownRight);

        public void ShowProud(string line) => Present(line, MochiAction.ToastProudHands);

        public void SetText(string line) => text.text = line;

        public void HideText()
        {
            if (IsVisible)
                Dismiss(releaseAvatar: false);
        }

        public void Hide() => Dismiss(releaseAvatar: true);

        public void SetHint(bool visible)
        {
            if (hintVisible == visible)
                return;

            hintVisible = visible;
            hintFade?.Kill();
            hintFade = null;
            if (visible)
                hint.gameObject.SetActive(true);

            var alpha = visible ? 1f : 0f;
            var duration = FadeSeconds;
            if (duration <= 0f || hint.alpha == alpha)
            {
                hint.alpha = alpha;
                hint.gameObject.SetActive(visible);
                return;
            }

            hintFade = DOTween.To(() => hint.alpha, value => hint.alpha = value, alpha, duration)
                .SetUpdate(true).OnComplete(() => hint.gameObject.SetActive(visible));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsVisible && isActiveAndEnabled)
                Tapped?.Invoke();
        }

        public float ScreenYForFraction(float centerY01)
        {
            var safe = Screen.safeArea;
            return Mathf.Lerp(safe.yMin, safe.yMax, Mathf.Clamp01(centerY01));
        }

        public void PlaceAtScreenFraction(float centerY01)
        {
            gameObject.SetActive(true);
            if (!(placement.parent is RectTransform parent))
                throw new InvalidOperationException($"{nameof(MochiBubbleView)} requires a parent RectTransform for {nameof(placement)}.");

            Canvas.ForceUpdateCanvases();
            var safe = Screen.safeArea;
            var panel = ScreenBounds(placement);
            var hintBounds = ScreenBounds(hint.rectTransform);
            var min = Vector2.Min(panel.min, hintBounds.min);
            var max = Vector2.Max(panel.max, hintBounds.max);
            var center = new Vector2(safe.center.x, ScreenYForFraction(centerY01));
            var desiredOffset = center - panel.center;
            var offset = new Vector2(
                ClampOffset(desiredOffset.x, safe.xMin - min.x, safe.xMax - max.x),
                ClampOffset(desiredOffset.y, safe.yMin - min.y, safe.yMax - max.y));
            var pivot = RectTransformUtility.WorldToScreenPoint(null, placement.position);
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, pivot + offset, null, out var worldPoint))
                placement.position = worldPoint;
        }

        private float FadeSeconds => AppFlow.ReducedMotion ? 0f : settings.BubbleFadeSeconds;

        private void Present(string line, MochiAction action)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            avatar.Show(action);
            SetText(line);
            ClearHint();
            IsVisible = true;
            SetRaycasts(true);
            FadeBubble(1f);
        }

        private void Dismiss(bool releaseAvatar)
        {
            IsVisible = false;
            SetRaycasts(false);
            FadeBubble(0f, () =>
            {
                ClearHint();
                if (releaseAvatar)
                    gameObject.SetActive(false);
            });
        }

        private void FadeBubble(float alpha, TweenCallback complete = null)
        {
            bubbleFade?.Kill();
            bubbleFade = null;
            var duration = FadeSeconds;
            if (duration <= 0f || group.alpha == alpha)
            {
                group.alpha = alpha;
                complete?.Invoke();
                return;
            }

            bubbleFade = group.DOFade(alpha, duration).SetUpdate(true).OnComplete(complete);
        }

        private void SetRaycasts(bool visible)
        {
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        private void ClearHint()
        {
            hintVisible = false;
            hintFade?.Kill();
            hintFade = null;
            if (hint != null)
            {
                hint.alpha = 0f;
                hint.gameObject.SetActive(false);
            }
        }

        private Rect ScreenBounds(RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = min;
            for (var i = 1; i < corners.Length; i++)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static float ClampOffset(float offset, float min, float max) =>
            min <= max ? Mathf.Clamp(offset, min, max) : (min + max) * 0.5f;

        private void OnDisable()
        {
            bubbleFade?.Kill();
            bubbleFade = null;
            IsVisible = false;
            if (group != null)
            {
                group.alpha = 0f;
                SetRaycasts(false);
            }
            ClearHint();
            if (avatar != null)
                avatar.Hide();
        }
    }
}

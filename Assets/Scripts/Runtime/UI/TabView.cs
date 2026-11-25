using DG.Tweening;
using UnityEngine;

namespace SandDrop
{
    /// <summary>One tab of the main menu: shown with a short fade, hidden at once.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TabView : MonoBehaviour
    {
        [SerializeField, Min(0f)] float fadeSeconds = 0.2f;

        CanvasGroup _group;
        Tween _tween;

        CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        public void Show(bool instant)
        {
            _tween?.Kill();
            gameObject.SetActive(true);
            if (instant || fadeSeconds <= 0f) { Group.alpha = 1f; return; }
            Group.alpha = 0f;
            _tween = DOTween.To(() => Group.alpha, a => Group.alpha = a, 1f, fadeSeconds).SetUpdate(true);
        }

        public void Hide()
        {
            _tween?.Kill();
            gameObject.SetActive(false);
        }

        void OnDestroy() => _tween?.Kill();
    }
}

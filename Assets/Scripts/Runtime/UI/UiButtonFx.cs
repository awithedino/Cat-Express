using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SandDrop
{
    /// <summary>Press feedback for any UI button: it shrinks a little while held and springs back on release.</summary>
    public sealed class UiButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] float pressedScale = 0.93f;

        Vector3 _rest = Vector3.one;
        bool _restKnown;
        Tween _tween;

        void Awake() => RememberRest();

        void RememberRest()
        {
            if (_restKnown) return;
            _rest = transform.localScale;
            _restKnown = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Animate(_rest * pressedScale, 0.06f, Ease.OutQuad);
        }
        public void OnPointerUp(PointerEventData eventData) => Animate(_rest, 0.14f, Ease.OutBack);
        public void OnPointerExit(PointerEventData eventData) => Animate(_rest, 0.1f, Ease.OutQuad);

        void Animate(Vector3 target, float seconds, Ease ease)
        {
            RememberRest();
            _tween?.Kill();
            _tween = transform.DOScale(target, seconds).SetEase(ease).SetUpdate(true);
        }

        void OnDisable()
        {
            _tween?.Kill();
            if (_restKnown) transform.localScale = _rest;
        }
    }
}

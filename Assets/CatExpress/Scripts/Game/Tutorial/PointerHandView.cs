using System;
using DG.Tweening;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Places the tutorial fingertip over a screen point while its artwork bobs independently.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class PointerHandView : MonoBehaviour
    {
        [SerializeField, Tooltip("Bobbing child with the hand artwork. Its authored position aligns the fingertip with the root.")]
        private RectTransform visual;
        [SerializeField, Tooltip("Hand bob distance and timing.")]
        private TutorialSettings settings;

        private RectTransform root;
        private Vector2 restPosition;
        private Tween bob;
        private bool showing;

        private void Awake()
        {
            if (visual == null) throw new InvalidOperationException($"{nameof(PointerHandView)} requires {nameof(visual)}.");
            if (settings == null) throw new InvalidOperationException($"{nameof(PointerHandView)} requires {nameof(settings)}.");

            root = (RectTransform)transform;
            restPosition = visual.anchoredPosition;
            visual.gameObject.SetActive(false);
        }

        public void Show(Vector2 screenPoint)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            Move(screenPoint);
            showing = true;
            visual.gameObject.SetActive(true);
            UpdateBob();
        }

        public void Move(Vector2 screenPoint)
        {
            if (!(root.parent is RectTransform parent))
                throw new InvalidOperationException($"{nameof(PointerHandView)} requires a parent RectTransform.");

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screenPoint, null, out var worldPoint))
                root.position = worldPoint;
        }

        public void Hide()
        {
            showing = false;
            StopBob();
            if (visual != null)
                visual.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (showing)
                UpdateBob();
        }

        private void UpdateBob()
        {
            if (AppFlow.ReducedMotion || settings.HandBobDistance <= 0f || settings.HandBobSeconds <= 0f)
            {
                if (bob != null)
                    StopBob();
            }
            else if (bob == null)
            {
                bob = visual.DOAnchorPosY(restPosition.y - settings.HandBobDistance, settings.HandBobSeconds)
                    .SetTarget(visual).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
            }
        }

        private void StopBob()
        {
            bob?.Kill();
            bob = null;
            if (visual != null)
                visual.anchoredPosition = restPosition;
        }

        private void OnDisable() => Hide();
    }
}

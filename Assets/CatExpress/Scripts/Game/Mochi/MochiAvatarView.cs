using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Displays Mochi in a UI RawImage via an illustrated 2D pose set or legacy 3D stage fallback.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiAvatarView : MonoBehaviour
    {
        [SerializeField, Tooltip("RawImage that displays Mochi.")]
        private RawImage image;
        [SerializeField, Tooltip("Optional 2D pose set. When assigned, renders static illustrated poses with unscaled DOTween motion instead of the 3D stage.")]
        private MochiPoseSet poseSet;
        [SerializeField, Tooltip("Fallback shared 3D scene stage when poseSet is unassigned. Use Bind to assign at runtime.")]
        private MochiStage stage;
        [SerializeField, Tooltip("Action used by the parameterless Show call.")]
        private MochiAction defaultAction = MochiAction.TalkPointUpRight;
        [SerializeField, Min(64), Tooltip("Width and height of the fallback 3D render texture in pixels.")]
        private int textureSize = 512;
        [SerializeField, Tooltip("Frame the entire character for a result portrait.")]
        private bool fullBody;

        private Sequence motionSequence;
        private bool baseTransformCaptured;
        private Vector2 baseAnchoredPosition;
        private Vector3 baseLocalScale;
        private Quaternion baseLocalRotation;

        private void Awake() => ClearImage();

        private void OnDisable() => Hide();

        private void OnDestroy() => KillMotion();

        public void Bind(MochiStage value)
        {
            if (stage != null && stage != value)
                stage.Hide(this);

            stage = value;
        }

        public void Show() => Show(defaultAction);

        public void Show(MochiAction action)
        {
            RequireReferences();
            gameObject.SetActive(true);

            if (poseSet != null)
            {
                if (stage != null)
                    stage.Hide(this);

                Texture2D poseTexture = poseSet.GetTexture(action);
                if (poseTexture == null)
                    throw new InvalidOperationException($"{nameof(MochiAvatarView)} on {name} has no 2D texture for {action} in {poseSet.name}.");

                image.texture = poseTexture;
                image.uvRect = fullBody ? new Rect(0f, 0f, 1f, 1f) : poseSet.PortraitUvRect;
                image.enabled = true;
                image.gameObject.SetActive(true);
                PlayMotion(action);
                return;
            }

            StopMotion();
            stage.Show(action, textureSize, this, fullBody);
            image.texture = stage.Texture;
            image.uvRect = new Rect(0f, 0f, 1f, 1f);
            image.enabled = true;
            image.gameObject.SetActive(true);
        }

        public void Hide()
        {
            StopMotion();

            if (stage != null)
                stage.Hide(this);

            ClearImage();
        }

        internal void ClearImage()
        {
            if (image == null)
                return;

            image.enabled = false;
            image.texture = null;
            image.gameObject.SetActive(false);
        }

        private void RequireReferences()
        {
            if (image == null)
                throw new InvalidOperationException($"{nameof(MochiAvatarView)} on {name} requires {nameof(image)}.");
            if (poseSet == null && stage == null)
                throw new InvalidOperationException($"{nameof(MochiAvatarView)} on {name} requires either {nameof(poseSet)} or {nameof(stage)}.");
        }

        private void CaptureBaseTransformIfNeeded()
        {
            if (baseTransformCaptured || image == null)
                return;

            RectTransform rt = image.rectTransform;
            baseAnchoredPosition = rt.anchoredPosition;
            baseLocalScale = rt.localScale;
            baseLocalRotation = rt.localRotation;
            baseTransformCaptured = true;
        }

        private void PlayMotion(MochiAction action)
        {
            StopMotion();

            if (image == null || AppFlow.ReducedMotion)
                return;

            CaptureBaseTransformIfNeeded();
            RectTransform rt = image.rectTransform;

            switch (action)
            {
                case MochiAction.WinPaperPopper:
                    rt.localScale = baseLocalScale * 0.86f;
                    motionSequence = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOScale(baseLocalScale * 1.07f, 0.2f).SetEase(Ease.OutBack))
                        .Append(rt.DOScale(baseLocalScale, 0.14f).SetEase(Ease.OutQuad))
                        .AppendCallback(() => StartWinLoop(rt));
                    break;

                case MochiAction.LoseSitAndCry:
                    rt.anchoredPosition = baseAnchoredPosition + new Vector2(0f, 6f);
                    rt.localScale = baseLocalScale * 1.03f;
                    motionSequence = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOAnchorPos(baseAnchoredPosition + new Vector2(0f, -4f), 0.24f).SetEase(Ease.OutQuad))
                        .Join(rt.DOScale(baseLocalScale * 0.97f, 0.24f).SetEase(Ease.OutQuad))
                        .AppendCallback(() => StartCryLoop(rt));
                    break;

                case MochiAction.ReviveCoverMouth:
                    rt.localScale = baseLocalScale * 0.9f;
                    motionSequence = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOScale(baseLocalScale * 1.04f, 0.18f).SetEase(Ease.OutBack))
                        .Join(rt.DOAnchorPosY(baseAnchoredPosition.y + 6f, 0.18f).SetEase(Ease.OutQuad))
                        .Append(rt.DOScale(baseLocalScale, 0.16f).SetEase(Ease.OutQuad))
                        .Join(rt.DOAnchorPosY(baseAnchoredPosition.y, 0.16f).SetEase(Ease.InQuad))
                        .AppendCallback(() => StartReviveLoop(rt));
                    break;

                case MochiAction.ToastProudHands:
                    rt.localScale = baseLocalScale * 0.88f;
                    motionSequence = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOScale(baseLocalScale * 1.05f, 0.2f).SetEase(Ease.OutBack))
                        .Append(rt.DOScale(baseLocalScale, 0.14f).SetEase(Ease.OutQuad))
                        .AppendCallback(() => StartGentleBobLoop(rt, 4f, 1.8f, 1.25f));
                    break;

                case MochiAction.TalkPointUpRight:
                case MochiAction.TalkPointDownRight:
                default:
                    rt.localScale = baseLocalScale * 0.92f;
                    motionSequence = DOTween.Sequence().SetUpdate(true)
                        .Append(rt.DOScale(baseLocalScale, 0.2f).SetEase(Ease.OutBack))
                        .AppendCallback(() => StartGentleBobLoop(rt, 4.5f, 1.6f, 1.35f));
                    break;
            }
        }

        private void StartWinLoop(RectTransform rt)
        {
            if (rt == null || !gameObject.activeInHierarchy)
                return;

            motionSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Yoyo)
                .Append(rt.DOAnchorPosY(baseAnchoredPosition.y + 7f, 0.45f).SetEase(Ease.InOutSine))
                .Join(rt.DOLocalRotate(new Vector3(0f, 0f, 2.4f), 0.45f).SetEase(Ease.InOutSine));
        }

        private void StartCryLoop(RectTransform rt)
        {
            if (rt == null || !gameObject.activeInHierarchy)
                return;

            motionSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Yoyo)
                .Append(rt.DOAnchorPosY(baseAnchoredPosition.y - 7f, 0.9f).SetEase(Ease.InOutSine))
                .Join(rt.DOLocalRotate(new Vector3(0f, 0f, -1.5f), 0.9f).SetEase(Ease.InOutSine));
        }

        private void StartReviveLoop(RectTransform rt)
        {
            if (rt == null || !gameObject.activeInHierarchy)
                return;

            motionSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Yoyo)
                .Append(rt.DOAnchorPosY(baseAnchoredPosition.y + 5f, 0.6f).SetEase(Ease.InOutSine))
                .Join(rt.DOLocalRotate(new Vector3(0f, 0f, 2f), 0.6f).SetEase(Ease.InOutSine));
        }

        private void StartGentleBobLoop(RectTransform rt, float bobPixels, float tiltDegrees, float halfPeriod)
        {
            if (rt == null || !gameObject.activeInHierarchy)
                return;

            motionSequence = DOTween.Sequence().SetUpdate(true).SetLoops(-1, LoopType.Yoyo)
                .Append(rt.DOAnchorPosY(baseAnchoredPosition.y + bobPixels, halfPeriod).SetEase(Ease.InOutSine))
                .Join(rt.DOLocalRotate(new Vector3(0f, 0f, tiltDegrees), halfPeriod).SetEase(Ease.InOutSine));
        }

        private void StopMotion()
        {
            KillMotion();

            if (!baseTransformCaptured || image == null)
                return;

            RectTransform rt = image.rectTransform;
            rt.anchoredPosition = baseAnchoredPosition;
            rt.localScale = baseLocalScale;
            rt.localRotation = baseLocalRotation;
        }

        private void KillMotion()
        {
            if (motionSequence != null)
            {
                motionSequence.Kill();
                motionSequence = null;
            }
        }
    }
}


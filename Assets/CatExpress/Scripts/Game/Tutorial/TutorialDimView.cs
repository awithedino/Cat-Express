using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Dims the screen and passes board input through its spotlight holes.</summary>
    [DisallowMultipleComponent]
    public sealed class TutorialDimView : MonoBehaviour, ICanvasRaycastFilter, IPointerClickHandler
    {
        private const int MaxHoles = 8;
        private const float CircularOutlineBaseWidth = 8f;
        private static readonly int HolesId = Shader.PropertyToID("_Holes");
        private static readonly int HoleCountId = Shader.PropertyToID("_HoleCount");
        private static readonly int FeatherId = Shader.PropertyToID("_Feather");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

        [SerializeField, Tooltip("Full-screen Image on this object that draws the dim and blocks taps outside holes.")]
        private Image backdrop;
        [SerializeField, Tooltip("Shared material using CatExpress/UI/TutorialSpotlight.")]
        private Material spotlightMaterial;
        [SerializeField, Tooltip("Dim colour, fade and spotlight tuning.")]
        private TutorialSettings settings;

        private readonly Vector4[] holes = new Vector4[MaxHoles];
        private Material materialInstance;
        private int holeCount;
        private Tween fade;
        private bool passThrough = true;
        private bool tightCircularOutline;

        public event Action Tapped;
        public bool IsShowing => backdrop != null && backdrop.isActiveAndEnabled;

        private void Awake()
        {
            if (backdrop == null) throw new InvalidOperationException($"{nameof(TutorialDimView)} requires {nameof(backdrop)}.");
            if (spotlightMaterial == null) throw new InvalidOperationException($"{nameof(TutorialDimView)} requires {nameof(spotlightMaterial)}.");
            if (settings == null) throw new InvalidOperationException($"{nameof(TutorialDimView)} requires {nameof(settings)}.");

            materialInstance = new Material(spotlightMaterial) { hideFlags = HideFlags.DontSave };
            materialInstance.SetFloat(FeatherId, settings.HoleFeather);
            materialInstance.SetFloat(RadiusId, settings.HoleCornerRadius);
            backdrop.material = materialInstance;
            DisableBackdrop();
        }

        public void Show(IReadOnlyList<Rect> screenHoles, bool visualDim = true, bool tightCircle = false)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            tightCircularOutline = visualDim && tightCircle;
            ApplyHoleStyle();
            SetHoles(screenHoles);
            var colour = settings.DimColor;
            if (!visualDim)
            {
                fade?.Kill();
                fade = null;
                colour.a = 0f;
                backdrop.color = colour;
                backdrop.enabled = true;
                backdrop.raycastTarget = true;
                return;
            }

            colour.a = backdrop.color.a;
            backdrop.color = colour;
            backdrop.enabled = true;
            backdrop.raycastTarget = true;
            FadeTo(settings.DimColor.a);
        }

        public void SetHoles(IReadOnlyList<Rect> screenHoles)
        {
            holeCount = 0;
            var count = Math.Min(screenHoles?.Count ?? 0, MaxHoles);
            var rect = backdrop.rectTransform;
            var padding = tightCircularOutline ? new Vector2(-1.5f, -1.5f) : Vector2.one * settings.HolePadding;
            for (var i = 0; i < count; i++)
            {
                var screenHole = screenHoles[i];
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenHole.min, null, out var first) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenHole.max, null, out var second))
                    continue;

                var center = (first + second) * 0.5f;
                var half = (Vector2.Max(first, second) - Vector2.Min(first, second)) * 0.5f + padding;
                holes[holeCount++] = new Vector4(center.x, center.y, half.x, half.y);
            }

            materialInstance.SetVectorArray(HolesId, holes);
            materialInstance.SetInt(HoleCountId, holeCount);
        }

        public void Hide()
        {
            if (IsShowing)
            {
                backdrop.raycastTarget = false;
                FadeTo(0f, DisableBackdrop);
            }
        }

        public void SetPassThrough(bool enabled) => passThrough = enabled;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsRaycastLocationValid(eventData.position, eventData.pressEventCamera))
                Tapped?.Invoke();
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!isActiveAndEnabled || !IsShowing || !backdrop.raycastTarget)
                return false;
            if (!passThrough)
                return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(backdrop.rectTransform, screenPoint, null, out var point))
                return false;

            for (var i = 0; i < holeCount; i++)
            {
                var hole = holes[i];
                if (Mathf.Abs(point.x - hole.x) <= hole.z && Mathf.Abs(point.y - hole.y) <= hole.w)
                    return false;
            }

            return true;
        }

        private void FadeTo(float alpha, TweenCallback complete = null)
        {
            fade?.Kill();
            fade = null;
            if (AppFlow.ReducedMotion || settings.DimFadeSeconds <= 0f || backdrop.color.a == alpha)
            {
                var colour = backdrop.color;
                colour.a = alpha;
                backdrop.color = colour;
                complete?.Invoke();
                return;
            }

            fade = backdrop.DOFade(alpha, settings.DimFadeSeconds).SetUpdate(true).OnComplete(complete);
        }

        private void Update()
        {
            if (IsShowing && tightCircularOutline && materialInstance != null)
                materialInstance.SetFloat(OutlineWidthId, ComputeOutlineWidth());
        }

        private void ApplyHoleStyle()
        {
            if (materialInstance == null)
                return;

            if (tightCircularOutline)
            {
                materialInstance.SetFloat(RadiusId, 10000f);
                materialInstance.SetFloat(FeatherId, 1.5f);
                materialInstance.SetColor(OutlineColorId, Color.white);
                materialInstance.SetFloat(OutlineWidthId, ComputeOutlineWidth());
            }
            else
            {
                materialInstance.SetFloat(RadiusId, settings.HoleCornerRadius);
                materialInstance.SetFloat(FeatherId, settings.HoleFeather);
                materialInstance.SetFloat(OutlineWidthId, 0f);
            }
        }

        private static float ComputeOutlineWidth()
        {
            var pulse = AppFlow.ReducedMotion
                ? 0.5f
                : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            return CircularOutlineBaseWidth * Mathf.Lerp(0.92f, 1.12f, pulse);
        }

        private void DisableBackdrop()
        {
            tightCircularOutline = false;
            if (materialInstance != null)
                materialInstance.SetFloat(OutlineWidthId, 0f);
            if (backdrop == null)
                return;

            var colour = backdrop.color;
            colour.a = 0f;
            backdrop.color = colour;
            backdrop.raycastTarget = false;
            backdrop.enabled = false;
        }

        private void OnDisable()
        {
            fade?.Kill();
            fade = null;
            DisableBackdrop();
        }

        private void OnDestroy()
        {
            if (materialInstance != null)
                Destroy(materialInstance);
        }
    }
}

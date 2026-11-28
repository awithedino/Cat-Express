using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Sign on the board that shows the loop count as "load/cap", coloured by how full the loop is.</summary>
    [DisallowMultipleComponent]
    public sealed class LoopSignView : MonoBehaviour
    {
        [SerializeField, Tooltip("The whole sign, grown a little while the loop is in alert.")]
        private Transform visual;
        [SerializeField, Tooltip("The count text, drawn on the sign face.")]
        private TMP_Text count;
        [SerializeField, Min(0f), Tooltip("Fraction of the text size added by a punch when the load changes.")]
        private float punchScale = 0.12f;
        [SerializeField, Min(0f), Tooltip("Seconds of the punch, on unscaled time.")]
        private float punchSeconds = 0.18f;
        [SerializeField, Min(0f), Tooltip("Fraction of the sign size added at full alert.")]
        private float alertGrowth = 0.06f;
        [SerializeField, Min(0f), Tooltip("Extra fraction of the sign size added at the peak of a No room emphasis.")]
        private float emphasisPopScale = 0.26f;
        [SerializeField, Min(0f), Tooltip("Sideways vibration amplitude of the sign on No room, in local units.")]
        private float emphasisShake = 0.08f;
        [SerializeField, Min(0f), Tooltip("Seconds the No room emphasis and vibration run, on unscaled time.")]
        private float emphasisSeconds = 0.45f;
        [SerializeField, Min(0f), Tooltip("Vibrations per second during a No room emphasis.")]
        private float emphasisFrequency = 18f;

        private Vector3 visualPosition;
        private Vector3 visualScale;
        private Vector3 countScale;
        private int? shownLoad;
        private int shownCapacity = -1;
        private Color shownColor;
        private float shownGrowth = -1f;
        private Color lastBaseColor;
        private Color lastAlertColor;
        private float lastAlert;
        private bool lastMotion = true;
        private bool hasShown;
        private float emphasisAlert;
        private float emphasisScale;
        private Tween punch;
        private Tween emphasis;
        private bool initialised;

        public bool IsEmphasizing => emphasis != null && emphasis.IsActive();

        public string Text
        {
            get
            {
                EnsureInitialised();
                return count != null ? count.text : string.Empty;
            }
        }

        public Color TextColor
        {
            get
            {
                EnsureInitialised();
                return count != null ? count.color : Color.clear;
            }
        }

        private void Awake()
        {
            if (Application.isPlaying)
            {
                EnsureInitialised();
                RequireInitialised();
            }
        }

        private void EnsureInitialised()
        {
            if (initialised || visual == null || count == null)
                return;

            visualPosition = visual.localPosition;
            visualScale = visual.localScale;
            countScale = count.rectTransform.localScale;
            initialised = true;
        }

        private void RequireInitialised()
        {
            if (!initialised)
                throw new InvalidOperationException($"LoopSignView on {name} needs its visual and count references.");
        }

        private void OnDisable()
        {
            StopPunch();
            StopEmphasis();
        }

        /// <param name="alert">0 to 1: how far the text moves to <paramref name="alertColor"/> and the sign grows.</param>
        public void Show(int load, int capacity, Color color, Color alertColor, float alert)
        {
            EnsureInitialised();
            RequireInitialised();
            var motion = !(AppFlow.IsSessionActive && AppFlow.ReducedMotion);
            var loadChanged = shownLoad.HasValue && shownLoad.Value != load;
            shownLoad = load;
            if (loadChanged || capacity != shownCapacity || shownCapacity < 0)
            {
                shownCapacity = capacity;
                count.SetText("{0:0}/{1:0}", load, capacity);
            }

            lastBaseColor = color;
            lastAlertColor = alertColor;
            lastAlert = Mathf.Clamp01(alert);
            lastMotion = motion;
            hasShown = true;
            ApplyVisualState();

            if (loadChanged && motion)
                Punch();
        }

        /// <summary>Emphasizes the loop sign with a bright red highlight, pop, count punch and sideways vibration.</summary>
        public void Emphasize(bool motion)
        {
            EnsureInitialised();
            RequireInitialised();
            StopEmphasis();
            lastMotion = motion;
            if (emphasisSeconds <= 0f)
                return;

            if (motion)
                Punch();

            emphasisAlert = 1f;
            emphasisScale = 0f;
            ApplyVisualState();
            emphasis = DOVirtual.Float(0f, 1f, emphasisSeconds, t =>
                {
                    var decay = 1f - t;
                    emphasisAlert = decay;
                    if (motion)
                    {
                        emphasisScale = Mathf.Sin(t * Mathf.PI) * emphasisPopScale;
                        var shakeX = Mathf.Sin(t * emphasisSeconds * Mathf.PI * 2f * emphasisFrequency) * decay * emphasisShake;
                        if (visual != null)
                            visual.localPosition = visualPosition + new Vector3(shakeX, 0f, 0f);
                    }

                    ApplyVisualState();
                })
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnKill(ResetEmphasis);
        }

        /// <summary>Stops any active No room emphasis and restores the sign position and scale.</summary>
        public void StopEmphasis()
        {
            var active = emphasis;
            emphasis = null;
            if (active != null)
                active.Kill();
            else
                ResetEmphasis();
        }

        private void ResetEmphasis()
        {
            emphasis = null;
            emphasisAlert = 0f;
            emphasisScale = 0f;
            if (initialised && visual != null)
                visual.localPosition = visualPosition;

            if (initialised)
                ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            if (hasShown && count != null)
            {
                var tint = Color.Lerp(lastBaseColor, lastAlertColor, Mathf.Max(lastAlert, emphasisAlert));
                if (tint != shownColor)
                {
                    shownColor = tint;
                    count.color = tint;
                }
            }

            if (visual != null)
            {
                var growth = 1f + (lastMotion ? lastAlert * alertGrowth + emphasisScale : 0f);
                if (!Mathf.Approximately(growth, shownGrowth))
                {
                    shownGrowth = growth;
                    visual.localScale = visualScale * growth;
                }
            }
        }

        private void Punch()
        {
            StopPunch();
            if (punchScale <= 0f || punchSeconds <= 0f)
                return;

            punch = count.rectTransform.DOPunchScale(countScale * punchScale, punchSeconds, 1, 0f)
                .SetUpdate(true)
                .OnKill(() => punch = null);
        }

        private void StopPunch()
        {
            punch?.Kill();
            punch = null;
            if (initialised && count != null)
                count.rectTransform.localScale = countScale;
        }
    }
}

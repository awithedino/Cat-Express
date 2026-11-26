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

        private Vector3 visualScale;
        private Vector3 countScale;
        private int? shownLoad;
        private int shownCapacity = -1;
        private Color shownColor;
        private float shownGrowth = -1f;
        private Tween punch;
        private bool initialised;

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

            visualScale = visual.localScale;
            countScale = count.rectTransform.localScale;
            initialised = true;
        }

        private void RequireInitialised()
        {
            if (!initialised)
                throw new InvalidOperationException($"LoopSignView on {name} needs its visual and count references.");
        }

        private void OnDisable() => StopPunch();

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

            alert = Mathf.Clamp01(alert);
            var tint = Color.Lerp(color, alertColor, alert);
            if (tint != shownColor)
            {
                shownColor = tint;
                count.color = tint;
            }

            var growth = 1f + (motion ? alert * alertGrowth : 0f);
            if (!Mathf.Approximately(growth, shownGrowth))
            {
                shownGrowth = growth;
                visual.localScale = visualScale * growth;
            }

            if (loadChanged && motion)
                Punch();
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

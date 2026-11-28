using System;
using CatExpress.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    public sealed class LivesPopup : UiPopup
    {
        [SerializeField] TMP_Text count;
        [SerializeField] TMP_Text timerLabel;
        [SerializeField] Button refillButton;
        [SerializeField] TMP_Text refillLabel;
        [SerializeField, Tooltip("Optional coin icon shown beside the refill cost when not free.")]
        GameObject refillCoinIcon;
        [SerializeField] Button closeButton;
        [SerializeField, Tooltip("Simulated rewarded refill button.")]
        Button demoRefillButton;

        float _refreshAt;

        public void Setup(Action onRefilled, Action onRefillFailed)
        {
            Wire(closeButton, Close, nameof(closeButton));
            Wire(refillButton, () => Refill(AppFlow.TryRefillHearts, onRefilled, onRefillFailed), nameof(refillButton));
            if (demoRefillButton != null)
                Wire(demoRefillButton, () => Refill(AppFlow.GrantHeart, onRefilled, null), nameof(demoRefillButton));
            Refresh();
        }

        void Refill(Func<bool> refill, Action onRefilled, Action onRefillFailed)
        {
            if (IsClosing) return;
            var lives = AppFlow.Economy;
            if (lives.Hearts >= lives.MaxHearts || refill())
            {
                Close();
                onRefilled?.Invoke();
            }
            else
            {
                onRefillFailed?.Invoke();
                Refresh();
            }
        }

        void Update()
        {
            if (Time.unscaledTime < _refreshAt) return;
            _refreshAt = Time.unscaledTime + 1f;
            Refresh();
        }

        void Refresh()
        {
            var lives = AppFlow.Economy;
            SetText(count, lives.Hearts.ToString(), nameof(count));
            SetText(timerLabel, UiFormat.Duration(TimeSpan.FromSeconds(lives.SecondsToHeart)), nameof(timerLabel));
            var cost = AppFlow.RefillPrice;
            SetText(refillLabel, cost == 0 ? "Free Refill" : cost.ToString(), nameof(refillLabel));
            if (refillCoinIcon != null)
                refillCoinIcon.SetActive(cost > 0);
        }
    }
}

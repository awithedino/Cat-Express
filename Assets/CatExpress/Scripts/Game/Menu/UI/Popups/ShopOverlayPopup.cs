using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>Full-screen in-game Shop overlay recycling the ShopTab prefab.</summary>
    public sealed class ShopOverlayPopup : UiPopup
    {
        [SerializeField] private ShopTabView shopView;
        [SerializeField] private Button closeButton;
        [SerializeField] private CoinPill coinPill;

        private bool _scrollToCoinsOnEnable;
        private bool _pendingScroll;

        protected override bool AutoFit => false;

        private void OnEnable()
        {
            if (coinPill != null)
                coinPill.Clicked += ScrollToCoins;
            ApplyPendingScroll();
        }

        private void OnDisable()
        {
            if (coinPill != null)
                coinPill.Clicked -= ScrollToCoins;
        }

        public void Setup(PopupManager popups, int unlockedLevel, bool scrollToCoins = false)
        {
            Need(shopView, nameof(shopView));
            shopView.gameObject.SetActive(true);
            shopView.Setup(popups, unlockedLevel);
            Wire(closeButton, Close, nameof(closeButton));
            _scrollToCoinsOnEnable = scrollToCoins;
            _pendingScroll = true;
            if (gameObject.activeInHierarchy)
                ApplyPendingScroll();
        }

        public override void OnBack() => Close();

        private void ApplyPendingScroll()
        {
            if (!_pendingScroll || shopView == null)
                return;

            _pendingScroll = false;
            Canvas.ForceUpdateCanvases();
            if (_scrollToCoinsOnEnable)
                shopView.ScrollToCoins(true);
            else
                shopView.ScrollToTop();
        }

        private void ScrollToCoins()
        {
            if (shopView != null)
                shopView.ScrollToCoins(false);
        }
    }
}

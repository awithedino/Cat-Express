using System.Collections;
using CatExpress.Core.Flow;
using CatExpress.Game;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The Shop tab: fills the bundle, coin and booster cards from the configs and handles the purchases and the scroll jumps.</summary>
    public sealed class ShopTabView : MonoBehaviour
    {
        [SerializeField] ShopConfig config;
        [SerializeField] ScrollRect scroll;
        [Tooltip("The Coins header; Scroll To Coins brings it to the top of the view.")]
        [SerializeField] RectTransform coinsSection;
        [SerializeField] BundleCard[] bundleCards;
        [SerializeField] CoinPack[] coinPacks;
        [Tooltip("Select Any, Swap, Flare: the coin-priced pack tiles in the order of ShopConfig.BoosterPacks.")]
        [SerializeField] BoosterPackTile[] boosterTiles;
        [SerializeField] MegaPackCard megaCard;
        [SerializeField] TMP_Text toast;
        [SerializeField, Min(0.1f)] float toastSeconds = 2f;
        [SerializeField, Min(0f)] float scrollSeconds = 0.3f;
        [Tooltip("Height of the top bar the content slides under; Scroll To Coins stops the Coins header just below it.")]
        [SerializeField, Min(0f)] float topInset = 300f;

        PopupManager _popups;
        Coroutine _toast;
        Tween _scrollTween;

        public void Setup(PopupManager popups, int unlockedLevel = int.MaxValue)
        {
            _popups = popups;
            UiParts.Need(config, this, nameof(config));
            UiParts.Need(scroll, this, nameof(scroll));
            UiParts.Need(coinsSection, this, nameof(coinsSection));
            UiParts.Need(toast, this, nameof(toast)).gameObject.SetActive(false);

            var bundles = config.Bundles;
            if (bundleCards == null || bundleCards.Length != bundles.Length) throw new System.InvalidOperationException(name + " (ShopTabView): 'bundleCards' needs one card per bundle in the ShopConfig (" + bundles.Length + ").");
            for (int i = 0; i < bundles.Length; i++)
            {
                var bundle = bundles[i];
                UiParts.Need(bundleCards[i], this, nameof(bundleCards) + "[" + i + "]").Bind(bundle, () => ShopActions.BuyBundle(_popups, bundle, Say));
            }

            if (coinPacks == null || coinPacks.Length != CoinShopPopup.Packs.Length) throw new System.InvalidOperationException(name + " (ShopTabView): 'coinPacks' needs " + CoinShopPopup.Packs.Length + " tiles.");
            for (int i = 0; i < coinPacks.Length; i++)
            {
                var pack = CoinShopPopup.Packs[i];
                var tile = UiParts.Need(coinPacks[i], this, nameof(coinPacks) + "[" + i + "]");
                tile.Amount.text = pack.Coins.ToString();
                tile.Price.text = pack.Price;
                tile.Button.onClick.RemoveAllListeners();
                tile.Button.onClick.AddListener(() => ShopActions.BuyCoins(_popups, pack.Coins, pack.Price, Say));
            }

            var packs = config.BoosterPacks;
            if (boosterTiles == null || boosterTiles.Length != packs.Length) throw new System.InvalidOperationException(name + " (ShopTabView): 'boosterTiles' needs one tile per pack in the ShopConfig (" + packs.Length + ").");
            for (int i = 0; i < packs.Length; i++)
            {
                var pack = packs[i];
                var boosterType = ToBoosterType(pack.id);
                var requiredLevel = AppFlow.BoosterUnlockLevel(boosterType);
                var unlocked = AppFlow.IsBoosterUnlocked(boosterType, unlockedLevel);
                var tile = UiParts.Need(boosterTiles[i], this, nameof(boosterTiles) + "[" + i + "]");
                tile.gameObject.SetActive(true);
                tile.Bind(pack.count, pack.coinPrice,
                    () =>
                    {
                        if (!unlocked)
                        {
                            Say($"{BoosterRules.DisplayName(boosterType)} unlocks at Level {requiredLevel}!");
                            return;
                        }
                        BuyBoosters(pack.coinPrice, pack.count, pack.id);
                    },
                    unlocked, requiredLevel);
            }

            var mega = config.Mega;
            UiParts.Need(megaCard, this, nameof(megaCard)).Bind(mega.eachCount, mega.coinPrice,
                () => BuyBoosters(mega.coinPrice, mega.eachCount, BoosterId.SelectAny, BoosterId.Swap, BoosterId.Flare));
        }

        static BoosterType ToBoosterType(BoosterId id)
        {
            switch (id)
            {
                case BoosterId.SelectAny: return BoosterType.Crane;
                case BoosterId.Swap: return BoosterType.StationBell;
                case BoosterId.Flare: return BoosterType.Treat;
                default: return BoosterType.Crane;
            }
        }

        void BuyBoosters(int price, int count, params BoosterId[] ids)
        {
            if (!ShopActions.BuyBoosters(price, count, Say, ids)) ScrollToCoins(false);
        }

        /// <summary>Back to the top, as when the player opens the tab from the nav bar.</summary>
        public void ScrollToTop()
        {
            _scrollTween?.Kill();
            Canvas.ForceUpdateCanvases();
            UiParts.Need(scroll, this, nameof(scroll)).verticalNormalizedPosition = 1f;
        }

        /// <summary>Brings the Coins header to the top of the view (the coin "+" of the top bar lands here).</summary>
        public void ScrollToCoins(bool instant)
        {
            UiParts.Need(scroll, this, nameof(scroll));
            UiParts.Need(coinsSection, this, nameof(coinsSection));
            _scrollTween?.Kill();
            Canvas.ForceUpdateCanvases();
            var content = scroll.content;
            var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            float sectionTop = viewport.InverseTransformPoint(coinsSection.TransformPoint(new Vector3(0f, coinsSection.rect.yMax, 0f))).y;
            float viewTop = viewport.rect.yMax - topInset;
            float maxY = Mathf.Max(0f, content.rect.height - viewport.rect.height);
            float target = Mathf.Clamp(content.anchoredPosition.y + (viewTop - sectionTop), 0f, maxY);
            if (instant || scrollSeconds <= 0f) { content.anchoredPosition = new Vector2(content.anchoredPosition.x, target); return; }
            float from = content.anchoredPosition.y;
            _scrollTween = DOVirtual.Float(from, target, scrollSeconds, y => content.anchoredPosition = new Vector2(content.anchoredPosition.x, y)).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        void Say(string message)
        {
            toast.text = message;
            toast.gameObject.SetActive(true);
            if (_toast != null) StopCoroutine(_toast);
            _toast = StartCoroutine(HideToast());
        }

        IEnumerator HideToast()
        {
            yield return new WaitForSecondsRealtime(toastSeconds);
            toast.gameObject.SetActive(false);
            _toast = null;
        }

        void OnDisable()
        {
            _toast = null;
            if (toast != null) toast.gameObject.SetActive(false);
            _scrollTween?.Kill();
        }
    }
}

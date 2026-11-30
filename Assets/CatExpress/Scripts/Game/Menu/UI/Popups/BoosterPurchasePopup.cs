using System;
using CatExpress.Core.Flow;
using CatExpress.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>Flow Blast-style booster purchase popup with coin buy and rewarded free options.</summary>
    public sealed class BoosterPurchasePopup : UiPopup
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text quantityLabel;
        [SerializeField] private TMP_Text descriptionLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private Button freeButton;
        [SerializeField] private Sprite craneSprite;
        [SerializeField] private Sprite stationBellSprite;
        [SerializeField] private Sprite treatSprite;

        public void Setup(BoosterType booster, int coinPrice, Action onBuyWithCoins, Action onFreeAd, Action onNotEnoughCoins)
        {
            SetText(titleLabel, BoosterRules.DisplayName(booster), nameof(titleLabel));
            if (iconImage != null)
            {
                iconImage.sprite = IconFor(booster);
                iconImage.preserveAspect = true;
            }
            SetText(quantityLabel, "+1", nameof(quantityLabel));
            SetText(descriptionLabel, BoosterRules.Description(booster), nameof(descriptionLabel));
            SetText(priceLabel, coinPrice.ToString(), nameof(priceLabel));

            Wire(closeButton, Close, nameof(closeButton));
            Wire(buyButton, () =>
            {
                if (IsClosing) return;
                if (AppFlow.Economy.Coins >= coinPrice)
                {
                    Close();
                    if (onBuyWithCoins != null) onBuyWithCoins();
                }
                else
                {
                    if (onNotEnoughCoins != null) onNotEnoughCoins();
                }
            }, nameof(buyButton));
            Wire(freeButton, () =>
            {
                if (IsClosing) return;
                Close();
                if (onFreeAd != null) onFreeAd();
            }, nameof(freeButton));
        }

        public override void OnBack() => Close();

        private Sprite IconFor(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.Crane: return craneSprite;
                case BoosterType.StationBell: return stationBellSprite;
                case BoosterType.Treat: return treatSprite;
                default: return craneSprite;
            }
        }
    }
}

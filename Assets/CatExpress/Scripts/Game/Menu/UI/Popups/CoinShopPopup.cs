using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The six fake coin packs; a tap grants the coins.</summary>
    public sealed class CoinShopPopup : UiPopup
    {
        public readonly struct Pack
        {
            public readonly int Coins; public readonly string Price;
            public Pack(int coins, string price) { Coins = coins; Price = price; }
        }

        public static readonly Pack[] Packs =
        {
            new Pack(500, "2.49 USD"), new Pack(2500, "9.49 USD"), new Pack(5000, "17.99 USD"),
            new Pack(12500, "34.99 USD"), new Pack(25000, "64.99 USD"), new Pack(50000, "119.99 USD"),
        };

        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text toast;
        [Tooltip("The pack tiles in order. The first six take their numbers from CoinShopPopup.Packs; a pack added after that uses the Amount and Price text written on it.")]
        [SerializeField] CoinPack[] packs;

        /// <summary>Wires the packs; popups opens the purchase confirmation (without it a tap buys at once).</summary>
        public void Setup(PopupManager popups = null)
        {
            Wire(closeButton, Close, nameof(closeButton));
            Need(toast, nameof(toast)).gameObject.SetActive(false);
            if (packs == null || packs.Length == 0) throw new InvalidOperationException(name + ": the field '" + nameof(packs) + "' is empty.");
            for (int i = 0; i < packs.Length; i++)
            {
                var pack = Need(packs[i], nameof(packs) + "[" + i + "]");
                var amount = pack.Amount;
                var price = pack.Price;
                if (i < Packs.Length)
                {
                    amount.text = Packs[i].Coins.ToString();
                    price.text = Packs[i].Price;
                }
                int.TryParse(amount.text, out var coins);
                var button = pack.Button;
                button.onClick.RemoveAllListeners();
                string priceText = price.text;
                button.onClick.AddListener(() => ShopActions.BuyCoins(popups, coins, priceText, message =>
                {
                    toast.text = message;
                    toast.gameObject.SetActive(true);
                }));
            }
        }
    }
}

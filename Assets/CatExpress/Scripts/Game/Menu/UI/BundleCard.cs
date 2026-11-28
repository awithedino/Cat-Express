using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One bundle frame of the Shop tab: title, coins, the three booster counts and the buy button.</summary>
    public sealed class BundleCard : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text coins;
        [Tooltip("Select Any, Swap, Flare: the count labels next to the booster icons.")]
        [SerializeField] TMP_Text[] boosterCounts;
        [SerializeField] TMP_Text price;
        [SerializeField] Button buyButton;

        public void Bind(ShopConfig.Bundle bundle, Action onBuy)
        {
            UiParts.Need(title, this, nameof(title)).text = bundle.title;
            UiParts.Need(coins, this, nameof(coins)).text = bundle.coins.ToString();
            UiParts.Need(price, this, nameof(price)).text = bundle.price;
            if (boosterCounts == null || boosterCounts.Length != 3) throw new InvalidOperationException(name + " (BundleCard): the field 'boosterCounts' needs three labels.");
            SetCount(0, "Crane", bundle.selectAny);
            SetCount(1, "Station Bell", bundle.swap);
            boosterCounts[2].transform.parent.gameObject.SetActive(true);
            SetCount(2, "Treat", bundle.flare);
            var button = UiParts.Need(buyButton, this, nameof(buyButton));
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onBuy());
        }

        void SetCount(int i, string label, int count) => UiParts.Need(boosterCounts[i], this, nameof(boosterCounts) + "[" + i + "]").text = $"{label} x{count}";
    }
}

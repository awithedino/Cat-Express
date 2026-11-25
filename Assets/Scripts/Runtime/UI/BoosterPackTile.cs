using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One booster tile of the Shop tab: a pack of one booster bought with coins.</summary>
    public sealed class BoosterPackTile : MonoBehaviour
    {
        [SerializeField] TMP_Text count;
        [SerializeField] TMP_Text price;
        [SerializeField] Button buyButton;

        public void Bind(string label, int packCount, int coinPrice, Action onBuy)
        {
            UiParts.Need(count, this, nameof(count)).text = $"{label} x{packCount}";
            UiParts.Need(price, this, nameof(price)).text = coinPrice.ToString();
            var button = UiParts.Need(buyButton, this, nameof(buyButton));
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onBuy());
        }
    }
}

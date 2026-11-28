using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The mega pack at the foot of the Shop tab: the same count of all three boosters for coins.</summary>
    public sealed class MegaPackCard : MonoBehaviour
    {
        [Tooltip("Select Any, Swap, Flare.")]
        [SerializeField] TMP_Text[] counts;
        [SerializeField] TMP_Text price;
        [SerializeField] Button buyButton;

        public void Bind(int eachCount, int coinPrice, Action onBuy)
        {
            if (counts == null || counts.Length != 3) throw new InvalidOperationException(name + " (MegaPackCard): the field 'counts' needs three labels.");
            UiParts.Need(counts[0], this, nameof(counts) + "[0]").text = $"Crane x{eachCount}";
            UiParts.Need(counts[1], this, nameof(counts) + "[1]").text = $"Station Bell x{eachCount}";
            counts[2].transform.parent.gameObject.SetActive(true);
            UiParts.Need(counts[2], this, nameof(counts) + "[2]").text = $"Treat x{eachCount}";
            UiParts.Need(price, this, nameof(price)).text = coinPrice.ToString();
            var button = UiParts.Need(buyButton, this, nameof(buyButton));
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onBuy());
        }
    }
}

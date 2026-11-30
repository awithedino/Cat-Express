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
        [SerializeField] GameObject lockOverlay;
        [SerializeField] TMP_Text lockLabel;

        public void Bind(int packCount, int coinPrice, Action onBuy, bool unlocked = true, int unlockLevel = 1)
        {
            UiParts.Need(count, this, nameof(count)).text = $"x{packCount}";
            UiParts.Need(price, this, nameof(price)).text = coinPrice.ToString();
            if (lockOverlay != null)
                lockOverlay.SetActive(!unlocked);
            if (lockLabel != null)
                lockLabel.text = $"Lv. {unlockLevel}";
            var button = UiParts.Need(buyButton, this, nameof(buyButton));
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onBuy());
        }
    }
}

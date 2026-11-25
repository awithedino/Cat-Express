using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One pack tile of the coin shop: the tap button and the two texts written on it.</summary>
    public sealed class CoinPack : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text amount;
        [SerializeField] TMP_Text price;

        public Button Button => UiParts.Need(button, this, nameof(button));
        public TMP_Text Amount => UiParts.Need(amount, this, nameof(amount));
        public TMP_Text Price => UiParts.Need(price, this, nameof(price));
    }
}

using System;
using CatExpress.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The coin counter pill of the main menu: the amount and a plus button; a tap on the pill or the plus raises Clicked.</summary>
    public sealed class CoinPill : MonoBehaviour
    {
        [SerializeField] Button pillButton;
        [SerializeField] Button plusButton;
        [SerializeField] TMP_Text amount;

        int _coins = -1;

        public event Action Clicked;

        void Awake()
        {
            UiParts.Need(amount, this, nameof(amount));
            UiParts.Need(pillButton, this, nameof(pillButton)).onClick.AddListener(() => Clicked?.Invoke());
            UiParts.Need(plusButton, this, nameof(plusButton)).onClick.AddListener(() => Clicked?.Invoke());
        }

        void Update()
        {
            var coins = AppFlow.Economy.Coins;
            if (_coins == coins) return;
            _coins = coins;
            amount.text = UiFormat.Coins(coins);
        }
    }
}

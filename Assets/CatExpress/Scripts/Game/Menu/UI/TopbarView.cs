using System;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The main menu's top bar: settings gear, lives pill and coin pill.</summary>
    public sealed class TopbarView : MonoBehaviour
    {
        [SerializeField] Button gearButton;
        [SerializeField] LivesPill livesPill;
        [SerializeField] CoinPill coinPill;

        public event Action SettingsClicked, LivesClicked, CoinsClicked;

        void Awake()
        {
            UiParts.Need(gearButton, this, nameof(gearButton)).onClick.AddListener(() => SettingsClicked?.Invoke());
            UiParts.Need(livesPill, this, nameof(livesPill)).Clicked += () => LivesClicked?.Invoke();
            UiParts.Need(coinPill, this, nameof(coinPill)).Clicked += () => CoinsClicked?.Invoke();
        }
    }
}

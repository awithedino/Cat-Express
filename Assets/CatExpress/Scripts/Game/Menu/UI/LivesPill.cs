using System;
using CatExpress.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The lives pill of the main menu: "Full" or the countdown to the next life, the heart with the count, and a plus button.</summary>
    public sealed class LivesPill : MonoBehaviour
    {
        [SerializeField] Button pillButton;
        [SerializeField] Button plusButton;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text heartCount;
        [SerializeField] string fullText = "Full";

        public event Action Clicked;
        float _refreshAt;

        void Awake()
        {
            UiParts.Need(status, this, nameof(status));
            UiParts.Need(heartCount, this, nameof(heartCount));
            UiParts.Need(pillButton, this, nameof(pillButton)).onClick.AddListener(() => Clicked?.Invoke());
            UiParts.Need(plusButton, this, nameof(plusButton)).onClick.AddListener(() => Clicked?.Invoke());
        }

        // The countdown changes every second and the services appear after the first frame, so the pill simply reads them each frame.
        void Update()
        {
            if (Time.unscaledTime < _refreshAt) return;
            _refreshAt = Time.unscaledTime + 1f;
            var lives = AppFlow.Economy;
            heartCount.text = lives.Hearts.ToString();
            status.text = lives.Hearts >= lives.MaxHearts ? fullText : UiFormat.Duration(TimeSpan.FromSeconds(lives.SecondsToHeart));
        }
    }
}

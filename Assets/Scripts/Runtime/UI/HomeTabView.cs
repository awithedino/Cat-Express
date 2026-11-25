using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>The Home tab's own controls: the level on the hanging sign, the Play button and the locked chest.</summary>
    public sealed class HomeTabView : MonoBehaviour
    {
        [SerializeField] TMP_Text levelNumber;
        [SerializeField] Button playButton;
        [SerializeField] Button chestButton;

        public event Action PlayClicked, ChestClicked;

        void Awake()
        {
            UiParts.Need(levelNumber, this, nameof(levelNumber));
            UiParts.Need(playButton, this, nameof(playButton)).onClick.AddListener(() => PlayClicked?.Invoke());
            UiParts.Need(chestButton, this, nameof(chestButton)).onClick.AddListener(() => ChestClicked?.Invoke());
        }

        [SerializeField, Tooltip("Play button label, changed to Replay after playlist completion.")]
        TMP_Text playLabel;

        public void SetLevel(int number, bool completed)
        {
            levelNumber.text = number.ToString();
            if (playLabel != null) playLabel.text = completed ? "Replay" : "Play";
        }
    }
}

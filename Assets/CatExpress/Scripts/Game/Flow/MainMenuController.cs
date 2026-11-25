using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField, Tooltip("Production playlist used by Play.")]
        private LevelDatabase levelDatabase;
        [SerializeField, Tooltip("Starts the saved level.")]
        private Button playButton;
        [SerializeField, Tooltip("Label on the Play button.")]
        private TMP_Text playLabel;
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;

        private void Awake()
        {
            if (levelDatabase == null || playButton == null || playLabel == null)
                throw new InvalidOperationException("MainMenuController requires levelDatabase, playButton and playLabel.");
        }

        private void Start()
        {
            AppFlow.BeginSession(transitionPrefab);
            var level = AppFlow.StartingLevelIndex(levelDatabase) + 1;
            playLabel.text = AppFlow.HasCompletedPlaylist(levelDatabase) ? $"Replay Level {level}" : $"Level {level}";
            AppFlow.RevealIfReady();
        }

        private void OnEnable() { if (playButton != null) playButton.onClick.AddListener(Play); }
        private void OnDisable() { if (playButton != null) playButton.onClick.RemoveListener(Play); }
        private void Play() => AppFlow.EnterGame();
    }
}

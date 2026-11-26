using System;
using CatExpress.Game;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    public sealed class SettingsPopup : UiPopup
    {
        [SerializeField] Button closeButton;
        [SerializeField] ToggleRow vibrationRow;
        [SerializeField] ToggleRow soundsRow;
        [SerializeField] Button privacyButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button homeButton;
        [SerializeField, Tooltip("Separate music control.")]
        ToggleRow musicRow;
        [SerializeField, Tooltip("Reduce motion control.")]
        ToggleRow motionRow;
        [SerializeField, Min(0f), Tooltip("Panel height while Restart or Home is shown and Privacy is hidden, so the buttons sit below the last row.")]
        float heightWithButtons = 1468f;

        float _menuHeight;

        public void Setup(Action onRestart, Action onHome, Action onPrivacy)
        {
            Wire(closeButton, Close, nameof(closeButton));
            Wire(privacyButton, () => onPrivacy?.Invoke(), nameof(privacyButton));
            Wire(restartButton, () => { Close(); onRestart?.Invoke(); }, nameof(restartButton));
            Wire(homeButton, () => { Close(); onHome?.Invoke(); }, nameof(homeButton));
            restartButton.gameObject.SetActive(onRestart != null);
            homeButton.gameObject.SetActive(onHome != null);
            privacyButton.gameObject.SetActive(onPrivacy != null);
            var root = (RectTransform)transform;
            if (_menuHeight <= 0f)
                _menuHeight = root.rect.height;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, onRestart != null || onHome != null ? heightWithButtons : _menuHeight);
            Need(vibrationRow, nameof(vibrationRow)).Bind(() => AppFlow.HapticsEnabled,
                on => AppFlow.SetSettings(AppFlow.SoundEnabled, AppFlow.MusicEnabled, on, AppFlow.ReducedMotion));
            Need(soundsRow, nameof(soundsRow)).Bind(() => AppFlow.SoundEnabled,
                on => AppFlow.SetSettings(on, AppFlow.MusicEnabled, AppFlow.HapticsEnabled, AppFlow.ReducedMotion));
            if (musicRow != null)
                musicRow.Bind(() => AppFlow.MusicEnabled,
                    on => AppFlow.SetSettings(AppFlow.SoundEnabled, on, AppFlow.HapticsEnabled, AppFlow.ReducedMotion));
            if (motionRow != null)
                motionRow.Bind(() => AppFlow.ReducedMotion,
                    on => AppFlow.SetSettings(AppFlow.SoundEnabled, AppFlow.MusicEnabled, AppFlow.HapticsEnabled, on));
        }
    }
}

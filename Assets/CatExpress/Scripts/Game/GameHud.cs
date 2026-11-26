using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField, Tooltip("Safe-area content roots inside the HUD and popup canvases.")]
        private RectTransform[] safeAreas;
        [SerializeField, Tooltip("Level number on the HUD pill.")]
        private TMP_Text levelLabel;
        [SerializeField, Tooltip("Short feedback for taps and boosters.")]
        private TMP_Text feedback;
        [SerializeField, Tooltip("Restart the current level.")]
        private Button restart;
        [SerializeField, Tooltip("Return to the main menu during an app session.")]
        private Button home;
        [SerializeField, Tooltip("Open the in-game settings popup.")]
        private Button settings;
        [SerializeField, Tooltip("Popup manager hosting the in-game settings popup.")]
        private SandDrop.PopupManager popups;
        [SerializeField, Tooltip("Arm or cancel the crane.")]
        private Button crane;
        [SerializeField, Tooltip("Increase the loop capacity.")]
        private Button extraLoop;
        [SerializeField, Tooltip("Show a hint.")]
        private Button hint;
        [SerializeField, Tooltip("Crane button text including its state and stock.")]
        private TMP_Text craneLabel;
        [SerializeField, Tooltip("Extra Loop button text including its stock.")]
        private TMP_Text extraLoopLabel;
        [SerializeField, Tooltip("Shared backdrop and popup panel.")]
        private GameObject result;
        [SerializeField, Tooltip("Outcome title and action label.")]
        private TMP_Text resultTitle;
        [SerializeField, Tooltip("Outcome explanation.")]
        private TMP_Text resultBody;
        [SerializeField, Tooltip("Continue or retry action.")]
        private Button resultAction;
        [SerializeField, Tooltip("Return to the main menu from the outcome panel.")]
        private Button resultHome;
        [SerializeField, Tooltip("Outcome action button label.")]
        private TMP_Text resultLabel;

        private Rect previousSafeArea;
        private Vector2Int previousSize;
        private float levelLabelRight;
        private TMP_Text resultHomeLabel;

        public event Action RestartRequested;
        public event Action CraneRequested;
        public event Action ExtraLoopRequested;
        public event Action HintRequested;
        public event Action ResultAccepted;
        public event Action HomeRequested;
        public event Action SettingsRequested;
        public bool ResultVisible => result.activeSelf;
        public bool SettingsOpen => popups != null && popups.IsOpen<SandDrop.SettingsPopup>();

        private void Awake()
        {
            levelLabelRight = levelLabel.rectTransform.offsetMax.x;
            if (resultHome != null)
                resultHomeLabel = resultHome.GetComponentInChildren<TMP_Text>(true);
        }

        private void OnEnable()
        {
            if (restart != null)
                restart.onClick.AddListener(Restart);
            crane.onClick.AddListener(Crane);
            extraLoop.onClick.AddListener(ExtraLoop);
            hint.onClick.AddListener(Hint);
            resultAction.onClick.AddListener(Accept);
            if (home != null)
                home.onClick.AddListener(OpenHome);
            if (settings != null)
                settings.onClick.AddListener(RequestSettings);
            if (resultHome != null)
                resultHome.onClick.AddListener(OpenHome);
        }

        private void OnDisable()
        {
            if (restart != null)
                restart.onClick.RemoveListener(Restart);
            crane.onClick.RemoveListener(Crane);
            extraLoop.onClick.RemoveListener(ExtraLoop);
            hint.onClick.RemoveListener(Hint);
            resultAction.onClick.RemoveListener(Accept);
            if (home != null)
                home.onClick.RemoveListener(OpenHome);
            if (settings != null)
                settings.onClick.RemoveListener(RequestSettings);
            if (resultHome != null)
                resultHome.onClick.RemoveListener(OpenHome);
        }

        private void Restart() => RestartRequested?.Invoke();
        private void Crane() => CraneRequested?.Invoke();
        private void ExtraLoop() => ExtraLoopRequested?.Invoke();
        private void Hint() => HintRequested?.Invoke();
        private void Accept() => ResultAccepted?.Invoke();
        private void OpenHome() => HomeRequested?.Invoke();
        private void RequestSettings() => SettingsRequested?.Invoke();

        public void SetHomeAvailable(bool available)
        {
            if (home != null)
                home.gameObject.SetActive(available);
            if (home != null && restart != null)
            {
                var label = levelLabel.rectTransform;
                var offset = label.offsetMax;
                var homeWidth = ((RectTransform)restart.transform).offsetMin.x - ((RectTransform)home.transform).offsetMin.x;
                label.offsetMax = new Vector2(available ? levelLabelRight - homeWidth : levelLabelRight, offset.y);
            }
            if (resultHome != null)
                resultHome.gameObject.SetActive(available);
        }

        public void SetSettingsAvailable(bool available)
        {
            if (settings != null)
                settings.interactable = available;
        }

        public bool OpenSettings(Action onRestart, Action onHome, Action onClosed)
        {
            if (popups == null)
                return false;

            var popup = popups.Open<SandDrop.SettingsPopup>(p => p.Setup(onRestart, onHome, null));
            popup.Closed += onClosed;
            return true;
        }

        private void LateUpdate()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size != previousSize || safe != previousSafeArea)
            {
                previousSize = size;
                previousSafeArea = safe;
                var anchors = BoardProjection.SafeColumnAnchors(safe, size);
                foreach (var root in safeAreas)
                {
                    root.anchorMin = anchors.min;
                    root.anchorMax = anchors.max;
                    root.offsetMin = Vector2.zero;
                    root.offsetMax = Vector2.zero;
                }
            }
        }

        public void ResetForLevel(int number, int total, string levelName)
        {
            levelLabel.text = $"Level {number}";
            result.SetActive(false);
            SetFeedback(string.Empty);
        }

        public void SetBoosters(int craneCount, bool armed, int extraCount)
        {
            craneLabel.SetText(armed ? "Cancel Crane" : "Crane  x{0:0}", craneCount);
            extraLoopLabel.SetText("+2 Loop  x{0:0}", extraCount);
            crane.interactable = craneCount > 0;
            extraLoop.interactable = extraCount > 0;
        }

        public void SetFeedback(string message) => feedback.text = message;

        public void ShowExitConfirmation(bool restarting)
        {
            resultTitle.text = restarting ? "Restart level?" : "Leave the yard?";
            resultBody.text = "You’ll lose one heart.";
            resultLabel.text = restarting ? "Restart" : "Leave";
            if (resultHomeLabel != null)
                resultHomeLabel.text = "Stay";
            result.SetActive(true);
        }

        public void HideResult() => result.SetActive(false);

        public void ShowResult(bool won, bool lastLevel, bool needsLives = false)
        {
            resultTitle.text = won ? "All passengers home!" : "Out of moves!";
            resultBody.text = won
                ? (lastLevel ? "You cleared every yard." : "Ready for the next yard?")
                : "The loop is jammed and no train can leave the yard.";
            var returnsHome = resultHome != null && resultHome.gameObject.activeSelf;
            resultLabel.text = won ? (lastLevel ? (returnsHome ? "Home" : "Play again") : "Continue") :
                needsLives ? "Refill lives" : "Retry";
            if (resultHomeLabel != null)
                resultHomeLabel.text = "Home";
            if (resultHome != null && returnsHome && won && lastLevel)
                resultHome.gameObject.SetActive(false);
            result.SetActive(true);
        }
    }
}

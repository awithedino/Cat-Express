using System;
using CatExpress.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    public sealed class GameHud : MonoBehaviour
    {
        public readonly struct BoosterSlotView
        {
            public BoosterSlotView(bool unlocked, int unlockLevel, int count, bool free, bool armed, bool canBuy)
            {
                Unlocked = unlocked;
                UnlockLevel = unlockLevel;
                Count = count;
                Free = free;
                Armed = armed;
                CanBuy = canBuy;
            }

            public bool Unlocked { get; }
            public int UnlockLevel { get; }
            public int Count { get; }
            public bool Free { get; }
            public bool Armed { get; }
            public bool CanBuy { get; }
        }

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
        [SerializeField, Tooltip("Top-right coin counter pill during gameplay.")]
        private SandDrop.CoinPill coinPill;
        [SerializeField, Tooltip("Popup manager hosting the in-game settings and purchase popups.")]
        private SandDrop.PopupManager popups;
        [SerializeField, Tooltip("Arm or cancel the crane.")]
        private Button crane;
        [SerializeField, Tooltip("Flip mismatched open stations using the timetable.")]
        private Button stationBell;
        [SerializeField, Tooltip("Arm or cancel the treat booster.")]
        private Button treat;
        [SerializeField, Tooltip("Crane button text including its state and stock.")]
        private TMP_Text craneLabel;
        [SerializeField, Tooltip("Station Bell button text including its stock.")]
        private TMP_Text stationBellLabel;
        [SerializeField, Tooltip("Treat button text including its state and stock.")]
        private TMP_Text treatLabel;
        [SerializeField, Tooltip("Padlock overlay shown while Crane is locked.")]
        private GameObject craneLock;
        [SerializeField, Tooltip("Padlock overlay shown while Station Bell is locked.")]
        private GameObject stationBellLock;
        [SerializeField, Tooltip("Padlock overlay shown while Treat is locked.")]
        private GameObject treatLock;
        [SerializeField, Tooltip("Icon image on the Crane button for locked tinting.")]
        private Image craneIcon;
        [SerializeField, Tooltip("Icon image on the Station Bell button for locked tinting.")]
        private Image stationBellIcon;
        [SerializeField, Tooltip("Icon image on the Treat button for locked tinting.")]
        private Image treatIcon;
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
        [SerializeField, Tooltip("Scene instance of the Mochi win, lose and revive overlay.")]
        private MochiOutcomePanel outcome;

        private float levelLabelRight;
        private TMP_Text resultHomeLabel;
        private int levelNumber;
        private bool homeAvailable;

        public event Action RestartRequested;
        public event Action CraneRequested;
        public event Action StationBellRequested;
        public event Action TreatRequested;
        public event Action ResultAccepted;
        public event Action ReviveRequested;
        public event Action GiveUpRequested;
        public event Action HomeRequested;
        public event Action SettingsRequested;
        public event Action CoinShopRequested;
        public bool ResultVisible => result.activeSelf || (outcome != null && outcome.IsOpen);
        internal bool HasRevivePanel => outcome != null;
        public bool SettingsOpen => popups != null && popups.IsOpen<SandDrop.SettingsPopup>();
        public bool HasOpenPopup => popups != null && popups.AnyOpen;

        public RectTransform GetBoosterRect(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.Crane: return crane != null ? crane.GetComponent<RectTransform>() : null;
                case BoosterType.StationBell: return stationBell != null ? stationBell.GetComponent<RectTransform>() : null;
                case BoosterType.Treat: return treat != null ? treat.GetComponent<RectTransform>() : null;
                default: return null;
            }
        }

        public RectTransform GetBoosterBadgeRect(BoosterType booster)
        {
            TMP_Text label = null;
            switch (booster)
            {
                case BoosterType.Crane: label = craneLabel; break;
                case BoosterType.StationBell: label = stationBellLabel; break;
                case BoosterType.Treat: label = treatLabel; break;
            }

            return label != null ? label.transform.parent as RectTransform : null;
        }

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
            stationBell.onClick.AddListener(StationBell);
            treat.onClick.AddListener(Treat);
            resultAction.onClick.AddListener(Accept);
            if (home != null)
                home.onClick.AddListener(OpenHome);
            if (settings != null)
                settings.onClick.AddListener(RequestSettings);
            if (coinPill != null)
                coinPill.Clicked += RequestCoinShop;
            if (resultHome != null)
                resultHome.onClick.AddListener(OpenHome);
            if (outcome != null)
            {
                outcome.Accepted += Accept;
                outcome.ReviveRequested += Revive;
                outcome.GiveUpRequested += GiveUp;
            }
        }

        private void OnDisable()
        {
            if (restart != null)
                restart.onClick.RemoveListener(Restart);
            crane.onClick.RemoveListener(Crane);
            stationBell.onClick.RemoveListener(StationBell);
            treat.onClick.RemoveListener(Treat);
            resultAction.onClick.RemoveListener(Accept);
            if (home != null)
                home.onClick.RemoveListener(OpenHome);
            if (settings != null)
                settings.onClick.RemoveListener(RequestSettings);
            if (coinPill != null)
                coinPill.Clicked -= RequestCoinShop;
            if (resultHome != null)
                resultHome.onClick.RemoveListener(OpenHome);
            if (outcome != null)
            {
                outcome.Accepted -= Accept;
                outcome.ReviveRequested -= Revive;
                outcome.GiveUpRequested -= GiveUp;
            }
        }

        private void Restart() => RestartRequested?.Invoke();
        private void Crane() => CraneRequested?.Invoke();
        private void StationBell() => StationBellRequested?.Invoke();
        private void Treat() => TreatRequested?.Invoke();
        private void Accept() => ResultAccepted?.Invoke();
        private void Revive() => ReviveRequested?.Invoke();
        private void GiveUp() => GiveUpRequested?.Invoke();
        private void OpenHome() => HomeRequested?.Invoke();
        private void RequestSettings() => SettingsRequested?.Invoke();
        private void RequestCoinShop() => CoinShopRequested?.Invoke();

        public void SetHomeAvailable(bool available)
        {
            homeAvailable = available;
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

        public bool OpenShop(int unlockedLevel, bool scrollToCoins, Action onClosed)
        {
            if (popups == null)
                return false;

            var popup = popups.Open<SandDrop.ShopOverlayPopup>(p => p.Setup(popups, unlockedLevel, scrollToCoins));
            if (onClosed != null)
                popup.Closed += onClosed;
            return true;
        }

        public bool OpenBoosterPurchase(BoosterType booster, int coinPrice,
            Action onBuyWithCoins, Action onFreeAd, Action onNotEnoughCoins, Action onClosed)
        {
            if (popups == null)
                return false;

            var popup = popups.Open<SandDrop.BoosterPurchasePopup>(p => p.Setup(
                booster, coinPrice, onBuyWithCoins, onFreeAd, onNotEnoughCoins));
            if (onClosed != null)
                popup.Closed += onClosed;
            return true;
        }

        public void ResetForLevel(int number, int total, string levelName)
        {
            levelNumber = number;
            levelLabel.text = $"Level {number}";
            HideResult();
            SetFeedback(string.Empty);
        }

        public void SetBoosters(int craneCount, bool craneFree, bool craneArmed,
            int bellCount, bool bellFree, int treatCount, bool treatFree, bool treatArmed)
        {
            SetBoosters(
                new BoosterSlotView(true, 1, craneCount, craneFree, craneArmed, false),
                new BoosterSlotView(true, 1, bellCount, bellFree, false, false),
                new BoosterSlotView(true, 1, treatCount, treatFree, treatArmed, false));
        }

        public void SetBoosters(BoosterSlotView craneView, BoosterSlotView bellView, BoosterSlotView treatView)
        {
            ApplyBoosterSlot(crane, craneIcon, craneLock, craneLabel, craneView);
            ApplyBoosterSlot(stationBell, stationBellIcon, stationBellLock, stationBellLabel, bellView);
            ApplyBoosterSlot(treat, treatIcon, treatLock, treatLabel, treatView);
        }

        private static void ApplyBoosterSlot(Button button, Image icon, GameObject lockObj, TMP_Text label, BoosterSlotView view)
        {
            if (lockObj != null)
                lockObj.SetActive(!view.Unlocked);

            if (!view.Unlocked)
            {
                if (label != null)
                    label.text = $"Lv.{view.UnlockLevel}";
                if (button != null)
                {
                    button.interactable = true;
                    button.transform.localScale = Vector3.one;
                    if (button.image != null)
                        button.image.color = new Color(0.6f, 0.62f, 0.68f, 1f);
                }
                if (icon != null)
                    icon.color = new Color(0.38f, 0.38f, 0.45f, 0.75f);
                return;
            }

            if (label != null)
            {
                if (view.Armed)
                    label.text = "X";
                else if (view.Free)
                    label.text = "FREE";
                else if (view.Count > 0)
                    label.SetText("{0:0}", view.Count);
                else
                    label.text = "+";
            }

            if (button != null)
            {
                button.interactable = view.Count > 0 || view.Free || view.CanBuy;
                button.transform.localScale = view.Armed ? Vector3.one * 1.12f : Vector3.one;
                if (button.image != null)
                    button.image.color = Color.white;
            }
            if (icon != null)
                icon.color = Color.white;
        }

        public void SetBoostersVisible(bool visible)
        {
            crane.gameObject.SetActive(visible);
            stationBell.gameObject.SetActive(visible);
            treat.gameObject.SetActive(visible);
        }

        public void SetFeedback(string message)
        {
            feedback.text = message;
            feedback.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        public void ShowExitConfirmation(bool restarting)
        {
            resultTitle.text = restarting ? "Restart level?" : "Leave the yard?";
            resultBody.text = "You’ll lose one heart.";
            resultLabel.text = restarting ? "Restart" : "Leave";
            if (resultHomeLabel != null)
                resultHomeLabel.text = "Stay";
            result.SetActive(true);
        }

        public void HideResult()
        {
            result.SetActive(false);
            if (outcome != null)
                outcome.Hide();
        }

        internal void ShowRevive(int extraSlots = 3) => outcome.ShowRevive(extraSlots);

        public void ShowResult(bool won, bool lastLevel, bool needsLives = false)
        {
            if (outcome != null)
            {
                if (won)
                    outcome.ShowWin(lastLevel ? (homeAvailable ? "Home" : "Play again") : $"Level {levelNumber + 1}");
                else
                    outcome.ShowLoss(needsLives);
                return;
            }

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

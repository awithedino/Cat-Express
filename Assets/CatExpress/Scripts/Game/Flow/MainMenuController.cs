using System;
using System.Collections.Generic;
using CatExpress.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private enum Tab { Shop, Home, Gallery }

        [Serializable]
        private sealed class Offer
        {
            [SerializeField] private string title;
            [SerializeField, Min(0)] private int coins;
            [SerializeField, Min(0)] private int crane;
            [UnityEngine.Serialization.FormerlySerializedAs("extraLoop")]
            [SerializeField, Min(0)] private int stationBell;
            [SerializeField, Min(0)] private int treat;
            [SerializeField, Min(0)] private int coinPrice;
            [SerializeField] private string demoPrice;

            public Offer(string title, int coins, int crane, int stationBell, int coinPrice, string demoPrice = null)
                : this(title, coins, crane, stationBell, 0, coinPrice, demoPrice)
            {
            }

            public Offer(string title, int coins, int crane, int stationBell, int treat, int coinPrice, string demoPrice = null)
            {
                this.title = title;
                this.coins = coins;
                this.crane = crane;
                this.stationBell = stationBell;
                this.treat = treat;
                this.coinPrice = coinPrice;
                this.demoPrice = demoPrice;
            }

            public string Title => title;
            public int Coins => coins;
            public int Crane => crane;
            public int StationBell => stationBell;
            public int Treat => treat;
            public int CoinPrice => coinPrice;
            public bool IsDemoPurchase => !string.IsNullOrEmpty(demoPrice);
            public string PriceLabel => IsDemoPurchase ? $"Demo · {demoPrice}" : $"{coinPrice:N0} coins";

            public string Contents
            {
                get
                {
                    var items = new List<string>(4);
                    if (coins > 0) items.Add($"{coins:N0} coins");
                    if (crane > 0) items.Add($"Crane ×{crane}");
                    if (stationBell > 0) items.Add($"Station Bell ×{stationBell}");
                    if (treat > 0) items.Add($"Treat ×{treat}");
                    return string.Join(" · ", items);
                }
            }

            public string CardLabel => string.IsNullOrEmpty(title) ? $"{Contents}\n{PriceLabel}" : $"{title}\n{Contents}\n{PriceLabel}";
        }

        [SerializeField, Tooltip("Canonical production playlist.")]
        private LevelDatabase levelDatabase;
        [SerializeField, Tooltip("Persistent scene transition prefab.")]
        private TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Shared starting wallet, lives and refill tuning.")]
        private EconomyConfig economyConfig;
        [SerializeField, Tooltip("Starts the saved level.")]
        private Button playButton;
        [SerializeField, Tooltip("Play or Replay label.")]
        private TMP_Text playLabel;
        [SerializeField, Tooltip("Saved level on the hanging station sign.")]
        private TMP_Text levelSign;
        [SerializeField, Tooltip("Tab selection buttons.")]
        private Button shopTabButton, homeTabButton, galleryTabButton;
        [SerializeField, Tooltip("Home, Shop and Gallery content roots.")]
        private GameObject homeTab, shopTab, galleryTab;
        [SerializeField, Tooltip("Header buttons for the shop, lives and settings.")]
        private Button coinsButton, livesButton, settingsButton;
        [SerializeField, Tooltip("Opens the chest availability panel.")]
        private Button chestButton;
        [SerializeField, Tooltip("Live wallet and heart labels.")]
        private TMP_Text coinLabel, livesLabel;
        [SerializeField, Tooltip("Shop operation feedback.")]
        private TMP_Text feedback;
        [SerializeField, Tooltip("Scrollable shop and the start of its coins section.")]
        private ScrollRect shopScroll;
        [SerializeField, Tooltip("Anchor reached from the coin pill.")]
        private RectTransform coinSection;
        [SerializeField, Tooltip("Shared dim and modal panel.")]
        private GameObject popup;
        [SerializeField, Tooltip("Card resized for simple prompts and the full settings list.")]
        private RectTransform popupPanel;
        [SerializeField, Min(1), Tooltip("Height of lives and purchase cards in canvas units.")]
        private float compactPopupHeight = 600f;
        [SerializeField, Min(1), Tooltip("Height of the settings card in canvas units.")]
        private float settingsPopupHeight = 980f;
        [SerializeField, Tooltip("Modal close, primary and secondary actions.")]
        private Button closePopup, popupPrimary, popupSecondary;
        [SerializeField, Tooltip("Modal title, description and action labels.")]
        private TMP_Text popupTitle, popupBody, popupPrimaryLabel, popupSecondaryLabel;
        [SerializeField, Tooltip("Visible only when the settings modal is open.")]
        private GameObject settingsRows;
        [SerializeField, Tooltip("Persisted sound, music, haptic and motion controls.")]
        private Toggle sound, music, haptics, reducedMotion;
        [SerializeField, Tooltip("Product buttons in catalog order.")]
        private Button[] bundleButtons, coinPackButtons, boosterButtons;
        [SerializeField, Min(0), Tooltip("How long shop feedback stays visible.")]
        private float feedbackSeconds = 3f;
        [SerializeField, Tooltip("Demo bundles. No payment is requested.")]
        private Offer[] bundles =
        {
            new Offer("Starter Pack", 500, 1, 1, 0, "4.99 USD"),
            new Offer("Small Bundle", 1500, 1, 1, 0, "9.99 USD"),
            new Offer("Medium Bundle", 3000, 1, 1, 0, "19.99 USD"),
            new Offer("Large Bundle", 6000, 1, 1, 0, "39.99 USD")
        };
        [SerializeField, Tooltip("Demo coin packs. No payment is requested.")]
        private Offer[] coinPacks =
        {
            new Offer(null, 500, 0, 0, 0, "2.49 USD"),
            new Offer(null, 2500, 0, 0, 0, "9.49 USD"),
            new Offer(null, 5000, 0, 0, 0, "17.99 USD"),
            new Offer(null, 12500, 0, 0, 0, "34.99 USD"),
            new Offer(null, 25000, 0, 0, 0, "64.99 USD"),
            new Offer(null, 50000, 0, 0, 0, "119.99 USD")
        };
        [SerializeField, Tooltip("Booster offers purchased with the saved coin balance.")]
        private Offer[] boosters =
        {
            new Offer(null, 0, 1, 0, 120),
            new Offer(null, 0, 0, 1, 100),
            new Offer("Yard Pack", 0, 8, 8, 1500)
        };

        private readonly Dictionary<Button, UnityAction> bindings = new Dictionary<Button, UnityAction>();
        private Action primaryAction;
        private Action secondaryAction;
        private bool showingLives;
        private bool resumeAfterRefill;
        private float refreshAt;
        private float feedbackUntil;
        private int refillPrice;
        private void Awake()
        {
            Require(levelDatabase, nameof(levelDatabase));
            Require(transitionPrefab, nameof(transitionPrefab));
            Require(playLabel, nameof(playLabel));
            Require(levelSign, nameof(levelSign));
            Require(coinLabel, nameof(coinLabel));
            Require(livesLabel, nameof(livesLabel));
            Require(feedback, nameof(feedback));
            Require(shopScroll, nameof(shopScroll));
            Require(coinSection, nameof(coinSection));
            Require(homeTab, nameof(homeTab));
            Require(shopTab, nameof(shopTab));
            Require(galleryTab, nameof(galleryTab));
            Require(popup, nameof(popup));
            Require(popupPanel, nameof(popupPanel));
            Require(popupTitle, nameof(popupTitle));
            Require(popupBody, nameof(popupBody));
            Require(popupPrimaryLabel, nameof(popupPrimaryLabel));
            Require(popupSecondaryLabel, nameof(popupSecondaryLabel));
            Require(settingsRows, nameof(settingsRows));
            Require(sound, nameof(sound));
            Require(music, nameof(music));
            Require(haptics, nameof(haptics));
            Require(reducedMotion, nameof(reducedMotion));
        }

        private void OnEnable()
        {
            Bind(playButton, nameof(playButton), Play);
            Bind(shopTabButton, nameof(shopTabButton), () => SelectTab(Tab.Shop));
            Bind(homeTabButton, nameof(homeTabButton), () => SelectTab(Tab.Home));
            Bind(galleryTabButton, nameof(galleryTabButton), () => SelectTab(Tab.Gallery));
            Bind(coinsButton, nameof(coinsButton), OpenCoins);
            Bind(livesButton, nameof(livesButton), () => ShowLives(false));
            Bind(settingsButton, nameof(settingsButton), ShowSettings);
            Bind(chestButton, nameof(chestButton), () => ShowPopup("Station chest", "Chest rewards are coming soon.", "OK", ClosePopup));
            Bind(closePopup, nameof(closePopup), ClosePopup);
            Bind(popupPrimary, nameof(popupPrimary), () => primaryAction?.Invoke());
            Bind(popupSecondary, nameof(popupSecondary), () => secondaryAction?.Invoke());
            BindOffers(bundleButtons, bundles, nameof(bundleButtons));
            BindOffers(coinPackButtons, coinPacks, nameof(coinPackButtons));
            BindOffers(boosterButtons, boosters, nameof(boosterButtons));
            sound.onValueChanged.AddListener(SettingsChanged);
            music.onValueChanged.AddListener(SettingsChanged);
            haptics.onValueChanged.AddListener(SettingsChanged);
            reducedMotion.onValueChanged.AddListener(SettingsChanged);
        }

        private void OnDisable()
        {
            foreach (var binding in bindings)
                binding.Key.onClick.RemoveListener(binding.Value);
            bindings.Clear();
            sound.onValueChanged.RemoveListener(SettingsChanged);
            music.onValueChanged.RemoveListener(SettingsChanged);
            haptics.onValueChanged.RemoveListener(SettingsChanged);
            reducedMotion.onValueChanged.RemoveListener(SettingsChanged);
        }

        private void Start()
        {
            if (!AppFlow.IsSessionActive)
                AppFlow.ConfigureEconomy(economyConfig);
            AppFlow.BeginSession(transitionPrefab);
            refillPrice = (economyConfig != null ? economyConfig.ToTuning() : EconomyTuning.Defaults()).RefillPrice;
            var level = AppFlow.StartingLevelIndex(levelDatabase) + 1;
            var completed = AppFlow.HasCompletedPlaylist(levelDatabase);
            playLabel.text = completed ? "Replay" : "Play";
            levelSign.text = completed ? $"LEVEL {level} CLEARED" : $"LEVEL {level}";
            ClosePopup();
            Say(string.Empty);
            SelectTab(Tab.Home);
            Refresh();
            if (AppFlow.RefillRequested)
            {
                AppFlow.RefillRequested = false;
                ShowLives(true);
            }
            AppFlow.RevealIfReady();
        }

        private void Update()
        {
            if (popup.activeSelf && Input.GetKeyDown(KeyCode.Escape)) ClosePopup();
            if (feedbackUntil > 0f && Time.unscaledTime >= feedbackUntil)
            {
                Say(string.Empty);
            }

            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + 1f;
            Refresh();
        }

        private void Play()
        {
            if (AppFlow.IsTransitioning || popup.activeSelf) return;
            if (AppFlow.Economy.Hearts == 0)
                ShowLives(true);
            else
                AppFlow.EnterGame();
        }

        private void SelectTab(Tab tab)
        {
            homeTab.SetActive(tab == Tab.Home);
            shopTab.SetActive(tab == Tab.Shop);
            galleryTab.SetActive(tab == Tab.Gallery);
            shopTabButton.interactable = tab != Tab.Shop;
            homeTabButton.interactable = tab != Tab.Home;
            galleryTabButton.interactable = tab != Tab.Gallery;
            if (tab != Tab.Shop) return;
            Canvas.ForceUpdateCanvases();
            shopScroll.StopMovement();
            shopScroll.verticalNormalizedPosition = 1f;
        }

        private void OpenCoins()
        {
            SelectTab(Tab.Shop);
            var view = shopScroll.viewport;
            var content = shopScroll.content;
            var coinBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view, coinSection);
            var position = content.anchoredPosition;
            position.y = Mathf.Clamp(position.y + view.rect.yMax - coinBounds.max.y, 0f, Mathf.Max(0f, content.rect.height - view.rect.height));
            content.anchoredPosition = position;
        }

        private void ShowLives(bool continueToGame)
        {
            var economy = AppFlow.Economy;
            if (economy.Hearts >= economy.MaxHearts)
            {
                ShowPopup("Lives", $"All {economy.MaxHearts} hearts are full.", "OK", ClosePopup);
                return;
            }

            ShowPopup(economy.Hearts == 0 ? "Out of hearts" : "Lives", string.Empty, string.Empty, Refill,
                "Demo ad +1", GrantHeart);
            showingLives = true;
            resumeAfterRefill = continueToGame;
            Refresh();
        }

        private void Refill()
        {
            if (AppFlow.TryRefillHearts())
                CompleteRefill();
            else
                ShowPopup("Need more coins", "Visit the shop for coins, or wait for the next heart.", "Shop", () => { ClosePopup(); OpenCoins(); },
                    "Back", () => ShowLives(resumeAfterRefill));
        }

        private void GrantHeart()
        {
            if (AppFlow.GrantHeart()) CompleteRefill();
        }

        private void CompleteRefill()
        {
            var start = resumeAfterRefill;
            ClosePopup();
            Refresh();
            if (start && AppFlow.Economy.Hearts > 0) AppFlow.EnterGame();
        }

        private void ShowSettings()
        {
            sound.SetIsOnWithoutNotify(AppFlow.SoundEnabled);
            music.SetIsOnWithoutNotify(AppFlow.MusicEnabled);
            haptics.SetIsOnWithoutNotify(AppFlow.HapticsEnabled);
            reducedMotion.SetIsOnWithoutNotify(AppFlow.ReducedMotion);
            ShowPopup("Settings", string.Empty, "Done", ClosePopup);
            popupPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, settingsPopupHeight);
            settingsRows.SetActive(true);
        }

        private void SettingsChanged(bool value) => AppFlow.SetSettings(sound.isOn, music.isOn, haptics.isOn, reducedMotion.isOn);

        private void SelectOffer(Offer offer)
        {
            if (offer.IsDemoPurchase)
            {
                var title = string.IsNullOrEmpty(offer.Title) ? "Coin pack" : offer.Title;
                ShowPopup(title, $"{offer.Contents}\n{offer.PriceLabel}\nNo charge is made.", "Confirm", () => ConfirmDemo(offer),
                    "Cancel", ClosePopup);
                return;
            }

            if (AppFlow.TryBuyBoosters(offer.CoinPrice, offer.Crane, offer.StationBell, offer.Treat))
                Say($"Added {offer.Contents}");
            else
            {
                OpenCoins();
                Say("Not enough coins");
            }
            Refresh();
        }

        private void ConfirmDemo(Offer offer)
        {
            ClosePopup();
            Say(AppFlow.GrantDemoPurchase(offer.Coins, offer.Crane, offer.StationBell, offer.Treat) ? $"Added {offer.Contents}" : "Purchase could not be saved");
            Refresh();
        }

        private void Refresh()
        {
            var economy = AppFlow.Economy;
            coinLabel.text = $"{economy.Coins:N0}";
            var cooldown = economy.Hearts >= economy.MaxHearts
                ? "Full"
                : TimeSpan.FromSeconds(economy.SecondsToHeart).ToString(@"mm\:ss");
            livesLabel.text = $"{economy.Hearts}/{economy.MaxHearts}  {cooldown}";
            if (!showingLives) return;
            popupTitle.text = economy.Hearts == 0 ? "Out of hearts" : "Lives";
            popupBody.text = economy.Hearts >= economy.MaxHearts
                ? $"All {economy.MaxHearts} hearts are full."
                : $"{economy.Hearts}/{economy.MaxHearts} hearts\nNext heart in {cooldown}";
            popupPrimaryLabel.text = economy.FirstRefillFree ? "Free refill" : $"Refill · {refillPrice:N0} coins";
            popupPrimary.interactable = economy.Hearts < economy.MaxHearts;
            popupSecondary.interactable = economy.Hearts < economy.MaxHearts;
        }

        private void Say(string message)
        {
            feedback.text = message;
            var visible = !string.IsNullOrEmpty(message);
            feedback.gameObject.SetActive(visible);
            feedbackUntil = visible ? Time.unscaledTime + feedbackSeconds : 0f;
        }

        private void ShowPopup(string title, string body, string primary, Action onPrimary, string secondary = null, Action onSecondary = null)
        {
            showingLives = false;
            popupPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, compactPopupHeight);
            settingsRows.SetActive(false);
            popupTitle.text = title;
            popupBody.text = body;
            popupPrimaryLabel.text = primary;
            popupSecondaryLabel.text = secondary ?? string.Empty;
            popupPrimary.interactable = true;
            popupSecondary.interactable = true;
            popupSecondary.gameObject.SetActive(onSecondary != null);
            var primaryPosition = (RectTransform)popupPrimary.transform;
            var secondaryPosition = (RectTransform)popupSecondary.transform;
            primaryPosition.anchoredPosition = new Vector2(onSecondary != null ? -secondaryPosition.anchoredPosition.x : 0f,
                primaryPosition.anchoredPosition.y);
            primaryAction = onPrimary;
            secondaryAction = onSecondary;
            popup.SetActive(true);
        }

        private void ClosePopup()
        {
            popup.SetActive(false);
            showingLives = false;
            resumeAfterRefill = false;
            primaryAction = null;
            secondaryAction = null;
        }

        private void Bind(Button button, string field, UnityAction action)
        {
            Require(button, field);
            var modalButton = button == closePopup || button == popupPrimary || button == popupSecondary;
            UnityAction guarded = () =>
            {
                if (!AppFlow.IsTransitioning && popup.activeSelf == modalButton)
                    action();
            };
            bindings.Add(button, guarded);
            button.onClick.AddListener(guarded);
        }

        private void BindOffers(Button[] buttons, Offer[] offers, string field)
        {
            if (buttons == null || offers == null || buttons.Length != offers.Length)
                throw new InvalidOperationException($"MainMenuController.{field} needs one button per offer.");
            for (var i = 0; i < offers.Length; i++)
            {
                var offer = offers[i];
                var button = Require(buttons[i], $"{field}[{i}]");
                var label = Require(button.GetComponentInChildren<TMP_Text>(true), $"{field}[{i}] label");
                label.text = offer.CardLabel;
                Bind(button, field, () => SelectOffer(offer));
            }
        }

        private static T Require<T>(T value, string field) where T : UnityEngine.Object
        {
            if (value == null) throw new InvalidOperationException($"MainMenuController.{field} is required.");
            return value;
        }
    }
}

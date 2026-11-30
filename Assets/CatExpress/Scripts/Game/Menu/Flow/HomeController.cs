using CatExpress.Game;
using SandDrop.Presentation;
using UnityEngine;

namespace SandDrop
{
    /// <summary>The main menu scene's controller: sets up the services, switches tabs and opens the popups the top bar asks for.</summary>
    public sealed class HomeController : MonoBehaviour
    {
        [SerializeField, Tooltip("Cat Express production playlist.")] CatExpress.Game.LevelDatabase levelDatabase;
        [SerializeField, Tooltip("Cat Express scene transition prefab.")] CatExpress.Game.TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Cat Express wallet and heart tuning.")] CatExpress.Game.EconomyConfig economyConfig;
        [SerializeField] PopupManager popups;
        [SerializeField] TopbarView topbar;
        [SerializeField] NavBar navBar;
        [SerializeField] TabView shopTab;
        [SerializeField] ShopTabView shopView;
        [SerializeField] TabView homeTab;
        [SerializeField] TabView galleryTab;
        [SerializeField] HomeTabView homeView;
        [SerializeField, Tooltip("Train and track shown on the Home tab.")] HomeTrainPass homeTrain;
        bool _shopReady;

        void Start()
        {
            AppFlow.ConfigureEconomy(UiParts.Need(economyConfig, this, nameof(economyConfig)));
            AppFlow.BeginSession(UiParts.Need(transitionPrefab, this, nameof(transitionPrefab)));
            UiParts.Need(levelDatabase, this, nameof(levelDatabase));
            AppFlow.EnsureBoostersUnlocked(levelDatabase);
            UiParts.Need(shopView, this, nameof(shopView));
            UiParts.Need(shopTab, this, nameof(shopTab)).Hide();
            UiParts.Need(homeTab, this, nameof(homeTab));
            UiParts.Need(galleryTab, this, nameof(galleryTab)).Hide();
            Tab(navBar.Current).Show(true);
            UiParts.Need(homeTrain, this, nameof(homeTrain)).gameObject.SetActive(navBar.Current == NavTab.Home);
            if (navBar.Current == NavTab.Shop) Shop().ScrollToTop();
            homeView.SetLevel(AppFlow.StartingLevelIndex(levelDatabase) + 1, AppFlow.HasCompletedPlaylist(levelDatabase));
            if (AppFlow.RefillRequested)
            {
                AppFlow.RefillRequested = false;
                if (AppFlow.Economy.Hearts == 0) OpenRefill(StartLevel);
            }
            AppFlow.RevealIfReady();
        }

        void OnEnable()
        {
            UiParts.Need(topbar, this, nameof(topbar)).CoinsClicked += GoToShopCoins;
            topbar.LivesClicked += OpenLives;
            topbar.SettingsClicked += OpenSettings;
            UiParts.Need(navBar, this, nameof(navBar)).TabSelected += OnTabSelected;
            UiParts.Need(homeView, this, nameof(homeView)).ChestClicked += OpenChestSoon;
            homeView.PlayClicked += OnPlayClicked;
        }

        void OnDisable()
        {
            if (topbar != null) { topbar.CoinsClicked -= GoToShopCoins; topbar.LivesClicked -= OpenLives; topbar.SettingsClicked -= OpenSettings; }
            if (navBar != null) navBar.TabSelected -= OnTabSelected;
            if (homeView != null) { homeView.ChestClicked -= OpenChestSoon; homeView.PlayClicked -= OnPlayClicked; }
        }

        TabView Tab(NavTab tab) => tab == NavTab.Shop ? shopTab : tab == NavTab.Gallery ? galleryTab : homeTab;

        void OnTabSelected(NavChange change)
        {
            Tab(change.Hide).Hide();
            Tab(change.Show).Show(false);
            homeTrain.gameObject.SetActive(change.Show == NavTab.Home);
            if (change.Show == NavTab.Shop) Shop().ScrollToTop();
        }

        // The Shop stays switched off, and unfilled, until the first time it is opened.
        ShopTabView Shop()
        {
            if (_shopReady) return shopView;
            shopView.Setup(UiParts.Need(popups, this, nameof(popups)), AppFlow.UnlockedLevelNumber(levelDatabase));
            _shopReady = true;
            return shopView;
        }

        // The coin "+" opens the Shop tab at its Coins section; when the Shop is already open it just scrolls there.
        void GoToShopCoins()
        {
            bool open = navBar.Current == NavTab.Shop;
            navBar.Select(NavTab.Shop);
            Shop().ScrollToCoins(!open);
        }

        // Full lives need no refill: a one-line popup says so.
        void OpenLives()
        {
            if (AppFlow.IsTransitioning || popups.AnyOpen) return;
            var lives = AppFlow.Economy;
            if (lives.Hearts >= lives.MaxHearts)
                popups.Open<ComingSoonPopup>(p => p.Setup("Your lives are full!", "Lives"));
            else
                OpenRefill(null);
        }

        // No lives: the Lives popup opens first and the level starts once the player refills.
        void OnPlayClicked()
        {
            if (AppFlow.IsTransitioning || popups.AnyOpen) return;
            if (AppFlow.Economy.Hearts > 0) StartLevel();
            else OpenRefill(StartLevel);
        }

        void OpenRefill(System.Action resume) =>
            popups.Open<LivesPopup>(p => p.Setup(resume,
                () => popups.Open<ComingSoonPopup>(notice =>
                    notice.Setup("Visit the Shop for coins or wait for the next heart.", "Need more coins"))));

        void StartLevel() => AppFlow.EnterGame();

        // Restart and Home mean nothing in the menu: passing null hides them.
        void OpenSettings() => UiParts.Need(popups, this, nameof(popups)).Open<SettingsPopup>(p => p.Setup(null, null,
            () => popups.Open<ComingSoonPopup>(c => c.Setup("Privacy Policy is coming soon!"))));

        void OpenChestSoon() => UiParts.Need(popups, this, nameof(popups)).Open<ComingSoonPopup>(p => p.Setup("Coming soon!"));
    }
}

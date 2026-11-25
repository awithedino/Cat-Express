using System;
using SandDrop.Presentation;
using UnityEngine;

namespace SandDrop
{
    /// <summary>The main menu's bottom bar: three slots (Shop, Home, Gallery) and the tab that is open. The rules live in NavBarModel.</summary>
    public sealed class NavBar : MonoBehaviour
    {
        [SerializeField] NavItem shop;
        [SerializeField] NavItem home;
        [SerializeField] NavItem gallery;
        [SerializeField] NavTab startTab = NavTab.Home;

        NavBarModel _model;

        public NavTab Current => _model.Current;

        public event Action<NavChange> TabSelected;

        void Awake()
        {
            _model = new NavBarModel(startTab);
            shop = UiParts.Need(shop, this, nameof(shop));
            home = UiParts.Need(home, this, nameof(home));
            gallery = UiParts.Need(gallery, this, nameof(gallery));
            shop.Setup(() => Select(NavTab.Shop));
            home.Setup(() => Select(NavTab.Home));
            gallery.Setup(() => Select(NavTab.Gallery));
            Show(true);
        }

        public void Select(NavTab tab)
        {
            var change = _model.Select(tab);
            if (!change.Changed) return;
            Show(false);
            TabSelected?.Invoke(change);
        }

        void Show(bool instant)
        {
            shop.SetSelected(_model.Current == NavTab.Shop, instant);
            home.SetSelected(_model.Current == NavTab.Home, instant);
            gallery.SetSelected(_model.Current == NavTab.Gallery, instant);
        }
    }
}

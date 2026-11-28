using System;
using CatExpress.Core.Flow;
using CatExpress.Game;

namespace SandDrop
{
    internal static class ShopActions
    {
        public static void BuyCoins(PopupManager popups, int coins, string price, Action<string> say)
        {
            Confirm(popups, $"{coins:N0} coins", price,
                () => AppFlow.GrantDemoPurchase(coins, 0, 0, 0), say);
        }

        public static void BuyBundle(PopupManager popups, ShopConfig.Bundle bundle, Action<string> say)
        {
            Confirm(popups, bundle.title, bundle.price,
                () => AppFlow.GrantDemoPurchase(bundle.coins, bundle.selectAny, bundle.swap, bundle.flare), say);
        }

        public static bool BuyBoosters(int price, int count, Action<string> say, params BoosterId[] ids)
        {
            var crane = Array.IndexOf(ids, BoosterId.SelectAny) >= 0 ? count : 0;
            var stationBell = Array.IndexOf(ids, BoosterId.Swap) >= 0 ? count : 0;
            var treat = Array.IndexOf(ids, BoosterId.Flare) >= 0 ? count : 0;
            var bought = AppFlow.TryBuyBoosters(price, crane, stationBell, treat);
            say(bought ? "Boosters added" : "Purchase unavailable. Check your coin balance.");
            return bought;
        }

        private static void Confirm(PopupManager popups, string product, string price, Func<bool> grant, Action<string> say)
        {
            popups.Open<ConfirmPurchasePopup>(popup => popup.Setup(product, "Demo - " + price,
                () => say(grant() ? $"{product} added (demo purchase)" : "Could not save the purchase."),
                () => say("Purchase cancelled")));
        }
    }
}

using System;
using UnityEngine;

namespace SandDrop
{
    /// <summary>What the Shop tab sells: the four bundles, the three coin-priced booster packs and the mega pack. Coin packs live in CoinShopPopup.Packs.</summary>
    [CreateAssetMenu(menuName = "SandDrop/Shop Config", fileName = "ShopConfig")]
    public sealed class ShopConfig : ScriptableObject
    {
        [Serializable]
        public struct Bundle
        {
            public string title;
            [Min(0)] public int coins;
            [Min(0)] public int selectAny, swap, flare;
            [Tooltip("Shown on the buy button; a demo purchase, nothing is charged.")] public string price;
        }

        [Serializable]
        public struct BoosterPack
        {
            public BoosterId id;
            [Min(1)] public int count;
            [Min(0)] public int coinPrice;
        }

        [Serializable]
        public struct MegaPack
        {
            [Tooltip("How many of each booster the pack gives.")] [Min(1)] public int eachCount;
            [Min(0)] public int coinPrice;
        }

        [SerializeField]
        Bundle[] bundles =
        {
            new Bundle { title = "STARTER PACK", coins = 500, selectAny = 1, swap = 1, flare = 1, price = "4.99 USD" },
            new Bundle { title = "SMALL BUNDLE", coins = 1500, selectAny = 1, swap = 1, flare = 1, price = "9.99 USD" },
            new Bundle { title = "MEDIUM BUNDLE", coins = 3000, selectAny = 1, swap = 1, flare = 1, price = "19.99 USD" },
            new Bundle { title = "LARGE BUNDLE", coins = 6000, selectAny = 1, swap = 1, flare = 1, price = "39.99 USD" },
        };

        [Tooltip("Shown in this order: Select Any, Swap, Flare.")]
        [SerializeField]
        BoosterPack[] boosterPacks =
        {
            new BoosterPack { id = BoosterId.SelectAny, count = 10, coinPrice = 50 },
            new BoosterPack { id = BoosterId.Swap, count = 5, coinPrice = 200 },
            new BoosterPack { id = BoosterId.Flare, count = 5, coinPrice = 1000 },
        };

        [SerializeField] MegaPack megaPack = new MegaPack { eachCount = 8, coinPrice = 5000 };

        public Bundle[] Bundles => bundles;
        public BoosterPack[] BoosterPacks => boosterPacks;
        public MegaPack Mega => megaPack;
    }
}

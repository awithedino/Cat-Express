using CatExpress.Core.Flow;
using UnityEngine;
using UnityEngine.Serialization;

namespace CatExpress.Game
{
    [CreateAssetMenu(menuName = "CatExpress/Config/Economy")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [SerializeField, Min(1), Tooltip("Maximum hearts.")] private int maxHearts = 5;
        [SerializeField, Min(1), Tooltip("Seconds to regenerate one heart.")] private int heartRefillSeconds = 1800;
        [SerializeField, Min(0), Tooltip("Coins for a full refill after the first free one.")] private int fullRefillPrice = 300;
        [SerializeField, Min(0), Tooltip("Coins granted to a new or migrated save.")] private int startingCoins = 1000;
        [SerializeField, Min(0), Tooltip("Initial Crane boosters.")] private int startingCrane = 1;
        [FormerlySerializedAs("startingExtraLoop")]
        [SerializeField, Min(0), Tooltip("Initial Station Bell boosters.")] private int startingStationBell = 1;
        [SerializeField, Min(0), Tooltip("Initial Treat boosters.")] private int startingTreat = 1;
        [SerializeField, Min(0), Tooltip("Coins for advancing a level.")] private int winCoins = 20;
        [SerializeField, Min(0), Tooltip("Additional coins for a win without toots.")] private int perfectCoins = 10;

        public bool IsValid => maxHearts > 0 && heartRefillSeconds > 0 && fullRefillPrice >= 0 && startingCoins >= 0 &&
            startingCrane >= 0 && startingStationBell >= 0 && startingTreat >= 0 && winCoins >= 0 && perfectCoins >= 0;

        public EconomyTuning ToTuning() => new EconomyTuning(maxHearts, heartRefillSeconds, fullRefillPrice,
            startingCoins, startingCrane, startingStationBell, startingTreat, winCoins, perfectCoins);

        private void OnValidate() { if (!IsValid) Debug.LogError("EconomyConfig has invalid values.", this); }
    }
}

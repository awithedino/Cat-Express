using System;

namespace CatExpress.Core.Flow
{
    public sealed class EconomyTuning
    {
        public int MaxHearts { get; }
        public int RefillSeconds { get; }
        public int RefillPrice { get; }
        public int StartingCoins { get; }
        public int StartingCrane { get; }
        public int StartingStationBell { get; }
        public int StartingTreat { get; }
        public int WinCoins { get; }
        public int PerfectCoins { get; }

        public EconomyTuning(int maxHearts, int refillSeconds, int refillPrice, int startingCoins,
            int startingCrane, int startingStationBell, int startingTreat, int winCoins, int perfectCoins)
        {
            if (maxHearts <= 0 || refillSeconds <= 0 || refillPrice < 0 || startingCoins < 0 ||
                startingCrane < 0 || startingStationBell < 0 || startingTreat < 0 || winCoins < 0 || perfectCoins < 0)
                throw new ArgumentOutOfRangeException(nameof(maxHearts), "Invalid economy tuning.");
            MaxHearts = maxHearts; RefillSeconds = refillSeconds; RefillPrice = refillPrice;
            StartingCoins = startingCoins; StartingCrane = startingCrane; StartingStationBell = startingStationBell;
            StartingTreat = startingTreat; WinCoins = winCoins; PerfectCoins = perfectCoins;
        }

        public static EconomyTuning Defaults() => new EconomyTuning(5, 1800, 300, 1000, 1, 1, 1, 20, 10);

        public SaveData NewSave() => new SaveData
        {
            coins = StartingCoins, hearts = MaxHearts,
            crane = StartingCrane, stationBell = StartingStationBell, treat = StartingTreat,
            firstCraneFree = true, firstStationBellFree = true, firstTreatFree = true
        };
    }
}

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
        public int StartingExtraLoop { get; }
        public int WinCoins { get; }
        public int PerfectCoins { get; }

        public EconomyTuning(int maxHearts, int refillSeconds, int refillPrice, int startingCoins,
            int startingCrane, int startingExtraLoop, int winCoins, int perfectCoins)
        {
            if (maxHearts <= 0 || refillSeconds <= 0 || refillPrice < 0 || startingCoins < 0 ||
                startingCrane < 0 || startingExtraLoop < 0 || winCoins < 0 || perfectCoins < 0)
                throw new ArgumentOutOfRangeException(nameof(maxHearts), "Invalid economy tuning.");
            MaxHearts = maxHearts; RefillSeconds = refillSeconds; RefillPrice = refillPrice;
            StartingCoins = startingCoins; StartingCrane = startingCrane; StartingExtraLoop = startingExtraLoop;
            WinCoins = winCoins; PerfectCoins = perfectCoins;
        }

        public static EconomyTuning Defaults() => new EconomyTuning(5, 1800, 300, 1000, 1, 1, 20, 10);

        public SaveData NewSave() => new SaveData
        {
            coins = StartingCoins, hearts = MaxHearts, crane = StartingCrane, extraLoop = StartingExtraLoop
        };
    }
}

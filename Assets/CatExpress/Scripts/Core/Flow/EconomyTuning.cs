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
        public int CraneUnlockLevel { get; }
        public int StationBellUnlockLevel { get; }
        public int TreatUnlockLevel { get; }
        public int CranePrice { get; }
        public int StationBellPrice { get; }
        public int TreatPrice { get; }
        public int UnlockGrantStock { get; }

        public EconomyTuning(int maxHearts, int refillSeconds, int refillPrice, int startingCoins,
            int startingCrane, int startingStationBell, int startingTreat, int winCoins, int perfectCoins)
            : this(maxHearts, refillSeconds, refillPrice, startingCoins,
                startingCrane, startingStationBell, startingTreat, winCoins, perfectCoins,
                4, 9, 16, 100, 150, 200, 1)
        {
        }

        public EconomyTuning(int maxHearts, int refillSeconds, int refillPrice, int startingCoins,
            int startingCrane, int startingStationBell, int startingTreat, int winCoins, int perfectCoins,
            int craneUnlockLevel, int stationBellUnlockLevel, int treatUnlockLevel,
            int cranePrice, int stationBellPrice, int treatPrice, int unlockGrantStock)
        {
            if (maxHearts <= 0 || refillSeconds <= 0 || refillPrice < 0 || startingCoins < 0 ||
                startingCrane < 0 || startingStationBell < 0 || startingTreat < 0 || winCoins < 0 || perfectCoins < 0 ||
                craneUnlockLevel < 1 || stationBellUnlockLevel < 1 || treatUnlockLevel < 1 ||
                cranePrice < 0 || stationBellPrice < 0 || treatPrice < 0 || unlockGrantStock < 0)
                throw new ArgumentOutOfRangeException(nameof(maxHearts), "Invalid economy tuning.");
            MaxHearts = maxHearts; RefillSeconds = refillSeconds; RefillPrice = refillPrice;
            StartingCoins = startingCoins; StartingCrane = startingCrane; StartingStationBell = startingStationBell;
            StartingTreat = startingTreat; WinCoins = winCoins; PerfectCoins = perfectCoins;
            CraneUnlockLevel = craneUnlockLevel; StationBellUnlockLevel = stationBellUnlockLevel; TreatUnlockLevel = treatUnlockLevel;
            CranePrice = cranePrice; StationBellPrice = stationBellPrice; TreatPrice = treatPrice;
            UnlockGrantStock = unlockGrantStock;
        }

        public static EconomyTuning Defaults() => new EconomyTuning(5, 1800, 300, 1000, 0, 0, 0, 20, 10, 4, 9, 16, 100, 150, 200, 1);

        public SaveData NewSave() => new SaveData
        {
            coins = StartingCoins, hearts = MaxHearts,
            crane = StartingCrane, stationBell = StartingStationBell, treat = StartingTreat,
            firstCraneFree = StartingCrane > 0, firstStationBellFree = StartingStationBell > 0, firstTreatFree = StartingTreat > 0
        };
    }
}

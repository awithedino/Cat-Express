namespace CatExpress.Core.Flow
{
    public sealed class EconomySnapshot
    {
        public int Coins { get; }
        public int Hearts { get; }
        public int MaxHearts { get; }
        public int SecondsToHeart { get; }
        public int Crane { get; }
        public int StationBell { get; }
        public int Treat { get; }
        public bool FirstRefillFree { get; }
        public bool FirstCraneFree { get; }
        public bool FirstStationBellFree { get; }
        public bool FirstTreatFree { get; }

        public EconomySnapshot(SaveData save, EconomyTuning tuning, long now)
        {
            var current = save.Copy();
            EconomyRules.Refresh(current, tuning, now);
            Coins = current.coins; Hearts = current.hearts; MaxHearts = tuning.MaxHearts;
            var remaining = System.Math.Max(0, current.nextHeartUtc - now);
            SecondsToHeart = current.hearts >= tuning.MaxHearts ? 0 : (int)System.Math.Min(int.MaxValue, remaining / 1000 + (remaining % 1000 == 0 ? 0 : 1));
            Crane = current.crane; StationBell = current.stationBell; Treat = current.treat;
            FirstRefillFree = current.firstRefillFree;
            FirstCraneFree = current.firstCraneFree;
            FirstStationBellFree = current.firstStationBellFree;
            FirstTreatFree = current.firstTreatFree;
        }
    }
}

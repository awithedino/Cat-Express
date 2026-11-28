using System;

namespace CatExpress.Core.Flow
{
    public static class EconomyRules
    {
        public static void Refresh(SaveData save, EconomyTuning tuning, long now)
        {
            var interval = (long)tuning.RefillSeconds * 1000;
            if (save.hearts >= tuning.MaxHearts) { save.hearts = tuning.MaxHearts; save.nextHeartUtc = 0; return; }
            if (save.nextHeartUtc <= 0) { save.nextHeartUtc = now + interval; return; }
            if (now < save.nextHeartUtc) return;
            var gained = 1 + (now - save.nextHeartUtc) / interval;
            if (gained >= tuning.MaxHearts - save.hearts) { save.hearts = tuning.MaxHearts; save.nextHeartUtc = 0; }
            else { save.hearts += (int)gained; save.nextHeartUtc += gained * interval; }
        }

        public static bool LoseHeart(SaveData save, EconomyTuning tuning, long now)
        {
            Refresh(save, tuning, now);
            if (save.hearts <= 0) return false;
            if (save.hearts == tuning.MaxHearts) save.nextHeartUtc = now + (long)tuning.RefillSeconds * 1000;
            save.hearts--;
            return true;
        }

        public static bool GrantHeart(SaveData save, EconomyTuning tuning, long now)
        {
            Refresh(save, tuning, now);
            if (save.hearts >= tuning.MaxHearts) return false;
            save.hearts++;
            if (save.hearts == tuning.MaxHearts) save.nextHeartUtc = 0;
            return true;
        }

        public static bool Refill(SaveData save, EconomyTuning tuning, long now)
        {
            Refresh(save, tuning, now);
            if (save.hearts >= tuning.MaxHearts) return false;
            if (!save.firstRefillFree && save.coins < tuning.RefillPrice) return false;
            if (save.firstRefillFree) save.firstRefillFree = false;
            else save.coins -= tuning.RefillPrice;
            save.hearts = tuning.MaxHearts; save.nextHeartUtc = 0;
            return true;
        }

        public static bool Buy(SaveData save, int price, int crane, int stationBell, int treat)
        {
            if (price < 0 || crane < 0 || stationBell < 0 || treat < 0 ||
                (crane == 0 && stationBell == 0 && treat == 0) || save.coins < price ||
                crane > int.MaxValue - save.crane || stationBell > int.MaxValue - save.stationBell ||
                treat > int.MaxValue - save.treat) return false;
            save.coins -= price; save.crane += crane; save.stationBell += stationBell; save.treat += treat; return true;
        }

        public static bool Grant(SaveData save, int coins, int crane, int stationBell, int treat)
        {
            if (coins < 0 || crane < 0 || stationBell < 0 || treat < 0 ||
                (coins == 0 && crane == 0 && stationBell == 0 && treat == 0) ||
                coins > int.MaxValue - save.coins || crane > int.MaxValue - save.crane ||
                stationBell > int.MaxValue - save.stationBell || treat > int.MaxValue - save.treat) return false;
            save.coins += coins; save.crane += crane; save.stationBell += stationBell; save.treat += treat; return true;
        }

        public static bool SpendBooster(SaveData save, BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.Crane:
                    if (save.firstCraneFree) { save.firstCraneFree = false; return true; }
                    if (save.crane <= 0) return false;
                    save.crane--;
                    return true;
                case BoosterType.StationBell:
                    if (save.firstStationBellFree) { save.firstStationBellFree = false; return true; }
                    if (save.stationBell <= 0) return false;
                    save.stationBell--;
                    return true;
                case BoosterType.Treat:
                    if (save.firstTreatFree) { save.firstTreatFree = false; return true; }
                    if (save.treat <= 0) return false;
                    save.treat--;
                    return true;
                default:
                    return false;
            }
        }
    }
}

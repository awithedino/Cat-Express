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

        public static bool Buy(SaveData save, int price, int crane, int extraLoop)
        {
            if (price < 0 || crane < 0 || extraLoop < 0 || (crane == 0 && extraLoop == 0) || save.coins < price ||
                crane > int.MaxValue - save.crane || extraLoop > int.MaxValue - save.extraLoop) return false;
            save.coins -= price; save.crane += crane; save.extraLoop += extraLoop; return true;
        }

        public static bool Grant(SaveData save, int coins, int crane, int extraLoop)
        {
            if (coins < 0 || crane < 0 || extraLoop < 0 || (coins == 0 && crane == 0 && extraLoop == 0) ||
                coins > int.MaxValue - save.coins || crane > int.MaxValue - save.crane || extraLoop > int.MaxValue - save.extraLoop) return false;
            save.coins += coins; save.crane += crane; save.extraLoop += extraLoop; return true;
        }

        public static bool SpendBooster(SaveData save, bool crane)
        {
            if (crane) { if (save.crane <= 0) return false; save.crane--; }
            else { if (save.extraLoop <= 0) return false; save.extraLoop--; }
            return true;
        }
    }
}

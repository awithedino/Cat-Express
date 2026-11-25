using UnityEngine;

namespace SandDrop
{
    /// <summary>Coin economy, lives and level order as data. Never mutate at runtime: copy into the save instead.</summary>
    [CreateAssetMenu(menuName = "SandDrop/Economy Config", fileName = "EconomyConfig")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Header("Rewards")]
        [Min(0)] public int startCoins = 1000;
        [Tooltip("Coins for winning a level; the X2 button adds the same amount again.")] [Min(0)] public int levelWinReward = 10;
        [Min(0)] public int dailyGiftCoins = 50;

        [Header("Prices")]
        [Tooltip("The Out of Space popup's 'Play on' button.")] [Min(0)] public int extraStashSlotPrice = 400;

        [Header("Lives")]
        [Tooltip("Off = no lives at all: nothing is lost, no lives UI is needed.")] public bool livesEnabled = true;
        [Range(1, 9)] public int maxLives = 5;
        [Tooltip("Minutes until one life comes back.")] [Min(1)] public int lifeRegenMinutes = 30;
        [Tooltip("Coins for a full refill once the free one is used.")] [Min(0)] public int refillLivesPrice = 800;
        [Tooltip("The first refill costs nothing.")] public bool firstRefillFree = true;

        [Header("Fail flow")]
        [Tooltip("Largest stash the extra-slot purchase can reach.")] [Range(5, 7)] public int maxStashSlots = 7;

        [Header("Game flow")]
        [Tooltip("A finished level (win or give-up) with this number or higher goes back to Home; below it the next level starts at once, until the player has visited Home.")] [Min(1)] public int homeFromLevel = 10;

        [Header("Level order")]
        [Tooltip("Default_LevelOrderConfig.json: the levels in play order (Assets/Data/Config).")] public TextAsset levelOrder;
    }
}

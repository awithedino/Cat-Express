using System;
using UnityEngine;

namespace SandDrop
{
    public enum BoosterId
    {
        /// <summary>Tap any shooter in any lane position.</summary>
        SelectAny = 0,
        /// <summary>Opens a locked region.</summary>
        Flare = 1,
        /// <summary>Swaps the first row with the second row in every lane, skipping chained and frozen shooters.</summary>
        Swap = 2,
    }

    /// <summary>Booster unlock levels, prices and starting counts.</summary>
    [CreateAssetMenu(menuName = "SandDrop/Booster Config", fileName = "BoosterConfig")]
    public sealed class BoosterConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public BoosterId id;
            [Min(1)] public int unlockLevel;
            [Min(0)] public int price;
            [Tooltip("Boosters a new save starts with. The New Booster popup gives the first free one.")] [Min(0)] public int startCount;
        }

        [SerializeField]
        Entry[] entries =
        {
            new Entry { id = BoosterId.Flare, unlockLevel = 7, price = 150, startCount = 0 },
            new Entry { id = BoosterId.Swap, unlockLevel = 12, price = 500, startCount = 0 },
            new Entry { id = BoosterId.SelectAny, unlockLevel = 17, price = 700, startCount = 0 },
        };

        public int Count => entries.Length;
        public Entry this[int i] => entries[i];

        public bool TryGet(BoosterId id, out Entry entry)
        {
            foreach (var e in entries)
            {
                if (e.id == id) { entry = e; return true; }
            }
            entry = default;
            return false;
        }
    }
}

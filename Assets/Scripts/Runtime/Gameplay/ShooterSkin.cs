using System;
using SandDrop.Sim;
using UnityEngine;

namespace SandDrop
{
    /// <summary>Materials and meshes the gameplay views need: one body + outline material per colour, plus shared props.</summary>
    [CreateAssetMenu(menuName = "SandDrop/Shooter Skin", fileName = "ShooterSkin")]
    public sealed class ShooterSkin : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public ColorType type;
            public Material body;
            public Material outline;
            [Tooltip("Plain unlit material in this colour (bullets).")]
            public Material unlit;
            [Tooltip("The sand inside the glass box in this colour.")]
            public Material sand;
            [Tooltip("The legs under the glass box in this colour: the character mesh with its box part cut away.")]
            public Material legs;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Shown instead of the real colour while a secret shooter has not reached the front.")]
        [SerializeField] ColorType hiddenColor = ColorType.Gray;
        [Tooltip("The clear glass shell shared by every shooter. Empty = the old coloured shell.")]
        [SerializeField] Material glass;
        [SerializeField] Material icePanel;
        [SerializeField] Material chainLink;
        [SerializeField] Material padOpen;
        [SerializeField] Material padLocked;
        [SerializeField] Mesh bulletMesh;

        public ColorType HiddenColor => hiddenColor;
        public Material Glass => glass;
        public Material IcePanel => icePanel;
        public Material ChainLink => chainLink;
        public Material PadOpen => padOpen;
        public Material PadLocked => padLocked;
        public Mesh BulletMesh => bulletMesh;

        public bool TryGet(ColorType type, out Entry entry)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].type == type) { entry = entries[i]; return true; }
            }
            entry = default;
            return false;
        }

#if UNITY_EDITOR
        public void Configure(Entry[] newEntries, Material ice, Material chain, Material open, Material locked, Mesh bullet)
        {
            entries = newEntries; icePanel = ice; chainLink = chain; padOpen = open; padLocked = locked; bulletMesh = bullet;
        }
#endif
    }
}

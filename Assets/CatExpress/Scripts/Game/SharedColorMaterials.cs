using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>
    /// Caches tinted clones of template materials by (source material, quantized color) so painted renderers
    /// share materials and stay inside URP's SRP Batcher instead of breaking batches with MaterialPropertyBlocks.
    /// </summary>
    public static class SharedColorMaterials
    {
        private readonly struct TintKey : IEquatable<TintKey>
        {
            public readonly Material Source;
            public readonly int R;
            public readonly int G;
            public readonly int B;
            public readonly int A;

            public TintKey(Material source, Color color)
            {
                Source = source;
                // Quantize at 1/1000 instead of Color32 so HDR/boosted tints (> 1.0) keep their exact values.
                R = Mathf.RoundToInt(color.r * 1000f);
                G = Mathf.RoundToInt(color.g * 1000f);
                B = Mathf.RoundToInt(color.b * 1000f);
                A = Mathf.RoundToInt(color.a * 1000f);
            }

            public bool Equals(TintKey other) =>
                ReferenceEquals(Source, other.Source) && R == other.R && G == other.G && B == other.B && A == other.A;

            public override bool Equals(object obj) => obj is TintKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    var hash = Source != null ? Source.GetInstanceID() : 0;
                    hash = (hash * 397) ^ R;
                    hash = (hash * 397) ^ G;
                    hash = (hash * 397) ^ B;
                    hash = (hash * 397) ^ A;
                    return hash;
                }
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Dictionary<TintKey, Material> Cache = new Dictionary<TintKey, Material>();
        private static readonly Dictionary<Material, Material> CloneToSource = new Dictionary<Material, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            foreach (var material in Cache.Values)
            {
                if (material == null)
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(material);
                else
                    UnityEngine.Object.DestroyImmediate(material);
            }
            Cache.Clear();
            CloneToSource.Clear();
        }

        /// <summary>Applies a tinted shared material to slot 0 and clears any property block on it.</summary>
        public static void Apply(Renderer renderer, Color color)
        {
            Apply(renderer, 0, color);
        }

        /// <summary>Applies a tinted shared material to the given material slot and clears any property block on it.</summary>
        public static void Apply(Renderer renderer, int slot, Color color)
        {
            if (renderer == null)
                return;

            var current = slot == 0 ? renderer.sharedMaterial : null;
            var mats = renderer.sharedMaterials;
            if (slot < 0 || slot >= mats.Length)
                return;

            var assigned = mats[slot];
            if (assigned == null)
                return;

            var source = ResolveSource(assigned);
            var key = new TintKey(source, color);
            if (!Cache.TryGetValue(key, out var clone) || clone == null)
            {
                clone = new Material(source)
                {
                    name = source.name + " (Tint)",
                    hideFlags = HideFlags.DontSave
                };
                if (clone.HasProperty(BaseColorId))
                    clone.SetColor(BaseColorId, color);
                else if (clone.HasProperty(ColorId))
                    clone.SetColor(ColorId, color);

                Cache[key] = clone;
                CloneToSource[clone] = source;
            }

            if (mats.Length == 1)
            {
                if (current != clone)
                    renderer.sharedMaterial = clone;
                if (renderer.HasPropertyBlock())
                    renderer.SetPropertyBlock(null);
                return;
            }

            if (assigned != clone)
            {
                mats[slot] = clone;
                renderer.sharedMaterials = mats;
            }
            if (renderer.HasPropertyBlock())
                renderer.SetPropertyBlock(null, slot);
        }

        /// <summary>Returns true if the material is a runtime tint clone created by SharedColorMaterials.</summary>
        public static bool IsTintMaterial(Material material) =>
            material != null && CloneToSource.ContainsKey(material);

        /// <summary>Returns true if the renderer carries a SharedColorMaterials tint or a color MaterialPropertyBlock.</summary>
        public static bool IsTinted(Renderer renderer)
        {
            if (renderer == null)
                return false;

            if (renderer.HasPropertyBlock())
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                if (block.HasColor(BaseColorId) || block.HasColor(ColorId))
                    return true;
            }

            var mats = renderer.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && CloneToSource.ContainsKey(mats[i]))
                    return true;
            }
            return false;
        }

        /// <summary>Reads the effective _BaseColor for a renderer slot from its MaterialPropertyBlock or shared material.</summary>
        public static Color ReadColor(Renderer renderer, int slot = 0)
        {
            if (renderer == null)
                return Color.clear;

            if (renderer.HasPropertyBlock())
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block, slot);
                if (block.isEmpty && slot == 0)
                    renderer.GetPropertyBlock(block);
                if (block.HasColor(BaseColorId))
                    return block.GetColor(BaseColorId);
                if (block.HasColor(ColorId))
                    return block.GetColor(ColorId);
            }

            var mats = renderer.sharedMaterials;
            if (slot >= 0 && slot < mats.Length && mats[slot] != null)
            {
                if (mats[slot].HasProperty(BaseColorId))
                    return mats[slot].GetColor(BaseColorId);
                if (mats[slot].HasProperty(ColorId))
                    return mats[slot].GetColor(ColorId);
            }

            return Color.clear;
        }

        private static Material ResolveSource(Material material)
        {
            return CloneToSource.TryGetValue(material, out var source) && source != null ? source : material;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatExpress.Game
{
    /// <summary>Owns the temporary materials and property blocks used to fade rolling stock.</summary>
    public sealed class RollingStockOpacity : IDisposable
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int SrcBlend = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlend = Shader.PropertyToID("_DstBlend");
        private static readonly int SrcBlendAlpha = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int DstBlendAlpha = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
        private static readonly int Surface = Shader.PropertyToID("_Surface");
        private static readonly int Blend = Shader.PropertyToID("_Blend");

        private sealed class Slot
        {
            public readonly MaterialPropertyBlock Original = new MaterialPropertyBlock();
            public readonly MaterialPropertyBlock Faded = new MaterialPropertyBlock();
            public Color Color;
        }

        private sealed class Entry
        {
            public Material[] OriginalMaterials;
            public Material[] FadeMaterials;
            public Slot[] Slots;
            public ShadowCastingMode Shadows;
            public bool OutlineOnly;
            public bool WasEnabled;
            public bool Fading;
        }

        private readonly Dictionary<Renderer, Entry> entries = new Dictionary<Renderer, Entry>();
        // One transparent clone per source material, shared by every renderer that fades with it.
        private readonly Dictionary<(Material Source, bool Outline), Material> clones =
            new Dictionary<(Material Source, bool Outline), Material>();
        private bool disposed;

        /// <summary>Sets opacity on one renderer; call after its coat and materials are assigned.</summary>
        public void Set(Renderer renderer, float opacity)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(RollingStockOpacity));
            if (renderer == null)
                throw new ArgumentNullException(nameof(renderer));
            if (float.IsNaN(opacity) || float.IsInfinity(opacity))
                throw new ArgumentOutOfRangeException(nameof(opacity));

            opacity = Mathf.Clamp01(opacity);
            if (opacity >= 1f)
            {
                if (entries.TryGetValue(renderer, out var existing) && existing.Fading)
                    Restore(renderer, existing);
                return;
            }

            if (!entries.TryGetValue(renderer, out var entry))
            {
                entry = Create(renderer);
                entries.Add(renderer, entry);
            }

            if (!entry.Fading)
            {
                Capture(renderer, entry);
                renderer.sharedMaterials = entry.FadeMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                entry.Fading = true;
            }

            if (entry.OutlineOnly)
            {
                var outlineAlpha = Mathf.SmoothStep(0.30f, 1f, opacity);
                if (outlineAlpha <= 0.01f)
                {
                    if (renderer.enabled)
                        renderer.enabled = false;
                    return;
                }

                if (!renderer.enabled)
                    renderer.enabled = entry.WasEnabled;

                for (var i = 0; i < entry.Slots.Length; i++)
                {
                    var slot = entry.Slots[i];
                    var color = slot.Color;
                    color.a *= outlineAlpha;
                    slot.Faded.SetColor(BaseColor, color);
                    renderer.SetPropertyBlock(slot.Faded, i);
                }
                return;
            }

            var tunnelShade = Mathf.SmoothStep(0f, 0.85f, opacity);
            var tunnelDark = new Color(0.06f, 0.055f, 0.05f, 1f);
            for (var i = 0; i < entry.Slots.Length; i++)
            {
                var slot = entry.Slots[i];
                var color = Color.Lerp(tunnelDark, slot.Color, tunnelShade);
                color.a = slot.Color.a * opacity;
                slot.Faded.SetColor(BaseColor, color);
                renderer.SetPropertyBlock(slot.Faded, i);
            }
        }

        private Entry Create(Renderer renderer)
        {
            var originals = renderer.sharedMaterials;
            var outlineOnly = originals.Length > 0;
            foreach (var material in originals)
                outlineOnly &= material != null && material.shader.name == "CatExpress/Prototype/Tunnel Hull";

            var entry = new Entry
            {
                OriginalMaterials = originals,
                FadeMaterials = new Material[originals.Length],
                Slots = new Slot[originals.Length],
                OutlineOnly = outlineOnly
            };

            for (var i = 0; i < originals.Length; i++)
            {
                entry.Slots[i] = new Slot();
                if (originals[i] != null)
                    entry.FadeMaterials[i] = FadeClone(originals[i], outlineOnly);
            }
            return entry;
        }

        private Material FadeClone(Material source, bool outline)
        {
            if (clones.TryGetValue((source, outline), out var clone))
                return clone;

            clone = outline ? CreateOutlineClone(source) : CreatePaintClone(source);
            clones.Add((source, outline), clone);
            return clone;
        }

        private static Material CreateOutlineClone(Material source)
        {
            var material = new Material(source);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent - 1;
            material.SetInt(SrcBlend, (int)BlendMode.SrcAlpha);
            material.SetInt(DstBlend, (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt(ZWrite, 0);
            return material;
        }

        private static Material CreatePaintClone(Material source)
        {
            var shaderName = source.shader.name;
            var tcp = shaderName.StartsWith("Toony Colors Pro 2/Hybrid Shader 2", StringComparison.Ordinal);
            var urp = shaderName == "Universal Render Pipeline/Lit" || shaderName == "Universal Render Pipeline/Unlit";
            if ((!tcp && !urp) || !source.HasProperty(BaseColor))
                throw new NotSupportedException($"Cannot fade material {source.name} with shader {shaderName}.");

            var material = new Material(source);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetInt(SrcBlend, (int)(tcp ? BlendMode.One : BlendMode.SrcAlpha));
            material.SetInt(DstBlend, (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt(ZWrite, 0);
            if (tcp)
            {
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                if (material.HasProperty(Surface)) material.SetFloat(Surface, 1f);
                if (material.HasProperty(Blend)) material.SetFloat(Blend, 0f);
                if (material.HasProperty(SrcBlendAlpha)) material.SetInt(SrcBlendAlpha, (int)BlendMode.One);
                if (material.HasProperty(DstBlendAlpha)) material.SetInt(DstBlendAlpha, (int)BlendMode.OneMinusSrcAlpha);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.SetShaderPassEnabled("DepthOnly", false);
            }
            return material;
        }

        private static void Capture(Renderer renderer, Entry entry)
        {
            entry.WasEnabled = renderer.enabled;
            entry.Shadows = renderer.shadowCastingMode;
            for (var i = 0; i < entry.Slots.Length; i++)
            {
                var slot = entry.Slots[i];
                renderer.GetPropertyBlock(slot.Original, i);
                if (slot.Original.isEmpty)
                    renderer.GetPropertyBlock(slot.Faded);
                else
                    renderer.GetPropertyBlock(slot.Faded, i);
                var material = entry.OriginalMaterials[i];
                slot.Color = slot.Faded.HasProperty(BaseColor) ? slot.Faded.GetColor(BaseColor)
                    : material != null ? material.GetColor(BaseColor) : Color.white;
            }
        }

        private static void Restore(Renderer renderer, Entry entry)
        {
            if (entry.OutlineOnly)
                renderer.enabled = entry.WasEnabled;

            renderer.sharedMaterials = entry.OriginalMaterials;
            renderer.shadowCastingMode = entry.Shadows;
            for (var i = 0; i < entry.Slots.Length; i++)
            {
                var original = entry.Slots[i].Original;
                renderer.SetPropertyBlock(original.isEmpty ? null : original, i);
            }
            entry.Fading = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var pair in entries)
            {
                if (pair.Key != null && pair.Value.Fading)
                    Restore(pair.Key, pair.Value);
            }
            entries.Clear();
            DestroyMaterials(clones.Values);
            clones.Clear();
            disposed = true;
        }

        private static void DestroyMaterials(IEnumerable<Material> materials)
        {
            foreach (var material in materials)
            {
                if (material == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(material);
                else UnityEngine.Object.DestroyImmediate(material);
            }
        }
    }
}

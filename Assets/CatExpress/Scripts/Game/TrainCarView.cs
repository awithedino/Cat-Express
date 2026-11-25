using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>One engine or carriage: paint tint on the baked paint slots, the coat emblem on the roof, and the per-frame pose.</summary>
    public sealed class TrainCarView : MonoBehaviour
    {
        [SerializeField, Tooltip("Carriage 'Car' renderer. Only material slot 0 is paint; slot 1 (wheels) stays neutral.")]
        private Renderer body;
        [SerializeField, Tooltip("Carriage 'Roof' renderer. Slot 0 is paint.")]
        private Renderer carriageRoof;
        [SerializeField, Tooltip("Engine model, facing local positive Z.")]
        private GameObject cab;
        [SerializeField, Tooltip("Carriage model, facing local positive Z.")]
        private GameObject carriage;
        [SerializeField, Tooltip("Engine renderers whose slot 0 is paint: front, base, bottom and roof. Wheels, frames, plow, rings, chimney and deco stay out.")]
        private Renderer[] enginePaint;
        [SerializeField, Tooltip("The RoofEmblem quads on the engine and on the carriage; each gets the emblem material of the train's coat.")]
        private Renderer[] emblems;
        [SerializeField, Tooltip("Emblem materials in coat order: M_Emblem0..4 for ginger, sky blue, black, white, cocoa.")]
        private Material[] emblemMaterials;
        [SerializeField, Tooltip("Passenger marker visible while this carriage holds a cat.")]
        private GameObject passenger;
        [SerializeField, Tooltip("Highlight shown by Hint.")]
        private GameObject highlight;
        [SerializeField, Tooltip("Optional point the steam leaves from, such as the chimney of a long engine. Empty: the car's own position.")]
        private Transform steamAnchor;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        // Material slot 0 of every painted renderer holds the baked paint ladder; other slots are neutral.
        private const int PaintSlot = 0;
        private MaterialPropertyBlock paint;
        private MeshRenderer[] meshRenderers;
        private float lastOpacity = 1f;

        private void Awake()
        {
            Require(body, nameof(body));
            Require(carriageRoof, nameof(carriageRoof));
            Require(cab, nameof(cab));
            Require(carriage, nameof(carriage));
            Require(passenger, nameof(passenger));
            Require(highlight, nameof(highlight));
            RequireAll(enginePaint, nameof(enginePaint));
            RequireAll(emblems, nameof(emblems));
            RequireAll(emblemMaterials, nameof(emblemMaterials));
            paint = new MaterialPropertyBlock();
            meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        }

        internal void ApplyOpacity(RollingStockOpacity opacity, float alpha)
        {
            if (alpha == lastOpacity)
                return;

            lastOpacity = alpha;
            foreach (var renderer in meshRenderers)
                opacity.Set(renderer, alpha);
        }

        /// <summary>Where the steam of this engine starts.</summary>
        public Vector3 SteamOrigin => steamAnchor != null ? steamAnchor.position : transform.position;

        /// <summary>Tints the painted slots with the coat colour and shows the coat's emblem on the roofs.</summary>
        public void SetCoat(int coat, Color color)
        {
            var material = emblemMaterials[EmblemIndex.For(coat, emblemMaterials.Length)];
            paint.Clear();
            paint.SetColor(BaseColor, color);
            body.SetPropertyBlock(paint, PaintSlot);
            carriageRoof.SetPropertyBlock(paint, PaintSlot);
            foreach (var part in enginePaint)
                part.SetPropertyBlock(paint, PaintSlot);

            foreach (var emblem in emblems)
                emblem.sharedMaterial = material;
        }

        public void Draw(Vector3 position, Vector3 direction, float size, bool engine, bool hasCat, bool isHinted)
        {
            transform.localPosition = position;
            if (direction.sqrMagnitude > 0.00000001f)
                transform.localRotation = Quaternion.LookRotation(direction);

            transform.localScale = Vector3.one * size;
            cab.SetActive(engine);
            carriage.SetActive(!engine);
            passenger.SetActive(hasCat);
            highlight.SetActive(isHinted);
        }

        private void Require(UnityEngine.Object value, string field)
        {
            if (value == null)
                throw new InvalidOperationException($"TrainCarView.{field} is not set on {name}.");
        }

        private void RequireAll(UnityEngine.Object[] values, string field)
        {
            if (values == null || values.Length == 0)
                throw new InvalidOperationException($"TrainCarView.{field} is empty on {name}.");

            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] == null)
                    throw new InvalidOperationException($"TrainCarView.{field}[{i}] is not set on {name}.");
            }
        }
    }
}

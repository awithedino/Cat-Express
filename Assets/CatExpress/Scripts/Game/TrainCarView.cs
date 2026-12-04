using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>One engine or carriage: paint tint on the baked paint slots, the coat emblem on the roof, and the per-frame pose.</summary>
    public sealed class TrainCarView : MonoBehaviour
    {
        public enum HighlightMode
        {
            Normal = 0,
            Qualified = 1,
            Dimmed = 2
        }

        [SerializeField, Tooltip("Carriage 'Car' renderer. Only material slot 0 is paint; slot 1 (wheels) stays neutral.")]
        private Renderer body;
        [SerializeField, Tooltip("Carriage 'Roof' renderer. Slot 0 is paint.")]
        private Renderer carriageRoof;
        [SerializeField, Tooltip("Engine model, facing local positive Z.")]
        private GameObject cab;
        [SerializeField, Tooltip("Carriage model, facing local positive Z.")]
        private GameObject carriage;
        [SerializeField, Tooltip("Engine renderers whose slot 0 is primary coat paint (Body).")]
        private Renderer[] enginePaint;
        [SerializeField, Tooltip("Optional engine renderers tinted with a deeper/bolder shade of the coat (Roof, Chimney, NoseCap, Windshield, Chassis, Wheels).")]
        private Renderer[] engineBoldPaint;
        [SerializeField, Tooltip("Optional engine renderers tinted with a lighter highlight shade of the coat (RoofArrow, Headlamp).")]
        private Renderer[] engineLightPaint;
        [SerializeField, Tooltip("The RoofEmblem quads on the engine and on the carriage; each gets the emblem material of the train's coat.")]
        private Renderer[] emblems;
        [SerializeField, Tooltip("Emblem materials in coat order: M_Emblem0..4 for ginger, sky blue, black, white, cocoa.")]
        private Material[] emblemMaterials;
        [SerializeField, Range(0.05f, 1f), Tooltip("Opacity of a carriage whose cat has left so remaining filled carriages stand out.")]
        private float emptyOpacity = 0.30f;
        [SerializeField, Min(0f), Tooltip("Distance from the middle of the engine model to its front and rear coupling ends, in the model's own units.")]
        private float engineHitch = 0.46f;
        [SerializeField, Min(0f), Tooltip("Distance from the middle of the carriage model to its front and rear coupling ends, in the model's own units.")]
        private float carriageHitch = 0.44f;
        [SerializeField, Tooltip("Optional point the steam leaves from, such as the chimney of a long engine. Empty: the car's own position.")]
        private Transform steamAnchor;

        private struct MeshSlot
        {
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public bool IsSilhouette;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        // Material slot 0 of every painted renderer holds the baked paint ladder; other slots are neutral.
        private const int PaintSlot = 0;
        private MaterialPropertyBlock paint;
        private MaterialPropertyBlock outlineBlock;
        private MaterialPropertyBlock outlineMaskBlock;
        private MeshRenderer[] meshRenderers;
        private MeshRenderer[] silhouetteRenderers;
        private MeshSlot[] cachedMeshSlots;
        private float lastOpacity = 1f;
        private bool lastDarken = true;
        private Color coatColor;
        private bool coatSet;
        private bool shownEmpty;
        private bool paintDirty;
        private bool isEngine;
        private HighlightMode highlightMode = HighlightMode.Normal;

        private void Awake()
        {
            if (Application.isPlaying)
                EnsureInitialised();
        }

        private void EnsureInitialised()
        {
            if (paint != null)
                return;

            Require(body, nameof(body));
            Require(carriageRoof, nameof(carriageRoof));
            Require(cab, nameof(cab));
            Require(carriage, nameof(carriage));
            RequireAll(enginePaint, nameof(enginePaint));
            RequireAll(emblems, nameof(emblems));
            RequireAll(emblemMaterials, nameof(emblemMaterials));
            meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
            var silhouettes = new System.Collections.Generic.List<MeshRenderer>();
            var slots = new System.Collections.Generic.List<MeshSlot>(meshRenderers.Length);
            foreach (var r in meshRenderers)
            {
                var isSilhouette = IsSilhouetteRenderer(r);
                if (isSilhouette)
                    silhouettes.Add(r);
                slots.Add(new MeshSlot
                {
                    Filter = r.GetComponent<MeshFilter>(),
                    Renderer = r,
                    IsSilhouette = isSilhouette
                });
            }
            silhouetteRenderers = silhouettes.ToArray();
            cachedMeshSlots = slots.ToArray();
            paint = new MaterialPropertyBlock();
            outlineBlock = new MaterialPropertyBlock();
            outlineMaskBlock = new MaterialPropertyBlock();
        }

        private static bool IsSilhouetteRenderer(Renderer r)
        {
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0)
                return false;

            for (var i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || mats[i].shader == null ||
                    mats[i].shader.name != "CatExpress/Prototype/Tunnel Hull")
                    return false;
            }
            return true;
        }

        /// <summary>Updates the outline highlight mode for booster targeting.</summary>
        public void SetHighlight(HighlightMode mode, Color outlineColor, float outlineWidth)
        {
            EnsureInitialised();
            var prevQualified = highlightMode == HighlightMode.Qualified;
            highlightMode = mode;

            if (mode == HighlightMode.Qualified)
            {
                outlineBlock.Clear();
                outlineBlock.SetColor(BaseColor, outlineColor);
                outlineBlock.SetFloat(WidthId, outlineWidth);
                for (var i = 0; i < silhouetteRenderers.Length; i++)
                {
                    var r = silhouetteRenderers[i];
                    var count = r.sharedMaterials.Length;
                    for (var s = 0; s < count; s++)
                        r.SetPropertyBlock(outlineBlock, s);
                }
            }
            else if (prevQualified)
            {
                for (var i = 0; i < silhouetteRenderers.Length; i++)
                {
                    var r = silhouetteRenderers[i];
                    var count = r.sharedMaterials.Length;
                    for (var s = 0; s < count; s++)
                        r.SetPropertyBlock(null, s);
                }
            }
        }

        /// <summary>Submits stencil-mask draw calls for this car and its extruded outline so it stays un-dimmed.</summary>
        internal void DrawStencilMask(Material bodyMask, Material outlineMask, float outlineWidth, Camera camera)
        {
            EnsureInitialised();
            if (bodyMask == null || outlineMask == null)
                return;

            outlineMaskBlock.Clear();
            outlineMaskBlock.SetFloat(WidthId, outlineWidth);
            for (var i = 0; i < cachedMeshSlots.Length; i++)
            {
                var slot = cachedMeshSlots[i];
                if (slot.Filter == null || slot.Renderer == null ||
                    !slot.Renderer.gameObject.activeInHierarchy || !slot.Renderer.enabled)
                    continue;

                var mesh = slot.Filter.sharedMesh;
                if (mesh == null)
                    continue;

                var mat = slot.IsSilhouette ? outlineMask : bodyMask;
                var block = slot.IsSilhouette ? outlineMaskBlock : null;
                var matrix = slot.Renderer.localToWorldMatrix;
                var subCount = mesh.subMeshCount;
                var layer = slot.Renderer.gameObject.layer;
                for (var s = 0; s < subCount; s++)
                    Graphics.DrawMesh(mesh, matrix, mat, layer, camera, s, block, false, false, false);
            }
        }

        internal void ApplyOpacity(RollingStockOpacity opacity, float alpha, bool darken = true)
        {
            EnsureInitialised();
            if (!paintDirty && alpha == lastOpacity && darken == lastDarken)
                return;

            // Paint changed while faded: restore the opaque state first so the fade captures the new paint cleanly.
            if (paintDirty)
            {
                foreach (var renderer in meshRenderers)
                    opacity.Set(renderer, 1f);

                if (coatSet)
                    ApplyPaint(shownEmpty);

                paintDirty = false;
            }

            lastOpacity = alpha;
            lastDarken = darken;
            foreach (var renderer in meshRenderers)
                opacity.Set(renderer, alpha, darken);

            // Fading out restores the paint it captured when it began; a carriage emptied meanwhile needs its empty emblem state back.
            if (alpha >= 1f && coatSet)
                ApplyPaint(shownEmpty);
        }

        /// <summary>Opacity multiplier for a carriage whose cat has hopped off.</summary>
        public float EmptyOpacity => emptyOpacity;

        /// <summary>True while this carriage is drawn grey because its cat has hopped off.</summary>
        public bool ShowsEmpty
        {
            get
            {
                EnsureInitialised();
                return shownEmpty;
            }
        }

        /// <summary>The coupling point at the end facing the head of the train, in the parent's space.</summary>
        public Vector3 FrontHitch => HitchPoint(1f);

        /// <summary>The coupling point at the end facing away from the head of the train, in the parent's space.</summary>
        public Vector3 RearHitch => HitchPoint(-1f);

        /// <summary>Distance from this view's centre to either hitch end, in local model units.</summary>
        public float HitchHalfLength(bool engine) => engine ? engineHitch : carriageHitch;

        /// <summary>The point on the rear half of this car's axis that is nearest to a point, so a drawbar meets it square on.</summary>
        public Vector3 RearHitchNear(Vector3 point)
        {
            EnsureInitialised();
            var axis = transform.localRotation * Vector3.forward;
            var reach = (isEngine ? engineHitch : carriageHitch) * transform.localScale.x;
            var along = Mathf.Clamp(Vector3.Dot(point - transform.localPosition, -axis), 0f, reach);
            return transform.localPosition - axis * along;
        }

        private Vector3 HitchPoint(float side)
        {
            EnsureInitialised();
            var reach = (isEngine ? engineHitch : carriageHitch) * transform.localScale.x;
            return transform.localPosition + transform.localRotation * Vector3.forward * (reach * side);
        }

        /// <summary>Where the steam of this engine starts.</summary>
        public Vector3 SteamOrigin
        {
            get
            {
                EnsureInitialised();
                return steamAnchor != null ? steamAnchor.position : transform.position;
            }
        }

        /// <summary>Tints the painted slots with the coat colour and shows the coat's emblem on the roofs.</summary>
        public void SetCoat(int coat, Color color)
        {
            EnsureInitialised();
            var material = emblemMaterials[EmblemIndex.For(coat, emblemMaterials.Length)];
            foreach (var emblem in emblems)
                emblem.sharedMaterial = material;

            coatColor = color;
            coatSet = true;
            ApplyPaint(false);
        }

        /// <summary>Derives a deeper bold shade and a lighter highlight shade solely from the coat colour.</summary>
        public static void ComputeCoatTones(Color primary, out Color bold, out Color light)
        {
            var lum = 0.2126f * primary.r + 0.7152f * primary.g + 0.0722f * primary.b;
            if (lum < 0.14f)
            {
                bold = ScaleRgb(primary, 0.65f);
                light = Color.Lerp(primary, Color.white, 0.42f);
            }
            else if (lum > 0.65f)
            {
                bold = ScaleRgb(primary, 0.68f);
                light = new Color(0.99f, 0.99f, 1f, 1f);
            }
            else
            {
                bold = ScaleRgb(primary, 0.68f);
                light = Color.Lerp(primary, new Color(1f, 0.98f, 0.94f, 1f), 0.60f);
            }
            bold.a = 1f;
            light.a = 1f;
        }

        private static Color ScaleRgb(Color color, float factor) =>
            new Color(Mathf.Clamp01(color.r * factor), Mathf.Clamp01(color.g * factor), Mathf.Clamp01(color.b * factor), color.a);

        // An empty carriage hides its roof emblem while keeping its train coat colours so ghost fading can stay bright.
        private void ApplyPaint(bool empty)
        {
            shownEmpty = empty;
            if (lastOpacity < 1f)
                paintDirty = true;

            ComputeCoatTones(coatColor, out var bold, out var light);

            paint.Clear();
            paint.SetColor(BaseColor, coatColor);
            body.SetPropertyBlock(paint, PaintSlot);
            carriageRoof.SetPropertyBlock(paint, PaintSlot);
            foreach (var part in enginePaint)
                part.SetPropertyBlock(paint, PaintSlot);

            paint.Clear();
            paint.SetColor(BaseColor, bold);
            if (engineBoldPaint != null)
            {
                foreach (var part in engineBoldPaint)
                {
                    if (part != null)
                        part.SetPropertyBlock(paint, PaintSlot);
                }
            }

            if (engineLightPaint != null && engineLightPaint.Length > 0)
            {
                paint.Clear();
                paint.SetColor(BaseColor, light);
                foreach (var part in engineLightPaint)
                {
                    if (part != null)
                        part.SetPropertyBlock(paint, PaintSlot);
                }
            }

            foreach (var emblem in emblems)
            {
                emblem.enabled = !empty;
                emblem.gameObject.SetActive(!empty);
            }
        }

        /// <summary>An engine always wears its coat; an empty carriage fades as a translucent ghost of the same coat.</summary>
        public void Draw(Vector3 position, Vector3 direction, float size, bool engine, bool hasCat)
        {
            EnsureInitialised();
            transform.localPosition = position;
            if (direction.sqrMagnitude > 0.00000001f)
                transform.localRotation = Quaternion.LookRotation(direction);

            transform.localScale = Vector3.one * size;
            isEngine = engine;
            cab.SetActive(engine);
            carriage.SetActive(!engine);
            var empty = !engine && !hasCat;
            if (coatSet && empty != shownEmpty)
                ApplyPaint(empty);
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

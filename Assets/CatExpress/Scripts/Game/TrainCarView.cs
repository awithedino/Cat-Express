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
        [SerializeField, Tooltip("Carriage lid renderer. Slot 0 is paint.")]
        private Renderer carriageRoof;
        [SerializeField, Tooltip("Pivot on the long edge of the carriage lid; the lid, its outline and its emblem hang under it.")]
        private Transform lidHinge;
#pragma warning disable 0414 // Kept serialized for prefab compatibility after switching from hinge-open to pop-and-disappear.
        [SerializeField, Tooltip("Legacy hinge angle (kept serialized for prefab compatibility).")]
        private float lidOpenAngle = 110f;
        [SerializeField, Tooltip("Legacy hinge curve (kept serialized for prefab compatibility).")]
        private AnimationCurve lidOpenCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
#pragma warning restore 0414
        [SerializeField, Min(1), Tooltip("Simulation ticks the lid takes to pop off after its cat hops off; 15 is 0.25 s.")]
        private int lidOpenTicks = 15;
        [SerializeField, Min(0f), Tooltip("Local upward lift of the carriage cap while popping off.")]
        private float lidPopLift = 0.36f;
        [SerializeField, Range(1f, 1.5f), Tooltip("Peak scale multiplier of the carriage cap at the pop apex before shrinking away.")]
        private float lidPopPeakScale = 1.22f;
        [SerializeField, Range(0f, 45f), Tooltip("Playful tilt in degrees while popping off.")]
        private float lidPopTilt = 14f;
        [SerializeField, Tooltip("Engine model, facing local positive Z.")]
        private GameObject cab;
        [SerializeField, Tooltip("Carriage model, facing local positive Z.")]
        private GameObject carriage;
        [SerializeField, Tooltip("Engine renderers whose slot 0 is primary coat paint (Body).")]
        private Renderer[] enginePaint;
        [SerializeField, Tooltip("Optional engine renderers tinted with a deeper/bolder shade of the coat (Roof, NoseCap).")]
        private Renderer[] engineBoldPaint;
        [SerializeField, Tooltip("Optional engine renderers of the light details (RoofArrow, Headlamp).")]
        private Renderer[] engineLightPaint;
        [SerializeField, Tooltip("Tone of the light details, the same warm cream on every coat.")]
        private Color engineLightColor = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
        [SerializeField, Tooltip("Optional engine renderers of the running gear and chimney (Chassis, Wheels, Chimney).")]
        private Renderer[] engineMetalParts;
        [SerializeField, Tooltip("Charcoal of the running gear and chimney, the same on every coat.")]
        private Color engineMetalColor = new Color32(0x34, 0x33, 0x3B, 0xFF);
        [SerializeField, Tooltip("Optional engine glass renderers (Windshield).")]
        private Renderer[] engineGlassParts;
        [SerializeField, Tooltip("Dark blue of the engine glass, the same on every coat.")]
        private Color engineGlassColor = new Color32(0x2C, 0x3A, 0x4A, 0xFF);
        [SerializeField, Tooltip("The RoofEmblem quads on the engine and on the carriage; each gets the emblem material of the train's coat.")]
        private Renderer[] emblems;
        [SerializeField, Tooltip("Emblem materials in coat order: M_Emblem0..4 for ginger, sky blue, black, white, cocoa.")]
        private Material[] emblemMaterials;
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
        private bool initialized;
        private MaterialPropertyBlock outlineBlock;
        private MaterialPropertyBlock outlineMaskBlock;
        private MeshRenderer[] meshRenderers;
        private MeshRenderer[] silhouetteRenderers;
        private MeshSlot[] cachedMeshSlots;
        private float lastOpacity = 1f;
        private Color coatColor;
        private bool coatSet;
        private bool shownEmpty;
        private bool paintDirty;
        private bool isEngine;
        private Vector3 lidClosedPosition;
        private Quaternion lidClosedRotation;
        private Vector3 lidClosedScale;
        private float lidOpen;
        private HighlightMode highlightMode = HighlightMode.Normal;

        private void Awake()
        {
            if (Application.isPlaying)
                EnsureInitialised();
        }

        private void EnsureInitialised()
        {
            if (initialized)
                return;

            Require(body, nameof(body));
            Require(carriageRoof, nameof(carriageRoof));
            Require(lidHinge, nameof(lidHinge));
            lidClosedPosition = lidHinge.localPosition;
            lidClosedRotation = lidHinge.localRotation;
            lidClosedScale = lidHinge.localScale;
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
            initialized = true;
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

        internal void ApplyOpacity(RollingStockOpacity opacity, float alpha)
        {
            EnsureInitialised();
            if (!paintDirty && alpha == lastOpacity)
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
            foreach (var renderer in meshRenderers)
                opacity.Set(renderer, alpha);

            // Fading out restores the paint it captured when it began; a carriage emptied meanwhile needs its empty emblem state back.
            if (alpha >= 1f && coatSet)
                ApplyPaint(shownEmpty);
        }

        /// <summary>True while this carriage has lost its cat and hides its roof emblem.</summary>
        public bool ShowsEmpty
        {
            get
            {
                EnsureInitialised();
                return shownEmpty;
            }
        }

        /// <summary>How far the carriage cap pop has progressed, from 0 (seated) to 1 (gone).</summary>
        public float LidOpen => lidOpen;

        /// <summary>Whether the carriage cap is currently visible.</summary>
        public bool LidVisible
        {
            get
            {
                EnsureInitialised();
                return lidHinge.gameObject.activeSelf;
            }
        }

        /// <summary>World-space anchor of the carriage cap for pop burst VFX.</summary>
        public Vector3 LidWorldPosition
        {
            get
            {
                EnsureInitialised();
                return lidHinge.position;
            }
        }

        /// <summary>
        /// Poses the carriage cap from simulation time: seated over a cat, popping off with a quick lift/squash and
        /// disappearing once <c>lidOpenTicks</c> elapse. Pass positive infinity for an already-empty carriage at load.
        /// </summary>
        public void PoseLid(bool hasCat, float ticksSinceHop)
        {
            EnsureInitialised();
            lidOpen = hasCat ? 0f : Mathf.Clamp01(ticksSinceHop / lidOpenTicks);
            if (lidOpen <= 0f)
            {
                if (!lidHinge.gameObject.activeSelf)
                    lidHinge.gameObject.SetActive(true);
                lidHinge.localPosition = lidClosedPosition;
                lidHinge.localRotation = lidClosedRotation;
                lidHinge.localScale = lidClosedScale;
                return;
            }

            if (lidOpen >= 1f)
            {
                if (lidHinge.gameObject.activeSelf)
                    lidHinge.gameObject.SetActive(false);
                return;
            }

            if (!lidHinge.gameObject.activeSelf)
                lidHinge.gameObject.SetActive(true);

            const float apex = 0.35f;
            float scale;
            if (lidOpen <= apex)
            {
                var upT = Mathf.SmoothStep(0f, 1f, lidOpen / apex);
                scale = Mathf.Lerp(1f, lidPopPeakScale, upT);
            }
            else
            {
                var downT = Mathf.SmoothStep(0f, 1f, (lidOpen - apex) / (1f - apex));
                scale = Mathf.Lerp(lidPopPeakScale, 0f, downT);
            }

            var lift = lidPopLift * Mathf.Sin(lidOpen * Mathf.PI * 0.85f);
            var tilt = lidPopTilt * Mathf.Sin(lidOpen * Mathf.PI);
            lidHinge.localPosition = lidClosedPosition + Vector3.up * lift;
            lidHinge.localRotation = lidClosedRotation * Quaternion.Euler(0f, 0f, tilt);
            lidHinge.localScale = lidClosedScale * scale;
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

        /// <summary>The deeper shade of a coat used on the engine roof and nose.</summary>
        public static Color BoldTone(Color primary)
        {
            var lum = 0.2126f * primary.r + 0.7152f * primary.g + 0.0722f * primary.b;
            var bold = ScaleRgb(primary, lum < 0.14f ? 0.65f : 0.68f);
            bold.a = 1f;
            return bold;
        }

        private static Color ScaleRgb(Color color, float factor) =>
            new Color(Mathf.Clamp01(color.r * factor), Mathf.Clamp01(color.g * factor), Mathf.Clamp01(color.b * factor), color.a);

        // An empty carriage keeps its coat colours and hides its roof emblem.
        private void ApplyPaint(bool empty)
        {
            shownEmpty = empty;
            if (lastOpacity < 1f)
                paintDirty = true;

            SharedColorMaterials.Apply(body, PaintSlot, coatColor);
            SharedColorMaterials.Apply(carriageRoof, PaintSlot, coatColor);
            foreach (var part in enginePaint)
                SharedColorMaterials.Apply(part, PaintSlot, coatColor);

            TintParts(engineBoldPaint, BoldTone(coatColor));
            TintParts(engineLightPaint, engineLightColor);
            TintParts(engineMetalParts, engineMetalColor);
            TintParts(engineGlassParts, engineGlassColor);

            foreach (var emblem in emblems)
            {
                emblem.enabled = !empty;
                emblem.gameObject.SetActive(!empty);
            }
        }

        private void TintParts(Renderer[] parts, Color color)
        {
            if (parts == null)
                return;

            foreach (var part in parts)
            {
                if (part != null)
                    SharedColorMaterials.Apply(part, PaintSlot, color);
            }
        }

        /// <summary>Poses the car; a carriage without its cat hides the roof emblem and stays opaque.</summary>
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

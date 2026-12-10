using UnityEngine;

namespace CatExpress.Game
{
    public sealed class StationView : MonoBehaviour
    {
        [SerializeField, Tooltip("Platform deck renderer, drawn in the neutral deck colour.")]
        private Renderer platform;
        [SerializeField, Tooltip("Platform model, scaled independently of passengers.")]
        private Transform platformModel;
        [SerializeField, Tooltip("Parent for the current request's passenger markers.")]
        private Transform spots;
        [SerializeField, Tooltip("Marker shared by requested, delivered and in-flight passengers.")]
        private PassengerView passengerPrefab;
        [SerializeField, Min(0.01f), Tooltip("Largest width of a cat seat; it shrinks when the cats would not fit the platform.")]
        private float seatSize = 0.38f;
        [SerializeField, Min(0.5f), Tooltip("Distance between seats across the platform, in seat widths.")]
        private float columnPitch = 1.1f;
        [SerializeField, Min(0.3f), Tooltip("Distance between rows of seats, in seat widths. Less than 1 nests a row between the cats behind it.")]
        private float rowPitch = 1.05f;
        [SerializeField, Range(0.3f, 1f), Tooltip("Share of the platform width the seats may use.")]
        private float usableWidth = 0.92f;
        [SerializeField, Range(0.3f, 1.2f), Tooltip("Share of the platform depth the seats may use.")]
        private float usableDepth = 1.1f;
        [SerializeField, Tooltip("Neutral colour of the deck, the same for every station.")]
        private Color deckColor = new Color32(0xF4, 0xEE, 0xDD, 0xFF);
        [SerializeField, Tooltip("Colour sign behind the platform, a child of the platform model; hidden while the station is closed.")]
        private GameObject sign;
        [SerializeField, Tooltip("Sign face tinted with the station's coat.")]
        private Renderer signPanel;
        [SerializeField, Tooltip("Quad on the sign face that shows the coat emblem.")]
        private Renderer signEmblem;
        [SerializeField, Tooltip("Emblem materials in coat order, the same list the train cars use.")]
        private Material[] emblemMaterials;
        [SerializeField, Range(0.3f, 1f), Tooltip("Reduces the brighter sign tint to match the train paint under game lighting.")]
        private float signBrightness = 0.70f;
        [SerializeField, Range(0.3f, 1f), Tooltip("Shade of the coat on the outer ring of each cat seat.")]
        private float seatRimShade = 0.90f;
        [SerializeField, Tooltip("Light centre of each cat seat, so a cat of the same coat stays readable.")]
        private Color seatCentreColor = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        [SerializeField, Range(0f, 1f), Tooltip("How far the stitched paw print blends from the seat centre toward the coat.")]
        private float pawPrintTintShare = 0.60f;
        [SerializeField, Min(0.05f), Tooltip("Duration of the squash-and-bounce when a cat lands on its cushion.")]
        private float catLandDuration = 0.28f;
        [SerializeField, Min(0.05f), Tooltip("Duration of the staggered pop-in when a new station request opens.")]
        private float openPopInDuration = 0.30f;
        [SerializeField, Min(0.05f), Tooltip("Duration of the dip-and-flash phase when Station Bell swaps an open station.")]
        private float swapDipDuration = 0.16f;
        [SerializeField, Min(0.05f), Tooltip("Duration of the settle when a station closes with no further requests.")]
        private float closedSettleDuration = 0.34f;
        [SerializeField, Tooltip("Optional inverted-hull outline renderer shown when this station is qualified for Treat.")]
        private Renderer highlightOutline;

        private struct MeshSlot
        {
            public MeshFilter Filter;
            public MeshRenderer Renderer;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private readonly System.Collections.Generic.List<PassengerView> markers = new System.Collections.Generic.List<PassengerView>();
        private readonly System.Collections.Generic.List<float> seatLandElapsed = new System.Collections.Generic.List<float>();
        private MaterialPropertyBlock properties;
        private MaterialPropertyBlock outlineProperties;
        private MaterialPropertyBlock outlineMaskProperties;
        private MeshSlot[] platformMeshSlots;
        private MeshSlot[] markerMeshSlots;
        private int cachedMarkerCount = -1;
        private MeshFilter highlightOutlineFilter;
        private bool basePlatformCached;
        private Vector3 basePlatformPos;
        private Vector3 basePlatformScale;
        private bool initialized;
        private Color previousColor;
        private Color targetCoat;
        private Color displayedCoat;
        private Color transitionFromCoat;
        private int previousRequired = -1;
        private int previousHave = -1;
        private bool previousHighlighted;
        private bool previousDimmed;
        private bool previousCompleted;
        private float previousCompletedProgress;
        private float openPopElapsed = 10f;
        private float swapDipElapsed = 10f;
        private float closedSettleElapsed = 10f;
        private float sleepClock;
        private Color tintedSeatCoat;
        private bool seatsNeedTint;

        /// <summary>Shows the emblem of a coat on the colour sign.</summary>
        public void SetEmblem(int coat)
        {
            Require(signEmblem, nameof(signEmblem));
            if (emblemMaterials == null || emblemMaterials.Length == 0)
                throw new System.InvalidOperationException($"StationView.emblemMaterials is empty on {name}.");

            var material = emblemMaterials[EmblemIndex.For(coat, emblemMaterials.Length)];
            if (signEmblem.sharedMaterial != material)
                signEmblem.sharedMaterial = material;
        }

        /// <summary>True while a station swap or open pop-in transition is playing.</summary>
        public bool IsSwapAnimating => swapDipElapsed < swapDipDuration || openPopElapsed < openPopInDuration;

        public bool ContainsWorldPoint(Vector3 worldPoint, float padding = 0.08f)
        {
            if (platform == null)
                return false;

            var bounds = platform.bounds;
            return worldPoint.x >= bounds.min.x - padding && worldPoint.x <= bounds.max.x + padding &&
                   worldPoint.z >= bounds.min.z - padding && worldPoint.z <= bounds.max.z + padding;
        }

        /// <summary>World centre of the deck's top face.</summary>
        public Vector3 DeckCentre
        {
            get
            {
                var bounds = platform.bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            }
        }

        /// <summary>World width of the deck.</summary>
        public float DeckWidth => platform.bounds.size.x;

        public void SetDepth(float depth)
        {
            EnsurePlatformBaseCached();
            var deckCenter = platform.bounds.center;
            var scale = basePlatformScale;
            scale.z *= depth;
            platformModel.localScale = scale;
            platformModel.localPosition = basePlatformPos + platformModel.parent.InverseTransformVector(deckCenter - platform.bounds.center);
            basePlatformScale = platformModel.localScale;
            basePlatformPos = platformModel.localPosition;
            if (sign != null && depth > 0f)
            {
                var signScale = sign.transform.localScale;
                signScale.z /= depth;
                sign.transform.localScale = signScale;
            }
        }

        public Vector3 Spot(int index, int required)
        {
            var size = SeatWidth(required);
            var seat = StationSeats.Offsets(required, columnPitch, rowPitch)[index];
            return spots.TransformPoint(new Vector3(seat.x * size, 0, seat.y * size));
        }

        // Seats are as wide as seatSize allows, and smaller when the rows would run past the platform.
        private float SeatWidth(int required)
        {
            var rows = StationSeats.RowSizes(required);
            if (rows.Length == 0)
                return seatSize;

            var widest = 0;
            foreach (var row in rows)
                widest = Mathf.Max(widest, row);

            var deck = spots.InverseTransformVector(platform.bounds.size);
            var byWidth = Mathf.Abs(deck.x) * usableWidth / ((widest - 1) * columnPitch + 1f);
            var byDepth = Mathf.Abs(deck.z) * usableDepth / ((rows.Length - 1) * rowPitch + 1f);
            return Mathf.Min(seatSize, byWidth, byDepth);
        }

        public void Draw(Color color, int required, int have, bool highlighted = false) =>
            Draw(color, required, have, highlighted, Color.white, 0f, false, false, 0f);

        public void Draw(Color color, int required, int have, bool highlighted, Color outlineColor, float outlineWidth,
            bool dimmed = false, bool completed = false, float completedProgress = 0f)
        {
            EnsurePlatformBaseCached();
            if (highlightOutline != null)
            {
                highlightOutline.enabled = highlighted;
                if (highlighted)
                {
                    if (outlineProperties == null)
                        outlineProperties = new MaterialPropertyBlock();
                    outlineProperties.SetColor(BaseColor, outlineColor);
                    outlineProperties.SetFloat(WidthId, outlineWidth);
                    highlightOutline.SetPropertyBlock(outlineProperties);
                }
                else if (previousHighlighted)
                {
                    highlightOutline.SetPropertyBlock(null);
                }
            }

            if (initialized && required == previousRequired && have == previousHave && color == previousColor &&
                highlighted == previousHighlighted && dimmed == previousDimmed &&
                completed == previousCompleted && (!completed || Mathf.Approximately(completedProgress, previousCompletedProgress)))
                return;

            if (!initialized)
            {
                Require(sign, nameof(sign));
                Require(signPanel, nameof(signPanel));
                initialized = true;
                targetCoat = color;
                displayedCoat = color;
                transitionFromCoat = color;
                openPopElapsed = openPopInDuration;
                swapDipElapsed = swapDipDuration;
                closedSettleElapsed = closedSettleDuration;
                sleepClock = 0f;
            }
            else
            {
                if (!completed && previousCompleted)
                {
                    transitionFromCoat = displayedCoat;
                    swapDipElapsed = swapDipDuration;
                    if (required > 0)
                    {
                        openPopElapsed = 0f;
                        closedSettleElapsed = closedSettleDuration;
                    }
                    else
                    {
                        closedSettleElapsed = 0f;
                        openPopElapsed = openPopInDuration;
                    }

                    for (var i = 0; i < seatLandElapsed.Count; i++)
                        seatLandElapsed[i] = catLandDuration;
                }
                else if (!completed && !previousCompleted && required > 0 && previousRequired > 0 &&
                         (color != previousColor || required != previousRequired))
                {
                    transitionFromCoat = displayedCoat;
                    if (ReducedMotion)
                    {
                        swapDipElapsed = swapDipDuration;
                        openPopElapsed = openPopInDuration;
                    }
                    else
                    {
                        swapDipElapsed = 0f;
                        openPopElapsed = 0f;
                    }
                    closedSettleElapsed = closedSettleDuration;
                    for (var i = 0; i < seatLandElapsed.Count; i++)
                        seatLandElapsed[i] = catLandDuration;
                }
                else if (!completed && required > 0 && previousRequired == required && color == previousColor && have > previousHave)
                {
                    EnsureSeatTimers(required);
                    var firstNew = Mathf.Max(0, previousHave);
                    var lastNew = Mathf.Min(have, required);
                    for (var i = firstNew; i < lastNew; i++)
                        seatLandElapsed[i] = 0f;
                }
                else if (completed && !previousCompleted)
                {
                    for (var i = 0; i < seatLandElapsed.Count; i++)
                        seatLandElapsed[i] = catLandDuration;
                }

                targetCoat = color;
            }

            var rebuildSeats = required != previousRequired || have != previousHave || color != previousColor ||
                               completed != previousCompleted;

            previousColor = color;
            previousRequired = required;
            previousHave = have;
            previousHighlighted = highlighted;
            previousDimmed = dimmed;
            previousCompleted = completed;
            previousCompletedProgress = Mathf.Clamp01(completedProgress);

            if (properties == null)
                properties = new MaterialPropertyBlock();

            if (rebuildSeats || markers.Count < required)
            {
                while (markers.Count < required)
                    markers.Add(Instantiate(passengerPrefab, spots));

                EnsureSeatTimers(required);

                var size = SeatWidth(required);
                var seats = StationSeats.Offsets(required, columnPitch, rowPitch);
                for (var i = 0; i < markers.Count; i++)
                {
                    var marker = markers[i];
                    marker.gameObject.SetActive(i < required);
                    if (i >= required)
                        continue;

                    marker.transform.position = spots.TransformPoint(new Vector3(seats[i].x * size, 0, seats[i].y * size));
                    marker.transform.localScale = Vector3.one * size;
                    marker.ShowResting(i < have);
                    marker.Tint(color);
                }

                seatsNeedTint = true;
            }

            ApplyVisualPose(ReducedMotion);
        }

        private void Update()
        {
            if (!Application.isPlaying || !initialized)
                return;

            var dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
                return;

            var reducedMotion = ReducedMotion;
            var dirty = false;
            var breathing = false;

            if (swapDipElapsed < swapDipDuration)
            {
                swapDipElapsed = Mathf.Min(swapDipDuration, swapDipElapsed + dt);
                dirty = true;
            }
            else if (openPopElapsed < openPopInDuration)
            {
                openPopElapsed = Mathf.Min(openPopInDuration, openPopElapsed + dt);
                dirty = true;
            }

            if (closedSettleElapsed < closedSettleDuration)
            {
                closedSettleElapsed = Mathf.Min(closedSettleDuration, closedSettleElapsed + dt);
                dirty = true;
            }

            if (!previousCompleted && previousHave > 0)
            {
                var count = Mathf.Min(previousHave, seatLandElapsed.Count);
                for (var i = 0; i < count; i++)
                {
                    if (seatLandElapsed[i] < catLandDuration)
                    {
                        seatLandElapsed[i] = Mathf.Min(catLandDuration, seatLandElapsed[i] + dt);
                        dirty = true;
                    }
                }

                if (!reducedMotion)
                {
                    sleepClock += dt;
                    breathing = true;
                }
            }

            if (dirty)
                ApplyVisualPose(reducedMotion);
            else if (breathing)
                ApplySeats(reducedMotion, Mathf.Min(previousHave, previousRequired));
        }

        private void ApplyVisualPose(bool reducedMotion)
        {
            if (properties == null)
                properties = new MaterialPropertyBlock();

            var coat = targetCoat;
            var platformScaleMul = Vector3.one;
            var platformOffsetY = 0f;

            if (previousCompleted)
            {
                var donePose = StationTransitionMath.EvaluateDonePlatform(previousCompletedProgress, reducedMotion);
                platformScaleMul = donePose.ScaleMul;
                platformOffsetY = donePose.OffsetY;
                if (donePose.GlowBoost > 0f)
                {
                    coat = Color.Lerp(targetCoat, Color.white, donePose.GlowBoost);
                    coat.a = targetCoat.a;
                }
            }
            else if (previousRequired > 0 && swapDipElapsed < swapDipDuration)
            {
                var dipT = Mathf.Clamp01(swapDipElapsed / swapDipDuration);
                var dipPose = StationTransitionMath.EvaluateDonePlatform(dipT, reducedMotion);
                platformScaleMul = dipPose.ScaleMul;
                platformOffsetY = dipPose.OffsetY;
                coat = Color.Lerp(transitionFromCoat, Color.white, dipPose.GlowBoost);
                coat.a = targetCoat.a;
            }
            else if (previousRequired > 0 && openPopElapsed < openPopInDuration)
            {
                var openPose = StationTransitionMath.EvaluateOpenPopIn(openPopElapsed, openPopInDuration, 0, Mathf.Max(1, previousRequired), reducedMotion);
                platformScaleMul = openPose.PlatformScaleMul;
                platformOffsetY = openPose.PlatformOffsetY;
                coat = Color.Lerp(transitionFromCoat, targetCoat, openPose.ColorBlend);
            }
            else if (previousRequired == 0 && closedSettleElapsed < closedSettleDuration)
            {
                var closedPose = StationTransitionMath.EvaluateClosedSettle(closedSettleElapsed, closedSettleDuration);
                platformScaleMul = closedPose.PlatformScaleMul;
                platformOffsetY = closedPose.PlatformOffsetY;
                coat = Color.Lerp(transitionFromCoat, targetCoat, closedPose.ColorBlend);
            }

            displayedCoat = coat;
            ApplyColours(coat);

            if (platformModel != null)
            {
                platformModel.localScale = Vector3.Scale(basePlatformScale, platformScaleMul);
                platformModel.localPosition = basePlatformPos + new Vector3(0f, platformOffsetY, 0f);
            }

            ApplySeats(reducedMotion, previousRequired);
        }

        // The deck stays neutral; the coat shows on the sign and the seat rings, which carry the flashes and blends.
        private void ApplyColours(Color coat)
        {
            SharedColorMaterials.Apply(platform, deckColor);

            var open = previousRequired > 0;
            if (sign.activeSelf != open)
                sign.SetActive(open);

            if (!open)
                return;

            var transient = coat != targetCoat;
            var lit = coat * signBrightness;
            lit.a = coat.a;
            if (transient)
            {
                properties.SetColor(BaseColor, lit);
                signPanel.SetPropertyBlock(properties);
            }
            else
            {
                SharedColorMaterials.Apply(signPanel, lit);
            }

            if (!seatsNeedTint && coat == tintedSeatCoat)
                return;

            seatsNeedTint = false;
            tintedSeatCoat = coat;
            var rim = coat * seatRimShade;
            rim.a = coat.a;
            var paw = Color.Lerp(seatCentreColor, coat, pawPrintTintShare);
            paw.a = seatCentreColor.a;
            for (var i = 0; i < previousRequired && i < markers.Count; i++)
                markers[i].TintCushion(rim, seatCentreColor, paw, transient);
        }

        private void ApplySeats(bool reducedMotion, int count)
        {
            for (var i = 0; i < count && i < markers.Count; i++)
            {
                var marker = markers[i];
                if (marker == null)
                    continue;

                var occupied = i < previousHave;
                if (previousCompleted)
                {
                    var seatDone = StationTransitionMath.EvaluateDoneSeat(previousCompletedProgress, i, previousRequired, reducedMotion);
                    marker.SetRestPose(
                        occupied && seatDone.CatScale > 0.001f,
                        Vector3.one * seatDone.CatScale,
                        seatDone.CatHopY,
                        Vector3.one * seatDone.CushionScale);
                }
                else if (swapDipElapsed < swapDipDuration)
                {
                    var dipT = Mathf.Clamp01(swapDipElapsed / swapDipDuration);
                    var shrinkScale = 1f - Mathf.SmoothStep(0f, 1f, dipT);
                    marker.SetRestPose(
                        occupied && shrinkScale > 0.001f,
                        Vector3.one * shrinkScale,
                        0f,
                        Vector3.one * shrinkScale);
                }
                else if (openPopElapsed < openPopInDuration)
                {
                    var openPose = StationTransitionMath.EvaluateOpenPopIn(openPopElapsed, openPopInDuration, i, previousRequired, reducedMotion);
                    marker.SetRestPose(
                        occupied,
                        Vector3.one,
                        0f,
                        Vector3.one * openPose.CushionScale);
                }
                else if (occupied)
                {
                    var landElapsed = i < seatLandElapsed.Count ? seatLandElapsed[i] : catLandDuration;
                    var landPose = StationTransitionMath.EvaluateCatLandBounce(landElapsed, catLandDuration, reducedMotion);
                    var breathScale = landElapsed >= catLandDuration
                        ? StationTransitionMath.EvaluateSleepBreath(sleepClock, i, reducedMotion)
                        : Vector3.one;
                    marker.SetRestPose(
                        true,
                        Vector3.Scale(landPose.CatScale, breathScale),
                        landPose.CatLiftY,
                        landPose.CushionScale);
                }
                else
                {
                    marker.SetRestPose(false, Vector3.one, 0f, Vector3.one);
                }
            }
        }

        private void EnsurePlatformBaseCached()
        {
            if (basePlatformCached || platformModel == null)
                return;

            basePlatformCached = true;
            basePlatformPos = platformModel.localPosition;
            basePlatformScale = platformModel.localScale;
        }

        private void EnsureSeatTimers(int required)
        {
            while (seatLandElapsed.Count < required)
                seatLandElapsed.Add(catLandDuration);
        }

        private void Require(Object value, string field)
        {
            if (value == null)
                throw new System.InvalidOperationException($"StationView.{field} is not set on {name}.");
        }

        private static bool ReducedMotion => AppFlow.IsSessionActive && AppFlow.ReducedMotion;

        /// <summary>Submits stencil-mask draw calls for this station platform, passengers, and extruded outline.</summary>
        internal void DrawStencilMask(Material bodyMask, Material outlineMask, float outlineWidth, Camera camera)
        {
            if (bodyMask == null || outlineMask == null)
                return;

            EnsureMeshCache();
            DrawSlotGroup(platformMeshSlots, bodyMask, camera);
            DrawSlotGroup(markerMeshSlots, bodyMask, camera);

            if (highlightOutline != null && highlightOutline.enabled && highlightOutline.gameObject.activeInHierarchy)
            {
                if (highlightOutlineFilter == null)
                    highlightOutlineFilter = highlightOutline.GetComponent<MeshFilter>();
                var outlineMesh = highlightOutlineFilter != null ? highlightOutlineFilter.sharedMesh : null;
                if (outlineMesh != null)
                {
                    if (outlineMaskProperties == null)
                        outlineMaskProperties = new MaterialPropertyBlock();
                    outlineMaskProperties.Clear();
                    outlineMaskProperties.SetFloat(WidthId, outlineWidth);
                    var matrix = highlightOutline.localToWorldMatrix;
                    var layer = highlightOutline.gameObject.layer;
                    var subCount = outlineMesh.subMeshCount;
                    for (var s = 0; s < subCount; s++)
                        Graphics.DrawMesh(outlineMesh, matrix, outlineMask, layer, camera, s, outlineMaskProperties, false, false, false);
                }
            }
        }

        private void EnsureMeshCache()
        {
            if (platformMeshSlots == null)
                platformMeshSlots = CollectSlots(platformModel, highlightOutline);

            if (cachedMarkerCount != markers.Count)
            {
                cachedMarkerCount = markers.Count;
                markerMeshSlots = CollectSlots(spots, null);
            }
        }

        private static MeshSlot[] CollectSlots(Transform root, Renderer excluded)
        {
            if (root == null)
                return System.Array.Empty<MeshSlot>();

            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var list = new System.Collections.Generic.List<MeshSlot>(renderers.Length);
            for (var i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r == excluded || IsSilhouetteRenderer(r))
                    continue;
                list.Add(new MeshSlot { Filter = r.GetComponent<MeshFilter>(), Renderer = r });
            }
            return list.ToArray();
        }

        private static bool IsSilhouetteRenderer(Renderer r)
        {
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0)
                return false;

            for (var i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].shader != null &&
                    mats[i].shader.name == "CatExpress/Prototype/Tunnel Hull")
                    return true;
            }

            return false;
        }

        private static void DrawSlotGroup(MeshSlot[] slots, Material material, Camera camera)
        {
            if (slots == null)
                return;

            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.Filter == null || slot.Renderer == null ||
                    !slot.Renderer.gameObject.activeInHierarchy || !slot.Renderer.enabled)
                    continue;

                var mesh = slot.Filter.sharedMesh;
                if (mesh == null)
                    continue;

                var matrix = slot.Renderer.localToWorldMatrix;
                var layer = slot.Renderer.gameObject.layer;
                var subCount = mesh.subMeshCount;
                for (var s = 0; s < subCount; s++)
                    Graphics.DrawMesh(mesh, matrix, material, layer, camera, s, null, false, false, false);
            }
        }
    }
}

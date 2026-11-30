using UnityEngine;

namespace CatExpress.Game
{
    public sealed class StationView : MonoBehaviour
    {
        [SerializeField, Tooltip("Platform renderer tinted to match the current station request.")]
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
        [SerializeField, Tooltip("Colour of the cushions; the paw print takes the platform colour.")]
        private Color cushionColor = Color.white;
        [SerializeField, Tooltip("Coat of every cat seated on a cushion, whatever the station colour.")]
        private Color seatedCatColor = new Color(0.52f, 0.54f, 0.57f, 1f);
        [SerializeField, Range(0f, 1f), Tooltip("Reduces the brighter station deck tint to match the train paint under game lighting.")]
        private float coatBrightness = 0.70f;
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
        private MaterialPropertyBlock properties;
        private MaterialPropertyBlock outlineProperties;
        private MaterialPropertyBlock outlineMaskProperties;
        private MeshSlot[] platformMeshSlots;
        private MeshSlot[] markerMeshSlots;
        private int cachedMarkerCount = -1;
        private MeshFilter highlightOutlineFilter;
        private Color previousColor;
        private int previousRequired = -1;
        private int previousHave = -1;
        private bool previousHighlighted;
        private bool previousDimmed;

        public bool ContainsWorldPoint(Vector3 worldPoint, float padding = 0.08f)
        {
            if (platform == null)
                return false;

            var bounds = platform.bounds;
            return worldPoint.x >= bounds.min.x - padding && worldPoint.x <= bounds.max.x + padding &&
                   worldPoint.z >= bounds.min.z - padding && worldPoint.z <= bounds.max.z + padding;
        }

        public void SetDepth(float depth)
        {
            var deckCenter = platform.bounds.center;
            var scale = platformModel.localScale;
            scale.z *= depth;
            platformModel.localScale = scale;
            platformModel.localPosition += platformModel.parent.InverseTransformVector(deckCenter - platform.bounds.center);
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
            Draw(color, required, have, highlighted, Color.white, 0f, false);

        public void Draw(Color color, int required, int have, bool highlighted, Color outlineColor, float outlineWidth, bool dimmed = false)
        {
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

            if (required == previousRequired && have == previousHave && color == previousColor &&
                highlighted == previousHighlighted && dimmed == previousDimmed)
                return;

            previousColor = color;
            previousRequired = required;
            previousHave = have;
            previousHighlighted = highlighted;
            previousDimmed = dimmed;
            if (properties == null)
                properties = new MaterialPropertyBlock();

            var deckColor = required > 0 ? color * coatBrightness : color;
            deckColor.a = color.a;
            properties.SetColor(BaseColor, deckColor);
            platform.SetPropertyBlock(properties);
            while (markers.Count < required)
                markers.Add(Instantiate(passengerPrefab, spots));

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
                marker.Tint(seatedCatColor);
                marker.TintCushion(cushionColor, deckColor);
            }
        }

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
                if (r == null || r == excluded)
                    continue;
                list.Add(new MeshSlot { Filter = r.GetComponent<MeshFilter>(), Renderer = r });
            }
            return list.ToArray();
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

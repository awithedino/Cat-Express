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
        [SerializeField, Min(0.01f), Tooltip("Scale of a waiting passenger marker.")]
        private float waitingScale = 0.19f;
        [SerializeField, Min(0.01f), Tooltip("Scale of a delivered passenger marker.")]
        private float deliveredScale = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Reduces the brighter station deck tint to match the train paint under game lighting.")]
        private float coatBrightness = 0.70f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly System.Collections.Generic.List<PassengerView> markers = new System.Collections.Generic.List<PassengerView>();
        private MaterialPropertyBlock properties;
        private Color previousColor;
        private int previousRequired = -1;
        private int previousHave = -1;

        public void SetDepth(float depth)
        {
            var deckCenter = platform.bounds.center;
            var scale = platformModel.localScale;
            scale.z *= depth;
            platformModel.localScale = scale;
            platformModel.localPosition += platformModel.parent.InverseTransformVector(deckCenter - platform.bounds.center);
        }

        public Vector3 Spot(int index, int required) =>
            spots.TransformPoint(new Vector3((index - (required - 1) * 0.5f) * 0.30f, 0, 0));

        public void Draw(Color color, int required, int have)
        {
            if (required == previousRequired && have == previousHave && color == previousColor)
                return;

            previousColor = color;
            previousRequired = required;
            previousHave = have;
            if (properties == null)
                properties = new MaterialPropertyBlock();

            var deckColor = required > 0 ? color * coatBrightness : color;
            deckColor.a = color.a;
            properties.SetColor(BaseColor, deckColor);
            platform.SetPropertyBlock(properties);
            while (markers.Count < required)
                markers.Add(Instantiate(passengerPrefab, spots));

            for (var i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                marker.gameObject.SetActive(i < required);
                if (i >= required)
                    continue;

                marker.transform.position = Spot(i, required);
                marker.transform.localScale = Vector3.one * (i < have ? deliveredScale : waitingScale);
                marker.Tint(properties, i < have ? Color.white : new Color(0.19f, 0.24f, 0.26f));
            }
        }
    }
}

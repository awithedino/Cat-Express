using UnityEngine;

namespace CatExpress.Game
{
    public sealed class StationView : MonoBehaviour
    {
        [SerializeField, Tooltip("Platform renderer tinted to match the current station request.")]
        private Renderer platform;
        [SerializeField, Tooltip("Parent for the current request's passenger markers.")]
        private Transform spots;
        [SerializeField, Tooltip("Marker shared by requested, delivered and in-flight passengers.")]
        private Renderer passengerPrefab;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly System.Collections.Generic.List<Renderer> markers = new System.Collections.Generic.List<Renderer>();
        private MaterialPropertyBlock properties;
        private Color previousColor;
        private int previousRequired = -1;
        private int previousHave = -1;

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

            properties.SetColor(BaseColor, color);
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
                marker.transform.localScale = Vector3.one * (i < have ? 0.22f : 0.12f);
                properties.SetColor(BaseColor, i < have ? Color.white : new Color(0.19f, 0.24f, 0.26f));
                marker.SetPropertyBlock(properties);
            }
        }
    }
}

using UnityEngine;

namespace CatExpress.Game
{
    public sealed class TrainCarView : MonoBehaviour
    {
        [SerializeField, Tooltip("Main painted carriage or engine body.")]
        private Renderer body;
        [SerializeField, Tooltip("Raised cab identifying the forward-facing engine.")]
        private GameObject cab;
        [SerializeField, Tooltip("Passenger marker visible while this carriage holds a cat.")]
        private GameObject passenger;
        [SerializeField, Tooltip("Highlight shown by Hint.")]
        private GameObject highlight;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public void SetColor(Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color);
            body.SetPropertyBlock(properties);
        }

        public void Draw(Vector3 position, Vector3 direction, float size, bool engine, bool hasCat, bool isHinted)
        {
            transform.localPosition = position;
            if (direction.sqrMagnitude > 0.00000001f)
                transform.localRotation = Quaternion.LookRotation(direction);

            transform.localScale = Vector3.one * size;
            cab.SetActive(engine);
            passenger.SetActive(hasCat);
            highlight.SetActive(isHinted);
        }
    }
}

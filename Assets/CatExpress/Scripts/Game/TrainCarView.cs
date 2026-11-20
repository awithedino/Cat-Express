using UnityEngine;

namespace CatExpress.Game
{
    public sealed class TrainCarView : MonoBehaviour
    {
        [SerializeField, Tooltip("Main painted carriage body.")]
        private Renderer body;
        [SerializeField, Tooltip("Engine model, facing local positive Z.")]
        private GameObject cab;
        [SerializeField, Tooltip("Carriage model, facing local positive Z.")]
        private GameObject carriage;
        [SerializeField, Tooltip("Engine parts that share the train's paint color.")]
        private Renderer[] enginePaint;
        [SerializeField, Tooltip("Roof renderers with a badge in the train's station color.")]
        private Renderer[] roofBadges;
        [SerializeField, Tooltip("Passenger marker visible while this carriage holds a cat.")]
        private GameObject passenger;
        [SerializeField, Tooltip("Highlight shown by Hint.")]
        private GameObject highlight;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BadgeColor = Shader.PropertyToID("_BadgeColor");

        public void SetColor(Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color);
            body.SetPropertyBlock(properties);
            foreach (var part in enginePaint)
                part.SetPropertyBlock(properties);

            properties.Clear();
            properties.SetColor(BadgeColor, color);
            foreach (var roof in roofBadges)
                roof.SetPropertyBlock(properties);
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
    }
}

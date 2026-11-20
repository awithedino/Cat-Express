using UnityEngine;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    public sealed class PassengerView : MonoBehaviour
    {
        [SerializeField, Tooltip("The painted parts of the cat, excluding eyes and other details.")]
        private Renderer[] coat;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        internal void Tint(MaterialPropertyBlock properties, Color color)
        {
            properties.SetColor(BaseColor, color);
            foreach (var part in coat)
                part.SetPropertyBlock(properties);
        }
    }
}

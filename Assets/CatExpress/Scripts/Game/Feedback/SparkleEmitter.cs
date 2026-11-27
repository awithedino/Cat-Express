using System;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Emits sparkles at a point. Shape, speed, size and lifetime come from the particle system on the prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class SparkleEmitter : MonoBehaviour
    {
        [SerializeField, Tooltip("World-space particle system with the sparkle sprite. Emission rate 0.")]
        private ParticleSystem sparkles;

        private void Awake()
        {
            if (sparkles == null)
                throw new InvalidOperationException("SparkleEmitter requires a particle system.");
        }

        private void OnDisable() => Clear();

        public void Emit(Vector3 position, int count)
        {
            if (count <= 0)
                return;

            sparkles.gameObject.SetActive(true);
            sparkles.Emit(new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true }, count);
        }

        public void Clear()
        {
            if (sparkles != null)
            {
                sparkles.Clear(true);
                sparkles.gameObject.SetActive(false);
            }
        }
    }
}

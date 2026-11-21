using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>
    /// Shakes a parked train sideways for a blocked tap. It writes only the train root's local offset, which the board never
    /// writes, so it does not fight the board's placement of the cars.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainWiggler : MonoBehaviour
    {
        [SerializeField, Tooltip("Board that draws the trains.")]
        private BoardView board;

        private sealed class Shake
        {
            public Transform Root;
            public Vector3 Origin;
            public Tween Tween;
        }

        private readonly Dictionary<int, Shake> shakes = new Dictionary<int, Shake>();
        private FeedbackConfig config;

        private void Awake()
        {
            if (board == null)
                throw new InvalidOperationException("TrainWiggler requires the board view.");
        }

        private void OnDisable() => Clear();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        /// <param name="strength">1 for the tapped train; less for the blocker.</param>
        public void Wiggle(int trainId, float strength)
        {
            if (strength <= 0 || !board.TryGetEngine(trainId, out var engine) || !board.TryGetTrainRoot(trainId, out var root))
                return;

            Stop(trainId);
            var shake = new Shake { Root = root, Origin = root.localPosition };
            var sideways = Vector3.Cross(Vector3.up, engine.forward).normalized;
            var amplitude = config.WiggleAmplitude * engine.lossyScale.x;
            var frequency = config.WiggleFrequency;
            shakes[trainId] = shake;
            shake.Tween = DOVirtual.Float(strength, 0f, strength * config.WiggleSeconds, current =>
                {
                    var offset = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * frequency) * current * amplitude;
                    root.localPosition = shake.Origin + root.parent.InverseTransformVector(sideways * offset);
                })
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetLink(root.gameObject)
                .OnKill(() => Restore(shake));
        }

        /// <summary>Stops every wiggle and puts the trains back, for a new attempt.</summary>
        public void Clear()
        {
            foreach (var shake in new List<Shake>(shakes.Values))
                shake.Tween.Kill();

            shakes.Clear();
        }

        private void Stop(int trainId)
        {
            if (shakes.TryGetValue(trainId, out var shake))
            {
                shakes.Remove(trainId);
                shake.Tween.Kill();
            }
        }

        private static void Restore(Shake shake)
        {
            if (shake.Root != null)
                shake.Root.localPosition = shake.Origin;
        }
    }
}

using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>The fish that drops onto the station a Treat serves.</summary>
    [DisallowMultipleComponent]
    public sealed class TreatDropView : MonoBehaviour
    {
        // The first part of the bounce flattens the fish; the rest is a small hop.
        private const float SquashShare = 0.35f;

        [SerializeField, Tooltip("Fish sprite. Its material draws above the booster dim on purpose.")]
        private SpriteRenderer fish;
        [SerializeField, Min(0.05f), Tooltip("Seconds the fish takes to fall onto the station.")]
        private float fallSeconds = 0.35f;
        [SerializeField, Min(0f), Tooltip("Seconds of squash and hop before the cats leap.")]
        private float bounceSeconds = 0.15f;
        [SerializeField, Min(0f), Tooltip("Reduced Motion: seconds the still fish shows before the cats leap.")]
        private float stillSeconds = 0.25f;
        [SerializeField, Min(0.01f), Tooltip("Seconds to fade out once the cats have landed.")]
        private float fadeSeconds = 0.15f;
        [SerializeField, Min(0.1f), Tooltip("Fish width as a share of the station deck width.")]
        private float widthShare = 0.85f;
        [SerializeField, Tooltip("Resting height up the screen from the deck centre, in deck widths.")]
        private float restHeightShare = 0.3f;
        [SerializeField, Min(0f), Tooltip("Fall distance down the screen, in deck widths.")]
        private float fallHeightShare = 1.2f;
        [SerializeField, Min(0f), Tooltip("Height of the hop after landing, in deck widths.")]
        private float bounceHeightShare = 0.12f;
        [SerializeField, Range(0f, 0.5f), Tooltip("How much the fish flattens on landing.")]
        private float squash = 0.18f;
        [SerializeField, Min(0f), Tooltip("World units pulled toward the orthographic camera so scenery cannot hide the fish.")]
        private float cameraPull = 2f;

        private TreatDropTimeline timeline;
        private Vector3 deck;
        private Vector3 up;
        private float deckWidth;

        public int StationIndex { get; private set; }
        public bool Released => timeline != null && timeline.Released;
        public bool Done => timeline != null && timeline.Done;

        public void Begin(int stationIndex, Vector3 deckCentre, float width, Camera camera, bool reducedMotion)
        {
            if (fish == null || fish.sprite == null)
                throw new InvalidOperationException($"TreatDropView.fish is not set on {name}.");
            if (camera == null)
                throw new InvalidOperationException("TreatDropView needs a camera.");

            StationIndex = stationIndex;
            deckWidth = width;
            up = camera.transform.up;
            deck = deckCentre - camera.transform.forward * cameraPull;
            transform.rotation = camera.transform.rotation;
            timeline = new TreatDropTimeline(fallSeconds, bounceSeconds, stillSeconds, fadeSeconds, reducedMotion);
            Pose();
        }

        /// <summary>Advances and poses the fish. Returns true only on the call that releases the Treat.</summary>
        public bool Advance(float seconds, bool catsLanded)
        {
            if (timeline == null)
                return false;

            var released = timeline.Advance(seconds, catsLanded);
            Pose();
            return released;
        }

        private void Pose()
        {
            var bounce = timeline.Bounce;
            var flat = bounce < SquashShare ? Mathf.Sin(bounce / SquashShare * Mathf.PI) * squash : 0f;
            var hop = bounce > SquashShare
                ? Mathf.Sin((bounce - SquashShare) / (1f - SquashShare) * Mathf.PI) * bounceHeightShare
                : 0f;
            var height = restHeightShare + fallHeightShare * timeline.Height + hop;
            transform.position = deck + up * (height * deckWidth);

            var size = deckWidth * widthShare / fish.sprite.bounds.size.x;
            transform.localScale = new Vector3(size * (1f + flat), size * (1f - flat), size);

            var color = fish.color;
            color.a = timeline.Alpha;
            fish.color = color;
        }
    }
}

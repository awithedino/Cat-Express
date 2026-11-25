using UnityEngine;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class HomeTrainView : MonoBehaviour
    {
        [SerializeField, Tooltip("Clipped strip the train travels across.")]
        private RectTransform lane;
        [SerializeField, Min(1f), Tooltip("Travel speed in canvas units per second.")]
        private float speed = 260f;
        [SerializeField, Min(0f), Tooltip("Seconds before the first pass.")]
        private float firstDelay = 1f;
        [SerializeField, Min(0f), Tooltip("Seconds between passes.")]
        private float rest = 10f;

        private RectTransform train;
        private CanvasGroup group;
        private float nextPass;
        private float direction;

        private void Awake()
        {
            train = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            if (lane == null)
                throw new System.InvalidOperationException("HomeTrainView.lane is required.");
        }

        private void OnEnable()
        {
            group.alpha = 0f;
            direction = 0f;
            nextPass = Time.unscaledTime + firstDelay;
        }

        private void Update()
        {
            if (AppFlow.ReducedMotion)
            {
                group.alpha = 0f;
                direction = 0f;
                return;
            }

            var edge = (lane.rect.width + train.rect.width) * 0.5f;
            if (direction == 0f)
            {
                if (Time.unscaledTime < nextPass || edge <= 0f)
                    return;

                direction = Random.value < 0.5f ? -1f : 1f;
                train.localScale = new Vector3(direction, 1f, 1f);
                train.anchoredPosition = new Vector2(-edge * direction, 0f);
                group.alpha = 1f;
            }

            var offset = train.anchoredPosition;
            offset.x += direction * speed * Time.unscaledDeltaTime;
            train.anchoredPosition = offset;
            if (offset.x * direction < edge)
                return;

            group.alpha = 0f;
            direction = 0f;
            nextPass = Time.unscaledTime + rest;
        }
    }
}

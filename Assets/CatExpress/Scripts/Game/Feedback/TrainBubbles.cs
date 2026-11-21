using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CatExpress.Game.Feedback
{
    /// <summary>Pooled text bubbles on an Overlay canvas, placed over a train's or station's projected position.</summary>
    [DisallowMultipleComponent]
    public sealed class TrainBubbles : MonoBehaviour
    {
        [SerializeField, Tooltip("Camera that draws the board; projects world positions to the screen.")]
        private Camera boardCamera;
        [SerializeField, Tooltip("The SafeArea rect of the banner canvas (Overlay). Its anchors are set from the safe area and the play column here. Bubbles live under it with centred anchors and are kept inside it.")]
        private RectTransform canvasRoot;
        [SerializeField, Tooltip("Bubble prefab with its text and Raycast Target off.")]
        private TrainBubbleView bubblePrefab;
        [SerializeField, Tooltip("Board that draws the trains and stations.")]
        private BoardView board;

        private sealed class Active
        {
            public TrainBubbleView View;
            public bool OnStation;
            public int Id;
            public Vector3 LastWorld;
            public Sequence Sequence;
        }

        private readonly List<Active> active = new List<Active>();
        private readonly Stack<TrainBubbleView> pool = new Stack<TrainBubbleView>();
        private FeedbackConfig config;
        private Rect previousSafeArea;
        private Vector2Int previousSize;

        private void Awake()
        {
            if (boardCamera == null || canvasRoot == null || bubblePrefab == null || board == null)
                throw new InvalidOperationException("TrainBubbles requires the board camera, the canvas root, a bubble prefab and the board view.");
        }

        private void OnEnable() => ApplySafeArea();

        private void OnDisable() => Clear();

        public void Configure(FeedbackConfig feedbackConfig) => config = feedbackConfig;

        public void ShowOnTrain(int trainId, string text, float seconds) => Show(false, trainId, text, seconds);

        public void ShowAtStation(int stationIndex, string text, float seconds) => Show(true, stationIndex, text, seconds);

        /// <summary>Removes every bubble, for a new attempt.</summary>
        public void Clear()
        {
            for (var i = active.Count - 1; i >= 0; i--)
                Release(active[i]);
        }

        private void LateUpdate()
        {
            ApplySafeArea();
            foreach (var bubble in active)
                Place(bubble);
        }

        // The same anchors as the HUD, so bubbles share its column space.
        private void ApplySafeArea()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size == previousSize && safe == previousSafeArea)
                return;

            previousSize = size;
            previousSafeArea = safe;
            var anchors = BoardProjection.SafeColumnAnchors(safe, size);
            canvasRoot.anchorMin = anchors.min;
            canvasRoot.anchorMax = anchors.max;
            canvasRoot.offsetMin = Vector2.zero;
            canvasRoot.offsetMax = Vector2.zero;
        }

        private void Show(bool onStation, int id, string text, float seconds)
        {
            if (!TryWorld(onStation, id, out var world))
                return;

            Active bubble = null;
            foreach (var other in active)
            {
                if (other.OnStation == onStation && other.Id == id)
                {
                    bubble = other;
                    break;
                }
            }

            if (bubble == null)
            {
                bubble = new Active { View = pool.Count > 0 ? pool.Pop() : Instantiate(bubblePrefab, canvasRoot) };
                active.Add(bubble);
            }
            else if (bubble.Sequence != null)
            {
                bubble.Sequence.Kill();
            }

            bubble.OnStation = onStation;
            bubble.Id = id;
            bubble.LastWorld = world;
            var view = bubble.View;
            view.gameObject.SetActive(true);
            view.SetText(text);
            view.Group.alpha = 1f;
            view.Visual.localScale = Vector3.one * config.BubbleStartScale;
            Place(bubble);

            var fade = Mathf.Min(config.BubbleFadeSeconds, seconds);
            bubble.Sequence = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(view.gameObject)
                .Append(view.Visual.DOScale(1f, config.BubblePopSeconds).SetEase(Ease.OutBack))
                .AppendInterval(Mathf.Max(0f, seconds - config.BubblePopSeconds - fade))
                .Append(view.Group.DOFade(0f, fade))
                .OnComplete(() => Release(bubble));
        }

        private bool TryWorld(bool onStation, int id, out Vector3 world)
        {
            if (onStation)
            {
                if (board.TryGetStation(id, out var station))
                {
                    world = station.transform.position;
                    return true;
                }
            }
            else if (board.TryGetEngine(id, out var engine))
            {
                world = engine.position;
                return true;
            }

            world = default;
            return false;
        }

        private void Place(Active bubble)
        {
            if (TryWorld(bubble.OnStation, bubble.Id, out var world))
                bubble.LastWorld = world;

            var screen = boardCamera.WorldToScreenPoint(bubble.LastWorld);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, screen, null, out var local))
                return;

            var view = bubble.View;
            var half = view.Rect.rect.size * 0.5f;
            var area = canvasRoot.rect;
            var position = local + view.AnchorOffset;
            position.x = Mathf.Clamp(position.x, area.xMin + half.x, Mathf.Max(area.xMin + half.x, area.xMax - half.x));
            position.y = Mathf.Clamp(position.y, area.yMin + half.y, Mathf.Max(area.yMin + half.y, area.yMax - half.y));
            view.Rect.anchoredPosition = position;
        }

        private void Release(Active bubble)
        {
            if (bubble.Sequence != null)
                bubble.Sequence.Kill();

            active.Remove(bubble);
            if (bubble.View == null)
                return;

            bubble.View.gameObject.SetActive(false);
            pool.Push(bubble.View);
        }
    }
}

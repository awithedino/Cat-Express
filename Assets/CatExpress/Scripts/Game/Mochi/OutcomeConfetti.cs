using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Confetti that keeps falling from the top of the canvas while it is active. Drawn from vertices, no textures.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OutcomeConfetti : MaskableGraphic
    {
        [SerializeField, Range(10, 200), Tooltip("Number of paper pieces.")]
        private int pieceCount = 70;
        [SerializeField, Min(0.5f), Tooltip("Seconds over which the pieces start falling, so they pour in from the top.")]
        private float pourSeconds = 1.6f;
        [SerializeField, Tooltip("Fall speed range in canvas units per second.")]
        private Vector2 fallSpeed = new Vector2(380f, 760f);
        [SerializeField, Tooltip("Piece width range in canvas units.")]
        private Vector2 pieceWidth = new Vector2(16f, 30f);
        [SerializeField, Range(0.3f, 1f), Tooltip("Piece height as a fraction of its width.")]
        private float pieceAspect = 0.55f;
        [SerializeField, Min(0f), Tooltip("Side-to-side sway in canvas units.")]
        private float swayAmount = 55f;
        [SerializeField, Min(0f), Tooltip("Spin speed in turns per second.")]
        private float spinSpeed = 0.9f;
        [SerializeField, Tooltip("Paper colours.")]
        private Color32[] colors =
        {
            new Color32(255, 196, 61, 255), new Color32(255, 107, 107, 255), new Color32(86, 204, 242, 255),
            new Color32(139, 224, 106, 255), new Color32(190, 130, 255, 255), new Color32(255, 150, 215, 255)
        };
        [SerializeField, Tooltip("Seed that fixes the layout of the pieces.")]
        private int seed = 7;

        private struct Piece
        {
            public float x, delay, speed, width, sway, swayRate, phase, spin;
            public int color;
        }

        private Piece[] pieces;
        private float startedAt;

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            startedAt = Time.unscaledTime;
            BuildPieces();
            SetVerticesDirty();
        }

        private void Update()
        {
            if (!AppFlow.ReducedMotion)
                SetVerticesDirty();
        }

        private void BuildPieces()
        {
            var random = new System.Random(seed);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);
            var count = Mathf.Max(1, pieceCount);
            pieces = new Piece[count];
            for (var i = 0; i < count; i++)
            {
                pieces[i] = new Piece
                {
                    x = Next(0f, 1f),
                    delay = Next(0f, Mathf.Max(0.1f, pourSeconds)),
                    speed = Next(fallSpeed.x, fallSpeed.y),
                    width = Next(pieceWidth.x, pieceWidth.y),
                    sway = Next(0.4f, 1f) * swayAmount,
                    swayRate = Next(1.2f, 2.6f),
                    phase = Next(0f, Mathf.PI * 2f),
                    spin = Next(0.5f, 1.5f) * spinSpeed * (random.Next(2) == 0 ? 1f : -1f),
                    color = random.Next(Mathf.Max(1, colors.Length))
                };
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (AppFlow.ReducedMotion || pieces == null || colors == null || colors.Length == 0)
                return;

            var rect = rectTransform.rect;
            var elapsed = Time.unscaledTime - startedAt;
            for (var i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                var age = elapsed - piece.delay;
                if (age < 0f)
                    continue;

                var margin = piece.width * 2f;
                var cycle = rect.height + margin * 2f;
                var travelled = Mathf.Repeat(age * piece.speed, cycle);
                var y = rect.yMax + margin - travelled;
                var x = rect.xMin + piece.x * rect.width + Mathf.Sin(age * piece.swayRate + piece.phase) * piece.sway;
                var turn = age * piece.spin * Mathf.PI * 2f + piece.phase;
                AddPiece(vertices, new Vector2(x, y), piece.width, piece.width * pieceAspect, turn, colors[piece.color]);
            }
        }

        // The cosine squeezes the height as the piece turns, which reads as paper flipping in the air.
        private static void AddPiece(VertexHelper vertices, Vector2 center, float width, float height, float turn, Color32 color)
        {
            var half = new Vector2(width, height * Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(turn)))) * 0.5f;
            var tilt = turn * 0.5f;
            var cos = Mathf.Cos(tilt);
            var sin = Mathf.Sin(tilt);
            var start = vertices.currentVertCount;
            AddVertex(vertices, center + Rotate(new Vector2(-half.x, -half.y), cos, sin), color);
            AddVertex(vertices, center + Rotate(new Vector2(-half.x, half.y), cos, sin), color);
            AddVertex(vertices, center + Rotate(new Vector2(half.x, half.y), cos, sin), color);
            AddVertex(vertices, center + Rotate(new Vector2(half.x, -half.y), cos, sin), color);
            vertices.AddTriangle(start, start + 1, start + 2);
            vertices.AddTriangle(start, start + 2, start + 3);
        }

        private static Vector2 Rotate(Vector2 point, float cos, float sin) =>
            new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);

        private static void AddVertex(VertexHelper vertices, Vector2 position, Color32 color) =>
            vertices.AddVert(new Vector3(position.x, position.y, 0f), color, Vector2.zero);
    }
}

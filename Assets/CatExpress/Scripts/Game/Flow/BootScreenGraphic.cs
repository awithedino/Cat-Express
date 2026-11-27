using System;
using CatExpress.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Draws a dusk landscape and a train that travels with Boot's progress.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class BootScreenGraphic : MaskableGraphic
    {
        [Serializable]
        private sealed class Palette
        {
            [SerializeField, Tooltip("Deep night at the top of the sky.")] public Color navy = new Color32(19, 23, 45, 255);
            [SerializeField, Tooltip("Indigo in the upper sky.")] public Color indigo = new Color32(38, 39, 76, 255);
            [SerializeField, Tooltip("Violet between night and dusk.")] public Color violet = new Color32(81, 62, 107, 255);
            [SerializeField, Tooltip("Rose in the lower sky.")] public Color rose = new Color32(167, 94, 124, 255);
            [SerializeField, Tooltip("Warm light behind the mound.")] public Color horizon = new Color32(245, 167, 120, 255);
            [SerializeField, Tooltip("Cool end of the star colour range.")] public Color star = new Color32(212, 219, 247, 255);
            [SerializeField, Tooltip("Warm end of the star colour range.")] public Color warmStar = new Color32(255, 232, 195, 255);
            [SerializeField, Tooltip("Shadow at the foot of the mound.")] public Color ground = new Color32(18, 22, 37, 255);
            [SerializeField, Tooltip("Mound colour just below the rim.")] public Color crest = new Color32(47, 43, 60, 255);
            [SerializeField, Tooltip("Dusk light along the mound rim.")] public Color rim = new Color32(112, 82, 99, 255);
            [SerializeField, Tooltip("Rail lit by the dusk sky.")] public Color rail = new Color32(212, 159, 137, 255);
            [SerializeField, Tooltip("Shadowed rail and sleepers.")] public Color sleeper = new Color32(111, 80, 86, 255);
            [SerializeField, Tooltip("Warm engine paint.")] public Color engine = new Color32(184, 82, 66, 255);
            [SerializeField, Tooltip("Teal carriage paint.")] public Color teal = new Color32(66, 111, 117, 255);
            [SerializeField, Tooltip("Cream carriage paint in the evening light.")] public Color cream = new Color32(181, 148, 128, 255);
            [SerializeField, Tooltip("Chassis and roofs.")] public Color metal = new Color32(54, 44, 56, 255);
            [SerializeField, Tooltip("Wheels and window frames.")] public Color shadow = new Color32(38, 30, 44, 255);
            [SerializeField, Tooltip("Spokes, boiler hoops and couplers.")] public Color trim = new Color32(212, 144, 114, 255);
            [SerializeField, Tooltip("Lit windows and headlamp.")] public Color light = new Color32(255, 214, 143, 255);
            [SerializeField, Tooltip("Smoke lit from below by dusk.")] public Color smoke = new Color32(213, 172, 173, 255);
            [SerializeField, Tooltip("Loading label tint.")] public Color label = new Color32(246, 221, 201, 255);
        }

        [SerializeField, Tooltip("Vertex colours for the Boot artwork.")] private Palette palette = new Palette();
        [SerializeField, Tooltip("Optional loading label. Its font and placement are set on the prefab.")]
        private TMP_Text loadingLabel;
        [SerializeField, Min(0f), Tooltip("Unscaled seconds between loading dots.")]
        private float dotInterval = 0.4f;

        [SerializeField, Range(0f, 1f), Tooltip("Top of the dusk glow as a fraction of canvas height.")]
        private float duskHeight = 0.53f;
        [SerializeField, Range(0, 300), Tooltip("Number of stars in the fixed pattern.")]
        private int starCount = 140;
        [SerializeField, Range(0f, 1f), Tooltip("Lowest star height as a fraction of the canvas.")]
        private float starFloor = 0.56f;
        [SerializeField, Tooltip("Minimum and maximum star diameters in canvas units.")]
        private Vector2 starDiameter = new Vector2(1.5f, 4f);
        [SerializeField, Min(0f), Tooltip("Twinkles per unscaled second for animated stars.")]
        private float twinkleRate = 0.23f;

        [SerializeField, Range(0f, 1f), Tooltip("Mound height at the screen edges as a fraction of canvas height.")]
        private float horizonHeight = 0.29f;
        [SerializeField, Range(0f, 0.25f), Tooltip("Extra height at the mound crest as a fraction of canvas height.")]
        private float moundRise = 0.075f;
        [SerializeField, Range(0.1f, 0.9f), Tooltip("Horizontal location of the highest part of the mound.")]
        private float crestX = 0.54f;
        [SerializeField, Min(0f), Tooltip("Rim thickness in canvas units.")]
        private float rimWidth = 2.5f;
        [SerializeField, Min(0f), Tooltip("Height of the upper rail above the crest in canvas units.")]
        private float trackOffset = 11f;
        [SerializeField, Min(0f), Tooltip("Space between the rails in canvas units.")]
        private float railSeparation = 5.5f;
        [SerializeField, Min(0f), Tooltip("Rail line width in canvas units.")]
        private float railWidth = 2.2f;
        [SerializeField, Min(1f), Tooltip("Distance between adjacent sleepers in canvas units.")]
        private float sleeperSpacing = 19f;
        [SerializeField, Min(0f), Tooltip("Width of each sleeper in canvas units.")]
        private float sleeperWidth = 3.5f;

        [SerializeField, Range(0f, 1f), Tooltip("Starting position of the engine nose as a fraction of canvas width.")]
        private float startX = 0.30f;
        [SerializeField, Range(0f, 1f), Tooltip("Arrival position of the engine nose as a fraction of canvas width.")]
        private float endX = 0.88f;
        [SerializeField, Min(0f), Tooltip("Maximum progress units the train can travel per unscaled second.")]
        private float maxProgressPerSecond = 1.4f;
        [SerializeField, Min(1f), Tooltip("Engine length in canvas units.")]
        private float engineLength = 122f;
        [SerializeField, Min(1f), Tooltip("Length of each carriage in canvas units.")]
        private float carriageLength = 88f;
        [SerializeField, Min(0f), Tooltip("Space between cars in canvas units.")]
        private float carGap = 9f;
        [SerializeField, Min(1f), Tooltip("Height of the engine in canvas units, including its chimney.")]
        private float trainHeight = 63f;
        [SerializeField, Min(1f), Tooltip("Wheel radius in canvas units.")]
        private float wheelRadius = 8f;
        [SerializeField, Min(0f), Tooltip("Maximum train bob displacement in canvas units.")]
        private float bobDistance = 0.55f;
        [SerializeField, Min(0f), Tooltip("Train bobs per unscaled second.")]
        private float bobRate = 0.8f;

        [SerializeField, Min(0f), Tooltip("Unscaled seconds for a smoke puff to rise and fade. Zero hides smoke.")]
        private float smokeLifetime = 2.65f;
        [SerializeField, Tooltip("Initial and final puff radii in canvas units.")]
        private Vector2 smokeRadius = new Vector2(3f, 15f);
        [SerializeField, Min(0f), Tooltip("How far a smoke puff rises in canvas units.")]
        private float smokeRise = 64f;
        [SerializeField, Min(0f), Tooltip("Leftward smoke drift in canvas units.")]
        private float smokeDrift = 41f;
        [SerializeField, Min(0f), Tooltip("Additional leftward drift in canvas units at maximum speed.")]
        private float smokeSpeedDrift = 27f;

        private const int StarSeed = 2719;
        private const int CurveSegments = 96;
        private const int CircleSegments = 16;
        private const int SmokePuffCount = 6;
        private static readonly Vector2[] CirclePoints = CreateCirclePoints();
        private static readonly string[] LoadingText =
        {
            "Loading<alpha=#00>...", "Loading.<alpha=#00>..", "Loading..<alpha=#00>.", "Loading..."
        };

        private Vector4[] stars;
        private float targetProgress;
        private float animationTime;
        private float shownAt;
        private float speedFraction;
        private bool reducedMotion;

        public float DisplayedProgress { get; private set; }
        public bool HasArrived => DisplayedProgress >= 1f && targetProgress >= 1f;

        public void SetProgress(float value01) => targetProgress = Mathf.Clamp01(value01);

        public void SetReducedMotion(bool value)
        {
            if (reducedMotion == value)
                return;

            reducedMotion = value;
            RefreshLabel();
            SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            shownAt = animationTime = Time.unscaledTime;
            RefreshLabel();
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            var next = BootProgress.Step(DisplayedProgress, targetProgress, dt, maxProgressPerSecond);
            var moved = next != DisplayedProgress;
            var currentSpeed = dt > 0f && maxProgressPerSecond > 0f
                ? Mathf.Clamp01((next - DisplayedProgress) / (dt * maxProgressPerSecond))
                : 0f;
            speedFraction = smokeLifetime > 0f
                ? Mathf.MoveTowards(speedFraction, currentSpeed, dt * SmokePuffCount / smokeLifetime)
                : 0f;
            DisplayedProgress = next;

            var now = Time.unscaledTime;
            var animated = !reducedMotion && now != animationTime &&
                (twinkleRate > 0f || smokeLifetime > 0f || (bobDistance > 0f && bobRate > 0f));
            animationTime = now;
            RefreshLabel();
            if (moved || animated)
                SetVerticesDirty();
        }

        private void RefreshLabel()
        {
            // Edit mode must not write label text or colour into the scene instance.
            if (loadingLabel == null || !Application.isPlaying)
                return;

            var dots = reducedMotion || dotInterval <= 0f ? LoadingText.Length - 1 :
                (int)((animationTime - shownAt) / dotInterval) % LoadingText.Length;
            var label = LoadingText[dots];
            if (loadingLabel.text != label) loadingLabel.text = label;
            if (loadingLabel.color != palette.label) loadingLabel.color = palette.label;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            var scale = Mathf.Min(1f, Mathf.Min(rect.width / 1080f, rect.height / 1920f));
            DrawSky(mesh, rect, scale);
            DrawMoundAndTrack(mesh, rect, scale);
            DrawTrain(mesh, rect, scale);
        }

        private void DrawSky(VertexHelper mesh, Rect rect, float scale)
        {
            var glow = Mathf.Lerp(rect.yMin, rect.yMax, Mathf.Min(duskHeight, horizonHeight + moundRise * 0.75f));
            var violet = Mathf.Lerp(rect.yMin, rect.yMax, duskHeight);
            var rose = Mathf.Lerp(glow, violet, 0.44f);
            var indigo = Mathf.Lerp(violet, rect.yMax, 0.49f);
            Band(mesh, rect, rect.yMin, glow, palette.horizon, palette.horizon);
            Band(mesh, rect, glow, rose, palette.horizon, palette.rose);
            Band(mesh, rect, rose, violet, palette.rose, palette.violet);
            Band(mesh, rect, violet, indigo, palette.violet, palette.indigo);
            Band(mesh, rect, indigo, rect.yMax, palette.indigo, palette.navy);

            EnsureStars();
            var floor = Mathf.Max(duskHeight, starFloor);
            for (var i = 0; i < stars.Length; i++)
            {
                var sample = stars[i];
                var point = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, sample.x),
                    Mathf.Lerp(rect.yMin, rect.yMax, Mathf.Lerp(floor, 1f, sample.y)));
                var tint = Color.Lerp(palette.star, palette.warmStar, sample.z);
                if (!reducedMotion && i % 4 == 0 && twinkleRate > 0f)
                    tint.a *= Mathf.Lerp(0.4f, 1f, Wave(animationTime * twinkleRate + sample.w));
                var radius = Mathf.Lerp(starDiameter.x, starDiameter.y, sample.z) * (0.5f * scale);
                var across = Vector2.right * (radius * 0.65f);
                var up = Vector2.up * radius;
                Fill(mesh, point - across, point + up, point + across, point - up, tint, tint);
            }
        }

        private void EnsureStars()
        {
            var count = Mathf.Clamp(starCount, 0, 300);
            if (stars != null && stars.Length == count)
                return;

            var random = new System.Random(StarSeed);
            stars = new Vector4[count];
            for (var i = 0; i < count; i++)
                stars[i] = new Vector4((float)random.NextDouble(), Mathf.Sqrt((float)random.NextDouble()),
                    (float)random.NextDouble(), (float)random.NextDouble());
        }

        private float HillY(Rect rect, float x)
        {
            var fraction = Mathf.InverseLerp(rect.xMin, rect.xMax, x);
            var halfWidth = fraction < crestX ? crestX : 1f - crestX;
            var wave = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (fraction - crestX) / halfWidth);
            return rect.yMin + rect.height * (horizonHeight + moundRise * wave);
        }

        private Vector2 RailPoint(Rect rect, float x, float scale) => new Vector2(x, HillY(rect, x) + trackOffset * scale);

        private void DrawMoundAndTrack(VertexHelper mesh, Rect rect, float scale)
        {
            var previous = new Vector2(rect.xMin, HillY(rect, rect.xMin));
            for (var i = 1; i <= CurveSegments; i++)
            {
                var x = Mathf.Lerp(rect.xMin, rect.xMax, i / (float)CurveSegments);
                var next = new Vector2(x, HillY(rect, x));
                Fill(mesh, new Vector2(previous.x, rect.yMin), previous, next, new Vector2(next.x, rect.yMin),
                    palette.ground, palette.crest);
                Fill(mesh, previous - Vector2.up * (rimWidth * scale), previous, next,
                    next - Vector2.up * (rimWidth * scale), palette.crest, palette.rim);
                previous = next;
            }

            var spacing = Mathf.Max(1f, sleeperSpacing) * scale;
            var sleepers = Mathf.Clamp(Mathf.CeilToInt(rect.width / spacing), 1, 450);
            for (var i = 0; i < sleepers; i++)
            {
                var x = Mathf.Lerp(rect.xMin, rect.xMax, (i + 0.5f) / sleepers);
                var point = RailPoint(rect, x, scale);
                var tangent = RailTangent(rect, x, scale);
                var normal = new Vector2(-tangent.y, tangent.x);
                Line(mesh, point - normal * ((railSeparation + sleeperWidth) * scale),
                    point + normal * (sleeperWidth * scale), sleeperWidth * scale, palette.sleeper);
            }

            var railDrop = Vector2.up * (railSeparation * scale);
            var last = RailPoint(rect, rect.xMin, scale);
            for (var i = 1; i <= CurveSegments; i++)
            {
                var next = RailPoint(rect, Mathf.Lerp(rect.xMin, rect.xMax, i / (float)CurveSegments), scale);
                Line(mesh, last - railDrop, next - railDrop, railWidth * scale, palette.sleeper);
                Line(mesh, last, next, railWidth * scale, palette.rail);
                last = next;
            }
        }

        private Vector2 RailTangent(Rect rect, float x, float scale)
        {
            var sample = rect.width / CurveSegments;
            return (RailPoint(rect, x + sample, scale) - RailPoint(rect, x - sample, scale)).normalized;
        }

        private CarSpace CarAt(Rect rect, float centerX, float width, float scale, float bob)
        {
            var tangent = RailTangent(rect, centerX, scale);
            var normal = new Vector2(-tangent.y, tangent.x);
            return new CarSpace(RailPoint(rect, centerX, scale) + normal * bob, tangent, width, trainHeight * scale);
        }

        private void DrawTrain(VertexHelper mesh, Rect rect, float scale)
        {
            var originX = Mathf.Lerp(rect.xMin, rect.xMax, startX);
            var nose = Mathf.Lerp(originX, Mathf.Lerp(rect.xMin, rect.xMax, endX), DisplayedProgress);
            var engineSize = engineLength * scale;
            var carriageSize = carriageLength * scale;
            var gap = carGap * scale;
            var wheel = wheelRadius * scale;
            var spin = reducedMotion ? 0f : -(nose - originX) / Mathf.Max(0.001f, wheel);
            var bob = reducedMotion || bobRate <= 0f ? 0f : (Wave(animationTime * bobRate) - 0.5f) * bobDistance * scale;

            var engine = CarAt(rect, nose - engineSize * 0.5f, engineSize, scale, bob);
            var first = CarAt(rect, nose - engineSize - gap - carriageSize * 0.5f, carriageSize, scale, bob);
            var last = CarAt(rect, nose - engineSize - 2f * gap - carriageSize * 1.5f, carriageSize, scale, bob);
            Line(mesh, engine.Point(-0.5f, 0.37f), first.Point(0.5f, 0.37f), wheel * 0.48f, palette.trim);
            Line(mesh, first.Point(-0.5f, 0.37f), last.Point(0.5f, 0.37f), wheel * 0.48f, palette.trim);
            DrawCarriage(mesh, last, palette.cream, wheel, spin);
            DrawCarriage(mesh, first, palette.teal, wheel, spin);
            DrawEngine(mesh, engine, wheel, spin);
            if (!reducedMotion && smokeLifetime > 0f)
                DrawSmoke(mesh, engine.Point(0.25f, 1f), scale);
        }

        private void DrawEngine(VertexHelper mesh, CarSpace car, float wheel, float spin)
        {
            Panel(mesh, car, -0.49f, 0.25f, 0.45f, 0.41f, palette.metal, 0.03f);
            Panel(mesh, car, -0.24f, 0.38f, 0.41f, 0.74f, palette.engine, 0.17f);
            Panel(mesh, car, 0.03f, 0.41f, 0.06f, 0.72f, palette.trim);
            Panel(mesh, car, 0.28f, 0.43f, 0.31f, 0.70f, palette.trim);
            Panel(mesh, car, -0.46f, 0.39f, -0.15f, 0.86f, palette.engine, 0.055f);
            Panel(mesh, car, -0.49f, 0.82f, -0.12f, 0.91f, palette.metal, 0.04f);
            Window(mesh, car, -0.39f, -0.23f, 0.59f, 0.79f);
            Panel(mesh, car, -0.07f, 0.68f, 0.04f, 0.83f, palette.metal, 0.06f);
            Panel(mesh, car, 0.213f, 0.69f, 0.287f, 0.97f, palette.metal, 0.02f);
            Panel(mesh, car, 0.19f, 0.94f, 0.31f, 1f, palette.metal, 0.025f);
            Disk(mesh, car.Point(0.42f, 0.62f), wheel * 0.56f, palette.metal);
            Disk(mesh, car.Point(0.443f, 0.62f), wheel * 0.34f, palette.light);
            for (var i = 0; i < 3; i++)
            {
                var x = 0.37f + i * 0.035f;
                Line(mesh, car.Point(x, 0.35f), car.Point(x + 0.05f, 0.17f), wheel * 0.32f, palette.metal);
            }
            Panel(mesh, car, 0.39f, 0.16f, 0.50f, 0.21f, palette.trim);
            for (var i = 0; i < 4; i++)
                Wheel(mesh, car, -0.35f + i * 0.226f, wheel, spin);
        }

        private void DrawCarriage(VertexHelper mesh, CarSpace car, Color paint, float wheel, float spin)
        {
            Panel(mesh, car, -0.49f, 0.24f, 0.49f, 0.39f, palette.metal, 0.03f);
            Panel(mesh, car, -0.46f, 0.36f, 0.46f, 0.75f, paint, 0.09f);
            Panel(mesh, car, -0.42f, 0.43f, 0.42f, 0.47f, palette.trim);
            Panel(mesh, car, -0.49f, 0.72f, 0.49f, 0.81f, palette.metal, 0.04f);
            for (var i = -1; i <= 1; i++)
            {
                var center = i * 0.26f;
                Window(mesh, car, center - 0.09f, center + 0.09f, 0.505f, 0.69f);
            }
            Wheel(mesh, car, -0.30f, wheel, spin);
            Wheel(mesh, car, 0.30f, wheel, spin);
        }

        private void Window(VertexHelper mesh, CarSpace car, float left, float right, float bottom, float top)
        {
            Panel(mesh, car, left, bottom, right, top, palette.shadow, 0.035f);
            Panel(mesh, car, left + 0.015f, bottom + 0.023f, right - 0.015f, top - 0.023f, palette.light, 0.02f);
            var center = (left + right) * 0.5f;
            Panel(mesh, car, center - 0.008f, bottom, center + 0.008f, top, palette.shadow);
        }

        private void Wheel(VertexHelper mesh, CarSpace car, float x, float radius, float spin)
        {
            var center = car.Point(x, 0f) + car.Up * radius;
            Disk(mesh, center, radius, palette.shadow);
            Disk(mesh, center, radius * 0.73f, palette.metal);
            var spoke = (car.Right * Mathf.Cos(spin) + car.Up * Mathf.Sin(spin)) * (radius * 0.65f);
            Line(mesh, center - spoke, center + spoke, radius * 0.19f, palette.trim);
            Disk(mesh, center, radius * 0.23f, palette.trim);
        }

        private void DrawSmoke(VertexHelper mesh, Vector2 chimney, float scale)
        {
            var drift = smokeDrift + speedFraction * smokeSpeedDrift;
            for (var i = SmokePuffCount - 1; i >= 0; i--)
            {
                var life = Mathf.Repeat((animationTime - shownAt) / smokeLifetime + i / (float)SmokePuffCount, 1f);
                var rise = smokeRise * life;
                var center = chimney + new Vector2(-drift * life, rise) * scale;
                var radius = Mathf.Lerp(smokeRadius.x, smokeRadius.y, life) * scale;
                var fade = Mathf.Clamp01(life * 6f) * (1f - life) * (1f - life);
                Disk(mesh, center, radius, WithAlpha(palette.smoke, fade * 0.34f));
                Disk(mesh, center + new Vector2(radius * 0.21f, -radius * 0.19f), radius * 0.69f,
                    WithAlpha(palette.smoke, fade * 0.49f));
            }
        }

        private readonly struct CarSpace
        {
            private readonly Vector2 origin;
            public readonly Vector2 Right;
            public readonly Vector2 Up;
            public readonly float Width;
            public readonly float Height;

            public CarSpace(Vector2 origin, Vector2 right, float width, float height)
            {
                this.origin = origin;
                Right = right;
                Up = new Vector2(-right.y, right.x);
                Width = width;
                Height = height;
            }

            public Vector2 Point(float x, float y) => origin + Right * (x * Width) + Up * (y * Height);
        }

        private static void Panel(VertexHelper mesh, CarSpace car, float left, float bottom, float right, float top,
            Color color, float corner = 0f)
        {
            if (corner <= 0f)
            {
                CarQuad(mesh, car, left, bottom, right, top, color);
                return;
            }

            var halfWidth = (right - left) * car.Width * 0.5f;
            var halfHeight = (top - bottom) * car.Height * 0.5f;
            var radius = Mathf.Min(corner * car.Height, Mathf.Min(halfWidth, halfHeight));
            var dx = radius / car.Width;
            var dy = radius / car.Height;
            CarQuad(mesh, car, left + dx, bottom, right - dx, top, color);
            CarQuad(mesh, car, left, bottom + dy, right, top - dy, color);
            Disk(mesh, car.Point(left + dx, bottom + dy), radius, color);
            Disk(mesh, car.Point(left + dx, top - dy), radius, color);
            Disk(mesh, car.Point(right - dx, bottom + dy), radius, color);
            Disk(mesh, car.Point(right - dx, top - dy), radius, color);
        }

        private static void CarQuad(VertexHelper mesh, CarSpace car, float left, float bottom, float right, float top, Color color) =>
            Fill(mesh, car.Point(left, bottom), car.Point(left, top), car.Point(right, top), car.Point(right, bottom), color, color);

        private static void Band(VertexHelper mesh, Rect rect, float bottom, float top, Color low, Color high) =>
            Fill(mesh, new Vector2(rect.xMin, bottom), new Vector2(rect.xMin, top),
                new Vector2(rect.xMax, top), new Vector2(rect.xMax, bottom), low, high);

        private static void Fill(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color low, Color high)
        {
            var start = mesh.currentVertCount;
            mesh.AddVert(a, low, Vector2.zero);
            mesh.AddVert(b, high, Vector2.zero);
            mesh.AddVert(c, high, Vector2.zero);
            mesh.AddVert(d, low, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            var direction = (to - from).normalized;
            var side = new Vector2(-direction.y, direction.x) * (width * 0.5f);
            Fill(mesh, from - side, from + side, to + side, to - side, color, color);
        }

        private static void Disk(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            if (radius <= 0f || color.a <= 0f)
                return;

            var start = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (var i = 0; i < CircleSegments; i++)
            {
                mesh.AddVert(center + CirclePoints[i] * radius, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % CircleSegments);
            }
        }

        private static Vector2[] CreateCirclePoints()
        {
            var points = new Vector2[CircleSegments];
            for (var i = 0; i < points.Length; i++)
            {
                var angle = -2f * Mathf.PI * i / points.Length;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return points;
        }

        private static float Wave(float phase) => 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * phase);

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }
    }
}

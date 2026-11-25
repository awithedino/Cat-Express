using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    public sealed class LoadingJourneyGraphic : MaskableGraphic
    {
        [Serializable]
        private struct Palette
        {
            public Color sky, horizon, ground, soil, ridge, rail, train, carriage, tree, house, cactus, title;

            public Palette(Color32 sky, Color32 horizon, Color32 ground, Color32 soil, Color32 ridge, Color32 rail,
                Color32 train, Color32 carriage, Color32 tree, Color32 house, Color32 cactus, Color32 title)
            {
                this.sky = sky;
                this.horizon = horizon;
                this.ground = ground;
                this.soil = soil;
                this.ridge = ridge;
                this.rail = rail;
                this.train = train;
                this.carriage = carriage;
                this.tree = tree;
                this.house = house;
                this.cactus = cactus;
                this.title = title;
            }
        }

        private enum Glyph { Engine, Carriage, Pine, House, Cactus, Moon, Cloud, Star }

        [SerializeField, Tooltip("Eight silhouettes in a four-column, two-row atlas.")] private Texture2D artwork;
        [SerializeField, Tooltip("Safe-area loading label. Its tint follows the sky and its dots animate.")] private TMP_Text wordmark;
        [SerializeField, Min(.05f), Tooltip("Seconds between loading dots appearing.")]
        private float dotInterval = .4f;
        [SerializeField, Min(.1f), Tooltip("Seconds for the sun and moon to exchange places.")]
        private float skyDuration = 1.35f;
        [SerializeField, Min(.1f), Tooltip("Seconds for one full left-to-right train pass, off-screen to off-screen. A transition always waits for the current pass to finish.")]
        private float trainDuration = 2.65f;
        [SerializeField, Min(.1f), Tooltip("Seconds for the landscape objects to make one pass.")]
        private float sceneryDuration = 5.8f;
        [SerializeField, Range(.25f, .55f), Tooltip("Vertical position of the hemisphere's base, relative to the screen.")]
        private float horizonHeight = .385f;
        [SerializeField, Range(.25f, .49f), Tooltip("Radius as a fraction of the available portrait width.")]
        private float radiusScale = .3808f;
        [SerializeField, Range(0f, .3f), Tooltip("How far the underside bows below the base line, as a fraction of the radius. 0 is flat.")]
        private float baseBulge = .07f;

        [SerializeField, Tooltip("Night sky, earth and silhouette colors.")]
        private Palette night = new Palette(
            new Color32(23, 28, 52, 255), new Color32(90, 92, 123, 255),
            new Color32(46, 55, 81, 255), new Color32(30, 37, 62, 255), new Color32(71, 81, 110, 255),
            new Color32(116, 119, 149, 255), new Color32(23, 29, 48, 255), new Color32(30, 36, 56, 255),
            new Color32(44, 53, 77, 255), new Color32(50, 59, 85, 255), new Color32(47, 61, 81, 255),
            new Color32(228, 225, 232, 255));
        [SerializeField, Tooltip("Daylight sky, earth and silhouette colors.")]
        private Palette day = new Palette(
            new Color32(129, 179, 187, 255), new Color32(255, 225, 177, 255),
            new Color32(133, 167, 127, 255), new Color32(82, 122, 109, 255), new Color32(190, 201, 148, 255),
            new Color32(245, 201, 141, 255), new Color32(170, 83, 62, 255), new Color32(195, 116, 82, 255),
            new Color32(85, 131, 113, 255), new Color32(181, 121, 92, 255), new Color32(103, 145, 112, 255),
            new Color32(68, 63, 68, 255));

        // The atlas stores white silhouettes. This UV is an opaque sample for untextured geometry.
        private static readonly Vector2 SolidUv = new Vector2(44.5f / 1024f, 1f - 121.5f / 512f);
        private static readonly Vector3[] Stars =
        {
            new Vector3(.12f,.79f,.010f), new Vector3(.23f,.71f,.006f), new Vector3(.37f,.85f,.009f),
            new Vector3(.56f,.75f,.006f), new Vector3(.74f,.83f,.012f), new Vector3(.87f,.69f,.008f),
            new Vector3(.84f,.91f,.006f), new Vector3(.46f,.92f,.006f), new Vector3(.11f,.63f,.007f),
            new Vector3(.63f,.90f,.006f), new Vector3(.31f,.64f,.006f), new Vector3(.91f,.77f,.006f)
        };
        private static readonly Glyph[] Scenery =
        {
            Glyph.Pine, Glyph.House, Glyph.Pine, Glyph.Cactus,
            Glyph.House, Glyph.Pine, Glyph.Cactus, Glyph.Pine
        };

        private static readonly string[] LoadingText =
        {
            "Loading<alpha=#00>...",
            "Loading.<alpha=#00>..",
            "Loading..<alpha=#00>.",
            "Loading..."
        };

        private float time;
        private float daylight = .65f;
        private bool trainParked;
        private float parkAt = -1f;
        private float finishStart;
        private float finishDuration;
        private float finishTime;
        private float targetDaylight;
        private bool running;
        private bool reducedMotion;
        private bool finishing;

        public override Texture mainTexture => artwork != null ? artwork : base.mainTexture;

        /// <summary>True while a train pass is under way and a transition should wait for it.</summary>
        internal bool IsMidPass => running && !reducedMotion && !trainParked && isActiveAndEnabled;

        internal void Begin(bool nightToDay, bool reduced)
        {
            time = 0f;
            trainParked = false;
            parkAt = -1f;
            reducedMotion = reduced;
            targetDaylight = nightToDay ? 1f : 0f;
            daylight = reduced ? targetDaylight : 1f - targetDaylight;
            finishing = false;
            running = !reduced;
            RefreshVisual();
        }

        /// <summary>Lets the train in view finish its pass, then holds it off-screen.</summary>
        internal void ParkAfterPass()
        {
            if (!running || reducedMotion) return;
            parkAt = trainDuration * Mathf.Max(1f, Mathf.Ceil(time / trainDuration));
        }

        internal void Finish(float seconds)
        {
            if (!running) return;
            finishStart = daylight;
            finishTime = 0f;
            finishDuration = seconds;
            finishing = true;
        }

        internal void Stop()
        {
            running = false;
            finishing = false;
        }

        private void Update()
        {
            if (!running) return;
            var step = Time.unscaledDeltaTime;
            time += step;
            if (parkAt >= 0f && time >= parkAt) trainParked = true;

            if (finishing)
            {
                finishTime += step;
                var blend = finishDuration > 0f ? Mathf.Clamp01(finishTime / finishDuration) : 1f;
                daylight = Mathf.SmoothStep(finishStart, targetDaylight, blend);
            }
            else
            {
                daylight = Mathf.SmoothStep(1f - targetDaylight, targetDaylight, Mathf.Clamp01(time / skyDuration));
            }

            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (wordmark != null)
            {
                var tint = Color.Lerp(night.title, day.title, daylight);
                if (wordmark.color != tint) wordmark.color = tint;
                var dots = reducedMotion ? LoadingText.Length - 1 : (int)(time / dotInterval) % LoadingText.Length;
                var label = LoadingText[dots];
                if (wordmark.text != label) wordmark.text = label;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (artwork == null) return;

            var rect = GetPixelAdjustedRect();
            var width = Mathf.Min(rect.width, rect.height * .64f);
            var radius = width * radiusScale;
            if (radius <= 0f) return;

            var center = new Vector2(rect.center.x, rect.yMin + rect.height * horizonHeight);
            var sky = Color.Lerp(night.sky, day.sky, daylight);
            var horizon = Color.Lerp(night.horizon, day.horizon, daylight);
            var ground = Color.Lerp(night.ground, day.ground, daylight);
            var soil = Color.Lerp(night.soil, day.soil, daylight);
            var ridge = Color.Lerp(night.ridge, day.ridge, daylight);
            var rail = Color.Lerp(night.rail, day.rail, daylight);

            Gradient(mesh, rect, sky, horizon);
            DrawSky(mesh, rect, center, width, radius);
            DrawScenery(mesh, center, radius);
            DrawGround(mesh, center, radius, baseBulge, ground, soil, ridge);
            DrawTracks(mesh, center, radius, rail);
            DrawTrain(mesh, center, radius, rail);
        }

        private void DrawSky(VertexHelper mesh, Rect rect, Vector2 center, float width, float radius)
        {
            var starlight = WithAlpha(new Color32(237, 231, 215, 255), (1f - daylight) * .83f);
            foreach (var star in Stars)
            {
                var point = new Vector2(center.x + (star.x - .5f) * width, rect.yMin + star.y * rect.height);
                Stamp(mesh, Glyph.Star, point, width * star.z, 0f, starlight);
            }

            var dawn = targetDaylight > .5f;
            var sun = center + Polar(Mathf.Lerp(dawn ? 171f : 8f, 85f, daylight), radius * 1.49f);
            var moon = center + Polar(Mathf.Lerp(104f, dawn ? 11f : 172f, daylight), radius * 1.58f);
            var sunLight = new Color32(255, 221, 147, 255);
            var moonLight = new Color32(255, 240, 206, 255);
            Disk(mesh, sun, radius * .255f, sunLight, .24f * daylight);
            Disk(mesh, sun, radius * .144f, sunLight, daylight);
            Disk(mesh, moon, radius * .230f, moonLight, .14f * (1f - daylight));
            Stamp(mesh, Glyph.Moon, moon, radius * .41f, -12f, WithAlpha(moonLight, 1f - daylight));

            var cloud = WithAlpha(new Color32(255, 247, 220, 255), Mathf.Lerp(.12f, .58f, daylight));
            Stamp(mesh, Glyph.Cloud, center + new Vector2(-.79f, 1.38f) * radius, radius * .46f, 0f, cloud);
            Stamp(mesh, Glyph.Cloud, center + new Vector2(.86f, 1.19f) * radius, radius * .58f, 0f, cloud);
        }

        private void DrawScenery(VertexHelper mesh, Vector2 center, float radius)
        {
            var sceneryPhase = reducedMotion ? 0f : time / sceneryDuration;
            for (var i = 0; i < Scenery.Length; i++)
            {
                var phase = Mathf.Repeat(i / (float)Scenery.Length + sceneryPhase, 1f);
                var angle = Mathf.Lerp(5f, 175f, phase);
                var fade = EdgeFade(phase, .10f);
                var glyph = Scenery[i];
                Color shade;
                switch (glyph)
                {
                    case Glyph.House: shade = Color.Lerp(night.house, day.house, daylight); break;
                    case Glyph.Cactus: shade = Color.Lerp(night.cactus, day.cactus, daylight); break;
                    default: shade = Color.Lerp(night.tree, day.tree, daylight); break;
                }
                var size = radius * (i % 3 == 0 ? .30f : .255f);
                var point = center + Polar(angle, radius + size * .27f);
                Stamp(mesh, glyph, point, size, angle - 90f, WithAlpha(shade, fade));
            }
        }

        private static void DrawGround(VertexHelper mesh, Vector2 center, float radius, float bulge,
            Color ground, Color soil, Color ridge)
        {
            const int segments = 64;
            for (var i = 0; i < segments; i++)
            {
                var a = Mathf.Lerp(180f, 0f, i / (float)segments) * Mathf.Deg2Rad;
                var b = Mathf.Lerp(180f, 0f, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                var ax = Mathf.Cos(a) * radius;
                var bx = Mathf.Cos(b) * radius;
                var ay = Mathf.Sin(a) * radius;
                var by = Mathf.Sin(b) * radius;
                var upperA = center + new Vector2(ax, ay);
                var upperB = center + new Vector2(bx, by);
                var baseA = center + new Vector2(ax, -ay * bulge);
                var baseB = center + new Vector2(bx, -by * bulge);
                var seamA = center + new Vector2(ax, ay * (.36f + .10f * Mathf.Sin(a * 2f)));
                var seamB = center + new Vector2(bx, by * (.36f + .10f * Mathf.Sin(b * 2f)));
                Fill(mesh, baseA, seamA, seamB, baseB, soil, ground);
                Fill(mesh, seamA, upperA, upperB, seamB, ground, ridge);
            }
        }

        private static void DrawTracks(VertexHelper mesh, Vector2 center, float radius, Color rail)
        {
            const int ties = 33;
            for (var i = 0; i < ties; i++)
            {
                var angle = Mathf.Lerp(17f, 163f, i / (float)(ties - 1));
                Line(mesh, center + Polar(angle, radius * .956f), center + Polar(angle, radius * 1.01f),
                    radius * .008f, WithAlpha(rail, .73f));
                if (i == 0) continue;
                var last = Mathf.Lerp(17f, 163f, (i - 1) / (float)(ties - 1));
                Line(mesh, center + Polar(last, radius * .968f), center + Polar(angle, radius * .968f), radius * .008f, rail);
                Line(mesh, center + Polar(last, radius * .994f), center + Polar(angle, radius * .994f), radius * .009f, rail);
            }
        }

        private void DrawTrain(VertexHelper mesh, Vector2 center, float radius, Color steam)
        {
            const float left = 181f;
            const float right = 0f;
            const float carriageSpacing = 17f;
            const int carriageCount = 2;
            var phase = reducedMotion ? .47f : trainParked ? 1f : Mathf.Repeat(time / trainDuration, 1f);
            var engineAngle = Mathf.Lerp(left, right - carriageSpacing * carriageCount, phase);
            var engineTint = Color.Lerp(night.train, day.train, daylight);
            var carriageTint = Color.Lerp(night.carriage, day.carriage, daylight);
            var size = radius * .365f;

            for (var i = carriageCount; i >= 0; i--)
            {
                var angle = engineAngle + i * carriageSpacing;
                var visibility = EdgeFade(Mathf.InverseLerp(left, right, angle), .11f);
                var point = center + Polar(angle, radius * 1.108f);
                var glyph = i == 0 ? Glyph.Engine : Glyph.Carriage;
                var tint = i == 0 ? engineTint : carriageTint;
                Stamp(mesh, glyph, point, size, angle - 90f, WithAlpha(tint, visibility));
                if (i == 0 && !reducedMotion && visibility > 0f)
                    DrawSteam(mesh, point, angle, size, steam, visibility);
            }
        }

        private void DrawSteam(VertexHelper mesh, Vector2 engine, float angle, float size, Color steam, float visibility)
        {
            var up = Polar(angle, 1f);
            var forward = new Vector2(up.y, -up.x);
            for (var i = 0; i < 4; i++)
            {
                var life = Mathf.Repeat(time * 1.95f + i * .25f, 1f);
                var point = engine + forward * (size * (.245f - .65f * life))
                    + up * (size * (.19f + .64f * life));
                Disk(mesh, point, size * (.030f + .070f * life), steam, .7f * (1f - life) * visibility);
            }
        }

        private static float EdgeFade(float phase, float width) =>
            Mathf.Clamp01(Mathf.Min(phase, 1f - phase) / width);

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private static Vector2 Polar(float angle, float radius)
        {
            var radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        private static void Gradient(VertexHelper mesh, Rect rect, Color sky, Color horizon)
        {
            var lowLeft = new Vector2(rect.xMin, rect.yMin);
            var lowRight = new Vector2(rect.xMax, rect.yMin);
            var midLeft = lowLeft + Vector2.up * rect.height * .58f;
            var midRight = lowRight + Vector2.up * rect.height * .58f;
            var middle = Color.Lerp(horizon, sky, .25f);
            Fill(mesh, lowLeft, midLeft, midRight, lowRight, horizon, middle);
            Fill(mesh, midLeft, new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax),
                midRight, middle, sky);
        }

        private static void Fill(VertexHelper mesh, Vector2 bottomLeft, Vector2 topLeft,
            Vector2 topRight, Vector2 bottomRight, Color bottom, Color top)
        {
            var start = mesh.currentVertCount;
            mesh.AddVert(bottomLeft, bottom, SolidUv);
            mesh.AddVert(topLeft, top, SolidUv);
            mesh.AddVert(topRight, top, SolidUv);
            mesh.AddVert(bottomRight, bottom, SolidUv);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            var direction = b - a;
            var normal = new Vector2(-direction.y, direction.x).normalized * (width * .5f);
            Fill(mesh, a - normal, a + normal, b + normal, b - normal, color, color);
        }

        private static void Disk(VertexHelper mesh, Vector2 center, float radius, Color color, float opacity)
        {
            if (opacity <= 0f) return;
            const int segments = 28;
            var start = mesh.currentVertCount;
            mesh.AddVert(center, WithAlpha(color, opacity), SolidUv);
            for (var i = 0; i < segments; i++)
                mesh.AddVert(center + Polar(i * -360f / segments, radius), WithAlpha(color, opacity), SolidUv);
            for (var i = 0; i < segments; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        private static void Stamp(VertexHelper mesh, Glyph glyph, Vector2 center, float size, float angle, Color tint)
        {
            if (tint.a <= 0f) return;
            var column = (int)glyph % 4;
            var row = (int)glyph / 4;
            var uvX = column / 4f;
            var uvY = 1f - row / 2f;
            var up = Polar(angle + 90f, size * .5f);
            var side = new Vector2(up.y, -up.x);
            var start = mesh.currentVertCount;
            mesh.AddVert(center - side - up, tint, new Vector2(uvX, uvY - .5f));
            mesh.AddVert(center - side + up, tint, new Vector2(uvX, uvY));
            mesh.AddVert(center + side + up, tint, new Vector2(uvX + .25f, uvY));
            mesh.AddVert(center + side - up, tint, new Vector2(uvX + .25f, uvY - .5f));
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}


using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Pure easing curves for station cushions, cat landing bounce, breathing, and natural station transitions.</summary>
    public static class StationTransitionMath
    {
        public readonly struct LandBouncePose
        {
            public readonly Vector3 CatScale;
            public readonly float CatLiftY;
            public readonly Vector3 CushionScale;

            public LandBouncePose(Vector3 catScale, float catLiftY, Vector3 cushionScale)
            {
                CatScale = catScale;
                CatLiftY = catLiftY;
                CushionScale = cushionScale;
            }
        }

        public readonly struct DonePlatformPose
        {
            public readonly Vector3 ScaleMul;
            public readonly float OffsetY;
            public readonly float GlowBoost;

            public DonePlatformPose(Vector3 scaleMul, float offsetY, float glowBoost)
            {
                ScaleMul = scaleMul;
                OffsetY = offsetY;
                GlowBoost = glowBoost;
            }
        }

        public readonly struct DoneSeatPose
        {
            public readonly float CatScale;
            public readonly float CatHopY;
            public readonly float CushionScale;

            public DoneSeatPose(float catScale, float catHopY, float cushionScale)
            {
                CatScale = catScale;
                CatHopY = catHopY;
                CushionScale = cushionScale;
            }
        }

        public readonly struct OpenPopInPose
        {
            public readonly Vector3 PlatformScaleMul;
            public readonly float PlatformOffsetY;
            public readonly float CushionScale;
            public readonly float ColorBlend;

            public OpenPopInPose(Vector3 platformScaleMul, float platformOffsetY, float cushionScale, float colorBlend)
            {
                PlatformScaleMul = platformScaleMul;
                PlatformOffsetY = platformOffsetY;
                CushionScale = cushionScale;
                ColorBlend = colorBlend;
            }
        }

        public readonly struct ClosedSettlePose
        {
            public readonly float ColorBlend;
            public readonly Vector3 PlatformScaleMul;
            public readonly float PlatformOffsetY;

            public ClosedSettlePose(float colorBlend, Vector3 platformScaleMul, float platformOffsetY)
            {
                ColorBlend = colorBlend;
                PlatformScaleMul = platformScaleMul;
                PlatformOffsetY = platformOffsetY;
            }
        }

        public static LandBouncePose EvaluateCatLandBounce(float elapsed, float duration, bool reducedMotion)
        {
            if (reducedMotion || duration <= 0f || elapsed >= duration)
                return new LandBouncePose(Vector3.one, 0f, Vector3.one);

            var u = Mathf.Clamp01(elapsed / duration);
            var spring = Mathf.Exp(-5.5f * u) * Mathf.Cos(u * Mathf.PI * 2.5f);
            var catXz = 1f + 0.20f * spring;
            var catY = Mathf.Max(0.2f, 1f - 0.26f * spring);
            var liftY = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 3f))) * 0.05f;

            var cushionXz = 1f + 0.07f * spring;
            var cushionY = Mathf.Max(0.3f, 1f - 0.20f * spring);

            return new LandBouncePose(
                new Vector3(catXz, catY, catXz),
                liftY,
                new Vector3(cushionXz, cushionY, cushionXz));
        }

        public static Vector3 EvaluateSleepBreath(float time, float seatIndex, bool reducedMotion)
        {
            if (reducedMotion)
                return Vector3.one;

            var wave = Mathf.Sin(time * 2.3f + seatIndex * 1.35f);
            return new Vector3(1f - 0.016f * wave, 1f + 0.036f * wave, 1f - 0.016f * wave);
        }

        public static DonePlatformPose EvaluateDonePlatform(float doneProgress, bool reducedMotion)
        {
            var p = Mathf.Clamp01(doneProgress);
            if (reducedMotion)
            {
                var settleU = p > 0.6f ? Mathf.SmoothStep(0f, 1f, (p - 0.6f) / 0.4f) : 0f;
                var rmScale = Vector3.Lerp(Vector3.one, new Vector3(0.95f, 0.88f, 0.95f), settleU);
                var rmGlow = Mathf.Sin(Mathf.Clamp01(p / 0.4f) * Mathf.PI) * 0.12f;
                return new DonePlatformPose(rmScale, 0f, rmGlow);
            }

            if (p <= 0.36f)
            {
                var u = p / 0.36f;
                var pulse = Mathf.Sin(u * Mathf.PI);
                return new DonePlatformPose(
                    new Vector3(1f + 0.055f * pulse, 1f + 0.08f * pulse, 1f + 0.055f * pulse),
                    0.025f * pulse,
                    0.22f * pulse);
            }

            if (p >= 0.72f)
            {
                var u = Mathf.SmoothStep(0f, 1f, (p - 0.72f) / 0.28f);
                return new DonePlatformPose(
                    Vector3.Lerp(Vector3.one, new Vector3(0.95f, 0.88f, 0.95f), u),
                    -0.035f * u,
                    0f);
            }

            return new DonePlatformPose(Vector3.one, 0f, 0f);
        }

        public static DoneSeatPose EvaluateDoneSeat(float doneProgress, int seatIndex, int seatCount, bool reducedMotion)
        {
            var p = Mathf.Clamp01(doneProgress);
            var count = Mathf.Max(1, seatCount);
            var clampedIndex = Mathf.Clamp(seatIndex, 0, count - 1);
            var staggerSpan = count > 1 ? 0.18f : 0f;
            var seatStart = 0.34f + (count > 1 ? staggerSpan * clampedIndex / (count - 1) : 0f);

            const float catDuration = 0.32f;
            var cu = Mathf.Clamp01((p - seatStart) / catDuration);

            var cushionStart = seatStart + 0.05f;
            const float cushionDuration = 0.28f;
            var bu = Mathf.Clamp01((p - cushionStart) / cushionDuration);

            if (reducedMotion)
            {
                return new DoneSeatPose(
                    1f - Mathf.SmoothStep(0f, 1f, cu),
                    0f,
                    1f - Mathf.SmoothStep(0f, 1f, bu));
            }

            float catScale;
            if (cu <= 0.28f)
            {
                var swellT = cu / 0.28f;
                catScale = Mathf.Lerp(1.0f, 1.12f, Mathf.SmoothStep(0f, 1f, swellT));
            }
            else
            {
                var shrinkT = (cu - 0.28f) / 0.72f;
                catScale = 1.12f * (1f - shrinkT * shrinkT);
            }

            if (cu >= 1f)
                catScale = 0f;

            var catHopY = Mathf.Sin(cu * Mathf.PI) * 0.26f;
            var cushionScale = 1f - (bu * bu * (3f - 2f * bu));
            if (bu >= 1f)
                cushionScale = 0f;

            return new DoneSeatPose(Mathf.Max(0f, catScale), catHopY, Mathf.Max(0f, cushionScale));
        }

        public static OpenPopInPose EvaluateOpenPopIn(float elapsed, float duration, int seatIndex, int seatCount, bool reducedMotion)
        {
            var t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            var colorBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f));

            var startScale = new Vector3(0.95f, 0.88f, 0.95f);
            Vector3 platformScaleMul;
            float platformOffsetY;
            if (reducedMotion)
            {
                var s = Mathf.SmoothStep(0f, 1f, t);
                platformScaleMul = Vector3.Lerp(startScale, Vector3.one, s);
                platformOffsetY = Mathf.Lerp(-0.035f, 0f, s);
            }
            else
            {
                var back = EaseOutBack(t, 1.25f);
                platformScaleMul = new Vector3(
                    Mathf.LerpUnclamped(startScale.x, 1f, back),
                    Mathf.LerpUnclamped(startScale.y, 1f, back),
                    Mathf.LerpUnclamped(startScale.z, 1f, back));
                platformOffsetY = Mathf.LerpUnclamped(-0.035f, 0f, back);
            }

            var count = Mathf.Max(1, seatCount);
            var clampedIndex = Mathf.Clamp(seatIndex, 0, count - 1);
            var seatDelay = count > 1 ? 0.28f * clampedIndex / (count - 1) : 0f;
            var su = Mathf.Clamp01((t - seatDelay) / Mathf.Max(0.01f, 1f - seatDelay));
            var cushionScale = t >= 1f
                ? 1f
                : Mathf.Max(0f, reducedMotion ? Mathf.SmoothStep(0f, 1f, su) : EaseOutBack(su, 1.55f));

            return new OpenPopInPose(platformScaleMul, platformOffsetY, cushionScale, colorBlend);
        }

        public static ClosedSettlePose EvaluateClosedSettle(float elapsed, float duration)
        {
            var t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            var blend = Mathf.SmoothStep(0f, 1f, t);
            return new ClosedSettlePose(
                blend,
                Vector3.Lerp(new Vector3(0.95f, 0.88f, 0.95f), Vector3.one, blend),
                Mathf.Lerp(-0.035f, 0f, blend));
        }

        private static float EaseOutBack(float t, float overshoot)
        {
            var x = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
        }
    }
}

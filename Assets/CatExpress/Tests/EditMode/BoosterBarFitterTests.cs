using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class BoosterBarFitterTests
    {
        private const float BottomViewport = 0.085f;
        private const float ReferenceBandHeight = 140f;
        private const float BarWidth = 620f;
        private const float MinScale = 0.95f;
        private const float MaxScale = 1.38f;

        [TestCase(1080f, 1920f, 97.92f, 1.165714f, TestName = "Gdd11_2_BoosterBar_9x16")]
        [TestCase(1080f, 2106f, 107.406f, 1.278643f, TestName = "Gdd11_2_BoosterBar_9x19_5_SafeInsets")]
        [TestCase(1080f, 2320f, 115.92f, 1.38f, TestName = "Gdd11_2_BoosterBar_9x20_Android")]
        [TestCase(1080f, 2440f, 115.92f, 1.38f, TestName = "Gdd11_2_BoosterBar_9x21_ClampedMax")]
        [TestCase(1080f, 1500f, 79.8f, 0.95f, TestName = "Gdd11_2_BoosterBar_Short_ClampedMin")]
        [TestCase(600f, 2320f, 98.6f, 0.967742f, TestName = "Gdd11_2_BoosterBar_Narrow_WidthLimited")]
        public void FitBoosterBarComputesExpectedCenterAndScale(float safeWidth, float safeHeight,
            float expectedCenterY, float expectedScale)
        {
            var fit = BoardProjection.FitBoosterBar(safeHeight, safeWidth, BottomViewport,
                ReferenceBandHeight, BarWidth, MinScale, MaxScale);

            Assert.That(fit.CenterY, Is.EqualTo(expectedCenterY).Within(0.001f));
            Assert.That(fit.Scale, Is.EqualTo(expectedScale).Within(0.001f));
        }

        [Test]
        public void EnablingAppliesFitAndReenablingReappliesWithoutThrowing()
        {
            var config = AssetDatabase.LoadAssetAtPath<CameraLayoutConfig>("Assets/CatExpress/Data/Config/CameraLayout.asset");
            Assert.That(config, Is.Not.Null);
            Assert.That(config.IsValid, Is.True);

            var parentGo = new GameObject("BoosterFitterTestSafeArea", typeof(RectTransform));
            try
            {
                var parentRect = (RectTransform)parentGo.transform;
                parentRect.sizeDelta = new Vector2(1080f, 2320f);

                var barGo = new GameObject("Boosters", typeof(RectTransform));
                var barRect = (RectTransform)barGo.transform;
                barRect.SetParent(parentRect, false);
                barRect.anchoredPosition = new Vector2(0f, 88f);
                barRect.localScale = Vector3.one;

                var fitter = barGo.AddComponent<BoosterBarFitter>();
                var serialized = new SerializedObject(fitter);
                serialized.FindProperty("cameraLayout").objectReferenceValue = config;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                fitter.Refresh();

                var expected = BoardProjection.FitBoosterBar(2320f, 1080f, config.BottomViewport,
                    ReferenceBandHeight, BarWidth, MinScale, MaxScale);
                Assert.That(barRect.anchoredPosition.y, Is.EqualTo(expected.CenterY).Within(0.01f));
                Assert.That(barRect.localScale.x, Is.EqualTo(expected.Scale).Within(0.001f));
                Assert.That(barRect.localScale.y, Is.EqualTo(expected.Scale).Within(0.001f));

                Assert.DoesNotThrow(() => fitter.enabled = false);
                barRect.anchoredPosition = new Vector2(0f, 10f);
                barRect.localScale = Vector3.one * 0.5f;
                Assert.DoesNotThrow(() => fitter.enabled = true);

                Assert.That(barRect.anchoredPosition.y, Is.EqualTo(expected.CenterY).Within(0.01f));
                Assert.That(barRect.localScale.x, Is.EqualTo(expected.Scale).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(parentGo);
            }
        }

        [Test]
        public void GameHudPrefabHasBoosterBarFitterWithCameraLayoutAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatExpress/Prefabs/UI/GameHud.prefab");
            Assert.That(prefab, Is.Not.Null);

            var boosters = prefab.transform.Find("Canvas_Hud/SafeArea/Boosters");
            Assert.That(boosters, Is.Not.Null);

            var fitter = boosters.GetComponent<BoosterBarFitter>();
            Assert.That(fitter, Is.Not.Null);

            var expectedConfig = AssetDatabase.LoadAssetAtPath<CameraLayoutConfig>("Assets/CatExpress/Data/Config/CameraLayout.asset");
            var serialized = new SerializedObject(fitter);
            Assert.That(serialized.FindProperty("cameraLayout").objectReferenceValue, Is.EqualTo(expectedConfig));
            Assert.That(serialized.FindProperty("referenceBandHeight").floatValue, Is.EqualTo(ReferenceBandHeight));
            Assert.That(serialized.FindProperty("barWidth").floatValue, Is.EqualTo(BarWidth));
            Assert.That(serialized.FindProperty("minScale").floatValue, Is.EqualTo(MinScale));
            Assert.That(serialized.FindProperty("maxScale").floatValue, Is.EqualTo(MaxScale));
        }
    }
}

using System.Collections;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class BootScreenPlayModeTests
    {
        private const float ArrivalTimeout = 5f;
        private GameObject canvasRoot;
        private BootScreenGraphic graphic;

        [SetUp]
        public void SetUp()
        {
            canvasRoot = new GameObject("Boot Test Canvas", typeof(RectTransform), typeof(Canvas));
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var artwork = new GameObject("Boot Test Art", typeof(RectTransform), typeof(BootScreenGraphic));
            artwork.transform.SetParent(canvasRoot.transform, false);
            var rect = (RectTransform)artwork.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            graphic = artwork.GetComponent<BootScreenGraphic>();
            Canvas.ForceUpdateCanvases();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvasRoot != null) Object.Destroy(canvasRoot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TrainAdvancesMonotonicallyAndArrivesOnUnscaledFrames()
        {
            Assert.That(graphic.DisplayedProgress, Is.Zero);
            Assert.That(graphic.HasArrived, Is.False);
            graphic.SetProgress(1f);

            yield return WaitForProgress(1f);

            Assert.That(graphic.DisplayedProgress, Is.EqualTo(1f));
            Assert.That(graphic.HasArrived, Is.True);
        }

        [UnityTest]
        public IEnumerator FallingTargetDoesNotSendTheTrainBackward()
        {
            graphic.SetProgress(0.5f);
            yield return WaitForProgress(0.5f);
            graphic.SetProgress(0.1f);

            for (var frame = 0; frame < 3; frame++)
            {
                yield return null;
                Assert.That(graphic.DisplayedProgress, Is.EqualTo(0.5f));
                Assert.That(graphic.HasArrived, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator ReducedMotionStillShowsThePreloadProgress()
        {
            graphic.SetReducedMotion(true);
            graphic.SetProgress(0.4f);
            yield return WaitForProgress(0.4f);
            Assert.That(graphic.DisplayedProgress, Is.EqualTo(0.4f));
            Assert.That(graphic.HasArrived, Is.False);

            graphic.SetProgress(1f);
            yield return WaitForProgress(1f);
            Assert.That(graphic.HasArrived, Is.True);
        }

        [UnityTest]
        public IEnumerator GraphicGeneratesAFiniteCanvasMesh()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();

            var mesh = graphic.canvasRenderer.GetMesh();
            Assert.That(mesh, Is.Not.Null);
            var vertices = mesh.vertices;
            Assert.That(vertices, Is.Not.Empty);
            foreach (var point in vertices)
            {
                Assert.That(IsFinite(point.x) && IsFinite(point.y) && IsFinite(point.z), Is.True,
                    $"Non-finite vertex: {point}");
            }
        }

        private IEnumerator WaitForProgress(float target)
        {
            var previous = graphic.DisplayedProgress;
            var deadline = Time.realtimeSinceStartup + ArrivalTimeout;
            while (graphic.DisplayedProgress < target && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Assert.That(graphic.DisplayedProgress, Is.InRange(previous, target));
                previous = graphic.DisplayedProgress;
            }
            Assert.That(graphic.DisplayedProgress, Is.EqualTo(target));
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

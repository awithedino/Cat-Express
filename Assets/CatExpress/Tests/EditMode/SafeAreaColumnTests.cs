using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    public sealed class SafeAreaColumnTests
    {
        [Test]
        public void EnablingAppliesTheSafeColumnAndReenablingAppliesItAgain()
        {
            var parent = new GameObject("SafeAreaTestParent", typeof(RectTransform));
            try
            {
                var child = new GameObject("SafeAreaTestColumn", typeof(RectTransform));
                var rect = (RectTransform)child.transform;
                rect.SetParent(parent.transform, false);
                SetCustomRect(rect);

                var column = child.AddComponent<SafeAreaColumn>();
                AssertCurrentRect(rect);

                Assert.DoesNotThrow(() => column.enabled = false);
                SetCustomRect(rect);
                Assert.DoesNotThrow(() => column.enabled = true);
                AssertCurrentRect(rect);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        private static void SetCustomRect(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.25f, 0.25f);
            rect.anchorMax = new Vector2(0.75f, 0.75f);
            rect.offsetMin = new Vector2(11f, 17f);
            rect.offsetMax = new Vector2(-13f, -19f);
        }

        private static void AssertCurrentRect(RectTransform rect)
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0)
            {
                Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0.25f, 0.25f)));
                Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(0.75f, 0.75f)));
                Assert.That(rect.offsetMin, Is.EqualTo(new Vector2(11f, 17f)));
                Assert.That(rect.offsetMax, Is.EqualTo(new Vector2(-13f, -19f)));
                return;
            }

            var anchors = BoardProjection.SafeColumnAnchors(safe, size);
            Assert.That(rect.anchorMin, Is.EqualTo(anchors.min));
            Assert.That(rect.anchorMax, Is.EqualTo(anchors.max));
            Assert.That(rect.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.offsetMax, Is.EqualTo(Vector2.zero));
        }
    }
}

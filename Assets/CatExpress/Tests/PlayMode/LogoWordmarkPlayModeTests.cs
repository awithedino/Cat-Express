#if UNITY_EDITOR
using System.Collections;
using CatExpress.Game;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class LogoWordmarkPlayModeTests
    {
        private const string FontFolder = "Assets/CatExpress/Art/Menu/Fonts/";
        private const string OriginalText = "<size=140%>CAT</size>\nEXPRESS";
        private const float FlickInterval = 0.55f;
        private GameObject canvasRoot;
        private TextMeshProUGUI text;
        private LogoWordmark logo;
        private float originalWidth;

        [SetUp]
        public void SetUp()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "LilitaOne SDF.asset");
            var material = AssetDatabase.LoadAssetAtPath<Material>(FontFolder + "LilitaOne SDF Outlined.mat");
            Assert.That(font, Is.Not.Null);
            Assert.That(material, Is.Not.Null);

            canvasRoot = new GameObject("Logo Test Canvas", typeof(RectTransform), typeof(Canvas));
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var textObject = new GameObject("Logo", typeof(RectTransform));
            textObject.SetActive(false);
            textObject.transform.SetParent(canvasRoot.transform, false);
            text = textObject.AddComponent<TextMeshProUGUI>();
            text.rectTransform.sizeDelta = new Vector2(900f, 360f);
            text.font = font;
            text.fontSharedMaterial = material;
            text.fontSize = 128f;
            text.alignment = TextAlignmentOptions.Center;
            text.text = OriginalText;
            textObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            originalWidth = text.preferredWidth;

            var shapes = new GameObject("Drawn Letters", typeof(RectTransform));
            var rect = (RectTransform)shapes.transform;
            rect.SetParent(text.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            logo = shapes.AddComponent<LogoWordmark>();
            logo.SetReducedMotion(true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvasRoot != null)
                Object.Destroy(canvasRoot);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReplacesBothGlyphsWithFiniteGeometryAndKeepsTextWidth()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.That(logo.HasGlyphBoxes, Is.True);
            Assert.That(text.text, Is.EqualTo(OriginalText));
            Assert.That(originalWidth, Is.GreaterThan(0f));
            Assert.That(text.preferredWidth, Is.EqualTo(originalWidth).Within(0.001f));
            AssertGlyphAlpha('C', 0);
            AssertGlyphAlpha('X', 0);
            AssertGlyphAlpha('A', 255);

            var vertices = DrawnMesh().vertices;
            Assert.That(vertices, Is.Not.Empty);
            foreach (var point in vertices)
                Assert.That(IsFinite(point.x) && IsFinite(point.y) && IsFinite(point.z), Is.True,
                    $"Non-finite vertex: {point}");

            logo.enabled = false;
            yield return null;
            Canvas.ForceUpdateCanvases();
            AssertGlyphAlpha('C', 255);
            AssertGlyphAlpha('X', 255);
        }

        [UnityTest]
        public IEnumerator ChangingRichTextRefitsTheDrawnLetters()
        {
            yield return null;
            var before = DrawnMesh().bounds.max.y;

            text.text = "<size=100%>CAT</size>\nEXPRESS";
            yield return null;
            yield return null;

            Assert.That(logo.HasGlyphBoxes, Is.True);
            Assert.That(DrawnMesh().bounds.max.y, Is.LessThan(before - 1f));
            AssertGlyphAlpha('C', 0);
            AssertGlyphAlpha('X', 0);

            text.text = "CAT\nSTATION";
            yield return null;
            yield return null;

            Assert.That(logo.HasGlyphBoxes, Is.False);
            Assert.That(DrawnMesh().vertexCount, Is.Zero);
            AssertGlyphAlpha('C', 255);
        }

        [UnityTest]
        public IEnumerator ReducedMotionReturnsTheEarsToRestAndKeepsThemStill()
        {
            var tuning = new SerializedObject(logo);
            tuning.FindProperty("earFlickInterval").floatValue = FlickInterval;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            yield return null;
            var restingTop = DrawnMesh().bounds.max.y;

            logo.SetReducedMotion(false);
            var deadline = Time.realtimeSinceStartup + 2f;
            while (DrawnMesh().bounds.max.y >= restingTop - 0.1f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(DrawnMesh().bounds.max.y, Is.LessThan(restingTop - 0.1f));

            logo.SetReducedMotion(true);
            yield return null;
            deadline = Time.realtimeSinceStartup + FlickInterval * 2f;
            do
            {
                Assert.That(DrawnMesh().bounds.max.y, Is.EqualTo(restingTop).Within(0.01f));
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);
        }

        private Mesh DrawnMesh()
        {
            Canvas.ForceUpdateCanvases();
            var mesh = logo.canvasRenderer.GetMesh();
            Assert.That(mesh, Is.Not.Null);
            return mesh;
        }

        private void AssertGlyphAlpha(char letter, byte expected)
        {
            var info = text.textInfo;
            for (var index = 0; index < info.characterCount; index++)
            {
                var glyph = info.characterInfo[index];
                if (glyph.character != letter || !glyph.isVisible)
                    continue;

                var colors = info.meshInfo[glyph.materialReferenceIndex].mesh.colors32;
                for (var corner = 0; corner < 4; corner++)
                    Assert.That(colors[glyph.vertexIndex + corner].a, Is.EqualTo(expected), $"Glyph {letter}");
                return;
            }

            Assert.Fail($"No visible glyph found for {letter}");
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
#endif

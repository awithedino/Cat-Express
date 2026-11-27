using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Replaces two glyphs in a TMP wordmark with canvas geometry.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LogoWordmark : MaskableGraphic
    {
        [SerializeField, Tooltip("The wordmark text. Defaults to the TMP text on the parent.")]
        private TMP_Text wordmark;
        [SerializeField, Tooltip("Fill for the drawn letters.")]
        private Color32 fillColor = new Color32(255, 236, 208, 255);
        [SerializeField, Tooltip("Outline for the drawn letters.")]
        private Color32 outlineColor = new Color32(24, 26, 56, 255);
        [SerializeField, Min(0f), Tooltip("Outline thickness in wordmark canvas units.")]
        private float outlineWidth = 5f;
        [SerializeField, Range(0.12f, 0.4f), Tooltip("Letter stroke thickness as a fraction of cap height.")]
        private float strokeWeight = 0.26f;
        [SerializeField, Range(20f, 55f), Tooltip("Angle from horizontal to each end of the C's opening.")]
        private float openingHalfAngle = 35f;
        [SerializeField, Range(0.08f, 0.32f), Tooltip("Ear base width as a fraction of cap height.")]
        private float earSize = 0.22f;
        [SerializeField, Range(0.02f, 0.35f), Tooltip("How far the ears rise above the C, as a fraction of cap height.")]
        private float earRise = 0.15f;
        [SerializeField, Range(12f, 45f), Tooltip("Angle of each ear's anchor away from the top of the C.")]
        private float earAngle = 29f;
        [SerializeField, Range(25f, 65f), Tooltip("Angle of each rail away from horizontal.")]
        private float railTilt = 51f;
        [SerializeField, Range(0, 5), Tooltip("Number of sleepers across each rail.")]
        private int sleeperCount = 3;
        [SerializeField, Range(0.1f, LogoShapes.MaxSleeperSpan), Tooltip("Dark tick span across the rail, as a fraction of rail width.")]
        private float sleeperSpan = LogoShapes.MaxSleeperSpan;
        [SerializeField, Range(0.1f, 0.4f), Tooltip("Dark tick thickness along the rail, as a fraction of rail width.")]
        private float sleeperThickness = 0.22f;
        [SerializeField, Tooltip("Flick the ears periodically during play when reduced motion is off.")]
        private bool animateEars = true;
        [SerializeField, Min(0.01f), Tooltip("Unscaled seconds between ear flicks.")]
        private float earFlickInterval = 4f;
        [SerializeField, Min(0.01f), Tooltip("Unscaled duration of one ear flick in seconds.")]
        private float earFlickDuration = 0.25f;
        [SerializeField, Range(0f, 0.15f), Tooltip("How far the tips move in a flick, as a fraction of cap height.")]
        private float earFlickDepth = 0.07f;

        private TMP_Text source;
        private Rect catBox;
        private Rect expressBox;
        private bool rebuildPending;
        private bool reducedMotion;
        private float motionStartedAt;
        private float flick;

        public bool HasGlyphBoxes { get; private set; }

        public void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            if (!value)
                motionStartedAt = Time.unscaledTime;
            else
                SetFlick(0f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            motionStartedAt = Time.unscaledTime;
            source = wordmark != null ? wordmark : GetComponentInParent<TMP_Text>();
            if (source == null)
                return;

            source.OnPreRenderText += FitGlyphs;
            source.ForceMeshUpdate();
        }

        protected override void OnDisable()
        {
            if (source != null)
            {
                source.OnPreRenderText -= FitGlyphs;
                source.havePropertiesChanged = true;
            }

            source = null;
            HasGlyphBoxes = false;
            rebuildPending = false;
            flick = 0f;
            base.OnDisable();
        }

        private void LateUpdate()
        {
            if (rebuildPending)
            {
                rebuildPending = false;
                SetVerticesDirty();
            }

            SetFlick(EvaluateFlick());
        }

        private float EvaluateFlick()
        {
            if (!Application.isPlaying || !HasGlyphBoxes || !animateEars || reducedMotion || AppFlow.ReducedMotion)
                return 0f;

            var duration = Mathf.Max(0.01f, earFlickDuration);
            var interval = Mathf.Max(duration, earFlickInterval);
            var elapsed = Time.unscaledTime - motionStartedAt;
            if (elapsed < interval)
                return 0f;

            var phase = Mathf.Repeat(elapsed, interval);
            return phase < duration ? Mathf.Sin(Mathf.PI * phase / duration) * earFlickDepth : 0f;
        }

        private void SetFlick(float value)
        {
            if (flick == value)
                return;

            flick = value;
            SetVerticesDirty();
        }

        private void FitGlyphs(TMP_TextInfo textInfo)
        {
            var cat = FindWord(textInfo, "CAT");
            var express = FindWord(textInfo, "EXPRESS");
            HasGlyphBoxes = false;
            if (cat >= 0 && express >= 0
                && TryGetBox(textInfo.characterInfo[cat], out var nextCatBox)
                && TryGetBox(textInfo.characterInfo[express + 1], out var nextExpressBox))
            {
                HideGlyph(textInfo, cat);
                HideGlyph(textInfo, express + 1);
                catBox = nextCatBox;
                expressBox = nextExpressBox;
                HasGlyphBoxes = true;
            }

            // TMP can invoke this during the canvas rebuild, when registering a dirty graphic is forbidden.
            if (CanvasUpdateRegistry.IsRebuildingGraphics())
                rebuildPending = true;
            else
                SetVerticesDirty();
        }

        private static int FindWord(TMP_TextInfo textInfo, string word)
        {
            var characters = textInfo.characterInfo;
            for (var start = 0; start <= textInfo.characterCount - word.Length; start++)
            {
                if (start > 0 && char.IsLetterOrDigit(characters[start - 1].character))
                    continue;

                var offset = 0;
                while (offset < word.Length && characters[start + offset].character == word[offset])
                    offset++;

                var end = start + word.Length;
                if (offset == word.Length && (end == textInfo.characterCount || !char.IsLetterOrDigit(characters[end].character)))
                    return start;
            }

            return -1;
        }

        private static bool TryGetBox(TMP_CharacterInfo glyph, out Rect box)
        {
            box = default;
            if (!glyph.isVisible || glyph.textElement == null || glyph.textElement.glyph == null)
                return false;

            var quad = Rect.MinMaxRect(glyph.bottomLeft.x, glyph.bottomLeft.y, glyph.topRight.x, glyph.topRight.y);
            var metrics = glyph.textElement.glyph.metrics;
            // TMP's quad includes SDF padding around the letter; match the ink before adding our own outline.
            var size = new Vector2(Mathf.Min(quad.width, metrics.width * glyph.scale),
                Mathf.Min(quad.height, metrics.height * glyph.scale));
            box = new Rect(quad.center - size * 0.5f, size);
            return size.x > 0f && size.y > 0f;
        }

        private static void HideGlyph(TMP_TextInfo textInfo, int index)
        {
            var glyph = textInfo.characterInfo[index];
            var colors = textInfo.meshInfo[glyph.materialReferenceIndex].colors32;
            for (var corner = 0; corner < 4; corner++)
                colors[glyph.vertexIndex + corner].a = 0;
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (!HasGlyphBoxes || source == null || !source.isActiveAndEnabled)
                return;

            var toLocal = rectTransform.worldToLocalMatrix * source.rectTransform.localToWorldMatrix;
            var mesh = new LogoShapes.MeshWriter(vertices, toLocal);
            if (outlineWidth > 0f)
                LogoShapes.CatC(mesh, catBox, strokeWeight, openingHalfAngle, earSize, earRise, earAngle, flick, outlineWidth, outlineColor);
            LogoShapes.CatC(mesh, catBox, strokeWeight, openingHalfAngle, earSize, earRise, earAngle, flick, 0f, fillColor);
            LogoShapes.RailX(mesh, expressBox, strokeWeight, railTilt, sleeperCount, sleeperSpan, sleeperThickness,
                outlineWidth, outlineColor, fillColor);
        }
    }
}

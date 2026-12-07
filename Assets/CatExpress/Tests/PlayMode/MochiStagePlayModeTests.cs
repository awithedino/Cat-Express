#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class MochiStagePlayModeTests
    {
        private const string StagePrefabPath = "Assets/CatExpress/Prefabs/UI/MochiStage.prefab";
        private const string BubblePrefabPath = "Assets/CatExpress/Prefabs/UI/MochiBubble.prefab";
        private const MochiAction TalkAction = MochiAction.TalkPointUpRight;
        private static readonly MochiAction[] Actions = (MochiAction[])System.Enum.GetValues(typeof(MochiAction));

        private GameObject canvas;
        private MochiStage stage;
        private MochiAvatarView view;
        private Camera stageCamera;
        private Animator animator;
        private MochiRig rig;
        private RawImage image;

        [SetUp]
        public void SetUp()
        {
            var stagePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StagePrefabPath);
            var bubblePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BubblePrefabPath);
            Assert.That(stagePrefab, Is.Not.Null, StagePrefabPath);
            Assert.That(bubblePrefab, Is.Not.Null, BubblePrefabPath);
            var prefabStage = stagePrefab.GetComponent<MochiStage>();
            Assert.That(prefabStage, Is.Not.Null);
            stage = Object.Instantiate(prefabStage);

            canvas = new GameObject("Mochi Stage Test Canvas", typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var bubble = Object.Instantiate(bubblePrefab, canvas.transform, false);
            view = bubble.GetComponent<MochiAvatarView>();
            Assert.That(view, Is.Not.Null);
            // The bubble ships with the 2D poses; without them its avatar uses the 3D stage these tests cover.
            var serialized = new SerializedObject(view);
            serialized.FindProperty("poseSet").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            view.Bind(stage);

            stageCamera = stage.GetComponentInChildren<Camera>(true);
            animator = stage.GetComponentInChildren<Animator>(true);
            rig = stage.GetComponentInChildren<MochiRig>(true);
            image = bubble.GetComponentInChildren<RawImage>(true);
            Assert.That(stageCamera, Is.Not.Null);
            Assert.That(animator, Is.Not.Null);
            Assert.That(rig, Is.Not.Null);
            Assert.That(image, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvas != null) Object.Destroy(canvas);
            if (stage != null) Object.Destroy(stage.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TalkRendersTheAvatarOnATransparentTexture()
        {
            view.Show(TalkAction);

            Assert.That(stage.IsShowing, Is.True);
            Assert.That(stageCamera.enabled, Is.True);
            Assert.That(stage.Texture, Is.Not.Null);
            Assert.That(stage.Texture.width, Is.EqualTo(512));
            Assert.That(stage.Texture.height, Is.EqualTo(512));
            Assert.That(image.enabled, Is.True);
            Assert.That(image.texture, Is.SameAs(stage.Texture));

            yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForEndOfFrame();

            var pixels = ReadPixels();
            Assert.That(pixels[0].a / (float)byte.MaxValue, Is.LessThan(0.02f), "The bottom-left corner should be transparent.");
            AssertOpaqueCoverage(pixels, 0.08f, TalkAction);
        }

        [UnityTest]
        public IEnumerator TalkAnimatesTheFaceThroughTheExpectedExpressions()
        {
            view.Show(TalkAction);
            var seen = new HashSet<int>();
            var deadline = Time.realtimeSinceStartupAsDouble + 4.3;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                seen.Add(rig.CurrentExpression);
                yield return null;
            }

            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(3), $"Expressions seen: {string.Join(", ", seen)}");
            foreach (var expression in seen)
            {
                if (expression != 0)
                    Assert.That(expression, Is.InRange(5, 9));
            }
        }

        [UnityTest]
        public IEnumerator WinCelebrationLoopsBetweenTheLoopPointsAfterTheFirstPass()
        {
            view.Show(MochiAction.WinPaperPopper);
            const float LoopStart = 0.6f;
            const float LoopEnd = 3f;
            var min = float.MaxValue;
            var max = 0f;
            var jumps = 0;
            var last = 0f;
            var began = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - began < 8.5)
            {
                var info = animator.GetCurrentAnimatorStateInfo(0);
                var time = info.normalizedTime * info.length;
                if (time < last - 0.3f)
                    jumps++;
                if (Time.realtimeSinceStartupAsDouble - began > 4.0)
                {
                    min = Mathf.Min(min, time);
                    max = Mathf.Max(max, time);
                }

                last = time;
                yield return null;
            }

            Assert.That(jumps, Is.GreaterThanOrEqualTo(2), "The clip should have wrapped more than once.");
            Assert.That(min, Is.GreaterThanOrEqualTo(LoopStart - 0.1f));
            Assert.That(max, Is.LessThanOrEqualTo(LoopEnd + 0.15f));
        }

        [UnityTest]
        public IEnumerator WinFiresConfettiAfterThePopperCue()
        {
            var confetti = stage.GetComponentInChildren<ParticleSystem>(true);
            Assert.That(confetti, Is.Not.Null);
            view.Show(MochiAction.WinPaperPopper);
            var start = Time.realtimeSinceStartupAsDouble;

            while (Time.realtimeSinceStartupAsDouble - start < 1.0)
            {
                Assert.That(confetti.particleCount, Is.Zero, "Confetti fired before the popper cue.");
                yield return null;
            }

            while (Time.realtimeSinceStartupAsDouble - start < 1.2)
                yield return null;

            var sawBurst = false;
            while (Time.realtimeSinceStartupAsDouble - start <= 3.5)
            {
                if (confetti.particleCount > 0)
                {
                    sawBurst = true;
                    break;
                }

                yield return null;
            }

            Assert.That(sawBurst, Is.True, "Expected live confetti between 1.2 and 3.5 seconds into the Win action.");
        }

        [UnityTest]
        public IEnumerator HideDisablesTheCameraAnimatorAndAvatarImage()
        {
            view.Show(TalkAction);
            yield return null;

            view.Hide();

            Assert.That(stage.IsShowing, Is.False);
            Assert.That(stageCamera.enabled, Is.False);
            Assert.That(animator.enabled, Is.False);
            Assert.That(image.enabled, Is.False);
            Assert.That(image.texture, Is.Null);
        }

        [UnityTest]
        public IEnumerator ShowingTheSameActionAgainRestartsIt()
        {
            view.Show(TalkAction);
            yield return new WaitForSecondsRealtime(1f);
            var previousTime = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;

            view.Hide();
            view.Show(TalkAction);
            for (var frame = 0; frame < 3; frame++)
                yield return null;

            var state = animator.GetCurrentAnimatorStateInfo(0);
            Assert.That(state.shortNameHash, Is.EqualTo(Animator.StringToHash(MochiActionNames.GetName(TalkAction))));
            Assert.That(state.normalizedTime, Is.LessThan(0.2f));
            Assert.That(state.normalizedTime, Is.LessThan(previousTime));
        }

        [UnityTest]
        public IEnumerator EachActionRendersAnOpaqueAvatar([ValueSource(nameof(Actions))] MochiAction action)
        {
            view.Show(action);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return new WaitForEndOfFrame();

            var directory = Path.Combine(Application.temporaryCachePath, "MochiStageShots");
            Directory.CreateDirectory(directory);
            var pixels = ReadPixels(Path.Combine(directory, $"{action}.png"));
            AssertOpaqueCoverage(pixels, 0.03f, action);
        }

        private Color32[] ReadPixels(string screenshotPath = null)
        {
            var target = stage.Texture;
            Assert.That(target, Is.Not.Null);
            Assert.That(target.IsCreated(), Is.True);
            var previous = RenderTexture.active;
            var frame = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                frame.Apply(false);
                if (screenshotPath != null)
                    File.WriteAllBytes(screenshotPath, frame.EncodeToPNG());

                return frame.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(frame);
            }
        }

        private static void AssertOpaqueCoverage(Color32[] pixels, float minimum, MochiAction action)
        {
            var opaqueCount = 0;
            foreach (var pixel in pixels)
            {
                if (pixel.a > 0.9f * byte.MaxValue)
                    opaqueCount++;
            }

            var coverage = (float)opaqueCount / pixels.Length;
            Assert.That(coverage, Is.GreaterThanOrEqualTo(minimum), $"{action} opaque pixel coverage was {coverage:P1}.");
        }

        [UnityTest]
        public IEnumerator OutcomePortraitDoesNotCropTheTopOfMochiDuringWinOrRevive()
        {
            var confetti = stage.GetComponentInChildren<ParticleSystem>(true);
            if (confetti != null)
                confetti.GetComponent<ParticleSystemRenderer>().enabled = false;

            var serialized = new SerializedObject(view);
            serialized.Update();
            serialized.FindProperty("fullBody").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            yield return AssertTopHeadroom(MochiAction.WinPaperPopper, 2.5f, 0.25f);
            yield return AssertTopHeadroom(MochiAction.ReviveCoverMouth, 0.9f, 0.3f);
        }

        private IEnumerator AssertTopHeadroom(MochiAction action, float duration, float step)
        {
            view.Show(action);
            var elapsed = 0f;
            while (elapsed <= duration)
            {
                yield return new WaitForSecondsRealtime(step);
                yield return new WaitForEndOfFrame();
                elapsed += step;

                var target = stage.Texture;
                var pixels = ReadPixels();
                var topMarginRows = Mathf.CeilToInt(target.height * 0.04f);
                var firstTopRow = target.height - topMarginRows;
                var maxOpaqueRow = -1;
                for (var y = 0; y < target.height; y++)
                {
                    var rowOffset = y * target.width;
                    for (var x = 0; x < target.width; x++)
                    {
                        if (pixels[rowOffset + x].a > 0.5f * byte.MaxValue)
                        {
                            maxOpaqueRow = y;
                            break;
                        }
                    }
                }

                Assert.That(maxOpaqueRow, Is.LessThan(firstTopRow),
                    $"{action} at {elapsed:F2}s rendered opaque pixels up to row {maxOpaqueRow}/{target.height} ({(maxOpaqueRow + 1) / (float)target.height:P1}), encroaching on the top 4% border.");
            }
        }
    }
}
#endif

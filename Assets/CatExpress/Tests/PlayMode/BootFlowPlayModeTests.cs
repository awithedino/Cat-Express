#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class BootFlowPlayModeTests
    {
        private const float MinimumSeconds = 0.6f;
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTearDown]
        public IEnumerator TearDown() => AppFlowPlayModeTests.CleanUpFlow();

        [UnityTest]
        public IEnumerator BootHoldsTheArtWithTheCoverClearBeforeOpeningHome()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true });
            AppFlowPlayModeTests.UseSave(save);
            var bootPath = AppFlowPlayModeTests.ScenePath("Boot");
            var homePath = AppFlowPlayModeTests.ScenePath("MainMenu");
            var minimumField = typeof(Bootstrap).GetField("minimumSeconds", PrivateInstance);
            var startedAtField = typeof(Bootstrap).GetField("startedAt", PrivateInstance);
            Bootstrap bootstrap = null;
            CanvasGroup cover = null;
            var startedAt = 0f;
            var activatedAt = 0f;
            string firstViolation = null;

            void OnSceneLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.path == bootPath)
                {
                    bootstrap = Object.FindObjectOfType<Bootstrap>();
                    minimumField.SetValue(bootstrap, MinimumSeconds);
                }
                else if (scene.path == homePath)
                    activatedAt = Time.unscaledTime;
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            try
            {
                var deadline = Time.realtimeSinceStartup + AppFlowPlayModeTests.SceneTimeout;
                yield return AppFlowPlayModeTests.OpenScene("Boot");
                while (SceneManager.GetActiveScene().path == bootPath && Time.realtimeSinceStartup < deadline)
                {
                    if (cover == null && AppFlow.IsTransitioning)
                    {
                        cover = AppFlowPlayModeTests.FindCover();
                        startedAt = (float)startedAtField.GetValue(bootstrap);
                    }

                    if (cover != null && firstViolation == null && !(AppFlow.IsTransitioning && cover.alpha == 0f &&
                            !cover.blocksRaycasts && !cover.interactable))
                        firstViolation = "t=" + (Time.unscaledTime - startedAt) + " transitioning=" + AppFlow.IsTransitioning +
                            " alpha=" + cover.alpha + " blocks=" + cover.blocksRaycasts + " interactable=" + cover.interactable +
                            " scene=" + SceneManager.GetActiveScene().name + " screens=" + Object.FindObjectsOfType<TransitionScreen>().Length +
                            " sameCover=" + (cover == AppFlowPlayModeTests.FindCover()) + " coverId=" + cover.GetInstanceID() +
                            " frame=" + Time.frameCount + " sceneCount=" + SceneManager.sceneCount;
                    yield return null;
                }

                Assert.That(cover, Is.Not.Null, "Expected to observe the cover while Boot was the active scene.");
                Assert.That(firstViolation, Is.Null, "The cover should stay clear and leave input unblocked during Boot.");
                Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(homePath), "Boot should open Home within the timeout.");
                Assert.That(activatedAt - startedAt, Is.GreaterThanOrEqualTo(MinimumSeconds));
                yield return AppFlowPlayModeTests.WaitForScene("MainMenu");
                AppFlowPlayModeTests.AssertCoverClear(cover);
            }
            finally
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }

        [UnityTest]
        public IEnumerator BootDrawsTheProgressTrainAndLeavesNearTheEnd()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true });
            AppFlowPlayModeTests.UseSave(save);
            var bootPath = AppFlowPlayModeTests.ScenePath("Boot");
            var minimumField = typeof(Bootstrap).GetField("minimumSeconds", PrivateInstance);
            var screenField = typeof(Bootstrap).GetField("screen", PrivateInstance);
            Bootstrap bootstrap = null;
            BootScreenGraphic graphic = null;

            void OnSceneLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != bootPath)
                    return;

                bootstrap = Object.FindObjectOfType<Bootstrap>();
                graphic = Object.FindObjectOfType<BootScreenGraphic>();
                minimumField.SetValue(bootstrap, 1f);
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            try
            {
                var deadline = Time.realtimeSinceStartup + AppFlowPlayModeTests.SceneTimeout;
                yield return AppFlowPlayModeTests.OpenScene("Boot");
                var previous = 0f;
                var last = 0f;
                var monotonic = true;
                while (SceneManager.GetActiveScene().path == bootPath && Time.realtimeSinceStartup < deadline)
                {
                    if (graphic != null)
                    {
                        var shown = graphic.DisplayedProgress;
                        monotonic &= shown >= previous;
                        previous = last = shown;
                    }

                    yield return null;
                }

                Assert.That(graphic, Is.Not.Null, "Boot should contain the BootScreenGraphic.");
                Assert.That(screenField.GetValue(bootstrap), Is.SameAs(graphic), "Bootstrap should be wired to the graphic.");
                Assert.That(monotonic, Is.True, "The train should never move backwards.");
                Assert.That(last, Is.GreaterThanOrEqualTo(0.8f), "The train should be near the end when Boot hands over.");
                Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(AppFlowPlayModeTests.ScenePath("MainMenu")));
                yield return AppFlowPlayModeTests.WaitForScene("MainMenu");
            }
            finally
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }
        }
    }
}
#endif

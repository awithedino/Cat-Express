#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class LoadingJourneyPlayModeTests
    {
        private const string PrefabPath = "Assets/CatExpress/Prefabs/UI/Flow/TransitionScreen.prefab";
        private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        private TransitionScreen screen;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (screen != null) Object.Destroy(screen.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DawnAndDuskPlayOnlyWhileTheCoverIsVisible()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<TransitionScreen>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            screen = Object.Instantiate(prefab);
            var cover = screen.GetComponent<CanvasGroup>();
            var journey = screen.GetComponentInChildren<LoadingJourneyGraphic>();
            Assert.That(journey, Is.Not.Null);
            Assert.That(journey.mainTexture.width, Is.EqualTo(1024));
            Assert.That(journey.raycastTarget, Is.False);

            var dawn = Transition("Hide", true);
            Assert.That(Read<float>(journey, "daylight"), Is.Zero);
            yield return dawn;
            Assert.That(Read<float>(journey, "daylight"), Is.GreaterThan(0f));
            Assert.That(cover.blocksRaycasts, Is.True);
            yield return Transition("Reveal");
            Assert.That(cover.alpha, Is.Zero);
            Assert.That(cover.blocksRaycasts, Is.False);
            Assert.That(Read<bool>(journey, "running"), Is.False);
            var stoppedTime = Read<float>(journey, "time");
            yield return null;
            Assert.That(Read<float>(journey, "time"), Is.EqualTo(stoppedTime));

            var dusk = Transition("Hide", false);
            Assert.That(Read<float>(journey, "daylight"), Is.EqualTo(1f));
            yield return dusk;
            Assert.That(Read<float>(journey, "daylight"), Is.LessThan(1f));
            yield return Transition("Reveal");
            Assert.That(cover.blocksRaycasts, Is.False);
            Assert.That(Read<bool>(journey, "running"), Is.False);
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsAParkedTrainAndDestinationSky()
        {
            screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TransitionScreen>(PrefabPath));
            var journey = screen.GetComponentInChildren<LoadingJourneyGraphic>();
            var begin = typeof(LoadingJourneyGraphic).GetMethod("Begin", InstancePrivate);
            begin.Invoke(journey, new object[] { true, true });
            yield return null;
            Assert.That(Read<float>(journey, "daylight"), Is.EqualTo(1f));
            Assert.That(Read<float>(journey, "time"), Is.Zero);
            Assert.That(Read<bool>(journey, "running"), Is.False);

            begin.Invoke(journey, new object[] { false, true });
            yield return null;
            Assert.That(Read<float>(journey, "daylight"), Is.Zero);
            Assert.That(Read<float>(journey, "time"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator RevealWaitsForTheTrainToFinishItsPass()
        {
            screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TransitionScreen>(PrefabPath));
            var cover = screen.GetComponent<CanvasGroup>();
            var journey = screen.GetComponentInChildren<LoadingJourneyGraphic>();
            var passSeconds = Read<float>(journey, "trainDuration");

            yield return Transition("Hide", true);
            var reveal = screen.StartCoroutine(Transition("Reveal"));
            var waited = 0f;
            while (waited < 1f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(cover.alpha, Is.EqualTo(1f), "The cover must stay up while the train is mid-pass.");
            Assert.That(cover.blocksRaycasts, Is.True);
            Assert.That(MidPass(journey), Is.True);

            var deadline = Time.realtimeSinceStartup + passSeconds * 3f;
            while (cover.alpha > 0f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(cover.alpha, Is.Zero, "The reveal must finish after the pass.");
            Assert.That(Read<bool>(journey, "trainParked"), Is.True);
            Assert.That(Read<float>(journey, "time"), Is.GreaterThanOrEqualTo(passSeconds));
            Assert.That(MidPass(journey), Is.False);
        }

        [UnityTest]
        public IEnumerator ReducedMotionRevealDoesNotWaitForATrain()
        {
            screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TransitionScreen>(PrefabPath));
            var journey = screen.GetComponentInChildren<LoadingJourneyGraphic>();
            typeof(LoadingJourneyGraphic).GetMethod("Begin", InstancePrivate).Invoke(journey, new object[] { true, true });
            var started = Time.realtimeSinceStartup;
            yield return Transition("Reveal");
            Assert.That(Time.realtimeSinceStartup - started, Is.LessThan(1f));
            Assert.That(screen.GetComponentInChildren<TMPro.TMP_Text>().text, Is.EqualTo("Loading..."));
        }

        [UnityTest]
        public IEnumerator LoadingLabelAnimatesItsDots()
        {
            screen = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TransitionScreen>(PrefabPath));
            var journey = screen.GetComponentInChildren<LoadingJourneyGraphic>();
            var label = screen.GetComponentInChildren<TMPro.TMP_Text>();
            typeof(LoadingJourneyGraphic).GetMethod("Begin", InstancePrivate).Invoke(journey, new object[] { true, false });
            var seen = new System.Collections.Generic.HashSet<string>();
            var end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end)
            {
                seen.Add(label.text);
                yield return null;
            }
            Assert.That(seen.Count, Is.EqualTo(4));
            Assert.That(seen, Has.All.StartsWith("Loading"));
        }

        private IEnumerator Transition(string name, params object[] arguments) =>
            (IEnumerator)typeof(TransitionScreen).GetMethod(name, InstancePrivate).Invoke(screen, arguments);

        private static bool MidPass(LoadingJourneyGraphic journey) =>
            (bool)typeof(LoadingJourneyGraphic).GetProperty("IsMidPass", InstancePrivate).GetValue(journey);

        private static T Read<T>(LoadingJourneyGraphic journey, string field) =>
            (T)typeof(LoadingJourneyGraphic).GetField(field, InstancePrivate).GetValue(journey);
    }
}
#endif


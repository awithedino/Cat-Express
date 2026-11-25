#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using CatExpress.Core.Bots;
using CatExpress.Core.Flow;
using CatExpress.Core.Sim;
using CatExpress.Game;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class AppFlowPlayModeTests
    {
        private const string SceneFolder = "Assets/CatExpress/Scenes/";
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        private const float SceneTimeout = 15f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var screen in Object.FindObjectsOfType<TransitionScreen>())
                Object.Destroy(screen.gameObject);
            ResetFlow();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshBootContinuesInGameAndHomeResumesTheSavedLevel()
        {
            var save = new MemorySave();
            UseSave(save);
            yield return OpenScene("Boot");
            yield return WaitForScene("Game");
            Assert.That(save.Load().hasLaunched, Is.True);
            Assert.That(Object.FindObjectsOfType<TransitionScreen>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectOfType<TransitionScreen>().GetComponent<CanvasGroup>().blocksRaycasts, Is.False);

            var game = Object.FindObjectOfType<GameController>();
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0017"));
            yield return WinAndShowResult(game);
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0018"));
            ButtonNamed("Action").onClick.Invoke();
            Assert.That(AppFlow.IsTransitioning, Is.True);
            yield return WaitForScene("Game");
            Assert.That(Object.FindObjectOfType<GameController>(), Is.SameAs(game));
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0018"));

            var attempt = game.CurrentSimulation;
            ButtonNamed("Restart").onClick.Invoke();
            yield return WaitForScene("Game");
            Assert.That(game.CurrentSimulation, Is.Not.SameAs(attempt));
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0018"));
            ButtonNamed("Home").onClick.Invoke();
            yield return WaitForScene("MainMenu");
            Assert.That(ButtonNamed("PlayButton").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Level 2"));
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForScene("Game");
            Assert.That(Object.FindObjectOfType<GameController>().CurrentSimulation.Level.Id, Is.EqualTo("lvl-0018"));
        }

        [UnityTest]
        public IEnumerator ReturningBootShowsHomeAndFinalWinReturnsToCompletedMenu()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0026" });
            UseSave(save);
            yield return OpenScene("Boot");
            yield return WaitForScene("MainMenu");
            Assert.That(ButtonNamed("PlayButton").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Level 20"));
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForScene("Game");
            var game = Object.FindObjectOfType<GameController>();
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0026"));
            yield return WinAndShowResult(game);
            Assert.That(save.Load().playlistCompleted, Is.True);
            Assert.That(ButtonNamed("Action").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Home"));
            ButtonNamed("Action").onClick.Invoke();
            yield return WaitForScene("MainMenu");
            Assert.That(ButtonNamed("PlayButton").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Replay Level 20"));
        }

        [UnityTest]
        public IEnumerator DirectGameWinsDoNotMakeAnAppSave()
        {
            var save = new MemorySave();
            UseSave(save);
            yield return OpenScene("Game");
            yield return null;
            Assert.That(AppFlow.IsSessionActive, Is.False);
            Assert.That(Object.FindObjectOfType<TransitionScreen>(), Is.Null);
            yield return WinAndShowResult(Object.FindObjectOfType<GameController>());
            Assert.That(save.Load().currentLevelId, Is.Empty);
            Assert.That(save.Load().hasLaunched, Is.False);
        }

        [UnityTest]
        public IEnumerator RetryAfterARealLossRebuildsTheSameSavedLevel()
        {
            var save = new MemorySave();
            save.Save(new SaveData { hasLaunched = true, currentLevelId = "lvl-0028" });
            UseSave(save);
            yield return OpenScene("MainMenu");
            yield return null;
            yield return WaitForScene("MainMenu");
            ButtonNamed("PlayButton").onClick.Invoke();
            yield return WaitForScene("Game");
            var game = Object.FindObjectOfType<GameController>();
            var sim = game.CurrentSimulation;
            Assert.That(sim.Level.Id, Is.EqualTo("lvl-0028"));
            ButtonNamed("ExtraLoop").onClick.Invoke();
            ButtonNamed("Crane").onClick.Invoke();
            foreach (var (tick, id, result) in GreyboxPlayModeTests.LossTaps)
            {
                while (!sim.Ended && sim.Ticks < tick)
                    game.AdvanceFrame(Simulation.Dt);
                Assert.That(sim.Tap(id), Is.EqualTo(result));
            }

            while (!sim.Ended && sim.Ticks < 2000)
                game.AdvanceFrame(3 * Simulation.Dt);
            Assert.That(sim.Ended, Is.True);
            Assert.That(sim.Won, Is.False);
            game.AdvanceFrame(1);
            Assert.That(ButtonNamed("Action").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Retry"));
            ButtonNamed("Action").onClick.Invoke();
            yield return WaitForScene("Game");
            Assert.That(game.CurrentSimulation, Is.Not.SameAs(sim));
            Assert.That(game.CurrentSimulation.Level.Id, Is.EqualTo("lvl-0028"));
            Assert.That(save.Load().currentLevelId, Is.EqualTo("lvl-0028"));
        }

        private static IEnumerator WinAndShowResult(GameController game)
        {
            var sim = game.CurrentSimulation;
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/CatExpress/Data/Levels/{sim.Level.Id}.json");
            Assert.That(file, Is.Not.Null);
            var taps = JObject.Parse(file.text)["solution"]["taps"].Select(tap => (int)tap).ToArray();
            var replay = new ReplayBot(taps, TapPolicy.Settled);
            while (!sim.Ended && sim.Ticks < SoftLockProbe.MaxTicks)
            {
                for (var i = 0; i < 120 && !sim.Ended; i++)
                {
                    replay.TryTap(sim);
                    Assert.That(replay.Refused, Is.False);
                    game.AdvanceFrame(Simulation.Dt);
                }
                yield return null;
            }
            Assert.That(sim.Won, Is.True, sim.Level.Id);
            game.AdvanceFrame(1);
            Assert.That(Object.FindObjectOfType<GameHud>().ResultVisible, Is.True);
        }

        private static AsyncOperation OpenScene(string name) => EditorSceneManager.LoadSceneAsyncInPlayMode(
            SceneFolder + name + ".unity", new LoadSceneParameters(LoadSceneMode.Single));

        private static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while ((SceneManager.GetActiveScene().name != name || AppFlow.IsTransitioning) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            Assert.That(AppFlow.IsTransitioning, Is.False, name + " should be ready for input.");
        }

        private static Button ButtonNamed(string name) =>
            Object.FindObjectsOfType<Button>().Single(button => button.name == name);

        private static void UseSave(ISaveService save)
        {
            ResetFlow();
            typeof(AppFlow).GetField("editorSaveOverride", StaticPrivate).SetValue(null, save);
        }

        private static void ResetFlow() => typeof(AppFlow).GetMethod("ResetStatic", StaticPrivate).Invoke(null, null);
    }
}
#endif

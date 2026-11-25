#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CatExpress.Core.Sim;
using CatExpress.Game;
using CatExpress.Game.Feedback;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatExpress.Tests
{
    public sealed class FeedbackPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const int MaxTicks = 60 * 240;
        private const int FramesPerBatch = 30;
        private readonly RegressionLevelFixture regression = new RegressionLevelFixture();

        [TearDown]
        public void TearDown() => regression.Dispose();

        [UnityTest]
        public IEnumerator M4_AutoplayLevelsOneAndEightPlayCuesAndResetFeedback()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
            regression.Install(controller);
            var director = Object.FindObjectOfType<FeedbackDirector>();
            var audio = director.GetComponentInChildren<AudioCuePlayer>();
            var bubbles = Object.FindObjectOfType<TrainBubbles>();
            var voices = audio.GetComponentsInChildren<AudioSource>();
            var cues = new List<string>();
            var requests = new List<FeedbackRequest>();
            Assert.That(Object.FindObjectsOfType<AudioListener>(), Has.Length.EqualTo(1));

            var initial = controller.CurrentSimulation;
            var blocked = initial.Trains.First(train => !initial.Probe(train, out _));
            var cell = blocked.Def.Cells.First();
            var center = initial.Layout.CellCentre(cell.X, cell.Y);
            var screen = Camera.main.WorldToScreenPoint(BoardProjection.World(center.X, center.Y));
            Assert.That(controller.TapScreenPoint(screen), Is.EqualTo(TapResult.Blocked));
            Assert.That(bubbles.GetComponentsInChildren<TrainBubbleView>(), Has.Length.EqualTo(2));
            controller.Restart();
            yield return null;
            Assert.That(bubbles.GetComponentsInChildren<TrainBubbleView>(), Is.Empty);

            audio.CuePlayed += cues.Add;
            director.Handled += requests.Add;
            try
            {
                foreach (var level in new[] { 0, 7 })
                {
                    controller.LoadLevel(level);
                    controller.StartAutoplay();
                    var simulation = controller.CurrentSimulation;
                    cues.Clear();
                    requests.Clear();
                    var assignedClips = new HashSet<string>();

                    while (!simulation.Ended && simulation.Ticks < MaxTicks)
                    {
                        var previousRequests = requests.Count;
                        for (var frame = 0; frame < FramesPerBatch && !simulation.Ended && requests.Count == previousRequests; frame++)
                            controller.AdvanceFrame(3 * Simulation.Dt);

                        foreach (var voice in voices)
                        {
                            if (voice.clip != null)
                                assignedClips.Add(voice.clip.name);
                        }

                        yield return null;
                    }

                    Assert.That(simulation.Won, Is.True, $"Level {level + 1}");
                    CollectionAssert.Contains(cues, CueKeys.Whistle);
                    CollectionAssert.Contains(cues, CueKeys.Win);
                    CollectionAssert.Contains(assignedClips, CueKeys.Whistle);
                    Assert.That(requests.Any(request => (request.Visuals & FeedbackVisuals.SparklesLanding) != 0), Is.True);
                    Assert.That(requests.Any(request => (request.Visuals & FeedbackVisuals.StationThanks) != 0), Is.True);
                    Debug.Log($"M4 level {level + 1} accepted cues: {string.Join(", ", cues.Distinct())}");

                    controller.Restart();
                    yield return null;

                    Assert.That(controller.LevelIndex, Is.EqualTo(level));
                    Assert.That(controller.CurrentSimulation.Load, Is.Zero);
                    Assert.That(controller.CurrentSimulation.Trains.All(train => train.State == TrainState.Idle), Is.True);
                    Assert.That(voices.Any(voice => voice.isPlaying), Is.False);
                    Assert.That(director.GetComponentsInChildren<ParticleSystem>().Sum(particles => particles.particleCount), Is.Zero);
                    Assert.That(bubbles.GetComponentsInChildren<TrainBubbleView>(), Is.Empty);
                }
            }
            finally
            {
                audio.CuePlayed -= cues.Add;
                director.Handled -= requests.Add;
            }
        }

        private static ParticleSystem SteamParticles(SteamEmitter emitter) =>
            (ParticleSystem)typeof(SteamEmitter).GetField("steam", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(emitter);

        [UnityTest]
        public IEnumerator Ki10_TwoDeparturesInTheSameWindowGiveBothTrainsAFullBurst()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            regression.Install(controller);
            yield return null; // Let FeedbackDirector clear the previous attempt before queuing bursts.
            var emitter = Object.FindObjectOfType<SteamEmitter>();
            var particles = SteamParticles(emitter);
            var trains = controller.CurrentSimulation.Trains;
            Assert.That(trains.All(train => train.State == TrainState.Idle), Is.True);
            particles.Clear(true);

            emitter.Burst(trains[0].Id);
            emitter.Burst(trains[1].Id);
            yield return new WaitForSecondsRealtime(0.4f);

            var puffs = Resources.FindObjectsOfTypeAll<FeedbackConfig>().First().BurstPuffs;
            Assert.That(particles.particleCount, Is.EqualTo(2 * puffs), "a full burst for each of the two trains");
        }

        [UnityTest]
        public IEnumerator Ki10_LoopGlowLightsTheStripNotTheRailsAndClearsOnRestart()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            regression.Install(controller);
            var board = Object.FindObjectOfType<BoardView>();
            var config = Resources.FindObjectsOfTypeAll<FeedbackConfig>().First();
            controller.LoadLevel(7);
            yield return null;
            var sim = controller.CurrentSimulation;
            var properties = new MaterialPropertyBlock();
            board.GlowRenderer.GetPropertyBlock(properties);
            Assert.That(properties.GetColor("_BaseColor").a, Is.Zero, "an empty loop shows no glow");

            var train = sim.Trains.First(t => sim.Probe(t, out _));
            var cell = train.Def.Cells[1];
            var centre = sim.Layout.CellCentre(cell.X, cell.Y);
            Assert.That(controller.TapScreenPoint(Camera.main.WorldToScreenPoint(BoardProjection.World(centre.X, centre.Y))), Is.EqualTo(TapResult.Departed));
            Assert.That(sim.Load, Is.GreaterThan(0));
            Assert.That(sim.Load, Is.LessThanOrEqualTo(sim.Cap * config.AmberFill), "still the green band");
            yield return null;
            yield return null;

            board.GlowRenderer.GetPropertyBlock(properties);
            var glow = properties.GetColor("_BaseColor");
            Assert.That(glow.a, Is.GreaterThan(0f), "a loaded loop glows");
            Assert.That(glow.r, Is.EqualTo(config.GreenColor.r).Within(0.01f));
            Assert.That(glow.g, Is.EqualTo(config.GreenColor.g).Within(0.01f));
            Assert.That(glow.b, Is.EqualTo(config.GreenColor.b).Within(0.01f));
            foreach (var rail in board.GlowRenderer.transform.parent.Find("Ring").GetComponentsInChildren<Renderer>())
                Assert.That(BoardTreeChecks.IsTinted(rail), Is.False, $"{rail.name}: the rails are never tinted");

            controller.Restart();
            yield return null;
            board.GlowRenderer.GetPropertyBlock(properties);
            Assert.That(properties.GetColor("_BaseColor").a, Is.Zero, "a fresh attempt starts without glow");
        }

        [UnityTest]
        public IEnumerator Ki10_SteamStopsWhenTheLevelEnds()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var controller = Object.FindObjectOfType<GameController>();
            regression.Install(controller);
            var particles = SteamParticles(Object.FindObjectOfType<SteamEmitter>());
            var data = new UnityEditor.SerializedObject(controller);
            data.FindProperty("pairedTunnels").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            controller.Restart();
            controller.LoadLevel(7);
            var sim = controller.CurrentSimulation;
            Button Find(string name) => Object.FindObjectsOfType<Button>().Single(button => button.gameObject.name == name);
            Find("ExtraLoop").onClick.Invoke();
            Find("Crane").onClick.Invoke();
            var taps = new[]
            {
                (0, 0), (45, 1), (90, 3), (135, 2), (180, 4), (270, 7), (360, 5), (675, 9), (945, 6)
            };
            var steamed = false;
            foreach (var (tick, id) in taps)
            {
                while (sim.Ticks < tick && !sim.Ended)
                {
                    controller.AdvanceFrame(Simulation.Dt);
                    steamed |= particles.particleCount > 0;
                }

                var train = sim.Trains.Single(t => t.Id == id);
                var cell = train.Def.Cells[1];
                var centre = sim.Layout.CellCentre(cell.X, cell.Y);
                controller.TapScreenPoint(Camera.main.WorldToScreenPoint(BoardProjection.World(centre.X, centre.Y)));
                yield return null;
            }

            while (!sim.Ended && sim.Ticks < 2000)
            {
                controller.AdvanceFrame(3 * Simulation.Dt);
                steamed |= particles.particleCount > 0;
                yield return null;
            }

            Assert.That(steamed, Is.True, "engines puff while the level runs");
            Assert.That(sim.Ended && !sim.Won, Is.True, "this run is lost with engines still on the rails");
            Assert.That(sim.Trains.Any(train => SteamSchedule.Steams(train.State, train.Lifted)), Is.True,
                "an engine would still puff if the level had not ended");

            var last = particles.particleCount;
            var until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                Assert.That(particles.particleCount, Is.LessThanOrEqualTo(last), "no new puff after the end");
                last = particles.particleCount;
            }

            Assert.That(last, Is.Zero, "the last puffs fade out");
        }
    }
}
#endif

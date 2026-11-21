#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Sim;
using CatExpress.Game;
using CatExpress.Game.Feedback;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class FeedbackPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";
        private const int MaxTicks = 60 * 240;
        private const int FramesPerBatch = 30;

        [UnityTest]
        public IEnumerator M4_AutoplayLevelsOneAndEightPlayCuesAndResetFeedback()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var controller = Object.FindObjectOfType<GameController>();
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
    }
}
#endif

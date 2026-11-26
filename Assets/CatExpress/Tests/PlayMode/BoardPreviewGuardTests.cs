#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using CatExpress.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatExpress.Tests
{
    public sealed class BoardPreviewGuardTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";

        [UnityTest]
        public IEnumerator GameSceneContainsOnlyTheRuntimeAttemptAndNoUnsavedBoardObjects()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var board = Object.FindObjectOfType<BoardView>();
            Assert.That(board, Is.Not.Null);
            var attempts = board.transform.Cast<Transform>().Where(child => child.name == "Attempt").ToArray();
            Assert.That(attempts, Has.Length.EqualTo(1), "The board should have exactly one direct Attempt child.");
            Assert.That(attempts[0].gameObject.activeInHierarchy, Is.True);

            const HideFlags unsaved = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            foreach (var child in board.GetComponentsInChildren<Transform>(true))
            {
                var flags = child.gameObject.hideFlags;
                Assert.That(flags & unsaved, Is.EqualTo(HideFlags.None), $"{child.name} has preview flags {flags}.");
            }
        }
    }
}
#endif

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
    public sealed class SafeAreaPlayModeTests
    {
        private const string ScenePath = "Assets/CatExpress/Scenes/Game.unity";

        [UnityTest]
        public IEnumerator GameSceneColumnsShareTheCurrentSafeArea()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var columns = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SafeAreaColumn>(true))
                .ToArray();
            Assert.That(columns.Length, Is.EqualTo(5));
            var outcome = Object.FindObjectOfType<MochiOutcomePanel>(true);
            var hidden = outcome.GetComponentInChildren<SafeAreaColumn>(true);
            Assert.That(hidden.gameObject.activeInHierarchy, Is.False);

            var size = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            Assert.That(size.x, Is.Positive);
            Assert.That(size.y, Is.Positive);
            Assert.That(safe.width, Is.Positive);
            Assert.That(safe.height, Is.Positive);
            var anchors = BoardProjection.SafeColumnAnchors(safe, size);
            foreach (var column in columns.Where(column => column.gameObject.activeInHierarchy))
                AssertColumn(column, anchors);

            var hud = Object.FindObjectOfType<GameHud>();
            Assert.That(hud, Is.Not.Null);
            hud.ShowResult(true, false, false);
            try
            {
                Assert.That(hidden.gameObject.activeInHierarchy, Is.True, "Showing the result should enable its safe area.");
                AssertColumn(hidden, anchors);
            }
            finally
            {
                hud.HideResult();
            }
        }

        private static void AssertColumn(SafeAreaColumn column, Rect anchors)
        {
            var rect = (RectTransform)column.transform;
            Assert.That(rect.anchorMin, Is.EqualTo(anchors.min), $"{column.name} anchorMin");
            Assert.That(rect.anchorMax, Is.EqualTo(anchors.max), $"{column.name} anchorMax");
            Assert.That(rect.offsetMin, Is.EqualTo(Vector2.zero), $"{column.name} offsetMin");
            Assert.That(rect.offsetMax, Is.EqualTo(Vector2.zero), $"{column.name} offsetMax");
        }
    }
}
#endif

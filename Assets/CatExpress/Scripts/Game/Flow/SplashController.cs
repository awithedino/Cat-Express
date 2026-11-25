using System.Collections;
using UnityEngine;

namespace CatExpress.Game
{
    public sealed class SplashController : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;

        private IEnumerator Start()
        {
            AppFlow.BeginSession(transitionPrefab);
            while (AppFlow.IsTransitioning) yield return null;
            Retry();
        }

        public void Retry() => AppFlow.RouteFromSplash();
    }
}

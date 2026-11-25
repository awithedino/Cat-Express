using System.Collections;
using UnityEngine;

namespace CatExpress.Game
{
    public sealed class SplashController : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Shared starting wallet and lives tuning for direct Splash play.")]
        private EconomyConfig economyConfig;

        private IEnumerator Start()
        {
            if (!AppFlow.IsSessionActive)
                AppFlow.ConfigureEconomy(economyConfig);
            AppFlow.BeginSession(transitionPrefab);
            while (AppFlow.IsTransitioning) yield return null;
            Retry();
        }

        public void Retry() => AppFlow.RouteFromSplash();
    }
}

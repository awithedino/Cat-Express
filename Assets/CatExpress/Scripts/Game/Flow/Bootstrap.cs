using UnityEngine;

namespace CatExpress.Game
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Shared starting wallet and lives tuning.")]
        private EconomyConfig economyConfig;

        private void Start()
        {
            if (!AppFlow.IsSessionActive)
                AppFlow.ConfigureEconomy(economyConfig);
            AppFlow.BeginSession(transitionPrefab);
            Retry();
        }

        public void Retry() => AppFlow.OpenSplash();
    }
}

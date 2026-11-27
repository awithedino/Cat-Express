using UnityEngine;

namespace CatExpress.Game
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;
        [SerializeField, Tooltip("Shared starting wallet and lives tuning.")]
        private EconomyConfig economyConfig;
        [SerializeField, Min(0), Tooltip("Minimum seconds the Boot art stays visible, using unscaled time.")]
        private float minimumSeconds = 1.5f;

        private float startedAt;

        private void Start()
        {
            startedAt = Time.unscaledTime;
            if (!AppFlow.IsSessionActive)
                AppFlow.ConfigureEconomy(economyConfig);
            AppFlow.BeginSession(transitionPrefab);
            Retry();
        }

        public void Retry() => AppFlow.OpenFromBoot(startedAt, minimumSeconds);
    }
}

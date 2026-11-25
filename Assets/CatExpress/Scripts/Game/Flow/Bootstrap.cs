using UnityEngine;

namespace CatExpress.Game
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Persistent full-screen scene transition prefab.")]
        private TransitionScreen transitionPrefab;

        private void Start()
        {
            AppFlow.BeginSession(transitionPrefab);
            Retry();
        }

        public void Retry() => AppFlow.OpenSplash();
    }
}

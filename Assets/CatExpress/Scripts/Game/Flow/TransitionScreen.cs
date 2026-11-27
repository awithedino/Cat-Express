using System;
using System.Collections;
using UnityEngine;

namespace CatExpress.Game
{
    [DisallowMultipleComponent]
    public sealed class TransitionScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("Full-screen input-blocking cover.")]
        private CanvasGroup cover;
        [SerializeField, Tooltip("Landscape and train artwork shown while the cover is visible.")]
        private LoadingJourneyGraphic journey;
        [SerializeField, Min(0), Tooltip("Seconds to reveal a ready scene, using unscaled time.")]
        private float revealDuration = 0.25f;
        [SerializeField, Min(0), Tooltip("Seconds to cover the current scene, using unscaled time.")]
        private float hideDuration = 0.25f;

        private static TransitionScreen instance;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => instance = null;

        internal static TransitionScreen Ensure(TransitionScreen prefab)
        {
            if (instance != null) return instance;
            instance = FindObjectOfType<TransitionScreen>();
            if (instance != null) return instance;
            if (prefab == null) throw new InvalidOperationException("TransitionScreen prefab is not assigned.");
            return Instantiate(prefab);
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            if (cover == null) throw new InvalidOperationException("TransitionScreen requires cover.");
            DontDestroyOnLoad(gameObject);
            cover.alpha = 1;
            cover.blocksRaycasts = true;
            cover.interactable = true;
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        internal bool IsClear => cover.alpha == 0f && !cover.blocksRaycasts && !cover.interactable;

        internal void ShowClear()
        {
            if (journey != null) journey.Stop();
            cover.alpha = 0f;
            cover.blocksRaycasts = false;
            cover.interactable = false;
        }

        internal IEnumerator Hide(bool nightToDay)
        {
            if (journey != null) journey.Begin(nightToDay, AppFlow.ReducedMotion);
            return Fade(1, hideDuration);
        }

        internal IEnumerator Reveal()
        {
            if (journey != null)
            {
                journey.ParkAfterPass();
                while (journey != null && journey.IsMidPass) yield return null;
            }
            if (journey != null) journey.Finish(revealDuration);
            yield return Fade(0, revealDuration);
            if (journey != null) journey.Stop();
        }

        private IEnumerator Fade(float target, float duration)
        {
            cover.blocksRaycasts = true;
            cover.interactable = true;
            var from = cover.alpha;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cover.alpha = Mathf.Lerp(from, target, elapsed / duration);
                yield return null;
            }
            cover.alpha = target;
            cover.blocksRaycasts = target > 0;
            cover.interactable = target > 0;
        }
    }
}

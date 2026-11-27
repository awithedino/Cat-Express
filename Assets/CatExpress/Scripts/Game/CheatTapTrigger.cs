using UnityEngine;
using UnityEngine.EventSystems;

namespace CatExpress.Game
{
    /// <summary>Opens the developer panel after a rapid series of taps on the Settings title.</summary>
    [DisallowMultipleComponent]
    public sealed class CheatTapTrigger : MonoBehaviour, IPointerClickHandler
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField, Min(2), Tooltip("Number of consecutive title taps needed to open the developer panel.")]
        private int tapsRequired = 5;
        [SerializeField, Min(0.1f), Tooltip("Maximum unscaled seconds between consecutive taps.")]
        private float maxGapSeconds = 1f;

        private int tapCount;
        private float lastTapAt;

        private void OnDisable() => tapCount = 0;
#endif

        public void OnPointerClick(PointerEventData eventData)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            var now = Time.unscaledTime;
            if (now - lastTapAt > maxGapSeconds)
                tapCount = 0;
            lastTapAt = now;

            if (++tapCount < tapsRequired)
                return;
            tapCount = 0;

            var panel = FindObjectOfType<CheatPanel>();
            if (panel == null)
                return;

            var popup = GetComponentInParent<SandDrop.UiPopup>();
            if (popup != null)
                popup.Close();
            panel.Open();
#endif
        }
    }
}

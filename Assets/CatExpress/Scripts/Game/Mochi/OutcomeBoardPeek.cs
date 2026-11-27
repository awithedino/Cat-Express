using UnityEngine;
using UnityEngine.EventSystems;

namespace CatExpress.Game
{
    /// <summary>Reveals the board while a pointer holds the revive panel's peek control.</summary>
    [DisallowMultipleComponent]
    public sealed class OutcomeBoardPeek : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Tooltip("The revive panel to hide while the pointer is held.")]
        private MochiOutcomePanel panel;

        private int? pointerId;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerId.HasValue || eventData.button != PointerEventData.InputButton.Left)
                return;

            pointerId = eventData.pointerId;
            panel.SetBoardPeek(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointerId == eventData.pointerId)
                Release();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            if (!pointerId.HasValue)
                return;

            pointerId = null;
            panel.SetBoardPeek(false);
        }
    }
}

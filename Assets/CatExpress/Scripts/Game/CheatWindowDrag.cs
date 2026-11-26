using UnityEngine;
using UnityEngine.EventSystems;

namespace CatExpress.Game
{
    /// <summary>Lets the cheat window be dragged by its title bar.</summary>
    public sealed class CheatWindowDrag : MonoBehaviour, IDragHandler
    {
        [SerializeField, Tooltip("The window that moves with the drag.")]
        private RectTransform target;
        [SerializeField, Tooltip("Canvas the window sits on; its scale turns screen pixels into canvas units.")]
        private Canvas canvas;

        public void OnDrag(PointerEventData eventData)
        {
            if (target == null || canvas == null)
                throw new System.InvalidOperationException("CheatWindowDrag needs target and canvas.");

            target.anchoredPosition += eventData.delta / Mathf.Max(0.01f, canvas.scaleFactor);
        }
    }
}

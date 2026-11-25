using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One line and an OK, for screens that do not exist yet.</summary>
    public sealed class ComingSoonPopup : UiPopup
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text message;
        [SerializeField] Button okButton;
        [SerializeField] Button closeButton;

        public void Setup(string text = "Coming soon!", string heading = "Coming soon")
        {
            SetText(title, heading, nameof(title));
            SetText(message, text, nameof(message));
            Wire(okButton, Close, nameof(okButton));
            Wire(closeButton, Close, nameof(closeButton));
        }
    }
}

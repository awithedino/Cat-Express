using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>One ON/OFF row of the Settings popup: a button whose knob slides right for ON, left for OFF.</summary>
    public sealed class ToggleRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image knob;
        [SerializeField] TMP_Text knobLabel;
        [SerializeField] Sprite toggleOn, toggleOff;
        [Tooltip("Canvas units from the middle of the track to either end of it: the knob sits at +this when ON and -this when OFF.")]
        [SerializeField] float knobShift = 64f;
        [SerializeField] Image icon;
        [SerializeField] Color iconOnColor = Color.white;
        [SerializeField] Color iconOffColor = new Color(0.86f, 0.88f, 0.94f, 0.85f);

        public void Bind(Func<bool> read, Action<bool> write)
        {
            UiParts.Need(button, this, nameof(button));
            UiParts.Need(knob, this, nameof(knob));
            void Refresh()
            {
                bool on = read();
                knob.sprite = on ? toggleOn : toggleOff;
                if (knobLabel != null)
                    knobLabel.text = on ? "ON" : "OFF";
                if (!Mathf.Approximately(knobShift, 0f))
                    knob.rectTransform.anchoredPosition = new Vector2(on ? knobShift : -knobShift, 0f);
                if (icon != null)
                    icon.color = on ? iconOnColor : iconOffColor;
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { write(!read()); Refresh(); });
            Refresh();
        }
    }
}

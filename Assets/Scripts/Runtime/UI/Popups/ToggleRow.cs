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

        public void Bind(Func<bool> read, Action<bool> write)
        {
            UiParts.Need(button, this, nameof(button));
            UiParts.Need(knob, this, nameof(knob));
            UiParts.Need(knobLabel, this, nameof(knobLabel));
            void Refresh()
            {
                bool on = read();
                knob.sprite = on ? toggleOn : toggleOff;
                knobLabel.text = on ? "ON" : "OFF";
                knob.rectTransform.anchoredPosition = new Vector2(on ? knobShift : -knobShift, 0f);
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { write(!read()); Refresh(); });
            Refresh();
        }
    }
}

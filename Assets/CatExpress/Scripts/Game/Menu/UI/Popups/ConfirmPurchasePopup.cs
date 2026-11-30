using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>"Do you want to proceed?" before a purchase: only Proceed grants the product.</summary>
    public sealed class ConfirmPurchasePopup : UiPopup
    {
        [SerializeField] TMP_Text product;
        [SerializeField] TMP_Text price;
        [SerializeField] TMP_Text message;
        [SerializeField] Button closeButton;
        [SerializeField] Button cancelButton;
        [SerializeField] Button confirmButton;

        Action _onCancel;
        string _defaultMessage;
        bool _cachedDefaultMessage;

        public void Setup(string productName, string priceText, Action onConfirm, Action onCancel,
            string messageText = null, bool canConfirm = true)
        {
            _onCancel = onCancel;
            SetText(product, productName, nameof(product));
            SetText(price, priceText, nameof(price));
            if (message != null)
            {
                if (!_cachedDefaultMessage)
                {
                    _defaultMessage = message.text;
                    _cachedDefaultMessage = true;
                }
                message.text = messageText ?? _defaultMessage;
            }
            Wire(closeButton, Cancel, nameof(closeButton));
            Wire(cancelButton, Cancel, nameof(cancelButton));
            Wire(confirmButton, () => { _onCancel = null; Close(); onConfirm?.Invoke(); }, nameof(confirmButton));
            if (confirmButton != null)
                confirmButton.interactable = canConfirm;
        }

        public override void OnBack() => Cancel();

        void Cancel()
        {
            var cancelled = _onCancel;
            _onCancel = null;
            Close();
            cancelled?.Invoke();
        }
    }
}

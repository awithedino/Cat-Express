using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>Base of every popup: sits on the prefab root, keeps its parts as serialized fields, pops in and out.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UiPopup : MonoBehaviour
    {
        [Tooltip("Open and close animation times of every popup.")]
        [SerializeField, Min(0.01f)] float openSeconds = 0.22f, closeSeconds = 0.12f;

        static readonly Vector3[] Corners = new Vector3[4];

        CanvasGroup _group;
        Tween _tween;
        bool _closing;
        Vector2 _basePos;
        float _fitScale = 1f;

        /// <summary>Raised once, after the close animation; handlers are cleared afterwards.</summary>
        public event Action Closed;

        /// <summary>True for a popup instantiated from a prefab: it is destroyed on close; scene popups are reused.</summary>
        public bool DestroyOnClose { get; set; }

        public virtual bool DismissOnBack => true;

        protected virtual bool AutoFit => true;

        public bool IsClosing => _closing;

        protected virtual void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _basePos = ((RectTransform)transform).anchoredPosition;
        }

        /// <summary>Shrinks (never enlarges) and nudges the popup so all visible parts fit inside host; safe to repeat.</summary>
        public void FitInto(RectTransform host, float margin = 24f)
        {
            if (!AutoFit || host == null) return;
            var hostSize = host.rect.size;
            if (hostSize.x < 1f || hostSize.y < 1f) return;
            Canvas.ForceUpdateCanvases();     // layout groups have not run yet on a freshly shown popup (a plain root has no layout controller to rebuild by itself)
            var bounds = LocalBounds();
            if (bounds.width < 1f || bounds.height < 1f) return;
            float scale = Mathf.Min(1f, (hostSize.x - 2f * margin) / bounds.width, (hostSize.y - 2f * margin) / bounds.height);
            _fitScale = Mathf.Max(scale, 0.3f);
            var center = _basePos + bounds.center * _fitScale;
            float halfW = bounds.width * _fitScale * 0.5f, halfH = bounds.height * _fitScale * 0.5f;
            float limitX = Mathf.Max(0f, hostSize.x * 0.5f - margin - halfW), limitY = Mathf.Max(0f, hostSize.y * 0.5f - margin - halfH);
            var clamped = new Vector2(Mathf.Clamp(center.x, -limitX, limitX), Mathf.Clamp(center.y, -limitY, limitY));
            ((RectTransform)transform).anchoredPosition = _basePos + (clamped - center);
            if (!_closing && gameObject.activeSelf && (_tween == null || !_tween.IsActive())) transform.localScale = Vector3.one * _fitScale;
        }

        Rect LocalBounds()
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (var graphic in GetComponentsInChildren<Graphic>(false))
            {
                if (!graphic.enabled || graphic.color.a < 0.02f) continue;       // tap areas and faded parts take no room
                graphic.rectTransform.GetWorldCorners(Corners);
                for (int i = 0; i < 4; i++)
                {
                    var p = transform.InverseTransformPoint(Corners[i]);
                    xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                }
            }
            return xMin > xMax ? new Rect(0f, 0f, 0f, 0f) : new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        /// <summary>Plays the pop-in; the popup is built inactive so its Setup runs before anything is visible.</summary>
        public void Show(RectTransform fitHost = null)
        {
            gameObject.SetActive(true);
            if (AutoFit) FitInto(fitHost);         // only possible once active: hidden parts are told apart from visible ones by their active state
            _group.alpha = 0f;
            _group.interactable = true;
            transform.localScale = Vector3.one * (0.85f * _fitScale);
            _tween?.Kill();
            var seq = DOTween.Sequence().SetUpdate(true);
            seq.Join(transform.DOScale(_fitScale, openSeconds).SetEase(Ease.OutBack));
            seq.Join(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, openSeconds * 0.8f));
            _tween = seq;
        }

        /// <summary>Fades out, then switches the popup off (or destroys it); safe to call twice.</summary>
        public void Close()
        {
            if (_closing) return;
            _closing = true;
            _group.interactable = false;
            _tween?.Kill();
            var seq = DOTween.Sequence().SetUpdate(true);
            seq.Join(transform.DOScale(0.9f * _fitScale, closeSeconds).SetEase(Ease.InQuad));
            seq.Join(DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, closeSeconds));
            seq.OnComplete(Finish);
            _tween = seq;
        }

        void Finish()
        {
            var closed = Closed;
            Closed = null;
            if (DestroyOnClose)
            {
                closed?.Invoke();
                Destroy(gameObject);
                return;
            }
            // Reset first: a Closed handler may open this very popup again.
            _tween = null;
            _closing = false;
            var rt = (RectTransform)transform;
            rt.anchoredPosition = _basePos;
            transform.localScale = Vector3.one;
            _group.alpha = 1f;
            gameObject.SetActive(false);
            closed?.Invoke();
        }

        public virtual void OnBack() => Close();

        protected virtual void OnDestroy() => _tween?.Kill();

        /// <summary>Returns a serialized part, or throws (naming the popup and field) when it was not dragged in.</summary>
        protected T Need<T>(T part, string fieldName) where T : UnityEngine.Object
        {
            if (part == null) throw new InvalidOperationException(name + ": the field '" + fieldName + "' is empty. Drag the part into the popup's component on the prefab root.");
            return part;
        }

        /// <summary>Replaces the button's listeners with action (popups are reused, so old ones must go).</summary>
        protected void Wire(Button button, UnityAction action, string fieldName)
        {
            Need(button, fieldName).onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        protected void SetText(TMP_Text label, string text, string fieldName) => Need(label, fieldName).text = text;
    }
}

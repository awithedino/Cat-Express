using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace SandDrop
{
    /// <summary>Opens popups into one full-screen layer with a shared dim; Escape / back closes the top one.</summary>
    public sealed class PopupManager : MonoBehaviour
    {
        [SerializeField] RectTransform layer;
        [Tooltip("Where popups sit and are fitted: the safe area inside the layer. Falls back to the layer itself.")]
        [SerializeField] RectTransform host;
        [SerializeField] Image dim;
        [Tooltip("Fallback for popup types with no copy in the scene.")]
        [SerializeField] UiPopup[] prefabs = Array.Empty<UiPopup>();
        [SerializeField, Range(0f, 1f)] float dimAlpha = 0.55f;

        readonly List<UiPopup> _stack = new List<UiPopup>();
        readonly List<UiPopup> _scenePopups = new List<UiPopup>();
        Tween _dimTween;
        Vector2 _hostSize;

        RectTransform Host => host != null ? host : layer;

        public int OpenCount => _stack.Count;
        public bool AnyOpen => _stack.Count > 0;

        public event Action AllClosed;

        void Awake()
        {
            if (dim != null)
            {
                var c = dim.color; c.a = 0f; dim.color = c;
                dim.raycastTarget = false;
                dim.gameObject.SetActive(false);
            }
            // Popups left switched on while editing must not show at start, and a popup that was off in the scene has not run Awake yet, which its
            // Setup relies on: switching each on and straight off again runs it once either way.
            if (Host != null)
                foreach (var popup in Host.GetComponentsInChildren<UiPopup>(true))
                {
                    _scenePopups.Add(popup);
                    popup.gameObject.SetActive(true);
                    popup.gameObject.SetActive(false);
                }
        }

        public T Open<T>(Action<T> setup = null) where T : UiPopup
        {
            foreach (var open in _stack)
                if (open is T already && !already.IsClosing) { setup?.Invoke(already); return already; }

            T instance = null;
            foreach (var p in _scenePopups) if (p is T found) { instance = found; break; }
            if (instance == null)
            {
                T prefab = null;
                foreach (var p in prefabs) if (p is T t) { prefab = t; break; }
                if (prefab == null) throw new InvalidOperationException("PopupManager has no scene popup or prefab for " + typeof(T).Name + ". Place one under the popup host or add the prefab in the inspector.");
                // The prefab asset itself is stored active; instantiate it hidden so Setup runs before the first frame.
                instance = Instantiate(prefab, Host, false);
                instance.gameObject.SetActive(false);
                instance.DestroyOnClose = true;
            }
            instance.Closed += () => OnClosed(instance);
            _stack.Add(instance);
            setup?.Invoke(instance);
            instance.transform.SetAsLastSibling();
            instance.Show(Host);
            RefreshDim();
            return instance;
        }

        public bool IsOpen<T>() where T : UiPopup
        {
            foreach (var p in _stack) if (p is T) return true;
            return false;
        }

        public void CloseTop()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i] == null || _stack[i].IsClosing) continue;
                if (_stack[i].DismissOnBack) _stack[i].OnBack();
                return;
            }
        }

        public void CloseAll()
        {
            foreach (var p in _stack.ToArray()) if (p != null) p.Close();
        }

        void OnClosed(UiPopup popup)
        {
            _stack.Remove(popup);
            RefreshDim();
            if (_stack.Count == 0) AllClosed?.Invoke();
        }

        void RefreshDim()
        {
            if (dim == null) return;
            bool any = false;
            foreach (var p in _stack) if (p != null && !p.IsClosing) { any = true; break; }
            dim.raycastTarget = any;
            _dimTween?.Kill();
            if (any) dim.gameObject.SetActive(true);
            var tween = DOTween.To(() => dim.color.a, a => { var c = dim.color; c.a = a; dim.color = c; }, any ? dimAlpha : 0f, 0.15f).SetUpdate(true);
            if (!any) tween.OnComplete(() => { if (_stack.Count == 0) dim.gameObject.SetActive(false); });
            _dimTween = tween;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseTop();
        }

        // The screen can change shape while a popup is open (rotation, split screen, the Game view being resized): fit the open ones again.
        void LateUpdate()
        {
            if (_stack.Count == 0 || Host == null) return;
            var size = Host.rect.size;
            if (size == _hostSize) return;
            _hostSize = size;
            foreach (var p in _stack) if (p != null && !p.IsClosing) p.FitInto(Host);
        }

        void OnDestroy() => _dimTween?.Kill();
    }
}

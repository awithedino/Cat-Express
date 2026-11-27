using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Displays the shared Mochi stage in a UI RawImage.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiAvatarView : MonoBehaviour
    {
        [SerializeField, Tooltip("RawImage that displays the stage's render texture.")]
        private RawImage image;
        [SerializeField, Tooltip("Shared scene stage. Use Bind to assign it to a prefab instance at runtime.")]
        private MochiStage stage;
        [SerializeField, Tooltip("Action used by the parameterless Show call.")]
        private MochiAction defaultAction = MochiAction.TalkPointUpRight;
        [SerializeField, Min(64), Tooltip("Width and height of the avatar texture in pixels.")]
        private int textureSize = 512;
        [SerializeField, Tooltip("Frame the entire character for a result portrait.")]
        private bool fullBody;

        private void Awake() => ClearImage();

        private void OnDisable() => Hide();

        public void Bind(MochiStage value)
        {
            if (stage != null && stage != value)
                stage.Hide(this);

            stage = value;
        }

        public void Show() => Show(defaultAction);

        public void Show(MochiAction action)
        {
            RequireReferences();
            gameObject.SetActive(true);
            stage.Show(action, textureSize, this, fullBody);
            image.texture = stage.Texture;
            image.enabled = true;
            image.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (stage != null)
                stage.Hide(this);

            ClearImage();
        }

        internal void ClearImage()
        {
            if (image == null)
                return;

            image.enabled = false;
            image.texture = null;
            image.gameObject.SetActive(false);
        }

        private void RequireReferences()
        {
            if (stage == null)
                throw new InvalidOperationException($"{nameof(MochiAvatarView)} on {name} requires {nameof(stage)}.");
            if (image == null)
                throw new InvalidOperationException($"{nameof(MochiAvatarView)} on {name} requires {nameof(image)}.");
        }
    }
}

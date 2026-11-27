using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Renders the current Mochi action into a texture shared by the avatar views.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiStage : MonoBehaviour
    {
        private const int MinimumTextureSize = 64;
        private const int DepthBits = 24;
        private const int ActionLayer = 0;

        [SerializeField, Tooltip("Dedicated camera that renders the Mochi layer.")]
        private Camera stageCamera;
        [SerializeField, Tooltip("Animator with the six Mochi states on its first layer.")]
        private Animator animator;
        [SerializeField, Tooltip("Model rig that decodes the animated expression and effects.")]
        private MochiRig rig;
        [SerializeField, Min(MinimumTextureSize), Tooltip("Square render texture size in pixels when Show receives a non-positive size.")]
        private int defaultTextureSize = 512;

        private MochiAvatarView owner;
        private int[] stateHashes;

        public RenderTexture Texture { get; private set; }
        public bool IsShowing { get; private set; }
        public MochiAction Current { get; private set; }

        private void Awake()
        {
            if (stageCamera == null)
                throw new InvalidOperationException($"{nameof(MochiStage)} on {name} requires {nameof(stageCamera)}.");

            stageCamera.enabled = false;
            if (animator == null)
                throw new InvalidOperationException($"{nameof(MochiStage)} on {name} requires {nameof(animator)}.");

            animator.enabled = false;
            if (rig == null)
                throw new InvalidOperationException($"{nameof(MochiStage)} on {name} requires {nameof(rig)}.");

            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private void OnDisable() => ClearStage();

        private void OnDestroy() => ReleaseTexture();

        public void Show(MochiAction action, int size) => Show(action, size, null);

        internal void Show(MochiAction action, int size, MochiAvatarView view)
        {
            gameObject.SetActive(true);
            animator.gameObject.SetActive(true);
            var wasAnimatorEnabled = animator.enabled;
            animator.enabled = true;
            int stateHash;
            try
            {
                stateHash = GetStateHash(action);
                var textureSize = Mathf.Clamp(size > 0 ? size : defaultTextureSize, MinimumTextureSize, SystemInfo.maxTextureSize);
                EnsureTexture(textureSize);
            }
            catch
            {
                animator.enabled = wasAnimatorEnabled;
                throw;
            }

            if (owner != null && owner != view)
                owner.ClearImage();

            rig.ResetBurst();
            animator.Play(stateHash, ActionLayer, 0f);
            stageCamera.targetTexture = Texture;
            stageCamera.enabled = true;
            owner = view;
            Current = action;
            IsShowing = true;
        }

        public void Hide()
        {
            ClearStage();
            gameObject.SetActive(false);
        }

        private void ClearStage()
        {
            if (stageCamera != null)
                stageCamera.enabled = false;
            if (animator != null)
                animator.enabled = false;
            if (IsShowing && rig != null)
                rig.ResetBurst();
            if (owner != null)
                owner.ClearImage();

            owner = null;
            IsShowing = false;
        }

        internal void Hide(MochiAvatarView view)
        {
            if (owner == view)
                Hide();
        }

        private int GetStateHash(MochiAction action)
        {
            if (stateHashes == null)
            {
                if (animator.layerCount <= ActionLayer)
                    throw new InvalidOperationException($"{nameof(MochiStage)} on {name} requires an Animator controller with the Mochi states.");

                stateHashes = MochiActionNames.BuildLayerHashes(animator.GetLayerName(ActionLayer));
            }

            var stateHash = stateHashes[MochiActionNames.IndexOf(action)];
            if (!animator.HasState(ActionLayer, stateHash))
                throw new InvalidOperationException($"{nameof(MochiStage)} on {name} could not find the state '{MochiActionNames.GetName(action)}' on Animator layer {ActionLayer}.");

            return stateHash;
        }

        private void EnsureTexture(int size)
        {
            if (Texture != null && Texture.width == size && Texture.IsCreated())
                return;

            var texture = new RenderTexture(size, size, DepthBits, RenderTextureFormat.ARGB32)
            {
                name = "Mochi Stage"
            };
            if (!texture.Create())
            {
                Destroy(texture);
                throw new InvalidOperationException($"Could not create the {size} x {size} Mochi stage render texture.");
            }

            ReleaseTexture();
            Texture = texture;
        }

        private void ReleaseTexture()
        {
            if (Texture == null)
                return;

            if (stageCamera != null && stageCamera.targetTexture == Texture)
                stageCamera.targetTexture = null;

            Texture.Release();
            Destroy(Texture);
            Texture = null;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Six illustrated 2D Mochi mascot poses paired with tutorial bubble UV framing.</summary>
    [CreateAssetMenu(menuName = "CatExpress/Mochi Pose Set", fileName = "MochiPoseSet")]
    public sealed class MochiPoseSet : ScriptableObject
    {
        [Header("Pose Textures (one per MochiAction)")]
        [SerializeField, Tooltip("Tutorial bubble pose pointing up-right.")]
        private Texture2D talkPointUpRight;
        [SerializeField, Tooltip("Tutorial bubble pose pointing down-right.")]
        private Texture2D talkPointDownRight;
        [SerializeField, Tooltip("Win celebration pose with party popper.")]
        private Texture2D winPaperPopper;
        [SerializeField, Tooltip("Defeat pose sitting and crying.")]
        private Texture2D loseSitAndCry;
        [SerializeField, Tooltip("Revive prompt pose covering mouth nervously.")]
        private Texture2D reviveCoverMouth;
        [SerializeField, Tooltip("Toast banner pose with proud hands on hips.")]
        private Texture2D toastProudHands;

        [Header("Tutorial Bubble Portrait Framing")]
        [SerializeField, Tooltip("Normalized UV crop used by MochiAvatarView when fullBody is false (tutorial bubble).")]
        private Rect portraitUvRect = new Rect(0.14f, 0.22f, 0.74f, 0.74f);

        private static readonly List<string> ValidationBuffer = new List<string>(8);

        public Rect PortraitUvRect => portraitUvRect;

        public Texture2D GetTexture(MochiAction action)
        {
            switch (action)
            {
                case MochiAction.TalkPointUpRight:
                    return talkPointUpRight;
                case MochiAction.TalkPointDownRight:
                    return talkPointDownRight;
                case MochiAction.WinPaperPopper:
                    return winPaperPopper;
                case MochiAction.LoseSitAndCry:
                    return loseSitAndCry;
                case MochiAction.ReviveCoverMouth:
                    return reviveCoverMouth;
                case MochiAction.ToastProudHands:
                    return toastProudHands;
                default:
                    return null;
            }
        }

        /// <summary>Validates all six pose textures and the normalized portrait UV rect.</summary>
        public bool IsValid(List<string> errors = null)
        {
            bool valid = true;
            var actions = (MochiAction[])Enum.GetValues(typeof(MochiAction));
            for (int i = 0; i < actions.Length; i++)
            {
                MochiAction action = actions[i];
                if (GetTexture(action) == null)
                {
                    valid = false;
                    if (errors != null)
                        errors.Add($"{nameof(MochiPoseSet)} '{name}' is missing pose texture for {action}.");
                }
            }

            if (portraitUvRect.width <= 0f || portraitUvRect.height <= 0f ||
                portraitUvRect.xMin < 0f || portraitUvRect.yMin < 0f ||
                portraitUvRect.xMax > 1f || portraitUvRect.yMax > 1f)
            {
                valid = false;
                if (errors != null)
                    errors.Add($"{nameof(MochiPoseSet)} '{name}' has invalid {nameof(portraitUvRect)} {portraitUvRect}; expected inside [0, 1] with positive size.");
            }

            return valid;
        }

        private void OnValidate()
        {
            ValidationBuffer.Clear();
            if (!IsValid(ValidationBuffer))
            {
                for (int i = 0; i < ValidationBuffer.Count; i++)
                    Debug.LogError(ValidationBuffer[i], this);
            }
        }
    }
}

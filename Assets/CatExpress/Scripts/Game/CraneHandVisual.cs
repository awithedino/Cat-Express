using System;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>
    /// Presentation-only wrapper around the Spine Grab hand skeleton shown while a Crane booster lifts a train.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CraneHandVisual : MonoBehaviour
    {
        [SerializeField, Tooltip("SkeletonAnimation rendering the Spine grab hand.")]
        private SkeletonAnimation skeletonAnimation;
        [SerializeField, Tooltip("Animation clip played while flying in and lifting the train.")]
        private string inClipName = "In";
        [SerializeField, Tooltip("Animation clip played when releasing the train.")]
        private string outClipName = "Out";
        [SerializeField, Min(0.1f), Tooltip("Playback speed multiplier for the grab-in clip.")]
        private float inTimeScale = 2.0f;
        [SerializeField, Min(0.1f), Tooltip("Playback speed multiplier for the release-out clip.")]
        private float outTimeScale = 1.8f;
        [SerializeField, Tooltip("World-space offset from the lifted train centre.")]
        private Vector3 worldOffset = Vector3.zero;
        [SerializeField, Min(0f), Tooltip("Distance to pull the hand toward the orthographic camera so it renders cleanly in front of 3D trains without shifting screen position.")]
        private float cameraPull = 3.5f;
        [SerializeField, Tooltip("Euler offset applied on top of facing the board camera.")]
        private Vector3 rotationOffset = Vector3.zero;
        [SerializeField, Min(0.01f), Tooltip("Uniform local scale applied to the Spine hand root.")]
        private float handScale = 0.13f;
        [SerializeField, Min(0.05f), Tooltip("Fallback cleanup delay if the out clip is missing or does not emit Complete.")]
        private float fallbackOutSeconds = 0.8f;

        private Action<CraneHandVisual> onReleaseFinished;
        private TrackEntry trackedOutEntry;
        private float releaseTimer;

        /// <summary>True once <see cref="Release"/> has been triggered and the out clip is playing.</summary>
        public bool IsReleasing { get; private set; }

        /// <summary>Initializes the Spine rig, aligns it to the target train, starts the grab-in animation, and returns its duration in seconds.</summary>
        public float BeginGrab(Vector3 targetWorldPosition, Camera viewCamera)
        {
            ClearReleaseSubscription();
            IsReleasing = false;
            releaseTimer = 0f;
            onReleaseFinished = null;

            transform.localScale = Vector3.one * handScale;
            Follow(targetWorldPosition, viewCamera);

            const float fallbackInSeconds = 0.5f;
            if (skeletonAnimation == null)
                return fallbackInSeconds;

            skeletonAnimation.Initialize(false);
            var state = skeletonAnimation.AnimationState;
            if (state == null)
                return fallbackInSeconds;

            state.ClearTracks();
            skeletonAnimation.Skeleton?.SetToSetupPose();

            if (!string.IsNullOrEmpty(inClipName) && HasAnimation(inClipName))
            {
                var entry = state.SetAnimation(0, inClipName, false);
                entry.TimeScale = inTimeScale;
                state.Update(0f);
                state.Apply(skeletonAnimation.Skeleton);
                return entry.Animation != null ? entry.Animation.Duration / Mathf.Max(0.1f, inTimeScale) : fallbackInSeconds;
            }

            return fallbackInSeconds;
        }

        /// <summary>Keeps the hand positioned above the lifted train and oriented toward the camera.</summary>
        public void Follow(Vector3 targetWorldPosition, Camera viewCamera)
        {
            var cam = viewCamera != null ? viewCamera : Camera.main;
            var pos = targetWorldPosition + worldOffset;
            if (cam != null)
            {
                pos -= cam.transform.forward * cameraPull;
                transform.rotation = cam.transform.rotation * Quaternion.Euler(rotationOffset);
            }
            transform.position = pos;
        }

        /// <summary>Plays the release animation and invokes <paramref name="onFinished"/> once finished.</summary>
        public void Release(Action<CraneHandVisual> onFinished)
        {
            if (IsReleasing)
                return;

            IsReleasing = true;
            onReleaseFinished = onFinished;
            releaseTimer = fallbackOutSeconds;

            if (skeletonAnimation == null)
            {
                FinishRelease();
                return;
            }

            var state = skeletonAnimation.AnimationState;
            if (state != null && !string.IsNullOrEmpty(outClipName) && HasAnimation(outClipName))
            {
                var entry = state.SetAnimation(0, outClipName, false);
                entry.TimeScale = outTimeScale;
                var duration = entry.Animation != null ? entry.Animation.Duration / Mathf.Max(0.1f, outTimeScale) : fallbackOutSeconds;
                releaseTimer = Mathf.Max(fallbackOutSeconds, duration + 0.1f);
                trackedOutEntry = entry;
                entry.Complete += OnOutEntryComplete;
                return;
            }

            FinishRelease();
        }

        /// <summary>Advances the release countdown cleanly from the owning controller tick.</summary>
        public void TickRelease(float deltaSeconds)
        {
            if (!IsReleasing)
                return;

            releaseTimer -= Mathf.Max(0f, deltaSeconds);
            if (releaseTimer <= 0f)
                FinishRelease();
        }

        private void OnDisable()
        {
            ClearReleaseSubscription();
            onReleaseFinished = null;
            IsReleasing = false;
            releaseTimer = 0f;

            if (skeletonAnimation != null && skeletonAnimation.AnimationState != null)
                skeletonAnimation.AnimationState.ClearTracks();
        }

        private bool HasAnimation(string clipName)
        {
            return skeletonAnimation.Skeleton != null &&
                   skeletonAnimation.Skeleton.Data != null &&
                   skeletonAnimation.Skeleton.Data.FindAnimation(clipName) != null;
        }

        private void OnOutEntryComplete(TrackEntry entry)
        {
            if (entry == trackedOutEntry)
                FinishRelease();
        }

        private void ClearReleaseSubscription()
        {
            if (trackedOutEntry != null)
            {
                trackedOutEntry.Complete -= OnOutEntryComplete;
                trackedOutEntry = null;
            }
        }

        private void FinishRelease()
        {
            if (!IsReleasing)
                return;

            IsReleasing = false;
            ClearReleaseSubscription();
            releaseTimer = 0f;
            var callback = onReleaseFinished;
            onReleaseFinished = null;
            callback?.Invoke(this);
        }
    }
}

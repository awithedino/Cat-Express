using System;
using DG.Tweening;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>
    /// One key and padlock pair: the key rides on the key train, the padlock on the locked train, and the key flies over
    /// to open it. Presentation only; distances are in car lengths.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LockKeyView : MonoBehaviour
    {
        [SerializeField, Tooltip("Holder of the padlock model, at scale 1. The view moves, turns and shrinks it.")]
        private Transform padlock;
        [SerializeField, Tooltip("Holder of the key model, at scale 1. The view moves, turns and shrinks it.")]
        private Transform key;
        [SerializeField, Tooltip("Particle burst spawned where the key meets the padlock.")]
        private GameObject burstPrefab;

        [Header("Placement, in car lengths")]
        [SerializeField, Tooltip("Padlock position above the locked engine.")]
        private Vector3 padlockOffset = new Vector3(0f, 0.95f, 0f);
        [SerializeField, Tooltip("Key position above the key engine.")]
        private Vector3 keyOffset = new Vector3(0f, 0.95f, 0f);
        [SerializeField, Tooltip("Where the key ends its flight, relative to the padlock.")]
        private Vector3 keyholeOffset = new Vector3(0f, 0f, -0.15f);
        [SerializeField, Min(0f), Tooltip("Size of the burst.")]
        private float burstScale = 1f;
        [SerializeField, Min(0.1f), Tooltip("Seconds before the burst object is destroyed. It holds a looping child.")]
        private float burstSeconds = 0.6f;

        [Header("Flight")]
        [SerializeField, Min(0f), Tooltip("How far the key rises before it flies.")]
        private float liftHeight = 0.5f;
        [SerializeField, Min(0.01f), Tooltip("Seconds of the first rise.")]
        private float liftSeconds = 0.2f;
        [SerializeField, Tooltip("Degrees the key turns while it takes off.")]
        private Vector3 takeOffSpin = new Vector3(0f, 360f, 0f);
        [SerializeField, Min(0.01f), Tooltip("Seconds of the take-off turn.")]
        private float spinSeconds = 0.3f;
        [SerializeField, Min(0f), Tooltip("Height of the arc above the straight line to the padlock.")]
        private float arcHeight = 1.2f;
        [SerializeField, Min(0.02f), Tooltip("Seconds of the arc from the take-off point to the padlock.")]
        private float arcSeconds = 0.6f;

        [Header("Opening")]
        [SerializeField, Min(0.01f), Tooltip("Seconds the key rattles in the padlock.")]
        private float rattleSeconds = 0.1f;
        [SerializeField, Tooltip("Strength of the rattle in degrees.")]
        private Vector3 rattleAngles = new Vector3(10f, 0f, 10f);
        [SerializeField, Tooltip("Degrees the padlock tips over around its view axis.")]
        private float tipAngle = 30f;
        [SerializeField, Min(0.01f), Tooltip("Seconds of the padlock tip.")]
        private float tipSeconds = 0.1f;
        [SerializeField, Min(0f), Tooltip("How far key and padlock rise while they vanish.")]
        private float vanishRise = 0.3f;
        [SerializeField, Min(0.01f), Tooltip("Seconds of the vanish.")]
        private float vanishSeconds = 0.15f;

        [Header("Locked tap")]
        [SerializeField, Tooltip("Strength of the padlock jiggle in degrees.")]
        private Vector3 jiggleAngles = new Vector3(0f, 0f, 25f);
        [SerializeField, Min(0.05f), Tooltip("Seconds of the jiggle.")]
        private float jiggleSeconds = 0.35f;

        private Tween flight;
        private Tween jiggle;
        private Quaternion padlockRest;
        private float car = 1f;

        public int LockedTrainId { get; private set; } = -1;

        public int KeyTrainId { get; private set; } = -1;

        /// <summary>True once the pair has started to open; it no longer follows the trains.</summary>
        public bool Opened { get; private set; }

        public void Bind(int lockedTrainId, int keyTrainId, float carLength)
        {
            if (padlock == null || key == null || burstPrefab == null)
                throw new InvalidOperationException("LockKeyView requires padlock, key and burstPrefab.");

            LockedTrainId = lockedTrainId;
            KeyTrainId = keyTrainId;
            car = carLength;
            padlockRest = padlock.localRotation;
            padlock.localScale = Vector3.one * car;
            key.localScale = Vector3.one * car;
        }

        public void Follow(Vector3 lockedEngine, Vector3 keyEngine)
        {
            if (Opened)
                return;

            padlock.position = lockedEngine + padlockOffset * car;
            key.position = keyEngine + keyOffset * car;
        }

        public void Jiggle()
        {
            if (Opened)
                return;

            jiggle?.Kill();
            padlock.localRotation = padlockRest;
            jiggle = padlock.DOPunchRotation(jiggleAngles, jiggleSeconds).SetTarget(this);
        }

        /// <summary>Flies the key to the padlock and breaks both. <paramref name="reachedLock"/> runs when they meet.</summary>
        public void Open(bool animate, Action reachedLock)
        {
            if (Opened)
                return;

            Opened = true;
            jiggle?.Kill();
            padlock.localRotation = padlockRest;
            if (!animate)
            {
                reachedLock?.Invoke();
                Hide();
                return;
            }

            var up = Vector3.up * car;
            var lockSpot = padlock.position;
            var keyhole = lockSpot + keyholeOffset * car;
            var lifted = key.position + up * liftHeight;
            var peak = (lifted + keyhole) * 0.5f + up * arcHeight;
            var arrive = liftSeconds + arcSeconds;
            var half = arcSeconds * 0.5f;
            var keyGone = arrive + rattleSeconds;
            var lockGone = arrive + tipSeconds;

            var sequence = DOTween.Sequence().SetTarget(this);
            sequence.Insert(0f, key.DOMove(lifted, liftSeconds).SetEase(Ease.OutQuad));
            sequence.Insert(0f, key.DOLocalRotate(takeOffSpin, spinSeconds, RotateMode.LocalAxisAdd).SetEase(Ease.InOutSine));
            sequence.Insert(liftSeconds, key.DOMove(peak, half).SetEase(Ease.OutQuad));
            sequence.Insert(liftSeconds + half, key.DOMove(keyhole, half).SetEase(Ease.InQuad));
            sequence.InsertCallback(arrive, () =>
            {
                Burst(keyhole);
                reachedLock?.Invoke();
            });
            sequence.Insert(arrive, key.DOShakeRotation(rattleSeconds, rattleAngles));
            sequence.Insert(arrive, padlock.DOLocalRotate(new Vector3(0f, 0f, tipAngle), tipSeconds, RotateMode.LocalAxisAdd)
                .SetEase(Ease.OutBack));
            sequence.Insert(keyGone, key.DOMove(keyhole + up * vanishRise, vanishSeconds).SetEase(Ease.InBack));
            sequence.Insert(keyGone, key.DOScale(0f, vanishSeconds).SetEase(Ease.InBack));
            sequence.Insert(lockGone, padlock.DOMove(lockSpot + up * vanishRise, vanishSeconds).SetEase(Ease.InBack));
            sequence.Insert(lockGone, padlock.DOScale(0f, vanishSeconds).SetEase(Ease.InBack));
            sequence.OnComplete(Hide);
            flight = sequence;
        }

        /// <summary>Ends the pair at once, for a locked train that leaves before the key arrives.</summary>
        public void SnapOpen()
        {
            Opened = true;
            Kill();
            Hide();
        }

        private void Burst(Vector3 at)
        {
            var burst = Instantiate(burstPrefab, at, burstPrefab.transform.rotation, transform);
            burst.transform.localScale *= burstScale * car;
            Destroy(burst, burstSeconds);
        }

        private void Hide()
        {
            padlock.gameObject.SetActive(false);
            key.gameObject.SetActive(false);
        }

        private void Kill()
        {
            flight?.Kill();
            jiggle?.Kill();
            flight = null;
            jiggle = null;
        }

        private void OnDisable() => Kill();
    }
}

using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Runs the Home train across a track sized to the orthographic menu camera.</summary>
    [DisallowMultipleComponent]
    public sealed class HomeTrainPass : MonoBehaviour
    {
        [SerializeField, Tooltip("MainMenu's orthographic camera, assigned on the scene instance.")]
        private Camera menuCamera;
        [SerializeField, Tooltip("Tilted world stage that contains the track and train.")]
        private Transform stage;
        [SerializeField, Tooltip("Parent of the rail sections with its local Z pointing to screen right.")]
        private Transform track;
        [SerializeField, Tooltip("Straight rail section, facing local positive Z.")]
        private Transform railSection;
        [SerializeField, Tooltip("Moving parent of the engine and both carriages.")]
        private Transform train;
        [SerializeField, Tooltip("Rolling stock in front-to-back order.")]
        private TrainCarView[] cars;
        [SerializeField, ColorUsage(false, true), Tooltip("Paint colours in gameplay coat emblem order.")]
        private Color[] paints;
        [SerializeField, Range(0, 1), Tooltip("Track height from the bottom of the viewport.")]
        private float trackHeight = 0.399f;
        [SerializeField, Min(0.01f), Tooltip("Length of one rail section in stage units.")]
        private float sectionLength = 1f;
        [SerializeField, Min(0.01f), Tooltip("Distance from the train centre needed to hide the whole consist offscreen.")]
        private float trainHalfLength = 2.2f;
        [SerializeField, Min(0.01f), Tooltip("Train movement in stage units per unscaled second.")]
        private float speed = 3.8f;
        [SerializeField, Min(0), Tooltip("Pause between crossings in unscaled seconds.")]
        private float pauseSeconds = 1.5f;

        private float halfWidth;
        private float nextPass;
        private bool waiting;
        private float direction;
        private int lastCoat = -1;
        private Quaternion rightFacing;

        private void Start()
        {
            if (menuCamera == null || !menuCamera.orthographic || stage == null || track == null ||
                railSection == null || train == null || cars == null || cars.Length != 3 ||
                paints == null || paints.Length < 2)
                throw new InvalidOperationException("HomeTrainPass needs its orthographic camera, track, three cars and paint palette.");

            rightFacing = train.localRotation;
        }

        private void OnEnable()
        {
            waiting = true;
            nextPass = Time.unscaledTime;
        }

        private void Update()
        {
            var newHalfWidth = menuCamera.orthographicSize * menuCamera.aspect / stage.lossyScale.x;
            if (!Mathf.Approximately(halfWidth, newHalfWidth))
            {
                halfWidth = newHalfWidth;
                ResizeTrack();
            }

            var cameraTransform = menuCamera.transform;
            var depth = Vector3.Dot(transform.position - cameraTransform.position, cameraTransform.forward);
            stage.position = menuCamera.ViewportToWorldPoint(new Vector3(0.5f, trackHeight, depth));

            if (AppFlow.ReducedMotion)
            {
                if (lastCoat < 0)
                    ChoosePaint();
                SetTrainX(0);
                waiting = true;
                nextPass = Time.unscaledTime;
                return;
            }

            var edge = halfWidth + trainHalfLength;
            if (waiting)
            {
                if (Time.unscaledTime < nextPass)
                {
                    SetTrainX(direction * edge);
                    return;
                }

                direction = UnityEngine.Random.Range(0, 2) == 0 ? -1f : 1f;
                train.localRotation = direction > 0f
                    ? rightFacing
                    : Quaternion.AngleAxis(180f, Vector3.up) * rightFacing;
                ChoosePaint();
                SetTrainX(-direction * edge);
                waiting = false;
                return;
            }

            var position = direction * train.localPosition.x + speed * Time.unscaledDeltaTime;
            SetTrainX(direction * Mathf.Min(position, edge));
            if (position >= edge)
            {
                waiting = true;
                nextPass = Time.unscaledTime + pauseSeconds;
            }
        }

        private void ChoosePaint()
        {
            var coat = UnityEngine.Random.Range(0, lastCoat < 0 ? paints.Length : paints.Length - 1);
            if (lastCoat >= 0 && coat >= lastCoat)
                coat++;

            lastCoat = coat;
            foreach (var car in cars)
                car.SetCoat(coat, paints[coat]);
        }

        private void ResizeTrack()
        {
            var halfSections = Mathf.CeilToInt(halfWidth / sectionLength);
            var count = halfSections * 2 + 1;
            while (track.childCount < count)
                Instantiate(railSection, track, false);

            for (var index = 0; index < track.childCount; index++)
            {
                var section = track.GetChild(index);
                section.localPosition = Vector3.forward * ((index - halfSections) * sectionLength);
                section.gameObject.SetActive(index < count);
            }
        }

        private void SetTrainX(float x)
        {
            var position = train.localPosition;
            position.x = x;
            train.localPosition = position;
        }
    }
}

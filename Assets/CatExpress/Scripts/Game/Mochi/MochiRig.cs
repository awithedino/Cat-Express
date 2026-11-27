using System;
using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Applies Mochi's face, popper scale and confetti cue from the animated Params bone's local position.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiRig : MonoBehaviour
    {
        private const string ExpressionProperty = "_Expression";
        private const float NoBurstTime = -1f;
        private static readonly int ExpressionId = Shader.PropertyToID(ExpressionProperty);

        [SerializeField, Tooltip("The Params bone whose local position stores the prop, face and burst channel values directly.")]
        private Transform paramsBone;
        [SerializeField, Tooltip("Body renderer with the face atlas material.")]
        private Renderer faceRenderer;
        [SerializeField, Tooltip("Popper prop at its authored full size.")]
        private Transform popper;
        [SerializeField, Tooltip("Confetti system triggered when the burst channel reaches zero.")]
        private ParticleSystem confetti;
        [SerializeField, Min(1), Tooltip("Number of horizontal atlas cells. Match the face material's Face Cells.")]
        private int faceCells = 12;
        [SerializeField, Range(0, 2), Tooltip("Popper channel axis: 0 = X, 1 = Y, 2 = Z.")]
        private int popperAxis;
        [SerializeField, Range(0, 2), Tooltip("Expression channel axis: 0 = X, 1 = Y, 2 = Z.")]
        private int expressionAxis = 1;
        [SerializeField, Range(0, 2), Tooltip("Burst time channel axis: 0 = X, 1 = Y, 2 = Z.")]
        private int burstAxis = 2;
        [SerializeField, Tooltip("Negate the selected local position axis for the popper channel.")]
        private bool flipPopper;
        [SerializeField, Tooltip("Negate the selected local position axis for the expression channel.")]
        private bool flipExpression;
        [SerializeField, Tooltip("Negate the selected local position axis for the burst channel.")]
        private bool flipBurst;

        private Vector3 authoredPopperScale;
        private MaterialPropertyBlock faceProperties;
        private float previousBurstTime = NoBurstTime;
        private bool hasAppliedExpression;

        public int CurrentExpression { get; private set; }

        private void Awake()
        {
            RequireReference(paramsBone, nameof(paramsBone));
            RequireReference(faceRenderer, nameof(faceRenderer));
            RequireReference(popper, nameof(popper));
            RequireReference(confetti, nameof(confetti));

            authoredPopperScale = popper.localScale;
            faceProperties = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (faceProperties == null)
                return;

            var channels = paramsBone.localPosition;
            var expression = MochiParams.ExpressionIndex(MochiParams.Component(channels, expressionAxis, flipExpression), faceCells);
            if (!hasAppliedExpression || expression != CurrentExpression)
            {
                faceRenderer.GetPropertyBlock(faceProperties);
                faceProperties.SetFloat(ExpressionId, expression);
                faceRenderer.SetPropertyBlock(faceProperties);
                CurrentExpression = expression;
                hasAppliedExpression = true;
            }

            var popperAmount = MochiParams.PopperScale(MochiParams.Component(channels, popperAxis, flipPopper));
            popper.localScale = authoredPopperScale * popperAmount;

            var burstTime = MochiParams.Component(channels, burstAxis, flipBurst);
            var burstStarted = MochiParams.BurstStarted(previousBurstTime, burstTime);
            if (confetti.gameObject.activeSelf && !burstStarted && !confetti.IsAlive(true))
                confetti.gameObject.SetActive(false);

            popper.gameObject.SetActive(popperAmount > 0f || burstStarted || confetti.gameObject.activeSelf);
            if (burstStarted)
            {
                confetti.gameObject.SetActive(true);
                confetti.Play();
            }

            previousBurstTime = burstTime;
        }

        private void OnDisable() => ResetBurst();

        internal void ResetBurst()
        {
            previousBurstTime = NoBurstTime;
            if (confetti != null && confetti.gameObject.activeSelf)
            {
                confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                confetti.gameObject.SetActive(false);
            }
        }

        private void RequireReference(UnityEngine.Object reference, string field)
        {
            if (reference == null)
                throw new InvalidOperationException($"{nameof(MochiRig)} on {name} requires {field}.");
        }
    }
}

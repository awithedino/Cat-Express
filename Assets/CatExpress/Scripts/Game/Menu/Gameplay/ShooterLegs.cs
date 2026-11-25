using UnityEngine;

namespace SandDrop
{
    /// <summary>Leg pieces on the Walk clip's bones: they stretch and lean while the shooter walks.</summary>
    [DisallowMultipleComponent]
    public sealed class ShooterLegs : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Leg
        {
            [Tooltip("The Leg (knee) bone: its local offset from the thigh bone is the thigh length.")] public Transform lowerBone;
            [Tooltip("The Foot (ankle) bone: its local offset from the knee bone is the shin length.")] public Transform footBone;
            [Tooltip("Thigh cylinder (a child of the thigh bone; its local scale y is the length).")] public Transform thigh;
            [Tooltip("Shin cylinder (a child of the knee bone; its local scale y is the length).")] public Transform shin;
        }

        [Tooltip("The model's skeleton root (character_animations): raised by the extra leg length and leaned forward while walking.")]
        [SerializeField] Transform character;
        [SerializeField] Animator animator;
        [SerializeField] Leg[] legs = new Leg[2];
        [Tooltip("Every piece of both legs (colour, visibility and the box-bottom clip are applied to these).")]
        [SerializeField] Renderer[] pieces;

        [Header("Look (hand-adjustable)")]
        [Tooltip("How long the legs are while walking, as a multiple of the clip's own legs (1 = unchanged). The knee and ankle bones move apart and the character rises by the extra, so the feet stay on the floor.")]
        [Range(1f, 2.5f)] [SerializeField] float legLength = 1.2f;
        [Tooltip("How far the whole character leans forward while walking (degrees).")]
        [Range(0f, 30f)] [SerializeField] float leanDegrees = 10f;
        [Tooltip("Seconds the legs take to grow and the lean to build up (and to go back when the shooter sits).")]
        [Min(0.01f)] [SerializeField] float blendTime = 0.12f;
        [Tooltip("Multiplies the walk animation's own speed while walking (the controller's Walk state already plays at 2, so 1.5 makes a 0.29 s step cycle). 1 = unchanged.")]
        [Min(0.1f)] [SerializeField] float walkAnimatorSpeed = 1.5f;

        const float NoMeshCut = 100000f;          // the legs shader's mesh-axis cut (made for the old boot mesh) must keep everything of these pieces
        static readonly int BoxBottomId = Shader.PropertyToID("_BoxBottomY"), LegCutId = Shader.PropertyToID("_LegCut");

        Vector3[] _restLower, _restFoot, _restThigh, _restShin;
        Vector3 _restCharacterPosition;
        Quaternion _restCharacterRotation;
        float _span;                     // thigh + shin length in the parent space of the character, for the raise
        float _weight, _target;
        bool _ready;
        MaterialPropertyBlock _block;

        void Awake() => Cache();

        void Cache()
        {
            if (_ready || character == null || legs == null) return;
            int n = legs.Length;
            _restLower = new Vector3[n]; _restFoot = new Vector3[n]; _restThigh = new Vector3[n]; _restShin = new Vector3[n];
            _span = 0f;
            for (int i = 0; i < n; i++)
            {
                var leg = legs[i];
                if (leg == null || leg.lowerBone == null || leg.footBone == null) continue;
                _restLower[i] = leg.lowerBone.localPosition;
                _restFoot[i] = leg.footBone.localPosition;
                if (leg.thigh != null) _restThigh[i] = leg.thigh.localScale;
                if (leg.shin != null) _restShin[i] = leg.shin.localScale;
                _span = Mathf.Max(_span, (_restLower[i].magnitude + _restFoot[i].magnitude) * character.localScale.y);
            }
            _restCharacterPosition = character.localPosition;
            _restCharacterRotation = character.localRotation;
            _ready = true;
        }

        public void ResetView()
        {
            Cache();
            _target = _weight = 0f;
            Apply();
            if (animator != null) animator.speed = 1f;
        }

        public void SetWalking(bool walking)
        {
            _target = walking ? 1f : 0f;
            if (animator != null) animator.speed = walking ? walkAnimatorSpeed : 1f;
        }

        public void SetVisible(bool visible)
        {
            if (pieces == null) return;
            foreach (var r in pieces) if (r != null) r.enabled = visible;
        }

        public void SetMaterial(Material material)
        {
            if (pieces == null || material == null) return;
            foreach (var r in pieces) if (r != null) r.sharedMaterial = material;
        }

        /// <summary>World height of the glass box bottom: legs above it are not drawn (they would show through the sand).</summary>
        public void SetBoxBottom(float worldY)
        {
            if (pieces == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (var r in pieces)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(BoxBottomId, worldY);
                _block.SetFloat(LegCutId, NoMeshCut);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>Called by ShooterView every LateUpdate, after the animator.</summary>
        public void Tick(float deltaTime)
        {
            if (!_ready) Cache();
            if (!_ready) return;
            if (_weight == 0f && _target == 0f && _applied == 0f) return;       // sitting and already at rest
            // While the weight is above 0 this runs every frame: the animator rewrites the leg bones' offsets from the clip each frame, so the stretch is applied again on top.
            _weight = Mathf.MoveTowards(_weight, _target, deltaTime / Mathf.Max(0.01f, blendTime));
            Apply();
        }

        float _applied = -1f;

        void Apply()
        {
            _applied = _weight;
            float k = Mathf.Lerp(1f, legLength, Mathf.SmoothStep(0f, 1f, _weight));
            for (int i = 0; i < legs.Length; i++)
            {
                var leg = legs[i];
                if (leg == null || leg.lowerBone == null || leg.footBone == null) continue;
                leg.lowerBone.localPosition = _restLower[i] * k;
                leg.footBone.localPosition = _restFoot[i] * k;
                if (leg.thigh != null) leg.thigh.localScale = new Vector3(_restThigh[i].x, _restThigh[i].y * k, _restThigh[i].z);
                if (leg.shin != null) leg.shin.localScale = new Vector3(_restShin[i].x, _restShin[i].y * k, _restShin[i].z);
            }
            float eased = Mathf.SmoothStep(0f, 1f, _weight);
            character.localPosition = _restCharacterPosition + Vector3.up * ((k - 1f) * _span);
            character.localRotation = _restCharacterRotation * Quaternion.Euler(leanDegrees * eased, 0f, 0f);
        }
    }
}

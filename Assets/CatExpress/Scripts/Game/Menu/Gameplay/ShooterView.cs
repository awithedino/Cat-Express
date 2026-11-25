using DG.Tweening;
using SandDrop.Sim;
using TMPro;
using UnityEngine;

namespace SandDrop
{
    /// <summary>One shooter on screen: coloured model, shots-left number and state looks; pure presentation.</summary>
    public sealed class ShooterView : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] SkinnedMeshRenderer outline;
        [SerializeField] Animator animator;
        [SerializeField] Transform bulletSpawn;
        [SerializeField] TextMeshPro numberLabel;
        [SerializeField] MeshRenderer icePanel;
        [Tooltip("The melting ice block. When wired it replaces the flat ice panel.")]
        [SerializeField] FrozenView frozenView;
        [Tooltip("The little Z letters a sleeping half puffs (Half shooters). Optional.")]
        [SerializeField] SleepingZzz zzz;
        [Tooltip("The model's root (Visual). A half turns it by Half Body Yaw while it is a wedge, so the flat face with the number looks at the camera; the turn goes back to 0 as the wedge fills out to a cube.")]
        [SerializeField] Transform halfPivot;
        [SerializeField] float halfBodyYaw = -90f;
        [Tooltip("Body scale while ammo is above 2/3, above 1/3, and below.")]
        [SerializeField] float[] visualScaleValues = { 1f, 0.9f, 0.85f };
        [SerializeField] float baseScale = 0.8f;

        [Header("Glass and sand")]
        [Tooltip("A skinned copy of the glass shell, drawn with the sand material and cut at the sand level. Optional: without it the shooter shows no sand.")]
        [SerializeField] SkinnedMeshRenderer sandFill;
        [Tooltip("How far the sand surface tilts per unit of speed while the shooter moves (a slope, so 0.1 at speed 5 is a slope of 0.5). 0 switches the slosh off.")]
        [Min(0f)] [SerializeField] float sandSlosh = 0.08f;
        [Tooltip("The largest slope the slosh may reach.")]
        [Range(0f, 1f)] [SerializeField] float sandSloshMax = 0.45f;
        [Tooltip("Seconds the sand takes to follow the movement and to settle again.")]
        [Min(0.02f)] [SerializeField] float sandSloshSettle = 0.15f;
        [Tooltip("The ripple every shot kicks across the sand surface: its height in box units (0 switches it off) and how many seconds it takes to die down.")]
        [Min(0f)] [SerializeField] float sandWobble = 0.04f;
        [Min(0.05f)] [SerializeField] float sandWobbleDecay = 0.4f;
        [Tooltip("How far the legs may reach up into the glass box, in box heights (0 = they show only below the box; raise it to let the feet poke into it).")]
        [SerializeField] float legTuck = 0f;
        [Tooltip("The legs (thigh, knee, shin, foot pieces on the walk clip's leg bones): they grow and the character leans while walking. Optional: without it the old boot mesh in Body is used.")]
        [SerializeField] ShooterLegs legs;

        [Header("Secret")]
        [Tooltip("A cube with the question-mark texture that replaces the body, number and outline while a secret shooter has not reached the front. Optional: without it the shooter turns the hidden colour and shows \"?\".")]
        [SerializeField] GameObject secretMask;

        [Header("Tappable rim")]
        [Tooltip("The thick black rim: a copy of the body mesh drawn with two materials, a stencil mask of the body and a fill inflated along the normals that only shows outside the mask (the Flow-Blast box outline). Switched on only for a shooter that can be tapped now.")]
        [SerializeField] GameObject frontOutline;

        static readonly int WalkTrigger = Animator.StringToHash("Walk");
        static readonly int IdleTrigger = Animator.StringToHash("Idle");

        ShooterSkin _skin;
        int _divider = 1;
        Tween _moveTween;
        Sequence _exitSequence;
        float _exitPopTime;
        bool _hasWalk, _hasIdle;
        bool _sleeping;
        int _ammoCapacity;          // the ammo the body scale is measured against (the shooter's own ammo, or the merged total)
        Tween _halfTween, _countTween;
        Tween _gripTween;
        Vector3 _gripRest;
        bool _gripped;
        float _dim = 1f;
        Color _sandTint = UnityEngine.Color.white;
        bool _hasSandTint;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly int FillId = Shader.PropertyToID("_Fill"), TiltXId = Shader.PropertyToID("_TiltX"), TiltZId = Shader.PropertyToID("_TiltZ");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble"), SeedId = Shader.PropertyToID("_Seed");
        static readonly int BoxBottomId = Shader.PropertyToID("_BoxBottomY");
        MaterialPropertyBlock _sandBlock, _legBlock;
        Tween _sandTween;
        float _sandLevel = 1f, _tiltX, _tiltZ, _wobble, _seed;
        Vector3 _lastPosition;
        int _skipSloshFrames;
        bool _pendingWalk;

        public int Lane { get; private set; }
        public int Index { get; private set; }
        public ColorType Color { get; private set; }
        public bool IsStashed { get; set; }
        public Transform BulletSpawn => bulletSpawn != null ? bulletSpawn : transform;
        public ShooterData Data { get; private set; }
        /// <summary>Ammo not yet shot as presented; the sim has already spent it.</summary>
        public int AmmoLeft { get; set; }

        void Awake()
        {
            if (animator != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == WalkTrigger) _hasWalk = true;
                    if (p.nameHash == IdleTrigger) _hasIdle = true;
                }
            }
        }

        public void Initialize(ShooterSkin skin, ShooterData data, int lane, int index, int uiDivider)
        {
            _moveTween?.Kill();
            DOTween.Kill(this);
            transform.DOKill();
            _exitSequence = null;
            _hidden = false; _frozen = false; IsStashed = false;
            _gripped = false; _dim = 1f;
            if (_hasSandTint && sandFill != null) { sandFill.SetPropertyBlock(null); _sandBlock?.Clear(); }      // a pooled shooter must not keep the pick-mode tint
            _hasSandTint = false;
            if (secretMask != null) secretMask.SetActive(false);
            _sandTween?.Kill();
            _pendingWalk = false;
            _tiltX = _tiltZ = _wobble = 0f;
            _seed = Random.value * 6.2831f;      // the slow unevenness of the sand surface is different for every shooter, but fixed for its life
            _skipSloshFrames = 3;          // the pool teleports it into place right after this: that is not movement
            SetBodyVisible(true);
            if (numberLabel != null) { numberLabel.color = UnityEngine.Color.white; numberLabel.gameObject.SetActive(true); }
            if (animator != null)
            {
                if (_hasWalk) animator.ResetTrigger(WalkTrigger);
                if (_hasIdle) { animator.ResetTrigger(IdleTrigger); animator.Play(IdleTrigger, 0, 0f); }
            }
            if (legs != null) legs.ResetView();
            _skin = skin; Data = data; Lane = lane; Index = index; Color = data.ColorType;
            _divider = Mathf.Max(1, uiDivider);
            AmmoLeft = data.AmmoCount;
            name = $"Shooter L{lane} #{index} {data.ColorType}";
            transform.localScale = Vector3.one * baseScale;
            _ammoCapacity = data.AmmoCount;
            _sleeping = false;
            _halfTween?.Kill(); _countTween?.Kill();
            if (zzz != null) zzz.ResetView();
            SetHalfShape(data.IsHalf ? 100f : 0f);
            SetAmmo(data.AmmoCount);
            ApplyColor(data.ColorType);
            if (icePanel != null) icePanel.gameObject.SetActive(false);
            if (frozenView != null) frozenView.ResetView();
            SetRim(false);
        }

        void ApplyColor(ColorType type)
        {
            if (!_skin.TryGet(type, out var e)) return;
            // Glass box: the shell is shared clear glass, the colour is the sand inside, the character mesh only supplies the legs.
            var legMaterial = e.legs != null ? e.legs : e.body;
            if (body != null) body.sharedMaterial = legMaterial;
            if (legs != null) legs.SetMaterial(legMaterial);
            if (outline != null) outline.sharedMaterial = _skin.Glass != null ? _skin.Glass : e.outline;
            if (sandFill != null && e.sand != null) sandFill.sharedMaterial = e.sand;
        }

        void SetBodyVisible(bool visible)
        {
            if (body != null) body.enabled = visible;
            if (legs != null) legs.SetVisible(visible);
            if (outline != null) outline.enabled = visible;
            if (sandFill != null) sandFill.enabled = visible;
        }

        void SetSandLevel(float level)
        {
            _sandLevel = level;
            ApplySand();
        }

        void ApplySand()
        {
            if (sandFill == null) return;
            if (_sandBlock == null) _sandBlock = new MaterialPropertyBlock();
            sandFill.GetPropertyBlock(_sandBlock);
            _sandBlock.SetFloat(FillId, _sandLevel);
            _sandBlock.SetFloat(TiltXId, _tiltX);
            _sandBlock.SetFloat(TiltZId, _tiltZ);
            _sandBlock.SetFloat(WobbleId, _wobble * sandWobble);
            _sandBlock.SetFloat(SeedId, _seed);
            if (_hasSandTint) _sandBlock.SetColor(BaseColorId, _sandTint);
            sandFill.SetPropertyBlock(_sandBlock);
        }

        // The legs belong under the glass box: everything of them that is above the bottom of the box (their knees tuck up inside it while sitting) would
        // show through the sand and the glass, so the legs shader keeps only what is below this world height.
        void UpdateLegs()
        {
            if (sandFill.sharedMesh == null) return;
            var box = sandFill.transform;
            float scale = box.lossyScale.y;
            float bottom = box.position.y - sandFill.sharedMesh.bounds.extents.y * scale + legTuck * scale;
            if (legs != null) legs.SetBoxBottom(bottom);
            if (body == null || !body.enabled) return;
            if (_legBlock == null) _legBlock = new MaterialPropertyBlock();
            body.GetPropertyBlock(_legBlock);
            _legBlock.SetFloat(BoxBottomId, bottom);
            body.SetPropertyBlock(_legBlock);
        }

        // The sand surface stays level in the world, so a moving shooter makes it slope against the movement and settle when it stops.
        void LateUpdate()
        {
            if (legs != null) legs.Tick(Time.deltaTime);      // before anything reads the box position: the legs raise the character
            if (sandFill == null || !sandFill.enabled) return;
            UpdateLegs();
            var position = transform.position;
            if (_skipSloshFrames > 0) { _skipSloshFrames--; _lastPosition = position; return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var velocity = (position - _lastPosition) / dt;
            _lastPosition = position;
            float k = sandSlosh <= 0f ? 0f : sandSlosh;
            float targetX = Mathf.Clamp(-velocity.x * k, -sandSloshMax, sandSloshMax), targetZ = Mathf.Clamp(-velocity.z * k, -sandSloshMax, sandSloshMax);
            float follow = 1f - Mathf.Exp(-dt / sandSloshSettle);
            float x = Mathf.Lerp(_tiltX, targetX, follow), z = Mathf.Lerp(_tiltZ, targetZ, follow);
            if (Mathf.Abs(x) < 1e-3f && Mathf.Abs(targetX) < 1e-3f) x = 0f;      // settled: snap to level and stop writing the block
            if (Mathf.Abs(z) < 1e-3f && Mathf.Abs(targetZ) < 1e-3f) z = 0f;
            float wobble = _wobble;
            if (wobble > 0f) { wobble *= Mathf.Exp(-dt / sandWobbleDecay); if (wobble < 0.01f) wobble = 0f; }
            if (x == _tiltX && z == _tiltZ && wobble == _wobble) return;
            _tiltX = x; _tiltZ = z; _wobble = wobble;
            ApplySand();
        }

        /// <summary>Gives a tappable shooter the thick black rim; other shooters have none.</summary>
        public void SetRim(bool tappable)
        {
            if (frontOutline != null && frontOutline.activeSelf != tappable) frontOutline.SetActive(tappable);
        }

        /// <summary>The Select Any pick mode greys out a shooter that cannot be picked: the sand and the number go darker (feel.pickDimBrightness).</summary>
        public void SetDimmed(bool dimmed, FeelConfig feel)
        {
            float brightness = dimmed ? (feel != null ? feel.pickDimBrightness : 0.45f) : 1f;
            if (Mathf.Approximately(brightness, _dim)) return;
            _dim = brightness;
            if (sandFill != null && sandFill.sharedMaterial != null && sandFill.sharedMaterial.HasProperty(BaseColorId))
            {
                var baseColor = sandFill.sharedMaterial.GetColor(BaseColorId);
                _sandTint = new Color(baseColor.r * brightness, baseColor.g * brightness, baseColor.b * brightness, baseColor.a);
                _hasSandTint = true;
                ApplySand();
            }
            if (numberLabel != null) numberLabel.color = new Color(brightness, brightness, brightness, 1f);
        }

        /// <summary>Label text: shots left = ammo / uiDivider, rounded up.</summary>
        public string ShotsLabel(int ammoLeft) => ((ammoLeft + _divider - 1) / _divider).ToString();

        /// <summary>Updates the number and body scale; with feel the sand drains over sandDrainTime, without it jumps.</summary>
        public void SetAmmo(int ammoLeft, FeelConfig feel = null)
        {
            float level = _ammoCapacity <= 0 ? 1f : Mathf.Clamp01(ammoLeft / (float)_ammoCapacity);
            _sandTween?.Kill();
            if (feel == null || sandFill == null || !sandFill.enabled) SetSandLevel(level);
            else
            {
                if (level < _sandLevel) _wobble = 1f;      // a shot kicks a ripple across the surface
                _sandTween = DOVirtual.Float(_sandLevel, level, feel.sandDrainTime, SetSandLevel).SetEase(Ease.Linear).SetTarget(this);
            }
            _realLabel = ShotsLabel(ammoLeft);
            if (numberLabel != null && !_hidden && !_frozen) numberLabel.text = _realLabel;
            float ratio = _ammoCapacity <= 0 ? 1f : (float)ammoLeft / _ammoCapacity;
            float k = ratio > 2f / 3f ? visualScaleValues[0] : ratio > 1f / 3f ? visualScaleValues[1] : visualScaleValues[2];
            transform.localScale = Vector3.one * (baseScale * k);
        }

        bool _hidden, _frozen;
        string _realLabel = "";

        public bool IsHidden => _hidden;

        public void HideNumber()
        {
            if (numberLabel != null) numberLabel.gameObject.SetActive(false);
        }

        /// <summary>Secret shooters show a "?" cube until they reach the front (a "?" label when no mask prefab is wired).</summary>
        public void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            if (secretMask != null)
            {
                secretMask.SetActive(hidden);
                SetBodyVisible(!hidden);
                RefreshNumberVisible();
                if (hidden && frontOutline != null) frontOutline.SetActive(false);
                return;
            }
            ApplyColor(hidden ? _skin.HiddenColor : Color);
            if (numberLabel != null) numberLabel.text = hidden ? "?" : _realLabel;
        }

        /// <summary>The "?" cube turns into the real shooter with a scale punch (the caller adds the dust puff).</summary>
        public void PlayReveal(FeelConfig feel)
        {
            float punch = feel != null ? feel.secretRevealPunch : 0.25f, time = feel != null ? feel.secretRevealDuration : 0.25f;
            transform.DOKill(true);
            transform.DOPunchScale(transform.localScale * punch, time, 1, 0f).SetTarget(this);
        }

        /// <summary>Sits the shooter in ice that shows the taps left; its own number is hidden until it thaws.</summary>
        public void SetFrozen(int tapsLeft, FeelConfig feel = null, PuffFx fx = null)
        {
            bool frozen = tapsLeft > 0;
            _frozen = frozen;
            if (frozenView != null)
            {
                frozenView.Show(tapsLeft, Data != null ? Mathf.Max(Data.FreezeCount, tapsLeft) : tapsLeft, feel, fx);
                if (icePanel != null) icePanel.gameObject.SetActive(false);
            }
            else if (icePanel != null) icePanel.gameObject.SetActive(frozen);
            if (numberLabel != null && !_hidden)
            {
                if (frozenView == null && frozen) numberLabel.text = tapsLeft.ToString();      // the old flat panel has no number of its own
                else if (!frozen) numberLabel.text = _realLabel;
            }
            RefreshNumberVisible();
        }

        void RefreshNumberVisible()
        {
            if (numberLabel == null) return;
            bool show = !(_frozen && frozenView != null) && !(secretMask != null && _hidden);
            if (numberLabel.gameObject.activeSelf != show) numberLabel.gameObject.SetActive(show);
        }

        public bool IsSleeping => _sleeping;

        void SetHalfShape(float weight)
        {
            if (halfPivot != null) halfPivot.localRotation = Quaternion.Euler(0f, halfBodyYaw * Mathf.Clamp01(weight / 100f), 0f);
            SetShape(body, weight);
            SetShape(outline, weight);
            SetShape(sandFill, weight);
            if (frontOutline != null) SetShape(frontOutline.GetComponent<SkinnedMeshRenderer>(), weight);
        }

        static void SetShape(SkinnedMeshRenderer renderer, float weight)
        {
            if (renderer == null || renderer.sharedMesh == null) return;
            var mesh = renderer.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
                if (mesh.GetBlendShapeName(i).EndsWith("Half")) { renderer.SetBlendShapeWeight(i, weight); return; }
        }

        /// <summary>A half landed in the stash: it sleeps (Z letters) until a partner merges in.</summary>
        public void StartSleeping(FeelConfig feel)
        {
            if (Data == null || !Data.IsHalf) return;
            _sleeping = true;
            if (zzz != null) zzz.Play(feel);
        }

        /// <summary>The merge: the wedge turns into a cube and the number counts up to the total; the caller plays the splat.</summary>
        public void Wake(int totalAmmo, FeelConfig feel)
        {
            _sleeping = false;
            if (zzz != null) zzz.Stop();
            float time = feel != null ? feel.mergeImpactDuration : 0.2f, count = feel != null ? feel.mergeCountUp : 0.6f;
            var stretch = feel != null ? feel.mergeImpactStretch : new Vector2(0.88f, 1.18f);

            int from = int.Parse(ShotsLabel(AmmoLeft)), to = int.Parse(ShotsLabel(totalAmmo));
            AmmoLeft = totalAmmo;
            _ammoCapacity = Mathf.Max(_ammoCapacity, totalAmmo);
            _realLabel = ShotsLabel(totalAmmo);
            var rest = Vector3.one * (baseScale * visualScaleValues[0]);
            transform.localScale = new Vector3(rest.x * stretch.x, rest.y * stretch.y, rest.z * stretch.x);
            transform.DOScale(rest, time).SetEase(Ease.OutBack).SetTarget(this);

            _halfTween?.Kill();
            _halfTween = DOVirtual.Float(100f, 0f, time, SetHalfShape).SetEase(Ease.OutCubic).SetTarget(this);
            _countTween?.Kill();
            if (numberLabel != null && !_hidden && !_frozen)
            {
                if (from == to) numberLabel.text = _realLabel;
                else _countTween = DOVirtual.Float(from, to, count, v => { if (numberLabel != null) numberLabel.text = Mathf.RoundToInt(v).ToString(); })
                    .SetEase(Ease.OutCubic).SetTarget(this).OnComplete(() => { if (numberLabel != null) numberLabel.text = _realLabel; });
            }
        }

        /// <summary>The second half drops into the sleeper's slot and is gone; the caller pools it when this completes.</summary>
        public Tween MergeInto(Vector3 slotPosition, FeelConfig feel)
        {
            _moveTween?.Kill();
            EndGrip();
            float drop = feel != null ? feel.landDropDuration : 0.1f;
            var seq = DOTween.Sequence();
            seq.Append(transform.DOMove(slotPosition, drop).SetEase(Ease.InQuad));
            seq.Join(transform.DOScale(transform.localScale * 0.6f, drop).SetEase(Ease.InQuad));
            _moveTween = seq.SetTarget(this);
            return _moveTween;
        }

        public void SetWalking(bool walking)
        {
            if (legs != null) legs.SetWalking(walking);
            if (animator == null) return;
            if (walking && _hasWalk) animator.SetTrigger(WalkTrigger);
            else if (!walking && _hasIdle) animator.SetTrigger(IdleTrigger);
        }

        /// <summary>Moves to a world position, with an optional arc hop; returns the tween.</summary>
        public Tween MoveTo(Vector3 target, float duration, float delay = 0f, Ease ease = Ease.OutCubic, float arcHeight = 0f)
        {
            _moveTween?.Kill();
            Tween t;
            if (arcHeight > 0f)
            {
                var start = transform.position;
                t = DOVirtual.Float(0f, 1f, duration, v =>
                {
                    var p = Vector3.LerpUnclamped(start, target, v);
                    p.y += Mathf.Sin(v * Mathf.PI) * arcHeight;
                    transform.position = p;
                }).SetEase(ease);
            }
            else
            {
                t = transform.DOMove(target, duration).SetEase(ease);
            }
            _moveTween = t.SetDelay(delay).SetTarget(this);
            return _moveTween;
        }

        /// <summary>Select Any: the hand grips the shooter, which swells (squeezed) after a short delay until the hold ends.</summary>
        public void GripSwell(FeelConfig feel)
        {
            EndGrip();
            _gripRest = transform.localScale;
            _gripped = true;
            float up = feel != null ? feel.grabScaleUp : 1.5f, delay = feel != null ? feel.grabScaleDelay : 0.85f, hold = feel != null ? feel.grabHold : 1.333f;
            if (up <= 1f) return;
            _gripTween = transform.DOScale(_gripRest * up, Mathf.Max(0.05f, hold - delay)).SetDelay(delay).SetEase(Ease.OutQuad).SetTarget(this);
        }

        void GripRelease(FeelConfig feel)
        {
            if (!_gripped) return;
            _gripTween?.Kill();
            _gripTween = transform.DOScale(_gripRest, feel != null ? feel.grabScaleBackSeconds : 0.1f).SetEase(Ease.InQuad).SetTarget(this).OnComplete(() => _gripped = false);
        }

        /// <summary>Puts the size back at once (the shooter lands, merges or is pooled while still swollen).</summary>
        void EndGrip()
        {
            _gripTween?.Kill();
            if (_gripped) transform.localScale = _gripRest;
            _gripped = false;
        }

        /// <summary>Leaves the lane for a stash slot (dip, then arc); the Land cue snaps it there if it is still waiting. A grabbed shooter is carried: slower, higher, no dip.</summary>
        public Tween DepartTo(Vector3 target, FeelConfig feel, bool grabbed = false)
        {
            _moveTween?.Kill();
            var from = transform.position;
            if (grabbed)
            {
                float carry = feel != null ? feel.grabCarry : 1f, height = feel != null ? feel.grabArcHeight : 2f;
                var carrySeq = DOTween.Sequence();
                carrySeq.Append(DOVirtual.Float(0f, 1f, carry, v =>
                {
                    var p = Vector3.LerpUnclamped(from, target, v);
                    p.y += Mathf.Sin(v * Mathf.PI) * height;
                    transform.position = p;
                }).SetEase(Ease.InOutSine));
                float back = feel != null ? feel.grabScaleBackSeconds : 0.1f;
                carrySeq.InsertCallback(Mathf.Max(0f, carry - back), () => GripRelease(feel));
                _moveTween = carrySeq.SetTarget(this);
                return _moveTween;
            }
            float dip = feel != null ? feel.anticipationDip : 0.12f, dipTime = feel != null ? feel.anticipationDuration : 0.06f;
            float walk = Mathf.Max(0.05f, (feel != null ? feel.walk : 0.35f) - dipTime), arc = feel != null ? feel.arcHeight : 0.6f;
            var dipped = from + Vector3.down * dip;
            var seq = DOTween.Sequence();
            seq.Append(transform.DOMove(dipped, dipTime).SetEase(Ease.OutQuad));
            seq.Append(DOVirtual.Float(0f, 1f, walk, v =>
            {
                var p = Vector3.LerpUnclamped(dipped, target, v);
                p.y += Mathf.Sin(v * Mathf.PI) * arc;
                transform.position = p;
            }).SetEase(Ease.InOutSine));
            _moveTween = seq.SetTarget(this);
            return _moveTween;
        }

        /// <summary>Arrives in a slot: snaps there, squashes and settles; onTouchdown fires when it touches the pad.</summary>
        public void Land(Vector3 slotPosition, FeelConfig feel, System.Action onTouchdown = null)
        {
            _moveTween?.Kill();
            EndGrip();
            float drop = feel != null ? feel.landDropDuration : 0.1f;
            if (drop > 0f && (transform.position - slotPosition).sqrMagnitude > 0.0025f)
            {
                // Not there yet (hovering above a slot that was busy, or the landing came before the walk ended): drop in instead of jumping.
                _moveTween = transform.DOMove(slotPosition, drop).SetEase(Ease.InQuad).SetTarget(this).OnComplete(() => Squash(feel, onTouchdown));
                return;
            }
            transform.position = slotPosition;
            Squash(feel, onTouchdown);
        }

        void Squash(FeelConfig feel, System.Action onTouchdown)
        {
            onTouchdown?.Invoke();
            var rest = transform.localScale;
            var squash = feel != null ? feel.landSquash : new Vector2(0.9f, 1.1f);
            transform.localScale = new Vector3(rest.x * squash.x, rest.y * squash.y, rest.z * squash.x);
            transform.DOScale(rest, feel != null ? feel.landSquashDuration : 0.12f).SetEase(Ease.OutBack).SetTarget(this);
        }

        public void Deactivate()
        {
            _moveTween?.Kill();
            DOTween.Kill(this);
            transform.DOKill();
            gameObject.SetActive(false);
        }

        public void Punch(FeelConfig feel)
        {
            float k = feel != null ? feel.pressPunchScale - 1f : 0.12f;
            transform.DOKill(true);
            transform.DOPunchScale(transform.localScale * k, feel != null ? feel.pressPunchDuration : 0.09f, 1, 0f).SetTarget(this);
        }

        public void PopIn(float duration = 0.2f)
        {
            var rest = transform.localScale;
            transform.localScale = Vector3.zero;
            transform.DOScale(rest, duration).SetEase(Ease.OutBack).SetTarget(this);
        }

        /// <summary>The empty shooter runs off screen to targetX on popped-out legs; the caller pools it afterwards.</summary>
        public Tween RunOff(float targetX, FeelConfig feel)
        {
            _moveTween?.Kill();
            DOTween.Kill(this);
            _sandTween = null;
            SetSandLevel(0f);               // the last shot's drain was just cut short: the box is empty now
            if (numberLabel != null) numberLabel.gameObject.SetActive(false);

            float stepOut = feel != null ? feel.exitStepOut : 1.5f;
            float pop = feel != null ? feel.exitPopDuration : 0.18f, speed = Mathf.Max(0.5f, feel != null ? feel.exitRunSpeed : 9f);
            float hold = feel != null && sandFill != null ? feel.sandEmptyHold : 0f;     // the empty glass box is seen for a moment before the legs pop out
            float dir = targetX >= transform.position.x ? 1f : -1f;
            float run = Mathf.Abs(targetX - transform.position.x) / speed;
            var rest = transform.localScale;

            var seq = DOTween.Sequence();
            if (hold > 0f)
            {
                _pendingWalk = true;
                seq.AppendInterval(hold);
                seq.AppendCallback(StartWalking);
            }
            else SetWalking(true);
            seq.Append(transform.DOScale(new Vector3(rest.x * 0.92f, rest.y * 1.18f, rest.z * 0.92f), pop * 0.5f).SetEase(Ease.OutQuad));
            seq.Join(transform.DORotate(new Vector3(0f, 180f - dir * 90f, 0f), pop).SetEase(Ease.OutBack));
            seq.Join(transform.DOMoveZ(transform.position.z - stepOut, pop).SetEase(Ease.OutQuad));
            seq.Append(transform.DOScale(rest, pop * 0.5f).SetEase(Ease.OutBack));
            seq.Append(transform.DOMoveX(targetX, run).SetEase(Ease.InSine));
            _exitSequence = seq;
            _exitPopTime = hold + pop;
            _moveTween = seq.SetTarget(this);
            return _moveTween;
        }

        void StartWalking()
        {
            if (!_pendingWalk) return;
            _pendingWalk = false;
            SetWalking(true);
        }

        /// <summary>Jumps a runner still popping its legs out to the end of that phase, so a landing never overlaps it.</summary>
        public void FinishPop()
        {
            StartWalking();
            if (_exitSequence != null && _exitSequence.IsActive() && _exitSequence.Elapsed() < _exitPopTime) _exitSequence.Goto(_exitPopTime, true);
        }

        public void Shake(FeelConfig feel)
        {
            transform.DOKill(true);
            DOTween.Kill(this, true);
            transform.DOShakePosition(feel.invalidShakeDuration, new Vector3(feel.invalidShakeStrength, 0f, 0f), 18, 0f, false, true).SetTarget(this);
        }

        public void Shake()
        {
            transform.DOKill(true);
            transform.DOShakePosition(0.3f, new Vector3(0.18f, 0f, 0f), 18, 0f, false, true).SetTarget(this);
        }

        public void Retire(float duration)
        {
            _moveTween?.Kill();
            transform.DOScale(0f, duration).SetEase(Ease.InBack).SetTarget(this).OnComplete(() => Destroy(gameObject));
        }

        void OnDestroy()
        {
            _moveTween?.Kill();
            transform.DOKill();
        }
    }
}

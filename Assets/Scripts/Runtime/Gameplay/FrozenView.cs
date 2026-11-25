using DG.Tweening;
using TMPro;
using UnityEngine;

namespace SandDrop
{
    /// <summary>The ice around a frozen shooter: melts one step per presented departure and shatters at 0.</summary>
    public sealed class FrozenView : MonoBehaviour
    {
        [Tooltip("The skinned ice block (Models/IceCube). Its first blend shape runs from a full block (0) to almost nothing (100).")]
        [SerializeField] SkinnedMeshRenderer ice;
        [Tooltip("The slabs that fly apart when the ice breaks (Models/IceShards). Optional.")]
        [SerializeField] Transform shards;
        [Tooltip("The splash on the floor under the block; it starts small and grows with every count. Optional.")]
        [SerializeField] Transform puddle;
        [Tooltip("Where the flakes come from (the middle of the block).")]
        [SerializeField] Transform burstPoint;
        [Tooltip("The number of taps left, written on the ice. Optional.")]
        [SerializeField] TextMeshPro count;

        const float MaxWeight = 100f;

        bool _shown;
        int _initial, _remaining;
        float _melt;
        Vector3 _iceScale = Vector3.one;
        Vector3 _puddleScale = Vector3.one;
        Vector3[] _shardHome = System.Array.Empty<Vector3>();
        Vector3[] _shardScale = System.Array.Empty<Vector3>();
        Transform[] _pieces = System.Array.Empty<Transform>();
        Tween _meltTween, _punchTween, _puddleTween;
        Sequence _shatter;
        bool _cached;

        public bool IsFrozen => _shown;

        void Cache()
        {
            if (_cached) return;
            _cached = true;
            if (ice != null) _iceScale = ice.transform.localScale;
            if (puddle != null) _puddleScale = puddle.localScale;
            if (shards != null)
            {
                int n = shards.childCount;
                _pieces = new Transform[n];
                _shardHome = new Vector3[n];
                _shardScale = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    _pieces[i] = shards.GetChild(i);
                    _shardHome[i] = _pieces[i].localPosition;
                    _shardScale[i] = _pieces[i].localScale;
                }
            }
        }

        public void ResetView()
        {
            Cache();
            _meltTween?.Kill(); _punchTween?.Kill(); _puddleTween?.Kill(); _shatter?.Kill();
            _shown = false; _initial = 0; _remaining = 0; _melt = 0f;
            if (ice != null) { ice.gameObject.SetActive(false); ice.transform.localScale = _iceScale; SetWeight(0f); }
            if (puddle != null) { puddle.gameObject.SetActive(false); puddle.localScale = _puddleScale; }
            ResetShards();
            gameObject.SetActive(false);
        }

        void ResetShards()
        {
            if (shards == null) return;
            shards.gameObject.SetActive(false);
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].localPosition = _shardHome[i];
                _pieces[i].localScale = _shardScale[i];
            }
        }

        void SetWeight(float w)
        {
            if (ice == null || ice.sharedMesh == null || ice.sharedMesh.blendShapeCount == 0) return;
            ice.SetBlendShapeWeight(0, Mathf.Clamp(w, 0f, MaxWeight));
        }

        void SetPuddle(float melt, float start)
        {
            if (puddle != null) puddle.localScale = _puddleScale * Mathf.Lerp(start, 1f, Mathf.Clamp01(melt));
        }

        /// <summary>Sets the ice to remaining of initial taps: first call snaps, later drops animate, 0 shatters it.</summary>
        public void Show(int remaining, int initial, FeelConfig feel, PuffFx fx)
        {
            Cache();
            if (remaining <= 0)
            {
                if (_shown) Shatter(feel, fx);
                return;
            }
            float melt = initial <= 0 ? 1f : Mathf.Clamp01((initial - remaining) / (float)initial);
            float splashStart = feel != null ? feel.iceSplashStart : 0.45f;
            if (!_shown)
            {
                _shown = true; _initial = initial; _remaining = remaining; _melt = melt;
                gameObject.SetActive(true);
                if (ice != null) { ice.gameObject.SetActive(true); ice.transform.localScale = _iceScale; }
                SetWeight(melt * MaxWeight);
                if (puddle != null) { puddle.gameObject.SetActive(true); SetPuddle(melt, splashStart); }
                if (count != null) { count.gameObject.SetActive(true); count.text = remaining.ToString(); }
                ResetShards();
                return;
            }
            if (remaining == _remaining) return;
            _remaining = remaining;
            float from = _melt;
            _melt = melt;
            if (count != null) count.text = remaining.ToString();
            float time = feel != null ? feel.iceStepMelt : 0.25f;
            _meltTween?.Kill();
            _meltTween = DOVirtual.Float(from, melt, time, v => SetWeight(v * MaxWeight)).SetEase(Ease.OutCubic).SetTarget(this);
            if (puddle != null)
            {
                _puddleTween?.Kill();
                _puddleTween = DOVirtual.Float(from, melt, feel != null ? feel.iceSplashGrow : 0.6f, v => SetPuddle(v, splashStart)).SetEase(Ease.OutCubic).SetTarget(this);
            }
            if (ice != null)
            {
                _punchTween?.Kill();
                ice.transform.localScale = _iceScale;
                _punchTween = ice.transform.DOPunchScale(_iceScale * 0.08f, time, 1, 0f).SetTarget(this);
            }
            if (fx != null)
            {
                var at = burstPoint != null ? burstPoint.position : transform.position;
                fx.Flakes(at, Mathf.Max(3, (feel != null ? feel.iceFlakeCount : 12) / 3), 0.9f, 0.6f, 0.4f);
                fx.Ring(transform.position, new Color(0.8f, 0.95f, 1f, 0.8f), 0.6f, 1.8f, feel != null ? feel.iceStepFlash : 0.25f);
            }
        }

        void Shatter(FeelConfig feel, PuffFx fx)
        {
            _shown = false;
            _meltTween?.Kill(); _punchTween?.Kill(); _puddleTween?.Kill();
            if (ice != null) ice.gameObject.SetActive(false);
            if (puddle != null) puddle.gameObject.SetActive(false);
            if (count != null) count.gameObject.SetActive(false);
            float duration = feel != null ? feel.iceShatterDuration : 0.4f;
            if (fx != null)
            {
                var at = burstPoint != null ? burstPoint.position : transform.position;
                fx.Flakes(at, feel != null ? feel.iceFlakeCount : 12, 1.2f, 0.8f, 0.45f);
                fx.Ring(transform.position, new Color(0.8f, 0.95f, 1f, 0.9f), 0.6f, 2.4f, 0.35f);
            }
            if (shards == null || _pieces.Length == 0) { gameObject.SetActive(false); return; }
            ResetShards();
            shards.gameObject.SetActive(true);
            _shatter?.Kill();
            _shatter = DOTween.Sequence().SetTarget(this);
            for (int i = 0; i < _pieces.Length; i++)
            {
                var piece = _pieces[i];
                float angle = (i + Random.value * 0.5f) / _pieces.Length * Mathf.PI * 2f;
                var away = _shardHome[i] + new Vector3(Mathf.Cos(angle) * 0.9f, -0.5f - Random.value * 0.4f, Mathf.Sin(angle) * 0.5f);
                _shatter.Join(piece.DOLocalMove(away, duration).SetEase(Ease.OutQuad));
                _shatter.Join(piece.DOScale(Vector3.zero, duration).SetEase(Ease.InCubic));
                _shatter.Join(piece.DOLocalRotate(new Vector3(Random.Range(-90f, 90f), Random.Range(-90f, 90f), Random.Range(-90f, 90f)), duration, RotateMode.LocalAxisAdd).SetEase(Ease.OutQuad));
            }
            _shatter.OnComplete(() => { ResetShards(); gameObject.SetActive(false); });
        }

        void OnDestroy() => DOTween.Kill(this);
    }
}

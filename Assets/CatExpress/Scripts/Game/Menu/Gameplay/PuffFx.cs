using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;

namespace SandDrop
{
    /// <summary>Pooled sprite effects for the obstacle looks (dust, ring, flakes, splat); no-ops until a sprite is assigned.</summary>
    public sealed class PuffFx : MonoBehaviour
    {
        [Tooltip("A soft round blob (for example black_circle_blur); tinted per puff.")]
        [SerializeField] Sprite dustSprite;
        [Tooltip("A hollow ring (for example circle_hollow); lies flat on the floor.")]
        [SerializeField] Sprite ringSprite;
        [Tooltip("A snow flake texture (for example snowflake); made into a sprite when first used. Optional.")]
        [SerializeField] Texture2D flakeTexture;
        [Tooltip("A white ink splat (for example Splash); tinted per merge. Made into a sprite when first used. Optional.")]
        [SerializeField] Texture2D splatTexture;
        [SerializeField] int sortingOrder = 5;

        ObjectPool<SpriteRenderer> _pool;
        Sprite _flakeSprite, _splatSprite;

        ObjectPool<SpriteRenderer> Pool => _pool ??= new ObjectPool<SpriteRenderer>(
            () => { var go = new GameObject("Puff"); go.transform.SetParent(transform, false); var r = go.AddComponent<SpriteRenderer>(); r.sortingOrder = sortingOrder; return r; },
            r => r.gameObject.SetActive(true), r => { DOTween.Kill(r); r.gameObject.SetActive(false); }, r => { if (r != null) Destroy(r.gameObject); }, false, 16, 64);

        /// <summary>Soft grey dust drifting outwards and fading.</summary>
        public void Dust(Vector3 position, Color tint, int count, float duration, float radius, float size)
        {
            if (dustSprite == null) return;
            var cam = Camera.main;
            var face = cam != null ? cam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < count; i++)
            {
                var r = Pool.Get();
                r.sprite = dustSprite;
                float angle = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), 0.35f + Random.value * 0.4f, Mathf.Sin(angle) * 0.5f);
                var t = r.transform;
                t.position = position;
                t.rotation = face * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                float s = size * Random.Range(0.6f, 1f);
                t.localScale = Vector3.one * s * 0.4f;
                var start = tint; start.a = tint.a;
                r.color = start;
                var seq = DOTween.Sequence().SetTarget(r);
                seq.Join(t.DOMove(position + dir * radius, duration).SetEase(Ease.OutQuad));
                seq.Join(t.DOScale(Vector3.one * s, duration * 0.6f).SetEase(Ease.OutQuad));
                seq.Join(Fade(r, start.a, duration));
                seq.OnComplete(() => Pool.Release(r));
            }
        }

        // The DOTween sprite module is not referenced by the Runtime assembly, so the fade is a plain float tween.
        static Tween Fade(SpriteRenderer r, float from, float duration) => DOVirtual.Float(from, 0f, duration, a =>
        {
            if (r == null) return;
            var c = r.color; c.a = a; r.color = c;
        }).SetEase(Ease.InQuad);

        /// <summary>A flat floor ring that grows and fades out.</summary>
        public void Ring(Vector3 position, Color tint, float startSize, float endSize, float duration)
        {
            if (ringSprite == null) return;
            var r = Pool.Get();
            r.sprite = ringSprite;
            var t = r.transform;
            t.position = position + Vector3.up * 0.04f;
            t.rotation = Quaternion.Euler(90f, 0f, 0f);
            t.localScale = Vector3.one * startSize;
            r.color = tint;
            var seq = DOTween.Sequence().SetTarget(r);
            seq.Join(t.DOScale(Vector3.one * endSize, duration).SetEase(Ease.OutCubic));
            seq.Join(Fade(r, tint.a, duration));
            seq.OnComplete(() => Pool.Release(r));
        }

        /// <summary>Snow flakes popping out of a point, then drifting down while they fade.</summary>
        public void Flakes(Vector3 position, int count, float duration, float radius, float size)
        {
            if (flakeTexture == null || count <= 0) return;
            _flakeSprite ??= Sprite.Create(flakeTexture, new Rect(0f, 0f, flakeTexture.width, flakeTexture.height), new Vector2(0.5f, 0.5f), flakeTexture.width);
            var cam = Camera.main;
            var face = cam != null ? cam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < count; i++)
            {
                var r = Pool.Get();
                r.sprite = _flakeSprite;
                float angle = (i + Random.value) / count * Mathf.PI * 2f;
                var pop = position + new Vector3(Mathf.Cos(angle) * radius, Random.Range(0f, radius * 0.8f), Mathf.Sin(angle) * radius * 0.5f);
                var drift = pop + new Vector3(Random.Range(-0.3f, 0.3f), -Random.Range(0.4f, 0.9f), 0f);
                var t = r.transform;
                t.position = position;
                t.rotation = face * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                float s = size * Random.Range(0.6f, 1f);
                t.localScale = Vector3.one * s * 0.3f;
                var tint = new Color(0.85f, 0.95f, 1f, 1f);
                r.color = tint;
                var seq = DOTween.Sequence().SetTarget(r);
                seq.Append(t.DOMove(pop, duration * 0.25f).SetEase(Ease.OutCubic));
                seq.Join(t.DOScale(Vector3.one * s, duration * 0.2f).SetEase(Ease.OutBack));
                seq.Append(t.DOMove(drift, duration * 0.75f).SetEase(Ease.InOutSine));
                seq.Join(Fade(r, 1f, duration * 0.75f).SetDelay(duration * 0.1f));
                seq.OnComplete(() => Pool.Release(r));
            }
        }

        /// <summary>The ink splat of two halves merging: a splat sprite plus flecks, in the shooter's colour.</summary>
        public void Splat(Vector3 position, Color tint, float size, float duration, int flecks)
        {
            var cam = Camera.main;
            var face = cam != null ? cam.transform.rotation : Quaternion.identity;
            if (splatTexture != null)
            {
                _splatSprite ??= Sprite.Create(splatTexture, new Rect(0f, 0f, splatTexture.width, splatTexture.height), new Vector2(0.5f, 0.5f), splatTexture.width);
                var r = Pool.Get();
                r.sprite = _splatSprite;
                var t = r.transform;
                t.position = position;
                t.rotation = face * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                t.localScale = Vector3.one * size * 0.3f;
                tint.a = 0.95f;
                r.color = tint;
                var seq = DOTween.Sequence().SetTarget(r);
                seq.Join(t.DOScale(Vector3.one * size, duration * 0.35f).SetEase(Ease.OutBack));
                seq.Join(Fade(r, tint.a, duration).SetDelay(duration * 0.3f));
                seq.OnComplete(() => Pool.Release(r));
            }
            if (dustSprite == null) return;
            for (int i = 0; i < flecks; i++)
            {
                var r = Pool.Get();
                r.sprite = dustSprite;
                float angle = (i + Random.value) / Mathf.Max(1, flecks) * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.2f, 0f);
                var t = r.transform;
                t.position = position;
                t.rotation = face;
                float s = size * Random.Range(0.06f, 0.14f);
                t.localScale = Vector3.one * s;
                tint.a = 1f;
                r.color = tint;
                var seq = DOTween.Sequence().SetTarget(r);
                seq.Join(t.DOMove(position + face * (dir * size * Random.Range(0.45f, 0.75f)), duration).SetEase(Ease.OutCubic));
                seq.Join(Fade(r, 1f, duration).SetDelay(duration * 0.2f));
                seq.OnComplete(() => Pool.Release(r));
            }
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                var r = child.GetComponent<SpriteRenderer>();
                if (r != null && child.gameObject.activeSelf) { DOTween.Kill(r); Pool.Release(r); }
            }
        }

        void OnDestroy() => DOTween.Kill(this);
    }
}

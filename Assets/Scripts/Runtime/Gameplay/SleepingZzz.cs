using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace SandDrop
{
    /// <summary>The Z letters a sleeping half puffs: pooled TextMeshPro copies that rise, tilt and fade.</summary>
    public sealed class SleepingZzz : MonoBehaviour
    {
        [Tooltip("One 'Z' letter, switched off. Copies of it are the puffs.")]
        [SerializeField] TextMeshPro template;
        [Tooltip("Where the letters start (the top of the shooter). Defaults to this object.")]
        [SerializeField] Transform origin;

        sealed class Puff
        {
            public TextMeshPro Text;
            public float Age, Life, Side, Tilt;
        }

        readonly List<Puff> _active = new List<Puff>();
        ObjectPool<TextMeshPro> _pool;
        FeelConfig _feel;
        bool _on;
        float _timer;

        ObjectPool<TextMeshPro> Pool => _pool ??= new ObjectPool<TextMeshPro>(
            () => Instantiate(template, transform), t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false), null, false, 8, 32);

        public bool IsPlaying => _on;

        public void Play(FeelConfig feel)
        {
            _feel = feel;
            if (_on) return;
            _on = true;
            _timer = 0.15f;                  // the first letter comes a moment after landing
        }

        /// <summary>No new letters; the ones in the air finish their rise (the half has merged and woken up).</summary>
        public void Stop() => _on = false;

        public void ResetView()
        {
            _on = false;
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
            _active.Clear();
        }

        void Release(Puff puff)
        {
            if (puff.Text == null) return;
            Pool.Release(puff.Text);
        }

        void Update()
        {
            float rate = _feel != null ? _feel.zzzPerSecond : 2.5f, life = _feel != null ? _feel.zzzLife : 2f;
            float rise = _feel != null ? _feel.zzzRise : 1.5f, size = _feel != null ? _feel.zzzSize : 0.5f;
            float dt = Time.deltaTime;

            if (_on && template != null)
            {
                _timer -= dt;
                while (_timer <= 0f)
                {
                    _timer += 1f / Mathf.Max(0.1f, rate);
                    Spawn(life);
                }
            }

            var cam = Camera.main;
            var face = cam != null ? cam.transform.rotation : Quaternion.identity;
            var start = origin != null ? origin.position : transform.position;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Age += dt;
                float k = p.Age / p.Life;
                if (k >= 1f || p.Text == null) { Release(p); _active.RemoveAt(i); continue; }
                var t = p.Text.transform;
                t.position = start + new Vector3(p.Side * (0.25f + 0.2f * Mathf.Sin(p.Age * 2.2f)), rise * p.Age, 0f);
                t.rotation = face * Quaternion.Euler(0f, 0f, p.Tilt);
                t.localScale = Vector3.one * size * Mathf.Clamp01(k * 6f) / Mathf.Max(0.0001f, transform.lossyScale.x);
                var c = Color.Lerp(new Color(0.08f, 0.08f, 0.1f), new Color(0.45f, 0.45f, 0.5f), k);
                c.a = 1f - k * k * k;
                p.Text.color = c;
            }
        }

        void Spawn(float life)
        {
            var text = Pool.Get();
            text.text = "Z";
            _active.Add(new Puff { Text = text, Age = 0f, Life = life * Random.Range(0.85f, 1.1f), Side = Random.value < 0.5f ? -1f : 1f, Tilt = Random.Range(-20f, 20f) });
        }

        void OnDestroy() => ResetView();
    }
}

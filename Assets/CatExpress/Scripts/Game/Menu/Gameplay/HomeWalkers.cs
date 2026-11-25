using SandDrop.Sim;
using UnityEngine;

namespace SandDrop
{
    /// <summary>On the main menu floor a single shooter of a random colour runs from one side of the screen to the other, then rests for a while.</summary>
    public sealed class HomeWalkers : MonoBehaviour
    {
        [SerializeField] ShooterView shooterPrefab;
        [SerializeField] ShooterSkin skin;
        [Tooltip("Run speed in world units per second (the screen is about 13 units wide).")]
        [SerializeField, Min(0.5f)] float runSpeed = 7f;
        [Tooltip("Seconds between the end of one run and the start of the next, picked at random between the two.")]
        [SerializeField] Vector2 restRange = new Vector2(9f, 11f);
        [SerializeField, Min(0f)] float firstRunDelay = 1f;
        [Tooltip("How far past the screen edge the shooter starts and finishes, in world units.")]
        [SerializeField, Min(0f)] float edgeMargin = 1.5f;
        [SerializeField, Min(30f)] float turnDegreesPerSecond = 720f;

        ShooterView _view;
        float _wait, _targetX, _dir;
        bool _running;

        void Start()
        {
            UiParts.Need(shooterPrefab, this, nameof(shooterPrefab));
            UiParts.Need(skin, this, nameof(skin));
            _view = Instantiate(shooterPrefab, transform);
            _view.gameObject.SetActive(false);
            _wait = firstRunDelay;
        }

        void Update()
        {
            if (!_running)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f) StartRun();
                return;
            }
            var t = _view.transform;
            var pos = t.position;
            float step = runSpeed * Time.deltaTime;
            if (Mathf.Abs(_targetX - pos.x) <= step)
            {
                _view.SetWalking(false);
                _view.gameObject.SetActive(false);
                _running = false;
                _wait = Random.Range(restRange.x, restRange.y);
                return;
            }
            pos.x += _dir * step;
            t.position = pos;
            t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.Euler(0f, 180f - _dir * 90f, 0f), turnDegreesPerSecond * Time.deltaTime);
        }

        void StartRun()
        {
            var cam = Camera.main;
            float edge = (cam != null ? cam.orthographicSize * cam.aspect : 6.5f) + edgeMargin;
            _dir = Random.value < 0.5f ? -1f : 1f;
            _targetX = transform.position.x + _dir * edge;
            var types = new System.Collections.Generic.List<ColorType>();
            foreach (ColorType type in System.Enum.GetValues(typeof(ColorType)))
                if (skin.TryGet(type, out _)) types.Add(type);
            _view.gameObject.SetActive(true);
            _view.Initialize(skin, new ShooterData { ColorType = types[Random.Range(0, types.Count)], AmmoCount = 400 }, 0, 0, 20);
            _view.HideNumber();
            _view.transform.position = new Vector3(transform.position.x - _dir * edge, transform.position.y, transform.position.z);
            _view.transform.rotation = Quaternion.Euler(0f, 180f - _dir * 90f, 0f);
            _view.SetWalking(true);
            _running = true;
        }
    }
}

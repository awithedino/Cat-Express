# C# in Unity (always loaded)

Source: `Docs/conventions/` (approved by Ari 2026-11-20, see `PROJECT.md` D14). `AGENTS.md` §4 and §6 are the standard; this adds the working specifics.

- Unity 2022.3 compiles **C# 9**. No file-scoped namespaces, global usings, record structs or `Awaitable`.
- One class per file, file name = class name. Fields are `[SerializeField] private` with a `[Tooltip]` (and `[Min]`/`[Range]` where useful). No public fields for inspector data.
- Cache components in `Awake`. Read other objects in `Start`. Subscribe in `OnEnable`, unsubscribe in `OnDisable`. Stop coroutines and tweens you own in `OnDisable`. Use `destroyCancellationToken` for async.
- A destroyed `UnityEngine.Object` is not a C# null: use `!= null`, never `?.` or `??` on Unity objects.
- Reset every mutable static in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` hook, and on `sceneLoaded` if it is per-run.
- No `transform.Find` or `GetComponentInChildren` by name. A prefab's root holds the one script and every part is a serialized field; an empty field throws and names itself.
- No tuning literals in logic: values live in config assets or named constants (constants only for true invariants). GDD values marked TBD stay TBD.
- `UnityEditor` only in Editor assemblies or behind `#if UNITY_EDITOR`.
- Enums and event kinds are **append-only**; never reorder, rename or delete members. Rename a serialized field only with `[FormerlySerializedAs]`.
- Do not use `Time.timeScale` for pacing anything the simulation reads.
- Comments stay short: a one-line summary on types and non-obvious members; `//` only for a real why or a trap. No dates, owner history, work-package names, "unverified" notes or divider lines in code.

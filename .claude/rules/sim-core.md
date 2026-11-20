---
paths:
  - "Assets/CatExpress/Scripts/Core/**"
  - "Assets/CatExpress/Scripts/Levels/**"
---
# Simulation and level code (pure C#)

Source: `PROJECT.md` §6, `Docs/IMPLEMENTATION_PLAN.md` (S5, P4), `Docs/conventions/CONFIG-AND-TUNING.md`.

- `CatExpress.Core` and `CatExpress.Levels` set `noEngineReferences`. No `UnityEngine`, no `MonoBehaviour`, no `Time.*`, no unseeded `Random`. The same code runs the game, the hint, the stuck check, the solver and CI.
- **Fixed 60 Hz tick with the simulation's own clock.** Timers are integer ticks, authored in seconds and converted **once**, rounded up (0.38 s is 23 ticks). Gameplay timings are simulation time, never tween or feedback durations.
- **Speed.** There is no global speed multiplier and no `timeScale`. Ari wants the game to speed up near the end of each level (2026-11-20). That is a **simulation rule**: a pure function of simulation state, defined in the sim tuning, part of `simVersion` and the replay identity. The trigger and the amount are not decided; do not invent them (ask Ari; GDD §22 floats "a speed-up when only one train is moving").
- Global sim levers (loop speed, tolerances) are hashed with `simVersion`. Per-level values belong in the level file and its hash, not in a config override.
- Core never reads files and never sees a ScriptableObject. `Game` builds a plain object from the config asset at level load and the sim copies it. Name them differently (for example `SimTuningAsset` and `SimTuning`).
- Presentation reacts to simulation events. The simulation never waits for a tween callback and never reads a tween's state. Views read state; they do not own it.
- Every shipped level's stored solution replays to a win through the real simulation (GDD §19.5). Determinism is a tested property.
- Interfaces and logic of services (save data, `ISaveService`) belong here; Unity adapters belong in `CatExpress.Game`.

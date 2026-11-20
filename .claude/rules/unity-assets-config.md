---
paths:
  - "**/*.asset"
  - "Assets/CatExpress/Data/**"
---
# ScriptableObjects, settings and data assets

Source: `Docs/conventions/CONFIG-AND-TUNING.md` (rule IDs CF-n); `AGENTS.md` §1 and §6.

- **Config is read-only ScriptableObject data.** Runtime never mutates a shared asset (Play-mode edits persist in the Editor). Per-player state lives in the save; the asset holds only the default.
- **One asset per concern**, under `Assets/CatExpress/Data/Config/`: sim levers, economy and prices, feel, audio, performance. Create each when its first value is needed.
- Reference configs through serialized fields on the controller or `Bootstrap`. `Resources` is for level JSON loaded by string, not for configs.
- Every config has `[SerializeField] private` fields with `[Tooltip]`, `[Min]`/`[Range]`, a pure `IsValid` (finite, ranged, cross-field rules) and an `OnValidate` that logs an error without side effects, backed by EditMode tests.
- Create instances in the Editor (or through MCP), never by writing YAML. `[CreateAssetMenu(menuName = "CatExpress/<Category>/<Name>")]`.
- **Changing a value in an existing config: propose `field · old → new · why` and let Ari apply or approve it.** GDD values marked TBD or *(proto)* are not decisions.
- **Sim levers** (loop speed, tolerances, the end-of-level speed-up rule) are authored in **seconds**, converted once to integer ticks rounded up, read only by the simulation, and **hashed with `simVersion`**. No speed multiplier and no `timeScale`.
- **Presentation tuning** (feedback speed, impact strength) is authored value × multiplier with the authored value captured once. It never reads or writes the simulation clock. Sound, music, haptics and Reduce Motion are independent switches.
- Per-level values live in the level file, not in a config override. Do not add a second source for a value.

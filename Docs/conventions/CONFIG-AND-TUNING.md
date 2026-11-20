# Config-driven settings, tuning, feel and data rules

**Status (2026-11-20): decisions 8, 9, 10, 11, 15 answered and approved by Ari** (see [README.md](README.md#decisions); mirrored in `.claude/rules/`). Distilled from Sand Drop (SD) and Pawtisserie (PAW). Nothing here creates an asset or changes a setting. The first config is needed when M1 needs its first lever (`Docs/IMPLEMENTATION_PLAN.md` D9: JSON for levels, ScriptableObjects for balance). **Still open (decision 9):** the trigger and the amount of the end-of-level speed-up.

**Evidence labels:** *doc* = stated in an old doc; *code* = verified in an old project's code or asset (Claude re-read SD `Bootstrap.cs` and the Cat Express level tests). Nothing has been tried in Cat Express yet. Rule IDs (`CF-n`) are for citing.

Sources (read-only, outside this repo): `PAW/Docs/Design/FEEL-TUNING.md`, `Docs/Archive/WP12-FEEL-CONFIG-AND-PACING-DESIGN-NOTE.md`, `WP06-CONFIGURABLE-LANES-DESIGN-NOTE.md`, `WP09-LEVEL-DATA-JSON-DESIGN-NOTE.md`, `PAW/.claude/rules/unity-assets-config.md`, `level-data.md`, `unity-tests.md`, `unity-editor-tools.md`, `PAW/Assets/Scripts/Runtime/Config/`; `SD/.claude/rules/*`, `SD/Docs/Design/CHEAT-MENU-TEACHING.md`, `SD/Assets/Data/*.asset`. Roots: `A:\project game\Pawtisserie`, `A:\project game\Sand Drop`.

---

## 0. Read this first: the timing levers do not transfer

Both old projects scale or schedule time in ways that are safe only because of their simulation design.

- **PAW** clones its sim config and divides event durations by `gameplaySpeed` (and multiplies gravity by speed squared). Safe because its sim accepts a move only once things have logically settled. *(code: `FeelConfig.cs:68-87`)*
- **SD** boosts pace by setting `Time.timeScale`. Safe because its sim is instant and tap-driven, with no clock. *(doc: `PACE-BOOST-DESIGN-NOTE.md`)*
- **Cat Express** runs a fixed 60 Hz simulation with its own clock, continuous train movement, drop crossings and integer-tick timers (plan S5, P4). A speed multiplier on anything the simulation reads would change outcomes and break the stored solutions and golden traces.

**So: skip "Gameplay Speed", the pace boost, `overrideGameplayTimings` and any `Time.timeScale` pacing for anything the sim reads.** Presentation speed (tweens, feedbacks, particles) can scale freely because it never touches the simulation clock (CF-9).

**What Ari does want (decision 9, 2026-11-20): the game speeds up near the end of each level.** Build it as a **simulation rule**, a pure function of simulation state (for example how many trains are still moving, which GDD §22 floats), defined in the sim tuning, in seconds, converted once to ticks, **hashed with `simVersion`** and part of the replay identity. Stored solutions and golden traces are then generated with the rule on. The prototype has no speed-up, so prototype-parity traces must run with it off or stop before its trigger. The trigger and the amount are **not decided**; ask Ari before inventing them.

## 1. Rules

### Where values live

| ID | Rule | Evidence |
|---|---|---|
| CF-1 | **Config is read-only ScriptableObjects.** Runtime never mutates them (edits to a ScriptableObject in Play mode persist in the Editor; `AGENTS.md` §4). Mutable per-player state (settings toggles, progress) lives in the save, with the ScriptableObject holding only the default (PAW `LiveSettings` over a store, reset in a `SubsystemRegistration` hook; SD `EconomyConfig` is data only). | doc + code |
| CF-2 | **One config asset per concern**, not one grab-bag (PAW's own note calls its single `ViewConfig` a poor fit). Proposed for Cat Express: **sim levers**, **economy and prices**, **feel**, **audio**, **performance**. Proposed folder: `Assets/CatExpress/Data/Config/`. Create each when its first value is needed, not before. | doc; split is a proposal |
| CF-3 | **Reference configs through serialized fields** on the controller or `Bootstrap`. PAW does exactly this (`GameController` takes `ViewConfig` and `PerformanceConfig`). SD mixes: `Bootstrap` has serialized `EconomyConfig`, `BoosterConfig` and `AudioConfig`, **and** falls back to `Resources.Load<PerformanceConfig>("PerformanceConfig")` and `Resources.Load<AudioConfig>("AudioConfig")`. Prefer serialized fields; `Resources` ships everything in it (`AGENTS.md` §4) and Cat Express's plan keeps it for level JSON. | code (PAW); code (SD `Bootstrap.cs`, re-read) |
| CF-4 | **No tuning literals in logic.** Values live in config or named constants, and constants are for true invariants only. PAW's `Rules` constants drifted from its config (`DefaultBoxLanes = 3` in code vs a default of 2 in config; `StartingCards = 8` after the doc said that rule was gone). Open GDD values stay **TBD**; *(proto)* values are starting points, not decisions (`PROJECT.md` §6 rule 8). | code |
| CF-5 | **Changing a value in an owned config: propose `field · old → new · why`; do not apply it** (`AGENTS.md` §1 says the same). | doc |

### Validation

| ID | Rule | Evidence |
|---|---|---|
| CF-6 | **Validate in the asset.** Every field has `[Tooltip]` and `[Min]`/`[Range]` where useful, fields are `[SerializeField] private`, each config has a pure `IsValid` (finite, ranged, no NaN, cross-field rules) and an `OnValidate` that logs an error. Back it with EditMode tests. Use **PAW's form**: SD's `FeelConfig`, `EconomyConfig` and `BoosterConfig` use public fields, many without tooltips, and have no `OnValidate` or `IsValid`, which breaks SD's own rule. | code |
| CF-7 | A cue table has unique keys and consistent per-family limits, checked in `IsValid` (PAW `AudioConfig.cs:32-54`). | code |

### Config and the simulation

| ID | Rule | Evidence |
|---|---|---|
| CF-8 | **Hand-off.** A ScriptableObject in `Game` builds a **plain object** at level load (PAW `CreateSimulationConfig()`, SD `ToTiming()`); the sim copies it, so a lever edit needs Retry or a reload. Authored seconds become **integer ticks in one place**, rounded up (plan P4: 0.38 s → 23 ticks). `CatExpress.Core` has no engine references, so the ScriptableObject cannot live in Core: name the asset class and the plain class differently (for example `SimTuningAsset` and `SimTuning`). **One source per value**: PAW's `overrideGameplayTimings` switch with legacy fallbacks (`ViewConfig.cs:21-26`) is retrofit debt. | code; naming is a proposal |
| CF-9 | **Presentation scaling is separate and safe.** Authored base value × a multiplier, with the authored value **captured once** so repeated cues never compound (PAW `FeelPlayerTuning`). Speed or strength of 1 equals the authored value; a null profile equals legacy behaviour. Impact deformation is neutral-relative: `Deform = 1 + (authored − 1) × strength`. Keep sound gain, pitch and native haptics outside the strength multiplier. **Sound, music, haptics and Reduce Motion are independent switches** (GDD §12.2 and §20 already require this). Apply to MMF, particles and UI only. | doc (PAW WP12) + code |
| CF-10 | **Transform ownership.** A move root owns travel and layout; inner wrappers (`Visual`, `FeedbackVisual`) own accents. Never two writers on one channel. This is the DOTween/MMF split of plan §4.6, and the same rule as UI-5. | doc (PAW `TECHNICAL-KNOWLEDGE.md`) |
| CF-11 | **Per-level values belong in the level file and its hash**, not in a config override. Neither old project had per-level overrides (PAW's lane count was global; its tutorial was hard-coded). Global sim levers (loop speed, tolerances) are **hashed with `simVersion`** (decision 9, answered yes). Whether `LEVEL_DATA_DESIGN.md`'s `simVersion` already covers them is unverified (§5a item 6). | doc |

### Audio, performance and tools

| ID | Rule | Evidence |
|---|---|---|
| CF-12 | **Audio config is a cue table:** family, priority, per-family voice limit, gain, pitch step and cap, per-cue cooldown, a fixed voice count (PAW: 12). An empty clip means silent; Editor previews stay silent. Useful at M4. | code (PAW `AudioConfig.cs`) |
| CF-13 | **`PerformanceConfig`:** `targetFrameRate` 60, keep-screen-on, optional dev overlay. Applied once at startup (see SC-11 in `SCENES-AND-SERVICES.md`). | code |
| CF-14 | **Editor tools are idempotent and undoable** (`Undo.RecordObject`), never run on domain reload, and never touch ProjectSettings silently. | doc (both `unity-editor-tools.md`) |
| CF-15 | **Tests.** Pure EditMode tests named with the GDD section; determinism is a tested property (same level, seed and inputs give the same result); add a replay test with every rule change; **never disable or weaken a test** (`AGENTS.md` §1). Do not repeat PAW's claim about the NUnit version in Unity 2022.3: Cat Express has Test Framework 1.1.33 and `com.unity.ext.nunit` 1.0.6, and the claim is unverified. | doc |

## 2. Level files (mostly already built in M0.1)

Already in Cat Express, so **not new** (verified by the survey and the level tests): unknown-field rejection with a JSON path (`Scripts/Levels/JsonObj.cs`, rule V12), a normalised level hash with `simVersion`, a canonical formatter, Newtonsoft as a direct dependency, a test that all level files are valid and formatted, and v1-to-v2 migration tests (`Docs/LEVEL_DATA_DESIGN.md`).

Worth confirming against `Docs/LEVEL_DATA_DESIGN.md` and the tests, because the old rules say them and the survey did not check them in Cat Express:
- file name and internal id must agree; `Playlist.json` must exactly match the files on disk;
- every playable level stores a winning solution that is replayed;
- derived or generated levels go to a **new folder**, never into the canonical one;
- errors name the file and the field (`deck[3]: unknown card id`), and a format `version` field is checked;
- level hot-reload, if wanted, is Editor-only behind `#if UNITY_EDITOR`.

## 3. Working documents

| ID | Rule | Evidence |
|---|---|---|
| CF-16 | **`PROJECT.md` is current-only.** Move dated history to `Docs/Archive/` with a short README. Keep open points as a **numbered list, each with a proposal**, so Ari can answer "keep all". Keep test counts and per-session evidence in one place; they go stale in every doc that repeats them. | doc (PAW `Docs/Archive/README.md`, both `OWNER-PREFERENCES.md`) |
| CF-17 | **Design note before a work package** (PAW template): what exists, what is missing, rules, simulation, presentation, checks, numbered open points, risks; then a "Status after the build" section. This already fits `CLAUDE.md` §2. | doc |

## 4. Adapt, do not copy

- **Sim tuning as config.** A `SimTuning` asset read **only by the sim**, in seconds, converted once to ticks, and **included in the replay identity**. No free-floating speed multiplier. The wanted end-of-level speed-up (§0) is one rule inside this asset's constant set; changing it means a new `simVersion` and regenerated golden traces.
- **"Hand-adjustable beats computed"** (old rule 11): sim geometry stays computed (`ReferenceLayout`, plan §4.3); screen fitting, offsets and looks stay on prefabs or config (UI-12).
- **Debug and dev panel**: see SC-14.
- **Fast pure-C# loop** (SimHarness/CompileCheck): optional; README decision 15.

## 5. Skip

PAW `ViewConfig` as a single grab-bag; "Gameplay Speed", speed-squared gravity and `overrideGameplayTimings`; SD `Time.timeScale` pace boost, `GameSpeed` and the `Time.timeScale` cheat; SD `tapCooldown` and the "stash slot empty" tap gate (input gating that changes which taps the sim accepts is a rule, not feel); SD `minCompress` cue compression (needs a lagging cue scheduler Cat Express does not have); all old economy, booster, lives, shop, obstacle, camera and board numbers (Cat Express's prices and economy are TBD in GDD §8 and §17); the Flow-Blast password cheat menu and its SDK pieces; the Node `solver.js` oracle and PAW `ProtoParity` (Cat Express has `prototype-oracle.js`).

## 5a. Known stale or contradictory points in the sources (do not repeat)

1. PAW `FEEL-TUNING.md` §3 and §5 say Box Departure 0.32; `FeelConfig.asset` and `PROJECT.md` say 1. The doc is stale.
2. PAW `PROJECT.md` says there is no `Paw.Editor` assembly; `unity-editor-tools.md` names one.
3. PAW `OWNER-PREFERENCES.md` says "Last updated 2026-11-03" but holds entries to 2026-11-10.
4. SD `CHEAT-MENU-TEACHING.md` describes `DebugPanel.cs`; the file is now `Gameplay/CheatPanel.cs`.
5. PAW says `Time.timeScale` is not a pacing mechanism; SD's pace boost uses exactly that. Each is consistent with its own sim, not with Cat Express's.
6. Whether global sim values such as loop speed are covered by Cat Express's `simVersion` is unclear (`LEVEL_DATA_DESIGN.md` says it covers "real-time rules and ReferenceLayout"). Unverified.

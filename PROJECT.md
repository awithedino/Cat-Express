# PROJECT.md: Cat Express

The project reference: **what** the game is, how the project is set up, what state it is in, and what is open. How agents must work lives in [`AGENTS.md`](AGENTS.md) and [`CLAUDE.md`](CLAUDE.md).

| | |
|---|---|
| Last verified | 2026-11-20, against `ProjectSettings/`, `Packages/manifest.json` + `packages-lock.json`, the file tree, `git`, and the live Editor through Unity MCP (Console, project info) |
| Labels used | **verified** = checked in a file, a command or the live Editor on that date · **unverified** = not checked, or from memory/hearsay · **proposed** = a suggestion, not yet agreed with Ari |
| Owner | Ari (solo developer). Owns code, art, content and design. |

Keep this file true. If a change makes a statement here false, update it in the same commit (`AGENTS.md` §1).

---

## 1. The game

**Cat Express** is a hybrid-casual phone puzzle game (portrait, one hand, tap only). Toy trains full of sleeping cats are parked in a crowded yard. The player taps a train; it leaves only if nothing is in front of its engine. Leaving trains ride a ring track around the yard, through a tunnel and onto a **loop** with three **stations**. Each carriage carries one cat, and the cat hops off at the station that asks for its colour. Empty trains go home to the cat house. The loop holds a limited number of carriages, so sending trains in the wrong order fills it. There are no timers and no move limit. The only loss is a position where nothing can change and no train can leave.

The working title is **pending a store and trademark search** (GDD §22.4). The Unity `productName` is already "Cat Express".

### 1.1 Design source of truth

| | |
|---|---|
| Game design document | `Docs/reference/Cat-Express-GDD.md`, version 1.0, 2026-11-19, 1,004 lines. Copied on 2026-11-20 (plan M0, D1) from `C:\Users\Ari_2\Downloads\Cat-Express-GDD.md`. **The repo copy is now the working copy**; the Downloads file is an unmanaged duplicate that will drift. |
| Behaviour reference | The HTML prototype "Cat Express – Mode B": <https://claude.ai/artifact/TzfTUfegieNBqGcC3pZPRD>. GDD §6 says it matches the prototype; where the two differ, ask Ari. **Its source was read in full on 2026-11-20** (933 lines). It embeds all 8 levels with their solutions, and its 45 art and sound files are published with it. It was also run headless as an oracle; the harness is `Docs/reference/prototype-oracle.js` and the results are in the implementation plan. **Pinned to artifact version `1794993356-e27e`, `index.html` SHA-256 `be0e39a38149cb9bbc57d0b44d505ad2783bbe1222bb45d29a0a64033da649d9`.** The artifact is live and shared by link, so an edit would silently change those results. The source is now copied to `Docs/reference/prototype-modeB.html` (SHA-256 verified identical on 2026-11-20). |
| Implementation plan | [`Docs/IMPLEMENTATION_PLAN.md`](Docs/IMPLEMENTATION_PLAN.md), **v0.3, approved by Ari on 2026-11-20**, including the tunnel-stuck rule (S1). **M0 (foundations) is in progress** on branch `chore/foundations`. |
| Conventions from Sand Drop and Pawtisserie | [`Docs/conventions/`](Docs/conventions/README.md): **Decisions answered by Ari on 2026-11-20 except decision 1** (D14), mirrored in `.claude/rules/`. UI and prefab hierarchy, scenes and services, config and tuning, distilled from Ari's two earlier games and checked against the GDD and plan. Docs and rules only: no asset, scene or setting was changed. |
| Level data design | [`Docs/LEVEL_DATA_DESIGN.md`](Docs/LEVEL_DATA_DESIGN.md), v0.2 (plan milestone M0.1). A format for tool-generated levels. **Ari accepted the design on 2026-11-20** (D13) and it was **built in M0.1** (branch `chore/foundations`); the design's §15 lists what was delivered and what differs. Level files: `Assets/CatExpress/Data/Levels/`. Schemas: `Docs/reference/level-v2.schema.json`, `playlist-v1.schema.json`. |
| Rule | This file does **not** copy GDD numbers (timings, prices, capacities). It points to GDD sections. If the GDD changes, only the pointers need checking. |

Where to look in the GDD:

| Need | Section |
|---|---|
| Exact rules the Unity build must reproduce | §6 (tap order §6.1, travel §6.2, drops §6.3, stations §6.4, going home §6.5, stuck check §6.6, win §6.7) |
| Objects and states | §5 (yard, trains and the state diagram, stations, timetable, loop, ring and portals, cat house) |
| Win, fail, revive | §7 |
| Boosters, blockers, special trains | §8, §9 |
| Level data, generator, difficulty | §14 |
| Architecture, movement model, timings, determinism | §19 (timings table §19.4, testing §19.5) |
| Screen layout and UI | §11 |
| Feedback and audio (the sound and effect for each moment) | §12 |
| Economy, ads, IAP, analytics | §17, §18 |
| Open questions and decisions log | §22 |
| Prototype levels 1–8, asset and sound file lists | §23 |

---

## 2. Status and roadmap

GDD §21 defines six phases. Today the project is a **blank Unity template with add-ons installed**. Before phase 2 can start, the "project setup" items in §5 and §10 need Ari's decisions.

| Phase (GDD §21) | State |
|---|---|
| 1. Pre-production (lock GDD, names, art list) | In progress. Open items in GDD §22.3–22.4. |
| 2. Unity core: rules, movement, stuck check, boosters, placeholder UI, the 8 prototype levels | **Started.** M0 foundations and M0.1 level data format done on branch `chore/foundations` (not yet merged). **M1 started** on branch `feat/core-rules` (cut from `chore/foundations`): Step 0 done, the golden traces and `ReferenceLayout` numbers for the 8 levels are in `Assets/CatExpress/Data/Levels/Golden/` (committed). **M1 core rules built** on that branch: simulation, layout, boosters, hint, replay and probe bots; all 16 golden replays and the S1 soft-lock regression pass, deviations agreed by Ari (details in the plan's M1 status); the code is not yet committed or merged. The setup gaps in §5 are needed before M3. |
| 3–6 | Not started |

The plan for phases 2–6 is in `Docs/IMPLEMENTATION_PLAN.md` (approved v0.3; M0 and M0.1 done on its branch). Its first steps need no Project Settings change (foundations, then the core rules in plain C#).

What exists in the project today (**verified**): `Assets/Scenes/SampleScene.unity` (default scene: perspective camera and a directional light), `Assets/Feel`, `Assets/Plugins/Demigiant`, `Assets/JMO Assets/Toony Colors Pro`, `Assets/Resources/DOTweenSettings.asset`. **Added by M0 and M0.1 (branch `chore/foundations`):** `Assets/CatExpress/` with the assemblies `CatExpress.Core` (level model and semantic validator; one marker class), `CatExpress.Levels` (reader, formatter, hash, file checks, migration), `CatExpress.Game` (one marker class), `CatExpress.Editor` (two menu commands) and `CatExpress.Tests.EditMode`; `Data/Levels/` with `lvl-0001.json` to `lvl-0008.json` and `Playlist.json`. **Added as a presentation reference on 2026-11-20:** `Assets/CatExpress/RailReference/` with 333 recovered meshes, 43 recovered materials, 38 textures, 19 sprite records, 10 placeholder shader dependencies, 55 non-music audio clips, two script-free sets of 15 broad reference prefabs, and 23 compact curated model/VFX/environment prefabs.

---

## 3. Technical baseline

| Fact | Value |
|---|---|
| Unity | **2022.3.62f3** (revision 96770f904ca7). **Verified** in `ProjectSettings/ProjectVersion.txt` and in the live Editor. |
| C# | C# 9 (Unity 2022.3). `apiCompatibilityLevel: 6` (.NET Standard 2.1; **unverified**, from memory of the enum). The Unity MCP `execute_code` tool can compile newer syntax (Roslyn, C# 12). **Do not copy that syntax into project scripts.** |
| Render pipeline | Built-in, 3D template. `m_CustomRenderPipeline` is unset. The GDD wants URP 2D (see §5). |
| Editor default behaviour mode | 3D (`m_DefaultBehaviorMode: 0`). Asset serialization: Force Text. Version control: Visible Meta Files. Enter Play Mode Options: off, so a domain reload runs on every Play. |
| Input | Legacy Input Manager (`activeInputHandler: 0`). The Input System package is **not** installed. |
| Colour space | Linear (`m_ActiveColorSpace: 1`) |
| Active build target | StandaloneWindows64 (Unity MCP project info). The Android build module is installed for 2022.3.62f3; the iOS module is not (**verified**, `PlaybackEngines`). |
| Player settings | Product name "Cat Express"; company "DefaultCompany"; no bundle id; orientation Auto Rotation (the GDD wants portrait). |
| Scenes | `Assets/Scenes/SampleScene.unity` only. **Not** in Build Settings (`EditorBuildSettings` has an empty scene list). No boot scene yet. |
| Content loading | `Resources/` only (`DOTweenSettings.asset`). Addressables not installed. |
| Assemblies | Ours: `CatExpress.Core` (`noEngineReferences`; level model and semantic validator), `CatExpress.Levels` (`noEngineReferences`, references Core and `Newtonsoft.Json.dll`; reader, formatter, hash, file checks, migration), `CatExpress.Game` (references Core), `CatExpress.Editor` (Editor only; level menu commands), `CatExpress.Tests.EditMode`. All have autoReferenced off. A PlayMode test assembly comes with its first test (an asmdef with no scripts makes a Console warning). Third-party asmdefs: `DOTween.Modules`, `MoreMountains.*` and `Lofelt.NiceVibrations*` (Feel), `ToonyColorsPro.*` and `KinoBloom.*` (TCP2). |
| Tests | `com.unity.test-framework` 1.1.33. `CatExpress.Tests.EditMode` has smoke, level validator, level format, migration, committed level file and schema drift tests, all passing on 2026-11-20 (69 tests at that date) through the MCP `run_tests` tool. `unity test` refuses while the Editor has the project open. No PlayMode tests yet. |
| Editor automation | **Unity MCP** (CoplayDev "MCP for Unity", HTTP). Instance `Cat Express@659d2ee39f9aeeb5`, connected and idle on 2026-11-20. Unity CLI `1.0.0-beta.13` is on the PATH. The `com.unity.pipeline` package is not installed, so `unity command` cannot drive the running Editor. |
| Installed Editors | `2022.3.62f3` and `6000.3.14f1`. **Never open this project with 6000.3**: it would upgrade the project. |
| Version control | Git, `git-lfs` 3.7.0 installed. `.gitattributes` routes images, audio, models and similar binaries to LFS. The UnityYAMLMerge driver is **not configured** (KI-3). The base is committed on branch `master` (KI-4). |

---

## 4. Packages and add-ons

### 4.1 Unity packages (`Packages/manifest.json` + `packages-lock.json`, **verified**)

Direct dependencies:

| Package | Version | Note |
|---|---|---|
| `com.coplaydev.unity-mcp` | git `#main`, locked at hash `81542a7e86292b5c4c21b1782c5af23b567f45ce` | Editor bridge for AI agents. A **floating branch**: re-resolving can pull newer code (KI-6). |
| `com.unity.nuget.newtonsoft-json` | 3.2.1 | **Direct since 2026-11-20** (M0.1, approved): the level reader depends on it. Before that it came only through `com.coplaydev.unity-mcp`. |
| `com.unity.feature.development` | 1.0.1 | Feature set; pulls in the packages below it |
| `com.unity.textmeshpro` | 3.0.7 | GDD's UI text (Fredoka, §3.5) |
| `com.unity.ugui` | 1.0.0 | UI |
| `com.unity.timeline` | 1.7.7 | Probably unused (removal candidate) |
| `com.unity.visualscripting` | 1.9.4 | Probably unused (removal candidate) |
| `com.unity.collab-proxy` | 2.12.4 | Unity Version Control. The project uses Git (removal candidate). |
| 31 built-in modules | 1.0.0 | Includes many a 2D phone game doesn't need (cloth, terrain, vehicles, wind, vr, xr, umbra, and others). Removal candidates, low value. |

Pulled in by `com.unity.feature.development` (not in the manifest): `com.unity.ide.rider` 3.0.36, `com.unity.ide.visualstudio` 2.0.22, `com.unity.ide.vscode` 1.2.5, `com.unity.test-framework` 1.1.33, `com.unity.testtools.codecoverage` 1.2.6, `com.unity.performance.profile-analyzer` 1.2.3, `com.unity.editorcoroutines` 1.0.0, `com.unity.ext.nunit` 1.0.6 (via the test framework and Rider), `com.unity.settings-manager` 2.1.0 (via code coverage). **`com.unity.nuget.newtonsoft-json` 3.2.1 is different: it is required only by `com.coplaydev.unity-mcp`** (**verified** in the lock; this file said otherwise before 2026-11-20). `com.unity.test-framework` is also required by the MCP package. The lock also has `com.unity.modules.subsystems`. It was made a direct dependency on 2026-11-20 (see the table above); that sentence describes the situation before.

### 4.2 Third-party add-ons in `Assets/`

| Add-on | Location | Version | What it gives us | Fit for Cat Express |
|---|---|---|---|---|
| **Feel** (More Mountains) | `Assets/Feel` | **v3.12** (`Feel/readme.txt`) | MMFeedbacks (feedback players), MMTools, bundled **Nice Vibrations** haptics, demo scenes for Built-in, HDRP and URP | Good fit for juice (GDD §12) and haptics (§10). Its `FeelDemos*` demo folders are not needed by the game. |
| **DOTween** (Demigiant) | `Assets/Plugins/Demigiant/DOTween`, settings in `Assets/Resources/DOTweenSettings.asset` | **Unverified** (readme mentions 1.2.815+ and 2026; free vs Pro not checked) | Tweening | Presentation only (§6). Its `DOTween.Modules` assembly compiles since KI-1 was fixed (2026-11-20). |
| **Toony Colors Pro 2** (JMO Assets) | `Assets/JMO Assets/Toony Colors Pro` | **Unverified** (its docs mention both 2.2 and 2.4.0) | 3D toon shaders, with demos and a Kino Bloom sample | 3D shader pack; the game is 2D sprites. Removal candidate. Produces 2 baseline warnings. |

None of the three has been used by any game code yet.

### 4.3 In the GDD but not installed

URP and a 2D Renderer asset (§19.1), Unity Splines (§19.1), LevelPlay ads, Unity IAP, an analytics package (§19.2, §17), the Input System (not required by the GDD), Addressables (not required). Ads, IAP and analytics are phase 5; the rest are in §5.

---

## 5. GDD vs the project today

Every row that changes a package or a Project Setting **needs Ari's explicit approval** (`AGENTS.md` §1). Nothing in this table has been changed.

| Topic | GDD says | Project is | Change needed |
|---|---|---|---|
| Render pipeline | URP 2D renderer (§19.1) | Built-in; no URP package | Add the URP package and a 2D Renderer asset, then assign it in Graphics and Quality settings |
| Splines | Unity Splines for loop, ring and routes (§19.1) | Not installed | Add `com.unity.splines`, or decide to use the GDD §19.3 distance-along-path model with hand-built paths |
| 2D vs 3D | 2D orthographic, top-down. **Ari's direction (2026-11-20, D14 decision 1): a 2.5D/3D world built from meshes and prefabs, with UI above gameplay, following the earlier game Pixel Pop: an orthographic camera pitched 70° (rotation 70°, 0°, 0°), 9:19.5 camera target, 1080 × 1920 Overlay canvases.** Recorded in the rules files only; the scene camera and Player settings are **not changed**. Pixel Pop runs Unity 6000.3 and URP 17.3; Cat Express stays on 2022.3. GDD §19.1 and plan §4.3 were updated to the tilted camera on 2026-11-20 (in the repo copy of the GDD). **Still flat-2D wording, not changed:** GDD line 9 ("Unity 2D, URP 2D renderer") and §3.5 art style ("seen straight from above"), and plan M2 (2D editor mode, URP 2D, sprite import). D4's URP 2D and 2D-camera items should be revisited before M2. | `SampleScene` camera is perspective (`orthographic: 0`), has a directional light; default behaviour mode is 3D | Switch the Editor to 2D mode and fix the scene camera. In 3D mode imported PNGs default to **Texture**, not Sprite. |
| Orientation | Portrait (§1) | Auto Rotation | Player setting |
| Platforms | iOS and Android phones | Standalone target; Android module present, iOS absent | Install modules in Unity Hub; switch the platform. iOS builds need a Mac or cloud build. |
| Haptics | Haptics on departure, toot, station done (§10) | `MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED` is defined for **Standalone only**; Android and iPhone define lists lack it | Check on the first platform switch that Feel adds it. If not, haptic code won't compile on mobile. (**Unverified**) |
| UI font | Fredoka, check Vietnamese diacritics (§3.5) | TextMeshPro present; no font asset | Create a TMP font asset; check glyph coverage |
| Input | Tap only | Legacy Input Manager | None required. Recorded so nobody assumes the Input System exists. |
| Art and sound | `sprites/` and `sfx/` delivered (§23.3, §23.4) | Not imported. **All 45 files are published with the prototype artifact** (35 sprites, 10 sounds; names and counts match the GDD lists). They are small (for example the train engine is 300×153 px, the grass mat 256×254 px). | Ask Ari whether these are the master files. Then import under `Assets/` (LFS rules apply). Sprite settings and pixels-per-unit need agreeing. |
| Rail presentation reference | n/a | `Assets/CatExpress/RailReference/` contains recovered mesh, material, texture, SFX, VFX and script-free prefab references from the local export. The recovered shaders are placeholder exports and the assets are isolated from gameplay. Full plan and limitations: `Docs/RAIL_REFERENCE_IMPORT_PLAN.md`. | Select useful proportions and assemblies for M3/M4, rebuild production materials with TCP2. |
| Level data | 8 prototype levels (§14.4, §23.2) | None in Unity. **All 8 are embedded in the prototype source** with cells, directions, colours, timetable, capacity and stored solution. (The GDD itself gives full cells for level 3 only, §14.1.) | **Done (M0, M0.1):** extracted from the prototype and converted to the v2 format as `Assets/CatExpress/Data/Levels/lvl-0001.json` to `lvl-0008.json` plus `Playlist.json`. Checked: each solution taps every train once, each colour's carriages equal 3 × its requests, no overlapping or out-of-yard cells, and v2 expands back to the original v1 (`Docs/reference/levels-v1.json`) with nothing lost. See R6, resolved. |
| Tools | `gen_train.py`, `retune_b.py`, `make_sfx.py` (§19.8) | Not in the repository | Not needed for phase 2. Needed from the content pipeline (plan M6). Decide then whether to port or call them (D9). |
| Player identity | n/a | Company "DefaultCompany", no bundle id | Set before the first mobile build |
| Unused add-ons and packages | n/a | TCP2, Visual Scripting, Timeline, collab-proxy, Feel demo folders, many modules | Optional cleanup; needs approval |

---

## 6. Architecture rules (proposed, from GDD §19 and the add-ons we have)

These follow from the GDD's own testing goals (§19.5: the same input gives the same result, and CI replays every level's stored solution). **Proposed**: confirm them before the first game script is written (D5, D10).

1. **Rules are plain C#**, with no `MonoBehaviour` and no `UnityEngine` types. The same code runs the game, the hint, the stuck check and the solver. Enforce it with a separate asmdef that sets `noEngineReferences`, so the solver and CI can run it headless.
2. **Fixed-timestep simulation** with its own clock. Prefer integer tick counts over float seconds, so replays stay stable.
3. **Gameplay timings live in the simulation, on simulation time**: cat flight, the station "done" pause, the stuck grace, crane lift, tunnel and loop-gap rules (values in GDD §19.4 and §5.5). They must **never** be tween or feedback durations, or the CI solution replay (§19.5) cannot be deterministic.
4. **DOTween and Feel are presentation only.** They react to simulation events. The simulation never waits for a tween callback and never reads a tween's state.
5. **One tweening convention** (DOTween or Feel's own MMTween/MMF_Player) for cosmetic motion. Which one is open (D5). Don't mix them in one feature.
6. **Views read state, don't own it.** `TrainView`, `StationView` and the like draw `YardState`, `Loop` and `Stations` (GDD §19.2 layers).
7. **Unity 2022.3 limits:** C# 9 only; `Awaitable` is not available (it arrived in Unity 2023.1). `destroyCancellationToken` and coroutines are available.
8. **Tuning values** (§14.3 levers, §8 prices, §17 economy) are all marked TBD in the GDD. When they are implemented they live in config assets, never as literals in rule code. The location is not created yet.

Layout (names depend on the final game name, D10; `CatExpress` is used provisionally). Git cannot track empty folders, so a folder appears when it gets its first file:

```
Assets/CatExpress/
  Scripts/Core/      exists: pure C# rules + solver (asmdef, noEngineReferences); LevelData/ holds the level model and validator (M0.1); Layout/ (reference layout, loop sizing, routes), Sim/ (simulation, state, events) and Bots/ (replay bot, soft-lock probe) built in M1
  Scripts/Levels/    exists (M0.1): level JSON reader, formatter, hash, checks, migration (asmdef, noEngineReferences, Newtonsoft)
  Scripts/Game/      exists (M0): MonoBehaviours and views (asmdef)
  Scripts/Editor/    exists (M0.1): level menu commands (Editor-only asmdef); the Level Lab window comes in M6
  Tests/EditMode/    exists: smoke, level, schema, reference layout, rule, soft-lock probe and golden replay tests (110 pass, 2026-11-20)
  Tests/PlayMode/    PLANNED
  Data/Levels/       exists (M0.1): lvl-0001.json to lvl-0008.json, Playlist.json
  RailReference/ exists: isolated presentation reference kit; no runtime scripts
  Prefabs/  Scenes/  Art/  Audio/   PLANNED
```

---

## 7. Console baseline (live Editor, 2026-11-20)

"No new Console errors or warnings" means: nothing beyond this list.

**Errors:** none. After KI-1 was fixed (2026-11-20, 00:47) a forced recompile and an enter/exit of Play mode left the Console empty (**verified**, live Editor).

**Transient bridge message:** after a forced refresh or a domain reload the Console can show one `MCP-FOR-UNITY: [WebSocket] Unexpected receive error: WebSocket is not initialised` (a warning from the MCP package while it reconnects; seen after the M0 refresh, **verified**). It is not from our code. It counts as baseline.

**Warnings:** none showing now. Before the fix the Console held these two third-party warnings (**verified**), and they may reappear after a full rebuild or a reimport of TCP2. They count as baseline, not as new:
- `Assets/JMO Assets/Toony Colors Pro/Demo TCP2/Common Demo Assets/Scripts/TCP2_Demo_Interactive_Environment.cs(25,5)`: `CS0618`, `RenderSettings.customReflection` is obsolete.
- `Assets/JMO Assets/Toony Colors Pro/Demo TCP2/TCP2 Demo Assets/Misc/TCP2_Demo_PBS.cs(257,5)`: same `CS0618`.

---

## 8. Known issues

| ID | Issue | State |
|---|---|---|
| **KI-1** | **`DOTween.Modules` did not compile.** `ProjectSettings.asset` defined `DOTWEEN_EPO` for every platform, but the EPO Outline asset is not installed, so `DOTweenModuleEPOOutline.cs` (guarded by `#if DOTWEEN_EPO \|\| EPO_DOTWEEN`) failed with `CS0246`, and `Library/ScriptAssemblies` had no `DOTween.Modules.dll`. **Fixed on 2026-11-20 with Ari's approval (D3, option a):** `DOTWEEN_EPO` was removed from the scripting defines of every platform that had it, through the live Editor (`PlayerSettings.SetScriptingDefineSymbols`), then saved. The other defines are unchanged (`DOTWEEN` everywhere; `MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED` on Standalone). **Verified:** the defines are saved in `ProjectSettings.asset`; `DOTween.Modules.dll` now builds; the Console is empty after a forced recompile; Play mode enters and exits. If EPO Outline is ever installed, `DOTWEEN_EPO` must be added back. | **Fixed** (2026-11-20) |
| KI-2 | Two `CS0618` warnings in third-party TCP2 demo scripts | Baseline, ignore |
| KI-3 | `.gitattributes` routes Unity YAML to `merge=unityyamlmerge`, but `git config merge.unityyamlmerge.driver` is empty. Scene and prefab merges would fall back to a text merge. The tool exists at `C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/Tools/UnityYAMLMerge.exe`. | Open, needs Ari (D2) |
| KI-4 | The repository had **no commits**. At Ari's request the base (docs, `.gitattributes`, `.gitignore`, `Assets/`, `Packages/`, `ProjectSettings/`) was committed to `master` on 2026-11-20, so `master` is the main branch for now. The tooling still reports the main branch as `main`, and there is no remote yet. | Mostly resolved; naming open (D2) |
| KI-5 | `SampleScene` is not in Build Settings | Open, minor |
| KI-6 | `com.coplaydev.unity-mcp` tracks a git branch (`#main`), so it can change when packages re-resolve. The lock pins `81542a7`. | Open, minor |
| KI-7 | Mobile haptics define (see §5) | Unverified |

---

## 9. Risks and open design questions (from a careful read of the GDD)

These are **questions for Ari**, not decisions. They came from a careful read of the GDD and a review with the advisor. On 2026-11-20 the prototype source was read and run headless, which settled some of them (status noted in each row). The measurements are in `Docs/IMPLEMENTATION_PLAN.md` §2.

| ID | Question | Why it matters |
|---|---|---|
| R1 | **Possible tunnel soft-lock.** Trains on the loop all move at the same speed, so the gaps between them never merge. A train waiting in the tunnel counts as "on its way" (§6.6 condition 2), so the stuck check never fires. If every loop train is unmatched and no single gap fits the waiting train, the game could wait forever with no fail panel. Does the 92% loop-size rule (§5.5) guarantee one contiguous gap? **Status: reproduced in the prototype.** `isStuck` ignores tunnel trains, and with the +2 loop booster a headless random game on level 8 hangs with no fail panel (1 in 640 games at `cap` + 2; 2 in 800 at `cap` + 5; none in 320 games without boosters). Details and the exact repro are in the plan §2.4. | A hang with no fail panel is the worst failure for a no-timer game. **Decided 2026-11-20: Ari approved the tunnel-stuck rule (plan S1).** It is tested in M1 with a per-tick invariant, bots with raised `cap`, and a watchdog. GDD §6.6 still describes the old rule; the GDD is outside the repo, so it needs updating there. How boosters and the revive interact with the physical loop is still open (plan S2). |
| R2 | **Solver vs real time.** The solver uses an instant model (§14.2). In real time a train can pass a station during its done pause and have to lap again. | Why the solution-replay CI test (§19.5) must be mandatory and must run the real simulation. |
| R3 | **Hint can dead-end.** §8 describes a heuristic hint ("a train that can leave and fits, preferring a wanted colour"), not backed by the solver. | A hint that steers the player into a loss is a bad experience. Consider using the stored solution. |
| R4 | **Loop size vs capacity boosters.** §5.5 draws the loop for "cap + 2" carriages; the +2 loop booster (§8) and the Extra track revive (+3, §7.2) can raise capacity further. **Status: confirmed in the prototype code** (its loop-sizing knapsack uses `cap + 2` only), and **a cause of R1, not just a visual issue**: trains can never overlap, so extra capacity the loop cannot physically hold makes trains wait in the tunnel forever. Even `cap + 2` does not guarantee a gap, and neither the +2 booster nor the +3 revive can unstick that state. | The GDD §7.2 promise that one revive always unsticks the player fails for this state. Ari decides before the revive is built (plan S2). |
| R5 | **GDD inconsistency.** The §4.2 flowchart checks the path first and loop space second; §6.1 checks loop space first (and says a refused tap is not a toot). **Status: resolved.** The prototype checks loop space, then the Crane, then the path, matching §6.1. | §6.1 is canonical. The §4.2 flowchart should be corrected in the GDD. |
| R6 | **Level data is not in the GDD** except level 3 (§14.1 vs §23.2, which gives only lengths and colours). **Status: resolved.** All 8 levels, with solutions, are embedded in the prototype source. | Extract to JSON (plan M0). |
| R7 | **Python tools are outside the repo** (`gen_train.py`, `retune_b.py`, `make_sfx.py`). **Status: not needed for phase 2.** | Needed from the content pipeline (plan M6); port vs call is undecided (§19.8). |
| R8 | **Fredoka and Vietnamese diacritics** (§3.5) | Check TMP font-asset glyph coverage before committing to the font. |
| R9 | **Game name and mascot name are pending a trademark search** (§22.4). | Renaming namespaces, asmdefs and folders later is costly. See D10. |

---

## 10. Open decisions for Ari

Nothing below has been done. Items marked ⚙ change a package or Project Setting, and need explicit approval.

| ID | Decision |
|---|---|
| D1 | **Done 2026-11-20 (plan M0):** the GDD and the prototype source are copied to `Docs/reference/`. Remaining question: keep or delete the duplicate in Downloads. |
| D2 | Git: the first commit is done (on `master`, 2026-11-20). Still open: keep `master` as the main branch name or rename to `main`? Add a remote? Configure the UnityYAMLMerge driver (a local `git config` change)? |
| D3 ⚙ | **Done 2026-11-20:** KI-1 fixed by removing `DOTWEEN_EPO` (option a), as Ari approved. |
| D4 ⚙ | "Project setup pass" from §5: URP 2D, Splines, 2D mode and a 2D camera, portrait, platform modules and switch, player identity. Approve as one batch or item by item? |
| D5 | One tweening convention: DOTween or Feel's MMTween/MMF_Player? Confirm the proposed architecture rules in §6. |
| D6 ⚙ | Remove unused packages and add-ons (TCP2, Visual Scripting, Timeline, collab-proxy, Feel demos, extra modules)? |
| D7 | **`.claude/rules/*.md` created 2026-11-20** (9 files: `unity-csharp`, `sim-core`, `unity-scenes-prefabs`, `unity-ui`, `unity-assets-config`, `unity-editor-tools`, `unity-tests`, `level-data`, `working-preferences`), from the approved conventions (D14); canvas and camera values added once Pixel Pop was read. **Still open:** `README.md`. `CLAUDE.md` (Project Rules) and `AGENTS.md` (intro and repo map) were updated to list the rules files, with Ari's OK. |
| D8 | Language and formatting preferences for summaries (the template line is still open in `CLAUDE.md` §0). |
| D9 | Level data format: JSON (solver and CI friendly, recommended) or ScriptableObjects (authoring friendly)? The Python tools matter only from plan M6: port or call? (The prototype source is found; see §1.1.) |
| D12 | **Approved 2026-11-20:** the implementation plan (`Docs/IMPLEMENTATION_PLAN.md`) and S1, the tunnel-stuck rule (changes GDD §6.6). **Still open:** S2 (boosters and revive vs the physical loop, before M5), and whether the sprites and sounds published with the prototype are the master files (they are 256–300 px wide; needed before M2). |
| D13 | **Answered 2026-11-20** (all recommendations accepted): level data decisions in `Docs/LEVEL_DATA_DESIGN.md` §13; Newtonsoft becomes a direct dependency when M0.1 starts (⚙ package change, approved); the deviations from GDD §14.1 are accepted and the GDD copy gets a §14.1 update. **Open:** L10 (how often generated levels are hand-edited); generator language is decided at M6. **Built in M0.1** (see the design's §15). |
| D14 | **Answered 2026-11-20** (decisions 2–15 of `Docs/conventions/README.md`; mostly the recommendations): inside-the-column HUD on wide screens; canvas orders Hud 10, Banners 20, Popups 30; Order-in-Layer bands; scenes Boot, Splash, menu, Game in `Assets/CatExpress/Scenes/`; JSON save behind `ISaveService`; five config assets in `Data/Config/`; sim levers hashed with `simVersion`; timings in seconds; dev panel and level hot-reload approved in principle; UI kit first; `.claude/rules/` created; Claude may enter Play mode; old working preferences adopted except where `CLAUDE.md`/`AGENTS.md` conflict (those win); fast test loop skipped. **Decision 1, answered later the same day from Ari's Pixel Pop project (read-only):** UI above gameplay, a **2.5D/3D world from meshes**; Overlay canvases, Scale With Screen Size 1080 × 1920 Expand; orthographic camera at rotation (70°, 0°, 0°), near 0.1, far 50, base ortho size 11 at a 9:19.5 target with aspect compensation 0.5 / 0.5 (recorded in `.claude/rules/unity-ui.md` and `unity-scenes-prefabs.md`). **Open:** the trigger and amount of the end-of-level speed-up Ari wants (a sim rule, hashed; GDD §22). |
| D10 | Namespace and asmdef names: `CatExpress` is used **provisionally** (M0), as the approved plan recommends. A rename later touches three asmdefs, their folders and the namespaces. Final name still depends on the trademark search. |
| D11 | Sub-model delegation rules: recorded in `CLAUDE.md` and `AGENTS.md`. Adjust if they are not what you meant. |

---

## 11. Change log

| Date | Change |
|---|---|
| 2026-11-20 | Created. Filled from the GDD v1.0, the project files and the live Editor. Packages, add-ons, gaps, baseline and decisions recorded. |
| 2026-11-20 | KI-1 fixed with Ari's approval: `DOTWEEN_EPO` removed from the scripting defines of all platforms (Project Settings change). Console baseline updated; D3 closed. |
| 2026-11-20 | First commit: the project base, on `master`, at Ari's request. KI-4 and D2 updated. Commit message format recorded in `CLAUDE.md`. |
| 2026-11-20 | Read the prototype source and ran it headless as an oracle. R5 and R6 resolved, R1 and R4 confirmed in code, R7 narrowed. Level-data and art rows rewritten. Added `Docs/IMPLEMENTATION_PLAN.md` (DRAFT) and `Docs/reference/prototype-oracle.js`. Added D12. |
| 2026-11-20 | Booster probe: R1 reproduced in the prototype with the +2 loop booster (level 8). R1 and R4 rewritten; R4 is a cause of R1. Oracle pinned to artifact version `1794993356-e27e` and its SHA-256. |
| 2026-11-20 | Ari approved the implementation plan (v0.3) and S1, the tunnel-stuck rule. R1 and D12 updated. No code or settings changed. |
| 2026-11-20 | M0 foundations on branch `chore/foundations`: GDD and prototype source copied to `Docs/reference/`; `levels.json` extracted; assemblies `CatExpress.Core`, `CatExpress.Game`, `CatExpress.Tests.EditMode` and 3 smoke tests (pass). D1 done, D10 provisional. No Project Settings or package changes. |
| 2026-11-20 | Added side milestone M0.1 (level data format): `Docs/LEVEL_DATA_DESIGN.md` DRAFT v0.2, reviewed with the advisor. Found that Newtonsoft is required only by the MCP package; corrected §4.1. Added D13. Design only: no code. |
| 2026-11-20 | Ari answered D13: every recommendation accepted (Newtonsoft direct dependency approved, GDD §14.1 deviations accepted, generator language decided at M6). |
| 2026-11-20 | **M0.1 built** on `chore/foundations` (Ari chose to keep M0.1 on this branch): Newtonsoft is a direct dependency (package change, approved); new assemblies `CatExpress.Levels` and `CatExpress.Editor`; level model, validator, reader, formatter, hash and migration; the 8 levels converted to v2 with a playlist; JSON schemas; GDD §14.1 and the decisions log updated; 69 tests pass. |
| 2026-11-20 | Added `Docs/conventions/` (README, UI-AND-PREFABS, SCENES-AND-SERVICES, CONFIG-AND-TUNING): conventions from Sand Drop and Pawtisserie, surveyed by three read-only sub-agents and spot-checked against the old projects' prefabs, scripts and Build Settings. Added D14. |
| 2026-11-20 | Ari answered D14 (decisions 2–15; decision 1 deferred to the Pixel Pop project, with a 2.5D/3D world direction). Created `.claude/rules/` (9 files; D7 partly closed). Recorded the wanted end-of-level speed-up as an open sim rule. Docs and rules files only: no scene, asset, package or setting changed. |
| 2026-11-20 | Read Ari's Pixel Pop project (read-only) and recorded its camera angle (orthographic, 70° pitch), aspect handling (9:19.5 target, base ortho size 11) and canvas setup (Overlay, 1080 × 1920, Expand) in `.claude/rules/unity-ui.md` and `unity-scenes-prefabs.md`. D14 decision 1 answered; §5 "2D vs 3D" row updated. Scene camera and Player settings not changed. |
| 2026-11-20 | At Ari's request, GDD §19.1 (repo copy) and plan §4.3 changed from flat 2D top-down to the tilted orthographic camera. `ReferenceLayout` is unchanged; the M3 spike gains the foreshortening and ray-plane hit-test checks. Remaining flat-2D wording listed in §5. |
| 2026-11-20 | Committed the pending work as three commits on `chore/foundations` (M0.1, rail kit, conventions) and cut `feat/core-rules`. M1 Step 0 done: 16 prototype runs (8 levels, settled and asap) all win; golden traces and reference layout saved in `Data/Levels/Golden/`. 69 EditMode tests still pass; Console has only the known MCP reconnect line. |
| 2026-11-20 | **M1 built** on `feat/core-rules`: `Core/Layout`, `Core/Sim`, `Core/Bots` and three test files. `ReferenceLayout` matches the oracle for all 8 levels; all 16 golden replays win with matching events; the recorded §2.4 game is reported stuck by S1; a 1,280-game probe finds no silent freeze. 110 EditMode tests pass, Console clean. Deviations and ported quirks are in the plan's M1 status. No Play-mode check (nothing Unity-facing yet). |
| 2026-11-20 | Added the isolated presentation reference kit and import plan: all 333 recovered meshes, dependency materials/textures/shaders, 55 non-music clips, two 15-prefab sanitised hierarchy sets, and 23 compact curated model/VFX/environment prefabs created through the live Editor. |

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

**Cat Express** is a hybrid-casual phone puzzle game (portrait, one hand, tap only). Toy trains full of sleeping cats are parked in a crowded yard. The player taps a train and it leaves if nothing is in front of its engine. Leaving trains ride a ring track around the yard and use the left or right tunnel to reach a **loop** with three **stations**. Each carriage carries one cat, and the cat hops off at the station that asks for its colour. Empty trains go home to the cat house. The loop holds a limited number of carriages, so sending trains in the wrong order fills it. There are no timers or move limits. The player loses when nothing can change and no train can leave.

The working title is **pending a store and trademark search** (GDD §22.4). The Unity `productName` is already "Cat Express".

### 1.1 Design source of truth

| | |
|---|---|
| Game design document | `Docs/reference/Cat-Express-GDD.md`, version 1.0, 2026-11-19, 1,004 lines. Copied on 2026-11-20 (plan M0, D1) from `C:\Users\Ari_2\Downloads\Cat-Express-GDD.md`. **The repo copy is now the working copy**; the Downloads file is an unmanaged duplicate that will drift. |
| Behaviour reference | The HTML prototype "Cat Express – Mode B": <https://claude.ai/artifact/TzfTUfegieNBqGcC3pZPRD>. GDD §6 says it matches the prototype; where the two differ, ask Ari. **Its source was read in full on 2026-11-20** (933 lines). It embeds all 8 levels with their solutions, and its 45 art and sound files are published with it. It was also run headless as an oracle; the harness is `Docs/reference/prototype-oracle.js` and the results are in the implementation plan. **Pinned to artifact version `1794993356-e27e`, `index.html` SHA-256 `be0e39a38149cb9bbc57d0b44d505ad2783bbe1222bb45d29a0a64033da649d9`.** The artifact is live and shared by link, so an edit would silently change those results. The source is now copied to `Docs/reference/prototype-modeB.html` (SHA-256 verified identical on 2026-11-20). |
| Implementation plan | [Approved plan v0.3](Docs/IMPLEMENTATION_PLAN.md), including S1. M0 through M4.2 are in `master`. The `spike/engine-lab` merge includes M4 feedback, the adopted two-cell engines and 20-level playlist (M4.1), and Level Lab v0 (M4.2). The app shell, MainMenu shop, lives, and settings are on `feat/m5a-game-flow`. Revive, onboarding, and the remaining outcome design are still planned. |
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

GDD §21 defines six phases. The eight prototype levels run in the Unity Editor's M3 greybox scene.

| Phase (GDD §21) | State |
|---|---|
| 1. Pre-production (lock GDD, names, art list) | In progress. Open items in GDD §22.3–22.4. |
| 2. Unity core: rules, movement, stuck check, boosters, placeholder UI, the 8 prototype levels | M0, M0.1, M1, M2 and **M3** are in `master` (M3 fast-forwarded from `feat/m3-greybox` on 2026-11-21). M3 delivered a prefab-based `Game.unity`, the level database, the 60 Hz controller, yard input, HUD, outcomes and Editor autoplay. **M4 is in `master` with the engine/lab merge**: the ten SFX, haptics through Feel, steam, sparkles, wiggles, train bubbles, loop glow and meter pulse (plan M4). |
| 3–6 | Not started |

The plan for phases 2–6 is in `Docs/IMPLEMENTATION_PLAN.md` (approved v0.3; M0 and M0.1 done on its branch). Its first steps need no Project Settings change (foundations, then the core rules in plain C#).

To try M3, open `Assets/CatExpress/Scenes/Game.unity` and enter Play mode. Use **Autoplay Stored Solution** from the `GameController` Inspector context menu to replay the loaded level. Continue advances through the playlist, and Retry restarts the current level.

The project contains the original `SampleScene`, the M3 `Game` scene with prototype mesh prefabs, the Cat Express assemblies, eight JSON levels with golden traces, the rail reference kit, and the installed Feel, DOTween and TCP2 add-ons.

---

## 3. Technical baseline

| Fact | Value |
|---|---|
| Unity | **2022.3.62f3** (revision 96770f904ca7). **Verified** in `ProjectSettings/ProjectVersion.txt` and in the live Editor. |
| C# | C# 9 (Unity 2022.3). `apiCompatibilityLevel: 6` (.NET Standard 2.1; **unverified**, from memory of the enum). The Unity MCP `execute_code` tool can compile newer syntax (Roslyn, C# 12). **Do not copy that syntax into project scripts.** |
| Render pipeline | **URP 14.0.12, 3D (Forward) renderer** since M2 (2026-11-20, Ari's decision D4a). Assets `Assets/CatExpress/Settings/CatExpress_URP.asset` and `CatExpress_URP_Renderer.asset`, set as the Graphics default and on all six Quality levels (**verified**: `GraphicsSettings.currentRenderPipeline` is URP; a lit probe cube rendered correctly in a preview scene). Before M2 it was Built-in. |
| Editor default behaviour mode | 3D (`m_DefaultBehaviorMode: 0`). Asset serialization: Force Text. Version control: Visible Meta Files. Enter Play Mode Options: off, so a domain reload runs on every Play. |
| Input | Legacy Input Manager (`activeInputHandler: 0`). The Input System package is **not** installed. Installing URP added render-pipeline debug axes (`Enable Debug Button 1/2` and similar) to `ProjectSettings/InputManager.asset`; the package does this itself and it is harmless. |
| Colour space | Linear (`m_ActiveColorSpace: 1`) |
| Active build target | **Android** (Ari switched it; the live Editor reports `activeBuildTarget` Android, **verified** 2026-11-20). The target is stored in `Library`/`UserSettings`, not in a tracked file. The iOS module is not installed (**verified**, `PlaybackEngines`). |
| Player settings | Product name "Cat Express". **Temporary** company "TempStudio" and Android bundle id `com.tempstudio.catexpress` (set in M2; replace when the name is final, D10). Orientation **Portrait** only (all other rotations off). |
| Scenes | Start `Assets/CatExpress/Scenes/Boot.unity` in Editor Play for the app flow. Boot opens Splash, then Game on a fresh save or the imported `Assets/CatExpress/Scenes/MainMenu.unity` on a return visit. Game's Home action and the final win return to that same scene. AppFlow uses exact scene paths. Game and Level Lab also play directly. The Build Settings scene list is empty and transitions use the Editor scene-loader fallback. |
| Progress save | App sessions save the current level by stable ID, first-launch status, playlist completion, wallet, heart refill clock, booster stock, and settings in versioned `cat-express-save.json` under Unity's persistent data path. The v2 migration preserves v1 progress. Direct Game, Level Lab, and developer autoplay runs do not award progress. |
| MainMenu | The imported `Assets/CatExpress/Scenes/MainMenu.unity` provides the Home sign and foreground, Shop/Home/Gallery navigation, scrollable Shop, and popup layer. On Home, a Cat Express engine and two carriages cross on a full-width rail at the top of the blue background. Each pass picks left or right and a different coat from the five gameplay colours. The stage is tilted -10 degrees on X. Reduce Motion parks the train on the track. It uses Cat Express's EventSystem, transition, save, level database and economy. Gallery and the station chest are locked. The Shop offers simulated coin packs and bundles and uses saved coins for Crane and +2 Loop offers. The lives panel offers one free full refill, coin-funded full refills, and one-heart simulated rewarded refills. Settings provide independent sound, music, haptics and motion controls. The earlier prefab-based layout is archived as `Assets/CatExpress/Scenes/Archive/PrototypeMainMenu.unity`. The imported assets are grouped under `Assets/CatExpress/Art/Menu`, `Data/Menu`, `Prefabs/Menu`, and `Scripts/Game/Menu`. Both Lilita One atlases use the same font source in `Art/Fonts/LilitaOne`. |
| Menu economy | `Data/Config/EconomyConfig.asset` holds the initial tuning. Players start with 1,000 coins, 5 hearts and one of each booster. Hearts refill every 30 minutes, paid full refills cost 300 coins, and a win grants 20 coins plus 10 without toots. Final loss or a confirmed in-progress restart or departure costs one heart. Sound, haptics, and reduced-motion settings affect gameplay. The music preference is saved for a future music track. |
| Loading overlay | The persistent `TransitionScreen` prefab renders a silhouette train crossing a curved miniature landscape, with scrolling pines, houses and cacti. A sun and moon set the dawn palette for gameplay and the dusk palette for Home. The train repeats full left-to-right passes during long loads, and the overlay waits for the train in view to finish its pass (`trainDuration`, 2.65 s) before it reveals the destination, so every transition lasts at least one pass. The label reads "Loading" with three animated dots (`dotInterval`). The dome is 15% smaller than the first version (`radiusScale` 0.3808) and its underside is nearly flat (`baseBulge` 0.07). Reduce Motion skips the wait, shows "Loading..." and parks the train under the destination sky. |
| Board terrain | **Open-nature look, not the GDD's wooden table (D16).** On paired-tunnel boards the station loop sits on a raised grass plateau (`PlateauSettings`, default 0.5 world units) over an open grass field. Core computes the layout in stage pixels (`PlateauSpec`, `PlateauLayout`: flat top, yard-facing ramp, back hillside, keep-out rectangles, `HeightAt`). `BoardView` adds `PlateauLayout.HeightAt(stageY)` to every projected position through one `Project` helper, so rails, stations, trains, passengers and the depot follow the plateau while the yard stays at 0 and tap picking (a plane at Y=0) is unchanged. `TerrainShape` and `PlateauTerrain` build the plateau mesh in code from the layout: a rock cliff with a bright grass lip facing the yard, banks beside each yard arch, a back hill taller than the output arch crowns with a notch cut behind each output arch (the wall below the roof line is dark, so the arch reads as a tunnel into the mountain), and soft noise on the edges. `TerrainDressing` (Core) scatters trees, bushes, rocks, grass and flowers deterministically from the level id and keeps them off the rails, yard, stations and arches; `DressingSettings` holds counts and prefab lists. Tunables are serialized on `BoardView` in `Board.prefab` and win over the C# defaults. |
| Content loading | `GameController` loads ready level JSON from serialized `TextAsset` references in `Assets/CatExpress/Data/LevelDatabase.asset`, generated from the playlist by **CatExpress > Levels > Rebuild level database**. Resource assets include DOTween and the imported TMP default resources. |
| Assemblies | `CatExpress.Core` and `CatExpress.Levels` have `noEngineReferences`. Levels references Core and Newtonsoft. `CatExpress.Game` references Core, Levels, uGUI, TMP and, since M4, `DOTween.Modules`, `MoreMountains.Feedbacks` and `MoreMountains.Feedbacks.NiceVibrations` (DOTween core is an auto-referenced DLL). The menu presentation scripts in `Assets/CatExpress/Scripts/Game/Menu` compile directly into `CatExpress.Game`. `CatExpress.Editor` contains the Editor-only level commands. Tests use `CatExpress.Tests.EditMode` and `CatExpress.Tests.PlayMode`. |
| Tests | Test Framework 1.1.33. EditMode covers rules, data, golden traces, board projection and safe-area layout. PlayMode loads the real scene for playlist autoplay, grid taps, boosters, outcome panels and restart or reload. Run through Unity MCP while the Editor has the project open. |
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
| `com.unity.render-pipelines.universal` | 14.0.12 | **Added in M2** (2026-11-20, approved, D4a). Pulls in `render-pipelines.core`, `shadergraph`, `burst` and `universal-config`. |
| `com.unity.splines` | 2.9.2 | **Added in M2** (2026-11-20, approved, D4b). Optional for authoring; the simulation uses its own `Route` paths. Pulls in `mathematics` and `settings-manager`. |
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
| **Toony Colors Pro 2** (JMO Assets) | `Assets/JMO Assets/Toony Colors Pro` | **Unverified** (its docs mention both 2.2 and 2.4.0) | 3D toon shaders, with demos and a Kino Bloom sample | 3D toon shaders. Fits the 2.5D/3D world (Ari's direction) and the plan to rebuild production materials with it; **keep** (D6 decision). Produces 3 baseline warnings (§7). |

None of the three has been used by any game code yet.

### 4.3 In the GDD but not installed

LevelPlay ads, Unity IAP, an analytics package (§19.2, §17), the Input System (not required by the GDD), Addressables (not required). Ads, IAP and analytics are phase 5; the rest are in §5.

---

## 5. GDD vs the project today

Every row that changes a package or a Project Setting **needs Ari's explicit approval** (`AGENTS.md` §1). Rows marked **Done (M2)** were approved and applied on 2026-11-20 on branch `chore/project-setup`; the other rows have not been changed.

| Topic | GDD says | Project is | Change needed |
|---|---|---|---|
| Render pipeline | 2.5D tilted camera (§19.1, updated 2026-11-20) | **Done (M2):** URP 14.0.12 with the 3D Forward renderer; assets in `Assets/CatExpress/Settings/`; Graphics default and all six Quality levels assigned | Per-quality-level assets for mobile later |
| Splines | Unity Splines for loop, ring and routes (§19.1) | **Done (M2):** `com.unity.splines` 2.9.2 installed (Ari chose to add it). The simulation still uses its own `Route` paths. | Nothing |
| 2D vs 3D | D14 decision 1: 2.5D world with meshes and prefabs, with Overlay UI above it. | `Game.unity` uses an orthographic camera with 0.1–50 clip planes and a 9:19.5 target. `BoardCamera` sets its own rotation and position from `Data/Config/CameraLayout.asset` (the scene instance's saved transform is overridden): pitch 58° (was 70°), distance 18, a 4.2-unit base size with a 4.0 minimum, 0.5 tall/wide compensation, the bottom of the stage (the same point for every level) held at 0.085 of the safe-area height above the safe area's bottom edge, and the zoom budgeted against the safe area rather than the full screen (`GameController` calls `FrameBottom` after each board build; `BoardProjection.FrameFor` and `AnchorShift` are the pure maths), and taps matched to a cell at 0.3 above the yard so a roof tap picks its own cell. HUD and popup canvases use 1080 × 1920 Expand. | GDD header and §3.5 still contain older flat-2D wording. |
| Tunnel and station layout | GDD v1.0 and the prototype use one tunnel pair. | `GameController` enables `ReferenceLayout.ComputePaired`. Horizontal departures use the tunnel in their direction of travel. Vertical departures use the tunnel on their side of the yard. Both routes share one queue and loop capacity, and each checks the gap at its own join point. Platforms occupy 2 × 2 cells within a 6 × 4 board. Straight and quarter-turn rail tiles form the rectangular loop, and trains follow that geometry while delivering to matching colours. | The paired layout is the gameplay test baseline. The original layout is deprecated. |
| Orientation | Portrait (§1) | **Done (M2):** Portrait only | Nothing |
| Platforms | iOS and Android phones | Android is the active build target (Ari switched it); the iOS module is absent | Install the iOS module in Unity Hub when needed. iOS builds need a Mac or cloud build. |
| Haptics | Haptics on departure, toot, station done (§10) | **Verified (M2), KI-7 closed:** after the Android switch, Feel's own installer added `MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED` to the Android defines (now `DOTWEEN;MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED`). iPhone not checked (module absent). | Re-check when the iOS module is installed |
| UI font | Fredoka, check Vietnamese diacritics (§3.5) | The M3 HUD uses the installed Lato TMP asset as a placeholder. TMP Essential Resources were imported for the HUD. | Create the production TMP font asset and check glyph coverage. |
| Input | Tap only | Legacy Input Manager | None required. Recorded so nobody assumes the Input System exists. |
| Art and sound | `sprites/` and `sfx/` delivered (§23.3, §23.4) | Not imported. **All 45 files are published with the prototype artifact** (35 sprites, 10 sounds; names and counts match the GDD lists). They are small (for example the train engine is 300×153 px, the grass mat 256×254 px). | Ask Ari whether these are the master files. Then import under `Assets/` (LFS rules apply). Sprite settings and pixels-per-unit need agreeing. |
| Rail presentation reference | n/a | `Assets/CatExpress/RailReference/` contains recovered meshes, materials, textures, SFX, VFX and script-free prefabs. M3 nests curated engine, carriage and yard ring tiles with Cat Express's Painted Steel URP shader and uses selected recovered meshes for the other models. The playable grid stays clear of track. See `Docs/RAIL_REFERENCE_IMPORT_PLAN.md` for the prefab mapping. The source kit still contains placeholder shaders and two Built-in `Standard` materials that render magenta in URP. | Keep the kit immutable. Replace recovered geometry in the playable prefabs before release unless distribution rights are documented. |
| Level data | 8 prototype levels (§14.4, §23.2) | None in Unity. **All 8 are embedded in the prototype source** with cells, directions, colours, timetable, capacity and stored solution. (The GDD itself gives full cells for level 3 only, §14.1.) | **Done (M0, M0.1):** extracted from the prototype and converted to the v2 format as `Assets/CatExpress/Data/Levels/lvl-0001.json` to `lvl-0008.json` plus `Playlist.json`. Checked: each solution taps every train once, each colour's carriages equal 3 × its requests, no overlapping or out-of-yard cells, and v2 expands back to the original v1 (`Docs/reference/levels-v1.json`) with nothing lost. See R6, resolved. |
| Tools | `gen_train.py`, `retune_b.py`, `make_sfx.py` (§19.8) | Not in the repository | Not needed for phase 2. Needed from the content pipeline (plan M6). Decide then whether to port or call them (D9). |
| Player identity | n/a | **Temporary (M2):** company "TempStudio", Android bundle id `com.tempstudio.catexpress` | Replace both when the game name is final (D10) |
| Unused add-ons and packages | n/a | Visual Scripting, Timeline, collab-proxy, Feel demo folders, many modules. TCP2 stays (it fits the 3D look). | Cleanup postponed by Ari (D6, "not now") |

---

## 6. Architecture rules (proposed, from GDD §19 and the add-ons we have)

The M4.1 Core and Levels spike accepts optional `rules.engineCells` (1 by default, or 2). Trains have one to five passenger carriages. Engine cells occupy physical track space and carry no cats. The eight prototype levels retain their one-cell engines and existing hashes. For a two-cell engine, `BoardView` draws one rigid engine from the `TrainEngineLong.prefab` variant across car slots 0 and 1; one-cell levels still use `TrainCar.prefab` unchanged. Eight two-cell copies of the prototype levels (`lvl-0009` to `lvl-0016`) live in `Data/Levels/Drafts/`, outside the playlist, and are played from the Level Lab. **Ari adopted two-cell engines on 2026-11-24 (D15).** Ari approved the layout on 2026-11-25. The 20-level two-cell playlist is the normal Play path. The original eight files are archived in `Data/Levels/Regression/`. Gameplay tests replay the production playlist on the paired layout.

The production curve was checked with 300 random-bot runs per level on the paired-tunnel layout. Slots 1–9 range from 72–100% wins. Slots 10 and 11 are 59% and 100%, slots 12–15 fall from 72% to 46%, slot 16 returns to 90%, and slots 17–20 fall from 36% to 19%. This measures random play. The level files retain their `reference-layout-1` metrics for the Level Lab.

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

Ordinary Unity Play starts the two-cell playlist at `lvl-0017`. Use the Level Lab's **Level to play** picker to open any playlist level or draft by ID and name. The paired station loop is two tiles deep, with no empty rows above or below the decks. Active decks use the same coat hues as the trains, with brightness calibrated for their lighting response. The enlarged tunnel views add straight interior rails and a floor shadow that deepens inside the mouth. Trains fade in and out per car without changing their simulation routes.

```
Assets/CatExpress/
  Scripts/Core/      exists: pure C# rules + solver (asmdef, noEngineReferences); LevelData/ holds the level model and validator (M0.1); Layout/ (reference layout, loop sizing, routes), Sim/ (simulation, state, events) and Bots/ (replay bot, soft-lock probe) built in M1
  Scripts/Levels/    exists (M0.1): level JSON reader, formatter, hash, checks, migration, and the M4.2 Level Lab v0 authoring helpers (asmdef, noEngineReferences, Newtonsoft)
  Scripts/Game/      M3 controller, level database, board projection and paths, camera, world views and HUD
  Scripts/Editor/    level-file commands, level database generation and the M4.2 Level Lab v0 window
  Tests/EditMode/    smoke, level, schema, layout, rules, soft-lock, golden replay, camera and safe area
  Tests/PlayMode/    M3 scene, autoplay, input, boosters and outcomes
  Data/Levels/       production playlist and 20 levels (lvl-0017 to lvl-0036); Regression/ archives lvl-0001 to lvl-0008; Drafts/ holds lvl-0009 to lvl-0016 outside the playlist
  RailReference/    immutable presentation reference kit with prototype mesh dependencies
  Data/Config/      CameraLayout.asset
  Prefabs/          world and UI prefabs, including mesh models for the prototype
  Scenes/           Game.unity
  Art/Greybox/      original placeholder materials
  Art/Models/       Painted Steel URP shader, model materials and two readable rail tile meshes
  Audio/            PLANNED
```

---

## 7. Console baseline (live Editor, 2026-11-20)

"No new Console errors or warnings" means: nothing beyond this list.

**Errors:** none. After KI-1 was fixed (2026-11-20, 00:47) a forced recompile and an enter/exit of Play mode left the Console empty (**verified**, live Editor).

**Transient bridge message:** after a forced refresh or a domain reload the Console can show one `MCP-FOR-UNITY: [WebSocket] Unexpected receive error: WebSocket is not initialised` (a warning from the MCP package while it reconnects; seen after the M0 refresh, **verified**). It is not from our code. It counts as baseline.

**MCP restart message:** restarting the Unity MCP server can leave repeated `MCP-FOR-UNITY: Failed to stop HTTP server or no server was running` warnings (38 seen on 2026-11-21, **verified**, live Editor). They come from the MCP package, not our code, and count as baseline. Clear the Console before a check.

**Warnings:** none showing after the last domain reload. These third-party warnings (**verified**) appear on a full recompile of TCP2 and count as baseline, not as new:
- `Assets/JMO Assets/Toony Colors Pro/Demo TCP2/Common Demo Assets/Scripts/TCP2_Demo_Interactive_Environment.cs(25,5)`: `CS0618`, `RenderSettings.customReflection` is obsolete.
- `Assets/JMO Assets/Toony Colors Pro/Demo TCP2/TCP2 Demo Assets/Misc/TCP2_Demo_PBS.cs(257,5)`: same `CS0618`.
- **Since URP (M2):** `Assets/JMO Assets/Toony Colors Pro/Scripts/TCP2_PlanarReflection.cs(401,6)`: `CS0618`, `UniversalRenderPipeline.RenderSingleCamera` is obsolete. TCP2 compiles its URP code path now that URP exists.

**After M2** (2026-11-20, live Editor): the Console was empty after the pipeline switch except the MCP reconnect line; 110 EditMode tests passed; Play mode was entered and exited twice with an empty Console. One warning came from my own probe (`Releasing render texture that is set as Camera.targetTexture!`) and is not a project issue.

**After M3** (2026-11-20, live Editor): 117 EditMode and 3 PlayMode tests passed. All eight settled autoplay runs won through the scene controller and matched the golden event streams. The tests covered pointer-to-carriage input, boosters, the fail panel, Retry and scene reload. A portrait Game View check confirmed the HUD labels and button raycasts. Play Mode re-entry started level 1 with all trains parked, zero loop load and both boosters available. The Console showed zero errors and warnings at the final check.

**After the prototype mesh setup** (2026-11-20, live Editor): EditMode and PlayMode suites passed, including the eight golden replays and checks for all five route meshes on each level. Portrait camera captures were checked on levels 1 and 8, including moving trains. The prefab mesh and material references resolved, and the Console showed zero errors and warnings at the final check.

**After the train livery and yard grid update** (2026-11-20, live Editor): EditMode and PlayMode suites passed. The eight replays checked the yard rail count, cell centers and travel directions. The Painted Steel shader compiled and the curated prefab references resolved. The portrait yard was checked in Play Mode, including re-entry. The final Console showed zero errors and warnings.

**After moving the rail tiles to the yard perimeter** (2026-11-20, live Editor): EditMode and PlayMode suites passed. All eight replays checked the outer tile count and end-to-end joins and confirmed that the old grid rail group is absent. Portrait checks covered levels 1 and 8 and a train departing around the ring. The final Console showed zero errors and warnings.

**After adding the paired tunnels and station grid** (2026-11-20, live Editor): EditMode and PlayMode suites passed. The eight stored solutions won in paired mode. PlayMode checks covered both portal routes, two-cell station spacing, matching-colour deliveries and the original prototype traces in legacy mode. The final portrait capture and junction prefab references were checked. The final Console showed zero errors and warnings.

**After enlarging the platforms and squaring the station loop** (2026-11-20, live Editor): EditMode and PlayMode suites passed. All eight stored solutions won on the rectangular loop. The level 8 portrait check showed centred decks and a train following a curved corner. The final Console showed zero errors and warnings.

**After M4** (2026-11-21, live Editor, checked by Pylon): 220 EditMode and 5 PlayMode tests passed, including both eight-level replay paths and a feedback test on levels 1 and 8 that checks the sound cues fire. The Console showed zero errors and warnings. Portrait captures showed steam, the "Toot!", "!" and "No room!" bubbles, sparkles, loop glow and the meter flash. Scene reload and Play re-entry returned level 1 with no leftover bubbles, particles or voices. **Not checked:** how the sound and haptics feel (no device).

**After the loop glow strip** (2026-11-24, live Editor, run by Helix, checked by Pylon): 262 EditMode and 11 PlayMode tests passed, including both eight-level replay paths. The Console showed zero errors and warnings. Level 8 captures at empty, 3/7, 5/7, 7/7 and a "No room!" tap showed the strip under the rails, with trains and steam drawn over it. Five level reloads and a Play re-entry left one strip and no leftover glow.

**After the two-cell engine spike and Level Lab v0** (2026-11-24, live Editor, branch `spike/engine-lab`, run by Helix, checked by Pylon): 288 EditMode and 12 PlayMode tests passed, including the 16 golden replays. All eight two-cell drafts won in Play mode through the Level Lab play path with their stored solutions, with cats leaving only from carriages. Level 8 with one-cell engines was pixel-identical at tick 0. The Console showed no errors from project code. Unity Test Framework 1.1.33 can log a `NullReferenceException` in `PlaymodeLauncher.BackgroundWatcher` when stopping Play after a test run.

**Test runner cleanup** (2026-11-25, live Editor): The same exception recurred on ordinary Play stops while a hidden `Code-based tests runner` object remained in memory with a null runner. Removing that transient object in Edit mode cleared the error for two consecutive ordinary Play cycles. The Game scene stayed clean and the package version stayed at 1.1.33.

**First M5a app shell** (2026-11-25, live Editor): 296 EditMode and 15 PlayMode tests passed. App-flow tests used isolated memory saves and covered both Boot routes, Continue, Retry, saved-level resume, playlist completion and direct Game isolation. A separate Play re-entry started with no app session. Home rendered at 1080 × 1920 and at 665 × 916 with the button inside the safe area. The loading cover rendered at 1080 × 1920. The first full PlayMode run hit Windows memory pressure, then passed after unused Unity assets were unloaded.

**Home train presentation adjustment** (2026-11-25, live Editor): All seven App Flow PlayMode cases passed. The train test checks the selected direction and a change of coat between passes. Reviewed leftbound and rightbound portrait captures with the rail at the top edge of the blue band.

**Home train display** (2026-11-25, live Editor): 303 EditMode and 18 PlayMode cases passed across runs. The new Home test checks the locomotive and two carriages, track coverage, crossing, reduced motion and tab visibility. Reviewed the 1284 x 2778 Play render and checked rail coverage at simulated 9:16 and 16:9 camera aspects. The Unity Console was clear after re-entry.

**MainMenu import cleanup** (2026-11-25, live Editor): 303 EditMode and 17 PlayMode tests passed after the move. The archived and production scenes retained their GUIDs and scene contents. A separate Play entry verified the production menu at its new path, the shared Lilita One source, and the legacy input module. The Unity Console was clear.

**Imported MainMenu relink** (2026-11-25, live Editor): 303 EditMode and 17 PlayMode tests passed. The play tests check the imported scene path, saved-level round trip, completion, input blocking, settings persistence, purchases and refills. Reviewed the imported menu at 1284 x 2778 after a separate Play re-entry. The Unity Console was clear after review.

**Sand Drop MainMenu port** (2026-11-25, live Editor): 303 EditMode tests passed. All 17 PlayMode cases passed across runs after Windows memory pressure interrupted the complete suite. New checks cover purchase confirmation and cancellation, modal input blocking, booster stock carryover, settings restoration, zero-heart entry gating, free and coin refills, the simulated one-heart refill, and confirmed departure. Reviewed the Home, Shop and Lives screens in portrait with Lilita One. Play re-entry used an isolated memory save.

**Watch item (2026-11-24):** two unexplained script reloads interrupted Play sessions and one PlayMode run; nothing on disk was found to have changed. Reloading scripts before a PlayMode run avoids a stale test job. Cause unknown.

**PlayMode test runner side effect:** a PlayMode run writes its fast-play flags into `ProjectSettings/EditorSettings.asset` (and creates `ProjectSettings/SceneTemplateSettings.json`). The live Editor setting stays off. Restore `EditorSettings.asset` from git after a PlayMode run and never commit the change.

---

## 8. Known issues

| ID | Issue | State |
|---|---|---|
| **KI-1** | **`DOTween.Modules` did not compile.** `ProjectSettings.asset` defined `DOTWEEN_EPO` for every platform, but the EPO Outline asset is not installed, so `DOTweenModuleEPOOutline.cs` (guarded by `#if DOTWEEN_EPO \|\| EPO_DOTWEEN`) failed with `CS0246`, and `Library/ScriptAssemblies` had no `DOTween.Modules.dll`. **Fixed on 2026-11-20 with Ari's approval (D3, option a):** `DOTWEEN_EPO` was removed from the scripting defines of every platform that had it, through the live Editor (`PlayerSettings.SetScriptingDefineSymbols`), then saved. The other defines are unchanged (`DOTWEEN` everywhere; `MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED` on Standalone). **Verified:** the defines are saved in `ProjectSettings.asset`; `DOTween.Modules.dll` now builds; the Console is empty after a forced recompile; Play mode enters and exits. If EPO Outline is ever installed, `DOTWEEN_EPO` must be added back. | **Fixed** (2026-11-20) |
| KI-2 | Three `CS0618` warnings in third-party TCP2 scripts (two demos, plus `TCP2_PlanarReflection` since URP) | Baseline, ignore |
| KI-3 | `.gitattributes` routes Unity YAML to `merge=unityyamlmerge`, but `git config merge.unityyamlmerge.driver` is empty. Scene and prefab merges would fall back to a text merge. The tool exists at `C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/Tools/UnityYAMLMerge.exe`. | Open, needs Ari (D2) |
| KI-4 | The repository had **no commits**. At Ari's request the base (docs, `.gitattributes`, `.gitignore`, `Assets/`, `Packages/`, `ProjectSettings/`) was committed to `master` on 2026-11-20, so `master` is the main branch for now. The tooling still reports the main branch as `main`. **Correction (2026-11-20): a remote exists.** `origin` is `https://github.com/awithedino/Cat-Express.git`; `origin/master` is at the first commit and **`origin/feat/core-rules` was pushed at commit `7e33959`**, which includes the recovered third-party rail kit (LFS) and the conventions docs. Claude did not push it, and could not check the repository's visibility (`gh` is not installed). Local `master` is ahead of `origin/master`. | Mostly resolved; naming open (D2). Rail kit on the remote: Ari confirmed the repository is private (KI-8 closed). |
| KI-5 | Boot, Splash, MainMenu and Game route in the Editor. The Build Settings scene list is empty. | Open for the player scene list, which requires Ari's explicit approval |
| KI-6 | `com.coplaydev.unity-mcp` tracks a git branch (`#main`), so it can change when packages re-resolve. The lock pins `81542a7`. | Open, minor |
| KI-7 | Mobile haptics define (see §5) | **Fixed/verified (M2):** Feel added the define on Android; iPhone unchecked |
| KI-8 | `Assets/CatExpress/RailReference/` holds recovered Railbound assets. It is committed with LFS to a repository Ari confirmed is private. The prototype uses nested curated prefabs, direct mesh references and two readable rail mesh copies. The board's nature pieces (`Prefabs/Environment/Nature`, nine prefabs, and the toon materials in `Art/Materials/Toon/Nature`) use RailReference tree, bush, rock, grass and flower meshes and fall under the same limit. | **Release blocker:** Replace the prototype asset dependencies before distribution unless distribution rights are documented. **Ari (2026-11-21):** agents may use the kit freely while the project is a private prototype awaiting PO approval; assets get replaced if it is approved, and the project is deleted if not. Since 2026-11-22 the baked palette textures in `Art/Textures/Baked/` and the derived carriage mesh are made from the kit's masks and meshes, so they are covered by this blocker too. |
| KI-9 | `MOREMOUNTAINS_NICEVIBRATIONS_INSTALLED` is defined for Android and Standalone, not iPhone (the iOS module is not installed). Without it, `HapticPlayer` cannot set per-pulse amplitude, so the clickety-clack would play at one strength on iOS. | Open, fix when iOS is set up (scripting define, needs Ari) |
| KI-11 | The yard's tunnel arches overlapped the station loop on tall yards. The paired station loop now uses two rows instead of four. The 6×7 boss has about 59 pixels of clearance in a 540×1170 portrait capture. | Fixed in the two-cell review layout |
| KI-12 | Station decks appeared brighter than the train paint for the same coat. The station prefab now scales the active coat tint to 0.70 to match the rendered roofs. Shadows on neighbouring cars remain a separate readability question (GDD §3.3 and §20). | Deck tint calibrated. Shadow readability open |
| KI-10 | M4 feedback follow-ups found in review: (1) the loop glow replaces the rail materials' base colour, so rails and sleepers turn one flat colour (the prototype draws a translucent stroke); (2) steam keeps puffing after the level ends; (3) a second departure within the burst window cuts short the first train's 3-puff burst. | (2) and (3) **fixed** 2026-11-22 (`SteamSchedule.Steams(..., ended)`, per-train `SteamBurstSchedule`, tested). (1) **fixed** 2026-11-24: the rails are no longer tinted; a soft translucent strip (`LoopGlowStrip.prefab`, `RibbonView`, unlit transparent `LoopGlow.mat`) lies under the station loop and shows green, amber or red by fill. Open for Ari: the green at low fill is faint, full red is the loudest thing on screen, and the "No room!" flash from amber only reaches orange (values in `FeedbackConfig`, Ari's to change). |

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
| R8 | **Fredoka and Vietnamese diacritics** (§3.5) | Check TMP font-asset glyph coverage before committing to the font. The placeholder Lato font has no "✓", so the M4 station sign reads "Thanks!"; restore "✓ thanks!" with the M5 font. |
| R9 | **Game name and mascot name are pending a trademark search** (§22.4). | Renaming namespaces, asmdefs and folders later is costly. See D10. |

---

## 10. Open decisions for Ari

Nothing below has been done. Items marked ⚙ change a package or Project Setting, and need explicit approval.

| ID | Decision |
|---|---|
| D1 | **Done 2026-11-20 (plan M0):** the GDD and the prototype source are copied to `Docs/reference/`. Remaining question: keep or delete the duplicate in Downloads. |
| D2 | Git: the first commit is done (on `master`, 2026-11-20). Still open: keep `master` as the main branch name or rename to `main`? Add a remote? Configure the UnityYAMLMerge driver (a local `git config` change)? |
| D3 ⚙ | **Done 2026-11-20:** KI-1 fixed by removing `DOTWEEN_EPO` (option a), as Ari approved. |
| D4 ⚙ | **Answered and applied 2026-11-20 (M2):** (a) URP with the 3D renderer; (b) keep the Editor in 3D mode and add Splines; (c) Ari had already switched the build target to Android, and approved locking portrait; (d) a temporary identity, company "TempStudio" and bundle id `com.tempstudio.catexpress`. Art and sound import is **postponed** to M3/M4 (the world is meshes and the rail kit has its own SFX; confirmed by Ari the same day; the sprite-master question stays open until then). Ari also accepted the substitute done-when (a lit probe cube under URP, not "a 2D scene shows a sprite") and the package-made side effects (debug input axes, the Android haptics define, 9 Feel demo materials). |
| D5 | One tweening convention: DOTween or Feel's MMTween/MMF_Player? Confirm the proposed architecture rules in §6. |
| D6 ⚙ | Remove unused packages and add-ons (TCP2, Visual Scripting, Timeline, collab-proxy, Feel demos, extra modules)? |
| D7 | **`.claude/rules/*.md` created 2026-11-20** (9 files: `unity-csharp`, `sim-core`, `unity-scenes-prefabs`, `unity-ui`, `unity-assets-config`, `unity-editor-tools`, `unity-tests`, `level-data`, `working-preferences`), from the approved conventions (D14); canvas and camera values added once Pixel Pop was read. **Still open:** `README.md`. `CLAUDE.md` (Project Rules) and `AGENTS.md` (intro and repo map) were updated to list the rules files, with Ari's OK. |
| D8 | Language and formatting preferences for summaries (the template line is still open in `CLAUDE.md` §0). |
| D9 | Level data format: JSON (solver and CI friendly, recommended) or ScriptableObjects (authoring friendly)? The Python tools matter only from plan M6: port or call? (The prototype source is found; see §1.1.) |
| D12 | **Approved 2026-11-20:** the implementation plan (`Docs/IMPLEMENTATION_PLAN.md`) and S1, the tunnel-stuck rule (changes GDD §6.6). **Still open:** S2 (boosters and revive vs the physical loop, before M5), and whether the sprites and sounds published with the prototype are the master files (they are 256–300 px wide; needed before M2). |
| D13 | **Answered 2026-11-20** (all recommendations accepted): level data decisions in `Docs/LEVEL_DATA_DESIGN.md` §13; Newtonsoft becomes a direct dependency when M0.1 starts (⚙ package change, approved); the deviations from GDD §14.1 are accepted and the GDD copy gets a §14.1 update. **Open:** L10 (how often generated levels are hand-edited); generator language is decided at M6. **Built in M0.1** (see the design's §15). |
| D14 | **Answered 2026-11-20** (decisions 2–15 of `Docs/conventions/README.md`; mostly the recommendations): inside-the-column HUD on wide screens; canvas orders Hud 10, Banners 20, Popups 30; Order-in-Layer bands; scenes Boot, Splash, menu, Game in `Assets/CatExpress/Scenes/`; JSON save behind `ISaveService`; five config assets in `Data/Config/`; sim levers hashed with `simVersion`; timings in seconds; dev panel and level hot-reload approved in principle; UI kit first; `.claude/rules/` created; Claude may enter Play mode; old working preferences adopted except where `CLAUDE.md`/`AGENTS.md` conflict (those win); fast test loop skipped. **Decision 1, answered later the same day from Ari's Pixel Pop project (read-only):** UI above gameplay, a **2.5D/3D world from meshes**; Overlay canvases, Scale With Screen Size 1080 × 1920 Expand; orthographic camera at rotation (70°, 0°, 0°), near 0.1, far 50, base ortho size 11 at a 9:19.5 target with aspect compensation 0.5 / 0.5 (recorded in `.claude/rules/unity-ui.md` and `unity-scenes-prefabs.md`). **Open:** the trigger and amount of the end-of-level speed-up Ari wants (a sim rule, hashed; GDD §22). |
| D15 | **Answered 2026-11-24:** two-cell engines are adopted (`rules.engineCells` 2). Agents draft a new set of two-cell levels (GDD §14.5 levels 1–10) and Ari approves them in the Level Lab; the set then replaces the 8 prototype levels in the playlist, and the prototype levels stay as one-cell regression tests. The carriage returns to uniform scale to match the uniformly scaled long engine (undoes the 70% height change). **Follow-up (2026-11-25):** Ari approved the layout and requested a 20-level playlist. GDD §5.2 and §14.5 describe the adopted rules and curve. The original levels are archived in `Regression/`. Gameplay tests use the production playlist and paired layout. |
| D16 | **Answered 2026-11-25 (board look):** the loop zone becomes a raised grass plateau and the tunnels lead through terrain, in an open-nature mood (fields, grass, smoke), in the feel of the Railbound reference. This **deviates from GDD §3**, which describes a toy railway on a wooden table (grass `#BFD8A6`, wood palette, `wood.jpg`); the wood table is dropped for the board. The tunnel queue display was skipped. Moving the portals (a sim change) is off. ProBuilder and the Feel demo assets were allowed, and neither was used. **Still open:** yard ground (sand as the GDD says, or packed dirt; the yard mat is still the old cream), and where the plateau height settles (0.5 now). |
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
| 2026-11-20 | **M2 project setup pass** on `chore/project-setup` (cut from `master` after M1 was committed and fast-forwarded into it at Ari's request): URP 14.0.12 and Splines 2.9.2 added; URP asset and 3D renderer created and assigned (Graphics and all Quality levels); Player orientation locked to portrait; temporary company and Android bundle id set; Feel added the Android haptics define by itself (KI-7 closed); URP also wrote debug axes into `InputManager.asset`, created `URPProjectSettings.asset`, `ShaderGraphSettings.asset` and the URP global settings asset, and upgraded 9 Feel demo materials. 110 tests pass; Play mode entered and exited twice, Console clean. Found that a GitHub remote exists and `origin/feat/core-rules` was pushed with the rail kit (KI-4, KI-8). |
| 2026-11-20 | **M1 built** on `feat/core-rules`: `Core/Layout`, `Core/Sim`, `Core/Bots` and three test files. `ReferenceLayout` matches the oracle for all 8 levels; all 16 golden replays win with matching events; the recorded §2.4 game is reported stuck by S1; a 1,280-game probe finds no silent freeze. 110 EditMode tests pass, Console clean. Deviations and ported quirks are in the plan's M1 status. No Play-mode check (nothing Unity-facing yet). |
| 2026-11-20 | Added the isolated presentation reference kit and import plan: all 333 recovered meshes, dependency materials/textures/shaders, 55 non-music clips, two 15-prefab sanitised hierarchy sets, and 23 compact curated model/VFX/environment prefabs created through the live Editor. |
| 2026-11-20 | Implemented M3 on `feat/m3-greybox`: playable `Game.unity`, original placeholder prefabs, playlist-backed database, board camera and taps, simulation-driven train and passenger views, HUD and outcome panels, and Editor autoplay. The verification is recorded in §7. |
| 2026-11-20 | Fitted prototype train, passenger, station, track, tunnel and depot meshes to the M3 board. The prefab mapping and release limitation are recorded in `Docs/RAIL_REFERENCE_IMPORT_PLAN.md` and KI-8. |
| 2026-11-20 | Nested curated train and yard rail prefabs in M3, added the Painted Steel URP shader and restyled the trains with copper roofs and station-matched badges. Straight and curved yard rails follow the starting level grid. |
| 2026-11-20 | Moved the straight and curved yard rail tiles to the perimeter ring and cleared the playable grid. The tile layout follows the yard dimensions. |
| 2026-11-20 | Added left and right tunnel pairs, the station grid and curated three-way rail junctions at the tunnel openings and depot exit. The paired routes share the loop and its queue. |
| 2026-11-20 | Enlarged the station platforms to a 2 × 2 footprint and changed the upper rail loop to a tiled rectangle with four curved corners. |
| 2026-11-21 | Added the MCP restart warning to the §7 baseline. At Ari's request, fast-forwarded `master` to `feat/m3-greybox` (M3 is in `master`); M4 starts on `feat/m4-juice`. |
| 2026-11-21 | **M4 built** on `feat/m4-juice` by Helix (code, tests) and Knob (assets, prefabs, scene), orchestrated and QA'd by Pylon: event-to-cue mapping, pooled sound player with voice limits, Feel haptics with the clickety-clack pattern, steam, sparkles, wiggles, train bubbles on `Canvas_Banners`, loop glow and meter pulse, two config assets, the prototype's SFX and FX sprites, an AudioListener on `BoardCamera`. Scene: two prefab instances (`Feedback`, `Canvas_Banners`). Added KI-9, KI-10. |
| 2026-11-22 | Regrouped `BoardView`'s runtime tree at Ari's request (Pawtisserie nesting guide): `Attempt` now holds `Yard`, `Stations`, `Depot`, `Portals`, `Trains`, `Passengers` (+ `Tracks` in prototype-tunnel mode) instead of about 45 loose children; decoration under `Backdrop`, numbered runs under plural parents, 0-based names, identity groups. `HomeBranch` is now `Depot/Branch`. PlayMode tests use paths and assert each group; 3 new tree tests. 8 PlayMode and 230 EditMode tests pass; renderer dump identical before and after (37 of 2.07M pixels differ by draw-order ties). |
| 2026-11-22 | Toon repaint assets (not yet wired into gameplay): Editor tool **CatExpress > Art > Bake Selected Palettes** bakes the kit's `_DM` masks into sRGB textures from editable `PaletteBakeSpec` assets (`Art/Textures/Palettes/`, output `Art/Textures/Baked/`); Toony Colors Pro 2 Hybrid Shader 2 (vendor shader, reimported under URP 14; no vendor file changed) materials in `Art/Materials/Toon/`; 16 model wrapper prefabs in `Prefabs/Game/Models/` (trains, rails, junctions, tunnel, platform, depot, cat, accessories) with inverted-hull outlines; train textures are grey ladders (roof 1.0, sides 0.70, underside 0.45) tinted by the gameplay colour; five roof emblem materials. 230 EditMode tests pass. |
| 2026-11-22 | Integrated the toon wrappers into the world prefabs (`YardRailStraight`, `YardRailCorner`, `JunctionLeft/Right`, `Tunnel`, `Station`, `Depot`, `PassengerMarker`) and turned on hard shadows on `KeyLight.prefab`. `Game.unity` unchanged. 240 EditMode and 10 PlayMode tests pass. `TrainCar` follows with the train view update. |
| 2026-11-22 | Integrated `EngineVariant1` and `CarriageVariant0` into `TrainCar.prefab`, preserving gameplay placement and the passenger and hint bindings. `TrainCarView` applies the gameplay coat to paint slot 0, leaves carriage wheel slot 1 neutral and assigns the coat's roof emblem to both models. Verified all five coats and captured levels 1 and 8 in Play mode at 1080 × 2340. 251 EditMode and 10 PlayMode tests pass. `Game.unity` unchanged. |
| 2026-11-22 | Enabled soft shadows on the URP asset and `KeyLight.prefab`; the 2048 shadow map, single cascade and 50-unit distance stayed fixed. Rebaked the station deck's blue mask region with white paint so the gameplay tint carries the coat hue. Level 8 portrait verified the deck colours and unchanged trim. 253 EditMode and 10 PlayMode tests pass. |
| 2026-11-22 | Restored train model proportions in `TrainCar.prefab` with uniform scales of 0.4643 (engine) and 1.0026 (carriage), preserving model lengths and wheel contact. Adjusted the carriage passenger height and engine hint width. Verified the round emblems, coupler fit and passenger clearance in level 8. 253 EditMode and 10 PlayMode tests pass. |
| 2026-11-22 | Carriage height lowered to 70% at Ari's request (`TrainCar.prefab` `CarriageModel` scale 1.0026, 0.70, 1.0026; re-seated; passenger lowered) so carriages read long and low from the 70° camera; length, width and spacing unchanged; PlayMode 10/10. **Open (Ari, on hold):** engine size: today's engine fills about 0.91 of a cell and looks small next to the carriage; a true two-cell engine would change the rules, level files, solver and golden traces; a visual-only version is capped at about 1.1 cells. |
| 2026-11-25 | Approved the two-cell layout and promoted a 20-level playlist: easy 1–9, medium 10, breathers 11 and 16, and rising difficulty through the finale at 20. The original one-cell levels remain regression fixtures. The paired tunnels use shortened stone shells, interior shadows and rail inserts, and fade the trains at the mouths. The yard tunnels are 20% shallower than the station-loop tunnels relative to car length. The station-loop openings are narrower, and each interior rail matches the rails it joins in width and height. Unity passed 288 EditMode and 13 PlayMode tests, including every stored playlist solution and both fades. |
| 2026-11-25 | Retired the one-cell levels and legacy layout from gameplay tests. The production playlist supplies the stored-solution replays and soft-lock probes. Retry, feedback, and result checks use the paired layout. |
| 2026-11-25 | Refreshed the train and station palette on the Board prefab. Ginger uses a brighter tangerine tint under the game lighting. Sky is more saturated, Black is cool charcoal, White is warm ivory, and Cocoa is a redder brown. Gameplay colour IDs and coat emblems stay the same. |
| 2026-11-24 | New two-cell level set drafted for Ari's approval: `Data/Levels/Drafts/lvl-0017` to `lvl-0026` (GDD §14.5 levels 1–10), designed and solved headless by Knob, played in Play mode by Helix: all ten stored solutions win, the five tutorial and booster moments (free train, Toot!, No room!, Crane, +2 loop) behave as designed, random-bot wins fall from 100% to 18%. Not in the playlist yet. Added KI-11, KI-12. |
| 2026-11-24 | Ari adopted two-cell engines (D15). The carriage in `TrainCar.prefab` is back to uniform scale 1.0026 (passenger 0.6937), matching the uniformly scaled long engine; this supersedes the 2026-11-22 70% height change and the on-hold engine-size note. Long engine to carriage height is now 1.31 (was 1.87); one-cell engines now look small beside carriages (only the prototype regression levels use them). 288 EditMode and 12 PlayMode tests pass. |
| 2026-11-24 | Spike on `spike/engine-lab` (Ari's request, not adopted yet): optional `rules.engineCells`, a long-engine view variant, Level Lab v0 (Editor window with engine size, `Drafts/` folder, id allocation, Editor-only play and solution recording, guarded against a stale lab session), and eight two-cell drafts that win in Play mode. Results for Ari: copies of levels 1–5 became easy (bots win 200 of 200), copies of 6–8 became hard (adversarial bot never wins). |
| 2026-11-24 | KI-10 (1) fixed on `feat/m4-juice`: the loop glow is a soft strip under the station loop instead of a rail tint. Three PlayMode rail checks now test for a colour override, not for any property block (sprite renderers always carry one). |
| 2026-11-25 | Began M5a on `feat/m5a-game-flow`. Added prefab-based Boot, Splash and MainMenu scenes, the safe-area Home ticket and primary button variant, and a persistent loading cover. The Game HUD offers Home in app sessions. Retry and Continue replace attempts in the Game scene, and winning saves the next level by ID. |
| 2026-11-25 | Replaced the imported Home walker with a three-car train and a full-width rail using the Cat Express gameplay prefabs. The train parks when Reduce Motion is active. |
| 2026-11-25 | Consolidated the imported MainMenu scene, prefab, art, config, and scripts under `Assets/CatExpress`. Archived the prior layout, removed the unused Sand Drop economy, booster and playlist configs, and shared the Lilita One source across both atlases. |
| 2026-11-25 | Routed returning launches and Game Home actions to Ari's imported MainMenu. Rebound the menu to Cat Express flow, save and economy, swapped to the legacy-input EventSystem, and repaired the imported TextMeshPro font material binding for Unity 2022.3. |
| 2026-11-25 | Replaced the Home ticket with Sand Drop's MainMenu structure. Ported Shop, Lives, and Settings behavior, added Lilita One, and bound one economy config to all scene entry paths. Save v2 keeps v1 progression and adds wallet, heart clock, booster stock and settings. |
| 2026-11-26 | Output tunnels now cut into the back hill (`TerrainShape.HillFront`, `InTunnelWall`; hill 1.0 above the plateau, arch crown measured at about 0.95 and shell depth 60 stage px). Couplers are thin dark drawbars instead of train-coloured bars (`BoardView` `couplerColor`, `couplerWidthShare`, `couplerHeightShare`). A solid grey concrete bed with an uneven dark-grass fringe runs under the yard ring, the loop and the depot rail (`BallastSettings`, `BallastMesh`; `Terrain/Ballast`; Ari first asked for lead-grey gravel, then changed it to concrete because the rails were lost on it). The four rail palettes (`RailStraight`, `RailCorner`, `RailTripleLeft`, `RailTripleRight`) and the `Rail Steel` material were retinted from blue to light iron grey at Ari's request and re-baked. The yard arches now sit in a hill higher than their stone roofs (`TerrainShape.YardHill`; `yardHillHeight`, `yardHillRise`, `yardHillFlank`), the interior rail and shadow of every tunnel run to the back of the stone shell, and the dark tunnel back wall is switched off (`tunnelDarkHeight` and `yardTunnelDarkHeight` are 0) because the camera sees that wall above the roof, not through the opening. The loop is now one fixed place and size on screen for every level, and the yard bottom is one fixed line: a view-only `StageMap` scales each level's loop to one canonical width and centres it on the stage centre, moves the yard so its lower edge lands on the booster line, and stretches only the ramp between them. The sim layout, the stored solutions and the sim timing are unchanged. The lower arches still ride with the yard (264 to 379 stage px from the top, because the yard height differs by level), so the ramp and the field gap above them are longer on small levels. The loop zone's settings (`StageMapSettings`: centre x 195.2, centre y 102, width 275, yard bottom 698) sit on the Board prefab's `BoardView`. Taps map back through `BoardView.TryCell`; tests place yard points through `BoardView.YardPoint`. The loop's house now sits at the right screen edge, partly or fully out of view. Open: level 1 has the biggest cars (48 px at 1.25 times the loop scale), so its output arches reach 0.024 of the screen height into the LOOP pill on a 1080 × 2400 phone with a tall notch (gap 0.006 to 0.010 without one); every other level keeps a gap of 0.019 or more (measured in Play mode, one assumed HUD layout). The terrain colours are chosen per grid cell, so the two triangles of a steep cell no longer take different colours, and the hill around the yard arches is one rock face without lip and foot bands. Camera: pitch 58°, bottom framing and pick height moved into `CameraLayout.asset` (see §5, "2D vs 3D"); the `unity-scenes-prefabs.md` camera line now says 58° (Ari approved, 2026-11-26). The camera alone did not make the stations bigger. The view-only remap is built (see the stage map above). Straight rails between the two tunnels (Ari's item 5) are not built: the tunnel pairs now line up closely, and a straight rail would need either a faster last leg or a sim layout change. Open for Ari. |
| 2026-11-26 | Board terrain on `feat/board-nature`: raised grass plateau for the station loop, open grass field, rock cliff with grass lip, banks beside the yard arches, a back hill for the output arches and seeded nature dressing (D16). New Core types `PlateauSpec`, `PlateauLayout`, `DressingSpec`, `TerrainDressing` with EditMode tests over every playlist level (the tightest ramp is `lvl-0025`, 23.2 stage px = 0.23 world units). New Game types `PlateauSettings`, `DressingSettings`, `TerrainShape`, `PlateauTerrain`. `BoardView` gained a `Terrain` group first under `Attempt` and the `Project` helper. `BoardTreePlayModeTests` expect the new group and check that stations sit on the plateau and the yard stays at 0. Checked in Play mode at 1080 × 1920 on three levels: the LOOP pill clears the output arches. `Game.unity` unchanged. |
| 2026-11-24 | Drafted the M5 (game flow) plan in `Docs/IMPLEMENTATION_PLAN.md` for Ari's review: gates (close M4, decide S2), a proposed split into M5a boot and save, M5b economy and outcomes, M5c onboarding and settings, and 12 numbered questions. Docs only. |
| 2026-11-24 | At Ari's request (gameplay), drafted side milestones M4.1 (two-cell engine spike, per-level `rules.engineCells`) and M4.2 (Level Lab v0) before M5, with 8 questions. Reopens the engine-size point that was on hold. Docs only. |

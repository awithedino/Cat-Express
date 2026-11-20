# Scenes, game flow, services and folders

**Status (2026-11-20): decisions 5, 6, 7, 11, 15 answered and approved by Ari** (see [README.md](README.md#decisions); mirrored in `.claude/rules/`). Distilled from Sand Drop (SD) and Pawtisserie (PAW). Nothing here changes a Project Setting, package or scene. Timing: M3 adds `Game.unity`; M5 adds the boot scene, splash, menu, save and services (`Docs/IMPLEMENTATION_PLAN.md` M3, M5). **Decided scene set: Boot, Splash, menu, Game**, in `Assets/CatExpress/Scenes/`; the Town's form is decided at M5. Scene arrangement within a scene follows decision 1 (deferred: Pixel Pop).

**Evidence labels:** *doc* = stated in an old doc; *verified* = checked in an old project's code, scene or asmdef (Claude re-checked the build order and `Services`/`Bootstrap` code). Nothing has been tried in Cat Express yet. Rule IDs (`SC-n`) are for citing.

Sources (read-only, outside this repo): `SD/Docs/Template/TEMPLATE-BUILD-GUIDE.md`, `SD/Docs/Design/GAME-FLOW.md`, `TECHNICAL-KNOWLEDGE.md`, `CLEANUP-AUDIT.md`, `SD/Assets/Scripts/Runtime/{Flow,Services}/`; `PAW/Docs/Design/GAME-FLOW.md`, `TECHNICAL-KNOWLEDGE.md`, `PAW/Assets/Scripts/Runtime/`. Roots: `A:\project game\Sand Drop`, `A:\project game\Pawtisserie`.

---

## 1. What the old projects actually do (verified)

| | Sand Drop | Pawtisserie |
|---|---|---|
| Build order (`EditorBuildSettings.asset`) | Boot, SplashScreen, MainMenu, Game | Home, CoreGameplay |
| Boot | `Bootstrap` object in `Boot.unity` builds services, then loads the splash | none: Home is scene 0 and reads progress through lazy statics |
| Loading | plain single-mode `SceneManager.LoadScene`; no additive scenes; a loading overlay prefab shown first | plain `SceneManager.LoadScene(name)` |
| Persistent object | only the audio root (`DontDestroyOnLoad`) | none found |
| State between scenes | static `LevelSession` (level name, return scene, one-shot loading time) plus the save file | `LiveProgress` / `LiveSettings` statics over PlayerPrefs |
| Save | JSON file in `persistentDataPath` behind `ISaveService` | PlayerPrefs behind `IProgressStore` / `ISettingsStore` (memory store outside Play) |

## 2. Rules

### Scenes and boot

| ID | Rule | Evidence |
|---|---|---|
| SC-1 | **Boot scene with one composition root (`Bootstrap`)** that builds the services once, then loads the first scene. | verified (SD `Bootstrap.cs`) |
| SC-2 | **`EnsureServices` is idempotent** (`if (Services.IsReady) return;`) and is also called by every other scene's controller, so **any scene can be played alone in the Editor**. In M3 the only scene is `Game`, so start with an `EnsureServices` that builds nothing yet. | verified |
| SC-3 | **One static `Services` lookup, no singleton MonoBehaviours.** Services sit behind interfaces; `Register(...)` fills them; real SDKs replace the fakes (`NullHaptics`, `LogAnalytics`, `FakeAds`) in one line. This fits the GDD's planned Ads (LevelPlay), IAP, Analytics and Save services. | verified (SD `Services.cs`) |
| SC-4 | **Reset every mutable static** in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` hook (SD `Services` and `LevelSession`; PAW `LiveProgress`). Already required by `AGENTS.md` §4; this is the working pattern. | verified |
| SC-5 | **Pass a session object between scenes, not references.** `LevelSession` holds the level id, the return scene and one-shot overrides. Persistent progress (hearts, coins, current level, flags) lives in the save. Give `ReturnScene` a sensible default: in SD the default is `"SplashScreen"` while the flow always sets `"MainMenu"`, so Quit from `Game` played alone probably lands on the splash (inferred, unverified). | verified; bug inferred |
| SC-6 | **Scene loader helper** with a fallback for scenes not in Build Settings (`EditorSceneManager.LoadSceneInPlayMode` under `#if UNITY_EDITOR`), so flows work before Build Settings exist. Change SD's hard-coded `"Assets/Scenes/"` to `"Assets/CatExpress/Scenes/"` (decision 6). Editing the Build Settings scene list is a settings change: ask Ari. | verified (SD `SceneLoader.cs`) |
| SC-7 | **The splash is the router** (Ari chose Boot, Splash, menu, Game). In SD, first launch goes straight to `Game`, later launches to the menu. Cat Express's GDD has the first-launch and tutorial rules; take the rule from the GDD (§13 onboarding, §15 town, §16 hearts), not from SD. Keep the "which screen next" decision a **pure function with EditMode tests** (SD `FlowRules`). | verified pattern; rules are Cat Express's own |

### Game flow and reset

| ID | Rule | Evidence |
|---|---|---|
| SC-8 | **Reset on every level load.** The flow object stops its win/fail coroutines, closes popups and restores the HUD. SD also keeps a safety net (`stallSeconds` = 3 s) that fixed a real "input blocked after restart" bug. Cat Express's M3 done-criteria already require "scene reload and re-entering Play mode leave no leaked state". | verified field; bug history from doc |
| SC-9 | **Map of the GDD §19.2 flow layer, from SD:** `GameController` loads the level, runs the fixed-tick loop and drains events (plan S5); `LevelFlow` handles win/fail and finishing a level; `PanelController` shows panels through the popup manager (see UI-16); `TutorialDirector` drives spotlights from a **pure** `TutorialScript` (PAW split); `TownController` has no precedent in either project (decision 5). | verified (SD, PAW) |
| SC-10 | **Event/cue handlers.** One `ICueHandler`-style interface; the controller dispatches simulation events to a fixed-order list of handlers (audio first, then haptics, then visuals). A new listener is one more entry. Views react to events; they never read simulation state to decide what happened (already `PROJECT.md` §6 rule 6). | doc (SD `CLEANUP-AUDIT.md`, `TECHNICAL-KNOWLEDGE.md`) |
| SC-11 | **Frame rate.** Apply `Application.targetFrameRate = 60` at startup from a `PerformanceConfig` (Android defaults to 30). It is runtime code, not a Project Setting. Cat Express's simulation has its own fixed 60 Hz clock (plan S5), so frame rate only changes presentation smoothness. | verified (SD `Bootstrap.cs`, PAW `PerformanceConfig.cs`) |

### Save

| ID | Rule | Evidence |
|---|---|---|
| SC-12 | `SaveData` is `[Serializable]` with `version` and a `CurrentVersion`. Write to `<path>.tmp`, then move over the old file. A bad file is copied to `.corrupt` and a fresh save returned. Each version bump adds one `if (version < N)` line to `Migrate`. **Add a save round-trip test and a migration test** (the SD template guide admits it never had them). Newtonsoft is already a direct dependency. The GDD §19.6 field list (level, cleared levels, coins, tickets, town, hearts and refill time, boosters, settings, tutorial flags, entitlement) is Cat Express's own. | doc; write details live in SD `JsonFileSave`, not opened |
| SC-13 | Use an in-memory save implementation in tests and when not in Play (PAW `MemoryProgressStore`), behind the same interface. | verified (PAW) |

### Developer tools

| ID | Rule | Evidence |
|---|---|---|
| SC-14 | **Dev panel, built early, compiled out of release** (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`): go to level, force win/lose, set hearts, add coins, reset save. Route every cheat through public APIs; a level jump must not change saved progress. **No time-scale cheat for the simulation**: Cat Express's simulation does not read `timeScale`, and SD's cheat time-scale once survived level loads. | doc (SD `CHEAT-MENU-TEACHING.md`); the time-scale point is Cat Express's own |
| SC-15 | **A test-direct toggle**: let one level start from the Editor without going through the menu (PAW `useSavedProgress`, SD debug level in `LevelSession`). | verified |

## 3. Folder and assembly layout

Cat Express already has `Scripts/{Core, Levels, Game, Editor}`, `Tests/EditMode`, `Data/Levels` (`PROJECT.md` §6). Keep it. Proposed additions as each first file arrives (Git cannot track empty folders):

```
Assets/CatExpress/
  Scenes/                    Game.unity (M3); Boot, Splash and a menu scene (M5)
  Prefabs/
    UI/Kit/  UI/Hud/  UI/Popups/  UI/Banners/     (see UI-AND-PREFABS.md)
    Game/                    Yard, Loop, StationView, TrainView ... (plan M3 step 2)
  Data/
    Levels/                  exists
    Config/                  config ScriptableObjects (see CONFIG-AND-TUNING.md)
  Resources/                 only what is loaded by string: level JSON per the plan (not the configs)
  Scripts/
    Core/                    pure: rules, solver, interfaces and logic of services (ISaveService, save data)
    Game/                    Flow/  Services/ (Unity adapters)  UI/  Views/
    Editor/  Levels/         exist
```

- **Keep the existing assembly split.** SD split into `Sim`, `Presentation`, `Runtime`, `Editor`, `Tests`. Cat Express's `Core` + `Levels` (pure) and `Game` (Unity) already do the same job. Put service **interfaces and logic** in `Core`, and `Bootstrap` plus Unity adapters in `Game` (**inferred**: SD kept all of it in `Runtime`).
- **Do not copy SD's assembly references** to `Unity.InputSystem`, Cinemachine or `DOTween.dll` through `precompiledReferences`: Cat Express uses the legacy Input Manager and has no Cinemachine.
- `[CreateAssetMenu]` paths use one prefix, `CatExpress/...` (`AGENTS.md` §6; the prefix may change with decision D10).

## 4. Adapt, do not copy

- **Home-as-boot (PAW)** is lighter (no boot, no splash) but reads progress through lazy statics. Fine for the M3 vertical slice; Ads, IAP and Save need ordered initialisation, which argues for SC-1 and SC-2 at M5.
- **Loading overlay prefab (SD).** Only needed if a level load is visible. Cat Express could load levels in-scene (decision 5).
- **SD's `TEMPLATE-BUILD-GUIDE.md`** gives a 12-stage build order with a "done when" per stage and a keep-list. It assumes Unity 6000.3, URP, Input System and uGUI 2.0. Cat Express is 2022.3.62f3 with the legacy Input Manager, and `CLAUDE.md` forbids opening it with a 6000.x Editor. Use it as a **checklist**, not a copy source.
- **Optional fast loop.** SD and PAW keep a `.NET 8` SimHarness (compiles the pure assemblies with Unity stubs) and a `CompileCheck`. They cost stubs to maintain. Only worth it if Editor test runs become slow; the MCP `run_tests` loop is enough for now (decision 15).

## 5. Skip

Sand, shooter, stash, lane and obstacle code and the solver; `Resources/Levels` (Cat Express has a better JSON layout); `BoosterId` coupling in `IEconomy`; Spine, `HomeWalkers`, Clouds and Sky home dressing; Cinemachine, Burst and Collections; the pitched 3D camera maths; PAW's hand/deck/pastry pools, Feel/MMF feedback stack and `PerfOverlay` (game-specific; Feel is already installed); PAW's two level catalogues; SD's `AudioDirector` `DontDestroyOnLoad` root (unless music should continue across scenes); SD's flow-rules table (win never costs a life, Home after level 10): those are SD's rules. Cat Express's come from the GDD.

## 6. Known stale or contradictory points in the sources (do not repeat)

1. **PAW build list.** Three PAW docs say the Build Settings list is empty or contains only a disabled `SampleScene`. The real file has Home (index 0) and CoreGameplay, both enabled.
2. **SD docs disagree on the scene list.** `AGENTS.md` repo map says MainMenu "comes with Home"; `PROJECT.md` says "only SampleScene"; the real file has four scenes.
3. **SD splash.** `HOME-SETUP.md` says the splash "still loads Game"; the code loads Game on first launch and MainMenu otherwise.
4. **PAW save.** `GAME-FLOW.md` says settings persistence "is not a level-progress save"; `PlayerProgress` does save the level index and tutorial flag through PlayerPrefs.
5. **SD flow was built and unit-tested, not proven on device.** One doc says "not yet seen in Play", another "confirmed working 2026-10-28" for obstacles and the cheat panel.
6. **SD test counts** (202, 205, 226, "expected 199") differ by doc. Keep counts in one place in Cat Express.

# Boot screen audit

Static audit for `feat/boot-screen`. Sections 1–7 describe the pre-change baseline at `d4ef75c`. The working tree changed during the audit, so the concurrent implementation is called out separately with working-tree line numbers. Runtime behavior, device layout, and test outcomes are unverified. Bare filenames in the citations identify the corresponding assets, scripts or tests in the repository. Ranges without a repeated filename in the override table continue to refer to Boot.unity. Unity stayed closed.

## 1. Boot scene and load sequence

Boot has only two scene roots, both active transform-only groups. `--CONTROLLERS--` holds `BootController`, and `--USER INTERFACE--` holds `SplashScreen`. The scene serializes no camera, light, EventSystem, or persistent transition cover. The two prefab sources resolve by GUID to `Prefabs/UI/Flow` (Boot.unity:125–186,187–250,251–358; BootController.prefab.meta:2; SplashScreen.prefab.meta:2).

| Instance | Every serialized scene override |
| --- | --- |
| `--CONTROLLERS--/BootController` | Parent is the controller group's transform (Boot.unity:129–131). Root `m_LocalPosition.x/y/z = 0` (134–144), `m_LocalRotation.w = 1`, `x/y/z = 0` (146–160), `m_LocalEulerAnglesHint.x/y/z = 0` (162–172), and `m_Name = BootController` (174–176). No added or removed objects or components (177–181). |
| `--USER INTERFACE--/SplashScreen` | Parent is the UI group's transform (Boot.unity:255–257). Root `m_Pivot.x/y = 0` (260–266), `m_AnchorMax.x/y = 0` (268–274), `m_AnchorMin.x/y = 0` (276–282), `m_SizeDelta.x/y = 0` (284–290), `m_LocalPosition.x/y/z = 0` (292–302), `m_LocalRotation.w = 1`, `x/y/z = 0` (304–318), `m_AnchoredPosition.x/y = 0` (320–326), `m_LocalEulerAnglesHint.x/y/z = 0` (328–338), and `m_Name = SplashScreen` (340–342). No added or removed objects or components (343–347). |

1. **Startup.** The active controller has an enabled `Bootstrap` with serialized references to `TransitionScreen.prefab` and `EconomyConfig.asset`. Neither the prefab nor the instance serializes `minimumSeconds`, so the script initializer supplies **1.5 seconds**. `Bootstrap.Start` records `Time.unscaledTime` in `startedAt`, configures economy if no session is active, calls `BeginSession`, and calls `Retry` to enter `OpenFromBoot` (BootController.prefab:14–19,35–48; Bootstrap.cs.meta:2; TransitionScreen.prefab.meta:2; EconomyConfig.asset.meta:2; Bootstrap.cs:7–25; Boot.unity:132–181).

2. **Session.** `AppFlow.BeginSession` returns early for an existing session. Otherwise it ensures the persistent cover, creates `PlayerPrefsSave` or selects the Editor test override, loads and refreshes the save, stores the service, cover and save in static fields, then sets `IsSessionActive = true`. `TransitionScreen.Ensure` reuses its singleton or an active scene instance, or instantiates the supplied prefab. Its `Awake` destroys duplicates, calls `DontDestroyOnLoad`, and initializes the cover opaque and input-blocking (AppFlow.cs:44–59,86–90; TransitionScreen.cs:19–43).

3. **Route and clear cover.** `AppFlow.OpenFromBoot` rejects calls with no session, an in-progress transition, or a missing screen. A save with `hasLaunched == false` routes to Game and passes `markLaunched = true`. A returning save routes to MainMenu. The method sets `IsTransitioning = true`, calls `ShowClear` to stop the journey and zero the cover's alpha and input flags, then starts `BootRoutine` on the persistent cover (AppFlow.cs:15–16,153–160; FlowRules.cs:8; TransitionScreen.cs:45–53).

4. **Load and progress.** `StartSceneLoad` resolves the exact scene path in Build Settings and loads by index in `Single` mode. For an unlisted scene in Editor Play it falls back to `EditorSceneManager.LoadSceneAsyncInPlayMode`, also `Single`. Boot, MainMenu and Game are enabled in that order. `BootRoutine` owns the returned `AsyncOperation` as a **local variable at AppFlow.cs:190**. It sets `allowSceneActivation = false` at :193 and reads `operation.progress` at **:194**. Unity holds a preloaded scene at **0.9** while activation is disabled. The coroutine yields every frame as long as **either** progress is below 0.9 **or** unscaled time since `Bootstrap.Start` is below the minimum. The two waits overlap. Baseline code exposes neither the operation nor a numeric progress value to Boot art (AppFlow.cs:188–198,219–233; Bootstrap.cs:16–25; ProjectSettings/EditorBuildSettings.asset:8–16).

5. **Arrival.** Once both conditions are satisfied, the coroutine allows activation, yields the operation, yields one more frame, and calls `MarkLaunchedIfArrived`. That method sets and saves `hasLaunched` only if requested, still false, and the active scene has the expected path. A save exception logs an error and does not replace the in-memory save. `BootRoutine` ends by clearing `IsTransitioning` (AppFlow.cs:197–203,235–242). The Boot visuals leave with Boot in the single-scene swap. Boot never calls `Hide` or `Reveal` on the persistent cover. MainMenu's `HomeController.Start` calls `RevealIfReady`, whose guard rejects the already-clear cover or an in-progress transition. Game starts by loading its level from the active session (MainMenu.unity:236; HomeController.cs.meta:2; HomeController.cs:24–43; GameController.cs:103–107; AppFlow.cs:163–169,188–217; TransitionScreen.cs:45–53).

6. **Failure and other routes.** If the async load cannot be started, `StartSceneLoad` logs and returns null, and Boot skips the display wait and clears `IsTransitioning`. The baseline `Bootstrap.Retry` reuses the original `startedAt`. Later scene and within-scene level changes use the cover-in/reveal routines. `TransitionScreen.Reveal` can wait for the existing journey's train pass before fading. That wait is separate from the baseline Boot minimum (AppFlow.cs:188–233,244–257; Bootstrap.cs:18,25; TransitionScreen.cs:55–88).

## 2. SplashScreen prefab use

| Use | What is wired |
| --- | --- |
| Scene | The prefab GUID resolves to one serialized scene instance in the searched repository assets, in Boot's UI group (SplashScreen.prefab.meta:2; Boot.unity:247–250,251–352). The root is active and contains presentation components and two visual branches. The title is `CAT EXPRESS` and the train mark is assembled from child graphics (SplashScreen.prefab:463,508–520,532–534,542–617,780,853,1042,1095). |
| Scripts and tests | Searches by prefab GUID, file name and old controller name found no current script that loads it and no test that directly finds the prefab or samples its pixels. `Bootstrap` references the persistent transition and economy only. The dedicated Boot test finds Bootstrap and TransitionScreen rather than the art (BootController.prefab:35–48; Bootstrap.cs:7–25; BootFlowPlayModeTests.cs:29–43,53–76). |
| Docs | Current project behavior and removal of the old separate Splash scene/controller are recorded in PROJECT.md:88,274,395. The previous inactive-defaults audit documents the same art dependency (Docs/INACTIVE_DEFAULTS_AUDIT.md:30–34,216–220). Docs/IMPLEMENTATION_PLAN.md:419 is historical and still mentions the former separate `Splash.unity`. |

Removing only the Boot instance would remove the authored backdrop, title and train with no other visible scene content to take over. The persistent cover is deliberately clear, so a blank Boot interval is the expected visible regression until the destination activates. This is a static inference. Routing, save loading, and the existing asserted cover/minimum contracts do not reference the instance directly (Boot.unity:353–358; SplashScreen.prefab:532–534; Bootstrap.cs:16–25; AppFlow.cs:153–160,188–203; BootFlowPlayModeTests.cs:71–76).

## 3. Tests that enter or observe Boot

The shared Editor helper loads scenes in `Single` mode by full project path. `WaitForScene` waits for both the expected active path and `IsTransitioning == false`, with a 15-second timeout. `UseSave` invokes the private static reset by reflection and supplies `editorSaveOverride`. `FindCover` uses an active-only type search and gets the root CanvasGroup (AppFlowPlayModeTests.cs:27–39,397–418,435–438,476–482).

| Test | Boot entry, lookup or assumption |
| --- | --- |
| `BootFlowPlayModeTests.BootHoldsTheArtWithTheCoverClearBeforeOpeningHome` | Seeds `hasLaunched`, finds `Bootstrap` by type on the Boot `sceneLoaded` event, changes private `minimumSeconds` to **0.6 s** before Start, and reads private `startedAt` once a transition is visible in code. While Boot is active it requires an existing, clear, non-interactable cover and `IsTransitioning` true. It times MainMenu activation and checks at least 0.6 s, then waits for MainMenu ready. It does not inspect art or progress (BootFlowPlayModeTests.cs:15,22–45,48–76). |
| `AppFlowPlayModeTests.FreshBootContinuesInGameAndHomeResumesTheSavedLevel` | Opens Boot with an unlaunched save and tutorial marked complete. Waits for Game, asserts `hasLaunched`, exactly one persistent TransitionScreen and a clear cover, then finds `GameController` and `GameHud`. It exercises subsequent covered transitions and checks saved-level resume (AppFlowPlayModeTests.cs:43–80). |
| `AppFlowPlayModeTests.ReturningBootShowsHomeAndFinalWinReturnsToCompletedMenu` | Launch-marked save opens MainMenu with clear cover, then locates `HomeTabView` and the Play button. It enters the saved final level and checks the completed menu return (AppFlowPlayModeTests.cs:84–103). |
| `AppFlowPlayModeTests.ADebugJumpPlaysAnyLevelWithoutTouchingProgressOrHearts` | Unlaunched save with tutorial complete opens Boot then waits for Game and finds `GameController`. Save and heart assertions run after the debug jump (AppFlowPlayModeTests.cs:351–372). |
| `TutorialPlayModeTests.FirstLevelTeachesBothTrainsAndSavesAfterTheProudBubble` | Shared `BootGame` opens Boot and waits for Game. Finds TutorialDirector, GameController and GameHud after arrival and expects level `lvl-0017` and the first step (TutorialPlayModeTests.cs:25–47,192–196). |
| `TutorialPlayModeTests.CompletedTutorialDoesNotShowOnLevelOne` | Same helper, with completion seeded. Checks Game level 1 and inactive tutorial after arrival (TutorialPlayModeTests.cs:126–135,192–208). |
| `TutorialPlayModeTests.RestartFromSettingsStartsTheUnfinishedTutorialAgain` | Same helper, then finds GameController, TutorialDirector and GameHud and checks the first prompt after startup and after restart (TutorialPlayModeTests.cs:150–171,192–196). |
| `TutorialPlayModeTests.ReducedMotionShowsTheDimAndBubbleImmediately` | Same helper with `reducedMotion = true`. Checks that preference and the first tutorial view in Game. It does not observe motion in Boot (TutorialPlayModeTests.cs:175–196). |

The separate `LoadingJourneyPlayModeTests` instantiate `TransitionScreen.prefab`. They exercise the existing artwork texture, cover CanvasGroup, journey animation/reduced-motion path and loading text, without entering Boot (LoadingJourneyPlayModeTests.cs:26–56,60–75,78–132).

## 4. Canvas and safe-area wiring

| Part | SplashScreen.prefab | TransitionScreen.prefab |
| --- | --- | --- |
| Canvas | Root Screen Space Overlay (`m_RenderMode: 0`), no camera, default sorting layer, order **10**, target display 0. GraphicRaycaster enabled (SplashScreen.prefab:542–564,588–604). | Root Screen Space Overlay, no camera, default sorting layer, order **40**, target display 0. GraphicRaycaster enabled (TransitionScreen.prefab:779–801,825–841). |
| CanvasScaler | Scale With Screen Size, **1080 × 1920**, **Expand** (`m_ScreenMatchMode: 1`), reference pixels per unit 100. Serialized match value 0 belongs to the unused Match Width Or Height mode (SplashScreen.prefab:565–587). | Same values (TransitionScreen.prefab:802–824). |
| Root and content | The saved root overlay RectTransform has zero scale, anchors, size and pivot. Full-stretch Backdrop is outside SafeArea. SafeArea is a direct child, authored full-stretch with zero offsets, and holds title and train (SplashScreen.prefab:521–541,786–804,849–879,1048–1066). | Same root RectTransform defaults. Cover and LoadingJourney are full-stretch root siblings of SafeArea. SafeArea holds Wordmark and the inactive legacy TrainMark (TransitionScreen.prefab:227,503–521,757–778,958–994,1163–1181). |
| Safe-area component | The root carries `MenuSafeArea` with its serialized `safeArea` field assigned to the SafeArea child (SplashScreen.prefab:605–617). | Same component on the root, assigned to its own SafeArea child (TransitionScreen.prefab:854–866). |
| CanvasGroup and input | The root component list has no CanvasGroup. Backdrop and Title have raycast target off (SplashScreen.prefab:508–513,825–829,1087–1091). | Root CanvasGroup starts alpha 1, interactable and blocking, with Ignore Parent Groups false. The `TransitionScreen.cover` field references it. The full-screen Cover image is a raycast target, while LoadingJourney and Wordmark are not. `ShowClear` disables the root group's visibility and input (TransitionScreen.prefab:60–64,542–545,842–853,879–882,1202–1205; TransitionScreen.cs:45–53). |

`MenuSafeArea` GUID is `04de5ac28dc9a094dac68688119c0dfb` (MenuSafeArea.cs.meta:2). It applies on enable and late update, derives normalized anchors from `Screen.safeArea` and the centered **0.64 × screen height** maximum column width, and zeros offsets. This is distinct from `SafeAreaColumn`, whose different GUID and `ExecuteAlways` tracker are used for other UI (MenuSafeArea.cs:5–38; BoardProjection.cs:11,64–69; SafeAreaColumn.cs.meta:2; SafeAreaColumn.cs:5–9,25–42).

## 5. Fonts and presets

Paths in this table are relative to `Assets/CatExpress`. Both Lilita One TMP assets use the same `Art/Fonts/LilitaOne/LilitaOne-Regular.ttf` source GUID (`fa9f4d485f9798a40a226f0e6c6a102f`). Both serialize dynamic atlas mode 1 at 1024 × 1024, with separate atlas textures and embedded default materials (the two cited SDF assets and LilitaOne-Regular.ttf.meta:2).

| Asset or preset | Identity and saved styling |
| --- | --- |
| `Art/Menu/Fonts/LilitaOne SDF.asset` | GUID `7fbc0b027721e2f429c25ef2fdcb9968`. Embedded default uses outline width 0, no outline or underlay keywords. Menu presets use this asset's atlas texture (Art/Menu/Fonts/LilitaOne SDF.asset.meta:2; Art/Menu/Fonts/LilitaOne SDF.asset:61–70,1828–1829,9136–9165). |
| `Art/Fonts/LilitaOne/LilitaOne SDF.asset` | GUID `df5f71ca4720d3545bb1d7706af44e10`. Embedded default uses outline width 0 and no outline or underlay keywords. This folder has the TTF, SDF asset and OFL text, with no separate material preset (Art/Fonts/LilitaOne/LilitaOne SDF.asset.meta:2; Art/Fonts/LilitaOne/LilitaOne SDF.asset:13–22,2072–2073,2135–2164). |
| `Art/Menu/Fonts/LilitaOne SDF Plain.mat` | No outline or underlay keyword, outline width 0 (LilitaOne SDF Plain.mat:10–15,26–27,39,55–67). |
| `Art/Menu/Fonts/LilitaOne SDF Outlined.mat` | `OUTLINE_ON`, width 0.3, dark blue outline RGB (0.09, 0.10, 0.25). No active underlay (LilitaOne SDF Outlined.mat:10–16,27–28,40,56–68). |
| `Art/Menu/Fonts/LilitaOne SDF Ice.mat` | `OUTLINE_ON`, width 0.3, bright blue outline RGB (0.0235, 0.3098, 0.9882). No active underlay (LilitaOne SDF Ice.mat:10–16,27–28,40,56–68). |

**Wordmark uses Lato SDF.** Both `TransitionScreen/SafeArea/Wordmark` and the existing Splash Title reference font GUID `3944eaaf70beffa4097d8c293604125e`, which resolves to `Assets/Feel/MMTools/Demos/MMTween/Fonts/Lato/SDF/Lato SDF.asset`, and material file ID `7159369417392969216`, that asset's embedded **Lato SDF Material**. Wordmark is saved as `Loading...`. The journey updates the tint and dot count at runtime (TransitionScreen.prefab:68–74; SplashScreen.prefab:1095–1101; Lato SDF.asset.meta:2; Lato SDF.asset:54–63,2598–2607; LoadingJourneyGraphic.cs:83–88,164–174). No separate Lilita One shadow preset or enabled TMP underlay was found in the two scoped font folders.

## 6. Reduce Motion before and after session start

`AppFlow.ReducedMotion` reads only `progress != null && progress.reducedMotion`. After the static reset and before a new session has populated `progress`, it returns false without reading PlayerPrefs. `Bootstrap.Start` calls `BeginSession` synchronously before routing, so the persisted preference is available as soon as that call returns. A reused active session retains its already-loaded value (AppFlow.cs:29–59,92–96; Bootstrap.cs:16–25).

The production save is the versioned JSON string at PlayerPrefs key `cat-express.save`. A fresh save defaults to false, and the v1 migration supplies false. Settings changes assign `reducedMotion` on the copied save and persist it through `Commit`. The Editor boot fixtures use their injected memory save instead (PlayerPrefsSave.cs:10,22–43; SaveData.cs:20–31; SaveJson.cs:20–42; AppFlow.cs:48–58,105–125; AppFlowPlayModeTests.cs:476–482).

Baseline Boot art does not read this preference. The existing covered journey reads it in `TransitionScreen.Hide` when starting later transitions, freezes time in reduced mode, shows the destination sky and parks the train (TransitionScreen.cs:47–71; LoadingJourneyGraphic.cs:103–125,143–147,164–172,287–308). An initial read before Bootstrap.Start would see the default during a cold launch. Whether proposed visuals render a frame before the saved value is applied is unverified.

## 7. Static state and reset ownership

| Type | Persistent fields and reset |
| --- | --- |
| `AppFlow` | `saves`, Editor-only `editorSaveOverride`, `progress` and `screen` reset to null. `economyTuning` resets to defaults. The auto-properties `IsSessionActive`, `IsTransitioning` and `RefillRequested` reset to false. The private `ResetStatic` uses `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`, also invoked by reflection in tests (AppFlow.cs:17–42; AppFlowPlayModeTests.cs:476–482). |
| `AppFlow` stateless members | `MenuScene` and `GameScene` are constants. `RefillPrice`, `Economy`, `SoundEnabled`, `MusicEnabled`, `HapticsEnabled` and `ReducedMotion` are computed properties with no separate state to reset (AppFlow.cs:15–16,27,92–96). |
| `Bootstrap` | No static fields. `startedAt` is a per-instance field set in Start. The prefab is ordinary scene content and the load coroutine belongs to the persistent TransitionScreen object (Bootstrap.cs:5–25; Boot.unity:125–186; AppFlow.cs:153–160). |
| `TransitionScreen` | Its only mutable static is `instance`, cleared by its own SubsystemRegistration reset and by OnDestroy if the destroyed object owns it. `Ensure` may recover an existing active scene instance (TransitionScreen.cs:19–43). |

## Concurrent implementation observed during the audit

These citations describe working-tree edits observed after the baseline read. Wiring and runtime behavior remain unverified.

- `AppFlow` now declares `BootLoadProgress` and `BootGate` and resets them to 0 and null in its existing SubsystemRegistration method. The changed coroutine resets progress per operation, updates it from raw async progress, and gates on load readiness, elapsed minimum, and the optional visual callback before enabling activation (working tree AppFlow.cs:24–46,192–217).
- `Bootstrap` now has an optional serialized `BootScreenGraphic screen` plus `maxArrivalWaitSeconds = 0.6`. Start passes the saved Reduce Motion value after BeginSession and hooks the gate only with a screen assigned. Update computes the target. The gate begins timing once load and minimum are ready. OnDestroy clears the callback if owned by this Bootstrap (working tree Bootstrap.cs:13–42,45–70).
- `BootProgress.Target` uses the smaller of normalized preload progress and elapsed/minimum time. `CanActivate` requires load ready and either displayed progress at 1 or the extra timeout. These values are source observations, with no runtime or visual timing assertion from this audit (working tree BootProgress.cs:8–28).

- The working-tree graphic draws its sky, terrain, track and train into a uGUI mesh. It still advances the progress-linked train position in reduced mode. The audited BootController prefab had no serialized `screen` reference and Boot had no reference override at that point (working tree BootScreenGraphic.cs:145–172,176–186,289–309; BootController.prefab:35–48; Boot.unity:132–181).

## Replacement risks

- A missing, inactive or unbound replacement can leave Boot visibly empty while route and cover tests still pass. The tests assert the cover and elapsed minimum, and the persistent layer is clear during Boot (Boot.unity:247–257,353–358; AppFlow.cs:153–160; BootFlowPlayModeTests.cs:53–76).
- The covered journey has its own RGBA silhouette atlas and time-driven train. With its artwork removed, the existing graphic returns immediately from mesh generation, and tests expect a 1024-wide texture. Editing that shared graphic or cover also affects subsequent scene and level transitions (TransitionScreen.prefab:550–555; LoadingJourney.png.meta:2; LoadingJourneyGraphic.cs:36–43,103,177–185,287–308; LoadingJourneyPlayModeTests.cs:26–35; AppFlow.cs:205–216,244–251).
- Boot tests depend on the active Bootstrap type and the private field names `minimumSeconds` and `startedAt`. Test setup also reflects `AppFlow.ResetStatic` and `editorSaveOverride`. A rename or changed execution point can break those lookups even if visuals render (BootFlowPlayModeTests.cs:29–45,53–59; AppFlowPlayModeTests.cs:476–482).
- The last fraction of raw progress occurs after activation, while the current scene's Boot view can only display the preload interval. A completion wait tied to raw 1.0 before enabling activation could stall the load. The existing timing and IsTransitioning guard also affect the destination readiness checks (AppFlow.cs:188–203; AppFlowPlayModeTests.cs:402–409).
- A Boot-only callback stored statically can survive the scene change unless its owner clears it. The working-tree implementation adds both a subsystem reset and an owner-checked OnDestroy clear. Their scene-reentry and retry behavior remains unverified (baseline AppFlow.cs:29–42; working tree AppFlow.cs:31–46,192–217; working tree Bootstrap.cs:45–70).
- Display bounds and first-frame behavior cannot be inferred from the saved zero-sized overlay root alone. Current backdrops stretch under the root while titles sit inside a separately sized safe-area column. The actual frame on a notched phone or a resized Game view is unverified (SplashScreen.prefab:521–541,786–804,859–879; MenuSafeArea.cs:15–38).

## Open questions for Ari

- If the train has not reached its final position by the extra arrival timeout, is cutting to the destination at the timeout acceptable? The working-tree gate permits it (Bootstrap.cs:17–18,54–64; BootProgress.cs:27–28).
- Should reduced motion keep the train's progress-linked translation? The current draft still translates it, and suppresses wheel spin, bob, smoke and animated dots. The existing covered journey instead parks it and uses the destination palette (working tree BootScreenGraphic.cs:145–172,289–309; LoadingJourneyGraphic.cs:108–118,287–308).
- Should the new Loading label keep the current Lato SDF treatment or use one of the Lilita One assets? Should the top logo slot show the existing `CAT EXPRESS` text while a logo is absent? The two current titles use the same Lato font (TransitionScreen.prefab:68–71; SplashScreen.prefab:1095–1098).
- Does “no textures” apply to the procedural scene artwork only, or also to the future logo slot and the TMP font atlas? The current transition artwork and both examined font families have texture dependencies (TransitionScreen.prefab:550; Lato SDF.asset:54–63; Art/Menu/Fonts/LilitaOne SDF.asset:61–70,9152–9153).

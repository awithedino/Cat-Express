# Plan: level pill, gear button, pause and settings pop-up in the game scene

Status: **Approved by Ari and implemented (2026-11-26), not committed.** Decisions 1 to 5 followed the recommendations. Done: pause, gear, pill, in-game settings pop-up, Build Settings list, tests. Open: UI sounds and the music player (Magic-Sort clips are copied into `Audio/UI` and `Audio/Music`, not yet used), a phone-shaped capture, a device build. Written by Claude (orchestrator) from two read-only surveys (Sand Drop and Cat Express). Claims are labelled **verified in file** (read in the source by the survey), **estimate** or **unverified**. File and line references come from the surveys and must be re-checked when the work starts.

## 1. Goal

Ari wants to build the game to a phone and test it. The in-game screen needs:

- a **level-number pill** (Sand Drop style),
- a **gear button** that opens a working **settings pop-up** (sound, music, vibration, reduce motion, Restart, Home, close/Resume),
- the game **paused while the pop-up is open**.

Reuse Sand Drop's pieces where they are not already in Cat Express.

## 2. What exists today

### In Cat Express (verified in file)

- **HUD:** `Prefabs/UI/GameHud.prefab` with `Canvas_Hud` (sort 10) and `Canvas_Popups` (sort 30), Overlay, Scale With Screen Size 1080 x 1920. `Canvas_Banners` (sort 20) is a separate prefab. Script: `Scripts/Game/GameHud.cs` (about 188 lines). It has buttons Restart, Home, Crane, +2 Loop, Hint and a result panel. The level text is `"{n}/{total}  {name}"` (`GameHud.cs:137`).
- **Settings pop-up already ported from Sand Drop:** `Scripts/Game/Menu/UI/Popups/SettingsPopup.cs` (namespace `SandDrop`) with rows for vibration, sound, music, reduce motion, a privacy button, Restart and Home. `Setup(onRestart, onHome, onPrivacy)` shows Restart and Home only when their callback is not null. Supporting scripts in `Scripts/Game/Menu/UI/`: `PopupManager`, `UiPopup`, `UiButtonFx`, `UiParts`, `ToggleRow`, `SafeAreaFitter`, `SafeAreaTopFill`, `SafeAreaBottomInset`. The prefab is `Prefabs/Menu/UI/Popups/SettingsPopup.prefab` (**unverified**: the survey did not open it).
- **Where it is used:** only the Home screen (`HomeController`, `AppFlow.OpenSettings`). The Game scene has **no `PopupManager`**.
- **Settings storage:** `AppFlow` (static) exposes `SoundEnabled`, `MusicEnabled`, `HapticsEnabled`, `ReducedMotion` and `SetSettings(...)`, saved through `JsonFileSave` (`persistentDataPath/cat-express-save.json`). They only work while `AppFlow.IsSessionActive` (the game was entered through Boot). Started directly in `Game.unity`, the getters return defaults and nothing is saved (`AppFlow.cs`, lines 95-122).
- **Sound and haptics:** `FeedbackDirector.OnEvent` gates sound by `AppFlow.SoundEnabled` and haptics by `AppFlow.HapticsEnabled`. Haptics use Nice Vibrations through `HapticPlayer`. Reduced motion is honoured in four places.
- **Music:** the toggle is saved and shown, but **there is no music clip and no music player**. The toggle does nothing yet.
- **Pause:** none. The only freeze is the private field `pendingExit` of `GameController` (the "leave level, lose a heart" panel), checked in `AdvanceFrame` (line about 353), `ReadPointer` (about 222) and `TapScreenPoint` (about 241). The simulation runs from `Time.unscaledDeltaTime` in 60 Hz ticks; `Time.timeScale` is not used anywhere, and project rules forbid it for pacing.
- **Restart and Home today:** Restart goes `GameHud` -> `GameController.RestartWithTransition` -> `RequestExit(restarting: true)` (heart-loss confirmation once the player has interacted) -> `AppFlow.ReplaceLevel`. Home goes `HomeRequested` -> `AppFlow.GoHome` and is only available in an app session.
- **Scenes:** `Boot`, `Splash`, `MainMenu`, `Game` exist. **`EditorBuildSettings.asset` has an empty scene list** (`PROJECT.md` KI-5). A phone build loads nothing until it is set.
- **Fonts and art already in the project:** Lilita One (`Art/Fonts/LilitaOne/`), the settings art (`Art/Menu/UI/Settings`, `Buttons`, `Icons`). `icon-settings-v2.png` (the gear) is already there.

### In Sand Drop (verified in file)

- **No real pause.** The "pause button" is a gear that opens Settings; the game keeps running. The Hud prefab is `Prefabs/UI/Hud/Hud.prefab` with `HudView.cs`.
- **LevelPill:** top centre, 255.6 x 74.4 at (-5, -140), image `Art/UI/Popups/bg-level-normal.png` (357 x 104, Simple, no 9-slice, GUID `edef1704a5f162645a072bf7ac81d2a5`), label "Level N" in Lilita One 56, white, Outlined material. **This image is not in Cat Express.**
- **Gear:** anchor top-left, 84 x 92.4 at (92, -138), `icon-settings-v2.png` with a `Button` (Transition None) and `UiButtonFx` (pressed scale 0.93).
- **Settings pop-up:** 862.5 x 1218.75, panel `bg-settings.png`, a Vibration and a Sounds toggle row, a Privacy button, a green Restart, a red Home, a close X. Pop-in scale 0.85 to 1 (0.22 s, OutBack), dim alpha 0.55, all on unscaled time.
- Sand Drop haptics are a stub (`NullHaptics`); do not port them.

## 3. Decisions needed from Ari

Each has a recommendation. Answer by number.

1. **Gear behaviour.** The gear opens Settings **and pauses the game** (Resume = close X), as in Sand Drop and as the flow doc asks ("Share the prefab across Home and Game", "While a blocking panel is open, pause simulation advancement", `M5_GAME_FLOW_IMPLEMENTATION.md` lines 50 and 59). *Recommended.* The alternative is a separate pause pop-up with Resume / Restart / Home and a Settings button inside it.
2. **Pill text.** "Level N" only, as in Sand Drop. *Recommended.* The current `"1/20  First Whistle"` is too long for the pill, so the level name is dropped from the HUD for now.
3. **Top-bar buttons.** The gear replaces the Restart and Home buttons in the top bar (both are in the pop-up). The DBG cheat button stays. *Recommended.* Alternative: keep all three.
4. **Pill sprite.** Copy `bg-level-normal.png` from Sand Drop as a **placeholder**. *Recommended.* Sand Drop's art is taken from a commercial game for learning use (`PROJECT.md`), so it is fine for your private phone test and **must be replaced before any release**.
5. **Build Settings.** Add scenes in this order: `Boot`, `Splash`, `MainMenu`, `Game`. This is a **Project Settings change that needs Ari's explicit OK** (`AGENTS.md` §1). *Recommended.* Only the list is set; no build is made, signed or uploaded.

Out of scope unless asked: a music clip and player, a language row, an Input System migration, restyling the pop-up.

## 4. Design

### 4.1 Pause (Core of the work)

- `GameController` gets `IsPaused` and `SetPaused(bool)` (names to be matched to the code style when read). A single `Frozen` check (`pendingExit != null || IsPaused`) replaces the three `pendingExit` checks, so board taps, booster taps and `AdvanceFrame` are all rejected while paused. `Update` still runs so Escape can close the pop-up.
- The accumulator is not advanced while paused, so resuming does not fast-forward.
- Presentation tweens (DOTween, Feel steam and wiggle) keep running. This matches what `pendingExit` does today; it is not a new problem. Reduced motion is unaffected.
- No `Time.timeScale`. No new static state.
- Settings opened while the result panel or exit confirmation is open: the gear is disabled then.

### 4.2 HUD

- `GameHud` gets a serialized `settings` button and a `LevelPill` (Image plus TMP label), both **null-guarded** like `home` (the survey found `restart`, `crane`, `extraLoop`, `hint` and `resultAction` are not guarded; only the new fields follow the guarded pattern, existing ones are not touched).
- New event `SettingsRequested`. `ResetForLevel` sets the pill to `"Level {n}"`.
- The top-bar layout code in `SetHomeAvailable` (lines about 102-114) adjusts the level label width for the home button; it must be reviewed when Restart and Home leave the bar (decision 3).
- Any renamed or removed serialized field gets `[FormerlySerializedAs]`; the prefab is edited through the live Editor only.

### 4.3 Pop-up host

- `PopupManager` and one `SettingsPopup` instance are added **inside `GameHud.prefab`**, under the existing `Canvas_Popups` (sort 30), so **no scene change** is needed. Risk: `Canvas_Popups` already holds the `Result` panel (dim plus panel). The manager's dim must not fight the result panel's dim: check that only one dim shows at a time.
- `GameController` (or `GameHud`) opens the pop-up through the manager with `Setup(onRestart: RestartWithTransition, onHome: home path, onPrivacy: null)`, pauses on open and resumes on close. Restart and Home reuse the existing paths (including the heart-loss confirmation). Nothing duplicates them.
- Home stays hidden when there is no app session (the existing `SetHomeAvailable(appSession)` rule).
- `PopupManager` already uses the legacy `Input.GetKeyDown(Escape)` (line about 120), so Escape and the Android back button close the top pop-up. No Input System change.

### 4.4 Assets

- Copy `bg-level-normal.png` (and let Unity make its `.meta`) into `Assets/CatExpress/Art/Menu/UI/Popups/` (path to be confirmed against the existing folder; **LFS** tracks PNGs through `.gitattributes`, which is not touched).
- Sprite import: Sprite, Single, 100 PPU, no border, as in Sand Drop. If the pill text needs a wider pill, a 9-slice border is added (estimate: not needed at 255 px).
- Font and material: `LilitaOne SDF.asset` and its Outlined material, already in the project.

## 5. Work split and order

| Step | What | Who | Files |
|---|---|---|---|
| 0 | Ari answers section 3 | Ari | none |
| 1 | Re-read the code; confirm line numbers | Claude | none |
| 2 | Pause flag, `Frozen` check, open/close hooks, `SettingsRequested` event; EditMode or PlayMode tests | **Jet** (Codex), one task brief | `GameController.cs`, `GameHud.cs`, new test file |
| 3 | Review Jet's diff against the rules (statics, `?.` on Unity objects, short comments, C# 9) | Claude | none |
| 4 | Import the pill sprite; edit `GameHud.prefab` (pill, gear, PopupManager, SettingsPopup instance, wiring); remove or keep Restart and Home per decision 3 | **Claude only** (live Editor) | `GameHud.prefab`, sprite and `.meta` |
| 5 | Build Settings scene list (only with Ari's OK) | Claude | `ProjectSettings/EditorBuildSettings.asset` |
| 6 | Tests, Play checks, captures (see 6) | Claude | none |
| 7 | `PROJECT.md` update, report | Claude | `PROJECT.md` |

Rules for the agents: only one writes a file; Jet does not touch prefabs, scenes or the Editor; Jet's report is input, not proof (`CLAUDE.md`). Rivet is not involved (no modelling needed).

## 6. Verification (definition of done)

1. The project compiles; the Console shows nothing new beyond the baseline (`PROJECT.md` §7).
2. EditMode and PlayMode tests pass, including a new test that a paused `GameController` does not advance the simulation and rejects board taps, and resumes without a jump.
3. **Play check from `Boot`** (an app session, so settings save): open the gear, toggle sound, vibration, music and reduced motion, close, reopen, confirm the values stay; confirm the game is frozen while open and continues on close. Restart and Home from the pop-up behave like the old buttons (heart-loss confirmation included). Escape closes the pop-up.
4. Play check of **Game.unity pressed directly** (no session): gear opens, Home is hidden, toggles do not persist (expected, documented).
5. A scene reload and a re-entry of Play mode leave no pause state behind.
6. Captures at phone aspect (about 9:19.5), a narrower phone and a wide screen: pill and gear inside the safe area, nothing under the notch, dim covers the screen, the pop-up fits.
7. `git diff --stat` shows only the intended files (the working tree is already dirty with unrelated terrain, cat and station work; the commit must stage only intended files, and `ProjectSettings/EditorSettings.asset` stays out).
8. Not verifiable without a device (will be said plainly): real haptics, real sound on the phone, touch size, the notch, Android back button.

## 7. Risks

| Risk | Effect | Mitigation |
|---|---|---|
| Toggles only persist through `Boot` | Looks broken when testing `Game.unity` directly | Documented; test from Boot |
| No music clip or player | The music toggle does nothing | Say so; a music task is a separate request |
| Two dims (`PopupManager` and the result panel) | Double dim or blocked taps | Check both open orders; gear disabled while the result or exit panel is open |
| Time-based presentation keeps running while paused | Steam and wiggles keep moving behind the dim | Same as `pendingExit` today; accept, or pause DOTween as a later step |
| Build Settings is empty | Phone build loads nothing | Decision 5 |
| Sand Drop art in a build | IP risk if shipped | Placeholder only; replace before release (`PROJECT.md`) |
| `GameHud` fields are unguarded | A missing reference throws and fails the scene | Guard the new fields; run the PlayMode tests that use `GameHud` (`AppFlowPlayModeTests`, `GreyboxPlayModeTests`) |
| Renamed or removed serialized HUD fields | Lost prefab values | `[FormerlySerializedAs]`, review the prefab diff |
| `SandDrop` namespace in ported scripts | Name clashes | Keep as is; do not rename in this task |
| Safe area: `GameHud` fits a play column; the Sand Drop fitters are separate | Pill or gear misplaced on notch phones | Place under the existing SafeArea roots and capture on a simulated notch |

## 8. Files affected (summary)

- Code: `Scripts/Game/GameController.cs`, `Scripts/Game/GameHud.cs`, one new test file.
- Prefab (Editor only): `Prefabs/UI/GameHud.prefab`.
- Asset: one sprite plus `.meta` (LFS).
- Settings (**needs approval**): `ProjectSettings/EditorBuildSettings.asset`.
- Docs: `PROJECT.md` (HUD, pause, settings, Build Settings, any new known issue), this file updated to "done".
- No scene, package, Project Setting or `.gitattributes` change except the Build Settings list.

## 9. Open points for later (not part of this plan)

- A music clip and player (the flag exists and is saved).
- Whether a restart before the first move costs a heart (a review decision in the flow doc).
- A proper pill and gear art of Cat Express's own.

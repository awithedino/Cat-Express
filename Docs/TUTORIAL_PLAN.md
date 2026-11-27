# Level 1 tutorial: plan

Status: approved by Ari on 2026-11-27 (all five open points answered). Section 1 is being built. Branch: `feat/tutorial-level1`, from `feat/boot-flow`.

## Goal

Teach a new player level 1 ("First Whistle", `lvl-0017`: 2 trains, loop cap 3) with Mochi's bubble, a dim with a hole, and a pointing hand. Only level 1 and only once. The obstacle and booster tutorials come later and must be able to reuse the same pieces.

## The flow (Ari's answers, 2026-11-27)

| Step | Trigger in | What the player sees | Game | Leaves on |
|---|---|---|---|---|
| 1 Tap | level ready (cover revealed) | Dim everywhere except train 0 and its yard cells. Hand on the train. Bubble: "Tap the train to send it to the loop!" (pose by position) | runs, only train 0 can be tapped | `TrainDeparted` for train 0 |
| 2 Ride | step 1 done | No dim, no hand, bubble hidden | runs | first `TrainOnLoop` |
| 3 Loop | step 2 done | Dim everywhere except the loop sign. Bubble explains the loop limit, using the real cap (3) | **frozen** | a tap anywhere, "Tap to continue" shows after 2 s |
| 4 Last train | step 3 done | Hand on the last idle train, no dim. Bubble: "Now tap the last train!" If the train would not fit, the loop gains slots first (see "Unloseable"). | runs | `TrainDeparted` for that train |
| 5 Done | the last train reaches the loop (`TrainOnLoop`; Ari, point 1) | Mochi proud pose, bubble "Good Job!", fades by itself | runs | fade ends, tutorial saved as done |

Boosters (Crane, +2 loop) are hidden for the whole tutorial, steps 1 to 5 (Ari; also GDD §9). Taps on the board follow a policy per step: step 1 only train 0, step 2 none, step 3 none (the game is frozen), step 4 only the last train, step 5 any. This stops the player from tapping the second train early and skipping a step.

Rules for every step: one bubble each (step 2 has none). A tap on the bubble skips the dialogue. In steps 1 and 4 a tap on the bubble only hides its text, because the player must still tap the train. Dim and hand stay.

## Unloseable (Ari, point 4)

In level 1 every train has 3 carriages (5 cells minus 2 engine cells; by my reading of `LevelDef.Carriages`, not yet run) and the loop cap is 3, so one train fills the loop. If the first train is still on the loop when the player taps the last one, the tap gets `NoRoom`. To make the tutorial impossible to lose, the loop gains slots during the tutorial:

- The extra slots are granted at the start of step 4, and only as many as the last train needs. The sign animates through the existing `LoopExtended` event, the same as the +2 booster. Step 3 therefore still explains the real cap (3) that the sign shows.
- Core change: the existing internal `Simulation.RaiseCapacity` gets a small public entry point for this. The level file, its stored solution and its metrics are not touched, and the loop is not resized (same as the booster).
- Because it is unloseable, a mid-tutorial restart only happens when the player chooses it from Settings, and then the tutorial starts again from step 1.

## Scope

In: the flow above, the dim, the hand, the bubble behaviour, a saved "done" flag, tests.
Out: the obstacle and booster tutorials, win/lose/revive popups, a tutorial for any other level, a "replay tutorial" button.

## Design

**Pure C# (Core, EditMode-tested).** `TutorialFlow` is a small state machine. It takes inputs (`LevelReady`, `TrainDeparted(id)`, `TrainOnLoop`, `Tapped`, `Seconds(dt)`) and exposes the current step, the target (train id, or loop sign), whether the game is frozen, whether the hint shows, and whether it is finished. `TutorialLayout` picks Mochi's pose: up-right when the highlighted spot is above the bubble, down-right when below. No Unity types, no `Time`.

**Save.** One new `SaveData` field, `tutorialLevel1Done` (default false), `CurrentVersion` stays 2 because a missing field reads as false (a round-trip test and an old-save test prove it). The tutorial only starts when the level is the first playlist level and the flag is false, so a player who is already past level 1 never sees it. `SaveData.Copy()` lists every field by hand and `AppFlow.Commit` copies before every write, so the new field must be added to `Copy()` or the next heart or coin save would reset it; a test proves `Copy()` keeps it. AppFlow gets one `CompleteTutorial` commit, like the other saves.

**Game code.**
- `TutorialDirector` (MonoBehaviour): subscribes to `GameController.EventDispatched`, feeds `TutorialFlow`, drives the views. It does nothing without an app session or when the flag is set. A restart or retry of level 1 starts the tutorial again from step 1 until it is done.
- `GameController` gets two small members: a tutorial hold that joins `Frozen` (sim and taps stop, UI keeps working), and a tap gate (the one train id that may be tapped, or none).
- `BoardCamera` exposes the world-to-screen conversion; `BoardView` already gives train roots and yard points. The director builds the hole rectangle from them every `LateUpdate`, so it follows camera framing and safe area.
- `TutorialDimView`: a full-screen graphic with the spotlight material. It also implements `ICanvasRaycastFilter`: taps inside the hole pass through to the board, taps outside are blocked. That is how "dim blocks everything else" works without touching `GameController`'s pointer code.
- `PointerHandView`: bobs the hand sprite with DOTween (8 canvas units, 0.45 s, as in Pawtisserie). Reduced Motion turns the bob off.
- `MochiBubbleView`: sets the text, picks the pose through `MochiAvatarView`, fades in and out, and shows "Tap to continue" after a configurable delay. All timing uses unscaled time.
- `TutorialSettings` (ScriptableObject, created in the Editor): bubble texts, hint delay (2 s), fade times, hole padding and feather, "Good Job" hold time. No literals in code.

**Assets, ported from the old project (read-only source, found by Watt).**
- `icon_finger.png` (256 x 256, fingertip about (85, 13), pivot (0.35, 0.90)) goes to `Art/UI/Tutorial/` (LFS).
- `TutorialSpotlight.shader` and its material (up to eight feathered rounded-rectangle holes) go to `Art/Shaders/`. I will rename it to the project's `CatExpress/...` shader naming and check it renders in URP 14 as a UI graphic.

**Prefabs (no new scenes).** `TutorialOverlay.prefab` (Overlay canvas above the HUD and below the loading cover; holds the dim, the hand and the bubble, and has no script of its own beyond them) and `TutorialDirector.prefab` (only the director, wired to the scene objects it needs). The director is separate so the overlay prefab can be loaded alone by the view tests. `MochiBubble.prefab` gains `MochiBubbleView`; its root CanvasGroup currently has raycasts off, so the view turns them on while a bubble is visible (otherwise it could not receive the skip tap). `Game.unity` gets two prefab instances: `TutorialOverlay` and `MochiStage` (the only scene change; listed in the report). Home gets a stage instance later, with the popups. This changes what I told you earlier (a persistent stage root): a Game-scene instance is simpler and a persistent one only pays off once Home also shows Mochi (open point 2).

## Files affected

| Kind | Files | Needs the Editor |
|---|---|---|
| Core (pure C#) | `TutorialFlow`, `TutorialLayout`, `SaveData` field, `JsonFileSave` check | no |
| Game code | `TutorialDirector`, `TutorialDimView`, `PointerHandView`, `MochiBubbleView`, `GameController` (hold, gate), `BoardCamera` (accessor), `AppFlow` (complete, pending) | no |
| Assets | `icon_finger.png`, shader and material, `TutorialSettings.asset` | yes |
| Prefabs | `TutorialOverlay`, `MochiBubble` (edited) | yes |
| Scene | `Game.unity`: two prefab instances | yes |
| Tests | EditMode: flow, layout, save round trip, old save, `Copy()` keeps the flag. PlayMode: level 1 run-through. Existing fixtures that start on `lvl-0017` with a session (`FreshBootContinuesInGame...` and the fresh-save Boot test) get the done flag seeded in their `MemorySave`, because the step-3 freeze would otherwise stall their scripted win; this adapts the fixture to the new rule and weakens nothing | yes (run) |
| Docs | `PROJECT.md` (Scenes row, roadmap, log, and a decision row: GDD 13.2 puts the loop meter in level 3, Ari's flow teaches it in level 1) | no |

## Risks

- **Order and timing.** The tutorial must wait for the loading cover to finish revealing (`AppFlow.IsTransitioning`), and the Mochi stage must be bound before the bubble shows. The director starts in `Start` from the level-ready event, not `Awake`.
- **Freeze.** The hold must not use `Time.timeScale` (rule). It only stops the simulation; the bubble, hint and Mochi's Animator keep running on unscaled time.
- **Hole accuracy.** Train cells are 3D objects seen through a tilted camera. I will use the screen bounds of the train's renderers plus padding, not the flat cell grid, and check it on screen at two aspect ratios.
- **Raycast filter.** A hole that passes taps through must not break the HUD buttons: the dim sits below the HUD canvas order, so HUD buttons stay usable in steps where the dim is on (to confirm: should Settings be blocked during the tutorial? default: yes, blocked by the dim outside the hole).
- **Statics.** None added. The tutorial state lives on the director and resets on level load.
- **Shader port.** The spotlight shader was written for the old project's pipeline; it must compile and render with URP 14 and the Overlay canvas.
- **Save.** Adding a field changes the committed save shape; the old-save test guards it.

## Sections and checks

Tests run once at the end of each section, as Ari asked, not after every edit.

1. **Logic and save.** `TutorialFlow`, `TutorialLayout`, save field, EditMode tests. Check: all EditMode tests pass, Console clean.
2. **Views and assets.** Port the hand and shader, build `TutorialDimView`, `PointerHandView`, `MochiBubbleView`, the settings asset and `TutorialOverlay.prefab`. Check: compile clean; a Play-mode screenshot of each view on its own.
3. **Wiring and the real run.** `TutorialDirector`, the `GameController` hold and gate, the two instances in `Game.unity`. Check: a PlayMode test drives level 1 through all five steps (including the freeze, the 2 s hint, the skip, the saved flag, and no tutorial on the next launch), plus screenshots of steps 1, 3, 4 and 5 for Ari to judge.

Definition of done: sections 1 to 3 pass their checks, the Console has no new errors or warnings, `git diff --stat` shows only the files above, `PROJECT.md` is updated, and Ari has seen the screenshots. Not covered: a device check and profiling (none planned).

## Open points for Ari (with my recommendation)

1. **Answered:** step 5 starts when the last train reaches the loop. The win panel waits for the "Good Job!" fade (its delay is longer only during the tutorial).
2. **Answered (Ari, 2026-11-27):** the Mochi stage lives in the Game scene. Every Mochi use is in the Game panel: pointing (tutorials), proud ("Good Job", finishing a level, reused a lot), celebrating (win panel), worried (revive panel), sad (lose panel). Home needs none for now.
3. **Answered, yes:** Settings are blocked by the dim outside the hole.
4. **Answered:** the tutorial cannot be lost (more loop slots, see "Unloseable"). A restart from Settings starts it again from step 1.
5. **Answered, fine:** the texts (English): 1 "Tap the train to send it to the loop!", 3 "The loop only has {0} slots, and one train fills them all. Don't let it fill up!" (reworded 2026-11-27: the loop counts carriage slots, not trains), 4 "Now tap the last train!", 5 "Good Job!".

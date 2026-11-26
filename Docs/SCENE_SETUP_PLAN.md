# Scene setup plan: see the world in Edit mode, place it with prefabs

Status: **draft, waiting for Ari's answers** (2026-11-27). Nothing in this plan has been started.

## What Ari asked for

1. Like Flow-Blast and Sand Drop: put game objects in the scene so the screen can be arranged in Edit mode, not only in Play mode.
2. Do it with prefabs, instead of code that spawns everything.
3. HUD safe area should work in Edit mode too (today the level pill hides behind the simulated notch until Play).

## What is true today (verified in code and in Play)

- `Game.unity` has four root groups (`--CONTROLLERS--`, `--WORLD--`, `--RENDERING--`, `--USER INTERFACE--`) plus `CheatPanel`. `--WORLD--` holds one `Board` prefab instance. In Edit mode it is empty: `BoardView.Build` makes the whole tree (terrain, ballast, dressing, rails, tunnels, stations, depot, trains, sign) when a level loads.
- Four separate pieces of code fit content to the safe area, and none of them run in Edit mode: `GameHud.LateUpdate`, `MenuSafeArea`, `TrainBubbles`, and `SandDrop.SafeAreaFitter` (this one runs `OnEnable` and `Update`, no `ExecuteAlways`). `BoardCamera` also frames the board from the safe area.
- Where things sit on screen comes from numbers: `StageMapSettings` (loop and yard place), `LoopSignSettings.gap`, `PlateauSettings`, and the layout maths in `ReferenceLayout`.
- Trees, bushes, rocks, grass and flowers are placed by a generator (`TerrainDressing.Place`, seeded, with keep-out rectangles), not by hand.

## What can and cannot be hand-placed (measured on all 20 levels)

| Thing | Same on every level? | Evidence |
|---|---|---|
| Mountain terrace, field, light, camera | Yes | one mesh, fixed camera |
| Stations | 3 on every level | `StationX.Length` is 3 for all 20 |
| Loop ring size | **No**: depends on the loop capacity | ring width 189 px at cap 3 (level 1), 234 px at cap 4, 250 px at cap 7 (level 16); car size 48 down to 25 |
| Yard rails and arches | **No**: depend on the grid | grid 3x4 up to 6x7; yard arch x from 64 to 136 px |
| Loop arch x | Almost (71.5 to 73.1 px) | |
| Dressing (trees, rocks) | Placed around the rails, so it follows them | keep-outs come from the layout |

So the rails, the tunnels and the yard cannot be one hand-placed object: they change with the level. Dressing, terrain, sign spot and zone places can.

## Proposed design

**A. Safe area in Edit mode (small, do first).** One shared `[ExecuteAlways]` component that fits a RectTransform to the safe play column (the maths already exists and is tested: `BoardProjection.SafeColumnAnchors`). It replaces the copies in `GameHud`, `MenuSafeArea` and `TrainBubbles`. `SandDrop.SafeAreaFitter` is the Sand Drop kit's own, so it stays but gets `ExecuteAlways`. In Edit mode it reads the Game view or Device Simulator safe area.

**B. Hand-placed scenery as prefabs.**
- `Scenery.prefab` instance in `--WORLD--`: the mountain, the field, and the trees, bushes, rocks, flowers and grass as separate prefab instances you can drag around.
- A one-time Editor menu, **CatExpress > Scene > Bake dressing**, runs the current generator once for a reference level and writes the pieces as prefab instances. That gives you a starting layout instead of an empty hill. After that the generator is no longer used at runtime.
- Keep the clearing rules as a check, not a generator: a validator warns when a hand-placed piece sits on a rail or the sign for any level.

**C. Anchors instead of numbers.** Empty marker objects in the scene with gizmos: `LoopZoneAnchor`, `YardZoneAnchor`, `LoopSignAnchor`. `BoardView` reads their positions in place of `StageMapSettings` positions and `LoopSignSettings.gap`. Move them in Edit mode and see where the loop, the yard and the sign land.

**D. Edit-mode preview of the generated rails (recommended over per-capacity prefabs).** `BoardView` gets an Edit-mode preview of level N, built into a child that is never saved (`HideFlags.DontSave`) and removed when entering Play or saving. A level number field on `BoardView` picks the level. You see the rails, tunnels, yard and trains while placing scenery, and nothing generated lands in the scene file.

Not proposed: hand-built rail prefabs for every capacity and grid size (5 loop sizes times about 12 yard sizes; any rail change would have to be made many times).

## Steps (each ends with a Play check and tests)

1. Safe area component, replace the four copies, `ExecuteAlways`. Check Edit mode with the simulated notch, and Play unchanged.
2. Anchors (C) and the preview (D). Check that Play and Edit mode agree for levels 1, 2 and 16.
3. Bake tool and `Scenery.prefab` (B). Remove runtime dressing from `BoardView`. Compare Play captures before and after.
4. Validator for hand-placed pieces on rails; docs and `PROJECT.md`.

## Files and what needs the Editor

- Scripts: new safe-area component, new anchor and preview code, `BoardView`, `GameHud`, `MenuSafeArea`, `TrainBubbles`, `BoardCamera` (reads the anchors), one Editor script for the bake menu and the preview.
- Prefabs and scene (Editor only): `Scenery.prefab` (new), `Board.prefab`, `GameHud.prefab`, `Popups`, and **`Game.unity`**: scenery instance, three anchors, nothing else.
- Tests: `TerrainDressing` tests are kept while the bake tool uses it; `BoardTreePlayModeTests` change (the `Terrain/Dressing` group goes away); new tests for the safe-area component and the anchors.

## Risks

- `ExecuteAlways` runs in Edit mode and across domain reloads: components must not throw on empty fields and must not allocate or destroy outside play without `DestroyImmediate`.
- A preview built in Edit mode must never be saved into the scene or a prefab, or it will show up as scene churn.
- The scene file changes by hand-placed objects; merges are hard to read. Keep it to the pieces listed above.
- Removing the runtime generator is a one-way step: later changes to the rail layout will not move trees. The validator is the guard.
- The Editor Game view safe area is stale at times (seen on 2026-11-26): Edit-mode checks need a clean Game view size.

## Definition of done

- Edit mode shows the mountain, hand-placed scenery, the sign and the zone anchors without entering Play; a level preview shows the rails.
- HUD pill and gear sit below the simulated notch in Edit mode, and the same in Play.
- Play captures of levels 1, 2 and 16 look the same as before (apart from scenery you moved on purpose).
- EditMode and PlayMode tests pass; no new Console errors; `git diff --stat` shows only the files listed; `PROJECT.md` and the GDD notes updated.

## Questions for Ari (with my recommendation)

1. **Scope of hand placement.** Terrain, scenery, sign and zone anchors by hand, rails generated (my recommendation), or something wider?
2. **Dressing.** Bake the generator once, then hand-move and stop generating at runtime (recommended), or keep generating every level?
3. **Rails in Edit mode.** A saved-nowhere preview of level N (recommended), or per-capacity and per-grid rail prefabs?
4. **Safe area.** One shared component for HUD, popups and menus (recommended), or patch each copy?
5. **Scenes.** `Game` first, then safe area only on `Boot`, `Splash` and `MainMenu` (recommended)?
6. **Branch.** I would branch `feat/scene-setup` from `feat/hud-pause` (the HUD and terrain work is not on `master` yet). Fine, or merge first?

# Scene setup plan: see the world in Edit mode, place it with prefabs

Status: **approved by Ari on 2026-11-27 (all recommendations kept, Game scene first).** Steps 1 and 2 are done and committed (safe area, Edit-mode preview, anchors). Step 3 and 4 are planned in "Step 3 and 4 in detail" below and wait for Ari's go.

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

## Step 3 and 4 in detail (written 2026-11-27, waiting for Ari's go)

### Scope
- **Changes:** the mountain, the field and the dressing (trees, bushes, rocks, flowers, grass) stop being spawned at runtime and become saved prefab instances you can move in Edit mode.
- **Stays generated:** rails, tunnels, stations, depot, trains, passengers, and the ballast (the concrete bed under the rails). They depend on the level, so they cannot be one hand-placed object.
- **Not touched:** the old generated-plateau fallback in `BoardView.BuildTerrain` (used only when the terrain kit is incomplete; it is dead while the kit is set). I will flag it, not remove it.

### What the code does today (verified in code)
- `BoardView.BuildKitTerrain` places the mountain with `PlaceKit`, which makes one runtime material per slot (Grass, Rock, Lip, Foot, TunnelDark) from the colours in `PlateauSettings`, and builds a height map from the mountain mesh.
- That height map is also used by the sign (`MountainHeightAt`) and by the dressing (`KitGround`: skip steep ground, sit on the surface).
- `BuildDressing` runs `TerrainDressing.Place` for the **current level**, maps each item through that level's stage map, and skips items in the sign clearing. So today the trees move a little with every level.

### Design
1. **`Scenery.prefab`** (new), nested in `Board.prefab` so `BoardView` can reference it (a prefab asset cannot point at a scene object). It holds `Mountain` (the fbx with saved materials), `Field`, and a `Dressing` group of prefab instances. You still move the pieces on the `Board` instance in `Game.unity`, or in Prefab Mode.
2. **Saved materials.** Five material assets for the mountain slots, with today's colours copied from `PlateauSettings`. The colours then live on the materials, not in code. The `PlateauSettings` slot colours the kit path used become unused (left in place, noted in `PROJECT.md`).
3. **Height map from the saved mountain.** `BoardView` gets a serialized `scenery` reference and builds the height map from its mesh once, so the sign still sits on the ground.
4. **Bake menu, CatExpress > Board > Bake dressing.** Runs the generator once for a chosen level and writes the pieces as prefab instances (`PrefabUtility.InstantiatePrefab`) with their final position, yaw and scale. Then **drops every piece that would land on the rails, ballast or sign of any of the 20 levels**, so nothing hand-placed is ever under a rail. Undoable. Refuses to overwrite a dressing group you have already moved unless you confirm.
5. **Validator.** One pure check in `CatExpress.Core`-style code (EditMode tested): for each level, is a piece inside a rail keep-out rectangle or the sign clearing? Run by a menu item (**Check dressing on all levels**) and by an EditMode test over the saved prefab, so moving a tree onto a rail fails a test instead of shipping.
6. **Remove runtime dressing** from the kit path in `BoardView` (`BuildDressing`, `KitGround`, `InLoopSignClearing` for dressing). `TerrainDressing` and its tests stay, because the bake menu uses them.

### Steps (each ends with tests and a Play check)
1. Material assets, `Scenery.prefab` with mountain and field, `scenery` field and height map from it. Play must look the same (mountain, field, sign height). Dressing is still generated here.
2. Bake menu and validator with EditMode tests. Bake once, look at it in Edit mode.
3. Remove runtime dressing, update `BoardTreePlayModeTests` (the `Terrain/Dressing` group goes away; `Terrain` keeps `Field`, `Mountain`, `Ballast`), add a PlayMode check that the saved dressing exists and the validator passes.
4. Docs: `PROJECT.md`, the GDD note, and a short "how to move scenery" paragraph in this file.

### Files and what needs the Editor
- Code: `BoardView`, new `SceneryView` (holds the pieces and exposes the mountain mesh), new Editor script for the bake and check menus, new validator class and tests. `TerrainDressing` unchanged.
- Editor only: five material assets, `Scenery.prefab`, `Board.prefab` (nests it). `Game.unity` should not change; the scenery lives in the `Board` prefab.
- Tests changed: `BoardTreePlayModeTests`. New: validator tests, a saved-dressing test.

### Risks
- **Look changes by design.** Hand-placed trees no longer shift between levels. Levels with a bigger loop will have a tree-free zone where the rails are (the bake drops those pieces), so the hill may look a little emptier than today on some levels. I will compare captures of levels 1, 2 and 16 before and after and tell you what changed.
- The mountain materials stop being built in code; a wrong colour copy would show as a colour shift. I will compare pixels at the same spots.
- Removing the generator is one-way: later rail changes will not move trees. The validator is the guard.
- Baked pieces sit on the mountain surface at bake time; if the mountain mesh changes, pieces need a re-bake or a manual nudge.

### Definition of done
- Edit mode shows the mountain, field and dressing in place, with the level preview on top.
- Play captures of levels 1, 2 and 16 match before and after, apart from the dropped pieces.
- Validator and all EditMode and PlayMode tests pass, no new Console errors, `PROJECT.md` updated.

### Questions for Ari (with my recommendation)
1. **Where the scenery lives.** Nested in `Board.prefab` (my recommendation, so the code can read the mountain), or loose in `--WORLD--` of `Game.unity`?
2. **Which level to bake from.** Level 16 (largest loop, so the keep-out is the widest and fewest pieces get dropped later), or level 1?
3. **Dropped pieces.** Drop every piece that touches the rails of any level (recommended, so no level has a tree on its rails), or only check level 1 and let you move the rest by hand?
4. **Old fallback terrain.** Leave the generated-plateau fallback in `BoardView` as is (recommended for now), or delete it in this step?

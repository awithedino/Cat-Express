# UI, prefabs and scene hierarchy conventions

**Status (2026-11-20): answered decisions 2, 3, 4, 12 are approved by Ari; decision 1 (canvas render mode, reference resolution, camera) follows the Pixel Pop project, read on 2026-11-20.** Distilled on 2026-11-20 from Sand Drop (SD) and Pawtisserie (PAW). Nothing here changes a Project Setting, package or scene. Apply it from M3 (the `Game.unity` greybox, `Docs/IMPLEMENTATION_PLAN.md` §M3). The answers are in [README.md](README.md#decisions) and mirrored in `.claude/rules/unity-ui.md`. Ari's direction is a **2.5D/3D world from meshes with UI above it**, so references below to "world sprites" may become meshes; the structure rules (UI-1 to UI-12, UI-14 to UI-20) do not depend on that.

**Evidence labels:** *doc* = stated in an old project's doc; *verified* = also seen by the survey in an old project's scene, prefab or script (and, where marked, re-checked by Claude). Nothing below has been tried in Cat Express yet. Rule IDs (`UI-n`) are for citing in reviews and commits.

Sources (read-only, outside this repo): `PAW/Docs/Design/UI-LAYOUT-SYSTEM.md`, `UNITY-HIERARCHY-AND-PREFABS.md`, `PREFAB-NESTING-VISUAL-GUIDE.md`, `UI-RESTYLE-AND-HOME-DESIGN-NOTE.md`, `PAW/.claude/rules/unity-ui.md`; `SD/Docs/Design/UI-SPEC.md`, `UI-NESTING-DESIGN-NOTE.md`. Roots: `A:\project game\Pawtisserie`, `A:\project game\Sand Drop`.

---

## 1. Scene structure

| ID | Rule | Evidence |
|---|---|---|
| UI-1 | Scene roots are empty separator objects: `--CONTROLLERS--`, `--WORLD--`, `--RENDERING--` (camera), `--USER INTERFACE--`. Create only the ones the scene needs. **The scene holds prefab instances only**: no loose sprites, no one-off UI. This matches `AGENTS.md` §1 ("build new things as prefabs"). | doc; root names verified in PAW `CoreGameplay.unity` and SD `Game.unity` |
| UI-2 | Exactly **one `EventSystem` per scene**, under `--USER INTERFACE--`, as its own prefab, never inside a world prefab (a second one breaks input without an error). | doc; PAW has `EventSystem.prefab` |
| UI-3 | **One controller object per scene.** It holds the serialized references. **A prefab never references a scene object.** Scene-only references are set on the scene instance, so any prefab can be dropped into another scene. | doc (PAW and SD agree) |
| UI-4 | A prefab's **root holds the one script**. Every part it uses is a `[SerializeField]` on that root. No `transform.Find`, no `GetComponentInChildren` by name. An empty field throws and **names itself** (`IsConfigured`, or a small `Need(field, owner, "field")` helper once UI grows). | doc; helpers verified in SD and PAW code |

## 2. Prefab nesting and naming

| ID | Rule | Evidence |
|---|---|---|
| UI-5 | **Positioned vs animated.** Whatever places an object (layout group, anchor, code) moves the **root**. Every animation (pop, tilt, squash) moves only an inner **`Visual`** child. Never tween the `anchoredPosition` of a child under a Layout Group. This is also the DOTween/Feel rule: tweens and MMF feedbacks act on `Visual`, never on the node the layout or the simulation positions (`PROJECT.md` §6 rules 4 and 5, plan §4.6). | doc |
| UI-6 | **Layout Group recipe:** `childControlWidth/Height` OFF, `childForceExpand` OFF, alignment upper (vertical) or left (horizontal). The group places the child; the child keeps its size. Children sit on a centred anchor, saved at (0,0). A lone part uses an anchor, not an empty spacer object. | doc; SD numbers were read from its live Editor |
| UI-7 | **Measure only after layout runs.** Call `Canvas.ForceUpdateCanvases()` before fitting a panel from its bounds. `LayoutRebuilder.ForceRebuildLayoutImmediate` on a root with no layout controller does nothing (this once shifted every SD popup sideways). | doc |
| UI-8 | **No Layout Group, `ContentSizeFitter` or `Mask` on anything animated every frame** (a layout rebuild per frame costs on a phone). Popups have a **fixed size**. At most **one** `ContentSizeFitter` per popup, on its `Visual`, and only where text length varies. | doc (PAW cut 6 and 4 fitters to 0 and 1) |
| UI-9 | **The hierarchy mirrors the screen.** Sibling order is reading order (top to bottom, left to right) unless draw order says otherwise (a footer or hand that must draw on top goes last). Role names (`Title`, `Buttons`, `Close`); never `Image (3)`, no spaces, no `(1)`. Runs of five or more numbered children sit under a plural parent (`Spots` > `Spot0..6`). Decoration (`Backdrop`) is separate from content. Test: delete `Backdrop` and the game still plays. | doc; PAW trees applied it |
| UI-10 | **Repeated things are one prefab with N instances** (a booster bar is one button prefab ×3 in a Horizontal group), never hand-made copies: a PAW hand-made copy silently missed prefab edits. Use a variant for "same thing, another look". A repeated row with several parts gets its own component. | doc |
| UI-11 | **Restructure by re-parenting, never by recreating** (references survive). New group parents get position 0, scale 1 and the same anchors. Work innermost prefab first, and check the diff of every prefab that nests the one you changed (`AGENTS.md` §6). | doc; PAW guide says it was not yet proven in Unity |
| UI-12 | **Values live on the prefab or in a config asset**, with `[Tooltip]`. Do not compute a look that was hand-authored; compute only genuinely dynamic layout. Read a prefab before editing it and never overwrite Ari's hand-set values. | doc (`OWNER-PREFERENCES` rules 11 and 13 in both old projects) |

## 3. Canvases, safe area and screen sizes

| ID | Rule | Evidence |
|---|---|---|
| UI-13 | **Split canvases by change frequency and input blocking:** `Canvas_Hud` (always visible), `Canvas_Popups` (panels, with a shared `Dim`), and a banner canvas only when a feature needs one. Each canvas has its own `SafeArea` child. **Ari chose sort orders Hud 10, Banners 20, Popups 30** (decision 3). PAW's prefabs use 100/110; do not copy those. | doc; PAW orders verified in `Hud.prefab` |
| UI-14 | **Safe area:** every canvas has a stretched `SafeArea` child sized from `Screen.safeArea`, re-applied when the safe area or screen size changes. All informative or interactive UI sits inside it. Keep the maths a **pure function** (`Anchors(Rect safe, int width, int height)`) so it is testable in EditMode. Backdrops and edge bands may bleed outside it (PAW `SafeAreaTopBleed`). | verified in SD `SafeAreaFitter.cs` and PAW `SafeAreaLayout.cs`, `SafeAreaTopBleed.cs` (Claude re-read SD's) |
| UI-15 | **Popup anatomy:** root has `CanvasGroup` + script, fixed size, centre anchor. Children: `Panel` (stretched frame, Raycast OFF), `Title`, `Body`, `Buttons`, `Close` (top-right, **last sibling** so it draws on top). Exactly one frame image. | doc; PAW `Canvas_Popups` has `Dim`, `SafeArea`, `Content` |
| UI-16 | **Popup behaviour:** one `PopupManager` per popup canvas (stack, shared `Dim`, back/Escape routing, ignores a duplicate open). Popups are saved inactive; the manager switches each on and straight off in `Awake` so its own `Awake` has run before it is used. While a panel shows, `blocksRaycasts` stops taps reaching the board. Animate on **unscaled** time. Shrink to fit the safe area with a margin (SD: 24 units), never enlarge. | doc |
| UI-17 | **Raycast Target ON only for interactive elements.** Touch targets at least **44 × 44 canvas units**. | doc |
| UI-18 | **Check every UI change at** 360×640, 400×800, 430×932 and a simulated notch (SD/PAW list). Cat Express adds one: a **wide screen** (tablet or desktop window) to check the GDD §11.2 column rule (play column width ≤ 0.64 × height, centred, the scene background fills the sides). Say what an edit-mode render cannot show (text, tweens, timing). | doc, plus Cat Express addition |
| UI-19 | **TextMeshPro:** outline and underlay are **material assets**, never set in code (it instantiates materials and logs errors in edit mode). Pre-populate the dynamic atlas with the characters used. Check Fredoka's glyph coverage (Vietnamese) before committing to it (`PROJECT.md` R8). | doc |
| UI-20 | **Lifecycle traps (SD):** a GameObject saved inactive has not run `Awake`; reset flags on every level load; pooled objects keep their last values until a reset runs. Same family as `AGENTS.md` §4. | doc |

## 4. Proposed zone map for Cat Express (needs Ari's OK)

From GDD §11.1, using the old projects' split (world art in the scene, chrome in uGUI). A world object never lives under a canvas, and the reverse.

| Zone (GDD §11.1) | Lives in | Notes |
|---|---|---|
| Header: level label, restart, sound | `Canvas_Hud`, `TopBar` | inside `SafeArea`; backdrop may bleed behind the notch |
| Loop zone (31%), loop meter, stations | `--WORLD--` | loop meter could be world or HUD: decide at M3 |
| Yard zone, input portal, ring, board | `--WORLD--` | plan: pointer to grid cell, no colliders (plan M3 step 4) |
| Footer: Crane, +2 loop, Hint | `Canvas_Hud`, `BoostersRoot` | one button prefab ×3 in a Horizontal group; animate each `Visual` |
| Tip label (tutorial text) | `Canvas_Hud` | floats over the bottom of the play area |
| Panels: level start, win, fail, out of hearts | `Canvas_Popups` | fixed size each; one fitter only where text varies (fail reason, hearts timer) |
| Bubbles on trains ("Toot!", "No room!") | world-space child of the train view | follows the train; 9-sliced `ui_bubble.png` |

Build a small **UI kit first** (`KitButton`, `KitButtonPrimary`, `KitIconButton`, `KitIconButtonClose`, `KitToggleRow`), then the four panels from it: restyling the kit then restyles every panel (PAW did this). Colour tokens are Image tints on the kit prefabs, not a theme ScriptableObject (PAW chose this on purpose). Rounded buttons: 9-slice with `pixelsPerUnitMultiplier` about 40 / element height, changed together with the height.

## 5. Adapt, do not copy

- **Canvas Scaler and render mode.** PAW: Screen Space - Camera, one orthographic camera, Scale With Screen Size, reference **400 × 800**, match width 0 (verified in `Hud.prefab:1220-1251`). SD: Overlay, **1080 × 1920**, match 0. The principle carries: **one reference resolution, and the canvas and the camera fit the same axis**. The numbers do not: Cat Express's board is the plan's reference stage (390.4 × 723, `IMPLEMENTATION_PLAN.md` §4.3) inside a GDD column of width ≤ 0.64 × height. **Decided (decision 1): follow Pixel Pop** (verified in its `CanvasGameplay.prefab` and `CanvasHome.prefab`): **Screen Space - Overlay**, Scale With Screen Size, reference **1080 × 1920**, match mode **Expand** (like SD's Overlay, not PAW's Camera mode). The world is a 2.5D/3D mesh scene seen through an orthographic camera pitched 70° (target aspect 9:19.5; details in `.claude/rules/unity-scenes-prefabs.md`). The earlier Screen Space - Camera 390 × 844 proposal is withdrawn. Overlay means UI never sorts between world objects: world-attached labels (train bubbles) use a world-space child canvas, which Pixel Pop's Gameplay scene also has (two world-space canvases).
- **Wide-screen handling (decision 2: HUD and panels inside the column).** Neither old project clamps a column. Reuse the structure (a pure, tested fit function plus a controller that re-fits on screen or safe-area change); the clamp is new work.
- **Sorting (decision 4: Order-in-Layer bands).** Cat Express needs bands for yard and rails, trains, stations and passengers, FX, all below the canvases (10/20/30). Real Sorting Layers are a Tags & Layers change (ask Ari). Bands apply to sprites; with a mesh world, depth orders meshes, so this may shrink once decision 1 is settled.
- **Play-mode checks (decision 14: allowed).** The old docs say "owner checks Play" because both old projects forbade Play mode through tools. Do **not** copy that wording: Claude may enter Play mode through the MCP, per `CLAUDE.md` §3 and `AGENTS.md` §7.

## 6. Skip

Hand fan and card layout, cooling rack, pastries and boxes (PAW); lives, coins, shop and booster-tab popups, `Superb`/`OutOfSpace` banners, splash canvas, cheat panel (SD); Home as a separate scene and `PlayerProgress` (not asked for); the Topicdom palette and reference-game restyle (a different look); the legacy-`Text`-to-TMP migration (Cat Express starts on TMP).

## 7. Known stale or contradictory points in the sources (do not repeat)

1. **Sort orders.** PAW `.claude/rules/unity-ui.md` says "Hud 10, Banners 20, Popups 30" (copied from SD). PAW's own design doc, `PROJECT.md` and its prefabs use **100 / 110** (re-checked: `Hud.prefab` has `m_SortingOrder: 100`). Do not copy that rules file without fixing the line.
2. **Render mode differs by project** (PAW Camera, SD Overlay). Do not mix their numbers.
3. **Scene root order.** PAW's guide recommends CONTROLLERS, WORLD, RENDERING, USER INTERFACE; the scene file lists them in a different order and it is unconfirmed whether that was fixed. Use the recommended order.
4. **`Background` + `SafeArea` per canvas** is described in PAW's layout doc but `Hud.prefab` has no `Background` object. Treat the backdrop placement as unverified in practice.
5. **The old "Today / Target" trees** in PAW's nesting guide (§1–§10) are an audit that is now historical; only §12 shows the built result. Its SD numbers (for example `SettingsPopup` 863 × 1219) belong to a 1080-wide canvas.
6. **How the layouts look was never fully seen rendered** in either project (edit-mode renders could not draw UI); later Play review was still "pending". Treat the structure as sound and the exact values as starting points.
7. **Orientation.** PAW's Player setting stayed Auto Rotation while the design was portrait. Locking portrait is a Project Settings change (`PROJECT.md` §5, D4).

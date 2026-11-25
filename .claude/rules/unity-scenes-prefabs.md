---
paths:
  - "**/*.unity"
  - "**/*.prefab"
  - "**/*.meta"
---
# Scenes and prefabs

Source: `Docs/conventions/UI-AND-PREFABS.md`, `Docs/conventions/SCENES-AND-SERVICES.md`; `AGENTS.md` §1 and §6.

- Never hand-edit scene or prefab YAML while an Editor is connected. Work through the Editor or Unity MCP. Never touch `guid` or `fileID`, and keep every `.meta` with its asset.
- **Scene roots** are empty separators: `--CONTROLLERS--`, `--WORLD--`, `--RENDERING--`, `--USER INTERFACE--` (only the ones needed). **The scene holds prefab instances only**: no loose sprites, meshes or one-off UI.
- Exactly **one `EventSystem`** per scene, its own prefab under `--USER INTERFACE--`, never inside a world prefab.
- **One controller object per scene** holds the serialized references. A prefab **never references a scene object**; scene-only references are set on the scene instance.
- A prefab's root holds its one script. Whatever positions an object (layout, anchor, simulation) moves the **root**; every animation and feedback moves only an inner **`Visual`** child. Never two writers on one channel.
- Restructure existing prefabs by **re-parenting**, never by recreating them. Work innermost prefab first and check the diff of every prefab that nests the one you changed. Repeated things are one prefab with N instances; use a variant for another look.
- The hierarchy mirrors what is on screen: reading order, role names (`Title`, `Buttons`, `Close`), no `Image (3)`, plural parent for runs of 5 or more numbered children, decoration separate from content.
- Before saving a scene: `git diff --stat` touches only that scene and intended prefabs, no Play-mode leftovers. List every scene change in the report.
- **Ari's hand-tuned work is protected.** Read a prefab before editing it, re-read files that changed on disk, and never restore a hand-adjusted prefab or scene from git.
- **While Ari is in Play mode, make no script, prefab, scene or asset edits** (a recompile ends the session); documents only.
- Scene files live in `Assets/CatExpress/Scenes/`. Changing the Build Settings scene list is a settings change: ask first.
- A world object never lives under a canvas, and a canvas never lives under a world prefab. The world is 2.5D/3D (meshes and prefabs) with Overlay UI above it.
- **Gameplay camera (follow Pixel Pop; read from its `--- ENVIRONMENT ---.prefab` and `Gameplay.unity`, 2026-11-20, Ari asked for these):** one camera tagged `MainCamera` under `--RENDERING--`. **Orthographic.** Rotation **(58°, 0°, 0°)** (a tilted top-down view, looking down and forward; Pixel Pop uses 70°, Ari approved 58° for Cat Express on 2026-11-26, set by `CameraLayoutConfig` and applied by `BoardCamera`). Clear flags solid colour. Near **0.1**, far **50**. Pixel Pop's scene position is (0, 5.45, 3.5) over a prefab default of (0, 17, -0.84): treat position as per-board: `BoardCamera` sets it from `CameraLayoutConfig`.
- **Ortho size and aspect:** base **orthographic size 11** at the target aspect **9:19.5** (width/height ≈ 0.4615). For other screens multiply it by `Lerp(1, k, 0.5)`: when the screen is **taller** than the target, k = targetAspect / currentAspect (tall factor 0.5); when **wider**, k = currentAspect / targetAspect (wide factor 0.5). Examples: 9:16 gives about 12.2, 9:19.5 gives 11, 9:21 gives about 11.4, 3:4 gives about 14.4. Pixel Pop clamps its range to 7–11 in a `CameraLayoutConfig`; its code applies the compensation once at level start.
- Keep the aspect maths a **pure, tested function** (no `Screen` access inside it) and the numbers (base size, target aspect, factors, min/max) in a config asset with tooltips, like Pixel Pop's `CameraLayoutConfig`. Pixel Pop's **units are its own board scale** (cell size 1.1 to 2): retune the base size so Cat Express's board fits; the angle, the target aspect and the compensation method are what carry over.
- Not copied from Pixel Pop: Unity 6, URP 17 and the Input System (Cat Express stays on 2022.3 with the legacy Input Manager; URP is still open, `PROJECT.md` D4); the `PhysicsRaycaster` input on the camera (the plan maps pointer to grid cell without colliders, `Docs/IMPLEMENTATION_PLAN.md` M3); the perspective camera of its Home scene (FOV 60 at (0, 1, -10)); the Spine, SDK and ads packages.

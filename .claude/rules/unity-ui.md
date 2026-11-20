---
paths:
  - "Assets/CatExpress/Prefabs/UI/**"
  - "Assets/CatExpress/Scripts/Game/UI/**"
  - "Assets/CatExpress/Scripts/Game/Views/**"
---
# UI and view prefabs

Source: `Docs/conventions/UI-AND-PREFABS.md` (rule IDs UI-n). Canvas and resolution values come from Ari's earlier game **Pixel Pop** (`A:\Work\Pixel-Pop`, read 2026-11-20; its `CanvasGameplay.prefab` and `CanvasHome.prefab`). Ari asked for them to be followed.

- **Canvas setup (follow Pixel Pop):** every canvas is **Screen Space - Overlay**, so UI draws above all gameplay. Canvas Scaler: **Scale With Screen Size**, reference resolution **1080 × 1920** (9:16 portrait), screen match mode **Expand**, match value 0 (it only matters for Match Width Or Height). Pixel Pop's Loading canvas uses 1080 × 2340, match 0.5; Cat Express has no loading overlay, so ignore it.
- **Screen ratio:** lay UI out for 9:16 and let taller phones show extra height (Expand never crops). The gameplay camera targets **9:19.5** (see `unity-scenes-prefabs.md`). Do not lock or assume one ratio in code; support 9:16 to 9:21 phones and a wide screen.
- **Canvases** are split by change frequency, each with its own `SafeArea` child: `Canvas_Hud` order **10**, `Canvas_Banners` **20** (only when a feature needs one), `Canvas_Popups` **30**. (Ari decided 10/20/30 on 2026-11-20. Pixel Pop uses other orders (Loading 1000/2000) and Pawtisserie 100/110; do not copy those.)
- **Player orientation:** portrait only. Pixel Pop's Player settings allow every rotation; do not copy that. Locking orientation is a Project Settings change (ask Ari).
- **Safe area:** a stretched `SafeArea` child sized from `Screen.safeArea`, re-applied when the safe area or screen size changes. Keep the anchor maths a pure, tested function. Backdrops and edge bands may bleed outside it.
- **Wide screens:** the GDD play column is at most 0.64 × height and centred. HUD and panels stay **inside the column**; the backdrop fills the sides.
- **Layout Groups:** `childControlWidth/Height` off, `childForceExpand` off, upper or left alignment; children on a centred anchor. Call `Canvas.ForceUpdateCanvases()` before measuring a panel. No Layout Group, `ContentSizeFitter` or `Mask` on anything animated every frame. Popups are fixed size, with at most one `ContentSizeFitter` (on `Visual`) where text varies.
- **Popups:** root has `CanvasGroup` and a script; children `Panel` (Raycast off), `Title`, `Body`, `Buttons`, `Close` (last sibling). One `PopupManager` per popup canvas (stack, shared `Dim`, back routing, ignores a duplicate open). Popups are saved inactive; the manager switches each on and straight off in `Awake`. Animate on **unscaled** time.
- **Raycast Target** on only for interactive elements. Touch targets at least **44 × 44** canvas units.
- **UI kit first:** `KitButton`, `KitButtonPrimary`, `KitIconButton`, `KitIconButtonClose`, `KitToggleRow`, then the four panels from them. Colours are Image tints on kit prefabs, not a theme ScriptableObject. Check any new theme asset with Ari first.
- **TextMeshPro:** outline and underlay are material assets, never set in code. Pre-populate the dynamic atlas. Check Fredoka glyph coverage (Vietnamese) before committing to it (`PROJECT.md` R8).
- **Check at** 1080×1920 (9:16), 1080×2340 (9:19.5), 360×640, 400×800, 430×932, a simulated notch and a wide screen. Say what an edit-mode render cannot show.
- Values (colours, sizes, offsets, durations) live on the prefab or in a config asset with tooltips. Do not compute a look in code and do not overwrite Ari's values.
- Order-in-Layer bands (not Sorting Layers) order world sprites; Sorting Layers are a Tags & Layers change (ask first). Meshes in a 3D world order by depth.

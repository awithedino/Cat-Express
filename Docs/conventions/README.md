# Conventions from Sand Drop and Pawtisserie

**Status (2026-11-20): all 15 decisions ANSWERED by Ari. Decision 1 (canvas, resolution, camera) follows the Pixel Pop project, read the same day.** Nothing here has been tried in Cat Express yet. The three docs collect what Ari's two earlier Unity games learned about arranging UI, scenes, systems and config, keeping only what fits Cat Express: a portrait puzzle game on Unity 2022.3 with a pure-C# fixed-tick simulation, legacy Input, JSON levels and DOTween/Feel for presentation.

The approved parts are mirrored as short rules in `.claude/rules/` (decision 13). Where this folder and a rules file differ, fix both. The zone map in `UI-AND-PREFABS.md` §4 was not reviewed one by one and stays a proposal.

| Doc | Covers | First needed |
|---|---|---|
| [UI-AND-PREFABS.md](UI-AND-PREFABS.md) | Scene roots, prefab nesting, naming, canvases, safe area, popups, screen-size checks, a proposed zone map | M3 (`Game.unity` greybox) |
| [SCENES-AND-SERVICES.md](SCENES-AND-SERVICES.md) | Boot and scene flow, services, session hand-off, save, flow reset, dev tools, folders and assemblies | `Game.unity` in M3; boot, save and services in M5 |
| [CONFIG-AND-TUNING.md](CONFIG-AND-TUNING.md) | Config ScriptableObjects, validation, config-to-sim hand-off, feel scaling, level-file rules, working docs | first lever in M1 |

## How these were made

Three read-only sub-agents (Sonnet) read the two projects' docs, `.claude/rules`, scripts and scenes, one area each; Claude then re-checked the key claims (canvas scaler and sort orders in `Hud.prefab`, both Build Settings files, `Services.cs`, `Bootstrap.cs`, `SafeAreaFitter.cs`, the stale `unity-ui.md`) and checked every rule against Cat Express's GDD, `PROJECT.md` and `Docs/IMPLEMENTATION_PLAN.md`. Each rule carries an evidence label. **Not verified:** none of the old layouts was fully seen rendered in Play mode (their own docs say Play review was still pending), and Claude read neither project's scenes in the Editor.

Old sources stay where they are and are not copied: `A:\project game\Sand Drop` and `A:\project game\Pawtisserie`.

## Where the sources went stale (apply with care)

Each doc ends with its own list. The two that bite most: PAW's `.claude/rules/unity-ui.md` says canvas orders 10/20/30 while its prefabs use 100/110 (Ari chose 10/20/30 for Cat Express, decision 3); and PAW's `FEEL-TUNING.md` still quotes a Box Departure value the asset no longer has. **Do not copy a source doc, rules file or number without checking it against the scene, prefab or asset.**

## Not copied on purpose

- **The old `Docs/OWNER-PREFERENCES.md`** as a file. Its adopted parts live in `.claude/rules/working-preferences.md`; the conflicting clauses were not adopted (decision 14).
- **Any free-floating timing lever** (Gameplay Speed, pace boost, `timeScale` pacing). See decision 9 for the speed-up Ari does want.
- **Game-specific content** (cards, sand, shop, economy numbers, art style).

## Decisions

Numbers 1–15 are "decision n" in the docs. They are separate from `PROJECT.md` D1–D13 and are logged there together as D14.

| # | Decision | Ari's answer (2026-11-20) |
|---|---|---|
| 1 | Canvas render mode, reference resolution, camera, screen ratio | **Follow the earlier game Pixel Pop** (`A:\Work\Pixel-Pop`, Unity 6000.3.10f1, URP 17.3), with **UI above gameplay** and a **2.5D/3D world built from meshes and prefabs**. Values read from its prefabs and scenes: canvases **Screen Space - Overlay**, Scale With Screen Size, reference **1080 × 1920**, match mode **Expand**; gameplay camera **orthographic, rotation (70°, 0°, 0°)**, near 0.1, far 50, base **ortho size 11 at a 9:19.5 target** with tall and wide compensation factors 0.5. Written into `.claude/rules/unity-ui.md` and `unity-scenes-prefabs.md`. Departs from the GDD's flat 2D top-down plan (`PROJECT.md` §5); the board-scale units and camera position are retuned in the M3 greybox. |
| 2 | Wide screens (column ≤ 0.64 × height) | HUD and panels stay **inside the centred column**; the backdrop fills the sides. |
| 3 | Canvas split and sort orders | **Hud 10, Banners 20, Popups 30.** |
| 4 | World draw order | **Order-in-Layer bands**, no Sorting Layers for now. Applies to sprites; a 3D world orders meshes by depth, so this may shrink once decision 1 is settled. |
| 5 | Scene set | **Boot, Splash, menu, Game.** The Town's form (tab, scene or overlay) is decided at M5. |
| 6 | Scene folder | `Assets/CatExpress/Scenes/`. |
| 7 | Save backend | Versioned JSON file in `persistentDataPath` behind `ISaveService`, with an in-memory version for tests. |
| 8 | Config split | Five assets (sim levers, economy, feel, audio, performance) under `Assets/CatExpress/Data/Config/`, each created when first needed. |
| 9 | Sim levers and speed | Global sim levers are **hashed** with `simVersion`. Ari wants the game to **speed up near the end of each level**. That is a **simulation rule** (a pure function of simulation state, in the sim tuning, hashed), not a `timeScale`. **Still open:** the trigger (for example only one train still moving, GDD §22) and the amount. The prototype has no speed-up, so prototype-parity traces must run with it off or stop before its trigger. |
| 10 | Seconds or ticks | **Seconds**, converted once to ticks and rounded up (plan P4). |
| 11 | Dev panel and Editor-only level hot-reload | **Yes, both, built early.** Ask before building. |
| 12 | UI kit first | **Yes**; colours as Image tints on kit prefabs. |
| 13 | `.claude/rules/*.md` | **Created now.** Canvas and camera values were added once Pixel Pop was read (decision 1). |
| 14 | Old working preferences | **Claude may enter Play mode** through the MCP. Adopted: read-only while Ari is in Play, protect hand-tuned work, short code comments, report format and numeric nudges. **Cat Express's `CLAUDE.md`/`AGENTS.md` win** over the old rules (trailer, precedence, "ask where the GDD is silent"). |
| 15 | Fast test loop (SimHarness, CompileCheck) | **Skip for now**; the MCP `run_tests` loop is enough. |

## Maintaining these docs

Keep them current-only (CF-16). When a rule is adopted in code, scenes or prefabs, record the file it lives in next to the rule; when Ari decides a point, update its status here, in `PROJECT.md` and in the matching `.claude/rules/` file. Do not add test counts or session evidence here.

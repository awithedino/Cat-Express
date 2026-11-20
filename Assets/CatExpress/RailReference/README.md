# Railbound reference kit

This folder contains presentation references recovered from the local Railbound Unity export. It is isolated from Cat Express gameplay code and level data.

## What is here

- `Meshes/` contains all 333 recovered native mesh assets.
- `Prefabs/Curated/Models/` contains 14 compact, script-free model prefabs extracted from the large variant containers: two engines, two carriages, a handcar, four rail/switch assemblies, tunnel, station, barrier, and semaphore models.
- `Prefabs/Curated/VFX/` contains five standalone, script-free particle prefabs for steam, car crash, car connection, tunnel crash, and rail rotation.
- `Prefabs/Curated/Environment/` contains four small scene-reference prefabs: the recovered decoration/lighting arrangement, its ground floor, the river line renderer, and the world-pivot UI root.
- `Prefabs/Sanitized/` contains script-free working copies for trains, track pieces, tunnels, stations, blockers, environment roots, and visual effects.
- `Prefabs/SourceGuidSanitized/` contains the same recovered hierarchies after script removal while retaining source prefab GUIDs for dependency tracing.
- `Materials/Recovered/`, `Textures/`, `Sprites/`, and `Shaders/Recovered/` preserve the material dependency relationships used by those prefabs.
- `Audio/SFX/` contains the 55 non-music clips from the recovered audio event map.
- `Metadata/RailElementCatalog.json` records source paths, GUIDs, element codes, audio events, and sanitisation results.

The recovered ShaderLab files are placeholder exports. They preserve shader names and properties but do not reproduce Railbound's final rendering. Rebuild approved production materials with Toony Colors Pro 2.

Treat this folder as immutable reference material. Build Cat Express production prefabs elsewhere under `Assets/CatExpress/Prefabs/` and replace third-party art and audio before release unless distribution rights are documented.

Start with `Prefabs/Curated/` for inspection and greyboxing. Use the two broad sanitised sets when you need another variant, embedded VFX, collider placement, or the original recovered hierarchy. The curated prefabs deliberately contain no Cat Express gameplay components.

The 23 curated prefabs validate with zero missing scripts, `MonoBehaviour` components, null mesh references, null material slots, or missing/error shaders. The broad source containers still include inactive and script-driven variants with empty material slots from the export; treat those as assembly references, not drop-in production prefabs.

The detailed integration sequence is in `Docs/RAIL_REFERENCE_IMPORT_PLAN.md`.

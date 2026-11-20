# Train game asset import plan

## Purpose

Bring the recoverable assets into Cat Express as an isolated reference kit. The kit supplies reusable mesh geometry, script-free prefab hierarchies, material and texture relationships, SFX, and native particle-system setups. Cat Express gameplay code and level data remain independent.

The import preserves source asset GUIDs in a sanitised source set while clean working copies receive new Cat Express GUIDs. The planned Cat Express versions should retain useful proportions and assembly ideas while using the game's own visual identity.

## Delivered scope

### Geometry

- Every recovered native `Mesh` asset, including locomotives, carriages, handcars, straight and curved rails, switches, tunnels, stations, barriers, semaphores, pressure plates, vegetation, terrain dressing, and props.
- Meshes remain individual Unity mesh assets so they can be reassigned to Cat Express materials and recombined into new prefabs.
- The import does not include runtime scripts.

### Prefabs

The following source prefabs form the primary reference set:

| Reference prefab | Cat Express use |
|---|---|
| `LocomotiveTile` | Engine proportions, model variants, steam emitter placement |
| `Car` | Carriage variants, handcar parts, coupling and collision effects |
| `RailTile` | Straight, corner, and multi-connection rail assemblies |
| `SwitchRailTile` | Switch rail, lever, base, and button assembly |
| `TunnelTile` | Tunnel shell and collision-effect placement |
| `StationTile` | Platform variants, signs, and station rail placement |
| `BarrierTile` | Crossing barrier and base |
| `SemaphoreTile` | Semaphore body and lamp parts |
| `PressurePlateTile` | Track button and press effects |
| `CarSwapTile` | Car-swap track assembly |
| `VFX_RailPlacement` | Standalone rail-placement particle effect |
| `DecorationScene` | Shared floor, light, decoration-light, and river arrangement |
| `WorldPivot` | Shared world-root arrangement |

Each imported prefab is opened through Unity, all `MonoBehaviour` components are removed recursively, and the cleaned hierarchy is saved as a new prefab. Native components such as transforms, renderers, mesh filters, colliders, particle systems, lights, audio sources, and animators are preserved when their references resolve. A second script-free set retains the original source GUIDs for dependency tracing.

For day-to-day inspection and greyboxing, a third `Prefabs/Curated/` set extracts compact objects from those large variant containers. The model set provides `EngineVariant0`, `EngineVariant1`, `CarriageVariant0`, `CarriageVariant1`, `Handcar`, `RailStraight`, `RailCorner`, `RailTripleRight`, `RailTripleLeft`, `SwitchHardware`, `TunnelModel`, `StationPlatform`, `BarrierStraight`, and `SemaphoreStraight`. The VFX set provides `TrainSteam`, `CarCrash`, `CarConnect`, `TunnelCrash`, and `RailRotate`. The environment set provides `RecoveredSceneArrangement`, `GroundFloor`, `RiverReference`, and `WorldPivotReference`. These prefabs also contain no `MonoBehaviour` components.

### Materials, textures, and shaders

- Import the material, texture, sprite, animation, and controller dependency closure used by the selected prefabs.
- Import only the shader files directly required by those materials as active shaders. All recovered ShaderLab files are placeholder exports marked `DummyShaderTextExporter`, so they preserve property names and material bindings but do not reproduce the original look.
- Treat the recovered materials as migration references. Rebuild production materials with Toony Colors Pro 2 after the geometry and palette are approved.
- Use opaque TCP2 materials for rolling stock, rails, tunnels, stations, and props. Keep steam, connection, impact, placement, and button effects on transparent particle materials.
- Preserve the original colour-map textures. Their channel-remapping properties are useful references when rebuilding TCP2 material presets.

### Audio

- Import the 55 clips.
- Keep the recovered category and event mapping in a generated metadata catalog rather than importing the ClockStone audio controller or its scripts.
- Cat Express later maps selected clips to simulation events through its own audio service. Likely candidates are rail placement, tunnel entry and exit, whistle, carriage movement, barrier, semaphore, and station cues.
- Music is deliberately excluded from this kit.

### Visual effects

- Preserve the native particle-system records embedded in the sanitised prefabs.
- Preserve the standalone `VFX_RailPlacement` prefab.
- Import the connected particle materials and textures for steam, carriage smoke, crash, connection, button press, rotation, and rail placement.
- Rebuild any effect whose placeholder shader renders incorrectly with a Cat Express transparent material while retaining emitter shape, lifetime, velocity, size, and burst settings as reference values.

### Structural data

Generate a Cat Express-owned metadata file that records:

- source and target Unity versions
- source asset GUID and imported path
- selected prefab purpose
- mesh-to-prefab usage
- material-to-shader and texture relationships
- audio event-to-clip mappings
- Tile codes for locomotive, obstacle, rail, pressure plate, switch, tunnel, semaphore, barrier, station, car swap, and colour switch
- sanitisation status and removed component counts for each prefab

## Target folder structure

```text
Assets/CatExpress/RailReference/
  README.md
  Meshes/
  Materials/Recovered/
  Textures/
  Sprites/
  Shaders/Recovered/
  Animations/
  Audio/SFX/
  Prefabs/Curated/Environment/
  Prefabs/Curated/Models/
  Prefabs/Curated/VFX/
  Prefabs/Sanitized/
  Prefabs/SourceGuidSanitized/
  Metadata/RailElementCatalog.json
```

Unity creates folder metadata. Imported source assets keep their paired `.meta` files. `Prefabs/SourceGuidSanitized/` keeps source prefab GUIDs after script removal. `Prefabs/Sanitized/` and Cat Express-owned metadata use new GUIDs generated by Unity.

## Implementation sequence

1. Build a GUID index based for Cat Express. Stop if any imported source GUID already belongs to another Cat Express asset.
2. Copy all recovered mesh assets and their `.meta` files into `Meshes/`.
3. Resolve the selected prefab dependency closure. Copy required materials, textures, sprite records, animation assets, audio clips, and active shaders with their `.meta` files.
4. Copy the selected source prefabs into a temporary import folder and refresh the live Unity Editor.
5. Load each source prefab with `PrefabUtility.LoadPrefabContents`, remove every `MonoBehaviour` component recursively, and save a new prefab into `Prefabs/Sanitized/`.
6. Record missing references, removed component counts, hierarchy size, mesh-renderer count, and particle-system count in the metadata catalog.
7. Remove scripts from the source-GUID prefabs in place and move them into `Prefabs/SourceGuidSanitized/` after all clean copies save successfully.
8. Reimport the reference root and inspect the Console. Missing scripts in the final folder are a failure.
9. Open representative engine, carriage, rail, switch, tunnel, station, environment, and VFX prefabs in Prefab Mode. Verify meshes, renderers, materials, colliders, particle systems, and hierarchy names.
10. Run the existing EditMode tests and enter and exit Play mode to confirm that the imported reference kit does not alter Cat Express behaviour.

The import has completed through step 10. The next implementation work starts in the production-conversion phase below; it should create Cat Express-owned prefabs rather than adding gameplay components to this reference kit.

## Production conversion after the reference import

1. Approve which reference meshes fit Cat Express's top-down portrait camera and cell proportions.
2. Duplicate approved meshes only when Cat Express needs geometry edits. Keep the recovered reference immutable.
3. Create Cat Express TCP2 material presets for engines, carriages, rails, tunnels, stations, blockers, and scenery.
4. Build new Cat Express prefabs from the approved mesh parts. Add Cat Express view components only after the M1 simulation interfaces are stable.
5. Add the final prefabs to the M3 greybox scene through the live Editor. Scene construction remains separate from this reference import.

## M3 prototype mesh setup

The playable board now uses selected recovered geometry with Cat Express URP materials. The prefabs live in `Assets/CatExpress/Prefabs/Game/` and keep their simulation and presentation code in Cat Express. The source kit stays immutable.

| Gameplay prefab | Geometry and setup |
|---|---|
| `TrainCar` | Nested instances of curated `EngineVariant1` and `CarriageVariant0` face local +Z and sit on centered footprints. Cat Express's `PaintedSteel.shader` separates the copper roofs, charcoal machinery, glazing and pale trim. The lower panels and roof badges carry the station-matched train color, and the carriage has a nested passenger prefab. |
| `PassengerMarker` | Cat body, head, ears and eyes. The same prefab represents onboard, waiting, delivered and in-flight cats. |
| `Station` | Platform deck, foundation, sign and signpost from `StationPlatform`. The request tints the deck and the passenger markers sit above it. In paired mode, the decks span 2 × 2 cells and grow around their centres to keep those markers on the platforms. |
| `TrackSegment` | The rail and sleeper geometry from `RailStraight` uses two readable copies in `Art/Models/` for the depot lead and the prototype track layout. |
| `YardRailStraight` and `YardRailCorner` | Nested curated straight and bend tiles form both perimeter rings. The paired station loop wraps a 6 × 4 grid, with short filler tiles beside the depot junction. The playable yard grid stays clear of track. Both rings are rebuilt on Retry or Continue. |
| `JunctionLeft` and `JunctionRight` | Nested curated `RailTripleLeft` and `RailTripleRight` are used at the two yard tunnel openings, the two entries onto the station loop and the depot exit. The rest of each ring uses straight and curved rails. |
| `Tunnel` and `Depot` | The tunnel arch and the four house parts place the doorway at the prefab origin, facing local +Z. The board positions each doorway on the existing route. |

The recovered SFX, VFX and other models remain available in the reference kit. Replace the prototype mesh dependencies before release unless distribution rights are documented.

## Verification checklist

- No GUID collision with an existing Cat Express asset
- Every imported asset has a `.meta` file
- No `MonoBehaviour` or missing-script component in sanitised prefabs
- Curated prefabs contain no null mesh references, null material slots, or missing/error shaders
- Empty material slots in inactive/script-driven objects of the broad sanitised containers are documented as export residue; only the curated set is considered drop-in reference geometry
- All mesh and material references in curated prefabs resolve
- Particle systems retain their renderer materials
- Audio files have valid WAV or Ogg signatures
- Console has no new errors or warnings after reimport
- Existing EditMode tests pass
- Play mode enters and exits cleanly
- `git status` contains only the planned reference kit, this plan, and the required `PROJECT.md` update in addition to the pre-existing M0.1 work


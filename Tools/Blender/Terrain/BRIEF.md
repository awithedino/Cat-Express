# Terrain kit brief for Rivet (Blender 5.3, headless)

Goal: hand-modelled terrain pieces replace the code-generated terrain mesh of the Cat Express board. Ari (the owner) asked for this because the generated terrain is jagged, the mounds read as tall walls from the game camera, and the grass/rock edge is a stair-step mess. This is a **prototype**: the look must pass Ari's review before it is final. Ari will later replace the art with custom work, so keep it simple, clean and parametric.

## You may and may not

- Write only in `Tools/Blender/Terrain/` (scripts, `.blend` files, renders) and `Assets/CatExpress/Art/Models/Terrain/` (the exported `.fbx`). Create folders as needed.
- Do not touch: the Unity Editor or any scene/prefab, `ArtSource/`, `Assets/CatExpress/RailReference/` (read-only reference), git (no add/commit/branch), `.gitattributes`.
- Run Blender headless: `"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P script.py`. Every output must be reproducible from a script. Keep one script per piece plus a small shared module.
- Report with `file:line` citations and say which claims you verified (render looked at, bounds read back) and which not.

## World and units

- 1 Blender unit = 1 Unity unit. Unity is Y-up, left-handed; export FBX with Y up, -Z forward, apply transforms, scale 1.0 (check by reading the exported bounds back). The board lies on the XZ plane; **+Z is the top of the screen** (the back of the board, where the station loop is), -Z is the front (the yard, toward the player), +X right.
- 1 stage pixel = 0.01 world units. World x = (stageX - 195.2) * 0.01, world z = (361.5 - stageY) * 0.01 (stage origin top-left, y down).
- Heights: open field -0.07. Plateau top (the station loop level) 0.43. Yard mat -0.065. Rails sit on a bed at about -0.05 (yard) and 0.43 (plateau).
- Camera: orthographic, pitch 58 degrees (looking down at the board from the front), ortho size about 4.2 on a 9:19.5 portrait screen. **Judge every look with an orthographic Blender camera at 58 degrees from the front, not a perspective view.** A feature of height h reads about 0.53 h tall on screen plus its depth times 0.85, so tall steep things look like walls from this camera.
- Style: soft, rounded, low-poly toy nature (Railbound-like). No vertical faces, no spikes, no stair-steps, no thin cards or planes. Smooth shading with bevelled/rounded silhouettes.

## Material slots (names are the contract)

Unity tints these with colours from a config; give each slot a plain material with the name below (the base colour is only a preview). Do not paint textures or vertex colours for the final look; the shape and the slot split carry the look.

| Slot | Preview colour (RGB) | Use |
|---|---|---|
| `Grass` | 0.60, 0.78, 0.38 | flat or gently sloped grass |
| `Rock` | 0.52, 0.47, 0.40 | steep rock faces |
| `Lip` | 0.72, 0.88, 0.45 | light grass lip along the top edge of rock |
| `Foot` | 0.36, 0.54, 0.27 | darker grass at the base of rock |
| `TunnelDark` | 0.09, 0.09, 0.11 | the dark back wall inside a tunnel socket (if visible) |

**The grass-to-rock border must be real geometry along a smooth wavy curve**, for example grass draped slightly over the rock edge as a rounded overhang, never a per-triangle colour split. That is exactly what looks messy now.

## Pieces to deliver

Deliver in this order and report after step 1, so the pipeline can be checked early.

### 1. `TunnelMound` (two variants: `TunnelMoundYard`, `TunnelMoundLoop`)

A rounded earth/rock dome that a stone tunnel shell sits inside, so the tunnel reads as a hole through a hill wall. Modelled for a **tunnel mouth width of 1.0** and the mouth centred on the origin at the front. Unity scales it uniformly by the real mouth width.

- Orientation: the mouth faces **-Z** (toward the camera/player); the mound extends toward **+Z**. Origin on the ground at the mouth centre; the base plane is Y = 0 (the ground it stands on).
- The tunnel shell is a separate stone prefab (a box with an arched front) that Unity places. Model the mound around a **socket**: an open cavity the shell fits into, with at least 0.06 clearance on each side and a back at least `depth` behind the mouth. The shell's back and roof must be fully inside the mound; nothing of the shell's rear may show from the front or from above at 58 degrees.
- Shell size per width 1.0 (measured from the game): yard tunnel: roof height 0.85, depth 0.73. Loop tunnel: roof height 1.17, depth 0.80. Both ratios are constant for every level (read from level 1: yard shell 0.82 wide, 0.696 high, 0.60 deep; loop shell 0.94 wide, 1.095 high, 0.75 deep), so one scaled mound fits every level. Add about 10 percent margin to the depth.
- The mound must cover the socket with at least 0.10 of rock above the roof at the back and slope away gently: front-facing silhouette width at the base about 2.4, side slopes no steeper than about 35 degrees except the rock face right beside the mouth, rounded top. No ridges, no standalone fins.
- The mouth face (front wall around the arch) is rock with a light `Lip` where it meets grass on top; `Foot` grass where it meets the ground. The ground apron around the mound (about 0.3 beyond the footprint) blends to flat grass at Y = 0 so the mound can sit on the field without a visible seam; the apron outline is soft and wavy.
- Report the world bounds of each variant and the socket dimensions.

### 2. `UpperBoard`

The fixed raised grass plateau that carries the station loop, identical on every level. Built in the board's world coordinates (so Unity places it at the origin, not per level).

Source of truth for the numbers (read them, do not guess): `Assets/CatExpress/Scripts/Game/PlateauSettings.cs` (defaults), the serialized values in `Assets/CatExpress/Prefabs/Game/Board.prefab` (`plateauSettings:` and `stageMap:` blocks, which win over the defaults), `Assets/CatExpress/Scripts/Game/TerrainShape.cs`, `PlateauTerrain.cs` and `StageMap.cs` (the view map that pins the loop).

Pinned layout (stage pixels, all levels): the loop is centred at stage (195.2, 102) with an outer width of 275; the station mat spans x 57.7 to 332.7 and about y 43 to 161; the plateau top is flat at height 0.43 around it, with a margin of about 8 px beyond the rails and side slopes of about 56 px run. The plateau front (toward the yard) must rise from the field at the ramp, at about stage y 180 (the top edge) to about y 213 (the foot), as a **gentle, rounded slope**, not a cliff card. Behind the loop the output tunnels (two, left and right, with their mouths at about stage y 24 to 59 depending on car size) sit in a back bank: model a low rounded back bank that can hold a `TunnelMoundLoop` dome at each output position; the bank's top must stay low and wide, and Unity will place the loop mounds on it.

- Also model the side banks and corner transitions as soft rounded slopes down to the field at -0.07.
- The lower pair of tunnels (yard side) will be `TunnelMoundYard` pieces placed by code on the front slope at a **pinned mouth row of about stage y 259**, with their x varying per level (about 65 to 136 and its mirror about the centre x 195.2). The front slope therefore must be a smooth ramp across its whole width that those domes can merge into. Their shells are about 60 stage px deep, so their backs reach about y 199, inside the slope.
- Leave out the field (flat, handled by code), rails, the concrete bed, trees, bushes and rocks (those are placed separately).
- Report world bounds, triangle counts per slot, and where the plateau top, ramp top edge and ramp foot sit.

## Output and checks

- `Assets/CatExpress/Art/Models/Terrain/TunnelMoundYard.fbx`, `TunnelMoundLoop.fbx`, `UpperBoard.fbx`; sources and scripts in `Tools/Blender/Terrain/`.
- Renders (PNG) in `Tools/Blender/Terrain/renders/`: each piece from the 58-degree orthographic game camera, plus a front, side and top view. Look at them yourself; fix silhouettes that read as walls, spikes or steps before reporting.
- Check: no non-manifold edges, no flipped normals, no overlapping duplicate faces, no zero-area faces, all faces assigned to one of the five slots, vertices within the stated bounds, soft shading with a normal angle limit of about 60 degrees.
- A short `Tools/Blender/Terrain/NOTES.md`: how to rerun each script and what each parameter does.

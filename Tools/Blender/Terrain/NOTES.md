# Cat Express terrain kit

Run these commands from the project root with Blender 5.3. Each script writes an editable mesh source, a triangulated FBX, and orthographic game, front, side and top PNGs in `renders/`.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Terrain/TunnelMoundYard.py
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Terrain/TunnelMoundLoop.py
& $blender -b --offline-mode -t 8 --python-exit-code 1 -P Tools/Blender/Terrain/UpperBoard.py
```

## Tunnel mounds

The entry scripts set the shell height and depth for a unit-width mouth. In `mound_mesh.py`, `HALF_WIDTH` and `APRON` control the shoulders and ground skirt. `SOCKET_HALF_WIDTH`, `SOCKET_DEPTH_FACTOR` and `SOCKET_HEADROOM` control the cavity. The brow rows control the rock shape and the grass lip. `rear_run` controls the rear taper.

| Piece | FBX X / Y / Z bounds in board world units | Socket at width 1 | Sampled rock cover above shell rear |
|---|---|---|---:|
| TunnelMoundYard | [−1.54080, 1.54080] / [0, 1.11672] / [−0.06753, 2.65300] | 1.200 at base, at least 1.120 at Y=0.850, 0.980 high at center, 0.803 deep | 0.217 |
| TunnelMoundLoop | [−1.54080, 1.54080] / [0, 1.44760] / [−0.06753, 2.73000] | 1.200 at base, at least 1.120 at Y=1.170, 1.300 high at center, 0.880 deep | 0.205 |

Each FBX has 3,323 Grass, 600 Rock, 240 Lip, 64 Foot and 191 TunnelDark triangles. Pipeline checks cover edge manifoldness and winding, positive signed volume, area, exact duplicate triangles, nonadjacent intersections, material slots and bounds after FBX reimport. Socket checks use the brief's shell dimensions and Blender mesh rays.

The loop shell plus its required rear cover forces an average lateral descent over 50° between the shell side and the outer apron at this footprint. This pass retains the requested footprint, rounds the crown and flanks, and feathers the ground skirt. The ~35° flank target would require a wider mound or a shorter shell. Shuttle confirmed the Unity import bounds, forward orientation, five slots and upward grass normals. Fit and overlap between placed mounds still need review.

The shared exporter mirrors Blender source depth and corrects winding on a temporary export copy. Unity then maps the known back vertex to positive Z. The editable Blender mesh and previews keep the original orientation. Preview colors use Standard view transform and −0.35 EV.

## Upper board

`LOOP_WIDTH` and `TOP_MARGIN` set the plateau top width. `SIDE_RUN` and `REAR_RUN` set the extent of the slopes. `RAMP_TOP` and `RAMP_FOOT` pin the front profile. `BANK_FACE_RUN`, `BANK_CROWN_RUN` and `BANK_RISE` control the low bank behind the earliest output mouth. The outer row table controls the band shape and lip undulation.

Unity-convention bounds from the FBX round trip are X [−2.015, +2.015], Y [−0.070, +0.545], Z [+1.485, +4.135]. The welded mesh has 13,724 Grass, 528 Rock, 176 Lip and 352 Foot triangles. TunnelDark has zero faces because the board has no socket.

| Surface | Stage row | Unity Y | Unity Z |
|---|---:|---:|---:|
| Plateau / station center | 102 | 0.430 | 2.595 |
| Front ramp top edge, straight center span | 180 | 0.430 | 1.815 |
| Front ramp foot, straight center span | 213 | −0.070 | 1.485 |
| Low back bank crown | varies | 0.545 max | behind the output mouths |

The pinned 33 px front run spans 0.33 world units and drops 0.50. Its average incline is about 57°. Rounded transitions at the top and foot remove vertical faces, with the narrow rock band following a wave shaped into the mesh. Increasing the run would be necessary for a shallower average. Height samples and FBX topology passed in Blender. The final combined board, rails and mounds still need an in-game fit check.

## Tunnel mound v2

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Terrain/TunnelMoundYardV2.py
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Terrain/TunnelMoundLoopV2.py
```

The scripts set the footprint and the minimum center gap in mouth widths. The gap comes from comparing the current paired portal separation with the mouth scale used by `BoardView.PlaceMound` across the production playlist. Level 1 is the tightest for both pairs. `mound_v2.py` controls the compact rear taper, rock relief, grass brow and preview palette. Each `_pair.png` shows the minimum gap at 58° using simple stone-shell proxies.

| Piece | Unity-convention X / Y / Z bounds | Minimum pair gap, mouth widths | Socket center height / depth | Sampled rear roof cover |
|---|---|---:|---|---:|
| TunnelMoundYardV2 | [−0.690, +0.690] / [0, 1.08451] / [0, 1.288] | 0.06567 | 0.980 / 0.803 | 0.176 |
| TunnelMoundLoopV2 | [−0.970, +0.970] / [0, 1.40242] / [0, 1.365] | 0.14718 | 1.300 / 0.880 | 0.168 |

Both sockets are 1.200 wide at the base and clear at least 1.120 at shell roof height. Both FBXs have 1,511 Grass, 600 Rock, 240 Lip, 56 Foot and 191 TunnelDark triangles. Blender FBX reimport passed the mesh and depth-direction checks. The calmer palette is baked into the preview materials, and the current Unity kit code uses the plateau palette by slot name. Unity fit with the actual shell, rails, and plateau needs an in-game check.

## Mountain

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --offline-mode -t 8 --python-exit-code 1 -P Tools/Blender/Terrain/Mountain.py
```

`ART` is the mountain's profile from the field apron to the rear foot. Each row sets depth, elevation, core width, side run, rock relief and the incoming material band. The flat shelf is X [−1.78, +2.76], Z [+1.767, +3.440] at world Y +0.800. This height keeps the existing 0.07 world-unit offset between the terrain and the code-placed shells and provides sampled rear roof cover. The equivalent field-relative rise for `PlateauSettings.height` is 0.870. The field is at −0.070. The main front rise is about 50° on average along the central span, with separate rounded toe and crest transitions.

The exported mesh is terrain only, with a continuous rock face and no cavities. Unity-convention bounds read back as X [−2.60820, +3.44506], Y [−0.08500, +3.20123], Z [+0.84500, +8.51000]. The underside sits 0.015 below the field. Triangle counts are Grass 8,740, Rock 1,984, Lip 816 and Foot 600.

The fit probe recomputes paired positions and shell sizes from the current 20-level playlist and ray-samples the terrace, house width, mouth planes and rear shell envelopes. Minimum sampled rear roof cover is 0.110 for the yard and 0.126 for the loop with the shell lift included. The current layout code places the upper mouths at stage X about 97/293 and Y 23.43 with widths about 0.369–0.941. These values differ from the reference brief. The annotated `Mountain_top_fit.png` shows the brief ranges and current level 1 centers separately. The brief's earliest Z and shortest depth, if combined independently, put the upper shell rear inside the required flat terrace margin, so actual shell combinations are used for clearance.

The 58° preview uses the game framing and crops the peak. The other orthographic views show the full silhouette. The assembled scene with code-placed objects still needs review.

Unity import verification confirmed the bounds above and the 384 flat shelf triangles at Y +0.800, spanning X [−1.780, +2.760] and Z [+1.767, +3.440]. For Mountain the exporter bakes a 180° rotation about Blender Z into the mesh copy to compensate for the observed X and depth signs on Unity import. Blender FBX settings are Y Up, −Z Forward, global scale 1.0, Apply Unit Scale and Bake Space Transform enabled, edge smoothing and triangulation. The imported FBX retains its assigned GUID.

### Tablet width pass

The new shoulders retain the four original flank samples nearest each central cross-section. Beyond that join they continue the rock strata and fall to the field outside the tablet viewing area. The widest-screen outline is in `renders/Mountain_top_fit.png`. The 58° 3:4 preview is `renders/Mountain_tablet.png`.

Blender FBX reimport with the verified Unity axis convention reads X [−5.55750, +5.55750], Y [−0.08500, +3.20123], Z [+0.84500, +8.51000]. The updated mesh has 17,068 triangles across Grass 12,268, Rock 2,880, Lip 1,152 and Foot 768. The GUID and Read/Write setting were preserved. The prior and widened exports have an identical coordinate/material fingerprint for 3,832 protected triangles across the central rock, tunnel foot and flat terrace. The 20 playlist fit samples still give minimum rear shell cover of 0.110 yard and 0.126 loop. Tablet-edge rays cover Z 0.85–8.50 at X ±4.2 and find the lower rock band across the full width.

### 330-pixel station loop pass

The terrace is flat at Y 0.800. Its original front corners are (−1.780, 0.800, 1.767) and (+2.760, 0.800, 1.767). The front corners flare to X [−2.10, +3.50] by Z 1.875, and those sides continue to the new back edge at Z 3.850. The new profile reshapes the rear rock band for roof cover and shifts the mountain behind that band back 0.410 world units.

Unity's imported mesh reports X [−5.55750, +5.55750], Y [−0.08500, +3.20123], Z [+0.84500, +8.92000], and all six terrace corner positions were found within 0.0001 world units. Triangles by Unity slot order are Grass 13,432, Foot 768, Rock 2,880 and Lip 1,152, for 18,232 total. The model GUID and Read/Write remained the same. The 4,460 exported triangles through Z 1.767 match the previous FBX by positions and material. All 20 current playlist placements pass, with at least 0.110 rear cover for the lower tunnels and 0.135 for the upper tunnels. Tablet-edge coverage passes through the shifted rear. The annotated `renders/Mountain_top_fit.png` shows the new loop, terrace, house and all four mouth ranges. The gold dots show current level 1 centres derived from the game code. The assembled board was not checked in Play mode.

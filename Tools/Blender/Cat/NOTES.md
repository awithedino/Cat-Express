# Cat Express prototype cat

From the project root, run the two headless Blender 5.3 commands below. They write the editable Blender sources, FBXs, and orthographic previews.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe'
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Cat/CatCurled.py
& $blender -b --offline-mode -t 6 --python-exit-code 1 -P Tools/Blender/Cat/CatJump.py
```

`sleeping()` and `leaping()` in `cat_model.py` set body proportions, paw endpoints, ear lean and tail control points. Capsule width controls the paw silhouette. The tip ellipsoids locate the cream fur patches. `face_parts()` controls eye spacing, eyelid arc, muzzle width and forehead markings. The hull budget leaves room for the raised face details and the material boundaries. The last normalization sets the one-unit width, pose depth, height and ground origin.

| Pose | Unity-convention X / Y / Z bounds | CoatBody | CoatLight | CoatDark | Eye | Nose | Total |
|---|---|---:|---:|---:|---:|---:|---:|
| CatCurled | [−0.5, +0.5] / [0, +0.55] / [−0.5, +0.5] | 803 | 313 | 172 | 168 | 24 | 1,480 |
| CatJump | [−0.5, +0.5] / [0, +0.90] / [−0.75, +0.75] | 686 | 438 | 172 | 176 | 24 | 1,496 |

The FBX uses Y Up, −Z Forward, global scale 1, Apply Unit Scale, Bake Space Transform, edge smoothing and triangulation. The export copy bakes the two horizontal sign corrections established on the terrain import. Blender round trips checked the bounds and independent asymmetric markers. The nose’s Unity Z is +0.4063 curled and +0.5308 in the leap. The asymmetric rear marker lies at positive Unity X in both poses.

The anatomy is welded. The facial relief and insets are individually closed shells in the same mesh. Checks on source and imported FBX cover manifold edges, consistent winding and positive volume per shell, duplicate and zero-area triangles, and the five material slots. The smoothing limit is approximately 60°. No textures or vertex colors are used.

`_game.png` is the literal 58° board camera looking from −Z at the pose's authored yaw. The required +Z face points away at this yaw. `_game_face.png` is the same pitch with the cat facing the camera, to judge the expression and sleeping eyelids. The `_game40.png` and `_game_face40.png` shots have a 40-pixel silhouette width. The `_nearest.png` versions enlarge each source pixel 7× for inspection. Front, side and top angles are included. Unity import, runtime placement, tint and the black outline shader were outside this Blender-only pass.

# Mountain brief for Rivet (replaces the earlier "mound v2" task)

Ari looked at the kit in the live game and prefers the OLD code-generated terrain. The game keeps that terrain; your v1 FBXs stay untouched. Ari now wants ONE hand-modelled mountain instead of separate mounds, drawn in `reference/ari-sketch-mountain.png`. Same write limits as `BRIEF.md`.

## The idea (Ari's sketch)

A single mountain, wide at the foot and narrowing upward, seen in the game camera (58 degree orthographic, portrait):

- **Two lower tunnels at the feet** of the mountain. Trains from the yards enter here. The yard and its rails are below them, on the open field.
- **A flat terrace in the middle**, like a village or station on a mountain shelf: the station loop with its stations and the house sit on it.
- **Two upper tunnels above the terrace**, set into the mountain face behind the loop.
- The mountain continues above and behind the terrace (the sketch's peak). The top of the screen will crop most of it, so the part that matters is the foot, the face under the terrace and the face behind it.

Ari wants it to look like a mountain, not like a stack of green domes: craggy rock, a light grass lip, grass on the terrace.

## Reference material (`Tools/Blender/Terrain/reference/`)

- `ari-sketch-mountain.png`: the sketch above.
- `old-terrain-l1.png` (game camera) and `old-generated-plateau-l1.obj` (the real mesh of the old terrain, level 1, board world space, Y up, +Z = back of the board; the OBJ groups `slot0..slot4` are Grass, Rock, Lip, Foot, TunnelDark). Use its rock language and silhouette as the style reference. Source for numbers (read only): `Assets/CatExpress/Scripts/Game/TerrainShape.cs`, `PlateauTerrain.cs`, `PlateauSettings.cs`.
- `kit-mounds-l1.png`, `kit-mounds-l20.png`: your v1 kit, for what to move away from (smooth bright domes, thin rock band, mounds that merge).

## Fixed numbers (world units, 1 stage px = 0.01; world z = (361.5 - stageY) * 0.01, x = (stageX - 195.2) * 0.01)

- Field: Y -0.07. Yard mat Y -0.065.
- Station loop, pinned on every level: mat x -1.375..+1.375, stage y 43..161, so z 2.005..3.185. The flat terrace must hold the whole loop plus its rails with a margin of at least 0.15 on every side (outer rail edge is about 0.08 beyond the mat).
- Lower tunnels (yard side): mouth row pinned at stage y about 259..262, so z about 1.00. Mouth centres x vary per level: left tunnel at stage x 64.8..136 (world -1.30..-0.59) and its mirror about x 0. Mouth width 0.55..0.63 and the stone shell is 1.3 times wider: 0.72..0.82. Shell roof height is 0.85 x mouth width (about 0.62..0.70 above the ground), shell depth about 0.6 behind the mouth. The shell's back must be fully inside the mountain.
- Upper tunnels (loop side): mouth rows at stage y about 24..59 (z 3.02..3.375), mouth centres at stage x about 71.5..73.1 and its mirror (world about -1.24 and +1.24). Shell width 0.39..0.75 (varies by level), roof height 1.17 x width, depth about 0.8 x width behind the mouth. The shell sits on the terrace height, and its back and roof must be inside the mountain.
- The shells are placed by code, so the mountain has no per-tunnel sockets: the face at each tunnel must be rock that the shell can poke out of, with the shell's front plane in front of the face. Mouth positions vary per level inside the ranges above, so the face must work for any position in those ranges (a continuous rock band, not a hole per arch).
- Terrace height is FREE to choose between 0.43 and 0.80. Code takes it from a setting (`PlateauSettings.height`), so rails and trains follow. Pick it so the lower tunnels' shell roofs plus 0.10 clearance fit inside the front of the mountain without a tall wall. Report the height you picked and why.
- Camera note: a feature of height h reads about 0.53 h tall on screen plus its depth x 0.85. Keep the rock band behind the loop and in front of the lower tunnels low and broken up, so it reads as mountain, not as a wall. The slope between the lower tunnels and the terrace should be gentle (the old front ramp was 57 degrees and looked bad).
- Width: the screen shows x about -1.95..+1.95 at the loop. The mountain should be wider than the screen at the foot so its sides are cropped.

## Style

Soft low-poly toy nature, but angular and varied rock like the old terrain (not uniformly round). A wavy grass lip along the top edge of every rock band and darker `Foot` grass where rock meets the field, built as real geometry, no per-triangle colour split. No vertical cards, no stair-steps, no spikes. Slots: `Grass`, `Rock`, `Lip`, `Foot`, `TunnelDark` (as in `BRIEF.md`). Leave out the field, rails, concrete bed, trees, bushes and rocks.

## Output

- `Assets/CatExpress/Art/Models/Terrain/Mountain.fbx`, sources and scripts in `Tools/Blender/Terrain/` (one script, reusing `terrain_common.py` where it helps).
- Renders from the 58 degree orthographic camera plus front, side and top, in `renders/`. Look at them yourself first. Overlay the stage-pixel positions of the two lower mouths, the two upper mouths and the loop rectangle on a top render so Ari can see they fit.
- Check list from `BRIEF.md` (manifold, normals, slots, bounds). Report the world bounds, the terrace height, triangle counts per slot, and what you did not verify, with file:line.
- Reply to Shuttle (#a257) with facade send_message.

---

# Round 2: widen the mountain for wide screens

Mountain.fbx is wired into the game and looks right on a phone. Ari then looked at a wider Game view (3:4, like a tablet) and the scene looks empty: `reference/mountain-wide-view-l1.png`. The mountain is a narrowing shape, so on a wide screen both sides of the upper board show flat empty field.

## What to change

- Widen the mountain on BOTH sides so it fills a wide screen from the foot to the top of the view. Today the mesh spans X -2.608..+3.445; the camera shows about X +-3.45 at the loop on a 3:4 screen, and the ortho size can grow, so design for a visible half-width of at least +-4.2 at every depth the screen can show, from the foot (z about 0.85) to the back edge (z about 8.5). Keep both sides symmetric around the same centre line unless you have a reason: the house/depot side (+X) is already wider on the terrace.
- Keep the centre as it is: the terrace (Y 0.800, X -1.78..+2.76, Z +1.767..+3.440), the rock bands and the foot where the tunnels stand, and every position and clearance from the first brief. Nothing under the loop, the stations, the house or the four tunnels may move.
- The flanks should read as more mountain, not as flat wings: shoulders and slopes continuing the same rock bands and grass lips, lower than the centre, soft rounded base ending outside the widest screen, no vertical cards, no stair-steps. The foot line along the front (the front rock band) should continue across the full width, so no empty strip appears beside the yard-side tunnels.
- Keep the triangle count reasonable (the current mesh is about 12k triangles; stay under about 25k).

## Same checks and output

Re-export `Mountain.fbx` over the same path (keep the GUID and the .meta; Unity import setting Read/Write must stay on, I set it). Same checks as before. In your report give the new Unity-side bounds (X must be symmetric-ish and at least +-4.2), confirm the terrace, rock band and tunnel fits are unchanged, and attach a top render with the widest screen outline (half-width 4.2) drawn on it. Reply to Shuttle (#a257).

---

# Round 3: a bigger terrace for a bigger loop

Ari could not read the cats on the platforms, so the station loop is now 1.2 times bigger. `reference/loop330-before-terrace-l1.png` is the game on a phone with the new loop and your current Round 2 mountain: the loop's back rails and the upper tunnels now sit on or past the back edge of the terrace.

## What changed in the game (Unity side, done)

Loop width 275 -> 330 stage px, and the loop centre moved from stage y 102 to 90, so the **front edge of the loop stays where it was** and all the growth goes to the sides and the back. Nothing about the yard, the lower tunnels or the front moves.

New numbers, world units (x = (stageX - 195.2) * 0.01, z = (361.5 - stageY) * 0.01):

- Loop mat: x -1.65..+1.65, z 2.007..3.423. Outer rail edge is about 0.10 beyond: x +-1.75, z 1.907..3.523.
- Stations stand at z 2.72, x -0.94, 0, +0.94. Platform decks are about 0.94 scale.
- Upper tunnel mouths: z about 3.23..3.65 (they scale with the loop), mouth centres at x about +-1.49, shell width 0.47..0.90, roof height 1.17 x width (up to about 1.05), depth 0.8 x width (up to about 0.72) behind the mouth. Their shells sit on the terrace height.
- Depot junction at x 1.65, the house at x about 2.99, z 2.70 (the house is about 0.5 wide).
- Lower tunnels: unchanged (z about 1.00, same x ranges as in the first brief).

## What to change

Only the terrace and the rock behind it. Everything else stays exactly as it is.

- Terrace height Y 0.800 stays. Terrace front edge z 1.767 stays, and the front rock band, the foot and the lower-tunnel area stay untouched.
- **Back edge: z 3.44 -> at least 3.85.** The upper tunnel mouths reach z 3.65, and the old terrace ended about 0.07 behind the mouth line. Move the rock band, the grass lip and the face behind the terrace back with it (the face must be rock the shells can poke out of, up to Y about 1.95 within 0.75 behind the mouth line).
- **Left edge: x -1.78 -> about -2.10.** Right edge: x +2.76 -> at least +3.50 (the house is at 2.99 and about 0.5 wide, plus margin 0.2).
- Keep the soft rounded corners and the same style: rock bands, wavy grass lip, no vertical cards, no stair steps.
- Keep the wide-screen coverage from Round 2 (X +-5.56) and everything behind the back rock band as it is, shifted back as needed. Triangle count stays under about 25k.
- Slot order and names stay Grass, Foot, Rock, Lip, and the import settings stay (Read/Write on, same GUID and .meta).

## Checks and output

Same checks as before. Re-export `Mountain.fbx` over the same path. Report: new Unity-side bounds, the terrace corners at Y 0.800, triangle counts per slot, and a top render with the new loop rectangle, the four tunnel mouth ranges, the house and the terrace outline drawn on it. Reply to Shuttle (#a257).

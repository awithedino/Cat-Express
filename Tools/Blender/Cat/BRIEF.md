# Cat model brief for Rivet (Blender 5.3, headless)

Goal: a new, better-looking cat for Cat Express. Ari looked at the current cat in the game (`reference/current-cat-closeup.png`, `reference/current-board-small.png`) and does not like it: it is a blobby ball with a black outline and a tiny face, and it reads badly from the game camera. This is a **prototype**: Ari will later replace art with custom work, so keep it simple, clean and parametric. The current cat is a Railbound kit mesh (`Assets/CatExpress/RailReference/Meshes/SM_CatHead.asset` and friends, read-only reference): do not copy it, make an original model.

## You may and may not

Same limits as `Tools/Blender/Terrain/BRIEF.md`: write only in `Tools/Blender/Cat/` (scripts, `.blend`, renders) and `Assets/CatExpress/Art/Models/Cat/` (exported `.fbx`). Do not touch the Unity Editor, scenes, prefabs, `RailReference/`, git, `.gitattributes`. Every output reproducible from a script (one script per pose plus a small shared module). Report with `file:line` and say what you verified (renders looked at, bounds read back) and what not.

## Design change this serves (Ari's decision)

- Cats no longer sit on the carriage roofs. A cat is **hidden inside its carriage** while riding; when its train passes its station the cat **pops out of the carriage roof and jumps to the platform**, lands curled, and stays on the platform.
- So the model is seen in only two situations: **in the air** (jump) and **on the platform** (curled, sleeping). Both seen from the same game camera: orthographic, pitch 58 degrees looking down from the front, ortho size about 4.2 on a 9:19.5 portrait screen. A cat is about 0.15 to 0.30 world units across on screen (about 25 to 50 px on a phone): **it must read at that size**.

## Units, orientation, slots

- 1 Blender unit = 1 Unity unit. Export FBX with Y up, -Z forward, apply transforms, scale 1.0, edge smoothing, triangulated. The model faces **+Z** in Unity, origin on the ground (Y = 0) at the centre of the cat's footprint, upright (+Y up). Check the axes by reading the exported bounds back (earlier files had mirror bugs: verify X and Z signs; the cat's face and tail must not be mirrored).
- Size: modelled at a **footprint of 1.0 across** (the widest part of the body or head about 1.0). Unity scales it. Curled pose about 1.0 x 1.0 x 0.55 high; jump pose about 1.0 wide, 1.5 long, 0.9 high.
- Material slots (names are the contract; Unity tints them from the coat colour, so the base colour is only a preview): `CoatBody` (the main fur, tinted per coat), `CoatLight` (muzzle, chest, paws, tail tip: Unity makes it a lighter shade of the coat), `CoatDark` (inner ears, stripe marks as raised or inset geometry, tail tip variants: a darker shade), `Eye` (near-black), `Nose` (pink). No textures, no vertex colours.
- Smooth normals (normal angle limit about 60 degrees); Unity builds the black outline itself from the same mesh by extruding it along the normals, so **no sharp creases, no open edges, no zero-area faces, closed manifold mesh**.

## Look

- Soft, rounded, low-poly toy cat (Railbound-like, but original): a big round head (about 55 percent of the body height), two clear triangular ears with inner ear, big readable eyes set wide and low, small nose, tiny mouth line as geometry, short stubby limbs, a curved tail. A clear silhouette matters more than detail.
- **Curled pose** (`CatCurled`): a sleeping loaf or curl, the head resting on the paws, eyes closed (curved line geometry) or half closed, tail wrapped around the front. Seen from above the face must still be readable.
- **Jump pose** (`CatJump`): mid-leap, body stretched along Z toward the platform, front paws forward, hind legs back, ears back a little, eyes open and bright, tail trailing. Must still read from above at 58 degrees.
- Keep the poses the same height of detail and style, so the swap from jump to curl looks like one cat.
- Budget: about 1,500 triangles per pose.

## Output

- `Assets/CatExpress/Art/Models/Cat/CatCurled.fbx`, `CatJump.fbx`; sources and scripts in `Tools/Blender/Cat/`; a short `NOTES.md` (how to rerun each script, what each parameter does).
- Renders (PNG) in `Tools/Blender/Cat/renders/`: each pose from the 58 degree orthographic game camera at large size AND at the real on-screen size (about 40 px across, upscaled for viewing with nearest neighbour), plus front, side and top. Look at them yourself and fix anything that reads as a blob.
- Checks: manifold, no flipped normals, no zero-area or duplicate faces, every face in one of the five slots, bounds as stated.
- Report the bounds, triangle counts per slot and per pose, and reply to Shuttle (#a257) with facade send_message (or I will read your answer on the screen if it fails).

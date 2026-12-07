"""Builds the Cat Express open-top carriage (hollow body, hinged lid, wheels, window frames, outline hulls).

Usage: blender --background --python build_carriage.py -- [--out FILE.fbx] [--preview DIR]
Sizes are in train-car root units and match the carriage it replaces. Blender X is width, Y is length, Z is up;
after export they are Unity X, Z and Y. The lid object's origin is its hinge line, on the Unity -X long edge.
"""

import sys
from math import cos, pi, radians, sin
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
BLEND_PATH = HERE / "Carriage.blend"
FBX_PATH = ROOT / "Assets" / "CatExpress" / "Art" / "Models" / "Carriage" / "Carriage.fbx"

HALF_W, HALF_L, CORNER = 0.262, 0.435, 0.065
BODY_BOTTOM, BODY_TOP = 0.125, 0.585
WALL = 0.038
FLOOR_Z = 0.345
LID_HALF_L = 0.425
LID_TOP = 0.698
HINGE = Vector((-HALF_W, 0.0, BODY_TOP))
CORNER_SEGMENTS = 6

WHEEL_RADIUS, WHEEL_WIDTH = 0.064, 0.07
WHEEL_X, WHEEL_Y = 0.199, 0.209

FRAME_X = (0.252, 0.272)
FRAME_BAR = 0.017
# (centre along the car, length, bottom, top) of the door and the two windows on each side
OPENINGS = ((-0.235, 0.120, 0.165, 0.505), (0.030, 0.270, 0.320, 0.505), (0.270, 0.110, 0.320, 0.505))


def rounded_rect(half_a, half_b, radius, centre_a=0.0, centre_b=0.0):
    radius = max(0.006, min(radius, half_a - 0.001, half_b - 0.001))
    points = []
    for sa, sb, start in ((1, 1, 0.0), (-1, 1, 0.5 * pi), (-1, -1, pi), (1, -1, 1.5 * pi)):
        ca, cb = sa * (half_a - radius) + centre_a, sb * (half_b - radius) + centre_b
        for i in range(CORNER_SEGMENTS + 1):
            angle = start + 0.5 * pi * i / CORNER_SEGMENTS
            points.append((ca + radius * cos(angle), cb + radius * sin(angle)))
    return points


def plan_loop(bm, inset, z, half_l=HALF_L):
    return [bm.verts.new((x, y, z)) for x, y in rounded_rect(HALF_W - inset, half_l - inset, CORNER - inset)]


def bridge(bm, lower, upper, material=0):
    count = len(lower)
    for i in range(count):
        j = (i + 1) % count
        bm.faces.new((lower[i], lower[j], upper[j], upper[i])).material_index = material


def build_body(bm):
    """One closed surface: outside up to the rim, then down the inside to the floor."""
    outer = [plan_loop(bm, inset, z) for inset, z in (
        (0.028, BODY_BOTTOM), (0.008, BODY_BOTTOM + 0.014), (0.0, BODY_BOTTOM + 0.040),
        (0.0, BODY_TOP - 0.014), (0.006, BODY_TOP))]
    inner = [plan_loop(bm, inset, z) for inset, z in (
        (WALL - 0.006, BODY_TOP), (WALL, BODY_TOP - 0.012), (WALL + 0.004, FLOOR_Z))]
    bm.faces.new(list(reversed(outer[0])))
    for lower, upper in zip(outer, outer[1:]):
        bridge(bm, lower, upper)
    bridge(bm, outer[-1], inner[0])          # rim, painted
    bridge(bm, inner[0], inner[1])
    bridge(bm, inner[1], inner[2], 1)        # inside walls
    bm.faces.new(inner[2]).material_index = 1


def build_body_hull(bm):
    loops = [plan_loop(bm, inset, z) for inset, z in (
        (0.028, BODY_BOTTOM), (0.008, BODY_BOTTOM + 0.014), (0.0, BODY_BOTTOM + 0.040),
        (0.0, BODY_TOP - 0.014), (0.006, BODY_TOP))]
    bm.faces.new(list(reversed(loops[0])))
    for lower, upper in zip(loops, loops[1:]):
        bridge(bm, lower, upper)
    bm.faces.new(loops[-1])


def build_lid(bm):
    loops = [plan_loop(bm, inset, z, LID_HALF_L) for inset, z in (
        (0.008, BODY_TOP), (0.0, BODY_TOP + 0.010), (0.0, BODY_TOP + 0.045), (0.012, BODY_TOP + 0.075),
        (0.040, BODY_TOP + 0.096), (0.095, LID_TOP - 0.004), (0.160, LID_TOP))]
    bm.faces.new(list(reversed(loops[0])))
    for lower, upper in zip(loops, loops[1:]):
        bridge(bm, lower, upper)
    bm.faces.new(loops[-1])


def add_box(bm, centre, size):
    result = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, verts=result["verts"], vec=size)
    bmesh.ops.translate(bm, verts=result["verts"], vec=centre)


def build_wheels(bm):
    for side in (-1.0, 1.0):
        for end in (-1.0, 1.0):
            turn = Matrix.Translation((side * WHEEL_X, end * WHEEL_Y, WHEEL_RADIUS)) @ Matrix.Rotation(0.5 * pi, 4, "Y")
            bmesh.ops.create_cone(bm, cap_ends=True, segments=18, radius1=WHEEL_RADIUS, radius2=WHEEL_RADIUS,
                                  depth=WHEEL_WIDTH, matrix=turn)
    add_box(bm, (0.0, 0.0, 0.108), (0.30, 0.70, 0.044))


def build_frames(bm):
    for side in (-1.0, 1.0):
        for centre, length, bottom, top in OPENINGS:
            height = top - bottom
            middle = bottom + height * 0.5
            rings = []
            for x in FRAME_X:
                for grow, radius in ((0.0, 0.028), (-FRAME_BAR, 0.014)):
                    outline = rounded_rect(length * 0.5 + grow, height * 0.5 + grow, radius, centre, middle)
                    rings.append([bm.verts.new((side * x, y, z)) for y, z in outline])
            back_out, back_in, front_out, front_in = rings
            bridge(bm, back_out, front_out)
            bridge(bm, front_out, front_in)
            bridge(bm, front_in, back_in)
            bridge(bm, back_in, back_out)


def create_part(name, colours, build, smooth_all=False):
    mesh = bpy.data.meshes.new(name)
    for index, colour in enumerate(colours):
        material = bpy.data.materials.new(f"{name}{index}")
        material.diffuse_color = (*colour, 1.0)
        mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    bm = bmesh.new()
    build(bm)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bad = sum(1 for e in bm.edges if not e.is_manifold or not e.is_contiguous)
    if bad:
        raise ValueError(f"{name}: {bad} non-manifold or inconsistently wound edges")
    for edge in bm.edges:
        edge.smooth = smooth_all or edge.calc_face_angle(0.0) < radians(48.0)
    for face in bm.faces:
        face.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    return obj


def paint_ladder(obj):
    """The grey-ladder UVs of the engine: top, upper slope, underside and side each pick one texel."""
    mesh = obj.data
    layer = mesh.uv_layers.new(name="UVMap")
    for polygon in mesh.polygons:
        up = polygon.normal.z
        u = 0.125 if up > 0.65 else 0.875 if up > 0.20 else 0.625 if up < -0.55 else 0.375
        for loop in polygon.loop_indices:
            layer.data[loop].uv = (u, 0.5)


def render_preview(folder, lid):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.render.resolution_x = scene.render.resolution_y = 640
    camera = bpy.data.cameras.new("PreviewCamera")
    camera.type = "ORTHO"
    camera.ortho_scale = 1.5
    eye = bpy.data.objects.new("PreviewCamera", camera)
    scene.collection.objects.link(eye)
    target = Vector((0.0, 0.0, 0.40))
    eye.location = target + Vector((2.2, -1.6, 2.9))
    eye.rotation_euler = (target - eye.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = eye
    for name, angle in (("closed", 0.0), ("open", 110.0)):
        lid.rotation_euler = (0.0, -radians(angle), 0.0)
        scene.render.filepath = str(Path(folder) / f"carriage_{name}.png")
        bpy.ops.render.render(write_still=True)
    lid.rotation_euler = (0.0, 0.0, 0.0)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    fbx_path = Path(args[args.index("--out") + 1]) if "--out" in args else FBX_PATH
    preview = args[args.index("--preview") + 1] if "--preview" in args else None

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0

    paint, inside = (0.95, 0.50, 0.20), (0.16, 0.12, 0.11)
    body = create_part("Body", (paint, inside), build_body)
    lid = create_part("Lid", (paint,), build_lid)
    wheels = create_part("Wheels", ((0.20, 0.20, 0.23),), build_wheels)
    frames = create_part("WindowFrames", ((0.93, 0.90, 0.84),), build_frames)
    body_hull = create_part("CarriageBody_Outline", ((0.35, 0.31, 0.33),), build_body_hull, smooth_all=True)
    lid_hull = create_part("CarriageLid_Outline", ((0.35, 0.31, 0.33),), build_lid, smooth_all=True)

    paint_ladder(body)
    paint_ladder(lid)

    # The lid and its hull turn about the hinge, so their origin sits on it.
    for obj in (lid, lid_hull):
        obj.data.transform(Matrix.Translation(-HINGE))
        obj.location = HINGE
    lid_hull.parent = lid
    lid_hull.location = (0.0, 0.0, 0.0)

    if preview:
        for obj in (body_hull, lid_hull):
            obj.hide_render = True
        render_preview(preview, lid)

    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))

    # Turn half way round the up axis, as the engine export does, so Unity reads Blender +Y as forward.
    flip = Matrix.Diagonal((-1.0, -1.0, 1.0, 1.0))
    parts = (body, lid, wheels, frames, body_hull, lid_hull)
    for obj in parts:
        obj.data.transform(flip)
        obj.data.update()
    lid.location = flip @ HINGE

    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.hide_render = False
        obj.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), use_selection=True, object_types={"MESH"}, axis_up="Y", axis_forward="-Z",
        global_scale=1.0, apply_unit_scale=True, bake_space_transform=True, mesh_smooth_type="EDGE",
        use_triangles=True, add_leaf_bones=False)
    print(f"Exported {fbx_path} parts={len(parts)} width={2 * HALF_W:.3f} length={2 * HALF_L:.3f} "
          f"top={LID_TOP:.3f} hinge=(unity x {-HALF_W:.3f}, y {BODY_TOP:.3f}) floor={FLOOR_Z:.3f}", flush=True)


if __name__ == "__main__":
    main()

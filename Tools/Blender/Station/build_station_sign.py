"""Builds the station colour sign (panel, frame, two posts) and exports it as a multi-part FBX.

Usage: blender --background --python build_station_sign.py -- [--out FILE.fbx]
The origin is on the ground between the posts. The front of the panel faces Blender +Y (Unity -Z).
"""

import sys
from math import cos, pi, radians, sin
from pathlib import Path

import bmesh
import bpy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
BLEND_PATH = HERE / "StationSign.blend"
FBX_PATH = ROOT / "Assets" / "CatExpress" / "Art" / "Models" / "Station" / "StationSign.fbx"

PANEL_SIZE = 0.28
PANEL_RADIUS = 0.055
FRAME_BORDER = 0.030
PANEL_Y = (0.000, 0.028)      # front face toward +Y
FRAME_Y = (-0.022, 0.014)
POST_HEIGHT = 0.24
POST_RADIUS = 0.021
POST_SPACING = 0.17
CORNER_SEGMENTS = 6
BEVEL = 0.006
PANEL_CENTRE_Z = POST_HEIGHT - 0.01 + PANEL_SIZE * 0.5 + FRAME_BORDER


def rounded_square(half, radius, centre_z):
    points = []
    corners = ((1, 1, 0.0), (-1, 1, 0.5 * pi), (-1, -1, pi), (1, -1, 1.5 * pi))
    for sx, sz, start in corners:
        cx, cz = sx * (half - radius), sz * (half - radius) + centre_z
        for i in range(CORNER_SEGMENTS + 1):
            angle = start + 0.5 * pi * i / CORNER_SEGMENTS
            points.append((cx + radius * cos(angle), cz + radius * sin(angle)))
    return points


def add_plate(bm, profile, y0, y1):
    front = [bm.verts.new((x, y1, z)) for x, z in profile]
    back = [bm.verts.new((x, y0, z)) for x, z in profile]
    count = len(profile)
    for i in range(count):
        j = (i + 1) % count
        bm.faces.new((back[i], back[j], front[j], front[i]))
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    rims = [e for e in bm.edges if e.calc_face_angle(0.0) > radians(60.0)]
    bmesh.ops.bevel(bm, geom=rims, offset=BEVEL, segments=2, affect="EDGES", clamp_overlap=True)


def add_post(bm, x):
    result = bmesh.ops.create_cone(bm, cap_ends=True, segments=14, radius1=POST_RADIUS,
                                   radius2=POST_RADIUS, depth=POST_HEIGHT)
    bmesh.ops.translate(bm, verts=result["verts"], vec=(x, -0.002, POST_HEIGHT * 0.5))


def create_part(name, colour, build):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*colour, 1.0)
    mesh = bpy.data.meshes.new(name)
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
        edge.smooth = edge.calc_face_angle(0.0) < radians(48.0)
    for face in bm.faces:
        face.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    return obj


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    fbx_path = Path(args[args.index("--out") + 1]) if "--out" in args else FBX_PATH

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0

    half = PANEL_SIZE * 0.5
    parts = [
        create_part("SignPanel", (1.0, 1.0, 1.0), lambda bm: add_plate(
            bm, rounded_square(half, PANEL_RADIUS, PANEL_CENTRE_Z), *PANEL_Y)),
        create_part("SignFrame", (0.23, 0.15, 0.10), lambda bm: add_plate(
            bm, rounded_square(half + FRAME_BORDER, PANEL_RADIUS + FRAME_BORDER, PANEL_CENTRE_Z), *FRAME_Y)),
        create_part("SignPosts", (0.42, 0.24, 0.13), lambda bm: [
            add_post(bm, side * POST_SPACING * 0.5) for side in (-1.0, 1.0)]),
    ]

    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))

    fbx_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), use_selection=True, object_types={"MESH"}, axis_up="Y", axis_forward="-Z",
        global_scale=1.0, apply_unit_scale=True, bake_space_transform=True, mesh_smooth_type="EDGE",
        use_triangles=True, add_leaf_bones=False)

    top = PANEL_CENTRE_Z + half + FRAME_BORDER
    print(f"Exported {fbx_path} parts={len(parts)} width={PANEL_SIZE + 2 * FRAME_BORDER:.3f} "
          f"height={top:.3f} panelCentre={PANEL_CENTRE_Z:.3f} panelFront={PANEL_Y[1]:.3f}", flush=True)


if __name__ == "__main__":
    main()

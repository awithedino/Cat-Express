"""Build and export modular EngineCompactSteam (Option A v2) as a multi-part FBX for Unity."""
import sys
from math import radians
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(HERE))

from build_engine_option_a import add_beveled_box, add_cylinder, add_prism, make_material

BLEND_PATH = HERE / "EngineCompactSteam.blend"
FBX_PATH = ROOT / "Assets" / "CatExpress" / "Art" / "Models" / "Engine" / "EngineCompactSteam.fbx"

# Canonical 2-cell engine scale from EngineOptionA (before Unity FBX axis sign)
CANONICAL_SCALE = (0.68, 0.90, 0.88)

# Shared curved roof dimensions (Blender space, before CANONICAL_SCALE)
ROOF_HALF_W = 0.46
ROOF_Y_CENTER = -0.45
ROOF_LEN = 0.78
ROOF_Z_BOT = 0.77
ROOF_Z_EAVE = 0.845
ROOF_Z_CROWN = 0.935
ROOF_ARCH_RISE = ROOF_Z_CROWN - ROOF_Z_EAVE


def roof_z_top(x):
    t = max(-1.0, min(1.0, x / ROOF_HALF_W))
    return ROOF_Z_CROWN - ROOF_ARCH_RISE * (t * t)


def create_part(name, material, build_fn):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(material)

    bm = bmesh.new()
    build_fn(bm)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(48.0)
    for face in bm.faces:
        face.smooth = True

    bm.to_mesh(mesh)
    bm.free()

    # Verify closed manifold geometry on every modular part
    bm_check = bmesh.new()
    bm_check.from_mesh(mesh)
    try:
        bad = sum(1 for e in bm_check.edges if not e.is_manifold or not e.is_contiguous)
        if bad > 0:
            raise ValueError(f"{name}: {bad} non-manifold or inconsistently wound edges")
    finally:
        bm_check.free()

    mesh.update()
    return obj


def add_curved_roof(bm):
    arc_segments = 16
    profile = []
    for i in range(arc_segments + 1):
        x = -ROOF_HALF_W + 2.0 * ROOF_HALF_W * (i / arc_segments)
        profile.append((x, roof_z_top(x)))
    profile.append((ROOF_HALF_W, ROOF_Z_BOT))
    profile.append((-ROOF_HALF_W, ROOF_Z_BOT))

    y0 = ROOF_Y_CENTER - ROOF_LEN * 0.5
    y1 = ROOF_Y_CENTER + ROOF_LEN * 0.5

    front_vs = [bm.verts.new((x, y1, z)) for (x, z) in profile]
    back_vs = [bm.verts.new((x, y0, z)) for (x, z) in profile]

    n = len(profile)
    for k in range(n):
        k2 = (k + 1) % n
        bm.faces.new((back_vs[k], back_vs[k2], front_vs[k2], front_vs[k]))

    bm.faces.new(front_vs)
    bm.faces.new(list(reversed(back_vs)))

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    sharp_edges = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0.0) > radians(35.0)]
    if sharp_edges:
        bmesh.ops.bevel(bm, geom=sharp_edges, offset=0.015, segments=2, affect="EDGES", clamp_overlap=True)
    for f in bm.faces:
        f.material_index = 0


def add_curved_roof_arrow(bm, y_tip=-0.22, y_wings=-0.56, half_span=0.30):
    segments = 16
    thick_y = 0.115
    slices = []
    for i in range(segments + 1):
        x = -half_span + 2.0 * half_span * (i / segments)
        abs_t = abs(x) / half_span
        y_front = y_tip + (y_wings - y_tip) * abs_t
        y_back = y_front - thick_y
        z_surface = roof_z_top(x)
        z_bot = z_surface - 0.016
        z_top = z_surface + 0.032
        slices.append([
            bm.verts.new((x, y_back, z_bot)),
            bm.verts.new((x, y_front, z_bot)),
            bm.verts.new((x, y_front, z_top)),
            bm.verts.new((x, y_back, z_top)),
        ])

    for i in range(segments):
        a = slices[i]
        b = slices[i + 1]
        for k in range(4):
            k2 = (k + 1) % 4
            bm.faces.new((a[k], a[k2], b[k2], b[k]))

    bm.faces.new(list(reversed(slices[0])))
    bm.faces.new(slices[-1])

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    top_or_end_edges = [
        e for e in bm.edges
        if e.is_manifold and e.calc_face_angle(0.0) > radians(35.0)
    ]
    if top_or_end_edges:
        bmesh.ops.bevel(bm, geom=top_or_end_edges, offset=0.008, segments=1, affect="EDGES", clamp_overlap=True)
    for f in bm.faces:
        f.material_index = 0


def prepare_for_unity(parts):
    scale_mat = Matrix.Diagonal((*CANONICAL_SCALE, 1.0))
    min_z = float("inf")
    for obj in parts:
        obj.data.transform(scale_mat)
        for v in obj.data.vertices:
            if v.co.z < min_z:
                min_z = v.co.z

    shift_mat = Matrix.Translation((0.0, 0.0, -min_z)) if abs(min_z) > 1e-6 else Matrix.Identity(4)
    flip_mat = Matrix.Diagonal((-1.0, -1.0, 1.0, 1.0))
    for obj in parts:
        if abs(min_z) > 1e-6:
            obj.data.transform(shift_mat)

        # Grey-ladder UVs by Blender Z normal BEFORE axis flip
        mesh = obj.data
        uv_layer = mesh.uv_layers.active or mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            nz = poly.normal.z
            if nz > 0.65:
                u = 0.125
            elif nz > 0.20:
                u = 0.875
            elif nz < -0.55:
                u = 0.625
            else:
                u = 0.375
            for loop_idx in poly.loop_indices:
                uv_layer.data[loop_idx].uv = (u, 0.5)

        obj.data.transform(flip_mat)
        obj.data.update()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat_primary = make_material("PaintPrimary", (0.949, 0.560, 0.250), roughness=0.62)
    mat_bold = make_material("PaintBold", (0.645, 0.380, 0.170), roughness=0.66)
    mat_light = make_material("PaintLight", (0.980, 0.812, 0.664), roughness=0.52)

    parts = [
        create_part("Body", mat_primary, lambda bm: (
            add_beveled_box(bm, center=(0.0, -0.44, 0.52), size=(0.86, 0.74, 0.56), bevel_width=0.048, bevel_segments=2, mat_idx=0),
            add_cylinder(bm, center=(0.0, 0.24, 0.50), radius1=0.335, radius2=0.345, depth=0.70, segments=28, axis="Y", mat_idx=0, bevel_caps=0.035),
        )),
        create_part("Roof", mat_bold, lambda bm: (
            add_curved_roof(bm),
        )),
        create_part("RoofArrow", mat_light, lambda bm: (
            add_curved_roof_arrow(bm, y_tip=-0.22, y_wings=-0.56, half_span=0.30),
        )),
        create_part("Chimney", mat_bold, lambda bm: (
            add_cylinder(bm, center=(0.0, 0.53, 0.86), radius1=0.115, radius2=0.145, depth=0.21, segments=22, axis="Z", mat_idx=0, bevel_caps=0.03),
        )),
        create_part("NoseCap", mat_bold, lambda bm: (
            add_cylinder(bm, center=(0.0, 0.62, 0.50), radius1=0.315, radius2=0.315, depth=0.22, segments=28, axis="Y", mat_idx=0, bevel_caps=0.048),
        )),
        create_part("Headlamp", mat_light, lambda bm: (
            add_cylinder(bm, center=(0.0, 0.725, 0.52), radius1=0.11, radius2=0.11, depth=0.065, segments=20, axis="Y", mat_idx=0, bevel_caps=0.018),
        )),
        create_part("Windshield", mat_bold, lambda bm: (
            add_beveled_box(bm, center=(0.0, -0.072, 0.69), size=(0.62, 0.075, 0.16), bevel_width=0.02, bevel_segments=1, mat_idx=0, rot_euler=(radians(22.0), 0.0, 0.0)),
        )),
        create_part("Chassis", mat_bold, lambda bm: (
            add_beveled_box(bm, center=(0.0, -0.02, 0.21), size=(0.76, 1.56, 0.13), bevel_width=0.032, bevel_segments=2, mat_idx=0),
            add_beveled_box(bm, center=(0.0, 0.71, 0.22), size=(0.78, 0.22, 0.15), bevel_width=0.048, bevel_segments=2, mat_idx=0),
        )),
        create_part("Wheels", mat_bold, lambda bm: [
            add_cylinder(bm, center=(side * 0.375, wy, wr), radius1=wr, radius2=wr, depth=0.085, segments=18, axis="X", mat_idx=0, bevel_caps=0.018)
            for side in (-1.0, 1.0)
            for wy, wr in ((-0.53, 0.16), (0.04, 0.16), (0.48, 0.135))
        ]),
    ]

    HERE.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))

    prepare_for_unity(parts)

    FBX_PATH.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]

    bpy.ops.export_scene.fbx(
        filepath=str(FBX_PATH),
        use_selection=True,
        object_types={"MESH"},
        axis_up="Y",
        axis_forward="-Z",
        global_scale=1.0,
        apply_unit_scale=True,
        bake_space_transform=True,
        mesh_smooth_type="EDGE",
        use_triangles=True,
        add_leaf_bones=False,
    )

    # Print combined baked bounds in Blender export orientation for outline hull verification
    all_pts = [v.co for o in parts for v in o.data.vertices]
    bx = (round(min(p.x for p in all_pts), 4), round(max(p.x for p in all_pts), 4))
    by = (round(min(p.y for p in all_pts), 4), round(max(p.y for p in all_pts), 4))
    bz = (round(min(p.z for p in all_pts), 4), round(max(p.z for p in all_pts), 4))
    print(f"Exported modular FBX: {FBX_PATH} parts={len(parts)} blenderFlippedBounds=X{bx} Y{by} Z{bz}", flush=True)


if __name__ == "__main__":
    main()

"""Build and render Option A (Stylized Directional Steam Engine) in headless Blender 5.3."""
import sys
from array import array
from math import cos, radians, sin
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SCRATCH = ROOT / "LocalScratch" / "EngineOptionA"
BLEND_PATH = HERE / "EngineOptionA.blend"

# sRGB gameplay palette colors (converted to Linear for Cycles Principled BSDF)
COATS_SRGB = {
    "Ginger": (0.949, 0.560, 0.250),   # Vivid ginger orange
    "Sky": (0.330, 0.675, 0.910),      # Saturated sky blue
    "Black": (0.220, 0.220, 0.290),    # Cool charcoal
    "White": (0.800, 0.824, 0.859),    # Silver-ivory white
}

BASE_COLORS_SRGB = {
    "PaintPrimary": COATS_SRGB["Ginger"],
    "PaintTrim": (0.996, 0.961, 0.894),   # Warm cream (#FEF5E4)
    "ArrowGold": (1.000, 0.800, 0.240),   # Luminous metallic gold (#FFCC3D)
    "Brass": (0.920, 0.720, 0.260),       # Warm brass (#EBB842)
    "DarkIron": (0.175, 0.172, 0.205),    # Charcoal iron (#2D2C34)
    "Glass": (0.550, 0.880, 1.000),       # Bright sky-cyan (#8CE0FF)
    "HeadlampGlow": (1.000, 0.965, 0.720),
}


def srgb_to_linear(rgb):
    def ch(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (ch(rgb[0]), ch(rgb[1]), ch(rgb[2]))


def make_material(name, srgb, roughness=0.58, metallic=0.0, emission=0.0):
    lin = srgb_to_linear(srgb)
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*lin, 1.0)
    if not mat.node_tree:
        mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    if shader:
        shader.inputs["Base Color"].default_value = (*lin, 1.0)
        shader.inputs["Roughness"].default_value = roughness
        shader.inputs["Metallic"].default_value = metallic
        if "Emission Color" in shader.inputs:
            shader.inputs["Emission Color"].default_value = (*lin, 1.0)
            shader.inputs["Emission Strength"].default_value = emission
        elif "Emission" in shader.inputs:
            shader.inputs["Emission"].default_value = (*lin, 1.0)
            shader.inputs["Emission Strength"].default_value = emission
    return mat


def assign_and_bevel(bm, faces, edges, mat_idx, bevel_width=0.0, bevel_segments=1):
    # Assign material BEFORE beveling so newly created & shrunk faces both inherit mat_idx.
    for f in faces:
        if f.is_valid:
            f.material_index = mat_idx
            f.smooth = True
    if bevel_width > 0.0 and edges:
        b_res = bmesh.ops.bevel(
            bm,
            geom=edges,
            offset=bevel_width,
            segments=bevel_segments,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
        for f in b_res.get("faces", []):
            if f.is_valid:
                f.material_index = mat_idx
                f.smooth = True


def add_beveled_box(bm, center, size, bevel_width=0.025, bevel_segments=2, mat_idx=0, rot_euler=(0.0, 0.0, 0.0)):
    sx, sy, sz = size
    mat = Matrix.Translation(center) @ Euler(rot_euler, "XYZ").to_matrix().to_4x4() @ Matrix.Diagonal((sx, sy, sz, 1.0))
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=mat)
    verts = res["verts"]
    faces = list({f for v in verts for f in v.link_faces})
    edges = list({e for v in verts for e in v.link_edges})
    assign_and_bevel(bm, faces, edges, mat_idx, bevel_width, bevel_segments)


def add_prism(bm, verts_coords, mat_idx=0, bevel_width=0.015, bevel_segments=1):
    verts = [bm.verts.new(co) for co in verts_coords]
    # 8 corners: bottom 0..3 CCW from +Z, top 4..7 CCW from +Z
    quad_indices = [
        (0, 3, 2, 1),
        (4, 5, 6, 7),
        (0, 1, 5, 4),
        (1, 2, 6, 5),
        (2, 3, 7, 6),
        (3, 0, 4, 7),
    ]
    faces = [bm.faces.new([verts[i] for i in q]) for q in quad_indices]
    edges = list({e for f in faces for e in f.edges})
    assign_and_bevel(bm, faces, edges, mat_idx, bevel_width, bevel_segments)


def add_cylinder(bm, center, radius1, radius2, depth, segments=20, axis="Z", mat_idx=0, cap_ends=True, bevel_caps=0.0):
    if axis == "Y":
        rot = Euler((radians(-90.0), 0.0, 0.0), "XYZ").to_matrix().to_4x4()
    elif axis == "X":
        rot = Euler((0.0, radians(90.0), 0.0), "XYZ").to_matrix().to_4x4()
    else:
        rot = Matrix.Identity(4)
    mat = Matrix.Translation(center) @ rot
    res = bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segments,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
        matrix=mat,
    )
    verts = res["verts"]
    faces = list({f for v in verts for f in v.link_faces})
    cap_edges = []
    if bevel_caps > 0.0 and cap_ends:
        cap_edges = [
            e for e in {e for f in faces for e in f.edges}
            if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > radians(35.0)
        ]
    assign_and_bevel(bm, faces, cap_edges, mat_idx, bevel_caps, 1)


def add_cowcatcher(bm, slot_ids):
    """Add a pronounced V-shaped cowcatcher prow (Y = +0.54 .. +1.05) with a metallic gold V-bumper."""
    iron = slot_ids["DarkIron"]
    arrow = slot_ids["ArrowGold"]
    brass = slot_ids["Brass"]

    # Main dark-iron V-wedge plow
    add_prism(
        bm,
        [
            (-0.42, 0.54, 0.045),
            (0.42, 0.54, 0.045),
            (0.055, 1.03, 0.045),
            (-0.055, 1.03, 0.045),
            (-0.37, 0.54, 0.30),
            (0.37, 0.54, 0.30),
            (0.045, 0.995, 0.145),
            (-0.045, 0.995, 0.145),
        ],
        mat_idx=iron,
        bevel_width=0.014,
        bevel_segments=1,
    )

    # Crisp cream V-bumper blade hugging the front V-edge (left and right arms meeting cleanly at tip)
    for side in (-1.0, 1.0):
        x_out = side * 0.435
        x_in = side * 0.375
        x_tip_out = side * 0.055
        x_tip_in = 0.0
        coords = [
            (x_in, 0.53, 0.12),
            (x_out, 0.55, 0.12),
            (x_tip_out, 1.055, 0.06),
            (x_tip_in, 1.01, 0.06),
            (x_in, 0.53, 0.21),
            (x_out, 0.55, 0.21),
            (x_tip_out, 1.055, 0.14),
            (x_tip_in, 1.01, 0.14),
        ]
        if side < 0:
            coords = [coords[1], coords[0], coords[3], coords[2], coords[5], coords[4], coords[7], coords[6]]
        add_prism(bm, coords, mat_idx=arrow, bevel_width=0.010, bevel_segments=1)

    # Brass nose spine down the center of the cowcatcher pointing forward (+Y)
    add_beveled_box(
        bm,
        center=(0.0, 0.79, 0.225),
        size=(0.085, 0.44, 0.055),
        bevel_width=0.014,
        bevel_segments=1,
        mat_idx=brass,
        rot_euler=(radians(-20.0), 0.0, 0.0),
    )


def add_boiler_chevron(bm, slot_ids):
    """Add a bold diegetic metallic gold V-chevron hugging the top surface of the boiler, pointing toward +Y."""
    arrow = slot_ids["ArrowGold"]
    y_front = 0.34
    y_back = -0.02
    half_span = 0.255
    thick_y = 0.11
    steps = 10

    for side in (-1.0, 1.0):
        rings = []
        for i in range(steps + 1):
            t = i / steps
            x_center = side * (t * half_span)
            r_outer = 0.312 - 0.014 * ((1.0 - t) * 0.5)
            z_surface = 0.56 + (max(0.02, r_outer * r_outer - x_center * x_center)) ** 0.5
            # Miter the front/back edges cleanly along Y at X=0 (slope dy/dx = -(y_front - y_back)/half_span)
            y_center = y_front - t * (y_front - y_back)
            miter_shift = 0.0 if i > 0 else 0.0
            slope_angle = -side * (x_center / max(0.15, r_outer)) * 0.80
            rot = Matrix.Rotation(slope_angle, 3, "Y")
            back_ext = -0.045 if i == 0 else -thick_y * 0.5
            front_ext = 0.015 if i == 0 else thick_y * 0.5
            local_ring = [
                Vector((0.0, back_ext, -0.025)),
                Vector((0.0, front_ext, -0.025)),
                Vector((0.0, front_ext * 0.88, 0.024)),
                Vector((0.0, back_ext * 0.88, 0.024)),
            ]
            ring_verts = [bm.verts.new(Vector((x_center, y_center + miter_shift, z_surface)) + rot @ p) for p in local_ring]
            rings.append(ring_verts)

        for i in range(steps):
            a = rings[i]
            b = rings[i + 1]
            for j in range(4):
                jn = (j + 1) % 4
                quad = [a[j], a[jn], b[jn], b[j]] if side > 0 else [b[j], b[jn], a[jn], a[j]]
                f = bm.faces.new(quad)
                f.material_index = arrow
                f.smooth = True

        f0 = bm.faces.new(list(reversed(rings[0])) if side > 0 else rings[0])
        f0.material_index = arrow
        f0.smooth = True
        f1 = bm.faces.new(rings[-1] if side > 0 else list(reversed(rings[-1])))
        f1.material_index = arrow
        f1.smooth = True


def build_engine_mesh(name="EngineOptionA"):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    slot_names = list(BASE_COLORS_SRGB.keys())
    slot_ids = {k: idx for idx, k in enumerate(slot_names)}
    for mat_name, srgb in BASE_COLORS_SRGB.items():
        rough = 0.22 if mat_name in ("Glass", "HeadlampGlow") else (0.28 if mat_name == "ArrowGold" else (0.34 if mat_name == "Brass" else 0.65))
        metal = 0.88 if mat_name == "ArrowGold" else (0.82 if mat_name == "Brass" else 0.0)
        emit = 0.70 if mat_name == "HeadlampGlow" else 0.0
        mesh.materials.append(make_material(mat_name, srgb, roughness=rough, metallic=metal, emission=emit))

    bm = bmesh.new()

    paint = slot_ids["PaintPrimary"]
    trim = slot_ids["PaintTrim"]
    brass = slot_ids["Brass"]
    iron = slot_ids["DarkIron"]
    glass = slot_ids["Glass"]
    glow = slot_ids["HeadlampGlow"]

    # 1. Underframe / chassis + running board (Y: -0.92 .. +0.66)
    add_beveled_box(bm, center=(0.0, -0.13, 0.23), size=(0.76, 1.58, 0.12), bevel_width=0.02, bevel_segments=1, mat_idx=iron)
    # Rear brass coupler bar at Y = -0.93
    add_beveled_box(bm, center=(0.0, -0.93, 0.22), size=(0.24, 0.09, 0.08), bevel_width=0.012, bevel_segments=1, mat_idx=brass)

    # 2. Prominent V-shaped cowcatcher prow (Y: +0.58 .. +1.01)
    add_cowcatcher(bm, slot_ids)

    # 3. Wide rear cab (X: -0.44..+0.44, Y: -0.92..-0.14) with sloped front windshield brow
    add_beveled_box(bm, center=(0.0, -0.53, 0.49), size=(0.88, 0.78, 0.44), bevel_width=0.03, bevel_segments=2, mat_idx=paint)
    add_prism(
        bm,
        [
            (-0.425, -0.91, 0.68),
            (0.425, -0.91, 0.68),
            (0.425, -0.15, 0.68),
            (-0.425, -0.15, 0.68),
            (-0.405, -0.91, 0.96),
            (0.405, -0.91, 0.96),
            (0.405, -0.32, 0.96),
            (-0.405, -0.32, 0.96),
        ],
        mat_idx=paint,
        bevel_width=0.024,
        bevel_segments=2,
    )
    # Bright angled wrap-around front windshield (tilted back +31 deg to lie flush on the sloped cab face!)
    add_beveled_box(
        bm,
        center=(0.0, -0.232, 0.822),
        size=(0.70, 0.065, 0.22),
        bevel_width=0.012,
        bevel_segments=1,
        mat_idx=glass,
        rot_euler=(radians(31.0), 0.0, 0.0),
    )
    # Side cab windows
    for side in (-1.0, 1.0):
        add_beveled_box(
            bm,
            center=(side * 0.415, -0.59, 0.81),
            size=(0.045, 0.36, 0.17),
            bevel_width=0.01,
            bevel_segments=1,
            mat_idx=glass,
        )
    # Rear small window
    add_beveled_box(
        bm,
        center=(0.0, -0.915, 0.81),
        size=(0.30, 0.04, 0.14),
        bevel_width=0.01,
        bevel_segments=1,
        mat_idx=glass,
    )

    # Dark-iron cab roof (distinct from coat-colored carriages!) + bold cream front visor rim
    add_beveled_box(bm, center=(0.0, -0.61, 0.985), size=(0.90, 0.66, 0.09), bevel_width=0.032, bevel_segments=2, mat_idx=iron)
    add_beveled_box(bm, center=(0.0, -0.285, 0.98), size=(0.88, 0.09, 0.065), bevel_width=0.016, bevel_segments=1, mat_idx=trim)

    # 4. Narrower tapered boiler (Y: -0.20 .. +0.40) + dark iron smokebox nose (Y: +0.40 .. +0.66)
    add_cylinder(bm, center=(0.0, 0.10, 0.56), radius1=0.285, radius2=0.325, depth=0.62, segments=24, axis="Y", mat_idx=paint, bevel_caps=0.015)
    add_cylinder(bm, center=(0.0, 0.525, 0.56), radius1=0.29, radius2=0.29, depth=0.27, segments=24, axis="Y", mat_idx=iron, bevel_caps=0.025)
    add_cylinder(bm, center=(0.0, 0.39, 0.56), radius1=0.304, radius2=0.304, depth=0.045, segments=24, axis="Y", mat_idx=brass, bevel_caps=0.008)
    add_cylinder(bm, center=(0.0, 0.66, 0.555), radius1=0.14, radius2=0.21, depth=0.06, segments=20, axis="Y", mat_idx=iron, bevel_caps=0.012)

    # 5. Bold diegetic V-chevron livery on top of the boiler pointing +Y
    add_boiler_chevron(bm, slot_ids)

    # 6. Flared front smokestack + brass crown + smaller brass steam dome
    add_cylinder(bm, center=(0.0, 0.505, 0.91), radius1=0.085, radius2=0.135, depth=0.23, segments=18, axis="Z", mat_idx=iron, bevel_caps=0.01)
    add_cylinder(bm, center=(0.0, 0.505, 1.02), radius1=0.148, radius2=0.135, depth=0.048, segments=18, axis="Z", mat_idx=brass, bevel_caps=0.012)
    add_cylinder(bm, center=(0.0, -0.09, 0.87), radius1=0.092, radius2=0.070, depth=0.085, segments=16, axis="Z", mat_idx=brass, bevel_caps=0.015)

    # 7. High-mounted chunky brass headlamp on the smokebox brow (visible from 58-deg camera!)
    add_cylinder(bm, center=(0.0, 0.635, 0.74), radius1=0.105, radius2=0.115, depth=0.14, segments=18, axis="Y", mat_idx=brass, bevel_caps=0.015)
    add_cylinder(bm, center=(0.0, 0.70, 0.74), radius1=0.082, radius2=0.082, depth=0.035, segments=18, axis="Y", mat_idx=glow, bevel_caps=0.008)

    # 8. Asymmetric wheels (2 large rear drivers, 1 smaller front pilot wheel) + side cylinder blocks
    wheel_specs = [
        (-0.68, 0.165, 0.085),
        (-0.26, 0.165, 0.085),
        (0.32, 0.125, 0.075),
    ]
    for side in (-1.0, 1.0):
        for wy, wr, ww in wheel_specs:
            add_cylinder(bm, center=(side * 0.375, wy, wr), radius1=wr, radius2=wr, depth=ww, segments=18, axis="X", mat_idx=iron, bevel_caps=0.012)
            add_cylinder(bm, center=(side * 0.375, wy, wr), radius1=wr * 0.45, radius2=wr * 0.45, depth=ww + 0.02, segments=14, axis="X", mat_idx=brass, bevel_caps=0.006)
        add_cylinder(bm, center=(side * 0.39, 0.40, 0.25), radius1=0.095, radius2=0.095, depth=0.25, segments=14, axis="Y", mat_idx=iron, bevel_caps=0.015)

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(50.0)
    for face in bm.faces:
        face.smooth = True

    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    split_mod = obj.modifiers.new("SharpSplit", "EDGE_SPLIT")
    split_mod.use_edge_angle = False
    split_mod.use_edge_sharp = True

    return obj


def build_simple_carriage(name, coat_srgb):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    paint_mat = make_material(f"{name}_Paint", coat_srgb, roughness=0.65)
    trim_mat = make_material(f"{name}_Trim", BASE_COLORS_SRGB["PaintTrim"], roughness=0.65)
    iron_mat = make_material(f"{name}_Iron", BASE_COLORS_SRGB["DarkIron"], roughness=0.65)
    mesh.materials.append(paint_mat)
    mesh.materials.append(trim_mat)
    mesh.materials.append(iron_mat)

    bm = bmesh.new()
    add_beveled_box(bm, center=(0.0, 0.0, 0.14), size=(0.74, 0.80, 0.10), bevel_width=0.018, bevel_segments=1, mat_idx=2)
    add_beveled_box(bm, center=(0.0, 0.0, 0.41), size=(0.82, 0.84, 0.46), bevel_width=0.03, bevel_segments=2, mat_idx=0)
    add_beveled_box(bm, center=(0.0, 0.0, 0.66), size=(0.84, 0.86, 0.08), bevel_width=0.025, bevel_segments=2, mat_idx=1)
    for side in (-1.0, 1.0):
        for wy in (-0.23, 0.23):
            add_cylinder(bm, center=(side * 0.36, wy, 0.12), radius1=0.12, radius2=0.12, depth=0.07, segments=14, axis="X", mat_idx=2, bevel_caps=0.01)

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(50.0)
    for face in bm.faces:
        face.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    split_mod = obj.modifiers.new("SharpSplit", "EDGE_SPLIT")
    split_mod.use_edge_angle = False
    split_mod.use_edge_sharp = True
    return obj


def clone_with_coat(source_obj, name, coat_srgb):
    clone = source_obj.copy()
    clone.data = source_obj.data.copy()
    clone.name = name
    bpy.context.collection.objects.link(clone)
    clone.data.materials[0] = make_material(f"Paint_{name}", coat_srgb, roughness=0.65)
    return clone


def nearest_upscale(source_path, out_path, factor):
    img = bpy.data.images.load(str(source_path), check_existing=False)
    w, h = img.size
    src = array("f", [0]) * (4 * w * h)
    img.pixels.foreach_get(src)
    enlarged = array("f")
    for y in range(h):
        row = array("f")
        for x in range(w):
            idx = 4 * (y * w + x)
            row.extend(src[idx:idx + 4] * factor)
        enlarged.extend(row * factor)
    out = bpy.data.images.new("SmallPreview", width=w * factor, height=h * factor, alpha=False)
    out.pixels.foreach_set(enlarged)
    out.filepath_raw = str(out_path)
    out.file_format = "PNG"
    out.save()


def setup_render_world():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.world = bpy.data.worlds.new("PreviewWorld")
    if not scene.world.node_tree:
        scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg_lin = srgb_to_linear((0.498, 0.690, 0.412))
        bg.inputs["Color"].default_value = (*bg_lin, 1.0)
        bg.inputs["Strength"].default_value = 0.42
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.file_format = "PNG"

    key_data = bpy.data.lights.new("KeyLight", "SUN")
    key_data.energy = 2.8
    key_data.color = (1.0, 0.969, 0.922)
    key_data.angle = radians(6.0)
    key = bpy.data.objects.new("KeyLight", key_data)
    bpy.context.collection.objects.link(key)
    key.rotation_euler = Euler((radians(48.0), radians(-12.0), radians(32.0)), "XYZ")

    fill_data = bpy.data.lights.new("FillLight", "AREA")
    fill_data.energy = 95.0
    fill_data.size = 5.0
    fill = bpy.data.objects.new("FillLight", fill_data)
    bpy.context.collection.objects.link(fill)
    fill.location = (3.0, -3.5, 4.5)
    fill.rotation_euler = (-fill.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("RenderCam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("RenderCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    return scene, cam


def render_from(scene, cam, target, axis_vec, ortho_scale, res_x, res_y, out_path, is_top=False):
    cam.location = Vector(target) + Vector(axis_vec).normalized() * 10.0
    if is_top:
        cam.rotation_euler = Euler((0.0, 0.0, 0.0), "XYZ")
    else:
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = ortho_scale
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.filepath = str(out_path)
    bpy.ops.render.render(write_still=True)


def export_unity_obj(obj, out_path):
    """Export evaluated mesh in Unity coordinates (+X right, +Y up, +Z forward) with outward winding."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = obj.evaluated_get(depsgraph)
    eval_mesh = eval_obj.to_mesh()
    try:
        eval_mesh.calc_loop_triangles()
        lines = ["# EngineOptionA in Unity coordinates (+X right, +Y up, +Z forward)"]
        for v in eval_mesh.vertices:
            # Blender (x, y, z) -> Unity (x, z, y)
            lines.append(f"v {v.co.x:.6f} {v.co.z:.6f} {v.co.y:.6f}")

        by_slot = {}
        for tri in eval_mesh.loop_triangles:
            by_slot.setdefault(tri.material_index, []).append(tri.vertices)

        for slot_idx in sorted(by_slot.keys()):
            mat = eval_mesh.materials[slot_idx]
            mat_name = mat.name.split(".")[0] if mat else f"Slot{slot_idx}"
            lines.append(f"usemtl {mat_name}")
            for i0, i1, i2 in by_slot[slot_idx]:
                # Swapping Y/Z flips handedness; reverse winding (i0, i2, i1) keeps normals outward.
                lines.append(f"f {i0 + 1} {i2 + 1} {i1 + 1}")

        out_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
        print(f"Exported Unity OBJ: {out_path} ({len(eval_mesh.vertices)} verts, {len(eval_mesh.loop_triangles)} tris)", flush=True)
    finally:
        eval_obj.to_mesh_clear()


def export_unity_fbx(obj, out_path):
    """Verify manifold geometry, bake canonical 2-cell scale + grey-ladder UVs, and export FBX."""
    # 1. Verify pre-split source mesh is closed manifold
    bm_check = bmesh.new()
    bm_check.from_mesh(obj.data)
    try:
        bad = sum(1 for e in bm_check.edges if not e.is_manifold or not e.is_contiguous)
        if bad > 0:
            raise ValueError(f"{obj.name}: {bad} non-manifold or inconsistently wound edges")
    finally:
        bm_check.free()

    # Verify PaintPrimary is material slot 0
    if not obj.data.materials or obj.data.materials[0].name.split(".")[0] != "PaintPrimary":
        raise ValueError(f"{obj.name}: slot 0 must be PaintPrimary")

    out_path.parent.mkdir(parents=True, exist_ok=True)

    # 2. Duplicate, bake canonical 2-cell scale (0.68 X, 0.90 Y forward, 0.88 Z up), ground min Z = 0, assign ladder UVs
    export_copy = obj.copy()
    export_copy.data = obj.data.copy()
    export_copy.name = out_path.stem
    bpy.context.collection.objects.link(export_copy)

    # Remove SharpSplit modifier from export copy; mesh_smooth_type="EDGE" handles sharp creases cleanly in FBX
    for mod in list(export_copy.modifiers):
        export_copy.modifiers.remove(mod)

    scale_mat = Matrix.Diagonal((0.68, 0.90, 0.88, 1.0))
    export_copy.data.transform(scale_mat)
    min_z = min(v.co.z for v in export_copy.data.vertices)
    if abs(min_z) > 1e-6:
        export_copy.data.transform(Matrix.Translation((0.0, 0.0, -min_z)))

    # Assign per-loop UVs from Blender Z normal (top=0.125, upper=0.875, side=0.375, under=0.625)
    mesh = export_copy.data
    uv_layer = mesh.uv_layers.active or mesh.uv_layers.new(name="UVMap")
    mesh.calc_normals_split() if hasattr(mesh, "calc_normals_split") else None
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

    # Apply proven Unity FBX axis-sign correction (-X, -Y in Blender -> +X, +Z in Unity)
    export_copy.data.transform(Matrix.Diagonal((-1.0, -1.0, 1.0, 1.0)))

    bpy.ops.object.select_all(action="DESELECT")
    export_copy.select_set(True)
    bpy.context.view_layer.objects.active = export_copy
    bpy.ops.export_scene.fbx(
        filepath=str(out_path),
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
    bpy.data.objects.remove(export_copy, do_unlink=True)

    # Round-trip check
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.import_scene.fbx(filepath=str(out_path))
    imported, = [o for o in bpy.context.selected_objects if o.type == "MESH"]
    bpy.context.view_layer.update()
    raw = [imported.matrix_world @ v.co for v in imported.data.vertices]
    # Re-imported FBX in Blender has Unity (x, y, z) mapped by Blender's importer; check min/max directly
    b_raw = [(round(min(p[i] for p in raw), 4), round(max(p[i] for p in raw), 4)) for i in range(3)]
    print(f"Exported Unity FBX: {out_path} (reimported bounds={b_raw}, mats={len(imported.data.materials)})", flush=True)
    bpy.data.objects.remove(imported, do_unlink=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    SCRATCH.mkdir(parents=True, exist_ok=True)
    HERE.mkdir(parents=True, exist_ok=True)

    engine = build_engine_mesh("EngineOptionA")

    bpy.context.view_layer.update()
    verts = [v.co for v in engine.data.vertices]
    bx = (round(min(v.x for v in verts), 4), round(max(v.x for v in verts), 4))
    by = (round(min(v.y for v in verts), 4), round(max(v.y for v in verts), 4))
    bz = (round(min(v.z for v in verts), 4), round(max(v.z for v in verts), 4))
    engine.data.calc_loop_triangles()
    tri_count = len(engine.data.loop_triangles)
    print(f"EngineOptionA bounds X={bx} Y={by} Z={bz}; tris={tri_count}", flush=True)

    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    export_unity_obj(engine, SCRATCH / "EngineOptionA.obj")

    if "--export-fbx" in sys.argv:
        fbx_path = ROOT / "Assets" / "CatExpress" / "Art" / "Models" / "Engine" / "EngineOptionA.fbx"
        export_unity_fbx(engine, fbx_path)
        return

    if "--obj-only" in sys.argv:
        return

    scene, cam = setup_render_world()

    bpy.ops.mesh.primitive_plane_add(size=18.0, location=(0.0, 0.0, 0.0))
    ground = bpy.context.object
    ground.name = "YardMat"
    ground.data.materials.append(make_material("YardMat", (0.871, 0.804, 0.690), roughness=0.92))

    render_from(scene, cam, (0.0, 0.05, 0.45), (1.35, -1.55, 1.35), 2.55, 800, 800, SCRATCH / "optionA_hero_3q.png")
    render_from(scene, cam, (0.0, 0.05, 0.45), (0.0, 0.0, 1.0), 2.55, 720, 720, SCRATCH / "optionA_top.png", is_top=True)
    render_from(scene, cam, (0.0, 0.05, 0.48), (1.0, 0.0, 0.0), 2.55, 720, 460, SCRATCH / "optionA_side.png")

    engine.hide_render = True
    engine.hide_viewport = True

    placements = [
        ("Up_Ginger", "Ginger", (-1.15, 0.95), 0.0),
        ("Down_Sky", "Sky", (1.15, 1.35), 180.0),
        ("Left_Black", "Black", (-0.80, -1.25), 90.0),
        ("Right_White", "White", (0.80, -2.55), -90.0),
    ]

    for label, coat_key, (px, py), yaw_deg in placements:
        srgb = COATS_SRGB[coat_key]
        eng_inst = clone_with_coat(engine, f"Eng_{label}", srgb)
        eng_inst.hide_render = False
        eng_inst.hide_viewport = False
        eng_inst.location = (px, py, 0.0)
        eng_inst.rotation_euler = Euler((0.0, 0.0, radians(yaw_deg)), "XYZ")

        car_inst = build_simple_carriage(f"Car_{label}", srgb)
        yaw_rad = radians(yaw_deg)
        back_vec = Vector((sin(yaw_rad), -cos(yaw_rad), 0.0)) * 1.42
        car_inst.location = Vector((px, py, 0.0)) + back_vec
        car_inst.rotation_euler = Euler((0.0, 0.0, yaw_rad), "XYZ")

    pitch = radians(58.0)
    game_axis = (0.0, -cos(pitch), sin(pitch))
    target_4dir = (0.0, -0.35, 0.25)

    render_from(scene, cam, target_4dir, game_axis, 6.2, 960, 960, SCRATCH / "optionA_4dir_game58.png")

    small_raw = SCRATCH / "optionA_4dir_phone_raw.png"
    render_from(scene, cam, target_4dir, game_axis, 6.2, 240, 240, small_raw)
    nearest_upscale(small_raw, SCRATCH / "optionA_4dir_phone_small.png", 4)


if __name__ == "__main__":
    main()

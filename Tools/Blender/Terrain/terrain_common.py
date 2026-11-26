"""Mesh, preview and FBX utilities for Cat Express terrain."""
from collections import Counter
from math import radians
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree


HERE = Path(__file__).resolve().parent
EXPORTS = HERE.parents[2] / "Assets" / "CatExpress" / "Art" / "Models" / "Terrain"
SLOTS = {
    "Grass": (0.60, 0.78, 0.38),
    "Rock": (0.52, 0.47, 0.40),
    "Lip": (0.72, 0.88, 0.45),
    "Foot": (0.36, 0.54, 0.27),
    "TunnelDark": (0.09, 0.09, 0.11),
}


def material(name, rgb):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1.0)
    if not mat.node_tree:
        mat.use_nodes = True
    if mat.node_tree:
        shader = mat.node_tree.nodes.get("Principled BSDF")
        if shader:
            shader.inputs["Base Color"].default_value = mat.diffuse_color
            shader.inputs["Roughness"].default_value = 0.83
    return mat


def make_mesh(name, vertices, faces, slots):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    for name, rgb in SLOTS.items():
        data.materials.append(material(name, rgb))
    slot_indices = {name: index for index, name in enumerate(SLOTS)}
    for polygon, slot in zip(data.polygons, slots, strict=True):
        polygon.material_index = slot_indices[slot]
        polygon.use_smooth = True

    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bm.calc_volume(signed=True) < 0:
        bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(60)
    bm.to_mesh(data)
    bm.free()
    data.update()
    return obj


def validate(obj):
    data = obj.data
    bm = bmesh.new()
    bm.from_mesh(data)
    try:
        if any(not edge.is_manifold or not edge.is_contiguous for edge in bm.edges):
            bad = sum(not edge.is_manifold or not edge.is_contiguous for edge in bm.edges)
            raise ValueError(f"{obj.name}: {bad} invalid or inconsistently wound edges")
        if bm.calc_volume(signed=True) <= 0:
            raise ValueError(f"{obj.name}: nonpositive signed volume")
    finally:
        bm.free()
    data.calc_loop_triangles()
    counts = dict.fromkeys(SLOTS, 0)
    unique = set()
    used_slots = [mat.name.split(".")[0] for mat in data.materials]
    for face in data.loop_triangles:
        if face.area <= 1e-9:
            raise ValueError(f"{obj.name}: degenerate triangle")
        key = tuple(sorted(tuple(round(v, 6) for v in data.vertices[i].co) for i in face.vertices))
        if key in unique:
            raise ValueError(f"{obj.name}: duplicate triangle")
        unique.add(key)
        counts[used_slots[face.material_index]] += 1
    vertices = [v.co for v in data.vertices]
    triangles = [tuple(face.vertices) for face in data.loop_triangles]
    tree = BVHTree.FromPolygons(vertices, triangles, all_triangles=True)
    if any(a < b and set(triangles[a]).isdisjoint(triangles[b]) for a, b in tree.overlap(tree)):
        raise ValueError(f"{obj.name}: non-adjacent triangles intersect")
    return counts


def world_bounds(obj, x_sign=1, depth_sign=1):
    points = [(x_sign * x, height, depth_sign * depth)
              for x, depth, height in (obj.matrix_world @ v.co for v in obj.data.vertices)]
    limits = [(min(v[i] for v in points), max(v[i] for v in points)) for i in range(3)]
    return [[round(x, 5) for x in bound] for bound in limits]


def write_asset(obj, correct_unity_x=False):
    bpy.context.view_layer.update()
    counts = validate(obj)
    bounds = world_bounds(obj)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / f"{obj.name}.blend"))
    EXPORTS.mkdir(parents=True, exist_ok=True)
    path = EXPORTS / f"{obj.name}.fbx"
    bpy.ops.object.select_all(action="DESELECT")
    # Correct the observed Unity axis signs in the export copy's vertices.
    x_sign = -1 if correct_unity_x else 1
    conversion = Matrix.Diagonal((x_sign, -1, 1, 1))
    export_obj = obj.copy()
    export_obj.data = obj.data.copy()
    export_obj.name = f"{obj.name}_Export"
    obj.name = f"{obj.name}_Source"
    export_obj.name = path.stem
    bpy.context.collection.objects.link(export_obj)
    export_obj.data.transform(conversion)
    if conversion.determinant() < 0:
        export_obj.data.flip_normals()
    export_obj.select_set(True)
    bpy.context.view_layer.objects.active = export_obj
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
                             axis_up="Y", axis_forward="-Z", global_scale=1.0,
                             apply_unit_scale=True, bake_space_transform=True,
                             mesh_smooth_type="EDGE", use_triangles=True, add_leaf_bones=False)
    bpy.data.objects.remove(export_obj, do_unlink=True)
    obj.name = path.stem
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.import_scene.fbx(filepath=str(path))
    imported, = [piece for piece in bpy.context.selected_objects if piece.type == "MESH"]
    bpy.context.view_layer.update()
    imported_bounds = world_bounds(imported, x_sign=x_sign, depth_sign=-1)
    if any(abs(a - b) > 0.0001 for aa, bb in zip(bounds, imported_bounds) for a, b in zip(aa, bb)):
        raise ValueError(f"{obj.name}: FBX bounds changed from {bounds} to {imported_bounds}")
    source = [obj.matrix_world @ v.co for v in obj.data.vertices]
    markers = [max(source, key=lambda v: v.y), max(source, key=lambda v: v.x)]
    imported_points = [imported.matrix_world @ v.co for v in imported.data.vertices]
    for marker in markers:
        expected = conversion @ marker
        if not any((point - expected).length < 0.0001 for point in imported_points):
            raise ValueError(f"{obj.name}: orientation marker did not survive FBX export: {marker}")
    imported_counts = validate(imported)
    if imported_counts != counts:
        raise ValueError(f"{obj.name}: FBX triangle slots differ: {counts} -> {imported_counts}")
    bpy.data.objects.remove(imported, do_unlink=True)
    print(f"{obj.name} FBX Unity-convention X/Y/Z min-max {imported_bounds}; triangles {imported_counts}; "
          f"rear vertex Z={markers[0].y:.5f}, rightmost vertex X={markers[1].x:.5f}", flush=True)


def make_preview(floor_height):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.cycles.use_denoising = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.resolution_percentage = 100
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (0.30, 0.32, 0.36, 1.0)
    background.inputs["Strength"].default_value = 0.48
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -0.35
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, floor_height - 0.006))
    ground = bpy.context.object
    ground.name = "Preview Floor"
    ground.data.materials.append(material("PreviewFloor", (0.50, 0.68, 0.32)))
    for name, position, power, size in (
        ("Key", (-3, -4, 7), 650, 5),
        ("Fill", (3, 2, 5), 190, 6),
    ):
        data = bpy.data.lights.new(name, "AREA")
        data.energy = power
        data.shape = "DISK"
        data.size = size
        light = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(light)
        light.location = position
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
    camera = bpy.data.objects.new("Ortho Preview", bpy.data.cameras.new("Ortho Preview"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = "ORTHO"
    camera.data.sensor_fit = "VERTICAL"
    return camera


def render_views(name, center, diagnostic_scale, floor_height=0, game_center=None):
    from math import cos, sin

    camera = make_preview(floor_height)
    scene = bpy.context.scene
    pitch = radians(58)
    views = (
        ("game", (0, -cos(pitch), sin(pitch)), (540, 1170), 8.4),
        ("front", (0, -1, 0), (640, 480), diagnostic_scale),
        ("side", (1, 0, 0), (640, 480), diagnostic_scale),
        ("top", (0, 0, 1), (640, 600), diagnostic_scale),
    )
    renders = HERE / "renders"
    renders.mkdir(exist_ok=True)
    for view, axis, size, scale in views:
        target = Vector(game_center if view == "game" and game_center is not None else center)
        camera.location = target + Vector(axis) * 12
        if view == "top":
            camera.rotation_euler = (0, 0, 0)
        else:
            camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.ortho_scale = scale
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.filepath = str(renders / f"{name}_{view}.png")
        bpy.ops.render.render(write_still=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Preview World")
    bpy.context.preferences.filepaths.save_version = 0

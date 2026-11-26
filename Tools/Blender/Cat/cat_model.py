"""Original toy cat poses, previewed from the Cat Express board camera."""
from array import array
from collections import Counter
from math import cos, pi, radians, sin, sqrt
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector


HERE = Path(__file__).resolve().parent
EXPORTS = HERE.parents[2] / "Assets" / "CatExpress" / "Art" / "Models" / "Cat"
COLORS = {
    "CoatBody": (.63, .28, .112),
    "CoatLight": (.96, .70, .43),
    "CoatDark": (.40, .132, .075),
    "Eye": (.046, .026, .024),
    "Nose": (.65, .203, .23),
}


def material(name, color):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    if mat.node_tree is None:
        mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = .78
    return mat


def select(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def mesh_object(name, vertices, faces, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def ellipsoid(name, center, scale, mat, ring_count=7, segments=14, axis=None):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=ring_count, radius=1, location=center
    )
    obj = bpy.context.object
    obj.name = name
    if axis is not None:
        obj.rotation_euler = Vector(axis).to_track_quat("Z", "Y").to_euler()
    obj.scale = scale
    obj.data.materials.append(mat)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def capsule(name, a, b, width, depth, mat):
    direction = Vector(b) - Vector(a)
    center = (Vector(a) + Vector(b)) / 2
    return ellipsoid(name, center, (width, depth, direction.length / 2 + width * .52),
                     mat, axis=direction)


def tube(name, controls, mat, sides, substeps):
    centers = [Vector(p[:3]) for p in controls]
    widths = [p[3] for p in controls]
    path, radii = [], []
    for i in range(len(centers) - 1):
        a, b = centers[i], centers[i + 1]
        before, after = centers[max(0, i - 1)], centers[min(len(centers) - 1, i + 2)]
        u, v = (b - before) / 2, (after - a) / 2
        for step in range(substeps):
            t = step / substeps
            path.append(a * (2*t**3 - 3*t*t + 1) + u * (t**3 - 2*t*t + t)
                        + b * (-2*t**3 + 3*t*t) + v * (t**3 - t*t))
            radii.append(widths[i] + (widths[i + 1] - widths[i]) * t)
    path.append(centers[-1])
    radii.append(widths[-1])
    vertices, faces = [], []
    for i, (pos, radius) in enumerate(zip(path, radii, strict=True)):
        tangent = (path[min(len(path) - 1, i + 1)] - path[max(0, i - 1)]).normalized()
        a = tangent.cross(Vector((0, 0, 1))).normalized()
        if a.length < .01:
            a = tangent.cross(Vector((0, 1, 0))).normalized()
        b = tangent.cross(a).normalized()
        for j in range(sides):
            theta = 2 * pi * j / sides
            vertices.append(pos + radius * (cos(theta) * a + sin(theta) * b))
        if i > 0:
            prev, curr = (i - 1) * sides, i * sides
            for j in range(sides):
                k = (j + 1) % sides
                faces.append((prev + j, prev + k, curr + k, curr + j))
    faces.extend((tuple(reversed(range(sides))), tuple(range(len(vertices) - sides, len(vertices)))))
    return mesh_object(name, vertices, faces, mat)


def tapered_ear(name, sign, ear, coat, dark):
    # Each cross-section defines the lean, rounded corners and depth of the ear.
    bx, base_z, base_h, rise = ear
    sections = [
        (0, 0, 0, .104, .060),
        (.28, .025, -.012, .107, .062),
        (.63, .061, -.034, .067, .044),
        (.92, .094, -.046, .028, .023),
        (1, .099, -.049, .012, .010),
    ]
    vertices, faces = [], []
    sides = 10
    for i, (t, x, z, radius_x, radius_z) in enumerate(sections):
        for j in range(sides):
            theta = 2 * pi * j / sides
            vertices.append(((bx + x) * sign + radius_x * cos(theta), base_z + z + radius_z * sin(theta),
                             base_h + rise * t))
        if i > 0:
            for j in range(sides):
                k = (j + 1) % sides
                faces.append(((i - 1) * sides + j, (i - 1) * sides + k, i * sides + k, i * sides + j))
    faces.extend((tuple(reversed(range(sides))), tuple(range(4 * sides, 5 * sides))))
    shell = mesh_object(name, vertices, faces, coat)

    # A small rounded triangular inset follows the front of the inclined ear.
    center = Vector(((bx + .047) * sign, base_z + .025, base_h + rise * .51))
    tilt = Vector((.30 * sign, -.33, .85)).normalized()
    inset = ellipsoid(f"{name} inset", center, (.052, .024, rise * .32), dark, 4, 10, tilt)
    return shell, inset


def join(parts):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    return bpy.context.object


def coat_hull(parts, mats, tips, budget):
    obj = join(parts)
    obj.data.remesh_voxel_size = .018
    bpy.ops.object.voxel_remesh()
    smooth = obj.modifiers.new("Round anatomy seams", "SMOOTH")
    smooth.factor = .85
    smooth.iterations = 5
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    obj.data.calc_loop_triangles()
    simplify = obj.modifiers.new("Pose triangle budget", "DECIMATE")
    simplify.ratio = min(1, budget / len(obj.data.loop_triangles))
    bpy.ops.object.modifier_apply(modifier=simplify.name)
    return mark_coat(obj, mats, tips)


def mark_coat(obj, mats, tips):
    """Split the triangles at the cream patches to keep the coat boundaries smooth."""
    obj.data.calc_loop_triangles()
    vertices = [v.co.copy() for v in obj.data.vertices]
    marks = [max(1 - ((p.x-x)/rx)**2 - ((p.y-y)/ry)**2 - ((p.z-z)/rz)**2
                 for x, y, z, rx, ry, rz in tips) for p in vertices]
    faces, slots, seams = [], [], {}
    for tri in obj.data.loop_triangles:
        first, second, third = tri.vertices[:]
        sides = ([], [])
        for a, b in ((first, second), (second, third), (third, first)):
            positive_a, positive_b = marks[a] > 0, marks[b] > 0
            sides[positive_a].append(a)
            if positive_a == positive_b:
                continue
            edge = tuple(sorted((a, b)))
            seam = seams.get(edge)
            if seam is None:
                t = min(.998, max(.002, marks[a] / (marks[a] - marks[b])))
                seam = seams[edge] = len(vertices)
                vertices.append(vertices[a].lerp(vertices[b], t))
            sides[0].append(seam)
            sides[1].append(seam)
        for slot, polygon in enumerate(sides):
            if len(polygon) >= 3:
                faces.append(tuple(polygon))
                slots.append(slot)
    marked = mesh_object("Coat", vertices, faces, mats["CoatBody"])
    marked.data.materials.append(mats["CoatLight"])
    for face, slot in zip(marked.data.polygons, slots, strict=True):
        face.material_index = slot
    bpy.data.objects.remove(obj, do_unlink=True)
    return marked


def head_point(head, x, angle, offset=0):
    (cx, cy, cz), (rx, ry, rz) = head
    angle = radians(angle)
    nx = (x - cx) / rx
    radius = sqrt(max(0, 1 - nx * nx))
    d = radius * cos(angle)
    h = radius * sin(angle)
    n = Vector((nx / rx, d / ry, h / rz)).normalized()
    return Vector((x, cy + ry * d, cz + rz * h)) + n * offset, n


def face_parts(head, curled, mats):
    cx = head[0][0]
    light, dark, eye, nose = (mats[k] for k in ("CoatLight", "CoatDark", "Eye", "Nose"))
    detail = []
    # The upper-facing planes let the expression read even at the high board angle.
    gap = .156 if curled else .174
    for side in (-1, 1):
        x = cx + gap * side
        if curled:
            arc = []
            for step in range(6):
                t = step / 5
                p, _ = head_point(head, x + (t - .5) * .144, 62 + 9 * sin(pi * t), -.004)
                arc.append((*p, .009 + .007 * sin(pi * t)))
            detail.append(tube("Sleeping eyelid", arc, eye, sides=5, substeps=1))
        else:
            p, n = head_point(head, x, 64, -.008)
            detail.append(ellipsoid("Eye", p, (.064, .057, .025), eye, 4, 10, n))
            catch, catch_normal = head_point(head, x - .014, 68, .017)
            detail.append(ellipsoid("Eye glint", catch, (.019, .016, .008), light, 3, 8, catch_normal))

    p, n = head_point(head, cx, 47, -.015)
    detail.append(ellipsoid("Warm muzzle", p, (.151, .103, .043), light, 6, 12, n))
    p, n = head_point(head, cx, 54, .025)
    pin = Vector((0, -n.z, n.y)).normalized()
    across = n.cross(pin).normalized()
    ring = [(-.039, .013), (-.026, .024), (.026, .024), (.039, .013),
            (.027, -.006), (0, -.024), (-.027, -.006)]
    nose_verts = [p + across*u + pin*v + n*d for d in (-.011, .009) for u, v in ring]
    count = len(ring)
    nose_faces = [tuple(reversed(range(count))), tuple(range(count, count*2))]
    nose_faces.extend((i, (i+1) % count, (i+1) % count+count, i+count) for i in range(count))
    detail.append(mesh_object("Pink nose", nose_verts, nose_faces, nose))
    for side in (-1, 1):
        path = []
        for dx, angle, depth in ((.00, 49, .025), (.017, 43, .030), (.042, 41, .033), (.063, 44, .025)):
            p, _ = head_point(head, cx + side * dx, angle, depth)
            path.append((*p, .008))
        detail.append(tube("Smile", path, eye, sides=4, substeps=1))

    for side in (-1, 1):
        path = []
        for angle, reach, width in ((85, .055, .010), (94, .064, .021), (106, .076, .012)):
            p, _ = head_point(head, cx + side * reach, angle, -.005)
            path.append((*p, width))
        detail.append(tube("Brow fur stripe", path, dark, sides=5, substeps=1))
    return detail


def sleeping(mats):
    coat, dark = mats["CoatBody"], mats["CoatDark"]
    head = ((.040, .171, .236), (.321, .242, .170))
    parts = [
        ellipsoid("Coiled haunch", (-.079, -.139, .202), (.361, .334, .195), coat),
        ellipsoid("Shoulder", (-.041, .026, .204), (.313, .276, .186), coat),
        ellipsoid("Head", *head, coat),
        capsule("Left resting paw", (-.141, .101, .100), (-.128, .344, .095), .104, .103, coat),
        capsule("Right resting paw", (.170, .117, .100), (.144, .353, .090), .101, .098, coat),
        tube("Wrapped tail", ((.094,-.282,.149,.108), (.330,-.263,.136,.095), (.419,-.058,.137,.083),
             (.419,.146,.105,.073), (.359,.306,.079,.066), (.245,.381,.075,.058), (.167,.386,.077,.044)),
             coat, sides=10, substeps=4),
    ]
    insets = []
    for side in (-1, 1):
        shell, inset = tapered_ear("Sleeping ear", side, (.235, .114, .328, .210), coat, dark)
        parts.append(shell)
        insets.append(inset)
    tips = [(-.128,.312,.111,.129,.138,.118), (.146,.333,.115,.118,.135,.125),
            (.194,.384,.078,.114,.079,.071)]
    return head, parts, insets, tips


def leaping(mats):
    coat, dark = mats["CoatBody"], mats["CoatDark"]
    head = ((0, .285, .505), (.363, .254, .217))
    parts = [
        ellipsoid("Stretched body", (0, -.106, .385), (.307, .421, .184), coat),
        ellipsoid("Chest", (0, .155, .405), (.309, .254, .226), coat),
        ellipsoid("Head", *head, coat),
        capsule("Left reaching foreleg", (-.199,.144,.350), (-.228,.550,.198), .098, .105, coat),
        capsule("Right reaching foreleg", (.198,.174,.357), (.278,.647,.231), .100, .102, coat),
        capsule("Left trailing hindleg", (-.183,-.277,.401), (-.274,-.597,.176), .115, .106, coat),
        capsule("Right trailing hindleg", (.183,-.290,.389), (.295,-.514,.094), .112, .108, coat),
        tube("Trailing tail", ((.173,-.349,.474,.101), (.265,-.502,.496,.094), (.368,-.593,.507,.078),
                    (.458,-.669,.540,.066), (.462,-.718,.620,.052), (.419,-.725,.686,.034)),
             coat, sides=10, substeps=4),
    ]
    insets = []
    for side in (-1, 1):
        shell, inset = tapered_ear("Leaping ear", side, (.245, .232, .626, .248), coat, dark)
        parts.append(shell)
        insets.append(inset)
    tips = [(-.230,.536,.196,.120,.147,.117), (.268,.610,.238,.127,.146,.126),
            (-.266,-.576,.179,.141,.135,.122), (.287,-.495,.129,.128,.135,.130),
            (.452,-.708,.651,.087,.101,.102), (0,.255,.282,.181,.216,.131)]
    return head, parts, insets, tips


def normalize(obj, dimensions):
    verts = [v.co for v in obj.data.vertices]
    mins = [min(v[i] for v in verts) for i in range(3)]
    maxs = [max(v[i] for v in verts) for i in range(3)]
    center = Vector(((mins[0] + maxs[0]) / 2, (mins[1] + maxs[1]) / 2, mins[2]))
    scale = Matrix.Diagonal(tuple(dimensions[i] / (maxs[i] - mins[i]) for i in range(3)))
    for vertex in obj.data.vertices:
        vertex.co = scale @ (vertex.co - center)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(60)
    for face in bm.faces:
        face.smooth = True
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def validate(obj):
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    try:
        if any(not edge.is_manifold or not edge.is_contiguous for edge in bm.edges):
            raise ValueError(f"{obj.name}: open or inconsistently wound edge")
        remaining = set(bm.faces)
        while remaining:
            shell = [remaining.pop()]
            for face in shell:
                for edge in face.edges:
                    for adjacent in edge.link_faces:
                        if adjacent in remaining:
                            remaining.remove(adjacent)
                            shell.append(adjacent)
            volume = sum(f.verts[0].co.dot(f.verts[1].co.cross(f.verts[2].co)) / 6 for f in shell)
            if volume <= 0:
                raise ValueError(f"{obj.name}: inward winding on a component")
    finally:
        bm.free()
    mesh.calc_loop_triangles()
    counts = Counter(dict.fromkeys(COLORS, 0))
    unique = set()
    for tri in mesh.loop_triangles:
        verts = tuple(sorted(tuple(round(x, 7) for x in mesh.vertices[i].co) for i in tri.vertices))
        if tri.area <= 1e-10 or verts in unique:
            raise ValueError(f"{obj.name}: duplicate or degenerate triangle")
        unique.add(verts)
        counts[mesh.materials[tri.material_index].name.split(".")[0]] += 1
    if set(counts) != set(COLORS) or any(count == 0 for count in counts.values()):
        raise ValueError(f"{obj.name}: unexpected material slots {counts}")
    return dict(counts)


def bounds(points):
    return tuple((round(min(p[i] for p in points), 5), round(max(p[i] for p in points), 5)) for i in range(3))


def export(obj, name):
    counts = validate(obj)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / f"{name}.blend"))
    EXPORTS.mkdir(parents=True, exist_ok=True)
    path = EXPORTS / f"{name}.fbx"
    # The Mountain Unity import confirmed the X and depth signs for these FBX axes.
    export_copy = obj.copy()
    export_copy.data = obj.data.copy()
    bpy.context.collection.objects.link(export_copy)
    obj.name = f"{name} Source"
    export_copy.name = name
    export_copy.data.transform(Matrix.Diagonal((-1, -1, 1, 1)))
    select(export_copy)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
        axis_up="Y", axis_forward="-Z", global_scale=1, apply_unit_scale=True,
        bake_space_transform=True, mesh_smooth_type="EDGE", use_triangles=True, add_leaf_bones=False)
    bpy.data.objects.remove(export_copy, do_unlink=True)
    obj.name = name
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.import_scene.fbx(filepath=str(path))
    imported, = [obj for obj in bpy.context.selected_objects if obj.type == "MESH"]
    bpy.context.view_layer.update()
    raw = [imported.matrix_world @ v.co for v in imported.data.vertices]
    points = [Vector((-x, h, -z)) for x, z, h in raw]
    source = [Vector((v.co.x, v.co.z, v.co.y)) for v in obj.data.vertices]
    expected = bounds(source)
    actual = bounds(points)
    if actual != expected or validate(imported) != counts:
        raise ValueError(f"{name}: FBX round trip changes bounds or material counts")
    # Frontmost nose vertex and the far-right hind silhouette resolve the axes independently.
    mesh = obj.data
    nose_ids = {i for p in mesh.polygons if mesh.materials[p.material_index].name == "Nose" for i in p.vertices}
    markers = (max((source[i] for i in nose_ids), key=lambda p: p.z),
               max((p for p in source if p.z < 0), key=lambda p: p.x))
    for marker in markers:
        if not any((v - marker).length < .0001 for v in points):
            raise ValueError(f"{name}: asymmetric orientation marker lost")
    print(f"{name} Unity XYZ {actual}; slots {counts}; total {sum(counts.values())}; "
          f"nose marker {tuple(round(v, 4) for v in markers[0])}; "
          f"right rear marker {tuple(round(v, 4) for v in markers[1])}", flush=True)
    bpy.data.objects.remove(imported, do_unlink=True)


def nearest_preview(source, output, factor):
    image = bpy.data.images.load(str(source), check_existing=False)
    w, h = image.size
    src = array("f", [0]) * (4*w*h)
    image.pixels.foreach_get(src)
    enlarged = array("f")
    for y in range(h):
        row = array("f")
        for x in range(w):
            idx = 4 * (y*w + x)
            row.extend(src[idx:idx+4] * factor)
        enlarged.extend(row * factor)
    target = bpy.data.images.new("Nearest-neighbor preview", width=w*factor, height=h*factor, alpha=False)
    target.pixels.foreach_set(enlarged)
    target.filepath_raw = str(output)
    target.file_format = "PNG"
    target.save()


def render(obj, height):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 14
    scene.cycles.use_denoising = True
    scene.world.use_nodes = True
    scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value = .34
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.file_format = "PNG"
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.015))
    ground = bpy.context.object
    ground.name = "Preview floor"
    ground.data.materials.append(material("Preview floor", (.25, .35, .36)))
    for name, loc, power, size in (
        ("Key", (-2.5, 2, 3), 240, 3), ("Fill", (2, -1, 3), 145, 3),
    ):
        data = bpy.data.lights.new(name, "AREA")
        data.energy, data.size = power, size
        light = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(light)
        light.location = loc
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
    camera = bpy.data.objects.new("Ortho", bpy.data.cameras.new("Ortho"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = "ORTHO"
    target = Vector((0, 0, height*.43))
    pitch = radians(58)
    back_game, face_game = (0, -cos(pitch), sin(pitch)), (0, cos(pitch), sin(pitch))
    renders = HERE / "renders"
    renders.mkdir(exist_ok=True)
    for label, camera_axis, pixels, scale in (
        ("game", back_game, 640, 1.82), ("game_face", face_game, 640, 1.82),
        ("game40", back_game, 80, 2), ("game_face40", face_game, 80, 2),
        ("front", (0, 1, 0), 560, 1.68), ("side", (1, 0, 0), 560, 1.83),
        ("top", (0, 0, 1), 560, 1.83),
    ):
        camera.location = target + Vector(camera_axis) * 5
        camera.rotation_euler = (0, 0, 0) if label == "top" else \
            (target - camera.location).to_track_quat("-Z", "Y").to_euler()
        camera.data.ortho_scale = scale
        scene.render.resolution_x = scene.render.resolution_y = pixels
        path = renders / f"{obj.name}_{label}.png"
        scene.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)
        if pixels == 80:
            nearest_preview(path, renders / f"{obj.name}_{label}_nearest.png", 7)


def deliver(name, curled):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Preview world")
    mats = {key: material(key, rgb) for key, rgb in COLORS.items()}
    head, parts, ear_insets, tips = sleeping(mats) if curled else leaping(mats)
    hull = coat_hull(parts, mats, tips, 856 if curled else 708)
    obj = join([hull, *ear_insets, *face_parts(head, curled, mats)])
    # Force the contract order even when the mesh join first encountered a later slot.
    keys = [mat.name for mat in obj.data.materials]
    material_ids = [list(COLORS).index(keys[f.material_index]) for f in obj.data.polygons]
    obj.data.materials.clear()
    for mat in mats.values():
        obj.data.materials.append(mat)
    for f, index in zip(obj.data.polygons, material_ids, strict=True):
        f.material_index = index
    obj.name = obj.data.name = name
    height = .55 if curled else .90
    normalize(obj, (1, 1 if curled else 1.5, height))
    export(obj, name)
    render(obj, height)

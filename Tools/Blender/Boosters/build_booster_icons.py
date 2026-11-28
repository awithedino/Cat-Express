"""Procedural 3D icon generator for Cat Express boosters (Crane, Station Bell, Treat).

Run headless via Blender 5.3+:
  blender.exe --background --python build_booster_icons.py
"""
from math import cos, pi, radians, sin, sqrt
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

OUT_DIR = Path(__file__).resolve().parent
RAW_RES = 512


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_rgba(hex_str):
    h = hex_str.lstrip("#")
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    return (srgb_to_linear(r), srgb_to_linear(g), srgb_to_linear(b), 1.0)


def make_mat(name, hex_col, metallic=0.0, roughness=0.35, specular=0.55, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    rgba = hex_rgba(hex_col)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    elif "Specular" in bsdf.inputs:
        bsdf.inputs["Specular"].default_value = specular
    if emission_strength > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = rgba
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
        bg.inputs["Strength"].default_value = 0.55

    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 36
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.cycles.transparent_max_bounces = 8
    scene.render.film_transparent = True
    scene.render.resolution_x = RAW_RES
    scene.render.resolution_y = RAW_RES
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.12
    return scene


def setup_studio(scene, target=(0.0, 0.0, 0.0), azimuth_deg=-16.0, elevation_deg=11.0, ortho_scale=2.2):
    az = radians(azimuth_deg)
    el = radians(elevation_deg)
    cam_dir = Vector((sin(az) * cos(el), -cos(az) * cos(el), sin(el))).normalized()
    tgt = Vector(target)

    cam_data = bpy.data.cameras.new("OrthoCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    cam_data.clip_start = 0.1
    cam_data.clip_end = 50.0
    cam_obj = bpy.data.objects.new("OrthoCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = tgt + cam_dir * 6.0
    cam_obj.rotation_euler = (tgt - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam_obj

    lights = (
        ("KeyLight", (-3.0, -3.5, 4.2), 340.0, 4.0, (1.0, 0.96, 0.90)),
        ("FillLight", (3.6, -3.0, 1.5), 175.0, 4.5, (0.78, 0.90, 1.0)),
        ("RimLight", (1.8, 3.8, 3.5), 260.0, 3.2, (1.0, 0.98, 0.92)),
        ("BottomBounce", (0.0, -2.5, -3.5), 100.0, 4.0, (0.85, 0.92, 1.0)),
    )
    for name, loc, energy, size, col in lights:
        ldata = bpy.data.lights.new(name, "AREA")
        ldata.energy = energy
        ldata.size = size
        ldata.color = col
        lobj = bpy.data.objects.new(name, ldata)
        bpy.context.collection.objects.link(lobj)
        lobj.location = Vector(loc)
        lobj.rotation_euler = (tgt - lobj.location).to_track_quat("-Z", "Y").to_euler()


def set_smooth(obj, angle_deg=60.0):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    for edge in bm.edges:
        edge.smooth = edge.is_manifold and edge.calc_face_angle(0.0) < radians(angle_deg)
    for face in bm.faces:
        face.smooth = True
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def make_bevel_box(name, size_xyz, bevel_width, mat, loc=(0, 0, 0), rot_deg=(0, 0, 0), parent=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size_xyz, verts=bm.verts)
    if bevel_width > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel_width, segments=4, affect="EDGES", clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    obj.rotation_euler = tuple(radians(a) for a in rot_deg)
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 65.0)
    return obj


def make_cylinder(name, r1, r2, height, mat, segs=32, loc=(0, 0, 0), rot_deg=(0, 0, 0), parent=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=height)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    obj.rotation_euler = tuple(radians(a) for a in rot_deg)
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 50.0)
    return obj


def make_sphere(name, radius, mat, segs=32, rings=22, scale=(1, 1, 1), loc=(0, 0, 0), rot_deg=(0, 0, 0), parent=None):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=radius)
    if scale != (1, 1, 1):
        bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    obj.rotation_euler = tuple(radians(a) for a in rot_deg)
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 75.0)
    return obj


def make_torus(name, major_r, minor_r, mat, major_segs=32, minor_segs=16, loc=(0, 0, 0), rot_deg=(0, 0, 0), parent=None):
    bm = bmesh.new()
    rings = []
    for i in range(major_segs):
        theta = 2.0 * pi * i / major_segs
        center = Vector((cos(theta) * major_r, 0.0, sin(theta) * major_r))
        radial = Vector((cos(theta), 0.0, sin(theta)))
        normal = Vector((0.0, 1.0, 0.0))
        ring = []
        for j in range(minor_segs):
            phi = 2.0 * pi * j / minor_segs
            ring.append(bm.verts.new(center + (radial * cos(phi) + normal * sin(phi)) * minor_r))
        rings.append(ring)
    for i in range(major_segs):
        ni = (i + 1) % major_segs
        for j in range(minor_segs):
            nj = (j + 1) % minor_segs
            bm.faces.new((rings[i][j], rings[ni][j], rings[ni][nj], rings[i][nj]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    obj.rotation_euler = tuple(radians(a) for a in rot_deg)
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 75.0)
    return obj


def make_tube_profile(name, points_r, mat, sides=26, cap_start=True, cap_end=True, parent=None):
    """points_r: list of (Vector pos, float radius)."""
    bm = bmesh.new()
    rings = []
    for i, (pt, rad) in enumerate(points_r):
        if i == 0:
            tan = (points_r[1][0] - pt).normalized()
        elif i == len(points_r) - 1:
            tan = (pt - points_r[i - 1][0]).normalized()
        else:
            tan = (points_r[i + 1][0] - points_r[i - 1][0]).normalized()
        up = Vector((0, 1, 0)) if abs(tan.y) < 0.9 else Vector((1, 0, 0))
        b1 = tan.cross(up).normalized()
        b2 = tan.cross(b1).normalized()
        ring = []
        for s in range(sides):
            ang = 2.0 * pi * s / sides
            vpos = pt + (b1 * cos(ang) + b2 * sin(ang)) * rad
            ring.append(bm.verts.new(vpos))
        rings.append(ring)
    for r in range(len(rings) - 1):
        a, b = rings[r], rings[r + 1]
        for s in range(sides):
            ns = (s + 1) % sides
            bm.faces.new((a[s], a[ns], b[ns], b[s]))
    if cap_start:
        bm.faces.new(tuple(reversed(rings[0])))
    if cap_end:
        bm.faces.new(tuple(rings[-1]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 75.0)
    return obj


def make_lathe(name, profile_rz, mat, segs=48, loc=(0, 0, 0), parent=None):
    bm = bmesh.new()
    rings = []
    poles = {}
    for r, z in profile_rz:
        if r <= 1e-5:
            poles[len(rings)] = bm.verts.new((0, 0, z))
            rings.append(None)
        else:
            ring = [bm.verts.new((r * cos(2 * pi * i / segs), r * sin(2 * pi * i / segs), z)) for i in range(segs)]
            rings.append(ring)
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        if r0 is None and r1 is not None:
            p = poles[k]
            for i in range(segs):
                bm.faces.new((p, r1[(i + 1) % segs], r1[i]))
        elif r0 is not None and r1 is None:
            p = poles[k + 1]
            for i in range(segs):
                bm.faces.new((r0[i], r0[(i + 1) % segs], p))
        elif r0 is not None and r1 is not None:
            for i in range(segs):
                ni = (i + 1) % segs
                bm.faces.new((r0[i], r0[ni], r1[ni], r1[i]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    if parent is not None:
        obj.parent = parent
    set_smooth(obj, 55.0)
    return obj


def cubic_bezier(p0, p1, p2, p3, t):
    u = 1.0 - t
    return (u ** 3) * p0 + 3.0 * (u ** 2) * t * p1 + 3.0 * u * (t ** 2) * p2 + (t ** 3) * p3


def make_sparkle(name, size, thickness, mat, loc, rot_deg=(0, 0, 0)):
    bm = bmesh.new()
    front = bm.verts.new((0, -thickness, 0))
    back = bm.verts.new((0, thickness, 0))
    pts = []
    inner = size * 0.28
    for i in range(8):
        ang = i * pi / 4.0
        rad = size if i % 2 == 0 else inner
        pts.append(bm.verts.new((cos(ang) * rad, 0.0, sin(ang) * rad)))
    for i in range(8):
        ni = (i + 1) % 8
        bm.faces.new((front, pts[i], pts[ni]))
        bm.faces.new((back, pts[ni], pts[i]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    obj.location = loc
    obj.rotation_euler = tuple(radians(a) for a in rot_deg)
    set_smooth(obj, 20.0)
    return obj


# ----------------------------------------------------------------------
# 1. CRANE ICON
# ----------------------------------------------------------------------
def build_crane():
    scene = reset_scene()
    setup_studio(scene, target=(0.04, 0.0, -0.05), azimuth_deg=-16.0, elevation_deg=10.0, ortho_scale=2.05)

    m_yellow = make_mat("HazardYellow", "#FFC619", metallic=0.08, roughness=0.26)
    m_dark = make_mat("HazardNavy", "#1D253E", metallic=0.20, roughness=0.38)
    m_steel = make_mat("SteelHook", "#E1E9F5", metallic=0.82, roughness=0.18, specular=0.75)
    m_steel_dark = make_mat("SteelDark", "#53637C", metallic=0.70, roughness=0.32)
    m_red = make_mat("SafetyLatchRed", "#F23F36", metallic=0.05, roughness=0.28)

    root = bpy.data.objects.new("CraneRoot", None)
    bpy.context.collection.objects.link(root)

    # Compact top shackle + short steel hoist cable so the pulley & hook stay big
    make_cylinder("Cable", 0.048, 0.048, 0.30, m_steel_dark, segs=20, loc=(0.0, 0.0, 0.88), parent=root)
    make_torus("TopShackle", 0.105, 0.042, m_steel, loc=(0.0, 0.0, 0.69), parent=root)
    make_cylinder("CableCollar", 0.11, 0.13, 0.10, m_steel_dark, segs=24, loc=(0.0, 0.0, 0.63), parent=root)

    # Pulley Block (smooth golden yellow housing)
    make_bevel_box("PulleyBlock", (0.76, 0.36, 0.52), 0.085, m_yellow, loc=(0.0, 0.0, 0.36), parent=root)

    # Clean diagonal hazard stripes strictly inside the front/back face bounds
    for sx in (-0.17, 0.02, 0.21):
        make_bevel_box(
            f"Stripe_{sx:.2f}", (0.085, 0.378, 0.30), 0.015, m_dark,
            loc=(sx, 0.0, 0.36), rot_deg=(0.0, -24.0, 0.0), parent=root
        )

    # Side/front pulley axle bolts centered cleanly on the block ends
    for hx in (-0.25, 0.25):
        make_cylinder(f"Bolt_{hx:.2f}", 0.058, 0.058, 0.405, m_steel, segs=22,
                      loc=(hx, 0.0, 0.36), rot_deg=(90.0, 0.0, 0.0), parent=root)
        make_sphere(f"BoltCap_{hx:.2f}", 0.036, m_steel_dark, scale=(1, 0.55, 1),
                    loc=(hx, -0.205, 0.36), parent=root)

    # Swivel neck below block
    make_cylinder("SwivelBase", 0.155, 0.115, 0.11, m_steel_dark, segs=24, loc=(0.0, 0.0, 0.065), parent=root)
    make_cylinder("HookStem", 0.086, 0.086, 0.17, m_steel, segs=24, loc=(0.0, 0.0, -0.05), parent=root)

    # Heavy chunky J-hook curve
    curve_segs = [
        (Vector((0.0, 0.0, -0.11)), Vector((-0.02, 0.0, -0.27)), Vector((-0.26, 0.0, -0.34)), Vector((-0.24, 0.0, -0.56)), 0.092, 0.125),
        (Vector((-0.24, 0.0, -0.56)), Vector((-0.22, 0.0, -0.84)), Vector((0.33, 0.0, -0.88)), Vector((0.40, 0.0, -0.50)), 0.125, 0.105),
        (Vector((0.40, 0.0, -0.50)), Vector((0.44, 0.0, -0.36)), Vector((0.40, 0.0, -0.26)), Vector((0.28, 0.0, -0.22)), 0.105, 0.048),
    ]
    pts = []
    for seg_idx, (p0, p1, p2, p3, r0, r1) in enumerate(curve_segs):
        steps = 16
        start = 0 if seg_idx == 0 else 1
        for k in range(start, steps + 1):
            t = k / steps
            pts.append((cubic_bezier(p0, p1, p2, p3, t), r0 + (r1 - r0) * t))
    make_tube_profile("HookBody", pts, m_steel, sides=28, parent=root)
    make_sphere("HookTip", 0.048, m_steel, loc=(0.28, 0.0, -0.22), parent=root)

    # Safety red latch bar closing the hook mouth
    latch_pts = [
        (Vector((0.02, 0.0, -0.13)), 0.036),
        (Vector((0.15, 0.0, -0.19)), 0.038),
        (Vector((0.26, 0.0, -0.24)), 0.032),
    ]
    make_tube_profile("SafetyLatch", latch_pts, m_red, sides=20, parent=root)
    make_sphere("LatchPin", 0.052, m_red, loc=(0.01, 0.0, -0.13), parent=root)

    root.rotation_euler = (radians(2.0), radians(7.0), radians(0.0))

    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_DIR / "crane.blend"))
    scene.render.filepath = str(OUT_DIR / "crane_raw.png")
    bpy.ops.render.render(write_still=True)


# ----------------------------------------------------------------------
# 2. STATION BELL ICON
# ----------------------------------------------------------------------
def build_station_bell():
    scene = reset_scene()
    setup_studio(scene, target=(0.06, 0.0, -0.02), azimuth_deg=-14.0, elevation_deg=6.0, ortho_scale=2.05)

    m_brass = make_mat("BrassBell", "#FFD238", metallic=0.58, roughness=0.19, specular=0.78)
    m_brass_dark = make_mat("BrassInside", "#7A3D0A", metallic=0.45, roughness=0.42)
    m_wood = make_mat("CrimsonWood", "#DF3B2C", metallic=0.04, roughness=0.22, specular=0.58)
    m_wave = make_mat("SoundWaveGold", "#FFE875", metallic=0.10, roughness=0.25, emission_strength=0.20)

    root = bpy.data.objects.new("BellRoot", None)
    bpy.context.collection.objects.link(root)

    bell_profile = [
        (0.00, 0.14),
        (0.24, 0.10),
        (0.32, -0.10),
        (0.42, -0.29),
        (0.49, -0.38),
        (0.56, -0.40),
        (0.58, -0.35),
        (0.53, -0.28),
        (0.44, -0.15),
        (0.39, 0.03),
        (0.36, 0.18),
        (0.38, 0.21),
        (0.34, 0.25),
        (0.26, 0.35),
        (0.14, 0.40),
        (0.00, 0.41),
    ]
    bell_obj = make_lathe("BellDome", bell_profile, m_brass, segs=52, parent=root)
    bell_obj.data.materials.append(m_brass_dark)
    for poly in bell_obj.data.polygons:
        c = poly.center
        if c.z < -0.355:
            continue
        r_xy = sqrt(c.x * c.x + c.y * c.y)
        if c.z < 0.12 and r_xy < (0.28 + (-c.z) * 0.48):
            poly.material_index = 1

    # Clapper swinging out visibly from the tipped mouth
    make_cylinder("ClapperStem", 0.040, 0.040, 0.42, m_brass_dark, segs=16,
                  loc=(0.06, 0.0, -0.24), rot_deg=(0, -14, 0), parent=root)
    make_sphere("ClapperBall", 0.145, m_brass, loc=(0.12, 0.0, -0.46), parent=root)

    # Brass ferrule + compact plump crimson wood handle + gold pommel
    ferrule_profile = [
        (0.00, 0.38), (0.15, 0.38), (0.16, 0.42), (0.11, 0.46), (0.11, 0.49), (0.00, 0.49)
    ]
    make_lathe("Ferrule", ferrule_profile, m_brass, segs=32, parent=root)

    handle_profile = [
        (0.00, 0.47), (0.095, 0.47), (0.092, 0.56), (0.130, 0.68),
        (0.145, 0.78), (0.120, 0.86), (0.060, 0.90), (0.00, 0.91)
    ]
    make_lathe("WoodHandle", handle_profile, m_wood, segs=32, parent=root)
    make_sphere("HandlePommel", 0.072, m_brass, scale=(1.0, 1.0, 0.8), loc=(0.0, 0.0, 0.91), parent=root)

    # Tip the bell mouth slightly toward the camera (-16 deg around X) + mid-ring tilt (-22 deg around Y)
    root.rotation_euler = (radians(-16.0), radians(-22.0), radians(0.0))

    # Chunky sound wave arcs beside lower-right rim
    for idx, (radius, thickness, angle_span, x_shift, z_shift) in enumerate((
        (0.24, 0.044, 68.0, 0.63, -0.30),
        (0.41, 0.040, 72.0, 0.68, -0.33),
    )):
        arc_pts = []
        steps = 14
        for k in range(steps + 1):
            t = (k / steps - 0.5) * radians(angle_span) - radians(12.0)
            pos = Vector((x_shift + cos(t) * radius * 0.55, -0.05, z_shift + sin(t) * radius))
            r = thickness * (0.65 + 0.35 * sin(pi * k / steps))
            arc_pts.append((pos, r))
        make_tube_profile(f"WaveArc_{idx}", arc_pts, m_wave, sides=16)

    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_DIR / "station_bell.blend"))
    scene.render.filepath = str(OUT_DIR / "station_bell_raw.png")
    bpy.ops.render.render(write_still=True)


# ----------------------------------------------------------------------
# 3. TREAT ICON (Clean Sculpted Cat-Treat Fish Biscuit + Paw + Sparkles)
# ----------------------------------------------------------------------
def make_clean_fish_body(name, mat_body, parent):
    """Smooth teardrop-ellipsoid fish body with zero jagged seams or sharp poles."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=44, v_segments=28, radius=1.0)
    # Sculpt unit sphere -> sleek plump fish torso (nose at +0.52, tail stem at -0.44)
    for v in bm.verts:
        nx, ny, nz = v.co.x, v.co.y, v.co.z
        # u from 0 (tail end nx=-1) to 1 (nose tip nx=+1)
        u = 0.5 * (nx + 1.0)
        # Taper softly toward tail (-X) while keeping nose (+X) rounded & cute
        if nx < 0.0:
            taper = 0.28 + 0.72 * ((1.0 + nx) ** 0.70)
        else:
            taper = 1.0 - 0.08 * (nx ** 2)
        x = nx * 0.50
        y = ny * 0.23 * taper
        z = nz * 0.34 * taper
        v.co = Vector((x, y, z))

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_body)
    obj.parent = parent
    set_smooth(obj, 80.0)
    return obj


def build_treat():
    scene = reset_scene()
    setup_studio(scene, target=(0.0, 0.0, 0.03), azimuth_deg=-12.0, elevation_deg=9.0, ortho_scale=2.05)

    m_salmon = make_mat("FishSalmon", "#FF783E", metallic=0.02, roughness=0.28, specular=0.55)
    m_cream = make_mat("FishCream", "#FFD88E", metallic=0.02, roughness=0.30, specular=0.50)
    m_coral_cheek = make_mat("FishCheek", "#FF5263", metallic=0.0, roughness=0.34, specular=0.40)
    m_navy = make_mat("FishNavy", "#0F1942", metallic=0.05, roughness=0.18, specular=0.80)
    m_sparkle = make_mat("SparkleGold", "#FFE862", metallic=0.15, roughness=0.20, emission_strength=0.25)

    root = bpy.data.objects.new("TreatRoot", None)
    bpy.context.collection.objects.link(root)

    # Smooth plump salmon-orange fish biscuit torso
    make_clean_fish_body("FishBody", m_salmon, root)

    # Chunky smooth forked tail fin
    for side in (1.0, -1.0):
        pts = []
        p0 = Vector((-0.38, 0.0, side * 0.015))
        p1 = Vector((-0.52, 0.0, side * 0.11))
        p2 = Vector((-0.68, 0.0, side * 0.24))
        p3 = Vector((-0.78, 0.0, side * 0.30))
        for k in range(14):
            t = k / 13.0
            rad = 0.065 + 0.052 * sin(pi * (t ** 0.7)) - 0.030 * t
            pts.append((cubic_bezier(p0, p1, p2, p3, t), max(0.038, rad)))
        make_tube_profile(f"TailLobe_{side:+.0f}", pts, m_cream, sides=22, parent=root)

    # Smooth curved crest dorsal fin (swept wave along Bezier, NOT an angular elbow)
    dorsal_pts = []
    dp0 = Vector((0.18, 0.0, 0.24))
    dp1 = Vector((0.12, 0.0, 0.45))
    dp2 = Vector((-0.04, 0.0, 0.48))
    dp3 = Vector((-0.24, 0.0, 0.26))
    for k in range(18):
        t = k / 17.0
        rad = 0.048 + 0.036 * sin(pi * t)
        dorsal_pts.append((cubic_bezier(dp0, dp1, dp2, dp3, t), rad))
    make_tube_profile("DorsalFin", dorsal_pts, m_cream, sides=20, parent=root)

    # Small lower belly fin tucked neatly below center-front (well clear of paw print!)
    make_sphere("BellyFin", 0.11, m_cream, scale=(1.1, 0.42, 0.72),
                loc=(0.08, -0.05, -0.31), rot_deg=(0, -25, 0), parent=root)

    # Cute eye + glint + blush cheek near the head (+X)
    for side_y in (-1.0, 1.0):
        make_sphere(f"Eye_{side_y:+.0f}", 0.062, m_navy, scale=(1.0, 0.55, 1.05),
                    loc=(0.30, side_y * 0.165, 0.095), parent=root)
        make_sphere(f"EyeGlint_{side_y:+.0f}", 0.020, m_cream,
                    loc=(0.318, side_y * 0.195, 0.118), parent=root)
    make_sphere("BlushCheek", 0.050, m_coral_cheek, scale=(1.1, 0.35, 0.75),
                loc=(0.24, -0.192, -0.025), parent=root)

    # Raised embossed paw print cleanly centered on the flank (far from fins)
    make_sphere("PawPad", 0.068, m_cream, scale=(1.05, 0.32, 0.85), loc=(-0.03, -0.222, -0.01), parent=root)
    for tx, tz in ((-0.085, 0.072), (-0.03, 0.094), (0.025, 0.072)):
        make_sphere(f"PawToe_{tx:.3f}", 0.026, m_cream, scale=(1.0, 0.34, 1.0), loc=(tx, -0.220, tz), parent=root)

    # Playful diagonal tilt
    root.rotation_euler = (radians(-4.0), radians(-22.0), radians(6.0))

    # Two crisp golden 4-point sparkles
    make_sparkle("SparkleA", 0.15, 0.040, m_sparkle, loc=(-0.50, -0.10, 0.50), rot_deg=(0, 8, 0))
    make_sparkle("SparkleB", 0.10, 0.028, m_sparkle, loc=(0.54, -0.12, -0.40), rot_deg=(0, -10, 0))

    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_DIR / "treat.blend"))
    scene.render.filepath = str(OUT_DIR / "treat_raw.png")
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_crane()
    build_station_bell()
    build_treat()
    print("DONE rendering 3 booster icons to", OUT_DIR)

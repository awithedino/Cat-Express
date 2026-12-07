"""Build the continuous Cat Express mountain and its fit previews."""
import json
from math import cos, exp, pi, radians, sin
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from terrain_common import HERE, SLOTS, make_mesh, render_views, reset_scene, write_asset


FIELD = -0.07
TERRACE = 0.80
SHELL_LIFT = 0.07
STAGE_X, STAGE_Y = 195.2, 361.5
LOOP_WIDTH = 330.0
LOOP_CENTRE = 90.0
YARD_TOP = 280.0
MARGIN = 0.25
MAT = (-1.65, 2.007, 1.65, 3.423)
ROUND2_SHELF = (-1.78, 2.76, 1.767, 3.440)
SHELF = (-2.10, 3.50, 1.767, 3.850)
HOUSE = (2.74, 2.45, 3.24, 2.95)
WIDE_HALF_WIDTH = 4.20
LEVELS = HERE.parents[2] / "Assets" / "CatExpress" / "Data" / "Levels"
# Mountain-only blend bands for the curved foot (PlateauSettings mixes the matching game colours). TunnelDark stays last.
SLOTS["Verge"] = tuple((a + b) / 2 for a, b in zip(SLOTS["Grass"], SLOTS["Foot"]))
SLOTS["Scree"] = tuple((a + b) / 2 for a, b in zip(SLOTS["Foot"], SLOTS["Rock"]))
SLOTS["TunnelDark"] = SLOTS.pop("TunnelDark")
ART = [
    # Z, height, core left/right, side run, depth relief, height relief, incoming slot.
    (1.045, FIELD, -1.86, 2.75, .74, .00, .000, "Grass"),
    # The foot bends up out of the field on an ease-in curve before the rock face.
    (1.117, -.058, -1.86, 2.75, .73, .01, .001, "Grass"),
    (1.189, -.022, -1.86, 2.75, .72, .04, .008, "Grass"),
    (1.261,  .038, -1.87, 2.75, .70, .07, .018, "Verge"),
    (1.333,  .122, -1.87, 2.75, .67, .09, .030, "Foot"),
    (1.405,  .230, -1.87, 2.75, .63, .11, .043, "Scree"),
    (1.432,  .430, -1.87, 2.75, .61, .12, .052, "Rock"),
    (1.460,  .650, -1.87, 2.75, .59, .13, .059, "Rock"),
    (1.530,  .752, -1.85, 2.75, .57, .10, .043, "Rock"),
    (1.615,  .801, -1.83, 2.75, .54, .09, .024, "Rock"),
    (1.682,  .801, -1.81, 2.75, .51, .05, .008, "Lip"),
    (1.727,  .800, -1.79, 2.76, .50, .02, .003, "Lip"),
    (ROUND2_SHELF[2], TERRACE, *ROUND2_SHELF[:2], .49, .00, .000, "Grass"),
    (2.130, TERRACE, *ROUND2_SHELF[:2], .48, .00, .000, "Grass"),
    (2.600, TERRACE, *ROUND2_SHELF[:2], .45, .00, .000, "Grass"),
    (3.090, TERRACE, *ROUND2_SHELF[:2], .49, .00, .000, "Grass"),
    (ROUND2_SHELF[3], TERRACE, *ROUND2_SHELF[:2], .51, .00, .000, "Grass"),
    (3.474, .820, -1.79, 2.70, .51, .00, .010, "Grass"),
    (3.522, .925, -1.83, 2.61, .53, .03, .033, "Verge"),
    (3.600, 1.143, -1.86, 2.46, .54, .06, .064, "Foot"),
    (3.675, 1.409, -1.89, 2.26, .54, .07, .080, "Scree"),
    (3.760, 1.563, -1.92, 2.09, .53, .09, .087, "Rock"),
    (3.884, 1.781, -1.94, 1.99, .50, .11, .082, "Rock"),
    (4.008, 1.963, -1.92, 1.93, .47, .12, .077, "Rock"),
    (4.160, 2.171, -1.87, 1.87, .45, .13, .060, "Rock"),
    (4.294, 2.197, -1.80, 1.78, .44, .12, .042, "Rock"),
    (4.408, 2.216, -1.75, 1.71, .43, .10, .025, "Lip"),
    (4.516, 2.240, -1.70, 1.64, .41, .07, .017, "Lip"),
    (4.687, 2.280, -1.58, 1.56, .40, .05, .021, "Grass"),
    (4.915, 2.486, -1.41, 1.47, .36, .07, .041, "Rock"),
    (5.180, 2.690, -1.20, 1.31, .34, .10, .053, "Rock"),
    (5.445, 2.887, -1.04, 1.07, .32, .12, .046, "Rock"),
    (5.691, 3.050, -.87, .85, .31, .09, .034, "Rock"),
    (5.900, 3.111, -.79, .64, .29, .06, .025, "Lip"),
    (6.070, 3.164, -.73, .53, .28, .05, .022, "Lip"),
    (6.230, 3.190, -.68, .43, .29, .03, .009, "Grass"),
    (6.420, 3.140, -.71, .48, .36, .04, .014, "Grass"),
    (6.675, 2.894, -.85, .65, .46, .06, .024, "Grass"),
    (6.969, 2.549, -1.00, .88, .55, .08, .028, "Grass"),
    (7.323, 1.988, -1.23, 1.13, .64, .07, .026, "Grass"),
    (7.655, 1.381, -1.44, 1.38, .69, .07, .022, "Grass"),
    (7.960,  .763, -1.58, 1.55, .73, .04, .014, "Grass"),
    (8.229,  .271, -1.63, 1.64, .75, .02, .008, "Grass"),
    (8.412,  .022, -1.58, 1.63, .70, .01, .003, "Grass"),
    (8.510, FIELD, -1.51, 1.56, .64, .00, .000, "Grass"),
]

# The first stations behind the new shelf climb quickly enough to bury the shallowest shell rear.
# The rest of the rear mountain uses its original profile and phase at a fixed depth offset.
BACK_RISE = {
    3.474: (3.872, .822, -2.11, 3.43, .00),
    3.522: (3.905, .978, -2.12, 3.32, .02),
    3.600: (3.955, 1.249, -2.13, 3.17, .03),
    3.675: (4.019, 1.544, -2.12, 3.00, .04),
    3.760: (4.105, 1.688, -2.08, 2.83, .07),
    3.884: (4.234, 1.865, -2.02, 2.61, .09),
    4.008: (4.381, 2.077, -1.99, 2.37, .10),
    4.160: (4.540, 2.301, -1.91, 2.16, .11),
    4.294: (4.704, 2.331, -1.82, 1.95, .10),
    4.408: (4.818, 2.333, -1.75, 1.80, .09),
    4.516: (4.926, 2.321, -1.70, 1.69, .06),
}


def terrace_profile():
    """Retain the original lower face and weld the larger flat to its front ring."""
    for row in ART:
        z, high, left, right, side_run, depth_wave, height_wave, slot = row
        if z <= SHELF[2]:
            yield row, 0
            continue
        if z <= ROUND2_SHELF[3]:
            continue
        new_z, high, left, right, depth_wave = BACK_RISE.get(
            z, (z + SHELF[3] - ROUND2_SHELF[3], high, left, right, depth_wave)
        )
        yield (z, high, left, right, side_run, depth_wave, height_wave, slot), new_z - z


def mountain_profile():
    for row, shift in terrace_profile():
        yield row, shift
        if row[0] == SHELF[2]:
            # Widen just behind the preserved front edge so its lip and tunnel foot keep their geometry.
            for z, left, right, side in (
                (1.803, -1.86, 2.945, .49),
                (1.836, -2.01, 3.28, .49),
                (1.875, *SHELF[:2], .49),
                (2.130, *SHELF[:2], .48),
                (2.700, *SHELF[:2], .45),
                (3.090, *SHELF[:2], .49),
                (SHELF[3], *SHELF[:2], .51),
            ):
                yield (z, TERRACE, left, right, side, 0, 0, "Grass"), 0


def smooth(t):
    t = min(1, max(0, t))
    return t * t * (3 - 2 * t)


def ridge(x, phase):
    # Three broad folds for each face, with a smaller offset on their shoulders.
    return 0.63 * sin(x * 4.3 + phase) + 0.25 * sin(x * 8.6 - phase) + 0.12 * cos(x * 13.1 + 0.7)


def buttress(x, upper):
    shoulders = ((-1.55, .58, .95), (-.23, .77, .78), (1.27, .62, 1.0)) if upper else (
        (-1.42, .68, .94), (.08, .77, .70), (1.56, .62, 1.0)
    )
    return sum(strength * smooth(1 - abs(x - center) / width) for center, width, strength in shoulders)


def section_point(z, high, x, edge, depth_wave, height_wave):
    phase = 0.25 if z < SHELF[2] else z * 0.54 + 1.2
    relief = ridge(x, phase)
    spur = buttress(x, upper=z >= ROUND2_SHELF[3])
    depth = z + depth_wave * (.27 * relief + .12 * sin(x * 2.0 - phase))
    depth -= depth_wave * .83 * spur
    depth -= .20 * edge * edge * (1 - smooth((z - 1.40) / .36))
    mass = high + height_wave * (.47 + .53 * relief + .94 * spur)
    return x, depth, FIELD + (mass - FIELD) * (1 - smooth(edge))


def flank_point(z, high, side, side_run, boundary, depth_wave, height_wave, step, steps):
    old_edge = .40
    old_run = side_run * (1 + .10 * sin(z * 2.9 + (2.6 if side > 0 else 0)))
    if step <= 4:
        edge = step / 10
        return section_point(z, high, boundary + side * old_run * edge, edge, depth_wave, height_wave)

    anchor, anchor_z, anchor_y = section_point(
        z, high, boundary + side * old_run * old_edge, old_edge, depth_wave, height_wave
    )
    outer = 5.18 + .26 * sin(z * 1.18 + .8) + .12 * sin(z * 2.35)
    spread = (step - 4) / (steps - 4)
    distance = (outer - abs(anchor)) * spread
    x = anchor + side * distance
    outward = abs(x)
    approach = smooth(distance / (4.12 - abs(anchor)))
    toe = z - .20 * (1 - smooth((z - 1.40) / .36))
    shoulder_wave = sin(2.8 * x + .73 * z) + .35 * sin(5.5 * x - .83 * z)
    depth = anchor_z + (toe - anchor_z) * approach
    depth += depth_wave * .38 * shoulder_wave * approach * (1 - spread)

    # Match the old shoulder grade at the join, then round the new shoulder into a distant foot.
    join_run = .36 * (1 - smooth(old_edge)) * old_run / (6 * old_edge * (1 - old_edge))
    shoulder = (anchor_y - FIELD) * (.64 + .36 * exp(-distance / join_run))
    shoulder += (high - FIELD) * .10 * shoulder_wave * smooth(distance / .60)
    end_fade = 1 - smooth((outward - 4.30) / (outer - 4.30))
    return x, depth, FIELD + max(0, shoulder) * end_fade


def build():
    vertices, faces, slots, rings = [], [], [], []
    core_steps, side_steps = 48, 24
    samples = core_steps + side_steps * 2
    for (z, high, left, right, side_run, depth_wave, height_wave, slot), shift in mountain_profile():
        ring = []
        for i in range(samples + 1):
            if i < side_steps:
                point = flank_point(z, high, -1, side_run, left, depth_wave, height_wave,
                                    side_steps - i, side_steps)
            elif i > side_steps + core_steps:
                point = flank_point(z, high, 1, side_run, right, depth_wave, height_wave,
                                    i - side_steps - core_steps, side_steps)
            else:
                x = left + (right - left) * (i - side_steps) / core_steps
                point = section_point(z, high, x, 0, depth_wave, height_wave)
            ring.append(len(vertices))
            vertices.append((point[0], point[1] + shift, point[2]))
        if rings:
            prev = rings[-1]
            for i in range(samples):
                faces.append((prev[i], prev[i + 1], ring[i + 1], ring[i]))
                edge_faces = min(i, samples - 1 - i)
                slots.append("Foot" if edge_faces < 3 and slot in ("Rock", "Scree") else slot)
        rings.append(ring)

    # Close the volume just under the field so the feathered ground edge cannot overlap its underside.
    outline = rings[0] + [r[-1] for r in rings[1:]] + list(reversed(rings[-1][:-1]))
    outline += [r[0] for r in reversed(rings[1:-1])]
    skin_count = len(vertices)
    vertices.extend((x, depth, FIELD - .015) for x, depth, _ in vertices[:skin_count])
    skin_faces = list(faces)
    for face in skin_faces:
        faces.append(tuple(v + skin_count for v in reversed(face)))
        slots.append("Grass")
    for a, b in zip(outline, outline[1:] + outline[:1]):
        faces.append((b, a, a + skin_count, b + skin_count))
        slots.append("Grass")
    obj = make_mesh("Mountain", vertices, faces, slots)
    obj.data.materials.pop(index=obj.data.materials.find("TunnelDark"))
    return obj


def placements():
    # ReferenceLayout sizing and the BoardView paired placement ratios, in stage units.
    stage_width, stage_height = 390.3999938964844, 723.0
    top = .31 * stage_height
    mat_pad = min(34.0, top * .14)

    def provisional(car):
        track = .75 * car
        radius = (top - mat_pad * .55 - track / 2 - (2 + car * 1.45 * (320 / 360) * .83 + car * .6)) / 2
        house_width = 2 * car * (480 / 345)
        house_left = stage_width - .68 * house_width
        x0 = 8 + mat_pad * .45 + track / 2 + radius
        x1 = house_left - car * .45 - radius - track / 2
        return 2 * (x1 - x0) + 2 * pi * radius, x0 - radius, x1 + radius, house_left + .16 * house_width

    playlist = json.loads((LEVELS / "Playlist.json").read_text(encoding="utf-8-sig"))
    for entry in playlist["levels"]:
        level_id = entry["id"]
        level = json.loads((LEVELS / f"{level_id}.json").read_text(encoding="utf-8-sig"))
        width, height = level["grid"]["w"], level["grid"]["h"]
        cap, engine = level["rules"]["cap"] + 2, level["rules"].get("engineCells", 1)
        best = [0.0] * (cap + 1)
        for train in level["trains"]:
            length = len(train["cells"])
            load = max(0, length - engine)
            for budget in range(cap, load - 1, -1):
                best[budget] = max(best[budget], best[budget - load] + length + 1.6)
        physical = max(best) + 1
        cs = min((stage_height - 6 - top) / (height + 2.3), (stage_width - 4) / (width + 1.36), 60)
        car = 30.0
        for _ in range(5):
            car = max(16.0, min(cs * .8, provisional(car)[0] * .92 / physical))
        _, left, right, home = provisional(car)
        scale = LOOP_WIDTH / (right - left)
        x_yard = ((width - 1.04 + .04 / width) * cs) / 2
        width_yard = min(cs * 1.05, 2 * x_yard * .95) * 1.30 * .01
        z_yard = (STAGE_Y - YARD_TOP + cs * .35) * .01
        width_loop = car * 1.65 * .95 * scale * .01
        yield level_id, (
            x_yard * .01, z_yard, width_yard, cs * (.84 * .65 + .70) * .80 * .01, .85 * width_yard
        ), (
            LOOP_WIDTH * (0.5 - 1 / 7) * .01, (STAGE_Y - LOOP_CENTRE + 2 * LOOP_WIDTH / 7) * .01,
            width_loop, car * (.84 * .65 + .70) * scale * .01, 1.17 * width_loop
        ), (
            (home - (left + right) / 2) * scale * .01, car * 1.8 * scale * .005
        )


def check_fit(obj):
    data = obj.data
    tree = BVHTree.FromPolygons([v.co for v in data.vertices], [p.vertices[:] for p in data.polygons])

    def surface(x, z):
        pos, _, _, _ = tree.ray_cast(Vector((x, z, 5)), Vector((0, 0, -1)))
        return pos.z if pos is not None else FIELD

    xmin, zmin, xmax, zmax = MAT
    for x in (xmin - MARGIN, xmin, 0, xmax, xmax + MARGIN):
        for z in (1.875, zmin, zmax, zmax + MARGIN):
            if abs(surface(x, z) - TERRACE) > .001:
                raise ValueError(f"Terrace is not flat across its required rail margin at {x}, {z}")
    for x in (SHELF[0] + .0001, SHELF[1] - .0001, HOUSE[0], HOUSE[2]):
        for z in (1.8751, HOUSE[1], HOUSE[3], SHELF[3] - .0001):
            if abs(surface(x, z) - TERRACE) > .001:
                raise ValueError(f"Terrace or depot corner is not flat at {x}, {z}")

    smallest_cover = [float("inf"), float("inf")]
    checked = 0
    first = None
    for level_id, yard, loop, (house, half_house) in placements():
        checked += 1
        if first is None:
            first = yard, loop
        for x in (house - half_house, house + half_house):
            if abs(surface(x, 2.595) - TERRACE) > .001:
                raise ValueError(f"{level_id}: insufficient flat depot shelf at X={x:.3f}")
        for i, (portal, base) in enumerate(zip((yard, loop), (FIELD, TERRACE), strict=True)):
            center, mouth, width, depth, roof = portal
            for side in (-1, 1):
                for sample in (-.5, -.25, 0, .25, .5):
                    x = side * center + width * sample
                    if surface(x, mouth) > base + .002:
                        raise ValueError(f"{level_id}: face intrudes past mouth {i}, X={x:.3f}")
                    cover = surface(x, mouth + depth) - (base + SHELL_LIFT + roof)
                    smallest_cover[i] = min(smallest_cover[i], cover)
                    if cover < .10 - .002:
                        raise ValueError(f"{level_id}: rear roof cover {cover:.3f} at mouth {i}, X={x:.3f}")
    if checked == 0:
        raise ValueError("No playlist levels to check.")
    print(f"Mountain terrace Y={TERRACE:.3f}; {checked} levels, minimum sampled rear cover "
          f"yard={smallest_cover[0]:.3f}, loop={smallest_cover[1]:.3f}", flush=True)
    return first


def check_wide_cover(obj):
    mesh = obj.data
    tree = BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices[:] for p in mesh.polygons])
    back = 8.50 + SHELF[3] - ROUND2_SHELF[3]
    for x in (-WIDE_HALF_WIDTH, WIDE_HALF_WIDTH):
        for step in range(155):
            z = .85 + (back - .85) * step / 154
            point, _, _, _ = tree.ray_cast(Vector((x, z, 5)), Vector((0, 0, -1)))
            if point is None or (1.40 <= z <= 7.9 and point.z < FIELD + .10):
                raise ValueError(f"Tablet edge has no raised mountain at X={x:.2f}, Z={z:.3f}")

    rock_slot = mesh.materials.find("Rock")
    for step in range(85):
        x = -WIDE_HALF_WIDTH + 2 * WIDE_HALF_WIDTH * step / 84
        for depth_step in range(38):
            z = 1.12 + .52 * depth_step / 37
            _, _, face, _ = tree.ray_cast(Vector((x, z, 5)), Vector((0, 0, -1)))
            if face is not None and mesh.polygons[face].material_index == rock_slot:
                break
        else:
            raise ValueError(f"Lower rock band has a gap at X={x:.2f}")
    print(f"Mountain tablet coverage: both ±4.2 edges at Z=.85..{back:.2f}; lower rock band spans the full width.",
          flush=True)


def overlay_material(name, color):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    output = nodes.get("Material Output")
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*color, 1)
    mat.node_tree.links.new(emission.outputs[0], output.inputs["Surface"])
    return mat


def render_plan(first):
    mat = overlay_material("Mat outline", (.015, .044, .062))
    yard = overlay_material("Lower mouth range", (.53, .101, .045))
    loop = overlay_material("Upper mouth range", (.035, .22, .51))
    dot = overlay_material("Level one centers", (.80, .77, .55))
    screen = overlay_material("Wide screen outline", (.78, .92, 1.0))
    shelf_material = overlay_material("Flat terrace outline", (.09, .28, .10))
    depot = overlay_material("House footprint", (.30, .09, .04))
    overlay_y = 3.5

    def path(name, points, ink, width=.014, closed=True):
        data = bpy.data.curves.new(name, "CURVE")
        data.dimensions = "3D"
        data.bevel_depth = width
        data.bevel_resolution = 2
        spline = data.splines.new("POLY")
        spline.points.add(len(points) - 1)
        for point, (x, z) in zip(spline.points, points, strict=True):
            point.co = (x, z, overlay_y, 1)
        spline.use_cyclic_u = closed
        obj = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(obj)
        data.materials.append(ink)

    def rect(name, x0, z0, x1, z1, ink):
        path(name, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], ink)

    def label(name, x, z, ink, size=.145, center=False):
        data = bpy.data.curves.new(name, "FONT")
        data.body = name
        data.size = size
        data.align_x = "CENTER" if center else "LEFT"
        obj = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(obj)
        obj.location = (x, z, overlay_y + .025)
        data.materials.append(ink)

    def stage(x, y):
        return (x - STAGE_X) * .01, (STAGE_Y - y) * .01

    def stage_ranges(name, min_x, max_x, min_y, max_y, ink):
        for x0, x1 in ((min_x, max_x), (2 * STAGE_X - max_x, 2 * STAGE_X - min_x)):
            a, b = stage(x0, max_y), stage(x1, min_y)
            rect(name, *a, *b, ink)

    stage_ranges("Lower mouth positions", 64.8, 136.0, 259, 262, yard)
    for sign in (-1, 1):
        x = sign * 1.49
        rect("Upper mouth range", x - .02, 3.23, x + .02, 3.65, loop)
    rect("Station loop mat", *MAT, mat)
    path("Actual flat terrace outline", [
        (ROUND2_SHELF[0], SHELF[2]), (ROUND2_SHELF[1], SHELF[2]), (2.945, 1.803),
        (3.28, 1.836), (SHELF[1], 1.875), (SHELF[1], SHELF[3]),
        (SHELF[0], SHELF[3]), (SHELF[0], 1.875), (-2.01, 1.836), (-1.86, 1.803)
    ], shelf_material)
    rect("House footprint", *HOUSE, depot)
    rect("Tablet width", -WIDE_HALF_WIDTH, .85, WIDE_HALF_WIDTH,
         8.50 + SHELF[3] - ROUND2_SHELF[3], screen)
    label("LOOP MAT  x ±1.65  /  z 2.007–3.423", 0, 2.55, mat, .125, center=True)
    label("HOUSE", 2.99, 2.66, depot, .105, center=True)
    label("LOWER MOUTHS  stage x 64.8–136 + mirror  /  y 259–262", 0, .61, yard, .125, center=True)
    label("UPPER MOUTHS  x ±1.49  /  z 3.23–3.65", 0, 3.99, loop, .129, center=True)
    label("TERRACE  Y +0.800", 2.29, 3.61, shelf_material, .100)
    for pair in first:
        for sign in (-1, 1):
            center, z = sign * pair[0], pair[1]
            points = [(center + .036 * cos(i * pi / 12), z + .036 * sin(i * pi / 12)) for i in range(24)]
            path("Computed level 1 mouth center", points, dot, width=.009)
    label("Gold circles: level 1 centers derived from current placement code", 0, .36, mat, .122, center=True)
    label("330 PX LOOP  /  TABLET OUTLINE X −4.2 TO +4.2", 0, 9.12, screen, .185, center=True)
    scene = bpy.context.scene
    scene.camera.location = (0, 4.86, 15)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = 9.72
    scene.render.resolution_x, scene.render.resolution_y = 1260, 1040
    scene.render.filepath = str(HERE / "renders" / "Mountain_top_fit.png")
    bpy.ops.render.render(write_still=True)


def render_tablet():
    scene = bpy.context.scene
    camera = scene.camera
    center = Vector((0, .80, 0))
    pitch = radians(58)
    camera.location = center + Vector((0, -cos(pitch), sin(pitch))) * 12
    camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 2 * WIDE_HALF_WIDTH / .75
    scene.render.resolution_x, scene.render.resolution_y = 720, 960
    scene.render.filepath = str(HERE / "renders" / "Mountain_tablet.png")
    bpy.ops.render.render(write_still=True)


reset_scene()
mountain = build()
level_one = check_fit(mountain)
check_wide_cover(mountain)
write_asset(mountain, correct_unity_x=True)
if "--export-only" not in sys.argv:
    render_views("Mountain", (0, 4.75, 0.7), 10.6, floor_height=FIELD, game_center=(0, 0, 0))
    render_tablet()
    render_plan(level_one)

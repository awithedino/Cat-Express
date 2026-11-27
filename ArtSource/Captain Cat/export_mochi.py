"""Export Mochi with Blender 5.3. From the project root (PowerShell):
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' -b 'ArtSource/Captain Cat/Mochi.blend' --offline-mode --python-exit-code 1 -P 'ArtSource/Captain Cat/export_mochi.py'

Repeat in a fresh process with -- --verify to re-import and verify the FBX.
The source blend is never saved.
"""

import hashlib
import json
from pathlib import Path
import sys

import bpy
from bpy_extras.io_utils import axis_conversion
from io_scene_fbx import export_fbx_bin, parse_fbx
from mathutils import Vector


HERE = Path(__file__).resolve().parent
OUTPUT = HERE / "export"
RIG = "Captain Cat Rig"
BODY = "Captain Cat | Body, head and ears"
HAT = "Captain hat | Tilt"
POPPER = "Paper popper | held in right paw"
ATLAS = "Mochi | expression and speech atlas"
CHANNELS = ("Popper", "Expression", "Burst time")
FEET = ("Leg.L", "Leg.R")
GUIDE = "Guide - Talk and point up-right"
ACTIONS = {
    GUIDE: 125,
    "Guide - Talk and point down-right": 125,
    "Win - Paper popper": 138,
    "Lose - Sit and cry": 156,
    "Revive - Cover mouth": 120,
    "Toast - Proud hands on hips": 108,
}
FBX_BASIS = axis_conversion(to_forward="-Z", to_up="Y").to_4x4()


def check(condition, message):
    if not condition:
        raise RuntimeError(message)


def channelbag(action):
    return action.layers[0].strips[0].channelbag(action.slots[0])


def set_action(rig, action):
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]


def hierarchy(objects):
    return {
        obj.name: (obj.type, obj.parent.name if obj.parent else None, obj.parent_bone)
        for obj in objects
    }


def positions(scene, name):
    graph = bpy.context.evaluated_depsgraph_get()
    obj = scene.objects[name].evaluated_get(graph)
    return [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]


def mesh_bounds(scene, name):
    points = positions(scene, name)
    return [
        (min(vertex[axis] for vertex in points), max(vertex[axis] for vertex in points))
        for axis in range(3)
    ]


def source_setup():
    check(Path(bpy.data.filepath).resolve() == HERE / "Mochi.blend", "Open Mochi.blend first.")
    scene = bpy.context.scene
    rig = scene.objects[RIG]
    popper = scene.objects[POPPER]
    if bpy.context.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    check(len(rig.data.bones) == 31, "Expected 31 original bones.")
    check({action.name for action in bpy.data.actions} == set(ACTIONS), "Unexpected action list.")
    check(scene.render.fps / scene.render.fps_base == 30, "Expected 30 fps.")
    check(scene.unit_settings.scale_length == 1, "Expected metres in the source.")

    # Keep only the Mochi hierarchy. Confetti is driven but is outside the export.
    objects = [rig] + [
        obj for obj in rig.children_recursive
        if not obj.name.startswith("Confetti ")
    ]
    for obj in list(scene.objects):
        if obj not in objects:
            bpy.data.objects.remove(obj, do_unlink=True)

    constraints = [(bone, constraint) for bone in rig.pose.bones for constraint in bone.constraints]
    check(len(constraints) == 4, "Expected four IK constraints.")
    for bone, constraint in constraints:
        check(constraint.type == "IK" and constraint.influence == 0, "Unexpected active constraint.")
        rig.driver_remove(constraint.path_from_id("influence"))
        bone.constraints.remove(constraint)
    check(not rig.animation_data.drivers, "Unexpected rig drivers.")
    check(
        {(curve.data_path, curve.array_index) for curve in popper.animation_data.drivers}
        == {("scale", axis) for axis in range(3)},
        "Unexpected popper drivers.",
    )
    popper.animation_data_clear()
    popper.scale = (1, 1, 1)

    bpy.ops.object.select_all(action="DESELECT")
    crossbar = scene.objects["Badge crossbar"]
    crossbar.select_set(True)
    bpy.context.view_layer.objects.active = crossbar
    bpy.ops.object.convert(target="MESH")
    objects = [rig, *rig.children_recursive]
    check(scene.objects["Badge crossbar"].type == "MESH", "Badge crossbar conversion failed.")

    rig.animation_data.use_nla = False
    for track in list(rig.animation_data.nla_tracks):
        rig.animation_data.nla_tracks.remove(track)

    set_action(rig, bpy.data.actions[GUIDE])
    scene.frame_set(1)
    floor = min(min(vertex.z for vertex in positions(scene, name)) for name in FEET)
    # Bring the neutral soles down from the removed plinth to ground height.
    rig.location.z -= floor
    bpy.context.view_layer.update()
    return scene, rig, objects, floor


def inspect_atlas(scene):
    atlas = bpy.data.images[ATLAS]
    packed, = atlas.packed_files
    data = packed.packed_file.data
    check(atlas.size[:] == (7680, 640), "Unexpected face atlas dimensions.")
    check(data[:8] == b"\x89PNG\r\n\x1a\n", "Expected a packed PNG atlas.")
    material = scene.objects[BODY].data.materials[0]
    tree = material.node_tree
    links = {
        (link.from_node.name, link.from_socket.name, link.to_node.name, link.to_socket.name)
        for link in tree.links
    }
    expected_links = {
        ("UV Map", "UV", "Separate XYZ.001", "Vector"),
        ("UV Map.001", "UV", "Separate XYZ", "Vector"),
        ("Separate XYZ.001", "X", "Math", "Value"),
        ("Value", "Value", "Math", "Value"),
        ("Math", "Value", "Math.001", "Value"),
        ("Math.001", "Value", "Combine XYZ", "X"),
        ("Separate XYZ.001", "Y", "Combine XYZ", "Y"),
        ("Combine XYZ", "Vector", "Image Texture", "Vector"),
        ("Separate XYZ", "X", "Mix (Legacy)", "Factor"),
        ("Image Texture", "Color", "Mix (Legacy)", "Color2"),
        ("Mix (Legacy)", "Color", "Principled BSDF", "Base Color"),
    }
    check(expected_links <= links, "Unexpected face atlas shader wiring.")
    nodes = tree.nodes
    check(nodes["UV Map"].uv_map == "Face paint", "Unexpected paint UV.")
    check(nodes["UV Map.001"].uv_map == "Face mask", "Unexpected mask UV.")
    check(nodes["Math"].operation == "ADD", "Expected expression to offset U.")
    multiplier = nodes["Math.001"]
    check(multiplier.operation == "MULTIPLY" and abs(multiplier.inputs[1].default_value - 1/12) < 1e-7,
          "Expected 12 atlas cells.")
    check(nodes["Image Texture"].image == atlas, "Unexpected face texture.")
    driver, = tree.animation_data.drivers
    variable, = driver.driver.variables
    check(variable.targets[0].data_path == '["Expression"]', "Unexpected face expression driver.")
    return data


def sample_parameters(scene, rig):
    result = {}
    for name, end in ACTIONS.items():
        action = bpy.data.actions[name]
        check(tuple(action.frame_range) == (1, end), f"Unexpected frame range for {name}.")
        set_action(rig, action)
        frames = []
        for frame in range(1, end + 1):
            scene.frame_set(frame)
            evaluated = rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
            values = [evaluated[channel] for channel in CHANNELS]
            check(0 <= values[0] <= 1 and 0 <= values[1] <= 11, f"Invalid parameters at {name} {frame}.")
            frames.append(dict(zip(("frame", *CHANNELS), (frame, *values))))
        result[name] = frames
    check(result[GUIDE][11]["Expression"] == 8, "Expected expression 8 at action frame 12.")
    return result


def prepare_bones(rig, objects, values):
    # Rebase the armature data so ordinary FBX space conversion cancels the
    # armature object's rotation. Bone-local channels and skinning stay intact.
    rig.animation_data.action = None
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    root = rig.data.edit_bones["Root"]
    params = rig.data.edit_bones.new("Params")
    params.head = root.head
    params.tail = root.head + Vector((0, 0.1, 0))
    params.parent = root
    params.use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")

    basis = FBX_BASIS
    rig.data.transform(basis)
    rig.matrix_world = rig.matrix_world @ basis.inverted()
    for obj in objects:
        if obj.parent == rig and obj.parent_type == "OBJECT":
            obj.matrix_parent_inverse = basis @ obj.matrix_parent_inverse

    for name, frames in values.items():
        action = bpy.data.actions[name]
        bag = channelbag(action)
        for axis, channel in enumerate(CHANNELS):
            curve = bag.fcurves.new('pose.bones["Params"].location', index=axis, group_name="Params")
            curve.keyframe_points.add(len(frames))
            curve.keyframe_points.foreach_set("co", [
                component for row in frames for component in (row["frame"], row[channel])
            ])
            for point in curve.keyframe_points:
                point.interpolation = "LINEAR"
            curve.update()


def export_fbx(scene, rig, objects):
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    set_action(rig, bpy.data.actions[GUIDE])
    scene.frame_set(1)

    # The bundled exporter otherwise names All Actions takes "object|action".
    # Only override that label for this rig's action stacks.
    original_name = export_fbx_bin.get_blenderID_name

    def take_name(value):
        if isinstance(value, tuple) and len(value) == 2 and value[0] == rig:
            return value[1].name
        return original_name(value)

    # Blender normally exports the skinned meshes as FBX root nodes. Keep
    # their existing rig parent and write their Model transforms in parent
    # space. The skin and its world-space bind matrices are left intact.
    original_scene_data = export_fbx_bin.fbx_data_from_scene
    original_model = export_fbx_bin.fbx_data_object_elements
    original_skeleton = export_fbx_bin.fbx_skeleton_from_armature

    def skeleton_without_params_clusters(scene, settings, armature, all_objects, meshes,
                                         bones, skins, empties, armature_parents):
        original_skeleton(scene, settings, armature, all_objects, meshes,
                          bones, skins, empties, armature_parents)
        for _, _, clusters in skins[armature].values():
            # Keep Params as an animated limb node without skin clusters.
            for bone in tuple(clusters):
                if bone.name == "Params":
                    del clusters[bone]

    def scene_data_with_parents(*args):
        data = original_scene_data(*args)
        parents = {
            obj.fbx_uuid: obj.parent.fbx_uuid
            for obj in data.objects if obj.parented_to_armature
        }
        for index, (kind, child, parent, prop) in enumerate(data.connections):
            if kind == b"OO" and parent == 0 and child in parents:
                data.connections[index] = (kind, child, parents[child], prop)
        return data

    def model_in_parent_space(root, obj, data):
        skinned = obj.parented_to_armature
        obj.parented_to_armature = False
        try:
            original_model(root, obj, data)
        finally:
            obj.parented_to_armature = skinned

    export_fbx_bin.get_blenderID_name = take_name
    export_fbx_bin.fbx_data_from_scene = scene_data_with_parents
    export_fbx_bin.fbx_data_object_elements = model_in_parent_space
    export_fbx_bin.fbx_skeleton_from_armature = skeleton_without_params_clusters
    try:
        result = bpy.ops.export_scene.fbx(
            filepath=str(OUTPUT / "Mochi.fbx"),
            use_selection=True,
            object_types={"ARMATURE", "EMPTY", "MESH"},
            axis_up="Y",
            axis_forward="-Z",
            global_scale=1,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            bake_space_transform=False,
            use_triangles=True,
            mesh_smooth_type="EDGE",
            use_armature_deform_only=False,
            add_leaf_bones=False,
            use_custom_props=False,
            bake_anim=True,
            bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=True,
            bake_anim_force_startend_keying=True,
            bake_anim_step=1,
            bake_anim_simplify_factor=0,
            path_mode="STRIP",
            embed_textures=False,
        )
    finally:
        export_fbx_bin.get_blenderID_name = original_name
        export_fbx_bin.fbx_data_from_scene = original_scene_data
        export_fbx_bin.fbx_data_object_elements = original_model
        export_fbx_bin.fbx_skeleton_from_armature = original_skeleton
    check(result == {"FINISHED"}, "FBX export failed.")


def children(element, name):
    return [child for child in element.elems if child.id == name]


def fbx_name(element):
    return element.props[1].split(b"\x00\x01", 1)[0].decode()


def fbx_properties(element):
    tables = children(element, b"Properties70")
    return {prop.props[0]: tuple(prop.props[4:]) for table in tables for prop in table.elems}


def verify_fbx_structure(path, object_tree, bone_tree, values):
    file, version = parse_fbx.parse(str(path))
    settings = fbx_properties(children(file, b"GlobalSettings")[0])
    check(settings[b"UpAxis"] == (1,) and settings[b"UpAxisSign"] == (1,), "FBX is not Y-up.")
    check(settings[b"UnitScaleFactor"] == (100.0,) and settings[b"TimeMode"] == (6,),
          "FBX is not in metres at 30 fps.")
    models = {fbx_name(model): model for model in children(children(file, b"Objects")[0], b"Model")}
    elements = children(file, b"Objects")[0].elems
    stack_ids = {stack.props[0]: fbx_name(stack) for stack in elements if stack.id == b"AnimationStack"}
    check(len(stack_ids) == len(ACTIONS) and set(stack_ids.values()) == set(ACTIONS), "Incorrect FBX take names.")
    check(set(models) == set(object_tree) | set(bone_tree), "FBX Model names differ from the source.")
    connections = [tuple(conn.props) for conn in children(file, b"Connections")[0].elems]
    ids_by_type = {}
    for elem in elements:
        ids_by_type.setdefault(elem.id, set()).add(elem.props[0])
    parent_ids = {0} | ids_by_type[b"Model"] | ids_by_type[b"AnimationStack"] | ids_by_type[b"AnimationLayer"]
    parents = {child: parent for kind, child, parent, *extra in connections
               if kind == b"OO" and parent in parent_ids}
    expected = {name: bone or parent for name, (_, parent, bone) in object_tree.items()} | bone_tree
    for name, parent in expected.items():
        check(parents[models[name].props[0]] == (models[parent].props[0] if parent else 0),
              f"Incorrect FBX parent for {name}.")
    rig_transform = fbx_properties(models[RIG])
    angles = rig_transform.get(b"Lcl Rotation", (0.0, 0.0, 0.0))
    scale = rig_transform.get(b"Lcl Scaling", (1.0, 1.0, 1.0))
    check(max(abs(angle) for angle in angles) < 1e-4 and scale == (1.0, 1.0, 1.0),
          "FBX rig object has nonidentity rotation or scale.")
    check(fbx_properties(models["Root"]).get(b"Lcl Rotation"), "Missing Root bone basis.")
    popper_scale = fbx_properties(models[POPPER]).get(b"Lcl Scaling", (1., 1., 1.))
    check(all(abs(axis - 1) < 1e-5 for axis in popper_scale),
          "FBX popper scale must be one on all axes.")

    geometries = {elem.props[0]: elem for elem in elements if elem.id == b"Geometry"}
    body, = [geom for uid, geom in geometries.items() if parents[uid] == models[BODY].props[0]]
    uvs = {
        uv.props[0]: children(uv, b"Name")[0].props[0].decode()
        for uv in children(body, b"LayerElementUV")
    }
    check(uvs == {0: "Face paint", 1: "Face mask"}, "Incorrect raw FBX UV order.")
    check(not any(child.props[0] for elem in elements if elem.id == b"Video"
                  for child in children(elem, b"Content")), "FBX contains an embedded image.")
    params_id = models["Params"].props[0]
    check(not any(kind == b"OO" and child == params_id
                  and parent in ids_by_type[b"Deformer"]
                  for kind, child, parent, *extra in connections), "Params contributes to skinning.")

    # Follow the raw FBX connections from Params translation nodes to their
    # takes and XYZ curves. This checks channels before Blender reorientation.
    curves = {elem.props[0]: elem for elem in elements if elem.id == b"AnimationCurve"}
    translation_nodes = [child for kind, child, parent, *prop in connections
                         if kind == b"OP" and parent == params_id and prop == [b"Lcl Translation"]]
    check(len(translation_nodes) == len(ACTIONS), "Expected one Params translation node per take.")
    params_by_take = {}
    for node in translation_nodes:
        name = stack_ids[parents[parents[node]]]
        by_axis = {}
        for kind, child, parent, *prop in connections:
            if kind != b"OP" or parent != node:
                continue
            axis = prop[0].decode()[-1]
            keys = children(curves[child], b"KeyTime")[0].props[0]
            samples = children(curves[child], b"KeyValueFloat")[0].props[0]
            ticks_per_frame = 46186158000 // 30
            check(len(keys) == ACTIONS[name] and all(
                abs(int(key) - index * ticks_per_frame) <= 1 for index, key in enumerate(keys)),
                  f"Incorrect FBX sample times for {name}, {axis}.")
            by_axis[axis] = samples
        check(set(by_axis) == set("XYZ"), f"Missing raw Params axes in {name}.")
        for axis, channel in zip("XYZ", CHANNELS):
            check(all(abs(float(sample) - frame[channel]) < 1e-5
                      for sample, frame in zip(by_axis[axis], values[name], strict=True)),
                  f"Raw FBX Params mismatch in {name}, {axis}.")
        params_by_take[name] = by_axis

    guide = tuple(float(params_by_take[GUIDE][axis][11]) for axis in "XYZ")
    return version, max(abs(angle) for angle in angles), guide


def verify(scene, rig, objects, floor, values, atlas):
    object_tree = hierarchy(objects)
    bone_tree = {bone.name: bone.parent.name if bone.parent else RIG for bone in rig.data.bones}
    bone_tree["Params"] = "Root"
    materials = sorted({material.name for obj in objects if obj.type == "MESH"
                        for material in obj.data.materials})
    source_samples = {}
    source_skinning = {obj.name: modifier.use_deform_preserve_volume for obj in objects
                       for modifier in obj.modifiers if modifier.type == "ARMATURE"}
    animated_bones = {}
    sample_meshes = (BODY, "Arm.R", "Leg.L", "Tail", "Brass badge", "Folded neckerchief", "Tapered party popper")
    for name, end in ACTIONS.items():
        action = bpy.data.actions[name]
        animated_bones[name] = {curve.data_path.split('"')[1] for curve in channelbag(action).fcurves
                                if curve.data_path.startswith("pose.bones[")}
        check(len(animated_bones[name]) == 23, f"Unexpected original animation channels in {name}.")
        set_action(rig, action)
        for frame in (1, 12, end // 2, end):
            scene.frame_set(frame)
            source_samples[name, frame] = {mesh: mesh_bounds(scene, mesh) for mesh in sample_meshes}

    path = OUTPUT / "Mochi.fbx"
    version, root_rotation, guide = verify_fbx_structure(path, object_tree, bone_tree, values)
    check((OUTPUT / "Mochi Face Atlas.png").read_bytes() == atlas, "Exported atlas bytes changed.")
    params = json.loads((OUTPUT / "mochi_params.json").read_text(encoding="utf-8"))
    check(params == {"fps": 30, "actions": values}, "Exported parameter JSON differs from the source.")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    result = bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
    check(result == {"FINISHED"}, "Fresh Blender FBX import failed.")
    scene = bpy.context.scene
    rig = scene.objects[RIG]
    check(hierarchy(scene.objects) == object_tree, "Round-trip object names or hierarchy changed.")
    imported_bones = {bone.name: bone.parent.name if bone.parent else RIG for bone in rig.data.bones}
    check(imported_bones == bone_tree, "Round-trip bone names or hierarchy changed.")
    check(not any(bone.constraints for bone in rig.pose.bones), "Constraints survived export.")
    check(len(rig.animation_data.drivers) == 0, "Rig drivers survived export.")
    check(all(abs(axis - 1) < 1e-5 for axis in scene.objects[POPPER].scale), "Round-trip popper scale changed.")
    check(scene.render.fps / scene.render.fps_base == 30, "Round-trip FPS changed.")
    check([uv.name for uv in scene.objects[BODY].data.uv_layers] == ["Face paint", "Face mask"],
          "Round-trip UV order changed.")
    check(sorted(material.name for material in bpy.data.materials) == materials,
          "Round-trip material names changed.")

    # Blender prefixes re-imported action datablocks with their target name;
    # the FBX takes themselves were already checked against the exact names.
    imported = {act.name.removeprefix(RIG + "|"): act for act in bpy.data.actions}
    check(len(bpy.data.actions) == 6 and set(imported) == set(ACTIONS), "Expected six imported actions.")
    max_bounds_error = 0
    max_default_error = 0
    skinning = {obj.name: modifier for obj in scene.objects
                for modifier in obj.modifiers if modifier.type == "ARMATURE"}
    check(skinning.keys() == source_skinning.keys(), "The skinned mesh set changed.")
    default_skinning = {name: modifier.use_deform_preserve_volume for name, modifier in skinning.items()}
    for name, end in ACTIONS.items():
        action = imported[name]
        check(tuple(action.frame_range) == (1, end), f"Wrong round-trip frame range for {name}.")
        curves = channelbag(action).fcurves
        paths_by_bone = {}
        for curve in curves:
            if curve.data_path.startswith("pose.bones["):
                paths_by_bone.setdefault(curve.data_path.split('"')[1], []).append(curve)
        for bone in animated_bones[name] | {"Params"}:
            bone_curves = paths_by_bone.get(bone, [])
            check(bone_curves and all(len(curve.keyframe_points) == end for curve in bone_curves),
                  f"Missing per-frame curves for {bone} in {name}.")
        translations = {curve.array_index: curve for curve in paths_by_bone["Params"]
                        if curve.data_path.endswith(".location")}
        check(set(translations) == {0, 1, 2}, f"Missing Params translations in {name}.")
        for row in values[name]:
            for index, channel in enumerate(CHANNELS):
                check(abs(translations[index].evaluate(row["frame"]) - row[channel]) < 1e-5,
                      f"Round-trip Params mismatch in {name} frame {row['frame']}, {channel}.")
        set_action(rig, action)
        for preserve_volume in (False, True):
            for mesh, modifier in skinning.items():
                modifier.use_deform_preserve_volume = (source_skinning if preserve_volume else default_skinning)[mesh]
            for frame in (1, 12, end // 2, end):
                scene.frame_set(frame)
                for mesh in sample_meshes:
                    before = source_samples[name, frame][mesh]
                    after = mesh_bounds(scene, mesh)
                    error = max(abs(x - y) for pair, other in zip(before, after) for x, y in zip(pair, other))
                    if preserve_volume:
                        max_bounds_error = max(max_bounds_error, error)
                        check(error < 0.0001, f"Round-trip bounds changed for {mesh} in {name} frame {frame}.")
                    else:
                        max_default_error = max(max_default_error, error)

    for mesh, modifier in skinning.items():
        modifier.use_deform_preserve_volume = default_skinning[mesh]

    set_action(rig, imported[GUIDE])
    scene.frame_set(1)
    foot_height = min(min(vertex.z for vertex in positions(scene, name)) for name in FEET)
    check(abs(foot_height) < 0.0001, "Neutral soles no longer meet the ground.")
    height = mesh_bounds(scene, "Navy cap crown")[2][1]
    # The project's established Blender-to-Unity world convention is (-X, Z, -Y).
    badge_y = mesh_bounds(scene, "Brass badge")[1][1]
    cap_y = mesh_bounds(scene, "Navy cap crown")[1][1]
    check(badge_y < -0.4 and cap_y > 0.4, "Face direction cannot be confirmed.")
    meshes = [obj for obj in scene.objects if obj.type == "MESH"]
    check(all(len(poly.vertices) == 3 for obj in meshes for poly in obj.data.polygons),
          "Round-trip meshes were not fully triangulated.")
    triangles = sum(len(obj.data.polygons) for obj in meshes)

    (OUTPUT / "mochi_export_report.md").write_text(
        report(version, floor, root_rotation, guide, max_bounds_error, max_default_error, foot_height, height,
               badge_y, meshes, triangles, materials, atlas, values),
        encoding="utf-8",
    )
    print(f"Verified {len(meshes)} meshes, {triangles:,} triangles, 32 bones and six 30 fps takes.")



def report(version, floor, root_rotation, guide, max_bounds_error, max_default_error, foot_height,
           height, badge_y, meshes, triangles, materials, atlas, values):
    burst = next(row["frame"] for row in values["Win - Paper popper"] if row["Burst time"] >= 0)
    lines = [
        "# Mochi FBX export",
        "",
        "Verified in Blender 5.3 using the binary FBX and a fresh FBX import.",
        "",
        "## Model",
        "",
        f"- FBX {version}, {len(meshes)} mesh objects, {triangles:,} triangles, three empties, and one rig.",
        "- 32 bones: all 31 original bones, including the eight IK controls, plus the non-skinning `Params` child of `Root`.",
        "- Exact object and bone hierarchy verified in the binary and after re-import. This includes the skinned meshes under the rig, the hat under `Head`, the popper under `FrontPaw.R`, and `Popper muzzle` under the popper.",
        "- Converted `Badge crossbar` to a mesh. Removed the four zero-influence IK constraints and their drivers. Removed the popper scale drivers and exported its scale at (1, 1, 1).",
        "- The export excludes confetti, the two plinth objects, the backdrop, lights and camera.",
        f"- The export copy lowered the rig by {floor:.7f} m to put the neutral soles at Y=0. Re-import measured a minimum neutral sole height of {foot_height:.8f} m and a cap height of {height:.4f} m.",
        f"- Sampled seven meshes across all six takes at four frames per take. With the source Preserve Volume settings restored for comparison, the largest world-bounds difference was {max_bounds_error:.8f} m.",
        f"- Default FBX re-import uses linear skinning. The largest sampled bounds difference against the source with Preserve Volume was {max_default_error:.5f} m, at a bent leg in Sit and cry. The export retains the bone weights and does not add corrective shapes.",
        "",
        "### Materials",
        "",
        *[f"- `{name}`" for name in materials],
        "",
        "## Animation",
        "",
        "The FBX contains six separately named 30 fps takes. Each has per-frame curves for all 23 originally animated bones and `Params`. The eight static IK controls also get constant curves from Blender's Bake All Bones setting.",
        "",
        "| FBX take | Blender action frames | Samples |",
        "| --- | --- | ---: |",
        *[f"| {name} | 1–{end} | {end} |" for name, end in ACTIONS.items()],
        "",
        "FBX takes start at time zero. Blender re-import starts them at frame 1 and prefixes the displayed action datablocks with `Captain Cat Rig|`. The stored take names above are exact.",
        "",
        f"Every Params channel was checked at every sample in the binary FBX, on Blender re-import, and against `mochi_params.json`. The first nonnegative Burst time is action frame {burst} in Win, at {(burst - 1)/30:.6f} s on the zero-based take timeline.",
        "",
        "## Axes and units",
        "",
        f"- FBX export used Y Up, −Z Forward, global scale 1, and Apply Unit Scale with the unit conversion stored in file metadata. The rig object has unit scale and at most {root_rotation:.2g}° of residual rotation in the binary. Its armature basis was rebased in memory, with Apply Transform disabled. The internal `Root` bone retains the authored bone basis.",
        f"- With the project's Unity world convention (Unity XYZ = (−Blender X, Blender Z, −Blender Y)), Mochi faces Unity **+Z**. The front badge is on the negative Blender Y side and reaches at least {abs(badge_y):.4f} m forward in Unity Z in the neutral pose.",
        "- Params uses **bone-local** translation. Raw FBX local channels and samples were verified directly. Applying the project's X reflection to those local channels gives the expected Unity mapping below.",
        "",
        "| Property | Blender local | Raw FBX local | Expected Unity local |",
        "| --- | --- | --- | --- |",
        "| Popper | +X | +X | −X |",
        "| Expression | +Y | +Y | +Y |",
        "| Burst time | +Z | +Z | +Z |",
        "",
        f"Guide up-right frame 12 has raw local XYZ **({guide[0]:g}, {guide[1]:g}, {guide[2]:g})**. Expected Unity local Y is **{guide[1]:g}** and local Z is **{guide[2]:g}**. Unity import and Generic rig settings were outside this Blender pass.",
        "",
        "## Face atlas",
        "",
        "- The packed PNG was copied byte for byte to `Mochi Face Atlas.png`. No image is embedded in the FBX.",
        f"- 7680 × 640 pixels, 12 cells of 640 × 640. SHA-256 `{hashlib.sha256(atlas).hexdigest()}`.",
        "- Verified the raw FBX and re-import UV order. UV0 is `Face paint` and UV1 is `Face mask`.",
        "- The source material samples `U = (UV0.x + Expression) / 12` and `V = UV0.y`. It mixes the base white with atlas colour using `UV1.x` as the factor.",
        "",
    ]
    return "\n".join(lines)



def main():
    scene, rig, objects, floor = source_setup()
    atlas = inspect_atlas(scene)
    values = sample_parameters(scene, rig)
    if "--" in sys.argv and "--verify" in sys.argv[sys.argv.index("--") + 1:]:
        verify(scene, rig, objects, floor, values, atlas)
        return

    prepare_bones(rig, objects, values)
    OUTPUT.mkdir(exist_ok=True)
    export_fbx(scene, rig, objects)
    (OUTPUT / "Mochi Face Atlas.png").write_bytes(atlas)
    parameters = {"fps": 30, "actions": values}
    (OUTPUT / "mochi_params.json").write_text(json.dumps(parameters, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

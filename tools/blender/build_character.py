"""Builds the player character, rigs it and exports a .glb for Godot.

Run (factory startup keeps the MCP addon and user preferences out of the build):
    Blender --background --factory-startup --python tools/blender/build_character.py [-- output.glb]

Part sizes and colors match docs/gdd/GDD.md "Character model". Parts are written in Godot
coordinates (Y up, character faces -Z) and converted to Blender (Z up) in one place, so the
exported .glb faces -Z in Godot with no extra rotation. One skinned mesh, rigid weights: every
part follows exactly one bone, which suits the chunky, cartoon look.
"""
import os
import sys

import bmesh
import bpy
from mathutils import Vector

DEFAULT_OUTPUT = os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "..", "src", "features", "player", "character.glb"
)
ARGV_SEPARATOR = "--"
MESH_NAME = "Character"
ARMATURE_NAME = "Armature"

SPHERE_SEGMENTS = 24
# Odd ring count: no vertex ring sits on the equator, so capsules stretch cleanly there.
SPHERE_RINGS = 13
BOX_BEVEL_METERS = 0.03
BOX_BEVEL_SEGMENTS = 3
SRGB_LINEAR_THRESHOLD = 0.04045
HEIGHT_TOLERANCE_METERS = 0.02
MIN_CHARACTER_HEIGHT = 2.0
MAX_CHARACTER_HEIGHT = 2.2

# Material name -> (sRGB color, roughness). Same values as the old primitive Player.tscn.
MATERIALS = {
    "Suit": ((1.0, 0.45, 0.1), 0.7),
    "Pants": ((0.15, 0.35, 0.9), 0.7),
    "Skin": ((0.9, 0.62, 0.45), 0.8),
    "Boots": ((0.2, 0.2, 0.28), 0.6),
    "Goggles": ((0.08, 0.1, 0.18), 0.2),
    "Pack": ((0.2, 0.8, 0.4), 0.7),
}

# Joint heights (Godot Y). Shoulder and hip are the swing pivots, elbow and knee the bending joints.
SHOULDER_Y, ELBOW_Y, WRIST_Y = 1.55, 1.22, 0.90
HIP_Y, KNEE_Y, ANKLE_Y = 0.85, 0.47, 0.13
ARM_X, LEG_X = 0.42, 0.16
FOOT_LENGTH = 0.22
SEGMENT_OVERLAP = 0.04
SIDES = (("Left", -1), ("Right", 1))


def side_bones(side, sign):
    """Arm and leg chains for one side: name -> (head, tail, parent), in Godot coordinates."""
    arm_x, leg_x = ARM_X * sign, LEG_X * sign
    return {
        f"{side}UpperArm": ((arm_x, SHOULDER_Y, 0), (arm_x, ELBOW_Y, 0), "Spine"),
        f"{side}LowerArm": ((arm_x, ELBOW_Y, 0), (arm_x, WRIST_Y, 0), f"{side}UpperArm"),
        f"{side}UpperLeg": ((leg_x, HIP_Y, 0), (leg_x, KNEE_Y, 0), "Hips"),
        f"{side}LowerLeg": ((leg_x, KNEE_Y, 0), (leg_x, ANKLE_Y, 0), f"{side}UpperLeg"),
        f"{side}Foot": ((leg_x, ANKLE_Y, 0), (leg_x, ANKLE_Y, -FOOT_LENGTH), f"{side}LowerLeg"),
    }


# Bone name -> (head, tail, parent) in Godot coordinates. Names have no dots: Godot rejects them.
BONES = {
    "Hips": ((0, HIP_Y, 0), (0, 1.0, 0), None),
    "Spine": ((0, HIP_Y, 0), (0, SHOULDER_Y, 0), "Hips"),
    "Head": ((0, SHOULDER_Y, 0), (0, 2.15, 0), "Spine"),
}
for _side, _sign in SIDES:
    BONES.update(side_bones(_side, _sign))


def godot_to_blender(point):
    x, y, z = point
    return Vector((x, -z, y))


def srgb_to_linear(channel):
    if channel <= SRGB_LINEAR_THRESHOLD:
        return channel / 12.92
    return ((channel + 0.055) / 1.055) ** 2.4


def make_materials():
    materials = {}
    for name, (color, roughness) in MATERIALS.items():
        material = bpy.data.materials.new(name)
        shader = material.node_tree.nodes["Principled BSDF"]
        shader.inputs["Base Color"].default_value = (*[srgb_to_linear(c) for c in color], 1.0)
        shader.inputs["Roughness"].default_value = roughness
        materials[name] = material
    return materials


def sphere_bmesh(radius, squash=(1.0, 1.0, 1.0)):
    """squash is in Godot axes (x, y, z)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(
        bm, u_segments=SPHERE_SEGMENTS, v_segments=SPHERE_RINGS, radius=radius, calc_uvs=False
    )
    sx, sy, sz = squash
    for vertex in bm.verts:
        vertex.co = Vector((vertex.co.x * sx, vertex.co.y * sz, vertex.co.z * sy))
    return bm


def capsule_bmesh(radius, height):
    """Vertical capsule: a sphere whose halves are pulled apart. height includes both caps."""
    bm = sphere_bmesh(radius)
    half_shaft = (height - 2 * radius) / 2
    for vertex in bm.verts:
        vertex.co.z += half_shaft if vertex.co.z > 0 else -half_shaft
    return bm


def box_bmesh(size):
    """size is in Godot axes (x, y, z)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, calc_uvs=False)
    sx, sy, sz = size
    for vertex in bm.verts:
        vertex.co = Vector((vertex.co.x * sx, vertex.co.y * sz, vertex.co.z * sy))
    bmesh.ops.bevel(
        bm, geom=list(bm.edges), offset=BOX_BEVEL_METERS, segments=BOX_BEVEL_SEGMENTS, affect="EDGES"
    )
    return bm


def add_part(name, bm, center, material, bone, smooth, materials):
    bmesh.ops.translate(bm, verts=bm.verts, vec=godot_to_blender(center))
    for face in bm.faces:
        face.smooth = smooth
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(materials[material])
    part = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(part)
    part.vertex_groups.new(name=bone).add(range(len(mesh.vertices)), 1.0, "REPLACE")
    return part


def build_parts(materials):
    parts = []

    def add(*args, smooth=True):
        parts.append(add_part(*args, smooth=smooth, materials=materials))

    add("Torso", capsule_bmesh(0.28, 0.8), (0, 1.25, 0), "Suit", "Spine")
    add("Backpack", box_bmesh((0.36, 0.45, 0.2)), (0, 1.3, 0.3), "Pack", "Spine", smooth=False)
    add("Head", sphere_bmesh(0.26), (0, 1.85, 0), "Skin", "Head")
    add("Goggles", box_bmesh((0.36, 0.12, 0.1)), (0, 1.88, -0.22), "Goggles", "Head", smooth=False)
    for side, sign in SIDES:
        add_arm(add, side, ARM_X * sign)
        add_leg(add, side, LEG_X * sign)
    return parts


def segment(joint_top, joint_bottom):
    """Capsule height and center Y for a limb segment that slightly overlaps its neighbours."""
    return joint_top - joint_bottom + SEGMENT_OVERLAP, (joint_top + joint_bottom) / 2


def add_arm(add, side, arm_x):
    upper_height, upper_y = segment(SHOULDER_Y, ELBOW_Y)
    lower_height, lower_y = segment(ELBOW_Y, WRIST_Y)
    add(f"{side}UpperArm", capsule_bmesh(0.1, upper_height), (arm_x, upper_y, 0), "Suit", f"{side}UpperArm")
    add(f"{side}Elbow", sphere_bmesh(0.105), (arm_x, ELBOW_Y, 0), "Suit", f"{side}LowerArm")
    add(f"{side}Forearm", capsule_bmesh(0.09, lower_height), (arm_x, lower_y, 0), "Suit", f"{side}LowerArm")
    add(f"{side}Hand", sphere_bmesh(0.11), (arm_x, WRIST_Y - 0.02, 0), "Skin", f"{side}LowerArm")


def add_leg(add, side, leg_x):
    upper_height, upper_y = segment(HIP_Y, KNEE_Y)
    lower_height, lower_y = segment(KNEE_Y, ANKLE_Y)
    add(f"{side}Thigh", capsule_bmesh(0.14, upper_height), (leg_x, upper_y, 0), "Pants", f"{side}UpperLeg")
    add(f"{side}Knee", sphere_bmesh(0.145), (leg_x, KNEE_Y, 0), "Pants", f"{side}LowerLeg")
    add(f"{side}Shin", capsule_bmesh(0.125, lower_height), (leg_x, lower_y, 0), "Pants", f"{side}LowerLeg")
    add(f"{side}Boot", sphere_bmesh(0.16, (1.0, 0.7, 1.4)), (leg_x, 0.112, -0.04), "Boots", f"{side}Foot")


def join_parts(parts):
    with bpy.context.temp_override(active_object=parts[0], selected_editable_objects=parts):
        bpy.ops.object.join()
    mesh_object = parts[0]
    mesh_object.name = MESH_NAME
    mesh_object.data.name = MESH_NAME
    return mesh_object


def build_armature():
    armature = bpy.data.armatures.new(ARMATURE_NAME)
    armature_object = bpy.data.objects.new(ARMATURE_NAME, armature)
    bpy.context.collection.objects.link(armature_object)
    bpy.context.view_layer.objects.active = armature_object
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (head, tail, parent) in BONES.items():
        bone = armature.edit_bones.new(name)
        bone.head, bone.tail = godot_to_blender(head), godot_to_blender(tail)
        if parent:
            bone.parent = armature.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return armature_object


def skin(mesh_object, armature_object):
    mesh_object.parent = armature_object
    modifier = mesh_object.modifiers.new("Armature", "ARMATURE")
    modifier.object = armature_object


def check_character(mesh_object):
    """Fails the build if the model drifted from the GDD or a vertex is not skinned."""
    heights = [vertex.co.z for vertex in mesh_object.data.vertices]
    bottom, top = min(heights), max(heights)
    assert abs(bottom) < HEIGHT_TOLERANCE_METERS, f"feet should rest on the ground, lowest point {bottom:.3f}"
    assert MIN_CHARACTER_HEIGHT < top < MAX_CHARACTER_HEIGHT, f"character height {top:.3f} outside GDD range"
    unskinned = [v.index for v in mesh_object.data.vertices if len(v.groups) != 1]
    assert not unskinned, f"{len(unskinned)} vertices are not weighted to exactly one bone"
    groups = {group.name for group in mesh_object.vertex_groups}
    assert groups == set(BONES) - {"Hips"}, f"vertex groups {sorted(groups)} do not match bones"


def export_glb(output_path):
    bpy.ops.export_scene.gltf(
        filepath=output_path,
        export_format="GLB",
        export_yup=True,
        export_skins=True,
        export_animations=False,
        export_apply=False,
    )


def output_path_from_argv():
    if ARGV_SEPARATOR not in sys.argv:
        return os.path.abspath(DEFAULT_OUTPUT)
    return os.path.abspath(sys.argv[sys.argv.index(ARGV_SEPARATOR) + 1])


def main():
    output_path = output_path_from_argv()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materials = make_materials()
    mesh_object = join_parts(build_parts(materials))
    armature_object = build_armature()
    skin(mesh_object, armature_object)
    check_character(mesh_object)
    export_glb(output_path)
    print(f"CHARACTER OK: {output_path} ({os.path.getsize(output_path)} bytes)")


main()

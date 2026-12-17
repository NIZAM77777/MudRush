"""Generates every 3D model for MUD RIDER with Blender's Python API and exports FBX files
into the Unity project. Run headless:

  blender -b --python BlenderScripts/build_models.py -- <project_root>

Conventions (Blender space -> Unity space via the FBX exporter):
  X = travel direction (right), Z = up, Y = depth (into the screen).
Objects are flat shaded with named materials (MR_*) that Unity remaps to URP materials.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PROJECT = ARGS[0] if ARGS else os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ART = os.path.join(PROJECT, "Assets", "Art")

MATERIALS = {
    "MR_Body": (0.90, 0.35, 0.05, 1.0),
    "MR_Accent": (0.10, 0.10, 0.11, 1.0),
    "MR_Metal": (0.55, 0.57, 0.60, 1.0),
    "MR_Chrome": (0.80, 0.82, 0.85, 1.0),
    "MR_Dark": (0.08, 0.08, 0.08, 1.0),
    "MR_Rubber": (0.12, 0.12, 0.12, 1.0),
    "MR_Rider": (0.20, 0.40, 0.90, 1.0),
    "MR_RiderDark": (0.12, 0.12, 0.16, 1.0),
    "MR_Visor": (0.15, 0.25, 0.35, 1.0),
    "MR_Light": (1.0, 0.95, 0.7, 1.0),
    "MR_Rock": (0.45, 0.42, 0.38, 1.0),
    "MR_RockDark": (0.30, 0.28, 0.26, 1.0),
    "MR_SandRock": (0.78, 0.60, 0.40, 1.0),
    "MR_Wood": (0.52, 0.34, 0.18, 1.0),
    "MR_WoodDark": (0.36, 0.22, 0.10, 1.0),
    "MR_Bark": (0.35, 0.24, 0.14, 1.0),
    "MR_LeafDark": (0.12, 0.35, 0.14, 1.0),
    "MR_Leaf": (0.20, 0.50, 0.18, 1.0),
    "MR_LeafLight": (0.40, 0.65, 0.25, 1.0),
    "MR_Cactus": (0.30, 0.55, 0.28, 1.0),
    "MR_Snow": (0.95, 0.97, 1.0, 1.0),
    "MR_Gold": (1.0, 0.78, 0.15, 1.0),
    "MR_GoldDark": (0.80, 0.55, 0.05, 1.0),
    "MR_Flag": (0.95, 0.25, 0.15, 1.0),
    "MR_FlagWhite": (0.95, 0.95, 0.95, 1.0),
    "MR_Banner": (0.95, 0.55, 0.10, 1.0),
    "MR_Palm": (0.25, 0.55, 0.20, 1.0),
    "MR_Danger": (0.85, 0.15, 0.10, 1.0),
}

_mat_cache = {}


def material(name):
    if name in _mat_cache:
        return _mat_cache[name]
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    rgba = MATERIALS.get(name, (0.8, 0.8, 0.8, 1.0))
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = 0.75
    mat.diffuse_color = rgba
    _mat_cache[name] = mat
    return mat


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for block in list(bpy.data.meshes):
        if block.users == 0:
            bpy.data.meshes.remove(block)


def set_mat(obj, name):
    obj.data.materials.clear()
    obj.data.materials.append(material(name))
    return obj


def shade_flat(obj):
    for p in obj.data.polygons:
        p.use_smooth = False


def shade_smooth(obj):
    for p in obj.data.polygons:
        p.use_smooth = True


def box(name, size, loc, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    set_mat(o, mat)
    return o


def cyl(name, radius, depth, loc, mat, rot=(0, 0, 0), verts=16, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=radius, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    set_mat(o, mat)
    return o


def sphere(name, radius, loc, mat, scale=(1, 1, 1), subdiv=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=radius, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    set_mat(o, mat)
    return o


def torus(name, major, minor, loc, mat, rot=(0, 0, 0), seg=24, ring=10):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, location=loc, rotation=rot,
                                     major_segments=seg, minor_segments=ring)
    o = bpy.context.active_object
    o.name = name
    set_mat(o, mat)
    return o


def cone(name, r1, r2, depth, loc, mat, verts=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    set_mat(o, mat)
    return o


def apply_transforms(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def join(objs, name, origin=None):
    """Joins objects into one mesh (keeping per-face materials) and optionally sets its origin."""
    objs = [o for o in objs if o is not None]
    for o in objs:
        apply_transforms(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    joined.data.name = name
    if origin is not None:
        set_origin(joined, origin)
    shade_flat(joined)
    return joined


def set_origin(obj, origin):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    saved = bpy.context.scene.cursor.location.copy()
    bpy.context.scene.cursor.location = Vector(origin)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = saved


def displace_noise(obj, amount, seed, scale=1.0):
    random.seed(seed)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for v in bm.verts:
        n = v.normal
        k = (random.random() - 0.5) * 2.0
        v.co += n * (k * amount)
        v.co.x *= scale
    bm.to_mesh(obj.data)
    bm.free()


def empty(name, loc, parent=None):
    bpy.ops.object.empty_add(type="PLAIN_AXES", location=loc)
    e = bpy.context.active_object
    e.name = name
    e.empty_display_size = 0.1
    if parent is not None:
        parent_keep(e, parent)
    return e


def parent_keep(child, parent):
    bpy.ops.object.select_all(action="DESELECT")
    child.select_set(True)
    parent.select_set(True)
    bpy.context.view_layer.objects.active = parent
    bpy.ops.object.parent_set(type="OBJECT", keep_transform=True)


def export(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        for c in o.children_recursive:
            c.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH", "EMPTY"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="AUTO",
        embed_textures=False,
        use_custom_props=False,
    )
    print("EXPORTED", path)


# ---------------------------------------------------------------------------
# Bike
# ---------------------------------------------------------------------------

def build_bike(variant):
    """variant: 0 trail starter, 1 dirt pro, 2 extreme rider. Geometry differs per bike."""
    clear_scene()
    r = 0.38
    rear = Vector((-0.72, 0, -0.32))
    front = Vector((0.78, 0, -0.32))
    pivot = Vector((-0.18, 0, -0.22))
    W = 0.11  # half width of frame

    parts = []
    # --- Frame (chassis) ---
    # main spine from steering head to seat
    head = Vector((0.52, 0, 0.42))
    seat_front = Vector((-0.05, 0, 0.36))
    tail = Vector((-0.62, 0, 0.42))
    bottom = Vector((0.05, 0, -0.18))

    def tube(a, b, radius, mat, name="Tube"):
        d = b - a
        length = d.length
        mid = (a + b) / 2
        rot = d.to_track_quat("Z", "Y").to_euler()
        return cyl(name, radius, length, mid, mat, rot=rot, verts=10)

    parts.append(tube(head, seat_front, 0.045, "MR_Body", "Spine"))
    parts.append(tube(head, bottom, 0.04, "MR_Body", "Downtube"))
    parts.append(tube(bottom, pivot, 0.04, "MR_Body", "Cradle"))
    parts.append(tube(pivot, seat_front + Vector((0, 0, -0.05)), 0.04, "MR_Body", "SeatStay"))
    parts.append(tube(seat_front, tail, 0.035, "MR_Metal", "Subframe"))
    parts.append(tube(pivot + Vector((0.02, 0, 0.02)), tail + Vector((0.05, 0, -0.12)), 0.03, "MR_Metal", "SubframeLower"))

    # tank
    tank = sphere("Tank", 0.22, (0.17, 0, 0.47), "MR_Body", scale=(1.25, 0.75, 0.6), subdiv=2)
    parts.append(tank)
    # seat
    seat = box("Seat", (0.62, 0.22, 0.09), (-0.30, 0, 0.47), "MR_Accent")
    parts.append(seat)
    # rear fender
    fender_r = cyl("RearFender", 0.46, 0.2, (rear.x, 0, rear.z + 0.05), "MR_Body", rot=(math.pi / 2, 0, 0), verts=20, r2=0.46)
    # cut lower half: scale and move so only top shows by making it a half torus approximation
    fender_r.scale = (1.0, 1.0, 1.0)
    parts.append(torus("RearFenderRing", 0.44, 0.045, (rear.x - 0.04, 0, rear.z + 0.14), "MR_Body", rot=(math.pi / 2, 0, 0), seg=18, ring=6))
    bpy.data.objects.remove(fender_r, do_unlink=True)
    # engine block
    parts.append(box("Engine", (0.36, 0.30, 0.30), (0.0, 0, -0.02), "MR_Metal"))
    parts.append(box("Cylinder", (0.16, 0.18, 0.22), (0.08, 0, 0.2), "MR_Dark"))
    parts.append(box("Clutch", (0.14, 0.06, 0.14), (-0.05, -0.18, -0.02), "MR_Chrome"))
    # radiator shrouds
    parts.append(box("ShroudL", (0.28, 0.04, 0.26), (0.32, 0.17, 0.34), "MR_Body", rot=(0, -0.3, 0)))
    parts.append(box("ShroudR", (0.28, 0.04, 0.26), (0.32, -0.17, 0.34), "MR_Body", rot=(0, -0.3, 0)))
    # exhaust
    ex_a = Vector((0.18, 0.12, 0.05))
    ex_b = Vector((-0.45, 0.14, 0.22))
    parts.append(tube(ex_a, ex_b, 0.035, "MR_Chrome", "ExhaustPipe"))
    parts.append(cyl("Muffler", 0.06, 0.4, (-0.62, 0.15, 0.27), "MR_Metal", rot=(0, math.pi / 2 - 0.25, 0), verts=12))
    # steering head + upper fork (static part) + handlebars + headlight + number plate
    fork_top = Vector((0.6, 0, 0.55))
    fork_mid = front + Vector((-0.02, 0, 0.42))
    for side in (-1, 1):
        parts.append(tube(fork_top + Vector((0, side * 0.09, 0)), fork_mid + Vector((0, side * 0.09, 0)), 0.03, "MR_Chrome", "UpperFork"))
    parts.append(box("TripleClamp", (0.16, 0.26, 0.06), (0.58, 0, 0.55), "MR_Dark"))
    parts.append(cyl("Handlebar", 0.018, 0.62, (0.52, 0, 0.66), "MR_Chrome", rot=(math.pi / 2, 0, 0), verts=8))
    parts.append(box("NumberPlate", (0.03, 0.22, 0.22), (0.64, 0, 0.45), "MR_FlagWhite", rot=(0, -0.25, 0)))
    parts.append(sphere("Headlight", 0.055, (0.665, 0, 0.47), "MR_Light", subdiv=1))
    # footpegs
    parts.append(box("Pegs", (0.08, 0.5, 0.02), (-0.12, 0, -0.22), "MR_Dark"))
    # chain guard
    parts.append(box("ChainGuard", (0.3, 0.02, 0.06), (-0.4, 0.12, -0.2), "MR_Dark"))

    if variant == 1:
        parts.append(box("ProWing", (0.2, 0.3, 0.02), (-0.7, 0, 0.5), "MR_Accent"))
    if variant == 2:
        parts.append(box("ExtremeIntake", (0.18, 0.14, 0.1), (0.34, 0, 0.6), "MR_Accent"))
        parts.append(box("SkidPlate", (0.45, 0.28, 0.03), (0.02, 0, -0.2), "MR_Chrome"))

    chassis = join(parts, "Chassis", origin=(0, 0, 0))

    # --- Swing arm: origin at pivot, arms along -X to rear axle ---
    arm_len = (rear - pivot).length
    arm_parts = []
    for side in (-1, 1):
        arm_parts.append(box("ArmBox", (arm_len, 0.035, 0.07), (arm_len / 2, side * 0.11, 0), "MR_Metal"))
    arm_parts.append(box("ArmBridge", (0.12, 0.26, 0.06), (0.1, 0, 0), "MR_Metal"))
    swing = join(arm_parts, "SwingArm", origin=(0, 0, 0))
    # orient: built along +X from origin; in Unity the BikeVisuals rotates it to point at the wheel.
    swing.location = pivot

    # --- Lower fork: origin at the front axle ---
    fl_parts = []
    for side in (-1, 1):
        fl_parts.append(cyl("LowerLeg", 0.038, 0.46, (0, side * 0.09, 0.23), "MR_Body", verts=10))
    fl_parts.append(box("Axle", (0.05, 0.22, 0.05), (0, 0, 0), "MR_Dark"))
    # front fender (half ring over the wheel)
    fl_parts.append(torus("FrontFender", 0.44, 0.04, (0.08, 0, 0.1), "MR_Body", rot=(math.pi / 2, 0, 0), seg=18, ring=6))
    fork_lower = join(fl_parts, "ForkLower", origin=(0, 0, 0))
    fork_lower.location = front

    # --- Wheels ---
    def wheel(name, loc):
        wparts = [torus("Tire", r - 0.075, 0.085, (0, 0, 0), "MR_Rubber", rot=(math.pi / 2, 0, 0), seg=28, ring=10)]
        wparts.append(cyl("Rim", r - 0.13, 0.06, (0, 0, 0), "MR_Chrome", rot=(math.pi / 2, 0, 0), verts=24))
        wparts.append(cyl("Hub", 0.07, 0.14, (0, 0, 0), "MR_Dark", rot=(math.pi / 2, 0, 0), verts=12))
        for i in range(8):
            a = i * math.pi / 4
            wparts.append(cyl("Spoke", 0.008, r - 0.18, (math.cos(a) * (r - 0.18) / 2, 0, math.sin(a) * (r - 0.18) / 2),
                              "MR_Chrome", rot=(0, a + math.pi / 2, 0), verts=4))
        # knobs on tyre
        for i in range(14):
            a = i * 2 * math.pi / 14
            wparts.append(box("Knob", (0.05, 0.12, 0.03), (math.cos(a) * (r + 0.005), 0, math.sin(a) * (r + 0.005)), "MR_Rubber", rot=(0, -a, 0)))
        w = join(wparts, name, origin=(0, 0, 0))
        w.location = loc
        return w

    wheel_f = wheel("WheelFront", front)
    wheel_r = wheel("WheelRear", rear)

    # --- Rider: hierarchy Rider > (Legs, Torso > (Arms, Head)) ---
    # The rider root is the legs mesh itself (an empty parent exports its children with a
    # 90-degree axis offset in Unity), with its origin at the hip pivot.
    legs = [box("ThighL", (0.42, 0.11, 0.13), (0.1, 0.17, 0.42), "MR_Rider", rot=(0, 0.35, 0)),
            box("ThighR", (0.42, 0.11, 0.13), (0.1, -0.17, 0.42), "MR_Rider", rot=(0, 0.35, 0)),
            box("ShinL", (0.12, 0.1, 0.42), (0.2, 0.2, 0.1), "MR_RiderDark", rot=(0, -0.15, 0)),
            box("ShinR", (0.12, 0.1, 0.42), (0.2, -0.2, 0.1), "MR_RiderDark", rot=(0, -0.15, 0)),
            box("BootL", (0.26, 0.11, 0.1), (0.22, 0.2, -0.14), "MR_Dark"),
            box("BootR", (0.26, 0.11, 0.1), (0.22, -0.2, -0.14), "MR_Dark")]
    legs_obj = join(legs, "Rider", origin=(-0.12, 0, 0.5))
    rider_root = legs_obj

    torso_origin = Vector((-0.1, 0, 0.62))
    torso_parts = [box("Torso", (0.3, 0.3, 0.46), (0.02, 0, 0.86), "MR_Rider", rot=(0, 0.5, 0)),
                   box("ChestProtector", (0.1, 0.26, 0.3), (0.16, 0, 0.9), "MR_RiderDark", rot=(0, 0.5, 0)),
                   box("Backpack", (0.08, 0.2, 0.2), (-0.14, 0, 0.9), "MR_Accent", rot=(0, 0.5, 0))]
    torso = join(torso_parts, "RiderTorso", origin=tuple(torso_origin))
    parent_keep(torso, chassis)  # flat export; Unity re-nests the rider chain

    arms = []
    for side in (-1, 1):
        a = Vector((0.1, side * 0.2, 1.06))
        elbow = Vector((0.36, side * 0.26, 0.9))
        hand = Vector((0.52, side * 0.27, 0.68))
        arms.append(tube(a, elbow, 0.055, "MR_Rider", "UpperArm"))
        arms.append(tube(elbow, hand, 0.045, "MR_RiderDark", "Forearm"))
        arms.append(sphere("Glove", 0.055, tuple(hand), "MR_Dark", subdiv=1))
    arms_obj = join(arms, "RiderArms", origin=tuple(torso_origin))
    parent_keep(arms_obj, chassis)

    head_center = Vector((0.2, 0, 1.3))
    head_parts = [sphere("Helmet", 0.17, tuple(head_center), "MR_Rider", scale=(1.05, 1.0, 1.0), subdiv=2),
                  box("Visor", (0.1, 0.22, 0.09), tuple(head_center + Vector((0.12, 0, 0.0))), "MR_Visor"),
                  box("Peak", (0.18, 0.2, 0.02), tuple(head_center + Vector((0.14, 0, 0.1))), "MR_RiderDark", rot=(0, 0.3, 0)),
                  box("Chin", (0.14, 0.2, 0.08), tuple(head_center + Vector((0.1, 0, -0.12))), "MR_Rider")]
    head = join(head_parts, "RiderHead", origin=tuple(head_center))
    parent_keep(head, chassis)

    exhaust_point = empty("ExhaustPoint", (-0.82, 0.15, 0.3))
    parent_keep(exhaust_point, chassis)

    for o in (swing, fork_lower, wheel_f, wheel_r, rider_root):
        parent_keep(o, chassis)

    name = ["Bike_TrailStarter", "Bike_DirtPro", "Bike_ExtremeRider"][variant]
    export([chassis], os.path.join(ART, "Bikes", name + ".fbx"))


# ---------------------------------------------------------------------------
# Props
# ---------------------------------------------------------------------------

def rock(name, radius, seed, mat="MR_Rock", flatten=0.75, path="Environments"):
    clear_scene()
    o = sphere(name, radius, (0, 0, radius * flatten * 0.6), mat, scale=(1.0, 0.9, flatten), subdiv=2)
    apply_transforms(o)
    displace_noise(o, radius * 0.18, seed)
    shade_flat(o)
    export([o], os.path.join(ART, path, name + ".fbx"))


def rock_spiky(name, radius, seed):
    clear_scene()
    parts = [sphere("Base", radius * 0.7, (0, 0, radius * 0.3), "MR_RockDark", scale=(1.2, 1.0, 0.6), subdiv=1)]
    random.seed(seed)
    for i in range(6):
        a = random.uniform(0, 2 * math.pi)
        d = random.uniform(0.0, radius * 0.5)
        h = random.uniform(radius * 0.9, radius * 1.6)
        parts.append(cone("Spike", radius * 0.22, 0.0, h, (math.cos(a) * d, math.sin(a) * d * 0.6, h / 2 + radius * 0.1), "MR_RockDark", verts=6,
                          rot=(random.uniform(-0.3, 0.3), random.uniform(-0.3, 0.3), 0)))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def log(name, radius, length):
    clear_scene()
    parts = [cyl("Trunk", radius, length, (0, 0, radius), "MR_Bark", rot=(math.pi / 2, 0, 0), verts=12)]
    parts.append(cyl("EndA", radius * 0.82, 0.04, (0, -length / 2, radius), "MR_Wood", rot=(math.pi / 2, 0, 0), verts=12))
    parts.append(cyl("EndB", radius * 0.82, 0.04, (0, length / 2, radius), "MR_Wood", rot=(math.pi / 2, 0, 0), verts=12))
    random.seed(len(name))
    for i in range(4):
        y = random.uniform(-length / 2 + 0.2, length / 2 - 0.2)
        a = random.uniform(0, 2 * math.pi)
        parts.append(cyl("Stub", radius * 0.25, radius * 0.9, (math.cos(a) * radius, y, radius + math.sin(a) * radius), "MR_Bark",
                         rot=(0, a + math.pi / 2, 0), verts=6))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def ramp(name, length, height, width=2.2):
    """Wedge ramp made of planks: rises from x=0 (ground) to x=length (height)."""
    clear_scene()
    parts = []
    planks = max(4, int(length / 0.42))
    angle = math.atan2(height, length)
    slope_len = math.hypot(length, height)
    for i in range(planks):
        t = (i + 0.5) / planks
        x = t * length
        z = t * height
        parts.append(box("Plank", (slope_len / planks * 0.92, width, 0.08), (x, 0, z + 0.04), "MR_Wood" if i % 2 == 0 else "MR_WoodDark", rot=(0, -angle, 0)))
    # support beams
    for side in (-1, 1):
        parts.append(box("Beam", (slope_len, 0.12, 0.12), (length / 2, side * (width / 2 - 0.1), height / 2 - 0.02), "MR_WoodDark", rot=(0, -angle, 0)))
        n = max(2, int(length / 1.1))
        for i in range(1, n + 1):
            t = i / (n + 0.5)
            x = t * length
            z = t * height
            parts.append(box("Post", (0.12, 0.12, max(0.05, z)), (x, side * (width / 2 - 0.1), z / 2), "MR_WoodDark"))
    parts.append(box("BackPanel", (0.1, width, height), (length - 0.05, 0, height / 2), "MR_WoodDark"))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def bridge_segment(name, length=4.0, width=2.4):
    clear_scene()
    parts = []
    planks = int(length / 0.4)
    for i in range(planks):
        x = -length / 2 + (i + 0.5) * (length / planks)
        parts.append(box("Plank", (length / planks * 0.9, width, 0.08), (x, 0, 0.04), "MR_Wood" if i % 3 else "MR_WoodDark"))
    for side in (-1, 1):
        parts.append(box("Beam", (length, 0.14, 0.16), (0, side * (width / 2 - 0.15), -0.08), "MR_WoodDark"))
        # railing
        parts.append(cyl("Rail", 0.03, length, (0, side * (width / 2 + 0.05), 0.6), "MR_WoodDark", rot=(0, math.pi / 2, 0), verts=6))
        for i in range(3):
            x = -length / 2 + 0.4 + i * (length - 0.8) / 2
            parts.append(box("RailPost", (0.08, 0.08, 0.64), (x, side * (width / 2 + 0.05), 0.32), "MR_WoodDark"))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def bridge_post(name, height=3.5):
    clear_scene()
    parts = [box("Post", (0.26, 0.26, height), (0, 0, -height / 2), "MR_WoodDark"),
             box("Cross", (0.14, 1.6, 0.14), (0, 0, -0.3), "MR_Wood")]
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def tree_pine(name, height=4.5, snow=False):
    clear_scene()
    parts = [cyl("Trunk", 0.14, height * 0.35, (0, 0, height * 0.175), "MR_Bark", verts=8)]
    layers = 3
    for i in range(layers):
        t = i / layers
        z = height * 0.3 + t * height * 0.6
        r = (1.0 - t * 0.6) * height * 0.26
        h = height * 0.35
        parts.append(cone("Layer", r, 0.0, h, (0, 0, z + h / 2), "MR_LeafDark" if i == 0 else "MR_Leaf", verts=9))
        if snow:
            parts.append(cone("Snow", r * 0.75, 0.0, h * 0.5, (0, 0, z + h * 0.62), "MR_Snow", verts=9))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def tree_round(name, height=3.8):
    clear_scene()
    parts = [cyl("Trunk", 0.16, height * 0.45, (0, 0, height * 0.225), "MR_Bark", verts=8)]
    random.seed(7)
    for i in range(5):
        a = i * 2 * math.pi / 5
        parts.append(sphere("Canopy", height * 0.22, (math.cos(a) * 0.45, math.sin(a) * 0.45, height * 0.62 + random.uniform(-0.1, 0.2)),
                            "MR_Leaf" if i % 2 else "MR_LeafLight", subdiv=1))
    parts.append(sphere("CanopyTop", height * 0.26, (0, 0, height * 0.78), "MR_Leaf", subdiv=1))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def bush(name):
    clear_scene()
    parts = []
    random.seed(3)
    for i in range(4):
        a = i * math.pi / 2
        parts.append(sphere("Blob", 0.35, (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.3), "MR_Leaf" if i % 2 else "MR_LeafLight", subdiv=1))
    parts.append(sphere("BlobTop", 0.38, (0, 0, 0.5), "MR_LeafLight", subdiv=1))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def cactus_tall(name, height=3.2):
    clear_scene()
    parts = [cyl("Body", 0.22, height, (0, 0, height / 2), "MR_Cactus", verts=10),
             sphere("Cap", 0.22, (0, 0, height), "MR_Cactus", subdiv=1)]
    for side, h in ((-1, 0.45), (1, 0.6)):
        parts.append(cyl("ArmH", 0.14, 0.7, (side * 0.4, 0, height * h), "MR_Cactus", rot=(0, math.pi / 2, 0), verts=8))
        parts.append(cyl("ArmV", 0.14, 1.0, (side * 0.7, 0, height * h + 0.5), "MR_Cactus", verts=8))
        parts.append(sphere("ArmCap", 0.14, (side * 0.7, 0, height * h + 1.0), "MR_Cactus", subdiv=1))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def cactus_small(name):
    clear_scene()
    o = sphere(name, 0.45, (0, 0, 0.42), "MR_Cactus", scale=(1, 1, 0.9), subdiv=2)
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def mesa_rock(name, width=3.0, height=2.0):
    clear_scene()
    parts = []
    layers = 4
    for i in range(layers):
        t = i / layers
        w = width * (1.0 - t * 0.25)
        h = height / layers
        parts.append(box("Layer", (w, w * 0.8, h), (0, 0, h / 2 + i * h), "MR_SandRock" if i % 2 else "MR_RockDark",
                         rot=(0, 0, random.uniform(-0.08, 0.08))))
    o = join(parts, name, origin=(0, 0, 0))
    displace_noise(o, 0.06, 11)
    shade_flat(o)
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def finish_gate(name, width=3.6, height=3.4):
    clear_scene()
    parts = []
    for side in (-1, 1):
        parts.append(cyl("Post", 0.12, height, (side * width / 2, 0, height / 2), "MR_Metal", verts=10))
        parts.append(box("Base", (0.5, 0.5, 0.2), (side * width / 2, 0, 0.1), "MR_Dark"))
    parts.append(box("Banner", (width + 0.3, 0.08, 0.7), (0, 0, height - 0.3), "MR_Banner"))
    # checkered strip under banner
    cells = 12
    for i in range(cells):
        x = -width / 2 + (i + 0.5) * width / cells
        for j in range(2):
            mat = "MR_Dark" if (i + j) % 2 == 0 else "MR_FlagWhite"
            parts.append(box("Check", (width / cells, 0.1, 0.2), (x, 0, height - 0.75 - j * 0.2), mat))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def checkpoint_flag(name, height=2.8):
    clear_scene()
    parts = [cyl("Pole", 0.05, height, (0, 0, height / 2), "MR_Metal", verts=8),
             box("Base", (0.4, 0.4, 0.12), (0, 0, 0.06), "MR_Dark")]
    flag = box("Flag", (0.9, 0.04, 0.5), (0.5, 0, height - 0.3), "MR_Flag")
    o = join(parts, name, origin=(0, 0, 0))
    flag.name = "Flag"
    parent_keep(flag, o)
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def coin(name):
    clear_scene()
    parts = [cyl("Disc", 0.42, 0.1, (0, 0, 0), "MR_Gold", rot=(math.pi / 2, 0, 0), verts=20),
             cyl("Inner", 0.3, 0.12, (0, 0, 0), "MR_GoldDark", rot=(math.pi / 2, 0, 0), verts=20),
             box("Bar", (0.1, 0.14, 0.34), (0, 0, 0), "MR_Gold")]
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def tire_stack(name):
    clear_scene()
    parts = []
    for i in range(3):
        parts.append(torus("Tire", 0.36, 0.14, (0, 0, 0.14 + i * 0.28), "MR_Rubber", seg=20, ring=8))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def barrel(name):
    clear_scene()
    parts = [cyl("Body", 0.38, 0.9, (0, 0, 0.45), "MR_Danger", verts=14),
             torus("RingA", 0.39, 0.03, (0, 0, 0.2), "MR_Dark", seg=14, ring=5),
             torus("RingB", 0.39, 0.03, (0, 0, 0.7), "MR_Dark", seg=14, ring=5)]
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Obstacles", name + ".fbx"))


def sign_arrow(name):
    clear_scene()
    parts = [cyl("Post", 0.05, 1.6, (0, 0, 0.8), "MR_WoodDark", verts=6),
             box("Board", (0.9, 0.06, 0.4), (0.1, 0, 1.5), "MR_Wood"),
             cone("Tip", 0.28, 0.0, 0.3, (0.7, 0, 1.5), "MR_Wood", verts=4, rot=(0, math.pi / 2, 0))]
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def palm_tree(name, height=5.0):
    clear_scene()
    parts = [cyl("Trunk", 0.18, height, (0.25, 0, height / 2), "MR_Bark", rot=(0, 0.1, 0), verts=8, r2=0.12)]
    for i in range(7):
        a = i * 2 * math.pi / 7
        parts.append(box("Frond", (1.9, 0.5, 0.06), (0.5 + math.cos(a) * 0.9, math.sin(a) * 0.9, height - 0.1),
                         "MR_Palm", rot=(0, 0.35, a)))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def fern(name):
    clear_scene()
    parts = []
    for i in range(6):
        a = i * math.pi / 3
        parts.append(box("Leaf", (0.9, 0.22, 0.03), (math.cos(a) * 0.4, math.sin(a) * 0.4, 0.3), "MR_LeafLight", rot=(0, -0.5, a)))
    o = join(parts, name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def snow_rock(name, radius, seed):
    clear_scene()
    o = sphere(name, radius, (0, 0, radius * 0.4), "MR_RockDark", scale=(1.1, 0.9, 0.7), subdiv=2)
    apply_transforms(o)
    displace_noise(o, radius * 0.15, seed)
    cap = sphere("SnowCap", radius * 0.95, (0, 0, radius * 0.55), "MR_Snow", scale=(1.0, 0.85, 0.35), subdiv=1)
    o = join([o, cap], name, origin=(0, 0, 0))
    export([o], os.path.join(ART, "Environments", name + ".fbx"))


def main():
    print("PROJECT", PROJECT)
    for v in range(3):
        build_bike(v)

    rock("rock_small", 0.42, 1)
    rock("rock_medium", 0.75, 2)
    rock("rock_large", 1.25, 3, flatten=0.8)
    rock("rock_desert_small", 0.45, 4, mat="MR_SandRock")
    rock("rock_desert_large", 1.3, 5, mat="MR_SandRock", flatten=0.85)
    rock_spiky("rock_spiky", 0.7, 6)
    log("log_small", 0.28, 2.6)
    log("log_large", 0.5, 3.0)
    ramp("ramp_small", 2.4, 0.8)
    ramp("ramp_medium", 3.6, 1.5)
    ramp("ramp_large", 5.0, 2.6)
    bridge_segment("bridge_segment")
    bridge_post("bridge_post")
    tree_pine("tree_pine")
    tree_pine("tree_pine_tall", height=6.5)
    tree_pine("tree_snow", height=5.0, snow=True)
    tree_round("tree_round")
    bush("bush")
    cactus_tall("cactus_tall")
    cactus_small("cactus_small")
    mesa_rock("mesa_rock")
    mesa_rock("mesa_rock_large", width=5.0, height=3.2)
    finish_gate("finish_gate")
    checkpoint_flag("checkpoint_flag")
    coin("coin")
    tire_stack("tire_stack")
    barrel("barrel")
    sign_arrow("sign_arrow")
    palm_tree("palm_tree")
    fern("fern")
    snow_rock("snow_rock", 0.8, 9)
    print("ALL_MODELS_DONE")


main()

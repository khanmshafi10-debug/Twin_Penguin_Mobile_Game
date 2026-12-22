"""Jungle asset pack (palm, rainforest giant, banana, monstera, bamboo),
modelled procedurally in Blender for the Forest / Jungle world.

Run headless from the project root:
  blender -b --python tools/blender_jungle_pack.py

Writes stylized low-poly GLBs next to the forest pack in
assets/game/models/forest/. Material names matter to the engine's prop
baker: avoid "light", "star", "glass", "lantern" or "glow" (those are drawn
self-lit); "trunk" names are normal lit wood.
"""
import math
import os
import random

import bpy

OUT = os.path.abspath("assets/game/models/forest")
os.makedirs(OUT, exist_ok=True)


def srgb(hexv):
    out = []
    for shift in (16, 8, 0):
        c = ((hexv >> shift) & 255) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


MATS = {}


def mat(name, hexv, rough=0.8):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = srgb(hexv)
    bsdf.inputs["Roughness"].default_value = rough
    MATS[name] = m
    return m


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()


def finish(obj, material, noise=0.0, noise_scale=0.6, seed=0):
    obj.data.materials.clear()
    obj.data.materials.append(material)
    for p in obj.data.polygons:
        p.use_smooth = False
    if noise > 0:
        tex = bpy.data.textures.new(f"n{seed}", "CLOUDS")
        tex.noise_scale = noise_scale
        mod = obj.modifiers.new("disp", "DISPLACE")
        mod.texture = tex
        mod.strength = noise
        mod.texture_coords = "GLOBAL"
    return obj


def ico(r, loc, sub=2, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.scale = scale
    return o


def cone(r1, r2, depth, loc, verts=8, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    return bpy.context.active_object


def cyl(r, depth, loc, verts=10, rot=(0, 0, 0), caps="NGON"):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot, end_fill_type=caps)
    return bpy.context.active_object


def segment(a, b, r, verts=8):
    """Cylinder from point a to point b."""
    ax, ay, az = a
    bx, by, bz = b
    dx, dy, dz = bx - ax, by - ay, bz - az
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    o = cyl(r, length, ((ax + bx) / 2, (ay + by) / 2, (az + bz) / 2), verts=verts)
    o.rotation_mode = "XYZ"
    o.rotation_euler = (0, math.acos(max(-1, min(1, dz / length))), math.atan2(dy, dx))
    return o


def leaf(length, width, base, yaw, pitch, material, droop=0.0, thick=0.05):
    """Long flattened leaf starting at `base`, pointing along yaw/pitch."""
    cx = base[0] + math.cos(yaw) * math.cos(pitch) * length / 2
    cy = base[1] + math.sin(yaw) * math.cos(pitch) * length / 2
    cz = base[2] + math.sin(pitch) * length / 2 - droop
    o = ico(0.5, (cx, cy, cz), 1, scale=(length, width, thick), rot=(0, -pitch, yaw))
    return finish(o, material)


def export(name):
    bpy.ops.object.select_all(action="SELECT")
    path = os.path.join(OUT, f"{name}.glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_apply=True, use_selection=False)
    print(f"[jungle] wrote {path}")


def palm():
    reset()
    bark = [mat("Palm_Trunk", 0x8A6A44), mat("Palm_Trunk_Ring", 0x6E5233)]
    pts, x, z = [], 0.0, 0.0
    for i in range(9):  # gently curved trunk
        pts.append((x, 0.0, z))
        x += 0.09 + i * 0.035
        z += 0.72
    for i in range(len(pts) - 1):
        finish(segment(pts[i], pts[i + 1], 0.24 - i * 0.012, verts=8), bark[i % 2])
    top = pts[-1]
    fronds = [mat("Palm_Frond", 0x3F8F2E), mat("Palm_Frond_Sun", 0x5DAE3A)]
    for i in range(11):
        a = i / 11 * math.tau + 0.2
        leaf(3.3, 0.95, (top[0], top[1], top[2] + 0.1), a, -0.3 - (i % 3) * 0.16, fronds[i % 2], droop=0.3, thick=0.06)
    for i in range(4):  # young fronds pointing up
        a = i / 4 * math.tau
        leaf(1.8, 0.6, (top[0], top[1], top[2] + 0.15), a, 0.75, fronds[1], thick=0.05)
    for i in range(3):
        a = i / 3 * math.tau
        finish(ico(0.17, (top[0] + math.cos(a) * 0.22, top[1] + math.sin(a) * 0.22, top[2] - 0.25), 1), mat("Coconut", 0x5A3A1E))
    export("jungle_palm")


def rainforest_tree():
    reset()
    random.seed(3)
    bark = mat("Kapok_Trunk", 0x7A6A55)
    finish(cone(0.55, 0.38, 7.0, (0, 0, 3.5), verts=10), bark, 0.06, 0.5, 2)
    for i in range(5):  # buttress roots
        a = i / 5 * math.tau
        fin = ico(0.5, (math.cos(a) * 0.55, math.sin(a) * 0.55, 0.55), 1, scale=(1.6, 0.18, 1.4), rot=(0, 0, a))
        finish(fin, bark)
    for a in (0.3, 2.4, 4.3):  # branches up to the canopy
        finish(segment((0, 0, 6.2), (math.cos(a) * 2.0, math.sin(a) * 2.0, 7.6), 0.16, verts=6), bark)
    canopy = [mat("Kapok_Leaf_Deep", 0x245E22), mat("Kapok_Leaf", 0x357A2B), mat("Kapok_Leaf_Sun", 0x4E9634)]
    blobs = [(0, 0, 8.2, 2.6), (2.0, 0.6, 7.8, 1.9), (-1.9, 0.9, 7.9, 1.9), (0.5, -2.0, 7.9, 1.9),
             (-1.0, -1.4, 8.4, 1.6), (1.2, 1.9, 8.3, 1.5)]
    for i, (x, y, z, r) in enumerate(blobs):
        finish(ico(r, (x, y, z), 2, scale=(1, 1, 0.55)), canopy[i % 3], 0.28, 0.9, 10 + i)
    vine = mat("Vine_Leaf", 0x3E7F2A)
    for i in range(5):  # hanging lianas
        a = random.random() * math.tau
        rr = 1.2 + random.random() * 1.8
        length = 2.2 + random.random() * 2.6
        finish(cyl(0.035, length, (math.cos(a) * rr, math.sin(a) * rr, 7.3 - length / 2), verts=4), vine)
        finish(ico(0.12, (math.cos(a) * rr, math.sin(a) * rr, 7.3 - length), 1), vine)
    export("jungle_tree")


def banana():
    reset()
    finish(cone(0.2, 0.15, 1.9, (0, 0, 0.95), verts=8), mat("Banana_Trunk", 0x6F8E3A))
    leaves = [mat("Banana_Leaf", 0x58A83A), mat("Banana_Leaf_Pale", 0x7CC04A)]
    for i in range(9):
        a = i / 9 * math.tau
        leaf(2.5, 1.0, (0, 0, 1.85), a, 0.6 - (i % 3) * 0.3, leaves[i % 2], droop=0.15, thick=0.05)
    fruit = mat("Banana_Fruit", 0xE8C93A, rough=0.5)
    for i in range(6):
        a = i / 6 * math.tau
        finish(ico(0.09, (0.25 + math.cos(a) * 0.1, math.sin(a) * 0.1, 1.25 + (i % 3) * 0.1), 1, scale=(1, 1, 2.2)), fruit)
    export("jungle_banana")


def monstera():
    reset()
    stems = mat("Monstera_Stem", 0x3D7A2A)
    leaves = [mat("Monstera_Leaf", 0x1F6B2C), mat("Monstera_Leaf_Sun", 0x2F8A38)]
    for i in range(7):
        a = i / 7 * math.tau + 0.3
        r = 0.6 + (i % 2) * 0.3
        h = 0.9 + (i % 3) * 0.28
        tip = (math.cos(a) * r, math.sin(a) * r, h)
        finish(segment((0, 0, 0.02), tip, 0.03, verts=4), stems)
        # big heart-shaped leaf: two lobes side by side, tilted outwards
        for side in (-1, 1):
            lx = tip[0] + math.cos(a) * 0.45 + math.cos(a + math.pi / 2) * side * 0.26
            ly = tip[1] + math.sin(a) * 0.45 + math.sin(a + math.pi / 2) * side * 0.26
            o = ico(0.5, (lx, ly, tip[2] - 0.05), 1, scale=(0.95, 0.66, 0.06), rot=(0, 0.45, a))
            finish(o, leaves[i % 2])
    export("jungle_monstera")


def bamboo():
    reset()
    random.seed(9)
    stalk = [mat("Bamboo_Stalk", 0x8DB548), mat("Bamboo_Node", 0x5E7F2E)]
    leafm = mat("Bamboo_Leaf", 0x6CB043)
    for k in range(5):
        a = k / 5 * math.tau + random.random() * 0.4
        r = 0.18 + random.random() * 0.28
        x, y = math.cos(a) * r, math.sin(a) * r
        h = 3.2 + random.random() * 1.6
        lean = (random.random() - 0.5) * 0.12
        # One tube per stalk, a few joint rings and leaves (kept light: placed many times).
        finish(cyl(0.075, h, (x, y, h / 2), verts=6, caps="NOTHING"), stalk[0])
        for j in range(1, 4):
            finish(cyl(0.086, 0.06, (x, y, h * j / 4), verts=6, caps="NOTHING"), stalk[1])
        for s in (-1, 1):
            leaf(0.55, 0.12, (x, y, h * 0.8), a + s * 1.2, -0.25, leafm, thick=0.02)
    export("jungle_bamboo")


for build in (palm, rainforest_tree, banana, monstera, bamboo):
    build()
print("[jungle] done")

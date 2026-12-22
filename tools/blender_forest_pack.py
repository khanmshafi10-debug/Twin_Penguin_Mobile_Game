"""Enchanted Forest asset pack, modelled procedurally in Blender.

Run headless from the project root:
  blender -b --python tools/blender_forest_pack.py

Writes stylized low-poly GLBs to assets/game/models/forest/. Material names
matter to the engine's prop baker: names containing "glow" are drawn as
self-lit (glowing mushrooms); everything else is a normal lit surface.
Avoid "light", "star", "glass" or "lantern" in other names.
"""
import math
import os
import random

import bpy

OUT = os.path.abspath("assets/game/models/forest")
os.makedirs(OUT, exist_ok=True)


def srgb(hexv):
    """sRGB hex -> linear RGBA for Principled BSDF / glTF."""
    out = []
    for shift in (16, 8, 0):
        c = ((hexv >> shift) & 255) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


MATS = {}


def mat(name, hexv, rough=0.8, glow=False):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = srgb(hexv)
    bsdf.inputs["Roughness"].default_value = rough
    if glow:
        bsdf.inputs["Emission Color"].default_value = srgb(hexv)
        bsdf.inputs["Emission Strength"].default_value = 2.0
    MATS[name] = m
    return m


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()


def finish(obj, material, noise=0.0, noise_scale=0.6, seed=0):
    obj.data.materials.clear()
    obj.data.materials.append(material)
    for p in obj.data.polygons:
        p.use_smooth = False  # faceted low-poly look
    if noise > 0:
        tex = bpy.data.textures.new(f"n{seed}", "CLOUDS")
        tex.noise_scale = noise_scale
        mod = obj.modifiers.new("disp", "DISPLACE")
        mod.texture = tex
        mod.strength = noise
        mod.texture_coords = "GLOBAL"
    return obj


def ico(r, loc, sub=2, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    return o


def cone(r1, r2, depth, loc, verts=8, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    return bpy.context.active_object


def cyl(r, depth, loc, verts=10, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    return bpy.context.active_object


def export(name):
    bpy.ops.object.select_all(action="SELECT")
    path = os.path.join(OUT, f"{name}.glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_apply=True, use_selection=False)
    print(f"[forest] wrote {path}")


def oak():
    reset()
    random.seed(1)
    bark = mat("Oak_Trunk", 0x6B4A2F)
    t = finish(cone(0.42, 0.26, 3.4, (0, 0, 1.7), verts=9), bark, 0.05, 0.4, 1)
    for a in (0.6, 2.6, 4.4):
        b = finish(cyl(0.11, 1.5, (math.cos(a) * 0.45, math.sin(a) * 0.45, 2.9), verts=6,
                       rot=(math.sin(a) * 0.9, -math.cos(a) * 0.9, 0)), bark)
    leaf = [mat("Oak_Leaf_Deep", 0x2F6B27), mat("Oak_Leaf", 0x45892F), mat("Oak_Leaf_Sun", 0x6BA83A)]
    blobs = [(0, 0, 4.6, 1.9), (1.1, 0.4, 4.0, 1.4), (-1.0, 0.6, 4.1, 1.4), (0.3, -1.1, 4.2, 1.4),
             (-0.4, -0.2, 5.6, 1.4), (0.8, 0.9, 5.0, 1.1)]
    for i, (x, y, z, r) in enumerate(blobs):
        finish(ico(r, (x, y, z), 2), leaf[i % 3], 0.32, 0.9, 10 + i)
    export("forest_oak")


def fir():
    reset()
    bark = mat("Fir_Trunk", 0x5A3B24)
    finish(cyl(0.22, 1.6, (0, 0, 0.8), verts=8), bark)
    greens = [mat("Fir_Leaf_Deep", 0x1C4A2A), mat("Fir_Leaf", 0x2A6236)]
    layers = [(2.1, 2.2, 1.6), (1.75, 2.0, 2.8), (1.4, 1.9, 3.9), (1.05, 1.8, 5.0), (0.7, 1.7, 6.0), (0.38, 1.4, 7.0)]
    for i, (r, h, z) in enumerate(layers):
        finish(cone(r, 0.0, h, (0, 0, z), verts=9), greens[i % 2], 0.12, 0.5, 20 + i)
    export("forest_fir")


def birch():
    reset()
    white = mat("Birch_Trunk", 0xECE7DA)
    mark = mat("Birch_Mark", 0x2C2B29)
    finish(cyl(0.17, 4.6, (0, 0, 2.3), verts=10), white)
    for z in (0.7, 1.4, 2.2, 3.0, 3.7):
        finish(cyl(0.178, 0.07, (0, 0, z), verts=10), mark)
    leaves = [mat("Birch_Leaf", 0x86BB45), mat("Birch_Leaf_Pale", 0xA8CE5E)]
    for i, (x, y, z, r) in enumerate([(0, 0, 5.0, 1.2), (0.6, 0.3, 4.4, 0.95), (-0.6, -0.2, 4.5, 0.95), (0.1, 0.1, 5.9, 0.85)]):
        finish(ico(r, (x, y, z), 2), leaves[i % 2], 0.22, 0.8, 30 + i)
    export("forest_birch")


def bush():
    reset()
    greens = [mat("Bush_Leaf", 0x3E8734), mat("Bush_Leaf_Sun", 0x58A03F)]
    for i, (x, y, z, r) in enumerate([(0, 0, 0.45, 0.7), (0.55, 0.2, 0.38, 0.55), (-0.5, 0.1, 0.36, 0.55), (0.1, -0.45, 0.35, 0.5), (0.1, 0.4, 0.6, 0.45)]):
        finish(ico(r, (x, y, z), 2), greens[i % 2], 0.15, 0.7, 40 + i)
    berry = mat("Bush_Berry", 0xD8323C, rough=0.4)
    random.seed(4)
    for i in range(9):
        a = random.random() * math.tau
        finish(ico(0.07, (math.cos(a) * 0.62, math.sin(a) * 0.62, 0.35 + random.random() * 0.5), 1), berry)
    export("forest_bush")


def fern():
    reset()
    greens = [mat("Fern_Leaf", 0x4E9B38), mat("Fern_Leaf_Deep", 0x3A7E2C)]
    for i in range(8):
        a = i / 8 * math.tau
        frond = cone(0.09, 0.0, 1.1, (math.cos(a) * 0.38, math.sin(a) * 0.38, 0.32), verts=4,
                     rot=(math.sin(a) * 1.05, -math.cos(a) * 1.05, a))
        frond.scale = (1.0, 0.25, 1.0)
        finish(frond, greens[i % 2])
    export("forest_fern")


def grass():
    reset()
    greens = [mat("Grass_Blade", 0x5CA83C), mat("Grass_Blade_Sun", 0x7CBF48)]
    random.seed(7)
    for i in range(11):
        a = random.random() * math.tau
        r = random.random() * 0.28
        h = 0.35 + random.random() * 0.3
        tilt = 0.25 + random.random() * 0.3
        finish(cone(0.035, 0.0, h, (math.cos(a) * r, math.sin(a) * r, h / 2), verts=3,
                    rot=(math.sin(a) * tilt, -math.cos(a) * tilt, 0)), greens[i % 2])
    export("forest_grass")


def toadstool(x, y, s, cap, stem, dot, dots=6):
    # Kept light: these are placed by the dozen along every forest segment.
    finish(cyl(0.11 * s, 0.5 * s, (x, y, 0.25 * s), verts=6), stem)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=9, ring_count=4, radius=0.36 * s, location=(x, y, 0.5 * s))
    c = bpy.context.active_object
    c.scale = (1, 1, 0.62)
    finish(c, cap)
    if dot is not None:
        for k in range(dots):
            a = k / max(1, dots) * math.tau + 0.4
            finish(ico(0.055 * s, (x + math.cos(a) * 0.22 * s, y + math.sin(a) * 0.22 * s, 0.68 * s), 1, (1, 1, 0.5)), dot)


def mushrooms():
    reset()
    cap = mat("Shroom_Cap", 0xD7263D, rough=0.45)
    stem = mat("Shroom_Stem", 0xF3EBDA)
    dot = mat("Shroom_Dot", 0xFFFFFF)
    toadstool(0, 0, 1.0, cap, stem, dot, dots=4)
    toadstool(0.42, 0.18, 0.62, cap, stem, dot, dots=2)
    toadstool(-0.32, 0.3, 0.48, cap, stem, None)
    export("forest_mushroom")


def glowshrooms():
    reset()
    cap = mat("Glow_Shroom_Cap", 0x4FD8FF, rough=0.3, glow=True)
    stem = mat("Shroom_Pale_Stem", 0xC8DDEA)
    toadstool(0, 0, 0.85, cap, stem, None)
    toadstool(0.36, -0.12, 0.6, cap, stem, None)
    toadstool(-0.3, 0.22, 0.5, cap, stem, None)
    toadstool(0.1, 0.38, 0.38, cap, stem, None)
    export("forest_glowshroom")


def rock():
    reset()
    finish(ico(0.9, (0, 0, 0.55), 1, (1.35, 1.0, 0.75)), mat("Rock_Gray", 0x7E858C), 0.18, 0.7, 50)
    finish(ico(0.62, (0.1, 0.05, 1.02), 1, (1.25, 0.95, 0.35)), mat("Rock_Moss", 0x4C7A33), 0.08, 0.6, 51)
    export("forest_rock")


def log():
    reset()
    bark = mat("Log_Trunk", 0x5E4129)
    finish(cyl(0.32, 2.6, (0, 0, 0.32), verts=10, rot=(0, math.pi / 2, 0)), bark)
    ring = mat("Log_Ring", 0xC9A06A)
    for x in (-1.305, 1.305):
        finish(cyl(0.29, 0.02, (x, 0, 0.32), verts=10, rot=(0, math.pi / 2, 0)), ring)
    moss = ico(0.55, (0, 0, 0.6), 1, (2.2, 0.55, 0.22))
    finish(moss, mat("Log_Moss", 0x4F8A35), 0.04, 0.5, 60)
    export("forest_log")


def stump():
    reset()
    bark = mat("Stump_Trunk", 0x5C3F27)
    finish(cyl(0.48, 0.6, (0, 0, 0.3), verts=11), bark)
    finish(cyl(0.44, 0.02, (0, 0, 0.61), verts=11), mat("Stump_Ring", 0xC9A06A))
    for k in range(4):
        a = k / 4 * math.tau + 0.3
        finish(cone(0.16, 0.04, 0.7, (math.cos(a) * 0.5, math.sin(a) * 0.5, 0.1), verts=6,
                    rot=(math.sin(a) * 1.25, -math.cos(a) * 1.25, 0)), bark)
    toadstool(0.15, 0.1, 0.35, mat("Shroom_Cap", 0xD7263D, rough=0.45), mat("Shroom_Stem", 0xF3EBDA), None)
    bpy.ops.object.select_all(action="DESELECT")
    export("forest_stump")


def flowers():
    reset()
    stem = mat("Flower_Stem", 0x4E9638)
    petals = [mat("Petal_Yellow", 0xFFD23F), mat("Petal_Violet", 0xA66BFF), mat("Petal_Pink", 0xFF7BAC), mat("Petal_White", 0xF7F4EE)]
    random.seed(9)
    for i in range(10):
        a = random.random() * math.tau
        r = 0.15 + random.random() * 0.55
        x, y = math.cos(a) * r, math.sin(a) * r
        h = 0.3 + random.random() * 0.25
        finish(cyl(0.015, h, (x, y, h / 2), verts=5), stem)
        finish(ico(0.08, (x, y, h + 0.03), 1, (1, 1, 0.55)), petals[i % 4])
    for i in range(5):
        a = i / 5 * math.tau
        leaf = cone(0.08, 0.0, 0.35, (math.cos(a) * 0.3, math.sin(a) * 0.3, 0.05), verts=4,
                    rot=(math.sin(a) * 1.3, -math.cos(a) * 1.3, a))
        leaf.scale = (1, 0.3, 1)
        finish(leaf, stem)
    export("forest_flowers")


import sys
ONLY = [a for a in sys.argv[sys.argv.index("--") + 1:]] if "--" in sys.argv else []
for build in (oak, fir, birch, bush, fern, grass, mushrooms, glowshrooms, rock, log, stump, flowers):
    if not ONLY or build.__name__ in ONLY:
        build()
print("[forest] asset pack complete")

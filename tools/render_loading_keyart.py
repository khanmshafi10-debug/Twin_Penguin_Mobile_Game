"""Renders the HD loading-screen key art (aurora night, snowy chalets, the twin
penguins) using the game's own GLB models.

Run from the project root:
    blender -b --python tools/render_loading_keyart.py -- <out.png> [scale]
Then tools/finish_keyart.py adds bloom and writes assets/ui/loading_keyart.jpg.
"""
import math
import os
import random
import sys

import bpy
from mathutils import Vector, noise

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(ARGS[0] if ARGS else "keyart_raw.png")
SCALE = float(ARGS[1]) if len(ARGS) > 1 else 1.0
ROOT = os.path.abspath(".")
MODELS = os.path.join(ROOT, "assets", "game", "models")
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
scene.render.resolution_x = int(2400 * SCALE)
scene.render.resolution_y = int(1080 * SCALE)
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = OUT
try:
    scene.eevee.taa_render_samples = 64
except Exception:
    pass
for attr, val in (("use_raytracing", True), ("use_shadows", True), ("use_gtao", True)):
    try:
        setattr(scene.eevee, attr, val)
    except Exception:
        pass
try:
    scene.view_settings.view_transform = "AgX"
    for look in ("AgX - Punchy", "Punchy"):
        try:
            scene.view_settings.look = look
            break
        except Exception:
            pass
except Exception:
    pass


def nodes_of(idblock):
    try:
        idblock.use_nodes = True
    except Exception:
        pass
    nt = idblock.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    return nt


def new_mat(name):
    m = bpy.data.materials.new(name)
    return m, nodes_of(m)


def link(nt, a, b):
    nt.links.new(a, b)


def haze(nt, color_out, start=30.0, end=260.0, top=0.78, haze_col=(0.20, 0.27, 0.55, 1)):
    """Atmospheric perspective: blend toward the night haze by camera depth."""
    cam = nt.nodes.new("ShaderNodeCameraData")
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = start
    mr.inputs["From Max"].default_value = end
    mr.inputs["To Max"].default_value = top
    link(nt, cam.outputs["View Z Depth"], mr.inputs["Value"])
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    link(nt, mr.outputs["Result"], mix.inputs["Factor"])
    link(nt, color_out, mix.inputs[6])
    mix.inputs[7].default_value = haze_col
    return mix.outputs[2]


def principled(name, color, rough=0.6, use_haze=True, **haze_kw):
    m, nt = new_mat(name)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = rough
    rgb = nt.nodes.new("ShaderNodeRGB")
    rgb.outputs[0].default_value = color
    col = rgb.outputs[0]
    if use_haze:
        col = haze(nt, col, **haze_kw)
    link(nt, col, bsdf.inputs["Base Color"])
    link(nt, bsdf.outputs[0], out.inputs[0])
    return m


# ---------------------------------------------------------------- world sky
world = bpy.data.worlds.new("Night")
scene.world = world
nt = nodes_of(world)
out = nt.nodes.new("ShaderNodeOutputWorld")
bg = nt.nodes.new("ShaderNodeBackground")
tc = nt.nodes.new("ShaderNodeTexCoord")
sep = nt.nodes.new("ShaderNodeSeparateXYZ")
link(nt, tc.outputs["Generated"], sep.inputs[0])
ramp = nt.nodes.new("ShaderNodeValToRGB")
cr = ramp.color_ramp
cr.elements[0].position = 0.0
cr.elements[0].color = (0.16, 0.20, 0.52, 1)
cr.elements[1].position = 0.55
cr.elements[1].color = (0.010, 0.016, 0.075, 1)
e = cr.elements.new(0.16)
e.color = (0.055, 0.075, 0.26, 1)
link(nt, sep.outputs["Z"], ramp.inputs[0])
# stars
vor = nt.nodes.new("ShaderNodeTexVoronoi")
vor.inputs["Scale"].default_value = 260
link(nt, tc.outputs["Generated"], vor.inputs["Vector"])
lt = nt.nodes.new("ShaderNodeMath")
lt.operation = "LESS_THAN"
lt.inputs[1].default_value = 0.075
link(nt, vor.outputs["Distance"], lt.inputs[0])
sc = nt.nodes.new("ShaderNodeSeparateColor")
link(nt, vor.outputs["Color"], sc.inputs[0])
gt = nt.nodes.new("ShaderNodeMath")
gt.operation = "GREATER_THAN"
gt.inputs[1].default_value = 0.72
link(nt, sc.outputs[0], gt.inputs[0])
m1 = nt.nodes.new("ShaderNodeMath")
m1.operation = "MULTIPLY"
link(nt, lt.outputs[0], m1.inputs[0])
link(nt, gt.outputs[0], m1.inputs[1])
fade = nt.nodes.new("ShaderNodeMapRange")
fade.inputs["From Min"].default_value = 0.08
fade.inputs["From Max"].default_value = 0.3
link(nt, sep.outputs["Z"], fade.inputs["Value"])
m2 = nt.nodes.new("ShaderNodeMath")
m2.operation = "MULTIPLY"
link(nt, m1.outputs[0], m2.inputs[0])
link(nt, fade.outputs["Result"], m2.inputs[1])
m3 = nt.nodes.new("ShaderNodeMath")
m3.operation = "MULTIPLY"
m3.inputs[1].default_value = 3.5
link(nt, m2.outputs[0], m3.inputs[0])
add = nt.nodes.new("ShaderNodeMix")
add.data_type = "RGBA"
add.blend_type = "ADD"
add.inputs["Factor"].default_value = 1.0
link(nt, ramp.outputs[0], add.inputs[6])
link(nt, m3.outputs[0], add.inputs[7])
link(nt, add.outputs[2], bg.inputs["Color"])
bg.inputs["Strength"].default_value = 1.0
link(nt, bg.outputs[0], out.inputs[0])


# ---------------------------------------------------------------- terrain
def grid(name, x0, x1, y0, y1, nx, ny, height_fn, mat):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=nx, y_subdivisions=ny, size=1)
    o = bpy.context.active_object
    o.name = name
    for v in o.data.vertices:
        u, w = v.co.x + 0.5, v.co.y + 0.5
        x = x0 + (x1 - x0) * u
        y = y0 + (y1 - y0) * w
        v.co = (x, y, height_fn(x, y))
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.materials.append(mat)
    return o


def smooth(t, a, b):
    t = max(0.0, min(1.0, (t - a) / (b - a)))
    return t * t * (3 - 2 * t)


snow_m, nt = new_mat("Snow")
o_ = nt.nodes.new("ShaderNodeOutputMaterial")
b_ = nt.nodes.new("ShaderNodeBsdfPrincipled")
b_.inputs["Roughness"].default_value = 0.5
rgb = nt.nodes.new("ShaderNodeRGB")
rgb.outputs[0].default_value = (0.80, 0.87, 1.0, 1)
link(nt, haze(nt, rgb.outputs[0], start=25, end=180, top=0.55), b_.inputs["Base Color"])
try:
    b_.inputs["Subsurface Weight"].default_value = 0.15
except Exception:
    pass
bump = nt.nodes.new("ShaderNodeBump")
bump.inputs["Strength"].default_value = 0.15
nz = nt.nodes.new("ShaderNodeTexNoise")
nz.inputs["Scale"].default_value = 3.0
link(nt, nz.outputs["Fac"], bump.inputs["Height"])
link(nt, bump.outputs[0], b_.inputs["Normal"])
link(nt, b_.outputs[0], o_.inputs[0])


def ground_h(x, y):
    d = math.hypot(x, y * 0.6)
    drift = noise.noise(Vector((x / 7.0, y / 7.0, 0.3))) * 0.6 + noise.noise(Vector((x / 2.5, y / 2.5, 1.7))) * 0.12
    return drift * smooth(d, 3.0, 14.0) + 2.5 * smooth(y, 40, 90) * (0.6 + 0.4 * noise.noise(Vector((x / 20, y / 20, 4))))


grid("Ground", -160, 160, -20, 110, 220, 120, ground_h, snow_m)

# mountains: ridged peaks, tallest to the sides so the aurora shows around the logo
mtn_m, nt = new_mat("Mountain")
o_ = nt.nodes.new("ShaderNodeOutputMaterial")
b_ = nt.nodes.new("ShaderNodeBsdfPrincipled")
b_.inputs["Roughness"].default_value = 0.7
geo = nt.nodes.new("ShaderNodeNewGeometry")
sxyz = nt.nodes.new("ShaderNodeSeparateXYZ")
link(nt, geo.outputs["Normal"], sxyz.inputs[0])
nz = nt.nodes.new("ShaderNodeTexNoise")
nz.inputs["Scale"].default_value = 0.08
addn = nt.nodes.new("ShaderNodeMath")
addn.operation = "ADD"
link(nt, sxyz.outputs["Z"], addn.inputs[0])
mul = nt.nodes.new("ShaderNodeMath")
mul.operation = "MULTIPLY_ADD"
mul.inputs[1].default_value = 0.35
mul.inputs[2].default_value = -0.17
link(nt, nz.outputs["Fac"], mul.inputs[0])
link(nt, mul.outputs[0], addn.inputs[1])
rp = nt.nodes.new("ShaderNodeValToRGB")
rp.color_ramp.elements[0].position = 0.60
rp.color_ramp.elements[0].color = (0.10, 0.12, 0.22, 1)
rp.color_ramp.elements[1].position = 0.70
rp.color_ramp.elements[1].color = (0.78, 0.85, 1.0, 1)
link(nt, addn.outputs[0], rp.inputs[0])
link(nt, haze(nt, rp.outputs[0], start=60, end=330, top=0.72), b_.inputs["Base Color"])
link(nt, b_.outputs[0], o_.inputs[0])


def mtn_h(x, y):
    p = Vector((x / 52.0, y / 52.0, 2.0))
    r = noise.ridged_multi_fractal(p, 1.0, 2.1, 5, 1.0, 2.0)
    side = 0.42 + 0.58 * smooth(abs(x), 18, 80)
    rise = smooth(y, 80, 130)
    return (r * 24.0 + 4.0) * side * rise + 2.0 * rise


grid("Mountains", -330, 330, 75, 330, 320, 120, mtn_h, mtn_m)

# ---------------------------------------------------------------- aurora
def aurora(name, y0, z0, height, amp, phase, hue_shift, strength):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=220, y_subdivisions=8, size=1)
    o = bpy.context.active_object
    o.name = name
    for v in o.data.vertices:
        u, w = v.co.x + 0.5, v.co.y + 0.5
        x = -420 + 840 * u
        fold = math.sin(x / 55.0 + phase) * amp + noise.noise(Vector((x / 40.0, phase, 0))) * amp * 0.6
        v.co = (x, y0 + fold, z0 + w * height + math.sin(x / 90.0 + phase * 2) * height * 0.18)
    m, nt = new_mat(name + "_M")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sp = nt.nodes.new("ShaderNodeSeparateXYZ")
    link(nt, tc.outputs["UV"], sp.inputs[0])
    vr = nt.nodes.new("ShaderNodeValToRGB")  # vertical intensity
    els = vr.color_ramp.elements
    els[0].position, els[0].color = 0.0, (0, 0, 0, 1)
    els[1].position, els[1].color = 1.0, (0, 0, 0, 1)
    for pos, val in ((0.04, 1.0), (0.22, 0.4), (0.55, 0.08)):
        el = vr.color_ramp.elements.new(pos)
        el.color = (val, val, val, 1)
    link(nt, sp.outputs["Y"], vr.inputs[0])
    cmb = nt.nodes.new("ShaderNodeCombineXYZ")  # vertical streaks
    mx = nt.nodes.new("ShaderNodeMath")
    mx.operation = "MULTIPLY"
    mx.inputs[1].default_value = 140.0
    link(nt, sp.outputs["X"], mx.inputs[0])
    link(nt, mx.outputs[0], cmb.inputs["X"])
    link(nt, sp.outputs["Y"], cmb.inputs["Y"])
    cmb.inputs["Z"].default_value = phase
    st = nt.nodes.new("ShaderNodeTexNoise")
    st.inputs["Scale"].default_value = 1.0
    st.inputs["Detail"].default_value = 3.0
    link(nt, cmb.outputs[0], st.inputs["Vector"])
    sr = nt.nodes.new("ShaderNodeMapRange")
    sr.inputs["From Min"].default_value = 0.35
    sr.inputs["From Max"].default_value = 0.72
    link(nt, st.outputs["Fac"], sr.inputs["Value"])
    big = nt.nodes.new("ShaderNodeTexNoise")  # large brightness variation
    big.inputs["Scale"].default_value = 3.0
    link(nt, tc.outputs["UV"], big.inputs["Vector"])
    br = nt.nodes.new("ShaderNodeMapRange")
    br.inputs["From Min"].default_value = 0.44
    br.inputs["From Max"].default_value = 0.62
    br.inputs["To Min"].default_value = 0.0
    link(nt, big.outputs["Fac"], br.inputs["Value"])
    a1 = nt.nodes.new("ShaderNodeMath")
    a1.operation = "MULTIPLY"
    link(nt, vr.outputs[0], a1.inputs[0])
    link(nt, sr.outputs["Result"], a1.inputs[1])
    a2 = nt.nodes.new("ShaderNodeMath")
    a2.operation = "MULTIPLY"
    link(nt, a1.outputs[0], a2.inputs[0])
    link(nt, br.outputs["Result"], a2.inputs[1])
    cc = nt.nodes.new("ShaderNodeValToRGB")  # colour by height
    ce = cc.color_ramp.elements
    ce[0].position, ce[0].color = 0.0, (0.15, 1.0, 0.55 + hue_shift, 1)
    ce[1].position, ce[1].color = 1.0, (0.62, 0.28, 1.0, 1)
    mid = cc.color_ramp.elements.new(0.42)
    mid.color = (0.08, 0.85, 1.0, 1)
    link(nt, sp.outputs["Y"], cc.inputs[0])
    em = nt.nodes.new("ShaderNodeEmission")
    link(nt, cc.outputs[0], em.inputs["Color"])
    sm = nt.nodes.new("ShaderNodeMath")
    sm.operation = "MULTIPLY"
    sm.inputs[1].default_value = strength
    link(nt, a2.outputs[0], sm.inputs[0])
    link(nt, sm.outputs[0], em.inputs["Strength"])
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    ad = nt.nodes.new("ShaderNodeAddShader")
    link(nt, em.outputs[0], ad.inputs[0])
    link(nt, tr.outputs[0], ad.inputs[1])
    link(nt, ad.outputs[0], out.inputs[0])
    for attr, val in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(m, attr, val)
        except Exception:
            pass
    m.use_backface_culling = False
    o.data.materials.append(m)
    try:
        o.visible_shadow = False
    except Exception:
        pass
    return o


aurora("AuroraA", 430, 52, 90, 45, 0.3, 0.0, 3.2)
aurora("AuroraB", 540, 105, 90, 60, 2.1, 0.1, 2.4)



# ---------------------------------------------------------------- game models
def load_asset(path, name, height):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    shapes = {pb.custom_shape for o in new if o.type == "ARMATURE" for pb in o.pose.bones if pb.custom_shape}
    for o in shapes:  # the importer's bone-display shapes would render as big balls
        new.remove(o)
        bpy.data.objects.remove(o, do_unlink=True)
    for o in new:  # freeze rigged models in their modelled (bind) pose
        for md in list(getattr(o, "modifiers", [])):
            if md.type == "ARMATURE":
                o.modifiers.remove(md)
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in new if o.type == "MESH" for c in o.bound_box]
    minx, maxx = min(p.x for p in pts), max(p.x for p in pts)
    miny, maxy = min(p.y for p in pts), max(p.y for p in pts)
    minz, maxz = min(p.z for p in pts), max(p.z for p in pts)
    s = height / max(1e-4, maxz - minz)
    coll = bpy.data.collections.new(name)
    root = bpy.data.objects.new(name + "_root", None)
    coll.objects.link(root)
    for o in new:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        coll.objects.link(o)
        if o.parent is None:
            o.parent = root
        if o.type == "MESH":
            for p in o.data.polygons:
                p.use_smooth = True
    root.scale = (s, s, s)
    root.location = (-(minx + maxx) / 2 * s, -(miny + maxy) / 2 * s, -minz * s)
    return coll


def put(coll, loc, rz=0.0, sc=1.0):
    e = bpy.data.objects.new(coll.name + "_i", None)
    e.instance_type = "COLLECTION"
    e.instance_collection = coll
    e.location = loc
    e.rotation_euler = (0, 0, rz)
    e.scale = (sc, sc, sc)
    scene.collection.objects.link(e)
    return e


P = lambda *a: os.path.join(MODELS, *a)
left = load_asset(P("props", "Classic_Penguin_Master.glb"), "PenguinL", 1.5)
right = load_asset(P("props", "Scarf_Penguin.glb"), "PenguinR", 1.5)
put(left, (-0.98, 0.0, 0.0), math.radians(16))
put(right, (0.98, 0.15, 0.0), math.radians(-16))

chalet = load_asset(P("alpine", "alpine-chalet-47d59e.glb"), "Chalet", 5.2)
hut = load_asset(P("alpine", "mountain-refuge-hut-32ab1e.glb"), "Hut", 4.0)
spruce = load_asset(P("alpine", "snow-laden-spruce-36716e.glb"), "Spruce", 6.0)
pine_l = load_asset(P("props", "Prop_Pine_Snow_L.glb"), "PineL", 5.0)
pine_m = load_asset(P("props", "Prop_Pine_Snow_M.glb"), "PineM", 3.6)
lantern = load_asset(P("props", "Prop_Lantern_Post.glb"), "Lantern", 2.2)
snowman = load_asset(P("props", "Prop_Snowman.glb"), "Snowman", 1.5)
rock = load_asset(P("props", "Prop_Snow_Rock.glb"), "Rock", 0.9)

put(chalet, (-8.6, 15.0, 0.0), math.radians(-28))
put(hut, (9.4, 18.0, 0.0), math.radians(24))
put(snowman, (-3.7, 5.2, 0.0), math.radians(20))

lantern_heads = []
for side in (-1, 1):
    for i, y in enumerate((8.0, 14.0, 20.0, 26.0)):
        x = side * (3.6 + i * 0.45)
        put(lantern, (x, y, 0.0), 0.0)
        lantern_heads.append((x, y, 1.8))

trees = []
for _ in range(150):
    x = random.uniform(-70, 70)
    y = random.uniform(9, 85)
    if abs(x) < 4.2 + y * 0.12:
        continue  # keep the path and the penguins clear
    if math.hypot(x + 8.6, y - 15) < 5 or math.hypot(x - 9.4, y - 18) < 4.5:
        continue
    trees.append((x, y))
for x, y in trees:
    coll = random.choice((spruce, pine_l, pine_m, spruce))
    put(coll, (x, y, ground_h(x, y) - 0.1), random.uniform(0, math.tau), random.uniform(0.75, 1.3))
for x in (-11.5, 12.0, -14.0):
    y = random.uniform(6, 9)
    put(random.choice((pine_m, pine_l)), (x, y, 0.0), random.uniform(0, 6), random.uniform(0.8, 1.1))


# ---------------------------------------------------------------- lights
def light(kind, name, loc, energy, color, target=None, size=1.0, rot=None):
    d = bpy.data.lights.new(name, kind)
    d.energy = energy
    d.color = color
    if kind == "AREA":
        d.size = size
    if kind == "POINT":
        d.shadow_soft_size = size
    o = bpy.data.objects.new(name, d)
    o.location = loc
    scene.collection.objects.link(o)
    if target is not None:
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    if rot is not None:
        o.rotation_euler = rot
    return o


light("SUN", "Moon", (0, 0, 10), 1.6, (0.62, 0.72, 1.0), rot=(math.radians(-62), math.radians(-12), math.radians(-18)))
light("AREA", "Fill", (0.0, -9.0, 4.2), 1100, (0.80, 0.87, 1.0), target=(0, 0, 0.8), size=9)
light("AREA", "RimCyan", (-2.6, 2.6, 2.6), 2400, (0.05, 0.72, 1.0), target=(-0.98, 0, 0.9), size=2.0)
light("AREA", "RimOrange", (2.6, 2.7, 2.6), 2400, (1.0, 0.45, 0.06), target=(0.98, 0.15, 0.9), size=2.0)
for i, (x, y, z) in enumerate(lantern_heads):
    light("POINT", "Lamp%d" % i, (x, y - 0.3, z), 160, (1.0, 0.62, 0.28), size=0.12)
light("POINT", "ChaletGlow", (-5.6, 11.0, 1.4), 2600, (1.0, 0.56, 0.2), size=1.0)
light("POINT", "HutGlow", (7.0, 14.2, 1.3), 1800, (1.0, 0.56, 0.2), size=1.0)

# ---------------------------------------------------------------- camera
cam_d = bpy.data.cameras.new("Cam")
cam_d.lens = 32
cam = bpy.data.objects.new("Cam", cam_d)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = (0.0, -7.2, 0.95)
cam.rotation_euler = (Vector((0.0, 30.0, 0.95 + 30.0 * math.tan(math.radians(1.0)) + 7.2 * math.tan(math.radians(1.0)))) - cam.location).to_track_quat("-Z", "Y").to_euler()

bpy.ops.render.render(write_still=True)
print("[keyart] wrote", OUT)

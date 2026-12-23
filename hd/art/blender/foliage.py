"""Models real twigs, leaves and fronds, then photographs them flat into alpha textures for the trees."""
import bpy, math, random, os, sys
import numpy as np
from mathutils import Vector, Matrix
D = os.path.dirname(os.path.abspath(__file__)); OUT = D + '/../export/world/'; which = sys.argv[-1]; random.seed(5)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; V, F, CO = [], [], []
def tri(a, b, c, col): i = len(V); V.extend([a, b, c]); F.append((i, i + 1, i + 2)); CO.extend([col] * 3)
def quad(a, b, c, d, c0, c1): i = len(V); V.extend([a, b, c, d]); F.append((i, i + 1, i + 2, i + 3)); CO.extend([c0, c0, c1, c1])
mixc = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b)); jit = lambda c, k: tuple(max(0, x * (1 + random.uniform(-k, k))) for x in c)
def stick(a, b, r0, r1, col, z=0):
    d = (b - a).normalized(); s = Vector((-d.y, d.x, 0)); up = Vector((0, 0, 1))
    for k in range(4): u0, u1 = -1 + k * .5, -.5 + k * .5; h = lambda u, r: up * r * math.sqrt(max(0, 1 - u * u)); sh = .45 + .55 * (1 - abs((u0 + u1) / 2 - .2)); quad(a + s * u0 * r0 + h(u0, r0), a + s * u1 * r0 + h(u1, r0), b + s * u1 * r1 + h(u1, r1), b + s * u0 * r1 + h(u0, r1), mixc((0, 0, 0), col, sh), mixc((0, 0, 0), col, sh))
def needles(a, b, L, dens, tipk):
    d = b - a; n = int(d.length * dens); d.normalize(); s = Vector((-d.y, d.x, 0))
    for i in range(n):
        t = i / n; p = a.lerp(b, t); sd = random.choice((-1, 1)); an = math.radians(random.uniform(28, 62)); l = L * random.uniform(.75, 1.1) * (1 - .35 * t); q = d * math.cos(an) + s * sd * math.sin(an); z = random.uniform(-.02, .05); w = Vector((-q.y, q.x, 0)) * .0042; g = mixc((.020, .050, .026), (.085, .165, .062), min(1, random.random() * .7 + tipk * t * .5)); tri(p - w + Vector((0, 0, z)), p + w + Vector((0, 0, z)), p + q * l + Vector((0, 0, z + .01)), jit(g, .2))
if which == 'pine':                       # 2 x 1: one full bough, growing along +X
    stem = lambda t: Vector((t * 1.9, .03 * math.sin(t * 5), 0)); BR = (.085, .052, .034)
    for i in range(12): stick(stem(i / 12), stem((i + 1) / 12), .016 * (1 - i / 13), .016 * (1 - (i + 1) / 13), BR)
    for i in range(30):
        t = .04 + i / 30 * .95; sd = 1 if i % 2 else -1; L = .50 * math.sin(min(1, t * 1.7 + .35) * math.pi / 2) * (1 - t) ** .62 + .07; a = stem(t); an = math.radians(random.uniform(42, 56)); d = Vector((math.cos(an), sd * math.sin(an), 0)); b = a + d * L; stick(a, b, .006, .002, BR); needles(a, b, .105, 330, 1)
        for k in range(int(L / .085)): tt = .25 + .75 * k / max(1, int(L / .085)); a2 = a + d * L * tt; an2 = an * sd + random.choice((-1, 1)) * math.radians(38); L2 = L * .42 * (1.1 - tt); b2 = a2 + Vector((math.cos(an2), math.sin(an2), 0)) * L2; needles(a2, b2, .085, 330, 1)
    needles(stem(.05), stem(1), .11, 330, 1); size, cen = 2.0, (.98, 0); res = (1024, 512)
elif which == 'leaf':                     # broad jungle leaves on a spray
    BR = (.07, .05, .03)
    def leaf(p, d, L, W, z, g):
        s = Vector((-d.y, d.x, 0)); n = 9; prev = None
        for i in range(n + 1):
            t = i / n; w = W * math.sin(math.pi * min(1, t * .94 + .03) ** .72) * (1 - .15 * t); c = p + d * L * t + s * .06 * L * math.sin(t * 2.2) + Vector((0, 0, z)); cur = (c - s * w, c, c + s * w, t)
            if prev:
                for a, b, m in ((0, 1, .80), (1, 2, 1.12)): c0 = jit(mixc(g, tuple(x * m for x in g), 1), .06); quad(prev[a], prev[b], cur[b], cur[a], c0, c0)
                quad(prev[1] - s * .003 * L * 2, prev[1] + s * .003 * L * 2, cur[1] + s * .002 * L, cur[1] - s * .002 * L, (.22, .30, .12), (.22, .30, .12)); V[-1].z += .002; V[-2].z += .002; V[-3].z += .002; V[-4].z += .002
            prev = cur
    for b in range(9):
        an = b / 9 * math.tau + random.uniform(-.2, .2); R = random.uniform(.55, .80); e = Vector((math.cos(an), math.sin(an), 0)) * R; stick(Vector((0, 0, 0)), e, .012, .004, BR)
        for k in range(8): t = .28 + .72 * k / 7; p = e * t; a2 = an + (1 if k % 2 else -1) * random.uniform(.5, 1.15); g = mixc((.028, .085, .018), (.12, .24, .045), random.random()); leaf(p, Vector((math.cos(a2), math.sin(a2), 0)), random.uniform(.26, .38), .058, .02 + .02 * k + .01 * b, g)
        leaf(e * .95, Vector((math.cos(an), math.sin(an), 0)), .32, .062, .2, (.12, .25, .05))
    size, cen = 2.2, (0, 0); res = (1024, 1024)
else:                                     # palm frond along +X
    BR = (.16, .19, .06); st = lambda t: Vector((t * 1.95, 0, 0))
    for i in range(10): stick(st(i / 10), st((i + 1) / 10), .020 * (1 - i / 11), .020 * (1 - (i + 1) / 11), BR)
    for i in range(62):
        t = .06 + i / 62 * .94
        for sd in (1, -1):
            L = .47 * math.sin(math.pi * (t * .86 + .10)) ** .7; an = math.radians(66 - 34 * t + random.uniform(-4, 4)); d = Vector((math.cos(an), sd * math.sin(an), 0)); s = Vector((-d.y, d.x, 0)); a = st(t); g = jit(mixc((.045, .12, .025), (.15, .27, .055), random.random()), .1); z = random.uniform(0, .05); W = .016
            for k in range(5): t0, t1 = k / 5, (k + 1) / 5; w = lambda q: W * math.sin(math.pi * min(1, q * .9 + .12)); dr = lambda q: Vector((.05 * q * q, 0, z)); quad(a + d * L * t0 - s * w(t0) + dr(t0), a + d * L * t0 + s * w(t0) + dr(t0), a + d * L * t1 + s * w(t1) + dr(t1), a + d * L * t1 - s * w(t1) + dr(t1), g, g)
    size, cen = 2.0, (1.0, 0); res = (1024, 512)
me = bpy.data.meshes.new('f'); me.from_pydata([tuple(v) for v in V], [], F); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.array(CO, np.float32), np.ones(len(CO), np.float32)].ravel()); o = bpy.data.objects.new('f', me); sc.collection.objects.link(o)
m = bpy.data.materials.new('m'); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); e = n.nodes.new('ShaderNodeEmission'); c = n.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; q = n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(c.outputs[0], e.inputs[0]); n.links.new(e.outputs[0], q.inputs[0]); me.materials.append(m)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = size; cam.location = (*cen, 5); sc.collection.objects.link(cam); sc.camera = cam
sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 32; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = OUT + f'{which}_raw.png'; bpy.ops.render.render(write_still=True); print('OK', which, len(F))

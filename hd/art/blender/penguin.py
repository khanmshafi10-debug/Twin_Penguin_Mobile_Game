"""Models the two Twin Penguins: feathered body, flippers, webbed feet, hinged beak, eyes with lids, and every outfit piece."""
import bpy, bmesh, math, sys, os
import numpy as np
from mathutils import Vector, Matrix
D = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, D); from pshape import *
EX = D + '/../export/penguin/'; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def act(o):
    for q in bpy.context.selected_objects: q.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
def mat(name, pre, tint=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree; b = n.nodes['Principled BSDF']
    def im(k, cs): t = n.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(EX + f'{pre}_{k}.png', check_existing=True); t.image.colorspace_settings.name = cs; return t
    c = im('col', 'sRGB'); out = c.outputs[0]
    if tint: x = n.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs['Factor'].default_value = 1; n.links.new(out, x.inputs[6]); x.inputs[7].default_value = (*tint, 1); out = x.outputs[2]
    n.links.new(out, b.inputs['Base Color']); n.links.new(im('rough', 'Non-Color').outputs[0], b.inputs['Roughness']); q = n.nodes.new('ShaderNodeNormalMap'); n.links.new(im('nor', 'Non-Color').outputs[0], q.inputs['Color']); n.links.new(q.outputs[0], b.inputs['Normal'])
    if pre == 'gear': n.links.new(im('metal', 'Non-Color').outputs[0], b.inputs['Metallic'])
    return m
SKIN = mat('Penguin', 'penguin'); obs = {}
def grid(name, P, U, wrap, m, caps=(False, False)):
    """Mesh from a grid of points P[i][j] with uv U; wrap joins the last column to the first with its own uv."""
    P, U = np.asarray(P, float), np.asarray(U, float); I, K = P.shape[:2]; me = bpy.data.meshes.new(name); nk = K if not wrap else K; vs = [tuple(p) for r in P for p in r]; F, L = [], []
    for i in range(I - 1):
        for j in range(K if wrap else K - 1):
            j2 = (j + 1) % K; F.append((i * K + j, i * K + j2, (i + 1) * K + j2, (i + 1) * K + j)); u = lambda a, b: tuple(U[a][b]); L += [u(i, j), u(i, j + 1), u(i + 1, j + 1), u(i + 1, j)]
    for e, c in ((0, caps[0]), (I - 1, caps[1])):
        if c: F.append(tuple(e * K + j for j in range(K))); L += [tuple(U[e][j]) for j in range(K)]
    me.from_pydata(vs, [], F); ul = me.uv_layers.new(name='UV')
    for k, q in enumerate(L): ul.data[k].uv = q
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); me.materials.append(m); b = bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free()
    for p in me.polygons: p.use_smooth = True
    obs[name] = o; return o
# ---------------------------------------------------------------- body
def make_body(name, na, nv):
    v = np.linspace(0, 1, nv) ** .97; a = np.linspace(0, 1, na + 1); P = body((a[:-1] - .5) * math.tau, v[:, None]); return grid(name, P, [[(x, .36 + .64 * y) for x in a] for y in v], True, SKIN, (True, False))
make_body('Body', 64, 54)
rg = lambda x0, y0, x1, y1: (lambda u, v: (x0 + (x1 - x0) * u, y0 + (y1 - y0) * v))
# tail: short stiff wedge
T = []; n = 16
for i, (y, z, w, h) in enumerate([(.13, .17, .085, .060), (.19, .125, .072, .036), (.245, .085, .052, .018), (.285, .060, .022, .007)]): T.append([(math.cos(q) * w, y, z + math.sin(q) * h) for q in np.linspace(0, math.tau, n, False)])
u = rg(.02, .40, .10, .55); grid('Tail', T, [[u(j / n, 1 - i / 3) for j in range(n + 1)] for i in range(4)], True, SKIN, (False, True))
# flippers
for s, nm in ((1, 'L'), (-1, 'R')):
    P, U = [], []; n = 18; m = 15; root = Vector((.178 * s, .005, .655)); out = math.radians(17)
    for i in range(m):
        t = i / (m - 1); L = .40; w = float(np.interp(t, [0, .10, .30, .55, .80, .94, 1], [.036, .056, .070, .064, .046, .024, .004])); th = float(np.interp(t, [0, .12, .5, 1], [.026, .021, .012, .0025])); c = root + Vector((math.sin(out) * s, 0, -math.cos(out))) * (L * t) + Vector((.020 * s * math.sin(t * 3.1), .050 * t * t, 0)); r, ur = [], []
        for j in range(n + 1):
            q = j / n * math.tau; x = math.cos(q); y = math.sin(q); outer = y >= -1e-6; p = c + Vector((math.cos(out) * s, 0, math.sin(out))) * (y * th * (1 - .55 * abs(x) ** 3)) + Vector((0, 1, 0)) * (x * w)
            if j < n: r.append(p)
            k = .5 - .5 * x; ur.append(((0 if j <= n / 2 else .25) + .006 + .238 * (k if j <= n / 2 else k), .355 - .35 * t))
        P.append(r); U.append(ur)
    grid('Flipper' + nm, P, U, True, SKIN, (True, True))
# feet: metaball toes and web, planar mapped to the scale skin
for s, nm in ((1, 'L'), (-1, 'R')):
    mb = bpy.data.metaballs.new('f'); mb.resolution = .0085; mb.threshold = .35; ob = bpy.data.objects.new('f', mb); sc.collection.objects.link(ob); c = Vector((.088 * s, -.03, 0)); 
    def el(p, r, ty='BALL', sx=1, sy=1, sz=1): e = mb.elements.new(type=ty); e.co = p; e.radius = r; e.size_x, e.size_y, e.size_z = sx, sy, sz
    el(c + Vector((0, .048, .175)), .050); el(c + Vector((0, .052, .130)), .049); el(c + Vector((0, .055, .085)), .050); el(c + Vector((0, .045, .045)), .050); el(c + Vector((0, .055, .022)), .046)
    for a in (-24, 0, 24):
        d = Vector((math.sin(math.radians(a + 7 * s)), -math.cos(math.radians(a + 7 * s)), 0)); LN = .135 if a == 0 else .118
        for k in range(7): t = k / 6; el(c + Vector((0, .040, 0)) + d * LN * t + Vector((0, 0, .026 - .010 * t + (.006 if k in (2, 4) else 0))), .034 - .009 * t)
    for k in range(3): el(c + Vector((.012 * s * k * .5, .015 - .038 * k, .011)), .026 + .010 * k, 'ELLIPSOID', 1.25, .75, .24)
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(ob); o = bpy.data.objects.new('Foot' + nm, me); sc.collection.objects.link(o); act(o)
    for q in me.vertices: q.co.z = max(q.co.z, .002)
    d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 1150 / max(1, len(me.polygons) * 2)); bpy.ops.object.modifier_apply(modifier='d'); me = o.data; me.materials.clear(); me.materials.append(SKIN); ul = me.uv_layers.new(name='UV')
    for p in me.polygons:
        p.use_smooth = True
        for li in p.loop_indices: q = me.vertices[me.loops[li].vertex_index].co - c; ul.data[li].uv = (.64 + q.x * .95 + q.z * .10, max(.006, .17 + (q.y) * 1.15 - (q.z - .03) * .35))
    obs['Foot' + nm] = o
    for a in (-24, 0, 24):
        d = Vector((math.sin(math.radians(a + 7 * s)), -math.cos(math.radians(a + 7 * s)), 0)); tip = c + Vector((0, .040, .017)) + d * ((.135 if a == 0 else .118) + .008); up = Vector((0, 0, 1)); sd = d.cross(up); P = []
        for t, r, dz in ((0, .0095, 0), (.5, .0072, .0025), (1, .0012, -.007)): cc = tip + d * .028 * t + up * dz; P.append([cc + (sd * math.cos(q) + up * math.sin(q)) * r for q in np.linspace(0, math.tau, 7, False)])
        u = rg(.93, .17, .99, .23); grid(f'Claw{nm}{a}', P, [[u(j / 7, i / 2) for j in range(8)] for i in range(3)], True, SKIN, (False, True))
# ---------------------------------------------------------------- head: beak, eyes, lids
hf = body(0.0, np.array([.80]))[0]; vz = np.linspace(.6, 1, 400); zz = sec(vz)[:, 0]; at = lambda a, z: Vector(body(a, vz[np.argmin(abs(zz - z))]))
b0 = at(0, .937); n = 20
def mand(name, rings, uo):
    P = [[Vector((x * w, y, z + (h * s if s > 0 else hb * s))) for x, s in [(math.cos(q), math.sin(q)) for q in np.linspace(-math.pi / 2, 1.5 * math.pi, n, False)]] for y, z, w, h, hb in rings]; u = rg(.785, .005, .915, .355); m = len(rings) - 1; return grid(name, P, [[u((j / n + uo) % 1.0001, i / m) for j in range(n + 1)] for i in range(m + 1)], True, SKIN, (False, True))
y0 = b0.y + .022
mand('BeakUpper', [(y0, .940, .043, .031, .005), (y0 - .022, .941, .039, .029, .004), (y0 - .048, .940, .030, .024, .003), (y0 - .074, .936, .0205, .017, .003), (y0 - .096, .929, .0125, .0125, .004), (y0 - .110, .9195, .0062, .0085, .006), (y0 - .1145, .911, .0015, .003, .003)], 0)
mand('BeakLower', [(y0, .934, .038, .004, .021), (y0 - .022, .933, .034, .003, .019), (y0 - .048, .931, .025, .003, .014), (y0 - .072, .928, .0155, .002, .009), (y0 - .090, .925, .0070, .002, .004), (y0 - .096, .9245, .0010, .001, .001)], .5)
def orient(nv, up=Vector((0, 0, 1))): z = nv.normalized(); x = up.cross(z).normalized(); y = z.cross(x); return Matrix((x, y, z)).transposed()
for s, nm in ((1, 'L'), (-1, 'R')):
    p = at(EYE_A * s, EYE_Z); e = .004; nr = (at(EYE_A * s, EYE_Z + e) - at(EYE_A * s, EYE_Z - e)).cross(at((EYE_A + .03) * s, EYE_Z) - at((EYE_A - .03) * s, EYE_Z)).normalized(); nr = nr if nr.dot(p - Vector((0, -.036, EYE_Z))) > 0 else -nr; nr = (nr + Vector((0, -.22, .02))).normalized(); R = .0315; c = p - nr * .0165; M = orient(nr)
    P, U = [], []
    for i in range(12):
        ph = i / 11 * math.radians(100); r = math.sin(ph); P.append([c + M @ Vector((math.cos(q) * r, math.sin(q) * r, math.cos(ph))) * R for q in np.linspace(0, math.tau, 24, False)]); U.append([(.96 + .0385 * min(1, r / .86) * math.cos(j / 24 * math.tau), .04 + .0385 * min(1, r / .86) * math.sin(j / 24 * math.tau)) for j in range(25)])
    grid('Eye' + nm, P[::-1], U[::-1], True, SKIN)
    def lid(name, a0, a1, ro):   # a band of skin over the ball between two elevations
        P, U = [], []; u = rg(.925, .085, .995, .155)
        for i in range(6): el_ = math.radians(a0 + (a1 - a0) * i / 5); rr = R + ro * (1 - .55 * (i / 5) ** 2); P.append([c + M @ (Matrix.Rotation(-el_, 3, 'X') @ Vector((math.sin(q), 0, math.cos(q)))) * rr for q in np.linspace(-1.62, 1.62, 19)]); U.append([u(j / 18, i / 5) for j in range(19)])
        return grid(name + nm, P, U, False, SKIN)
    lid('LidUp', 92, 27, .0052); lid('LidLow', -92, -40, .0045)
# ---------------------------------------------------------------- outfits
KN = lambda t, nm: mat(nm, 'gear', t); gk = rg(.004, 0, .496, 1)
def scarf(nm, m, side):
    v0 = float(vz[np.argmin(abs(zz - .755))]); P, U = [], []; N = 56
    for i in range(N + 1):
        a = i / N * math.tau; w = 1 + .10 * math.sin(a * 3 + 1) + .06 * math.sin(a * 7); c = Vector(body(a - math.pi, v0)); o = Vector((c.x, c.y + .01, 0)).normalized(); dz = .010 * math.sin(a * 2 + .6) - .012 * math.cos(a); r = []
        for j in range(14): q = j / 14 * math.tau; bul = 1 + .10 * math.sin(q * 3 + a * 5); r.append(c + o * (.017 + math.cos(q) * .032 * w * bul) + Vector((0, 0, dz + math.sin(q) * .052 * w * bul)))
        P.append(r); U.append([gk(j / 14 * 1.0, i / N * 1.55 % 1.0001 if False else i / N) for j in range(15)])
    grid('Scarf', P, U, True, m)
    P, U = [], []                                     # knot and two tails down the back
    kc = Vector(body(math.pi - .30 * side, v0)) + Vector((0, .040, -.012))
    for i in range(9): t = i / 8 * math.pi; P.append([kc + Vector((math.cos(q) * math.sin(t) * .043, math.sin(q) * math.sin(t) * .034, math.cos(t) * .046)) for q in np.linspace(0, math.tau, 14, False)]); U.append([gk(j / 14 * .8, .1 + i / 8 * .2) for j in range(15)])
    grid('ScarfKnot', P, U, True, m)
    for k, (dx, L, w, yy) in enumerate(((-.032, .40, .050, .010), (.034, .32, .046, .022))):
        P, U = [], []
        for i in range(17):
            t = i / 16; c = kc + Vector((dx * (1 + .9 * t), yy + .030 * math.sin(t * 2.6) + .030 * t, -.012 - L * t)); ww = w * (.62 + .38 * min(1, t * 4)); r = []
            for j in range(12): q = j / 12 * math.tau; r.append(c + Vector((math.copysign(abs(math.cos(q)) ** .6, math.cos(q)) * ww, math.sin(q) * .0105 + .006 * math.sin(math.cos(q) * 3 + t * 6), 0)))
            P.append(r); U.append([gk((.02 + .96 * (.5 - .5 * math.cos(j / 12 * math.pi)) if j <= 6 else .02 + .96 * (.5 + .5 * math.cos((j - 6) / 6 * math.pi))), .98 - .92 * t * L / .40) for j in range(13)])
        grid(f'ScarfTail{k}', P, U, True, m, (True, True))
def paintv(o, c):
    a = o.data.color_attributes.get('Col') or o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([*c, 1], np.float32), len(a.data)))
LE, ME, GL, CA = rg(.504, .504, .996, .996), rg(.504, .004, .746, .246), rg(.504, .254, .746, .496), rg(.754, .004, .996, .496); G = None
def tube(name, pts, r, uv, closed=False, k=10, fl=1.0, up=Vector((0, 0, 1)), col=(1, 1, 1)):
    P, U = [], []; m = len(pts)
    for i, p in enumerate(pts):
        a, b = pts[(i - 1) % m if closed else max(0, i - 1)], pts[(i + 1) % m if closed else min(m - 1, i + 1)]; t = (b - a).normalized(); x = t.cross(up).normalized(); y = x.cross(t); rr = r[i] if isinstance(r, list) else r; P.append([p + x * math.cos(q) * rr * fl + y * math.sin(q) * rr for q in np.linspace(0, math.tau, k, False)]); U.append([uv(j / k, i / (m - 1)) for j in range(k + 1)])
    if closed: P.append(P[0]); U.append([uv(j / k, 1) for j in range(k + 1)])
    o = grid(name, P, U, True, G, (not closed, not closed)); paintv(o, col); return o
def surf(a, z, off=0.0): p = at(a, z); q = Vector((p.x, p.y + .035, (z - .985) * 1.1)).normalized(); return p + q * off
def rbox(name, c, d, uv, col, bev=.02, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.active_object; o.name = name; o.scale = d; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 3; bpy.ops.object.modifier_apply(modifier='b'); o.rotation_euler = [math.radians(q) for q in rot]; o.location = c; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = o.data; me.materials.clear(); me.materials.append(G); ul = me.uv_layers[0]; ul.name = 'UV'
    for p in me.polygons:
        p.use_smooth = True; n = p.normal; ax = max(range(3), key=lambda i: abs(n[i])); ij = [i for i in range(3) if i != ax]
        for li in p.loop_indices: q = me.vertices[me.loops[li].vertex_index].co - Vector(c); ul.data[li].uv = uv(min(1, max(0, .5 + q[ij[0]] * 1.6)), min(1, max(0, .5 + q[ij[1]] * 1.6)))
    obs[name] = o; paintv(o, col); return o
def outfits():
    global G; G = KN(None, 'Gear')
    # --- Cool Shades: mirrored snow goggles
    A0 = math.radians(66); P, U, B = [], [], []; I, K = 9, 29
    def gp(x, y): zlo = .951 + .020 * math.exp(-(x * A0 / .26) ** 2); zhi = 1.022 - .006 * x * x; k = (1 - abs(x) ** 5) * (1 - abs(y) ** 4 * .5); return surf(x * A0, (zlo + zhi) / 2 + (zhi - zlo) / 2 * y * (1 - .30 * abs(x) ** 6), .016 + .026 * k)
    for i in range(I): y = -1 + 2 * i / (I - 1); P.append([gp(-1 + 2 * j / (K - 1), y) for j in range(K)]); U.append([GL(j / (K - 1), i / (I - 1)) for j in range(K)])
    paintv(grid('Shades_Lens', P, U, False, G), (.95, .42, .10)); bd = [P[0][j] for j in range(K)] + [P[i][-1] for i in range(1, I)] + [P[-1][j] for j in range(K - 2, -1, -1)] + [P[i][0] for i in range(I - 2, 0, -1)]; tube('Shades_Frame', bd, .0095, CA, True, 8, col=(.10, .105, .12)); 
    st = [surf(A0 * .97 + (math.tau - 1.94 * A0) * i / 26, .987 - .006 * math.sin(i / 26 * math.pi), .012) for i in range(27)]; tube('Shades_Strap', st, .021, CA, False, 8, .28, col=(.06, .55, .72))
    # --- Arctic Explorer: felt hat, leather pack with bedroll
    def ring(cx, cy, z, rx, ry, n=40, f=None): return [Vector((cx + math.sin(q) * rx, cy - math.cos(q) * ry, z + (f(q) if f else 0))) for q in np.linspace(0, math.tau, n, False)]
    hy, hz = -.032, 1.040; wv = lambda q: .016 * math.cos(2 * q) * -1; br = [ring(0, hy, hz + .004, .137, .134), ring(0, hy, hz - .002, .185, .180, f=lambda q: wv(q) * .5), ring(0, hy, hz, .232, .226, f=wv), ring(0, hy, hz + .008, .236, .230, f=wv), ring(0, hy, hz + .010, .185, .180, f=lambda q: wv(q) * .5), ring(0, hy, hz + .014, .139, .136)]
    cr = [ring(0, hy, hz + dz, r, r * 1.02, f=lambda q, d=dp: -d * math.exp(-(math.sin(q) / .45) ** 2)) for dz, r, dp in ((.012, .138, 0), (.05, .134, 0), (.095, .124, .002), (.125, .108, .010), (.137, .078, .024), (.134, .040, .034), (.128, .004, .036))]
    for nm, rr, c in (('Hat_Brim', br, (.52, .37, .23)), ('Hat_Crown', cr, (.52, .37, .23))): paintv(grid(nm, rr, [[CA(j / 40, i / (len(rr) - 1)) for j in range(41)] for i in range(len(rr))], True, G), c)
    paintv(grid('Hat_Band', [ring(0, hy, hz + z, r, r * 1.02) for z, r in ((.012, .1405), (.018, .143), (.042, .1405), (.046, .137))], [[LE(j / 40 * .98, .2 + i * .04) for j in range(41)] for i in range(4)], True, G), (.55, .42, .34)); rbox('Hat_Buckle', (.142, hy, hz + .029), (.010, .034, .030), ME, (.95, .70, .28), .003)
    rbox('Pack_Main', (0, .262, .475), (.235, .125, .255), LE, (1.1, .95, .8), .038); rbox('Pack_Flap', (0, .270, .575), (.246, .138, .085), LE, (.72, .58, .48), .030); rbox('Pack_Pocket', (0, .332, .425), (.150, .040, .115), LE, (.85, .70, .58), .016)
    for x in (-.065, .065): rbox(f'Pack_Belt{x}', (x, .338, .510), (.020, .014, .150), LE, (.40, .30, .25), .004); rbox(f'Pack_Clip{x}', (x, .346, .468), (.028, .010, .026), ME, (.95, .72, .32), .003)
    tube('Pack_Roll', [Vector((x, .285, .655)) for x in np.linspace(-.150, .150, 9)], [.050, .056, .057, .055, .057, .055, .057, .056, .050], gk, False, 16, col=(.55, .16, .10))
    vf = lambda z: float(np.interp(z, sec(np.linspace(0, 1, 400))[:, 0], np.linspace(0, 1, 400)))
    for s in (1, -1):
        kd = np.array([168, 150, 122, 92, 68, 52, 45, 47, 60, 86, 120, 150, 168], float); kz = np.array([.585, .640, .682, .696, .682, .640, .575, .505, .440, .395, .375, .372, .380]); t = np.linspace(0, 12, 48); d = np.radians(np.interp(t, range(13), kd)); z = np.interp(t, range(13), kz)
        for _ in range(3): d[1:-1] = (d[:-2] + 2 * d[1:-1] + d[2:]) / 4; z[1:-1] = (z[:-2] + 2 * z[1:-1] + z[2:]) / 4
        pts = [(lambda b: b + Vector((b.x, b.y, 0)).normalized() * .007)(Vector(body(a * s, vf(h)))) for a, h in zip(d, z)]; P, U = [], []
        for i, p in enumerate(pts):
            T = (pts[min(i + 1, 47)] - pts[max(i - 1, 0)]).normalized(); o = Vector((p.x, p.y, 0)).normalized(); w = T.cross(o).normalized() * .017; o = w.cross(T).normalized() * .0045; P.append([p + w + o, p - w + o, p - w - o, p + w - o]); U.append([LE(x, i / 47) for x in (0, .3, .35, .65, 1)])
        paintv(grid(f'Pack_Strap{s}', P, U, True, G, (True, True)), (.45, .34, .28))
    # --- Glacier Monarch: gold crown, royal cape with fur trim
    cy, cz = -.030, 1.052; n = 64; pt = lambda j: abs(((j / n * 8) % 1) - .5) * 2; CR = []
    for z, r, top in ((0, .134, 0), (.004, .140, 0), (.022, .139, 0), (.026, .135, 0), (.040, .136, .3), (.052, .140, 1)): CR.append([Vector((math.sin(q) * r * (1 + .10 * top * (1 - pt(j))), cy - math.cos(q) * r * (1 + .10 * top * (1 - pt(j))), cz + z + top * (.066 * (1 - pt(j)) ** 1.1))) for j, q in enumerate(np.linspace(0, math.tau, n, False))])
    CR += [[p + (Vector((0, cy, p.z)) - p).normalized() * .007 for p in r] for r in (CR[-1], CR[0])]; paintv(grid('Crown_Ring', CR, [[ME(j / n, i / 7) for j in range(n + 1)] for i in range(8)], True, G), (1.0, .66, .20))
    for j in range(8):
        q = (j + .5) / 8 * math.tau - math.tau / 8; 
        for nm, z, r, rad, uv, c in (('Ball', .121, .155, .0105, ME, (1, .72, .28)), ('Gem', .014, .141, .0115, GL, [(.75, .03, .06), (.04, .30, .85)][j % 2])):
            cc = Vector((math.sin(q) * r, cy - math.cos(q) * r, cz + z)); paintv(grid(f'Crown_{nm}{j}', [[cc + Vector((math.cos(b) * math.sin(t), math.sin(b) * math.sin(t), math.cos(t) * (1.25 if nm == 'Gem' else 1))) * rad for b in np.linspace(0, math.tau, 8, False)] for t in np.linspace(.05, math.pi - .05, 6)], [[uv(b / 8, t / 5) for b in range(9)] for t in range(6)], True, G), c)
    P, U = [], []; I, K = 16, 25; vv = lambda z: float(np.interp(z, sec(np.linspace(0, 1, 300))[:, 0], np.linspace(0, 1, 300)))
    for i in range(I):
        t = i / (I - 1); z = .745 - .60 * t; r = []
        for j in range(K): x = -1 + 2 * j / (K - 1); a = math.pi + x * math.radians(82 - 8 * t); b = Vector(body(a, vv(max(z, .30)))); o = Vector((b.x, b.y, 0)).normalized(); r.append(Vector((b.x, b.y, z)) + o * (.018 + .050 * t + .016 * t * math.cos(x * 17 + .5) + .03 * t * t))
        P.append(r); U.append([CA(j / (K - 1), 1 - t) for j in range(K)])
    c = grid('Cape_Cloth', P, U, False, G); act(c); m = c.modifiers.new('s', 'SOLIDIFY'); m.thickness = .006; bpy.ops.object.modifier_apply(modifier='s'); paintv(c, (.05, .10, .42)); hem = [P[i][0] for i in range(I)] + P[-1][1:-1] + [P[i][-1] for i in range(I - 1, -1, -1)]; tube('Cape_Trim', hem, .022, gk, False, 8, col=(1.15, 1.12, 1.05)); tube('Cape_Collar', [Vector(body(math.pi + math.radians(171) * x, vv(.760))) + Vector((math.sin(math.pi + math.radians(171) * x), -math.cos(math.pi + math.radians(171) * x), 0)) * .020 for x in np.linspace(-1, 1, 30)], .040, gk, False, 10, col=(1.15, 1.12, 1.05)); rbox('Cape_Clasp', (0, -.150, .742), (.050, .030, .050), ME, (1, .68, .22), .010, (0, 45, 0))
if __name__ == '__main__':
    cy = '--orange' not in sys.argv; scarf('Scarf', KN((.02, .46, .62) if cy else (.95, .27, .03), 'Wool'), 1 if cy else -1)
    for o in list(obs.values()):
        if o.name.startswith('Scarf'): paintv(o, (1, 1, 1))
    outfits(); bpy.data.objects['Shades_Lens']; '--look' in sys.argv or None
    print('TRIS', sum(len(p.vertices) - 2 for o in obs.values() for p in o.data.polygons), {k: sum(len(p.vertices) - 2 for p in o.data.polygons) for k, o in obs.items() if len(o.data.polygons) > 300}); bpy.ops.wm.save_as_mainfile(filepath=D + '/penguin_static.blend')
    if '--quick' in sys.argv: sys.exit()
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; n = w.node_tree; e = n.nodes.new('ShaderNodeTexEnvironment'); e.image = bpy.data.images.load(D + '/../textures/kloofendal_48d_partly_cloudy_puresky_4k.hdr'); n.links.new(e.outputs[0], n.nodes['Background'].inputs[0]); n.nodes['Background'].inputs[1].default_value = .55
    def sun(e, r, c): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.color = c; l.rotation_euler = [math.radians(q) for q in r]; sc.collection.objects.link(l)
    sun(2.6, (50, 0, 35), (1, .93, .82)); sun(1.6, (60, 0, 190), (.7, .85, 1)); bpy.ops.mesh.primitive_plane_add(size=40); g = bpy.data.materials.new('g'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.55, .62, .70, 1); bpy.context.active_object.data.materials.append(g)
    sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 24; sc.render.resolution_x = 512; sc.render.resolution_y = 860; sc.view_settings.view_transform = 'AgX'; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 65
    G.node_tree.nodes['Principled BSDF']; ca = G.node_tree.nodes.new('ShaderNodeVertexColor'); ca.layer_name = 'Col'; mx = G.node_tree.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = 1; bs = G.node_tree.nodes['Principled BSDF']; src = bs.inputs['Base Color'].links[0].from_socket; G.node_tree.links.new(src, mx.inputs[6]); G.node_tree.links.new(ca.outputs[0], mx.inputs[7]); G.node_tree.links.new(mx.outputs[2], bs.inputs['Base Color'])
    SETS = [('Shades', 'Scarf'), ('Hat', 'Pack'), ('Hat', 'Pack'), ('Crown', 'Cape'), ('Crown', 'Cape')]; GR = ('Scarf', 'Shades', 'Hat', 'Pack', 'Crown', 'Cape')
    for i, (az, ds, h, tz) in enumerate([(-60, 2.9, .95, .60), (-55, 2.9, .95, .60), (125, 2.9, 1.0, .60), (-65, 2.9, .95, .60), (120, 2.9, 1.0, .60)]):
        for o in obs.values():
            if o.name.startswith(GR): o.hide_render = not o.name.startswith(SETS[i])
        a = math.radians(az); cam.location = (math.cos(a) * ds, math.sin(a) * ds, h); cam.rotation_euler = (Vector((0, 0, tz)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = f'C:/tmp/ph/p{i}.png'; bpy.ops.render.render(write_still=True)

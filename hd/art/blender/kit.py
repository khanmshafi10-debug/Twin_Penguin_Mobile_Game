"""World kit: trees, rocks, buildings, ruins, obstacles, pickups. Every prop gets a near (_LOD0) and far (_LOD1) mesh. 1 unit = 1 m, Z up, front = -Y."""
import bpy, bmesh, math, random, os, sys
import numpy as np
from mathutils import Vector, Matrix, noise
D = os.path.dirname(os.path.abspath(__file__)); A = D + '/../'; OUT = A + 'export/world/'; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
random.seed(11); V3 = Vector; MATS = {}; DONE = []
def M(n):
    if n not in MATS: MATS[n] = bpy.data.materials.new(n)
    return MATS[n]
def act(o, *more):
    for q in bpy.context.selected_objects: q.select_set(False)
    for q in (*more, o): q.select_set(True)
    bpy.context.view_layer.objects.active = o
class B:
    """Collects quads/tris with uv, vertex colour (r wind, g light, b variety) and material, then makes one mesh."""
    def __init__(s): s.v, s.f, s.uv, s.c, s.m, s.n, s.mats = [], [], [], [], [], [], []
    def face(s, pts, uvs, mat, col=(0, 1, .5), nor=None):
        if mat not in s.mats: s.mats.append(mat)
        i = len(s.v); s.v += [tuple(p) for p in pts]; s.f.append(tuple(range(i, i + len(pts)))); s.uv += uvs; s.c += (col if isinstance(col, list) else [col] * len(pts)); s.m.append(s.mats.index(mat)); s.n += nor or [None] * len(pts)
    def box(s, c, d, mat, t=1.0, R=None, col=(0, 1, .5), bev=.0):
        c, h = V3(c), V3(d) / 2; R = R or Matrix.Identity(3); ju, jv = random.random(), random.random()
        for ax in range(3):
            for sg in (1, -1):
                a, b = (ax + 1) % 3, (ax + 2) % 3; P, U = [], []
                for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)) if sg > 0 else ((-1, 1), (1, 1), (1, -1), (-1, -1)): p = V3((0, 0, 0)); p[ax] = sg * h[ax]; p[a] = x * h[a]; p[b] = y * h[b]; P.append(c + R @ p); L = max(range(3), key=lambda i: d[i]); uu, vv = (p[a], p[b]) if L == a else (p[b], p[a]) if L == b else (p[a], p[b]); U.append((vv / t + jv, uu / t + ju))
                s.face(P, U, mat, col)
    def tube(s, pts, rad, k, mat, t=1.0, col=None, cap=True, capm=None):
        pts = [V3(p) for p in pts]; R = []; ln = 0; ls = [0]
        for i in range(1, len(pts)): ln += (pts[i] - pts[i - 1]).length; ls.append(ln)
        for i, p in enumerate(pts): T = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); x = T.cross(V3((0, 1, 0)) if abs(T.y) < .9 else V3((1, 0, 0))).normalized(); y = T.cross(x); r = rad[i] if isinstance(rad, (list, tuple)) else rad; R.append([p + (x * math.cos(q) + y * math.sin(q)) * (r(q) if callable(r) else r) for q in [j / k * math.tau for j in range(k)]])
        r0 = rad[0] if isinstance(rad, (list, tuple)) else rad; r0 = r0(0) if callable(r0) else r0; w = max(1, round(math.tau * r0 / t)) if t else 1
        for i in range(len(pts) - 1):
            c0, c1 = (col(i / (len(pts) - 1)), col((i + 1) / (len(pts) - 1))) if col else ((0, 1, .5),) * 2
            for j in range(k): j2 = (j + 1) % k; s.face([R[i][j], R[i][j2], R[i + 1][j2], R[i + 1][j]], [(j / k * w, ls[i] / t), ((j + 1) / k * w, ls[i] / t), ((j + 1) / k * w, ls[i + 1] / t), (j / k * w, ls[i + 1] / t)], mat, [c0, c0, c1, c1])
        if cap:
            for r, sg in ((R[0], -1), (R[-1], 1)): q = r if sg > 0 else r[::-1]; c = sum(q, V3()) / k; s.face(q, [(.5 + (p - c).x + (p - c).y * .3, .5 + (p - c).z) for p in q], capm or mat, (0, 1, .5))
    def make(s, name, smooth=40):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); ul = me.uv_layers.new(name='UV'); ul.data.foreach_set('uv', np.array(s.uv, np.float32).ravel()); me.polygons.foreach_set('material_index', s.m); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.c_[np.array(s.c, np.float32), np.ones(len(s.c), np.float32)].ravel())
        for m in s.mats: me.materials.append(M(m))
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); cn = [n for n in s.n if n is not None]
        if len(cn) == len(s.n): me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.normals_split_custom_set([tuple(n) for n in s.n])
        else:
            b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=.0004); b.to_mesh(me); b.free(); act(o); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)) if smooth else None
            for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
        DONE.append(o); return o
tr = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
def lod1(o, ratio, name=None): l = o.copy(); l.data = o.data.copy(); sc.collection.objects.link(l); l.name = name or o.name.replace('_LOD0', '_LOD1'); act(l); d = l.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; bpy.ops.object.modifier_apply(modifier='d'); DONE.append(l); return l
# ------------------------------------------------------------------ trees
def strip(b, base, d, L, W, seg, mat, droop, v=.10, col0=.35, wind=1.0, up0=.0, axis=None, hue=.5):
    """A bent, V-folded leaf card along direction d."""
    d = d.normalized(); s = d.cross(V3((0, 0, 1))).normalized(); P = []
    for i in range(seg + 1): t = i / seg; p = base + d * L * t + V3((0, 0, L * (up0 * t - droop * t * t))); P.append((p - s * W / 2 - V3((0, 0, W * v * t)), p + V3((0, 0, 0)), p + s * W / 2 - V3((0, 0, W * v * t)), t))
    ax = axis or V3((base.x, base.y, 0)); nrm = lambda p: ((p - V3((0, 0, p.z - 1.0)) * 1.0 if False else V3((p.x, p.y, 0)).normalized() * .75 + V3((0, 0, .65))) if axis is None else (p - axis).normalized() * .8 + V3((0, 0, .5))).normalized()
    for a, c in zip(P, P[1:]):
        g0, g1 = col0 + (1 - col0) * a[3] ** .8, col0 + (1 - col0) * c[3] ** .8
        for i, j, v0, v1 in ((0, 1, 0, .5), (1, 2, .5, 1)): q = [a[i], a[j], c[j], c[i]]; b.face(q, [(a[3], v0), (a[3], v1), (c[3], v1), (c[3], v0)], mat, [(wind * a[3], g0, hue)] * 2 + [(wind * c[3], g1, hue)] * 2, [nrm(x) for x in q])
def bark(b, pts, rad, k, mat, t): n0 = len(b.f); b.tube(pts, rad, k, mat, t, lambda q: (0, .55 + .45 * q, .5), False); b.n = b.n
def pine(i, h, far):
    r = random.Random(40 + i); b = B(); k = 5 if far else 9; pts = [V3((.06 * math.sin(z * .7 + i), .05 * math.cos(z * .9), z)) for z in np.linspace(-.4, h, 4 if far else 8)]; bark(b, pts, [.25 * (1 - q / h) ** .9 * h / 11 + .012 for q in np.linspace(0, h * .995, len(pts))], k, 'PineBark', .9); b.n = [n if n is not None else (V3((p[0], p[1], 0)).normalized() if V3((p[0], p[1], 0)).length > .001 else V3((0, 0, 1))) for p, n in zip(b.v, b.n)]
    W = 9 if far else 19; z = 1.1 + .35 * i
    for w in range(W):
        t = w / (W - 1); zz = z + (h - .25 - z) * t ** .92; n = (4 if far else 6) - (t > .75) - (t > .92); L0 = (.35 + 3.0 * (1 - t) ** .80 * (.62 + .38 * min(1, t * 5 + .4))) * h / 11
        for j in range(n): a = j / n * math.tau + w * 2.4 + r.uniform(-.25, .25); L = L0 * r.uniform(.82, 1.12); strip(b, V3((0, 0, zz)), V3((math.cos(a), math.sin(a), 0)), L, L * (.78 if far else .56) * (1 + .3 * t), 1 if far else 3, 'PineLeaf', .30 - .30 * t + (.06 if far else 0), .16, .28, .6, -.05 + .55 * t, None, r.random())
    strip(b, V3((0, 0, h - .9)), V3((.02, 0, 1)).normalized() + V3((.01, .01, 0)), 1.1, .5, 1, 'PineLeaf', 0, .1, .7, .6, 0, None, .5); return b.make(f'Pine{"ABC"[i]}_LOD{int(far)}')
def jtree(i, h, far):
    r = random.Random(70 + i); b = B(); k = 8 if far else 20; lean = V3((r.uniform(-.9, .9), r.uniform(-.9, .9), 0)); zs = [-.6, 1.5, 5, h] if far else [-.6, 0, .5, 1.1, 1.9, 3.2, 5, 7.2, h]; ph = r.uniform(0, 6); core = lambda z: lean * (max(0, z) / h) ** 1.8 + V3((0, 0, z)); base = .50 * h / 11
    rad = [(lambda z: (lambda q: base * (1 - .55 * max(0, z) / h) * (1 + .07 * math.sin(q * 7 + ph)) + base * 2.1 * math.exp(-max(0, z + .3) / .85) * abs(math.cos(q * 2.5 + ph)) ** 5))(z) for z in zs]; b.tube([core(z) for z in zs], rad, k, 'JBark', 1.4, lambda q: (0, .45 + .5 * q, .5), False)
    tips = []
    for j in range(5 if far else 7):
        a = j / (5 if far else 7) * math.tau + ph; z0 = h * r.uniform(.62, .98); L = r.uniform(2.4, 3.9) * h / 11; d = V3((math.cos(a), math.sin(a), r.uniform(.45, .85))); p0 = core(z0); p1 = p0 + d * L * .5 + V3((0, 0, .15)); p2 = p0 + d * L; b.tube([p0, p1, p2], [base * .34, base * .22, base * .09], 4 if far else 7, 'JBark', 1.4, lambda q: (0, .8, .5), False); tips += [p2, p1.lerp(p2, .35) + V3((r.uniform(-.8, .8), r.uniform(-.8, .8), .5))]
    tips += [core(h) + V3((0, 0, .9))]; cc = core(h * .86); b.n = [n if n is not None else V3((p[0] - core(p[2]).x, p[1] - core(p[2]).y, .1)).normalized() for p, n in zip(b.v, b.n)]
    for p in tips:
        for q in range(2 if far else 5):
            s = r.uniform(2.0, 2.9) * (1.35 if far else 1) * h / 11; e = Matrix.Rotation(r.uniform(0, 6.28), 3, 'Z') @ Matrix.Rotation(r.uniform(-.75, .75), 3, 'X') @ Matrix.Rotation(r.uniform(-.6, .6), 3, 'Y'); c = p + V3((r.uniform(-.7, .7), r.uniform(-.7, .7), r.uniform(-.45, .75))); Q = [c + e @ V3((x * s / 2, y * s / 2, 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; g = min(1, max(.38, .62 + (c.z - cc.z) * .13)); hue = r.random(); b.face(Q, [(0, 0), (1, 0), (1, 1), (0, 1)], 'JungleLeaf', [(.7, g, hue)] * 4, [((x - cc).normalized() + V3((0, 0, .45))).normalized() for x in Q])
    if not far:
        for q in range(5): a = r.uniform(0, 6.28); p = core(h * r.uniform(.66, .9)) + V3((math.cos(a), math.sin(a), 0)) * r.uniform(.9, 2.4); L = r.uniform(2.5, 5); n0 = len(b.v); b.tube([p, p + V3((.12, .05, -L * .5)), p + V3((.05, .15, -L))], .022, 3, 'JBark', 1, lambda q: (q, .7, .5), False); b.n[n0:] = [V3((math.cos(a), math.sin(a), .2))] * (len(b.v) - n0)
    return b.make(f'JTree{"AB"[i]}_LOD{int(far)}')
def palm(i, h, far):
    r = random.Random(90 + i); b = B(); cv = 1.5 + .7 * i; core = lambda t: V3((cv * t * t, .25 * math.sin(t * 3), -.4 + (h + .4) * t)); n = 4 if far else 11; b.tube([core(j / n) for j in range(n + 1)], [.17 * (1 - .42 * j / n) + (.045 if j == 0 else 0) + (0 if far else .012 * (j % 2)) for j in range(n + 1)], 5 if far else 9, 'JBark', .8, lambda q: (0, .55 + .4 * q, .8), False); b.n = [V3((p[0] - cv * max(0, p[2] / h) ** 2, p[1], .1)).normalized() for p in b.v]; top = core(1); N = 9 if far else 16
    for j in range(N): a = j * 2.399; t = j / N; strip(b, top, V3((math.cos(a), math.sin(a), 0)), r.uniform(2.6, 3.3) * (1 - .15 * t), 1.5, 2 if far else 5, 'Palm', .95 - .60 * t, .22, .42, .9, .30 + .75 * t, top - V3((0, 0, .8)), r.random())
    return b.make(f'Palm{"AB"[i]}_LOD{int(far)}')
for i, h in enumerate((11.5, 9.0, 7.0)): pine(i, h, 0); pine(i, h, 1)
for i, h in enumerate((13.0, 10.0)): jtree(i, h, 0); jtree(i, h, 1)
for i, h in enumerate((7.5, 5.6)): palm(i, h, 0); palm(i, h, 1)
# ------------------------------------------------------------------ scanned props, reduced for phones
def scan(k, pick, name, mat, n0, n1, size=None, ground=True, axis=None):
    pre = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=A + f'models/{k}/{k}.gltf'); new = [o for o in bpy.data.objects if o not in pre]; ms = [o for o in new if o.type == 'MESH' and (pick is None or o.name in pick)]; names = [q.name for q in new]; act(ms[0], *ms[1:])
    if len(ms) > 1: bpy.ops.object.join()
    o = bpy.context.active_object; w = o.matrix_world.copy(); o.parent = None; o.data.transform(w); o.matrix_world = Matrix.Identity(4); [bpy.data.objects.remove(bpy.data.objects[q]) for q in names if q in bpy.data.objects and q != o.name]
    if axis: o.data.transform(axis)
    c = np.array([v.co for v in o.data.vertices]); mn, mx = c.min(0), c.max(0); s = (size / max(mx - mn)) if size else 1; o.data.transform(Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation((-(mn[0] + mx[0]) / 2, -(mn[1] + mx[1]) / 2, -mn[2]))); o.name = name + '_LOD0'; t = tr(o)
    q = bmesh.new(); q.from_mesh(o.data); bmesh.ops.remove_doubles(q, verts=q.verts, dist=.0002); q.to_mesh(o.data); q.free(); t = tr(o)
    if t > n0: act(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = n0 / t; bpy.ops.object.modifier_apply(modifier='d')
    o.data.materials.clear(); o.data.materials.append(M(mat)); [setattr(p, 'material_index', 0) for p in o.data.polygons]; o.data.uv_layers[0].name = 'UV'
    for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
    a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([0, 1, .5, 1], np.float32), len(a.data))); DONE.append(o); lod1(o, n1 / max(tr(o), n1 + 1)); return o
for i, (n, a) in enumerate(((1, 900), (2, 800), (4, 800), (6, 900))): scan('rock_moss_set_01', [f'rock_moss_set_01_rock0{n}'], f'Rock{"ABCD"[i]}', 'RockMossA', a, 130, 1.0)
for i, n in enumerate(('07', '10', '12')): scan('rock_moss_set_02', [f'rock_moss_set_02_rock{n}'], f'Rock{"EFG"[i]}', 'RockMossB', 800, 130, 1.0)
scan('boulder_01', None, 'Boulder', 'BoulderM', 1300, 200, 1.0); scan('dead_tree_trunk_02', None, 'Ob_Log', 'DeadTrunk', 1300, 260, 1.62); scan('tree_stump_01', None, 'Stump', 'StumpM', 900, 160, 1.3); scan('fern_02', ['fern_02_a'], 'FernA', 'Fern', 520, 170); scan('fern_02', ['fern_02_c'], 'FernB', 'Fern', 520, 170); scan('shrub_sorrel_01', ['shrub_sorrel_01_a', 'shrub_sorrel_01_d', 'shrub_sorrel_01_i'], 'Sorrel', 'Sorrel', 420, 150, 1.0)
scan('treasure_chest', None, 'Chest', 'ChestM', 3000, 700, .95); scan('wooden_crate_01', None, 'Ob_Crate', 'CrateM', 700, 200, 1.05); scan('wooden_lantern_01', None, 'LanternBody', 'LanternM', 900, 200, .55); scan('root_cluster_01', None, 'Roots', 'RootsM', 1200, 220, 3.0)
# ------------------------------------------------------------------ buildings and ski gear
def chalet():
    b = B(); w, d, h = 6.4, 5.4, 2.9; b.box((0, 0, .1), (w + .5, d + .5, 1.0), 'Stone', 2.2)
    for z in np.arange(.72, h + .55, .235):          # stacked round logs with crossed corners
        for y in (-d / 2, d / 2): b.tube([(-w / 2 - .32, y, z), (w / 2 + .32, y, z)], .128, 7, 'WoodDark', 1.1)
        for x in (-w / 2, w / 2): b.tube([(x, -d / 2 - .32, z + .117), (x, d / 2 + .32, z + .117)], .128, 7, 'WoodDark', 1.1)
    top = h + .60; rise = 2.1; ov = .95; ang = math.atan2(rise, w / 2)
    for y in (-d / 2, d / 2): b.face([(-w / 2, y, top - .1), (w / 2, y, top - .1), (0, y, top + rise - .1)][::1 if y < 0 else -1], [(0, 0), (3, 0), (1.5, 1.2)][::1 if y < 0 else -1], 'Planks')
    for s in (1, -1):
        L = math.hypot(w / 2, rise) + ov; R = Matrix.Rotation(s * ang, 3, 'Y'); c = V3((s * (w / 4 + ov * .30), 0, top + rise / 2 - ov * .30)); b.box(c + R @ V3((0, 0, .06)), (L, d + 1.9, .12), 'Planks', 1.6, R); n = 10; m = 7; G = []
        for i in range(n + 1):
            G.append([])
            for j in range(m + 1): x, y = -L / 2 + L * i / n, -(d + 2.0) / 2 + (d + 2.0) * j / m; e = min(1, min(n - i if s > 0 else i, 9) / 1.2 + .25) * min(1, min(j, m - j) / .8 + .30); G[-1].append(c + R @ V3((x, y, .13 + .40 * e ** .5 + .05 * noise.noise(V3((x * 1.2, y * 1.2, s * 3))))))
        for i in range(n):
            for j in range(m): b.face([G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]], [(q.x / 2.5, q.y / 2.5) for q in (G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1])], 'SnowProp')
        for j in (0, m):
            for i in range(n): q = [G[i][j], G[i + 1][j]]; dn = R @ V3((0, 0, -.42)); b.face([q[0] + dn * .6, q[1] + dn * .6, q[1], q[0]][::-1 if j else 1], [(0, 0), (.2, 0), (.2, .2), (0, .2)], 'SnowProp')
    for x in (-1.75, 1.75):
        b.box((x, -d / 2 - .13, 1.95), (1.15, .10, 1.05), 'WindowGlow', 1.15); [b.box((x + a, -d / 2 - .19, 1.95), (.09, .10, 1.2), 'Planks', 1) for a in (-.6, 0, .6)]; [b.box((x, -d / 2 - .20, 1.95 + a), (1.35, .11, .09), 'Planks', 1) for a in (-.56, 0, .56)]; [b.box((x + a, -d / 2 - .20, 1.95), (.42, .06, 1.15), 'OldPlanks', .9) for a in (-.88, .88)]
    b.box((0, -d / 2 - .14, 1.62), (1.05, .12, 2.0), 'OldPlanks', 1.0); b.box((0, -d / 2 - .55, .40), (2.2, .8, .35), 'Stone', 1.5); b.box((1.7, .9, top + 1.7), (.75, .75, 2.2), 'Stone', 1.4); b.box((1.7, .9, top + 2.85), (.92, .92, .16), 'SnowProp', 1)
    for x in np.arange(-w / 2 + .3, w / 2, .8): b.box((x, 0, top + .02 + 0), (.12, d + 1.7, .14), 'WoodDark', 1)
    o = b.make('Chalet_LOD0', 45); lod1(o, .22)
chalet()
b = B(); [b.tube([(x, 0, -.3), (x + .02, .01, 1.15)], [.075, .06], 7, 'WoodDark', .8) for x in (-1.9, 0, 1.9)]; [b.tube([(-2.0, -.07, z), (0, -.09 + dz, z + .03), (2.0, -.07, z - .02)], .045, 6, 'WoodDark', .8) for z, dz in ((.45, .02), (.88, -.02))]; [b.box((x, 0, 1.17), (.20, .20, .07), 'SnowProp') for x in (-1.9, 0, 1.9)]; lod1(b.make('Fence_LOD0'), .35)
b = B(); b.tube([(0, 0, -.5), (0, 0, 8.6)], [.24, .15], 12, 'SteelPaint', 1.5); b.box((0, 0, .15), (1.1, 1.1, .7), 'Stone', 1.5); b.box((0, 0, 8.45), (4.6, .20, .24), 'SteelPaint'); [b.box((x, 0, 8.72), (.10, 1.3, .30), 'Metal') for x in (-2.2, 2.2)]; [b.tube([(x - .05, y, 8.86), (x + .05, y, 8.86)], .15, 10, 'Metal') for x in (-2.2, 2.2) for y in (-.5, -.17, .17, .5)]; [b.box((.26, 0, z), (.05, .36, .04), 'Metal') for z in np.arange(1.2, 8.2, .4)]; lod1(b.make('Pylon_LOD0'), .3)
b = B(); b.tube([(0, 0, 0), (0, .05, -.5), (0, .25, -1.1), (0, .25, -2.0)], .035, 6, 'Metal'); b.tube([(-.75, .25, -2.0), (.75, .25, -2.0)], .03, 6, 'Metal'); [b.tube([(x, .25, -2.0), (x, .28, -2.55), (x, -.25, -2.62)], .025, 5, 'Metal') for x in (-.75, .75)]; [b.box((0, .0 - .10 + i * .115, -2.60 + .01 * i), (1.5, .10, .035), 'Planks') for i in range(4)]; [b.box((0, .29, -2.4 + i * .13), (1.5, .035, .10), 'Planks') for i in range(4)]; b.box((0, .06, -2.55), (1.45, .42, .07), 'SnowProp'); lod1(b.make('Chair_LOD0'), .35)
b = B(); b.tube([(0, 0, -.4), (.03, 0, 1.5), (0, 0, 2.7)], [.085, .07, .06], 8, 'WoodDark', .8); b.tube([(0, 0, 2.5), (.35, 0, 2.62), (.62, 0, 2.55)], .035, 6, 'WoodDark'); b.box((0, 0, 2.72), (.2, .2, .07), 'SnowProp'); o = b.make('LanternPost_LOD0'); ln = bpy.data.objects['LanternBody_LOD0'].copy(); ln.data = ln.data.copy(); sc.collection.objects.link(ln); ln.data.transform(Matrix.Translation((.60, 0, 1.98))); act(o, ln); bpy.ops.object.join(); lod1(o, .3)
b = B(); b.tube([(0, 0, -.3), (0, .02, 1.9)], [.08, .06], 8, 'WoodDark', .8); [b.box((sx * .28, -.09, z), (1.1, .06, .26), 'OldPlanks', .8, Matrix.Rotation(a, 3, 'Y')) for sx, z, a in ((1, 1.62, .05), (-1, 1.25, -.06))]; b.box((0, 0, 1.93), (.2, .2, .08), 'SnowProp'); lod1(b.make('Sign_LOD0'), .5)
# ------------------------------------------------------------------ ruins and the ancient penguin statue
def lathe(b, prof, k, mat, t, c=(0, 0, 0), jag=0):
    P = [[V3(c) + V3((math.cos(q) * r, math.sin(q) * r, z + (jag * noise.noise(V3((math.cos(q) * 2, math.sin(q) * 2, 5))) if i >= len(prof) - 2 else 0))) for q in [j / k * math.tau for j in range(k)]] for i, (r, z) in enumerate(prof)]
    for i in range(len(P) - 1):
        for j in range(k): j2 = (j + 1) % k; W = max(1, round(math.tau * prof[1][0] / t)); b.face([P[i][j], P[i][j2], P[i + 1][j2], P[i + 1][j]], [(j / k * W, prof[i][1] / t), ((j + 1) / k * W, prof[i][1] / t), ((j + 1) / k * W, prof[i + 1][1] / t + .02), (j / k * W, prof[i + 1][1] / t + .02)], mat)
    b.face(P[-1], [(p.x, p.y) for p in P[-1]], mat)
b = B(); b.box((0, 0, .15), (1.25, 1.25, .5), 'MossStone', 1.8); lathe(b, [(.52, .4), (.52, .55), (.44, .68), (.41, .8), (.39, 2.4), (.37, 3.9), (.36, 4.3), (.05, 4.32)], 16, 'MossStone', 1.8, jag=.7); lod1(b.make('Pillar_LOD0'), .35)
b = B()
for s in (1, -1): b.box((s * 5.9, 0, .2), (1.6, 1.6, .7), 'MossStone', 2); b.box((s * 5.9, 0, 2.6), (1.15, 1.15, 4.4), 'MossStone', 2); b.box((s * 5.85, 0, 4.95), (1.5, 1.5, .35), 'MossStone', 2)
pr = None
for i in range(17):                                     # wide arch over both tracks
    a = math.pi * i / 16; p = lambda r: V3((-math.cos(a) * r * 1.0, 0, 5.1 + math.sin(a) * r * .42)); cur = (p(5.35), p(6.45))
    if pr:
        for y in (-.55, .55): q = [pr[0], cur[0], cur[1], pr[1]]; q = [V3((v.x, y, v.z)) for v in q]; b.face(q if y > 0 else q[::-1], [(v.x / 2, v.z / 2) for v in (q if y > 0 else q[::-1])], 'MossStone')
        for k, rv in ((0, 1), (1, -1)): q = [V3((pr[k].x, -.55, pr[k].z)), V3((cur[k].x, -.55, cur[k].z)), V3((cur[k].x, .55, cur[k].z)), V3((pr[k].x, .55, pr[k].z))][::rv]; b.face(q, [(v.x / 2, v.y / 2) for v in q], 'MossStone')
    pr = cur
b.box((0, 0, 7.95), (1.3, 1.35, 1.0), 'MossStone', 1.5); lod1(b.make('RuinArch_LOD0'), .4)
b = B()
for i in range(5):
    for j in range(3 - (i in (0, 4)) - (i == 1)): b.box((-1.9 + i * .95 + .2 * (j % 2), random.uniform(-.05, .05), .28 + j * .58), (.93, .75, .56), 'MossStone', 1.9, Matrix.Rotation(random.uniform(-.05, .05), 3, 'Z'))
b.box((1.2, -.9, .22), (.9, .6, .5), 'MossStone', 1.9, Matrix.Rotation(.6, 3, 'Z')); lod1(b.make('RuinWall_LOD0'), .6)
with bpy.data.libraries.load(D + '/penguin_static.blend') as (f, t): t.objects = [n for n in f.objects if n.startswith(('Body', 'Flipper', 'Tail', 'Foot', 'Beak'))]
P = [o for o in t.objects if o]; [sc.collection.objects.link(o) for o in P]; act(P[0], *P[1:]); bpy.ops.object.join(); st = bpy.context.active_object; st.data.transform(Matrix.Translation((0, 0, .42)) @ Matrix.Scale(1.45, 4)); d = st.modifiers.new('d', 'DECIMATE'); d.ratio = 1500 / tr(st); bpy.ops.object.modifier_apply(modifier='d'); st.data.materials.clear(); st.data.materials.append(M('MossStone')); [setattr(p, 'material_index', 0) for p in st.data.polygons]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.cube_project(cube_size=1.6); bpy.ops.object.mode_set(mode='OBJECT'); st.data.uv_layers.active.name = 'UV'
for a in list(st.data.color_attributes): st.data.color_attributes.remove(a)
b = B(); b.box((0, 0, .1), (1.25, 1.25, .4), 'MossStone', 1.6); b.box((0, 0, .34), (1.05, 1.05, .22), 'MossStone', 1.6); o = b.make('Statue_LOD0'); act(o, st); bpy.ops.object.join(); lod1(o, .25)
# ------------------------------------------------------------------ obstacles (each fits one 1.55 m lane)
def gate(nm, beam, cloth, snow):
    b = B(); [b.tube([(x, 0, -.3), (x * 1.01, .02, 2.25)], [.085, .07], 8, beam, .8) for x in (-.72, .72)]; b.tube([(-.92, 0, 1.98), (.92, .02, 2.02)], .085, 8, beam, .8); b.tube([(-.80, -.04, 1.02), (.80, -.03, .99)], .075, 8, beam, .8)
    for i in range(4): b.box((0, -.10, 1.18 + i * .20), (1.42, .05, .18), 'OldPlanks', 1.1, Matrix.Rotation(random.uniform(-.02, .02), 3, 'Y'))
    b.box((0, -.145, 1.48), (.95, .02, .55), cloth, 1.0)
    if snow:
        b.box((0, 0, 2.11), (1.75, .24, .10), 'SnowProp')
        for i in range(9): x = -.62 + i * .155; L = random.uniform(.10, .26); lathe(b, [(.004, -L), (.018, -L * .5), (.030, 0)], 5, 'Ice', 1, (x, -.04, .95))
    return lod1(b.make(nm + '_LOD0'), .4)
gate('Ob_GateSnow', 'WoodDark', 'ClothRed', True); gate('Ob_GateJungle', 'WoodDark', 'ClothGreen', False)
def crystal(b, c, h, r, tilt, mat):
    R = Matrix.Rotation(tilt[0], 3, 'X') @ Matrix.Rotation(tilt[1], 3, 'Y'); k = 6; ring = lambda rr, z: [V3(c) + R @ V3((math.cos(q) * rr, math.sin(q) * rr, z)) for q in [j / k * math.tau + r * 9 for j in range(k)]]; P = [ring(r * .9, -.25), ring(r, h * .35), ring(r * .82, h * .78)]; tip = V3(c) + R @ V3((r * .15, 0, h))
    for i in range(2):
        for j in range(k): j2 = (j + 1) % k; b.face([P[i][j], P[i][j2], P[i + 1][j2], P[i + 1][j]], [(j / k * 2, i), ((j + 1) / k * 2, i), ((j + 1) / k * 2, i + 1), (j / k * 2, i + 1)], mat)
    for j in range(k): b.face([P[2][j], P[2][(j + 1) % k], tip], [(j / k * 2, 0), ((j + 1) / k * 2, 0), (j / k * 2, .6)], mat)
b = B(); [crystal(b, (x, y, 0), h, r, tl, 'Ice') for x, y, h, r, tl in ((0, 0, 1.95, .34, (.03, .05)), (.42, .05, 1.35, .25, (-.05, .30)), (-.42, .02, 1.5, .27, (.04, -.26)), (.15, -.34, .95, .21, (.40, .12)), (-.22, -.30, .80, .19, (.35, -.22)), (.60, -.10, .7, .15, (.1, .5)), (-.62, -.05, .6, .15, (.1, -.5)))]; lod1(b.make('Ob_Ice_LOD0', 5), .9)
b = B(); n = 22; m = 14; S = lambda i, j: (lambda d: d * (.78 + .05 * noise.noise(d * 2.2) + .025 * noise.noise(d * 6)))(V3((math.sin(math.pi * i / m) * math.cos(j / n * math.tau), math.sin(math.pi * i / m) * math.sin(j / n * math.tau), math.cos(math.pi * i / m))))
for i in range(m):
    for j in range(n): q = [S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1)]; b.face(q, [(j / n * 2, i / m), (j / n * 2, (i + 1) / m), ((j + 1) / n * 2, (i + 1) / m), ((j + 1) / n * 2, i / m)], 'SnowProp')
lod1(b.make('Snowball_LOD0', 180), .35)
# ------------------------------------------------------------------ rope swing frame over both tracks
b = B(); [b.tube([(s * 6.3, 0, -1.2), (s * 6.1, 0, 3), (s * 5.9, 0, 7.4)], [.30, .26, .22], 10, 'WoodDark', 1.3) for s in (1, -1)]; b.tube([(-7.0, 0, 7.2), (0, 0, 7.45), (7.0, 0, 7.2)], [.22, .24, .22], 10, 'WoodDark', 1.3); [b.tube([(s * 6.05, 0, 5.4), (s * 4.2, 0, 7.25)], .13, 8, 'WoodDark', 1) for s in (1, -1)]
for s in (1, -1): [b.tube([(s * 5.95 + .30 * math.cos(q), .30 * math.sin(q), 7.05 + q * .02) for q in np.linspace(0, math.tau * 2, 22)], .035, 5, 'RopeM', .3)]
lod1(b.make('RopeFrame_LOD0'), .4)
# ------------------------------------------------------------------ pickups
def extr(b, poly, y0, y1, mat, sc_=1.0):
    n = len(poly); f = [V3((x, y0, z)) for x, z in poly]; k = [V3((x, y1, z)) for x, z in poly]; b.face(f, [(p.x + .5, p.z + .5) for p in f], mat)
    for i in range(n): j = (i + 1) % n; b.face([f[j], f[i], k[i], k[j]], [(0, 0), (.1, 0), (.1, .1), (0, .1)], mat)
def coin():
    b = B(); n = 28; cir = lambda r, y: [V3((math.cos(a) * r, y, math.sin(a) * r)) for a in [i / n * math.tau for i in range(n)]]
    for s in (-1, 1):
        R = [cir(.30, 0), cir(.30, .030 * s), cir(.285, .044 * s), cir(.255, .044 * s), cir(.245, .030 * s)]
        for a, c in zip(R, R[1:]):
            for i in range(n): j = (i + 1) % n; q = [a[i], a[j], c[j], c[i]]; b.face(q if s > 0 else q[::-1], [(.1, .1)] * 4, 'Gold')
        b.face(R[-1] if s < 0 else R[-1][::-1], [(.5, .5)] * n, 'Gold'); fish = [(math.cos(a) * .135 - .035, math.sin(a) * .078) for a in np.linspace(.32, math.tau - .32, 16)]; fish = [(-x, z) for x, z in fish]; body = [(x + .0, z) for x, z in fish]; tail = [(-.075, .0), (-.185, .085), (-.155, 0), (-.185, -.085)]
        for p in ([(math.cos(a) * .130 + .035, math.sin(a) * .075) for a in [i / 16 * math.tau for i in range(16)]], tail): q = [(x * s * -1, z) for x, z in p]; q = q if s < 0 else q; ar = sum(q[i][0] * q[(i + 1) % len(q)][1] - q[(i + 1) % len(q)][0] * q[i][1] for i in range(len(q))); q = q if (ar < 0) == (s < 0) else q[::-1]; extr(b, q, .041 * s, .028 * s, 'Gold')
    o = b.make('Coin_LOD0', 35); lod1(o, .4)
coin(); b = B(); crystal(b, (0, 0, .10), .42, .15, (0, 0), 'GemM'); [crystal(b, (x, 0, .10), .26, .09, (0, t), 'GemM') for x, t in ((.14, .35), (-.14, -.35))]; lod1(b.make('Gem_LOD0', 5), .9)
b = B(); arc = [V3((-math.cos(a) * .20, 0, .28 - math.sin(a) * .20)) for a in np.linspace(0, math.pi, 12)]; b.tube([V3((-.20, 0, .34))] + arc + [V3((.20, 0, .34))], .078, 10, 'RedPaint'); [b.tube([(x, 0, .33), (x, 0, .46)], .080, 10, 'Chrome') for x in (-.20, .20)]; lod1(b.make('P_Magnet_LOD0'), .6)
b = B(); extr(b, [(.05, .50), (-.17, .20), (-.02, .20), (-.08, -.06), (.17, .28), (.02, .28)], -.06, .06, 'Gold'); extr(b, [(.05, .50), (-.17, .20), (-.02, .20), (-.08, -.06), (.17, .28), (.02, .28)][::-1], .06, -.06, 'Gold'); lod1(b.make('P_Dash_LOD0', 20), .9)
b = B(); sh = [(0, .50), (.12, .46), (.24, .45), (.235, .22), (.17, .08), (0, -.05), (-.17, .08), (-.235, .22), (-.24, .45), (-.12, .46)]; [extr(b, [(x * k, .23 + (z - .23) * k) for x, z in sh][::r], y0, y1, m) for k, y0, y1, m, r in ((1, -.05, .05, 'Chrome', 1), (1, .05, -.05, 'Chrome', -1), (.78, -.075, 0, 'BlueGlow', 1), (.78, .075, 0, 'BlueGlow', -1))]; lod1(b.make('P_Shield_LOD0', 20), .9)
for o in DONE:
    if o.name not in bpy.data.objects: continue
    if 'Col' not in o.data.color_attributes: a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([0, 1, .5, 1], np.float32), len(a.data)))
EX = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith(('_LOD0', '_LOD1'))]; act(EX[0], *EX[1:]); print('KIT', len(EX), {o.name[:-5]: (tr(o), tr(bpy.data.objects[o.name[:-1] + '1'])) for o in EX if o.name.endswith('0')}); print('MATS', sorted({m.name for o in EX for m in o.data.materials}))
bpy.ops.export_scene.fbx(filepath=OUT + 'kit.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, bake_anim=False, mesh_smooth_type='OFF', use_tspace=False, path_mode='STRIP', colors_type='LINEAR'); bpy.ops.wm.save_as_mainfile(filepath=D + '/kit.blend'); print('exported')

"""Skeleton, weights and hand-keyed movement for the Twin Penguins. Exports penguin.fbx for Unity."""
import bpy, math, sys, os
from mathutils import Vector, Matrix, Euler
D = os.path.dirname(os.path.abspath(__file__)); EX = D + '/../export/penguin/'; SHEET = '--sheet' in sys.argv
bpy.ops.wm.open_mainfile(filepath=D + '/penguin_static.blend'); sc = bpy.context.scene; sc.render.fps = 30
def act(o, *more):
    for q in bpy.context.selected_objects: q.select_set(False)
    for q in (*more, o): q.select_set(True)
    bpy.context.view_layer.objects.active = o
C = lambda n: sum((v.co for v in bpy.data.objects[n].data.vertices), Vector()) / len(bpy.data.objects[n].data.vertices)
kn = C('ScarfKnot'); tl = lambda n, t: (lambda V: sum(V, Vector()) / len(V))([v.co.copy() for v in bpy.data.objects[n].data.vertices][int(t * 16) * 12:int(t * 16) * 12 + 12])
J = dict(hips=((0, .005, .20), (0, .005, .38), None), spine=((0, .005, .38), (0, .0, .56), 'hips'), chest=((0, .0, .56), (0, .0, .72), 'spine'), neck=((0, .0, .72), (0, -.015, .85), 'chest'), head=((0, -.015, .85), (0, -.03, 1.12), 'neck'), jaw=((0, -.165, .934), (0, -.27, .925), 'head'), tail=((0, .15, .16), (0, .28, .06), 'hips'))
for s, x in (('.L', 1), ('.R', -1)):
    f = lambda *v: (v[0] * x, v[1], v[2]); J.update({'flip' + s: (f(.175, .005, .66), f(.225, .010, .53), 'chest'), 'flip2' + s: (f(.225, .010, .53), f(.270, .022, .39), 'flip' + s), 'flip3' + s: (f(.270, .022, .39), f(.298, .052, .27), 'flip2' + s), 'thigh' + s: (f(.088, .012, .245), f(.088, .020, .135), 'hips'), 'shin' + s: (f(.088, .020, .135), f(.088, .020, .052), 'thigh' + s), 'foot' + s: (f(.088, .020, .052), f(.094, -.085, .018), 'shin' + s), 'toe' + s: (f(.094, -.085, .018), f(.098, -.155, .015), 'foot' + s)})
    c = C('Eye' + s[1]); J['lid' + s] = (tuple(c), tuple(c + Vector((.02 * x, 0, 0))), 'head')
for k in (0, 1):
    p = 'chest'
    for i in range(4): n = f'scarf{k}_{i}'; J[n] = (tuple(tl(f'ScarfTail{k}', i / 4)), tuple(tl(f'ScarfTail{k}', (i + 1) / 4)), p); p = n
p = 'chest'; zc = [.735, .59, .44, .29, .14]; yc = [.17, .225, .265, .30, .335]
for i in range(4): J[f'cape_{i}'] = ((0, yc[i], zc[i]), (0, yc[i + 1], zc[i + 1]), p); p = f'cape_{i}'
ad = bpy.data.armatures.new('Rig'); R = bpy.data.objects.new('Rig', ad); sc.collection.objects.link(R); act(R); bpy.ops.object.mode_set(mode='EDIT')
for n, (a, b, p) in J.items(): e = ad.edit_bones.new(n); e.head = a; e.tail = b; e.parent = ad.edit_bones[p] if p else None
bpy.ops.object.mode_set(mode='OBJECT')
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
def ladder(x, st):
    """Smooth weights along ordered (bone, start) steps; st = [(bone, from, to)...]."""
    w = {st[0][0]: 1.0}
    for b, a, c in st[1:]: t = ss(a, c, x); w = {k: v * (1 - t) for k, v in w.items()}; w[b] = w.get(b, 0) + t
    return w
trunk = lambda c: ladder(c.z, [('hips', 0, 0), ('spine', .30, .48), ('chest', .50, .64), ('neck', .69, .80), ('head', .80, .90)])
def weights(n, c, i):
    s = '.L' if c.x > 0 else '.R'
    if n == 'Body':
        w = trunk(c); t = .45 * ss(.17, .10, c.z) * ss(.02, .07, abs(c.x)); w = {k: v * (1 - t) for k, v in w.items()}; w['thigh' + s] = t; return w
    if n == 'Tail': return ladder(c.y, [('hips', 0, 0), ('tail', .13, .20)])
    if n.startswith('Flipper'): return ladder(-c.z, [('chest', -9, -9), ('flip' + s, -.70, -.645), ('flip2' + s, -.56, -.49), ('flip3' + s, -.42, -.35)])
    if n.startswith('Claw'): return {'toe' + s: 1}
    if n.startswith('Foot'):
        w = ladder(-c.z, [('thigh' + s, -9, -9), ('shin' + s, -.155, -.115), ('foot' + s, -.075, -.045)]); t = ss(-.065, -.105, c.y); w = {k: v * (1 - t) for k, v in w.items()}; w['toe' + s] = t; return w
    if n == 'BeakLower': return {'jaw': 1}
    if n.startswith('LidUp'): return {'lid' + s: 1}
    if n.startswith(('Eye', 'Lid', 'Beak', 'Shades', 'Hat', 'Crown')): return {'head': 1}
    if n in ('Scarf', 'Cape_Collar', 'Cape_Clasp'): return {'chest': .55, 'neck': .45}
    if n == 'ScarfKnot': return {'chest': .8, 'neck': .2}
    if n.startswith('ScarfTail'): k = n[-1]; t = (i // 12) / 16; return ladder(t, [('chest', 0, 0), (f'scarf{k}_0', .0, .06), (f'scarf{k}_1', .18, .32), (f'scarf{k}_2', .43, .57), (f'scarf{k}_3', .68, .82)])
    if n in ('Cape_Cloth', 'Cape_Trim'): t = .74 - c.z; return ladder(t, [('chest', 0, 0), ('cape_0', .0, .08), ('cape_1', .10, .20), ('cape_2', .25, .35), ('cape_3', .40, .50)])
    if n.startswith('Pack_Strap'): return trunk(c)
    if n.startswith('Pack'): return {'spine': .45, 'chest': .55}
    return {'hips': 1}
bad = 0; SK = [o for o in sc.objects if o.type == 'MESH' and o.name != 'Plane']
for o in SK:
    g = {k: o.vertex_groups.new(name=k) for k in J}
    for v in o.data.vertices:
        w = {k: x for k, x in weights(o.name, v.co, v.index).items() if x > .012}; t = sum(w.values()); bad += t <= 0
        for k, x in sorted(w.items(), key=lambda q: -q[1])[:4]: g[k].add([v.index], x / t, 'REPLACE')
print('unweighted', bad)
groups = dict(Penguin=[o for o in SK if o.name.startswith(('Body', 'Flipper', 'Tail', 'Foot', 'Claw', 'Beak', 'Eye', 'Lid'))], Scarf=[o for o in SK if o.name.startswith('Scarf')], **{k: [o for o in SK if o.name.startswith(k + '_')] for k in ('Shades', 'Hat', 'Pack', 'Crown', 'Cape')})
fz = bpy.data.objects['Body'].data.materials[0].copy(); fz.name = 'PenguinFeathers'
for o in groups['Penguin']:                                      # feathers go last so extra fur layers draw over them only
    o.data.materials.clear(); [o.data.materials.append(m) for m in (bpy.data.materials['Penguin'], fz)]; k = 1 if o.name.startswith(('Body', 'Flipper', 'Tail')) else 0
    for p in o.data.polygons: p.material_index = k
OUT = []
for nm, L in groups.items(): act(L[0], *L[1:]); bpy.ops.object.join(); o = bpy.context.active_object; o.name = nm; o.data.name = nm; OUT.append(o)
tr = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
for o in list(OUT):
    l = o.copy(); l.data = o.data.copy(); sc.collection.objects.link(l); l.name = o.name + '_LOD1'; act(l); d = l.modifiers.new('d', 'DECIMATE'); d.ratio = .42 if o.name == 'Penguin' else .5; bpy.ops.object.modifier_apply(modifier='d'); OUT.append(l)
for o in OUT: o.parent = R; m = o.modifiers.new('Armature', 'ARMATURE'); m.object = R
print('meshes', {o.name: tr(o) for o in OUT})
# -------------------------------------------------------------- movement
PB = R.pose.bones; REST = {n: ad.bones[n].matrix_local.to_3x3() for n in J}; KEY = [n for n in J if not n.startswith(('scarf', 'cape'))]
for b in PB: b.rotation_mode = 'QUATERNION'
def rot(n, x=0, y=0, z=0): r = Euler([math.radians(q) for q in (x, y, z)], 'XYZ').to_matrix(); PB[n].rotation_quaternion = (REST[n].inverted() @ r @ REST[n]).to_quaternion()
def mv(*v): PB['hips'].location = REST['hips'].inverted() @ Vector(v)
def curve(K, p, loop=False):
    n = len(K); K = ([(a - 1, b) for a, b in K[-2:]] + K + [(a + 1, b) for a, b in K[:2]]) if loop else [(K[0][0] - .2, K[0][1])] + K + [(K[-1][0] + .2, K[-1][1])]; p = p % 1 if loop else min(max(p, K[1][0]), K[-2][0])
    for i in range(1, len(K) - 2):
        (x0, y0), (x1, y1), (x2, y2), (x3, y3) = K[i - 1:i + 3]
        if x1 <= p <= x2: t = (p - x1) / ((x2 - x1) or 1); a = (y2 - y0) / (x2 - x0) * (x2 - x1); b = (y3 - y1) / (x3 - x1) * (x2 - x1); return (2 * t ** 3 - 3 * t * t + 1) * y1 + (t ** 3 - 2 * t * t + t) * a + (-2 * t ** 3 + 3 * t * t) * y2 + (t ** 3 - t * t) * b
    return K[-2][1]
def flip(raise_, back=0, curl=0, tw=0, only=None):               # degrees: out to the side, backwards, tip bend, twist
    for s, x in (('.L', 1), ('.R', -1)):
        if only and s != only: continue
        rot('flip' + s, back, -raise_ * x, tw * x); rot('flip2' + s, back * .25, -curl * x); rot('flip3' + s, back * .15, -curl * 1.2 * x)
def pose(d):
    for n in KEY: rot(n)
    mv(*d.get('move', (0, 0, 0)))
    if 'flip' in d: flip(*d['flip'])
    for k, v in d.items():
        if k in ('move', 'flip'): continue
        v = (list(v) + [0, 0, 0])[:3]
        if k == 'flipL': flip(*v, only='.L')
        elif k == 'flipR': flip(*v, only='.R')
        elif k + '.L' in J: rot(k + '.L', *v); rot(k + '.R', v[0], -v[1], -v[2])
        else: rot(k, *v)
def blend(keys, p):
    ks = []
    for _, d in keys: ks += [k for k in d if k not in ks]
    pose({k: tuple(curve([(t, (list(d.get(k, ())) + [0, 0, 0, 0])[i]) for t, d in keys], p) for i in range(4 if k == 'flip' else 3)) for k in ks})
HIP = [(0, 44), (.14, 16), (.30, -22), (.42, -40), (.54, -24), (.70, 26), (.86, 52)]; KNE = [(0, 6), (.15, 22), (.30, 10), (.42, 24), (.56, 74), (.72, 70), (.88, 20)]; ANK = [(0, 14), (.14, 4), (.30, -10), (.42, -46), (.56, -40), (.74, 6), (.90, 20)]
def low(): bpy.context.view_layer.update(); return min(min(PB[b + s].head.z - r, PB[b + s].tail.z - r2) for s in ('.L', '.R') for b, r, r2 in (('toe', .016, .012), ('foot', .050, .016)))
def run(p, f=0, lean=17):
    for n in KEY: rot(n)
    for s, q, x in (('.L', p, 1), ('.R', p + .5, -1)): rot('thigh' + s, -curve(HIP, q, True), 0, 0); rot('shin' + s, curve(KNE, q, True)); rot('foot' + s, -curve(ANK, q, True) + 4); rot('toe' + s, 26 * max(0, math.sin(math.tau * (q - .24))) if .24 < q % 1 < .5 else 0)
    w = math.sin(math.tau * p + .5); c2 = math.cos(math.tau * 2 * p); rot('hips', lean * .55, 7.5 * w, 7 * math.cos(math.tau * p)); rot('spine', lean * .25, -2 * w, -4 * math.cos(math.tau * p)); rot('chest', lean * .2, -3 * w, -5 * math.cos(math.tau * p)); rot('neck', -lean * .4, -2 * w, 2 * math.cos(math.tau * p)); rot('head', -lean * .5 + 2 * c2, -3 * w, 2 * math.cos(math.tau * p)); rot('tail', -10 - 8 * c2, 0, -10 * w)
    for s, x in (('.L', 1), ('.R', -1)): a = math.cos(math.tau * p) * x; rot('flip' + s, 34 + 16 * a, -(30 + 7 * c2) * x, 10 * x); rot('flip2' + s, 8 + 5 * a, -(10 - 8 * c2) * x); rot('flip3' + s, 6, -(8 - 12 * c2) * x)
    mv(0, 0, 0); fl = p * 2 % 1; hop = .045 * math.sin(math.pi * (fl - .70) / .30) if fl > .70 else 0; mv(.016 * w, 0, hop - low())
T0 = dict(hips=(20,), spine=(12,), chest=(6,), neck=(-14,), head=(-10,), thigh=(-62,), shin=(88,), foot=(-22,), flip=(18, 52, 6), tail=(-18,), move=(0, .02, -.055))
T1 = dict(hips=(6,), spine=(-4,), chest=(-4,), neck=(-4,), head=(-6,), thigh=(26,), shin=(18,), foot=(44,), flip=(98, -8, 14), tail=(14,), move=(0, 0, .03), jaw=(12,))
T2 = {**dict(hips=(12,), spine=(4,), neck=(-8,), head=(-8,), flip=(76, 14, 22), tail=(-14,), move=(0, 0, .03)), 'thigh.L': (-48, 0, 4), 'thigh.R': (-22, 0, -4), 'shin': (52,), 'foot': (-6,)}
S0 = dict(hips=(40,), spine=(6,), chest=(4,), neck=(-20,), head=(-20,), thigh=(20,), shin=(30,), foot=(30,), flip=(60, 20, 10), move=(0, .10, .02), jaw=(8,))
S1 = dict(hips=(80,), spine=(-2,), chest=(-5,), neck=(-28,), head=(-34,), thigh=(16,), shin=(10,), foot=(62,), toe=(10,), flip=(40, 34, 12), tail=(-12,), move=(0, .30, .088))
def slide(p, f): k = math.sin(math.tau * p); pose({**S1, 'hips': (80 + 1.2 * k, 2.5 * k), 'flip': (42 + 7 * k, 34, 12 + 6 * k), 'thigh.L': (16 + 7 * k,), 'thigh.R': (16 - 7 * k,)})
def idle(p, f):
    b = math.sin(math.tau * p * 2); look = curve([(0, 0), (.12, 0), (.22, 28), (.40, 30), (.50, -4), (.62, -26), (.78, -24), (.90, 0), (1, 0)], p); tilt = curve([(0, 0), (.25, 9), (.42, 8), (.65, -10), (.8, -8), (1, 0)], p); sh = curve([(0, 0), (.84, 0), (.88, 1), (.92, 0), (.96, 1), (1, 0)], p)
    pose({'hips': (0, 1.6 * math.sin(math.tau * p), 0), 'spine': (-1.5 + .8 * b,), 'chest': (-1.5 + 1.1 * b,), 'neck': (1, 0, look * .35), 'head': (2 - .8 * b, tilt, look * .65), 'flip': (4 + 1.6 * b + 26 * sh, 6 - 6 * sh, 2 + 8 * sh), 'tail': (0, 0, 9 * math.sin(math.tau * p * 3)), 'move': (.010 * math.sin(math.tau * p), 0, 0)}); bl = max(0, 1 - abs(p - .20) / .025) + max(0, 1 - abs(p - .56) / .025) + max(0, 1 - abs(p - .86) / .025)
    for s in ('.L', '.R'): rot('lid' + s, 62 * min(1, bl))
def cheer(p, f): k = abs(math.sin(math.pi * p * 2)); a = math.sin(math.tau * p * 2); pose({'hips': (-4, 7 * a), 'chest': (-7,), 'neck': (-6,), 'head': (-12, -8 * a), 'jaw': (22 * k,), 'flip': (112 + 22 * a, -6, 12), 'thigh': (-16 * (1 - k),), 'shin': (30 * (1 - k),), 'foot': (-14 * (1 - k) + 24 * k,), 'move': (0, 0, .085 * k - .008 * (1 - k))})
def hang(p, f): k = math.sin(math.tau * p); c = math.cos(math.tau * p); pose({'hips': (-12 + 12 * k, 3 * c), 'spine': (-4 + 3 * k,), 'neck': (-4,), 'head': (-8,), 'flip': (126, -30, 14), 'thigh.L': (-34 + 16 * k,), 'thigh.R': (-10 - 14 * k,), 'shin': (34 - 10 * c,), 'foot': (22,), 'tail': (-16 * k,)})
def swim(p, f): k = math.sin(math.tau * p); c = math.cos(math.tau * p); pose({'hips': (74 + 4 * c, 0), 'spine': (-4 * c,), 'chest': (-6 - 4 * c,), 'neck': (-26,), 'head': (-36,), 'flip': (62 + 34 * k, 12 + 16 * c, 6 - 26 * c, 10 * c), 'thigh.L': (18 + 16 * math.sin(math.tau * p * 2),), 'thigh.R': (18 - 16 * math.sin(math.tau * p * 2),), 'shin': (14,), 'foot': (56,), 'tail': (-8 * c,), 'move': (0, .28, -.05 + .02 * c)})
def stumble(p, f):
    run(p); k = math.sin(math.pi * p); rot('spine', 16 * k); rot('chest', 12 * k, 8 * math.sin(math.tau * p * 2) * k); flip(34 + 74 * k, 30 - 40 * k, 10 + 14 * math.sin(math.tau * p * 3)); rot('jaw', 20 * k); rot('head', -16 * k)
def dash(p, f): run(p, 0, 34); flip(20 + 4 * math.sin(math.tau * 2 * p), 58, 4)
X0 = dict(hips=(14,), neck=(-10,), flip=(30, 34, 8), move=(0, 0, 0)); X1 = {**dict(hips=(-34, 6), spine=(-10,), chest=(-8,), neck=(-20,), head=(-16,), jaw=(26,), thigh=(-52,), shin=(36,), foot=(-12,), flip=(116, -20, 26), move=(0, .16, .12))}
X2 = {**dict(hips=(-86, 4), spine=(2,), neck=(18,), head=(10,), jaw=(16,), thigh=(-46,), shin=(32,), foot=(6,), flip=(84, 0, -8), move=(0, .36, .055))}; X3 = {**X2, 'hips': (-90, 0), 'neck': (24,), 'jaw': (4,), 'thigh.L': (-20,), 'thigh.R': (-34,), 'flip': (72, 0, -10), 'move': (0, .40, .035)}
CL = {'Run': (14, run), 'Idle': (150, idle), 'Jump': (11, lambda p, f: blend([(0, T0), (.45, T1), (1, T2)], p)), 'Fall': (14, lambda p, f: blend([(0, T2), (.5, {**T2, 'flip': (58, 20, 34)}), (1, T2)], p)), 'SlideIn': (8, lambda p, f: blend([(0, {**X0}), (.4, S0), (1, S1)], p)), 'Slide': (16, slide), 'Hang': (40, hang), 'Swim': (22, swim), 'Stumble': (14, stumble), 'Dash': (10, dash), 'Cheer': (30, cheer), 'Death': (24, lambda p, f: blend([(0, X0), (.35, X1), (.72, X2), (1, X3)], p))}
R.animation_data_create()
for name, (n, fn) in CL.items():
    a = bpy.data.actions.new(name); a.use_fake_user = True; R.animation_data.action = a
    for f in range(n + 1):
        for b in PB: b.rotation_quaternion = (1, 0, 0, 0); b.location = (0, 0, 0)
        fn(f / n, f)
        for k in KEY: PB[k].keyframe_insert('rotation_quaternion', frame=f)
        PB['hips'].keyframe_insert('location', frame=f)
sc.frame_set(0); act(R, *OUT)
if not SHEET:
    bpy.ops.wm.save_as_mainfile(filepath=D + '/penguin_rigged.blend')
    bpy.ops.export_scene.fbx(filepath=EX + 'penguin.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, mesh_smooth_type='FACE', use_tspace=True, path_mode='STRIP', colors_type='LINEAR'); print('exported')
else:
    for o in OUT: o.hide_render = o.name not in ('Penguin', 'Scarf')
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .5, .6, 1); l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = 4; l.rotation_euler = (.85, 0, 1.1); sc.collection.objects.link(l); bpy.ops.mesh.primitive_plane_add(size=30); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 1.75
    sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 6; sc.render.resolution_x = sc.render.resolution_y = 300; k = 0
    for name, fr, az in [('Run', 0, 0), ('Run', 2, 0), ('Run', 4, 0), ('Run', 6, 0), ('Run', 2, 75), ('Run', 9, 75), ('Run', 4, -60), ('Idle', 45, -70), ('Dash', 3, 0), ('Jump', 0, 0), ('Jump', 5, 30), ('Jump', 11, 30), ('Slide', 4, 0), ('Slide', 4, 60), ('Hang', 10, 40), ('Swim', 6, 30), ('Stumble', 7, 30), ('Death', 24, 0)]:
        A = bpy.data.actions[name]; R.animation_data.action = A
        if A.slots: R.animation_data.action_slot = A.slots[0]
        sc.frame_set(fr); a = math.radians(az); cam.location = (math.cos(a) * 6, math.sin(a) * 6, 1.4); cam.rotation_euler = (Vector((0, 0, .60)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = f'C:/tmp/ph/a{k:02}.png'; bpy.ops.render.render(write_still=True); k += 1

"""Clean far copies (_LOD1). The automatic triangle remover tears models that are made of small boxes and logs, so those get a far copy by hand here.
Run after kit.py / kit2.py:  blender -b --factory-startup -P far.py -- kit      (or kit2). It opens <kit>.blend, swaps only the far copies, writes the fbx again."""
import os, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kit.py'), encoding='utf-8').read(); exec(compile(src[:src.index('# ------------------------------------------------------------------ trees')], 'kit_helpers', 'exec'))
K = sys.argv[-1]; bpy.ops.wm.open_mainfile(filepath=D + f'/{K}.blend'); sc = bpy.context.scene; ob = bpy.data.objects; before = {o.name for o in ob if o.type == 'MESH'}
def M(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def drop(n): o = ob[n + '_LOD1']; me = o.data; ob.remove(o); bpy.data.meshes.remove(me)
def keep(n): drop(n); o = ob[n + '_LOD0']; l = o.copy(); l.data = o.data.copy(); l.name = n + '_LOD1'; sc.collection.objects.link(l)
def less(n, r): keep(n); o = ob[n + '_LOD1']; act(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = r; bpy.ops.object.modifier_apply(modifier='d')
def skin(b, a, c, z0, z1, mat, out=.10, t=1.1):
    """One log of a wall from a to c (left to right seen from outside): two faces that meet in an edge, no gaps to the next log."""
    a, c = V3(a), V3(c); n = (c - a).cross(V3((0, 0, 1))).normalized() * out; m = V3((0, 0, (z0 + z1) / 2)); L = (c - a).length / t; lo, hi = V3((0, 0, z0)), V3((0, 0, z1))
    b.face([a + lo, c + lo, c + n + m, a + n + m], [(0, 0), (0, L), (.3, L), (.3, 0)], mat); b.face([a + n + m, c + n + m, c + hi, a + hi], [(.3, 0), (.3, L), (.6, L), (.6, 0)], mat)
def chalet():
    b = B(); w, d, h = 6.4, 5.4, 2.9; top = h + .60; rise = 2.1; ov = .95; ang = math.atan2(rise, w / 2); b.box((0, 0, .1), (w + .5, d + .5, 1.0), 'Stone', 2.2); X, Y = w / 2 + .03, d / 2 + .03
    for i in range(12): z = .60 + i * .235; [skin(b, p, q, z, z + .235, 'WoodDark') for p, q in (((-X, -Y, 0), (X, -Y, 0)), ((X, -Y, 0), (X, Y, 0)), ((X, Y, 0), (-X, Y, 0)), ((-X, Y, 0), (-X, -Y, 0)))]
    for x in (-X - .03, X + .03):
        for y in (-Y - .03, Y + .03): b.box((x, y, 2.0), (.30, .30, 2.85), 'WoodDark', 1.1)
    for y in (-Y, Y): s = 1 if y < 0 else -1; b.face([V3((-s * w / 2, y, top - .16)), V3((s * w / 2, y, top - .16)), V3((0, y, top + rise - .1))], [(0, 0), (3, 0), (1.5, 1.2)], 'Planks')
    for s in (1, -1):
        L = math.hypot(w / 2, rise) + ov; R = Matrix.Rotation(s * ang, 3, 'Y'); c = V3((s * (w / 4 + ov * .30), 0, top + rise / 2 - ov * .30)); b.box(c + R @ V3((0, 0, .06)), (L, d + 1.9, .12), 'Planks', 1.6, R)
        I, J = (0, 1.2, 5, 8.8, 10), (0, .8, 3.5, 6.2, 7); G = [[c + R @ V3((-L / 2 + L * i / 10, -(d + 2) / 2 + (d + 2) * j / 7, .13 + .40 * (min(1, min(10 - i if s > 0 else i, 9) / 1.2 + .25) * min(1, min(j, 7 - j) / .8 + .30)) ** .5)) for j in J] for i in I]; uv = lambda q: (q.x / 2.5, q.y / 2.5)
        for i in range(4):
            for j in range(4): q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]; b.face(q, [uv(p) for p in q], 'SnowProp')
        dn = R @ V3((0, 0, -.26)); rim = [G[i][0] for i in range(4)] + [G[4][j] for j in range(4)] + [G[i][4] for i in range(4, 0, -1)] + [G[0][j] for j in range(4, 0, -1)]
        for p, q in zip(rim, rim[1:] + rim[:1]): b.face([p + dn, q + dn, q, p], [(0, 0), (.2, 0), (.2, .2), (0, .2)], 'SnowProp')
    f = -d / 2
    for x in (-1.75, 1.75): b.box((x, f - .15, 1.95), (1.15, .10, 1.05), 'WindowGlow', 1.15); [b.box((x + a, f - .19, 1.95), (.09, .10, 1.2), 'Planks', 1) for a in (-.6, 0, .6)]; [b.box((x, f - .20, 1.95 + a), (1.35, .11, .09), 'Planks', 1) for a in (-.56, 0, .56)]; [b.box((x + a, f - .20, 1.95), (.42, .06, 1.15), 'OldPlanks', .9) for a in (-.88, .88)]
    b.box((0, f - .14, 1.62), (1.05, .12, 2.0), 'OldPlanks', 1.0); b.box((0, f - .55, .40), (2.2, .8, .35), 'Stone', 1.5); b.box((1.7, .9, top + 1.7), (.75, .75, 2.2), 'Stone', 1.4); b.box((1.7, .9, top + 2.85), (.92, .92, .16), 'SnowProp', 1)
    drop('Chalet'); b.make('Chalet_LOD1', 25)
def gate(nm, cloth, snow):
    b = B(); [b.tube([(x, 0, -.3), (x * 1.01, .02, 2.25)], [.085, .07], 5, 'WoodDark', .8) for x in (-.72, .72)]; b.tube([(-.92, 0, 1.98), (.92, .02, 2.02)], .085, 5, 'WoodDark', .8); b.tube([(-.80, -.04, 1.02), (.80, -.03, .99)], .075, 5, 'WoodDark', .8); [b.box((0, -.10, 1.18 + i * .20), (1.42, .05, .18), 'OldPlanks', 1.1) for i in range(4)]; b.box((0, -.145, 1.48), (.95, .02, .55), cloth, 1.0)
    if snow:
        b.box((0, 0, 2.11), (1.75, .24, .10), 'SnowProp')
        for i in range(9): x = -.62 + i * .155; L = .12 + .13 * (i * 5 % 9) / 9; T, r = V3((x, -.04, .95 - L)), [V3((x + math.cos(a) * .03, -.04 + math.sin(a) * .03, .95)) for a in (0, 2.09, 4.19)]; [b.face([T, r[(k + 1) % 3], r[k]][::-1], [(0, 0), (.1, .1), (0, .1)], 'Ice') for k in range(3)]
    drop(nm); b.make(nm + '_LOD1')
def post():
    b = B(); b.tube([(0, 0, -.4), (.03, 0, 1.5), (0, 0, 2.7)], [.085, .07, .06], 5, 'WoodDark', .8); b.tube([(0, 0, 2.5), (.35, 0, 2.62), (.62, 0, 2.55)], .035, 4, 'WoodDark'); b.box((0, 0, 2.72), (.2, .2, .07), 'SnowProp'); ln = ob['LanternBody_LOD0']; P = [v.co for v in ln.data.vertices]; hi = max(p.z for p in P); lo = min(p.z for p in P); wx = max(p.x for p in P if p.z < hi * .5); wy = max(p.y for p in P if p.z < hi * .5); ul = ln.data.uv_layers['UV'].data; at = V3((.60, 0, 1.98))
    def pix(o, d):                                      # the colour of the real lantern at the point this side looks at
        hit, p, n, i = ln.ray_cast(o, d); q = ln.data.polygons[i] if hit else ln.data.polygons[0]; return tuple(sum((V3((*ul[k].uv, 0)) for k in q.loop_indices), V3()) / q.loop_total)[:2]
    def part(c, s):
        n0 = len(b.f); b.box(at + V3(c), s, 'LanternM')
        for k in range(n0, len(b.f)): f = b.f[k]; m = sum((V3(b.v[i]) for i in f), V3()) / 4 - at - V3(c); m = m.normalized(); u = pix(V3(c) + m * 1.0, -m); [b.uv.__setitem__(i, u) for i in f]
    H = hi * .62; part((0, 0, H * .5), (wx * 1.55, wy * 1.55, H * .8)); part((0, 0, H * .06), (wx * 2, wy * 2, H * .12)); part((0, 0, H * .94), (wx * 2, wy * 2, H * .10)); part((0, 0, H * 1.08), (wx * 1.1, wy * 1.1, H * .22)); part((0, 0, hi * .88), (.012, .012, hi * .34)); drop('LanternPost'); b.make('LanternPost_LOD1')
if K == 'kit': chalet(); gate('Ob_GateSnow', 'ClothRed', True); gate('Ob_GateJungle', 'ClothGreen', False); post(); [keep(n) for n in ('RuinWall', 'Sign', 'Chair', 'P_Dash', 'P_Shield')]; less('Roots', .5); less('RockB', .32); less('Chest', .55); less('LanternBody', .55)
else: [keep(n) for n in ('Ramp', 'P_Double', 'Boat')]; less('Ob_Snowman', .5)
assert before == {o.name for o in ob if o.type == 'MESH'}, 'the list of models changed'
for o in ob:
    if o.type == 'MESH' and 'Col' not in o.data.color_attributes: a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([0, 1, .5, 1], np.float32), len(a.data)))
EX = [o for o in ob if o.type == 'MESH' and o.name.endswith(('_LOD0', '_LOD1'))]; act(EX[0], *EX[1:]); print('MATS', sorted({m.name for o in EX for m in o.data.materials})); print('FAR', {o.name[:-5]: (tr(ob[o.name[:-1] + '0']), tr(o)) for o in EX if o.name.endswith('1')})
bpy.ops.export_scene.fbx(filepath=OUT + K + '.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, bake_anim=False, mesh_smooth_type='OFF', use_tspace=False, path_mode='STRIP', colors_type='LINEAR'); bpy.ops.wm.save_as_mainfile(filepath=D + f'/{K}.blend'); print('exported', K)

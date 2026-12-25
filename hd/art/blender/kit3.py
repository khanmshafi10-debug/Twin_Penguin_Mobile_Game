"""Third world kit for Penguin Island: bridge, lighthouse, temple with a sliding door, fire bowl, lookout, parasol, shell.
Uses the helpers of kit.py and kit2.py. 1 unit = 1 m, Z up, front = -Y (Unity +Z). Run: blender -b -P kit3.py"""
import os
D0 = os.path.dirname(os.path.abspath(__file__)); src2 = open(os.path.join(D0, 'kit2.py'), encoding='utf-8').read()
__file__ = os.path.join(D0, 'kit2.py'); exec(compile(src2[:src2.index('# ------------------------------------------------------------------ launch ramp')], 'kit2_helpers', 'exec')); random.seed(41)

b = B()                                                 # bridge: 4 m long along Y, the deck is at z = 0
for i in range(10): y = -1.8 + i * .4; b.box((random.uniform(-.03, .03), y, -.05 + random.uniform(-.006, .006)), (3.04, .37, .09), 'Planks', 1.1, rot(random.uniform(-.012, .012), 'Z'))
for x in (-1.2, 0, 1.2): b.box((x, 0, -.20), (.20, 4.0, .22), 'WoodDark', 1)
for s in (1, -1):
    for y in (-1.9, .1): b.tube([(s * 1.47, y, -4.6), (s * 1.47, y, 1.05)], [.13, .09], 7, 'WoodDark', .8); b.tube([(s * 1.47, y, .90), (s * 1.47, y, .98)], .115, 6, 'RopeM', .3)
    for z, g in ((.92, .16), (.50, .10)): [b.tube([(s * 1.47, y0 + 2 * t, z - g * 4 * t * (1 - t)) for t in np.linspace(0, 1, 6)], .028, 4, 'RopeM', .3) for y0 in (-1.9, .1)]
b.tube([(-1.47, -1.9, -.45), (1.47, -1.9, -2.6)], .06, 5, 'WoodDark'); b.tube([(1.47, .1, -.45), (-1.47, .1, -2.6)], .06, 5, 'WoodDark'); lod1(b.make('Bridge_LOD0', 30), .5)

b = B()                                                 # lighthouse
lathe(b, [(3.5, -1.5), (3.4, .5), (3.0, .9), (3.0, 1.1), (2.7, 1.1)], 18, 'Stone', 2)
R = lambda z: 2.6 - 1.05 * ((z - 1.0) / 13.0) ** .9
for i in range(6): z0, z1 = 1.0 + i * 13 / 6, 1.0 + (i + 1) * 13 / 6; lathe(b, [(R(z0), z0), (R((z0 + z1) / 2), (z0 + z1) / 2), (R(z1), z1)], 18, 'RedPaint' if i % 2 == 0 else 'WhitePaint', 2)
lathe(b, [(1.55, 13.9), (2.35, 14.25), (2.35, 14.45), (1.2, 14.45)], 18, 'WoodDark', 1); lathe(b, [(1.15, 14.45), (1.15, 16.2)], 12, 'WindowGlow', 1); lathe(b, [(1.62, 16.15), (1.55, 16.35), (.85, 17.25), (.16, 17.7), (.12, 18.3), (.02, 18.35)], 14, 'RedPaint', 1)
for i in range(12): a = i / 12 * math.tau; b.tube([(math.cos(a) * 2.25, math.sin(a) * 2.25, 14.4), (math.cos(a) * 2.25, math.sin(a) * 2.25, 15.35)], .035, 4, 'Metal'); b.tube([(math.cos(a) * 1.17, math.sin(a) * 1.17, 14.45), (math.cos(a) * 1.17, math.sin(a) * 1.17, 16.2)], .05, 4, 'WoodDark')
b.tube([(math.cos(a) * 2.25, math.sin(a) * 2.25, 15.35) for a in np.linspace(0, math.tau, 25)], .045, 5, 'Metal'); b.box((0, -2.58, 1.95), (1.25, .28, 2.0), 'OldPlanks', 1); b.box((0, -2.62, 3.02), (1.55, .34, .18), 'Stone', 1); [b.box((0, -R(z) + .02, z), (.62, .20, .95), 'WindowGlow') for z in (6.2, 10.4)]; [b.box((0, -R(z) - .02, z - .56), (.86, .30, .13), 'Stone', 1) for z in (6.2, 10.4)]
lod1(b.make('Lighthouse_LOD0', 45), .42)

IN = (0, .42, .5)                                       # temple: 12 x 10 m, a dark treasure room, the doorway is 3 m wide in the middle of the front
b = B()
def wall(c, d, m='MossStone', t=2.0, col=(0, 1, .5)): b.box(c, d, m, t, None, col)
b.box((0, 0, -.55), (13.6, 11.6, 1.1), 'Stone', 2); b.box((0, -5.95, -.62), (5.4, 1.5, .9), 'Stone', 2)
for s in (1, -1):
    wall((s * 3.75, -4.4, 2.6), (4.5, 1.2, 5.2)); wall((s * 5.4, .6, 2.6), (1.2, 8.8, 5.2)); b.face([V3((s * 4.79, y, z)) for y, z in ((-3.79, .01), (3.79, .01), (3.79, 5.1), (-3.79, 5.1))][::-1 if s < 0 else 1], [(0, 0), (4, 0), (4, 2.5), (0, 2.5)], 'MossStone', IN)
wall((0, 4.4, 2.6), (12, 1.2, 5.2)); wall((0, -4.4, 4.5), (3.02, 1.2, 1.4)); b.face([V3((x, 3.79, z)) for x, z in ((4.79, .01), (-4.79, .01), (-4.79, 5.1), (4.79, 5.1))][::-1], [(0, 0), (5, 0), (5, 2.5), (0, 2.5)], 'MossStone', IN); b.face([V3((x, y, 5.1)) for x, y in ((-4.8, -3.8), (-4.8, 3.8), (4.8, 3.8), (4.8, -3.8))], [(0, 0), (4, 0), (4, 5), (0, 5)], 'MossStone', IN)
z = 5.2
for w, d, h, m in ((13.2, 11.2, .7, 'Stone'), (11.2, 9.2, 1.3, 'MossStone'), (9.6, 7.6, .4, 'Stone'), (7.8, 5.8, 1.2, 'MossStone'), (6.2, 4.3, .4, 'Stone'), (4.2, 2.9, 1.3, 'MossStone')): b.box((0, 0, z + h / 2), (w, d, h), m, 2.0); z += h
crystal(b, (0, 0, z - .1), 1.7, .42, (0, 0), 'GemM')
for x in (-2.05, 2.05, -5.55, 5.55): lathe(b, [(.62, -.1), (.62, .28), (.44, .40), (.40, 4.55), (.52, 4.75), (.66, 4.85), (.66, 5.2)], 10, 'Stone', 1.4, (x, -5.45, 0))
b.box((0, -5.45, 5.5), (13.0, 1.3, .62), 'Stone', 2)
def glyph(x, z, mat):
    for i in range(20): a0, a1 = i / 20 * math.tau, (i + 1) / 20 * math.tau; o = lambda q, r: V3((x + math.cos(q) * r, -5.06, z + math.sin(q) * r)); b.face([o(a0, .36), o(a1, .36), o(a1, .52), o(a0, .52)][::-1], [(0, 0)] * 4, mat)
b.box((0, -4.98, 4.42), (2.9, .12, 1.25), 'Stone', 2); glyph(-.66, 4.42, 'BlueGlow'); glyph(.66, 4.42, 'Flame'); [ball(b, (s * 4.2, 3.2, 1.3), .30, 'WindowGlow', 8, 5) for s in (1, -1)]; [lathe(b, [(.42, 0), (.24, .2), (.20, .9), (.40, 1.12)], 9, 'Stone', 1, (s * 4.2, 3.2, 0)) for s in (1, -1)]
lod1(b.make('Temple_LOD0', 30), .6)
b = B(); b.box((0, 0, 1.9), (3.04, .55, 3.8), 'Stone', 1.6)
for s in (-1, 1): y = s * .29; [b.box((x, y, z), (w, .08, h), 'MossStone', 1.4) for x, z, w, h in ((0, 3.5, 2.7, .28), (0, .35, 2.7, .28), (-1.22, 1.9, .26, 2.9), (1.22, 1.9, .26, 2.9))]; ball(b, (-.52, y, 1.95), .34, 'BlueGlow', 10, 6, (1, .25, 1)); ball(b, (.52, y, 1.95), .34, 'Flame', 10, 6, (1, .25, 1))
lod1(b.make('TempleDoor_LOD0', 40), .6)

b = B(); lathe(b, [(.62, -.3), (.62, .16), (.34, .26), (.27, .80), (.36, .92), (.74, 1.10), (.80, 1.30), (.68, 1.30), (.45, 1.14), (.01, 1.12)], 12, 'Stone', 1.2); lod1(b.make('Bowl_LOD0', 50), .55)
b = B(); [crystal(b, (x, y, 1.12), h, r, tl, 'Flame') for x, y, h, r, tl in ((0, 0, 1.15, .24, (0, .06)), (.22, .08, .78, .17, (0, .22)), (-.20, -.02, .86, .18, (.1, -.2)), (.02, -.22, .66, .15, (.24, 0)), (.05, .24, .6, .14, (-.24, 0)))]; lod1(b.make('BowlFire_LOD0', 5), .9)

b = B(); H = 2.4                                        # lookout on the hilltop: deck 5 x 5 m, stairs at the back (+Y), open at the front for the leap
for i in range(12): b.box((0, -2.3 + i * .418, H - .05), (5.0, .39, .10), 'Planks', 1.1, rot(random.uniform(-.006, .006), 'Z'))
for x in (-2.3, 2.3):
    for y in (-2.2, 2.2): b.tube([(x, y, -1.4), (x, y, H + 1.0)], [.15, .10], 7, 'WoodDark', .8)
    b.box((x, 0, H - .22), (.18, 5.0, .22), 'WoodDark', 1); b.tube([(x, -2.2, H + .92), (x, 2.2, H + .92)], .055, 5, 'WoodDark'); b.tube([(x, -2.2, H + .48), (x, 2.2, H + .48)], .04, 5, 'WoodDark'); b.tube([(x, -2.2, .1), (x, 2.2, H - .3)], .06, 5, 'WoodDark')
L = 4.6
for i in range(11): t = (i + .5) / 11; b.box((0, 2.5 + L * t, H * (1 - t) - .02), (1.9, L / 11 * 1.04, .09), 'Planks', 1.1, rot(math.atan2(-H, L), 'X'))
for x in (-1.0, 1.0): b.tube([(x, 2.45, H - .06), (x, 2.5 + L, -.1)], .09, 5, 'WoodDark'); b.tube([(x, 2.45, H + .85), (x, 2.5 + L, .8)], .04, 5, 'RopeM', .3); b.tube([(x, 2.5 + L, -.5), (x, 2.5 + L, .85)], .07, 6, 'WoodDark')
b.tube([(2.3, 2.2, H + .9), (2.3, 2.2, H + 4.4)], [.07, .045], 6, 'WoodDark'); both(b, [V3((2.3, 2.2, H + 4.3)), V3((2.3, 2.2, H + 3.1)), V3((.7, 2.35, H + 3.7))], [(0, 1), (0, 0), (1.6, .5)], 'ClothRed')
b.tube([(-1.5, -1.9, H), (-1.5, -1.9, H + 1.15)], .05, 6, 'Metal'); b.tube([(-1.5, -1.45, H + 1.12), (-1.5, -2.35, H + 1.38)], [.075, .13], 8, 'Gold'); lod1(b.make('Lookout_LOD0', 30), .5)

b = B(); n = 12                                         # beach parasol with a towel
b.tube([(0, 0, -.4), (.12, 0, 2.35)], .045, 6, 'WhitePaint')
for i in range(n): a0, a1 = i / n * math.tau, (i + 1) / n * math.tau; t = V3((.14, 0, 2.62)); p = [V3((.14 + math.cos(a) * r, math.sin(a) * r, h)) for a, r, h in ((a0, 1.0, 2.38), (a1, 1.0, 2.38), (a1, 1.75, 1.92), (a0, 1.75, 1.92))]; m = 'ClothSun' if i // 2 % 2 else 'ClothRed'; both(b, [p[0], p[1], t], [(0, .6), (.4, .6), (.2, 1)], m); both(b, [p[3], p[2], p[1], p[0]], [(0, 0), (.7, 0), (.6, .6), (.1, .6)], m)
for i in range(5): b.box((-1.9 + .0, -.8 + i * .4, .05), (1.1, .4, .05), 'ClothSail' if i % 2 else 'ClothGreen', 1)
lod1(b.make('Parasol_LOD0', 30), .6)

b = B(); k = 9                                          # shell: a fan of ribs
for i in range(k):
    a0, a1 = -1.15 + 2.3 * i / k, -1.15 + 2.3 * (i + 1) / k; am = (a0 + a1) / 2; o = lambda a, r, h: V3((math.sin(a) * r, h, math.cos(a) * r - .12)); r1 = .40 * (1 - .10 * abs(am) ** 2)
    for s in (1, -1): hi = lambda t, e: s * (.02 + .12 * math.sin(math.pi * min(1, t * .85)) + e); P = [[o(a0, r1 * t + .03, hi(t, 0)), o(am, r1 * t * 1.04 + .03, hi(t, .028 * t)), o(a1, r1 * t + .03, hi(t, 0))] for t in (0, .35, .7, 1)]; [b.face(q if s > 0 else q[::-1], [(0, 0)] * 4, 'ShellM' if i % 2 else 'ShellP') for u, v in zip(P, P[1:]) for q in ([u[0], v[0], v[1], u[1]], [u[1], v[1], v[2], u[2]])]
ball(b, (0, 0, -.10), .10, 'ShellP', 7, 5, (1.3, .8, .7)); lod1(b.make('Shell_LOD0', 60), .5)

for o in DONE:
    if o.name in bpy.data.objects and 'Col' not in o.data.color_attributes: a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([0, 1, .5, 1], np.float32), len(a.data)))
EX = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith(('_LOD0', '_LOD1'))]; act(EX[0], *EX[1:]); print('KIT3', len(EX), {o.name[:-5]: (tr(o), tr(bpy.data.objects[o.name[:-1] + '1'])) for o in EX if o.name.endswith('0')}); print('MATS3', sorted({m.name for o in EX for m in o.data.materials}))
bpy.ops.export_scene.fbx(filepath=OUT + 'kit3.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, bake_anim=False, mesh_smooth_type='OFF', use_tspace=False, path_mode='STRIP', colors_type='LINEAR'); bpy.ops.wm.save_as_mainfile(filepath=D + '/kit3.blend'); print('exported kit3')

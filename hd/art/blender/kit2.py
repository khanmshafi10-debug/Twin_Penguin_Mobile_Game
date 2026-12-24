"""Second world kit for the 3 km course: ramp, glider, balloon, rings, golden fish, cave crystals, checkpoint arch and more.
Uses the helpers of kit.py. 1 unit = 1 m, Z up, front = -Y (the running direction is -Y too). Run: blender -b -P kit2.py"""
import os
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kit.py'), encoding='utf-8').read()
exec(compile(src[:src.index('# ------------------------------------------------------------------ trees')], 'kit_helpers', 'exec'))
def cut(a, b): i = src.index(a); return src[i:src.index(b, i)]
exec(compile(cut('def lathe(', 'b = B()'), 'lathe', 'exec')); exec(compile(cut('def crystal(', 'b = B()'), 'crystal', 'exec')); exec(compile(cut('def extr(', 'def coin('), 'extr', 'exec'))
random.seed(29); rot = lambda a, ax: Matrix.Rotation(a, 3, ax)
def ball(b, c, r, mat, n=12, m=8, sq=(1, 1, 1), t=1.2):
    c = V3(c); S = lambda i, j: c + V3((math.sin(math.pi * i / m) * math.cos(j / n * math.tau) * r * sq[0], math.sin(math.pi * i / m) * math.sin(j / n * math.tau) * r * sq[1], math.cos(math.pi * i / m) * r * sq[2]))
    for i in range(m):
        for j in range(n):
            q = [S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1)]; u = [(j / n * 2 * t, i / m * t), (j / n * 2 * t, (i + 1) / m * t), ((j + 1) / n * 2 * t, (i + 1) / m * t), ((j + 1) / n * 2 * t, i / m * t)]
            if i == 0: q, u = [q[0], q[1], q[2]], [u[0], u[1], u[2]]
            elif i == m - 1: q, u = [q[0], q[1], q[3]], [u[0], u[1], u[3]]
            b.face(q, u, mat)
def both(b, pts, uvs, mat): b.face(pts, uvs, mat); b.face(pts[::-1], uvs[::-1], mat)

# ------------------------------------------------------------------ launch ramp: low end at +Y, high end at -Y
b = B(); L, H = 2.3, .78; a = math.atan2(H, L); R = rot(a, 'X'); up = lambda y: H * (L / 2 - y) / L
for i in range(8): y = L / 2 - (i + .5) * L / 8; b.box((0, y, up(y) + .03), (1.42, L / 8 * 1.02, .07), 'Planks', 1.1, rot(-a, 'X') if False else rot(math.atan2(-H, L), 'X'))
for x in (-.70, .70): b.face([(x, L / 2, .0), (x, -L / 2, .0), (x, -L / 2, H)][::1 if x > 0 else -1], [(0, 0), (2, 0), (2, .8)][::1 if x > 0 else -1], 'OldPlanks'); b.tube([(x * 1.04, L / 2 + .05, .04), (x * 1.04, -L / 2, H + .06)], .055, 6, 'WoodDark', .8); b.tube([(x * 1.04, -L / 2 + .06, -.2), (x * 1.04, -L / 2 + .06, H + .75)], [.05, .04], 6, 'WoodDark', .8)
b.box((0, -L / 2 + .02, H / 2), (1.40, .05, H), 'OldPlanks', 1.1)
for k in range(3):                                      # glowing arrows that point up the ramp
    y = .62 - k * .60
    for s in (1, -1): p = [(0, y - .26), (s * .46, y + .10), (s * .46, y + .28), (0, y - .08)]; q = [V3((px, py, up(py) + .085)) for px, py in p]; b.face(q if s < 0 else q[::-1], [(0, 0)] * 4, 'BlueGlow')
for x in (-.73, .73): both(b, [V3((x, -L / 2 + .06, H + .72)), V3((x, -L / 2 + .06, H + .40)), V3((x, -L / 2 + .52, H + .58))], [(0, 1), (0, 0), (1, .5)], 'ClothRed')
lod1(b.make('Ramp_LOD0', 25), .55)

# ------------------------------------------------------------------ moving obstacles and new blockers
b = B(); n = 14; prof = [(.40, -.62), (.47, -.40), (.52, -.12), (.52, .12), (.47, .40), (.40, .62)]; ring = lambda r, y: [V3((math.cos(j / n * math.tau) * r, y, math.sin(j / n * math.tau) * r)) for j in range(n)]
for (r0, y0), (r1, y1) in zip(prof, prof[1:]):
    p, q = ring(r0, y0), ring(r1, y1)
    for j in range(n): j2 = (j + 1) % n; b.face([p[j], q[j], q[j2], p[j2]], [(j / n * 3, y0), (j / n * 3, y1), ((j + 1) / n * 3, y1), ((j + 1) / n * 3, y0)], 'Planks')
for y, r in ((-.46, .475), (-.16, .535), (.16, .535), (.46, .475)):
    p, q = ring(r, y - .045), ring(r, y + .045)
    for j in range(n): j2 = (j + 1) % n; b.face([p[j], q[j], q[j2], p[j2]], [(j / n, 0), (j / n, .1), ((j + 1) / n, .1), ((j + 1) / n, 0)], 'Metal')
for y, s in ((-.60, 1), (.60, -1)): p = ring(.40, y); b.face(p if s > 0 else p[::-1], [(v.x, v.z) for v in (p if s > 0 else p[::-1])], 'OldPlanks')
b.box((0, -.63, 0), (.62, .05, .10), 'WoodDark'); b.box((0, .63, 0), (.62, .05, .10), 'WoodDark'); lod1(b.make('Ob_Barrel_LOD0', 50), .5)
b = B()                                                 # supply sled: points along X because it glides across the lanes
for y in (-.34, .34): b.tube([(-.72, y, .07), (.62, y, .05), (.86, y, .16), (.94, y, .36)], .04, 6, 'RedPaint'); [b.box((x, y, .17), (.07, .06, .22), 'WoodDark') for x in (-.5, .1, .5)]
[b.box((0 + i * .0, -.36 + i * .18, .30), (1.35, .15, .05), 'Planks', 1.1) for i in range(5)]
b.box((-.28, .02, .62), (.62, .60, .58), 'CrateM', .62); b.box((.34, -.02, .55), (.50, .56, .44), 'ClothGreen', .8); b.box((-.10, .02, 1.12), (.54, .50, .42), 'ClothRed', .8, rot(.14, 'Z')); b.box((-.10, .02, 1.12), (.56, .10, .435), 'Gold', 1, rot(.14, 'Z')); b.box((-.10, .02, 1.12), (.10, .52, .435), 'Gold', 1, rot(.14, 'Z')); b.box((-.10, .02, 1.37), (.50, .46, .07), 'SnowProp', 1, rot(.14, 'Z')); b.tube([(-.62, .30, .34), (-.2, .36, 1.0), (.62, .30, .36)], .02, 4, 'RopeM', .3); b.tube([(-.62, -.30, .34), (-.2, -.34, 1.0), (.62, -.30, .36)], .02, 4, 'RopeM', .3)
lod1(b.make('Ob_Sled_LOD0', 40), .45)
b = B(); ball(b, (0, 0, .40), .52, 'SnowProp', 14, 9, (1, 1, .88)); ball(b, (0, 0, 1.00), .37, 'SnowProp', 12, 8, (1, 1, .94)); ball(b, (0, 0, 1.46), .26, 'SnowProp', 12, 8); lathe(b, [(.001, 0), (.045, .02), (.001, .34)], 7, 'Carrot', 1)
for i in range(len(b.v) - 1, -1, -1):                   # the nose was made upright: lay it down towards the runner
    if b.v[i][2] < .35 and abs(b.v[i][0]) < .046 and abs(b.v[i][1]) < .046: x, y, z = b.v[i]; b.v[i] = (x, z + .22, 1.47 + y)
[ball(b, (x, .235, 1.545), .032, 'Coal', 6, 4) for x in (-.095, .095)]; [ball(b, (0, y, z), .036, 'Coal', 6, 4) for y, z in ((.35, 1.12), (.37, .98), (.36, .84))]
for s in (1, -1): b.tube([(s * .30, 0, 1.08), (s * .62, .04, 1.30), (s * .84, .02, 1.42)], [.026, .02, .014], 5, 'WoodDark'); b.tube([(s * .66, .04, 1.32), (s * .74, .10, 1.48)], [.014, .008], 4, 'WoodDark')
b.tube([(math.cos(q) * .275, math.sin(q) * .275, 1.24 + .012 * math.sin(q * 3)) for q in np.linspace(0, math.tau, 13)], .060, 6, 'ClothRed', .5); b.box((.17, .28, 1.05), (.13, .05, .36), 'ClothRed', .5, rot(.12, 'Y')); lathe(b, [(.30, 1.66), (.30, 1.70), (.19, 1.70), (.18, 1.98), (.02, 1.99)], 12, 'WoodDark', 1); b.tube([(math.cos(q) * .195, math.sin(q) * .195, 1.735) for q in np.linspace(0, math.tau, 11)], .024, 4, 'ClothRed', .5)
lod1(b.make('Ob_Snowman_LOD0', 55), .32)
b = B(); z = 0                                          # carved totem; face towards the runner is +Y here
for k, (w, h, m) in enumerate(((.98, .62, 'MossStone'), (.82, .70, 'Stone'), (.90, .66, 'MossStone'), (.66, .34, 'Stone'))):
    b.box((0, 0, z + h / 2), (w, w * .86, h * .98), m, 1.5)
    if k < 3:
        y = w * .43; [b.box((x, y + .02, z + h * .62), (w * .20, .07, h * .17), 'ShroomGlow') for x in (-w * .23, w * .23)]; b.box((0, y + .07, z + h * .42), (w * .16, .17, h * .30), m, 1.5); b.box((0, y + .015, z + h * .17), (w * .56, .06, h * .11), 'WoodDark'); [b.box((x, y + .05, z + h * .80), (w * .30, .13, h * .10), m, 1.5, rot(s * .22, 'Y')) for x, s in ((-w * .23, 1), (w * .23, -1))]
        if k == 1: [b.box((s * (w / 2 + .16), 0, z + h * .55), (.36, .16, .30), 'OldPlanks', .8, rot(s * -.35, 'Y')) for s in (1, -1)]
    z += h * .985
crystal(b, (0, 0, z - .05), .34, .12, (0, 0), 'ShroomGlow'); lod1(b.make('Ob_Totem_LOD0', 30), .5)
def balloon():
    b = B(); n = 16; prof = [(.16, 1.02), (.34, 1.22), (.60, 1.56), (.78, 1.98), (.80, 2.36), (.68, 2.72), (.42, 2.98), (.02, 3.08)]; ln = 0; P = [[V3((math.cos(j / n * math.tau) * r, math.sin(j / n * math.tau) * r, z)) for j in range(n)] for r, z in prof]
    for i in range(len(P) - 1):
        for j in range(n): j2 = (j + 1) % n; m = 'ClothRed' if (j // 2) % 2 == 0 else 'ClothSun'; m = 'ClothSun' if i == 3 else m; m = 'ClothRed' if i == 3 and (j // 2) % 2 else m; b.face([P[i][j], P[i][j2], P[i + 1][j2], P[i + 1][j]], [(j / n * 5, i * .5), ((j + 1) / n * 5, i * .5), ((j + 1) / n * 5, i * .5 + .5), (j / n * 5, i * .5 + .5)], m)
    b.box((0, 0, .26), (.56, .56, .44), 'OldPlanks', .8); b.tube([(-.30, -.30, .49), (.30, -.30, .49), (.30, .30, .49), (-.30, .30, .49), (-.30, -.30, .49)], .035, 5, 'WoodDark'); [b.tube([(x * .27, y * .27, .48), (x * .13, y * .13, 1.04)], .012, 3, 'RopeM', .3) for x in (-1, 1) for y in (-1, 1)]; ball(b, (0, 0, .92), .075, 'WindowGlow', 6, 4, (1, 1, 1.6)); lod1(b.make('Balloon_LOD0', 60), .4)
balloon()

# ------------------------------------------------------------------ pickups
def torus(R, r, n, k, name):
    b = B(); G = [[V3((math.cos(i / n * math.tau) * (R + math.cos(j / k * math.tau) * r), math.sin(j / k * math.tau) * r, math.sin(i / n * math.tau) * (R + math.cos(j / k * math.tau) * r))) for j in range(k)] for i in range(n)]
    for i in range(n):
        for j in range(k): i2, j2 = (i + 1) % n, (j + 1) % k; b.face([G[i][j], G[i][j2], G[i2][j2], G[i2][j]], [(0, 0)] * 4, 'Gold')
    return b.make(name, 80)
torus(1.0, .075, 26, 7, 'Ring_LOD0'); torus(1.0, .075, 14, 4, 'Ring_LOD1')
def fish():
    b = B(); n = 12; X = [(-.40, .03, .05), (-.30, .07, .13), (-.12, .13, .23), (.08, .15, .26), (.26, .12, .20), (.38, .07, .12), (.45, .01, .02)]; P = [[V3((x, math.cos(j / n * math.tau) * w, math.sin(j / n * math.tau) * h)) for j in range(n)] for x, w, h in X]
    for i in range(len(P) - 1):
        for j in range(n): j2 = (j + 1) % n; b.face([P[i][j], P[i + 1][j], P[i + 1][j2], P[i][j2]], [(0, 0)] * 4, 'Gold')
    def fin(pts): both(b, [V3((x, 0, z)) for x, z in pts], [(0, 0)] * len(pts), 'Gold')
    fin([(-.38, 0), (-.66, .27), (-.57, 0), (-.66, -.27)]); fin([(-.14, .21), (.02, .42), (.16, .25)]); fin([(-.05, -.22), (.03, -.36), (.14, -.24)])
    for s in (1, -1): ball(b, (.30, s * .092, .055), .036, 'Coal', 6, 4); both(b, [V3((.12, s * .14, -.02)), V3((-.06, s * .27, -.10)), V3((-.02, s * .13, .05))], [(0, 0)] * 3, 'Gold')
    lod1(b.make('GoldFish_LOD0', 50), .5)
fish()
b = B()                                                 # x2
for s in (1, -1):
    f = [V3((math.cos(i / 24 * math.tau) * .34 * k, y * s, .24 + math.sin(i / 24 * math.tau) * .34 * k)) for k, y in ((1, .05),) for i in range(24)]; f = f if s < 0 else f[::-1]; b.face(f, [(0, 0)] * 24, 'BlueGlow')
    X = lambda x, z, w, h, r=0: b.box((x * -s, s * .066, z), (w, .05, h), 'Gold', 1, rot(r, 'Y'))
    X(-.15, .20, .052, .22, .75); X(-.15, .20, .052, .22, -.75); X(.08, .40, .19, .05); X(.155, .335, .05, .13); X(.08, .265, .19, .05); X(.005, .195, .05, .13); X(.08, .125, .19, .05)
for i in range(24): a0, a1 = i / 24 * math.tau, (i + 1) / 24 * math.tau; o = lambda q, r, y: V3((math.cos(q) * r, y, .24 + math.sin(q) * r)); b.face([o(a0, .34, -.05), o(a1, .34, -.05), o(a1, .39, -.05), o(a0, .39, -.05)][::-1], [(0, 0)] * 4, 'Chrome'); b.face([o(a0, .34, .05), o(a1, .34, .05), o(a1, .39, .05), o(a0, .39, .05)], [(0, 0)] * 4, 'Chrome'); b.face([o(a0, .39, -.05), o(a0, .39, .05), o(a1, .39, .05), o(a1, .39, -.05)], [(0, 0)] * 4, 'Chrome')
lod1(b.make('P_Double_LOD0', 30), .8)
b = B()                                                 # glider: the bar the penguin holds is at z = 0
nose, tail, tipL, tipR = V3((0, -.85, .72)), V3((0, .55, .60)), V3((-1.45, .50, .66)), V3((1.45, .50, .66))
for s, tip in ((1, tipR), (-1, tipL)):
    m0, m1 = nose.lerp(tip, .5) + V3((0, 0, .11)), tail.lerp(tip, .5) + V3((0, -.12, .12)); T = [[nose, m0, m1], [nose, m1, tail], [m0, tip, m1]]
    for t in T: t = t if s < 0 else t[::-1]; both(b, t, [(p.x * .8, p.y * .8) for p in t], 'ClothRed')
    b.tube([nose, m0 - V3((0, 0, .02)), tip], [.035, .03, .02], 5, 'WoodDark'); b.tube([V3((0, -.10, .66)), V3((s * .42, -.02, 0))], .02, 4, 'WoodDark'); both(b, [m0 + V3((0, .10, .012)), m0.lerp(tip, .45) + V3((0, .10, .012)), m1.lerp(tip, .45) + V3((0, 0, .012)), m1 + V3((0, 0, .012))], [(0, 0), (.3, 0), (.3, .4), (0, .4)], 'ClothSun')
b.tube([nose + V3((0, -.05, 0)), tail], .032, 5, 'WoodDark'); b.tube([(-.46, -.02, 0), (.46, -.02, 0)], .028, 6, 'WoodDark'); lod1(b.make('Glider_LOD0', 30), .7)

# ------------------------------------------------------------------ cave
b = B(); [crystal(b, (x, y, 0), h, r, tl, 'GemM') for x, y, h, r, tl in ((0, 0, 2.3, .30, (.04, .10)), (.45, .10, 1.55, .22, (-.05, .38)), (-.42, .02, 1.75, .24, (.05, -.30)), (.12, -.40, 1.05, .18, (.45, .10)), (-.30, -.34, .85, .16, (.38, -.25)), (.75, -.05, .75, .14, (.1, .62)))]; lod1(b.make('Crystals_LOD0', 5), .9)
b = B()
for x, y, h, r, ln in ((0, 0, 1.25, .56, .10), (.55, -.22, .78, .36, .22), (-.48, -.18, .92, .40, -.18), (.16, -.55, .46, .24, .12), (-.20, .42, .60, .30, -.1)):
    b.tube([(x, y, -.15), (x + ln * .4, y, h * .5), (x + ln, y, h)], [.10 * r / .5, .07 * r / .5, .06 * r / .5], 7, 'Stem', .6); c = (x + ln, y, h - .05); lathe(b, [(r * .20, .02), (r * .98, -.04), (r, .03), (r * .86, .20 * r / .5), (r * .50, .34 * r / .5), (.01, .40 * r / .5)], 12, 'ShroomGlow', 1, c)
lod1(b.make('Mushroom_LOD0', 50), .42)
b = B(); r = random.Random(5)
for x, y, L, w in ((0, 0, 2.6, .42), (.62, .15, 1.6, .30), (-.55, -.10, 1.9, .32), (.15, -.55, 1.1, .24), (-.25, .52, 1.3, .26)):
    k = 7; P = [[V3((x + math.cos(j / k * math.tau) * w * f * r.uniform(.85, 1.15), y + math.sin(j / k * math.tau) * w * f * r.uniform(.85, 1.15), .35 - (L + .35) * t)) for j in range(k)] for t, f in ((0, 1.5), (.25, .85), (.55, .50), (.82, .22), (1, .02))]
    for p, q in zip(P, P[1:]):
        for j in range(k): j2 = (j + 1) % k; b.face([p[j2], p[j], q[j], q[j2]], [((v.x + v.y) * .5, v.z * .4) for v in (p[j2], p[j], q[j], q[j2])], 'StalM')
lod1(b.make('Stalac_LOD0', 50), .5)

# ------------------------------------------------------------------ course dressing
b = B()                                                 # checkpoint arch over the whole track
for s in (1, -1):
    [b.tube([(s * 6.3 + dx, dy, -.5), (s * 6.3 + dx * .7, dy * .7, 5.5)], .085, 6, 'WoodDark', 1) for dx in (-.32, .32) for dy in (-.32, .32)]; [b.tube([(s * 6.3 - .30, -.30 * q, z), (s * 6.3 + .30, .30 * q, z + .55)], .04, 4, 'WoodDark') for z, q in ((.5, 1), (1.6, -1), (2.7, 1), (3.8, -1))]; b.box((s * 6.3, 0, 5.62), (.95, .95, .18), 'Planks', 1.2); lathe(b, [(.10, 5.7), (.24, 5.85), (.24, 6.05), (.02, 6.2)], 8, 'WindowGlow', 1, (s * 6.3, 0, 0)); both(b, [V3((s * 6.3, .02, 7.4)), V3((s * 6.3, .02, 6.7)), V3((s * 6.3 + 1.2, .02, 7.02))], [(0, .7), (0, 0), (1.2, .35)], 'ClothRed'); b.tube([(s * 6.3, 0, 6.1), (s * 6.3, 0, 7.5)], .035, 5, 'WoodDark')
[b.tube([(-6.6, y, z), (0, y, z + .22), (6.6, y, z)], .09, 6, 'WoodDark', 1) for y, z in ((-.22, 5.35), (.22, 5.35), (0, 4.75))]
N = 13
for i in range(N):                                      # cloth banner with a chequered lower edge
    x0, x1 = -4.6 + 9.2 * i / N, -4.6 + 9.2 * (i + 1) / N; zt = lambda x: 5.30 + .22 * (1 - abs(x) / 6.6); m = 'ClothRed'
    for y in (-.27, .27): q = [V3((x0, y, zt(x0) - .85)), V3((x1, y, zt(x1) - .85)), V3((x1, y, zt(x1))), V3((x0, y, zt(x0)))]; b.face(q if y < 0 else q[::-1], [(v.x * .5, v.z * .5) for v in (q if y < 0 else q[::-1])], m); q2 = [V3((x0, y * 1.02, zt(x0) - .85 - .24 * (1 + i % 2))), V3((x1, y * 1.02, zt(x1) - .85 - .24 * (1 + i % 2))), V3((x1, y * 1.02, zt(x1) - .85)), V3((x0, y * 1.02, zt(x0) - .85))]; b.face(q2 if y < 0 else q2[::-1], [(0, 0), (.3, 0), (.3, .3), (0, .3)], 'ClothSun' if i % 2 else 'SnowProp')
[ball(b, (x, y, 5.62 + .22 * (1 - abs(x) / 6.6)), .085, 'WindowGlow', 6, 4) for x in np.linspace(-5.4, 5.4, 9) for y in (0,)]
lod1(b.make('Arch_LOD0', 45), .45)
b = B(); sag = lambda x: 4.75 - .95 * (1 - (x / 6.4) ** 2)      # bunting across the track
[b.tube([(s * 6.4, 0, -.4), (s * 6.4, 0, 5.0)], [.085, .06], 7, 'WoodDark', 1) for s in (1, -1)]; b.tube([(x, 0, sag(x)) for x in np.linspace(-6.4, 6.4, 13)], .018, 3, 'RopeM', .3)
for i in range(18): x = -5.95 + i * .70; m = ('ClothRed', 'ClothSun', 'ClothGreen')[i % 3]; both(b, [V3((x - .24, 0, sag(x - .24))), V3((x, .05, sag(x) - .55)), V3((x + .24, 0, sag(x + .24)))], [(0, .5), (.25, 0), (.5, .5)], m)
lod1(b.make('Bunting_LOD0', 30), .75)
b = B(); Rr = 1.75; n = 16; m = 6                       # igloo
for i in range(m):
    for j in range(n): f = lambda i, j: V3((math.cos(i / m * math.pi / 2) * Rr * math.cos(j / n * math.tau), math.cos(i / m * math.pi / 2) * Rr * math.sin(j / n * math.tau), math.sin(i / m * math.pi / 2) * Rr * .92 - .05)) * (1 + (.012 if (i + j) % 2 else 0)); q = [f(i, j), f(i, j + 1), f(i + 1, j + 1), f(i + 1, j)]; q = q[:3] if i == m - 1 else q; b.face(q, [(j / n * 6, i * .4), ((j + 1) / n * 6, i * .4), ((j + 1) / n * 6, i * .4 + .4), (j / n * 6, i * .4 + .4)][:len(q)], 'SnowProp')
for i in range(8):
    a0, a1 = math.pi * i / 8, math.pi * (i + 1) / 8; g = lambda q, r, y: V3((math.cos(q) * r, y, math.sin(q) * r * 1.15 - .05)); b.face([g(a0, .82, -1.25), g(a0, .82, -2.35), g(a1, .82, -2.35), g(a1, .82, -1.25)][::-1], [(0, i * .3), (1, i * .3), (1, i * .3 + .3), (0, i * .3 + .3)], 'SnowProp'); b.face([g(a0, .58, -2.35), g(a1, .58, -2.35), g(a1, .82, -2.35), g(a0, .82, -2.35)], [(0, 0), (.3, 0), (.3, .2), (0, .2)], 'SnowProp')
b.face([V3((math.cos(math.pi * i / 8) * .59, -2.22, math.sin(math.pi * i / 8) * .67 - .05)) for i in range(9)], [(.5, .5)] * 9, 'WindowGlow'); lod1(b.make('Igloo_LOD0', 25), .5)
def tent(name, cloth):
    b = B(); w, d, h = 1.35, 1.7, 1.95
    for s in (1, -1): q = [V3((s * w, -d, 0)), V3((s * w, d, 0)), V3((0, d, h)), V3((0, -d, h))]; mid = [q[0].lerp(q[3], .5) - V3((s * .07, 0, .05)), q[1].lerp(q[2], .5) - V3((s * .07, 0, .05))]; [both(b, p if s > 0 else p[::-1], [(0, 0), (2.4, 0), (2.4, .9), (0, .9)], cloth) for p in ([q[0], q[1], mid[1], mid[0]], [mid[0], mid[1], q[2], q[3]])]; both(b, [V3((s * w, -d, 0)), V3((s * .28, -d - .10, 0)), V3((0, -d, h))], [(0, 0), (.8, 0), (.8, 1)], cloth)
    both(b, [V3((-w, d, 0)), V3((w, d, 0)), V3((0, d, h))], [(0, 0), (1.4, 0), (.7, 1)], cloth); b.tube([(0, -d - .12, -.1), (0, -d - .05, h + .22)], .035, 5, 'WoodDark'); b.tube([(0, d + .05, -.1), (0, d, h + .22)], .035, 5, 'WoodDark'); b.tube([(0, -d - .3, h), (0, d + .3, h)], .03, 5, 'WoodDark'); ball(b, (.0, -.4, 1.15), .12, 'WindowGlow', 6, 5); lod1(b.make(name + '_LOD0', 30), .6)
tent('Tent', 'ClothRed'); tent('TentGreen', 'ClothGreen')
b = B(); [ball(b, (math.cos(a) * .62, math.sin(a) * .62, .06), .17, 'Stone', 6, 4, (1, 1, .75)) for a in np.linspace(0, math.tau, 10)[:-1]]; [b.tube([(math.cos(a) * .50, math.sin(a) * .50, .06), (math.cos(a) * -.10, math.sin(a) * -.10, .52)], .07, 6, 'WoodDark', .7) for a in np.linspace(.2, math.tau + .2, 6)[:-1]]; [crystal(b, (x, y, .16), h, r, tl, 'Flame') for x, y, h, r, tl in ((0, 0, .85, .17, (0, .06)), (.15, .06, .58, .12, (0, .22)), (-.14, -.02, .64, .13, (.1, -.2)), (.02, -.15, .48, .10, (.24, 0)))]; lod1(b.make('Campfire_LOD0', 25), .5)
b = B(); lathe(b, [(1.75, -.4), (1.70, .8), (1.50, 3.6), (1.32, 6.2), (1.45, 6.3)], 12, 'Stone', 2.2); lathe(b, [(1.75, 6.25), (1.70, 6.45), (1.05, 7.5), (.05, 8.3)], 12, 'SnowProp', 2); b.tube([(0, 1.1, 6.55), (0, 2.05, 6.65)], .17, 8, 'WoodDark'); b.box((0, 1.62, 1.0), (1.0, .14, 1.9), 'OldPlanks', 1); [b.box((x, 1.50, z), (.55, .12, .70), 'WindowGlow') for x, z in ((0, 3.2), (0, 4.8))]
for k in range(4):                                      # sails face the track side
    R = rot(k * math.pi / 2 + .35, 'Y'); c = V3((0, 2.05, 6.65)); tr3 = lambda p: c + R @ V3(p); b.tube([tr3((0, 0, .1)), tr3((0, 0, 4.4))], .07, 5, 'WoodDark'); q = [tr3((.05, .03, .9)), tr3((.95, .03, .9)), tr3((.85, .03, 4.3)), tr3((.05, .03, 4.3))]; both(b, q, [(0, 0), (.9, 0), (.9, 3.4), (0, 3.4)], 'ClothSail'); [b.tube([tr3((0, .05, z)), tr3((.93 - .02 * z, .05, z))], .022, 3, 'WoodDark') for z in (1.0, 2.1, 3.2, 4.2)]
lod1(b.make('Windmill_LOD0', 40), .5)
b = B()                                                 # rowing boat for the lake
H2 = [(-1.55, .02, .52), (-1.15, .36, .30), (-.4, .52, .20), (.4, .52, .20), (1.15, .38, .28), (1.50, .20, .42)]
for s in (1, -1):
    for (x0, w0, z0), (x1, w1, z1) in zip(H2, H2[1:]): q = [V3((x0, s * w0 * .55, z0 - .32)), V3((x1, s * w1 * .55, z1 - .32)), V3((x1, s * w1, z1 + .12)), V3((x0, s * w0, z0 + .12))]; both(b, q if s < 0 else q[::-1], [(x0, 0), (x1, 0), (x1, .5), (x0, .5)], 'OldPlanks')
for (x0, w0, z0), (x1, w1, z1) in zip(H2, H2[1:]): both(b, [V3((x0, -w0 * .55, z0 - .31)), V3((x1, -w1 * .55, z1 - .31)), V3((x1, w1 * .55, z1 - .31)), V3((x0, w0 * .55, z0 - .31))], [(x0, 0), (x1, 0), (x1, .5), (x0, .5)], 'Planks')
[b.box((x, 0, .20), (.22, .92, .05), 'Planks', 1) for x in (-.5, .5)]; b.tube([(-.2, -.95, .42), (.6, .55, .30)], .025, 5, 'WoodDark'); lod1(b.make('Boat_LOD0', 30), .6)

for o in DONE:
    if o.name in bpy.data.objects and 'Col' not in o.data.color_attributes: a = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', np.tile(np.array([0, 1, .5, 1], np.float32), len(a.data)))
EX = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith(('_LOD0', '_LOD1'))]; act(EX[0], *EX[1:]); print('KIT2', len(EX), {o.name[:-5]: (tr(o), tr(bpy.data.objects[o.name[:-1] + '1'])) for o in EX if o.name.endswith('0')}); print('MATS2', sorted({m.name for o in EX for m in o.data.materials}))
bpy.ops.export_scene.fbx(filepath=OUT + 'kit2.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, bake_anim=False, mesh_smooth_type='OFF', use_tspace=False, path_mode='STRIP', colors_type='LINEAR'); bpy.ops.wm.save_as_mainfile(filepath=D + '/kit2.blend'); print('exported kit2')

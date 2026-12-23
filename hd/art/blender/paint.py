"""Paints the penguin's 2K colour, normal and mask maps: thousands of overlapping feathers, beak horn, foot scales, eyes."""
import numpy as np, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from pshape import *
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'export', 'penguin'); os.makedirs(OUT, exist_ok=True); S = 2048
col = np.zeros((S, S, 3), np.float32); hgt = np.zeros((S, S), np.float32); rgh = np.full((S, S), .6, np.float32); fur = np.zeros((S, S), np.float32); occ = np.ones((S, S), np.float32); mpx = np.full((S, S, 2), 1e-3, np.float32)
lerp = lambda a, b, t: a + (b - a) * t[..., None]; ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); C = lambda *c: np.array(c, np.float32)
def feathers(s, a, circ, row, per, colour, seed):
    """Shingled feathers. s: metres up the body, a: turns around it. Returns colour, height and a per-feather value."""
    L = row * 3.1; i0 = np.floor(s / row).astype(np.int64); done = np.zeros(s.shape, bool); H = np.zeros(s.shape, np.float32); K = np.zeros(s.shape + (3,), np.float32); T = np.zeros(s.shape, np.float32)
    for k in (3, 2, 1, 0):
        i = i0 + k; off = (i & 1) * .5; j = np.floor(a * per + off).astype(np.int64)
        for dj in (0, -1, 1):
            jj = j + dj; w = np.mod(jj, per); r1, r2 = hsh(i, w, seed), hsh(i, w, seed + 7); p = (a * per + off - jj - .5 - (r1 - .5) * .22) * 1.65; l = L * (.86 + .28 * r2); q = (i * row + (r1 - .5) * row * .35 - s) / l
            wd = np.where(q < .5, 1.0, np.sqrt(np.clip(1 - ((q - .5) / .5) ** 2, 0, 1))); ins = (q > 0) & (q < 1) & (np.abs(p) < wd) & ~done
            if not ins.any(): continue
            aa = np.mod((jj + .5 - off) / per, 1.0); c = colour(i * row - .6 * l, aa, r1, r2); barb = .5 + .5 * np.sin((q * 34 - np.abs(p) * 15) + r1 * 20); shaft = np.exp(-(p / .09) ** 2); tip = ss(.62, 1, q)
            c = c * (1 - .10 * barb[..., None]) * (.90 + .2 * r2[..., None]); K[ins] = c[ins]; H[ins] = (q * .8 + .05 * barb + .10 * shaft - .35 * (np.abs(p) / np.maximum(wd, .05)) ** 4)[ins]; T[ins] = tip[ins]; done |= ins
    return K, H, T
NAVY, BLUE, WHITE, GOLD, GREY = C(.017, .022, .036), C(.050, .072, .112), C(.87, .875, .87), C(.93, .60, .20), C(.50, .53, .57)
def pattern(s, a, r1, r2):
    v = np.clip(s / LEN, 0, 1); z = sec(v)[..., 0]; th = np.abs((a + .5) % 1 - .5) * 360; n = (noise(a * 40, s * 26, 3) - .5) * 9 + (r1 - .5) * 7
    edge = np.interp(z, [.05, .15, .30, .50, .62, .70, .76, .82, .88, .94, .985, 1.012, 1.035, 1.06], [100, 86, 80, 76, 66, 54, 49, 51, 58, 60, 55, 44, 25, -20])
    heart = 72 * np.exp(-(th / 9) ** 2) * ss(.985, 1.035, z); t = ss(-3.5, 3.5, th + n - edge + heart)
    w = lerp(np.broadcast_to(WHITE, z.shape + (3,)), GOLD, .55 * np.exp(-((z - .765) / .055) ** 2) * ss(12, 44, th) + .16 * np.exp(-((z - .68) / .09) ** 2)); w = lerp(w, GREY, .45 * ss(.17, .06, z) + .10 * r2)
    d = lerp(np.broadcast_to(NAVY, z.shape + (3,)), BLUE, np.clip(.10 + .55 * r2 * ss(1.0, .3, z) + .25 * (r1 > .86), 0, 1)); band = np.exp(-((th + n * .6 - edge - 9) / 5) ** 2) * ss(.80, .70, z); d = lerp(d, GREY * .8, .30 * band); return lerp(w, d, t)
def region(x0, y0, x1, y1):
    X0, X1, Y0, Y1 = [int(round(q * S)) for q in (x0, x1, y0, y1)]; u, v = np.meshgrid((np.arange(X1 - X0) + .5) / (X1 - X0), (np.arange(Y1 - Y0) + .5) / (Y1 - Y0)); return (slice(Y0, Y1), slice(X0, X1)), u.astype(np.float64), v.astype(np.float64)
# body: u = around (front in the middle), v = up
# scarf knit and gear materials live in their own atlas (gear.py)
R, u, v = region(0, .36, 1, 1); a = (u - .5) % 1.0; q = sec(v); circ = np.pi * (q[..., 2] + (q[..., 3] + q[..., 4]) / 2); K, H, T = feathers(v * LEN, a, circ, .0074, 150, pattern, 1)
dark = 1 - ss(.10, .35, K.mean(-1)); K = K * (1 + .38 * (T * dark)[..., None] * C(.8, 1, 1.3)); K *= (.70 + .30 * ss(.02, .55, H))[..., None]; col[R] = K; hgt[R] = H * .0016; rgh[R] = .62 - .16 * dark; occ[R] = (.62 + .38 * ss(.0, .5, H)) * (.72 + .28 * ss(.05, .20, q[..., 0])); mpx[R] = np.stack([circ / u.shape[1], np.full_like(circ, LEN / u.shape[0])], -1)
z = q[..., 0]; th = np.abs((u - .5) * 360); eye = np.exp(-((th - 41) / 9.5) ** 2 - ((z - EYE_Z) / .030) ** 2); bk = np.exp(-(th / 17) ** 2 - ((z - .935) / .030) ** 2); fur[R] = np.clip(1 - 1.3 * eye - 1.4 * bk, 0, 1) * (.55 + .45 * ss(.98, .70, z)); col[R] *= (1 - .55 * np.exp(-((th - 41) / 7.0) ** 2 - ((z - EYE_Z) / .021) ** 2))[..., None]
# flippers: outer dark, inner white with a dark leading edge
for x0, side in ((0, 0), (.25, 1)):
    R, u, v = region(x0, 0, x0 + .25, .36)
    def fc(s, aa, r1, r2): e = ss(.32, .46, np.abs(aa - .5) + (r1 - .5) * .05); dk = lerp(np.broadcast_to(NAVY * 1.1, aa.shape + (3,)), BLUE, .5 * r2); return dk if side == 0 else lerp(lerp(np.broadcast_to(WHITE, aa.shape + (3,)), GREY, .25 * r2), dk, e)
    K, H, T = feathers((1 - v) * .0 + v * .42, u, .1, .0062, 26, fc, 5 + side); col[R] = K * (.72 + .28 * ss(.02, .5, H))[..., None]; hgt[R] = H * .0010; rgh[R] = .50; fur[R] = .22 * ss(0, .3, v); occ[R] = .7 + .3 * ss(0, .5, H); mpx[R] = [.17 / u.shape[1], .42 / u.shape[0]]
# feet: scaly orange skin, darker to the claws
def cells(x, y, seed):
    best = np.full(x.shape, 9.0); sec2 = best.copy(); idv = np.zeros(x.shape); xi, yi = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            cx, cy = xi + dx, yi + dy; d = np.hypot(cx + hsh(cx, cy, seed) * .8 + .1 - x, cy + hsh(cx, cy, seed + 1) * .8 + .1 - y); n = d < best; sec2 = np.where(n, best, np.minimum(sec2, d)); idv = np.where(n, hsh(cx, cy, seed + 2), idv); best = np.where(n, d, best)
    return best, sec2 - best, idv
R, u, v = region(.5, 0, .78, .36); b, e, r = cells(u * 34, v * 40, 11); g = ss(.02, .28, e); base = lerp(np.broadcast_to(C(.80, .27, .045), u.shape + (3,)), C(.96, .47, .11), r); base = lerp(base, C(.30, .10, .04), .55 * ss(.22, .02, v) + .25 * noise(u * 7, v * 7, 4)); col[R] = base * (.55 + .45 * g)[..., None]; hgt[R] = g * .0009; rgh[R] = .48 + .2 * (1 - g); occ[R] = .6 + .4 * g; mpx[R] = [.20 / u.shape[1], .24 / u.shape[0]]
# beak: horn with fine growth lines, dark ridge
R, u, v = region(.78, 0, .92, .36); ln = noise(u * 60, v * 5, 8) * .6 + noise(u * 130, v * 9, 9) * .4; top = np.exp(-((u - .5) / .16) ** 2); base = lerp(np.broadcast_to(C(.93, .36, .05), u.shape + (3,)), C(.98, .58, .16), ln); base = lerp(base, C(.17, .075, .04), np.clip(.62 * top * ss(1.0, .45, v) + .55 * ss(.80, 1, v), 0, 1)); col[R] = base; hgt[R] = ln * .0004; rgh[R] = .30 + .12 * ln; mpx[R] = [.10 / u.shape[1], .09 / u.shape[0]]
# eye: disc seen from the front, warm amber iris
R, u, v = region(.92, 0, 1, .08); d = np.hypot(u - .5, v - .5) * 2; an = np.arctan2(v - .5, u - .5); fib = noise((an / np.pi + 1) * 34, d * 5, 2); ir = lerp(np.broadcast_to(C(.20, .075, .018), u.shape + (3,)), C(.72, .34, .08), np.clip(fib * .9 + ss(.74, .56, d) * .3, 0, 1)); k = lerp(ir, C(.004, .004, .005), 1 - ss(.50, .56, d)); k = lerp(k, C(.015, .012, .012), ss(.66, .76, d)); col[R] = k; rgh[R] = .06
# dark skin: eyelids, claws, mouth
for x0, y0, x1, y1, c, r in ((.92, .08, 1, .16, C(.018, .018, .022), .42), (.92, .16, 1, .24, C(.05, .035, .03), .34), (.92, .24, 1, .36, C(.42, .08, .07), .45)): R, u, v = region(x0, y0, x1, y1); col[R] = c * (.85 + .3 * noise(u * 30, v * 30, 6))[..., None]; rgh[R] = r
gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) / (2 * mpx[..., 0]); gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) / (2 * mpx[..., 1]); gx, gy = np.clip(gx, -1.2, 1.2), np.clip(gy, -1.2, 1.2); n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
enc = lambda x: np.where(x < .0031308, x * 12.92, 1.055 * np.clip(x, 0, 1) ** (1 / 2.4) - .055); sv = lambda n, x: Image.fromarray((np.clip(x[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, n), compress_level=3)
sv('penguin_col.png', enc(col)); sv('penguin_nor.png', n * .5 + .5); sv('penguin_mask.png', np.stack([np.zeros_like(occ), occ, fur, 1 - rgh], -1)); sv('penguin_rough.png', rgh); print('painted')

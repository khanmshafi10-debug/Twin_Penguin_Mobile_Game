"""1K gear atlas: knitted wool, leather, brushed metal, canvas, glass. Colour is tinted per outfit in the game."""
import numpy as np, os, sys
from PIL import Image
D = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, D); from pshape import noise, hsh
OUT = D + '/../export/penguin/'; S = 1024; TX = D + '/../textures/'
col = np.ones((S, S, 3), np.float32) * .6; h = np.zeros((S, S), np.float32); r = np.full((S, S), .8, np.float32); m = np.zeros((S, S), np.float32); ao = np.ones((S, S), np.float32)
def reg(x0, y0, x1, y1): X0, X1, Y0, Y1 = [int(q * S) for q in (x0, x1, y0, y1)]; u, v = np.meshgrid((np.arange(X1 - X0) + .5) / (X1 - X0), (np.arange(Y1 - Y0) + .5) / (Y1 - Y0)); return (slice(Y0, Y1), slice(X0, X1)), u, v
# knit: columns of V stitches
R, u, v = reg(0, 0, .5, 1); cx = u * 14; c = cx % 1 - .5; row = v * 44 + np.abs(c) * 1.15; f = row % 1; lob = np.clip(1 - ((np.abs(c) - .25) / .25) ** 2, 0, 1) ** .5 * np.clip(1 - ((f - .5) / .52) ** 2, 0, 1) ** .5; strand = .5 + .5 * np.sin((f * 3 + np.abs(c) * 9) * 6.28 * 2); fz = noise(u * 300, v * 600, 3); b = .30 + .70 * lob * (.82 + .18 * strand) * (.85 + .25 * fz); col[R] = np.clip(b * .92, 0, 1)[..., None]; h[R] = lob * 5 + strand * .5 + fz * .7; r[R] = .92; ao[R] = .45 + .55 * lob
def ph(name, R, u, tile, mul):
    n = u.shape[0]; g = lambda k: np.asarray(Image.open(TX + f'{name}_{k}.jpg').convert('RGB').resize((int(n / tile),) * 2, Image.LANCZOS), np.float32) / 255; T = lambda a: np.tile(a, (tile + 1, tile + 1, 1))[:n, :u.shape[1]]
    d, a, no = T(g('diff')), T(g('arm')), T(g('nor')); col[R] = np.clip(d ** 2.2 * mul, 0, 1); r[R] = a[..., 1]; ao[R] = a[..., 0]; return no
R1, u, v = reg(.5, .5, 1, 1); N1 = ph('brown_leather', R1, u, 1, 2.6); R2, u, v = reg(.75, 0, 1, .5); N2 = None; k = ph('hessian_230', (R2[0], R2[1]), np.zeros((512, 256)), 2, 1.25)
R3, u, v = reg(.5, 0, .75, .25); br = noise(u * 4, v * 150, 5) * .5 + noise(u * 9, v * 300, 6) * .5; col[R3] = (.80 + .16 * br)[..., None]; r[R3] = .24 + .16 * br; m[R3] = 1; h[R3] = br * .25
R4, u, v = reg(.5, .25, .75, .5); col[R4] = (.86 + .1 * v)[..., None]; r[R4] = .05; m[R4] = .35
gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5; n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); n = n * .5 + .5; n[R1] = N1; n[R2] = k
enc = lambda x: np.where(x < .0031308, x * 12.92, 1.055 * np.clip(x, 0, 1) ** (1 / 2.4) - .055); sv = lambda q, x: Image.fromarray((np.clip(x[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(OUT + q, compress_level=3)
sv('gear_col.png', enc(col)); sv('gear_nor.png', n); sv('gear_mask.png', np.stack([m, ao, np.zeros_like(m), 1 - r], -1)); sv('gear_rough.png', r); sv('gear_metal.png', m)

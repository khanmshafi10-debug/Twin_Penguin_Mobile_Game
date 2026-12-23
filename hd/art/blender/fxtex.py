"""Small procedural textures: water ripples, foam, ice cracks, particles, contact shadow."""
import os, numpy as np
from PIL import Image
O = os.path.dirname(os.path.abspath(__file__)) + '/../../game/Assets/Art/Tex/'; rng = np.random.default_rng(7)
def spec(n, lo, hi, p, aniso=1.0):
    f = np.fft.fftfreq(n) * n; x, y = np.meshgrid(f, f); r = np.hypot(x * aniso, y); a = np.where((r >= lo) & (r <= hi), 1 / np.maximum(r, 1) ** p, 0); z = np.fft.ifft2(a * np.exp(2j * np.pi * rng.random((n, n)))).real; z -= z.min(); return z / z.max()
def worley(n, cells):
    pts = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells)), -1) + rng.random((cells, cells, 2))) / cells; pts = pts.reshape(-1, 2); g = np.stack(np.meshgrid(np.arange(n), np.arange(n)), -1) / n; d1 = np.full((n, n), 9.); d2 = d1.copy()
    for p in pts:
        d = np.abs(g - p); d = np.minimum(d, 1 - d); q = np.hypot(d[..., 0], d[..., 1]); m = q < d1; d2 = np.where(m, d1, np.minimum(d2, q)); d1 = np.where(m, q, d1)
    return d1 * cells, d2 * cells
def im(a, name): Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(O + name)
n = 512; h = spec(n, 3, 40, 1.6) ; h2 = np.abs(spec(n, 4, 60, 1.5) * 2 - 1); z = h * .7 + (1 - h2) * .3; gx = (np.roll(z, -1, 1) - np.roll(z, 1, 1)) * 26; gy = (np.roll(z, 1, 0) - np.roll(z, -1, 0)) * 26; l = np.sqrt(gx ** 2 + gy ** 2 + 1); im(np.dstack([-gx / l * .5 + .5, -gy / l * .5 + .5, 1 / l * .5 + .5]), 'Ripple_n.png')
d1, d2 = worley(n, 9); e1, e2 = worley(n, 22); f = np.clip(1 - (d2 - d1) * 2.2, 0, 1) * .55 + np.clip(1 - (e2 - e1) * 2.0, 0, 1) * .45; f = f * .75 + spec(n, 2, 90, 1.1) * .35; im(np.dstack([f] * 3), 'Foam_a.png')
w = spec(n, 2, 30, 1.4); d1, d2 = worley(n, 5); e1, e2 = worley(n, 13); c = np.exp(-(d2 - d1) * 16) * .9 + np.exp(-(e2 - e1) * 20) * .45 + w * .42; im(np.dstack([c] * 3), 'Cracks_a.png')
n = 128; y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]; r = np.hypot(x, y); W = np.ones((n, n))
cl = np.clip(1 - r, 0, 1) ** 1.6 * (.65 + .5 * spec(n, 2, 14, 1.3)); im(np.dstack([W, W, W, cl]), 'FxSoft.png')
sp = np.clip(np.exp(-np.abs(x) * 26) * np.exp(-np.abs(y) * 3.2) + np.exp(-np.abs(y) * 26) * np.exp(-np.abs(x) * 3.2) + np.exp(-r * r * 22) * .9, 0, 1) * np.clip((1 - r) * 4, 0, 1); im(np.dstack([W, W, W, sp]), 'FxSpark.png')
im(np.dstack([W, W, W, np.clip(1 - r, 0, 1) ** .8 * np.clip((1 - r) * 3, 0, 1)]), 'FxFlake.png'); im(np.dstack([W * 0, W * 0, W * 0, np.clip(1 - r, 0, 1) ** 1.5]), 'FxBlob.png'); rg = np.exp(-((r - .74) / .085) ** 2) * .9 + np.clip(1 - r, 0, 1) * .22; im(np.dstack([W, W, W, rg * (r < 1)]), 'FxRing.png'); print('fx ok')

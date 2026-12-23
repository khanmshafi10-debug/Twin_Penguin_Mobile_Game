"""Interface shapes: soft panels, buttons with real depth, glows and rings. Drawn 4x and scaled down."""
import os, numpy as np
from PIL import Image
O = os.path.dirname(os.path.abspath(__file__)) + '/../../game/Assets/UI/'
def rr(n, r, inset=0, k=4):
    N = n * k; y, x = np.mgrid[0:N, 0:N] + .5; c = N / 2; h = c - inset * k; R = (r - inset) * k; qx = np.abs(x - c) - (h - R); qy = np.abs(y - c) - (h - R); return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - R
def save(name, rgb, a, n): im = Image.fromarray((np.dstack([rgb, rgb, rgb, a]).clip(0, 1) * 255).astype(np.uint8), 'RGBA').resize((n, n), Image.LANCZOS); im.save(O + name + '.png')
AA = lambda d: np.clip(.5 - d / 4, 0, 1)
n = 64; d = rr(n, 18, 1); O1 = np.ones_like(d); save('panel', O1, AA(d), n); save('line', O1, np.clip(1 - np.abs(d + 5) / 6, 0, 1), n)
n = 96; d = rr(n, 22, 2); v = np.mgrid[0:n * 4, 0:n * 4][0] / (n * 4); g = 1.0 - .20 * v; face = rr(n, 22, 2); lip = AA(np.where(True, d, d)); shift = 7 * 4; dd = np.roll(rr(n, 20, 2), -shift, 0); inner = AA(np.maximum(d, np.where(v > .5, dd + 0, -99))); col = np.where(inner > .5, g, .62); hl = np.clip(1 - np.abs(d + 9) / 7, 0, 1) * (v < .45) * np.clip((.45 - v) * 4, 0, 1); save('btn', np.clip(col + hl * .22, 0, 1), AA(d), n)
n = 128; y, x = (np.mgrid[0:n * 4, 0:n * 4] + .5) / (n * 2) - 1; r = np.hypot(x, y); px = 1 / (n * 2); save('circle', np.ones_like(r), np.clip((.97 - r) / px / 2 + .5, 0, 1), n); save('ring', np.ones_like(r), np.clip((.97 - r) / px / 2 + .5, 0, 1) * np.clip((r - .80) / px / 2 + .5, 0, 1), n); save('glow', np.ones_like(r), np.clip(1 - r, 0, 1) ** 2, n)
n = 64; d = rr(n, 20, 14); save('shadow', np.zeros_like(d), np.clip(1 - (d + 22) / 72, 0, 1) ** 2 * .8, n)
a = np.linspace(0, 1, 256); Image.fromarray((np.dstack([np.ones((256, 8))] * 3 + [np.repeat((a ** 1.4)[:, None], 8, 1)]) * 255).astype(np.uint8), 'RGBA').save(O + 'fade.png'); Image.fromarray((np.dstack([np.ones((8, 256))] * 3 + [np.repeat(((1 - a) ** 1.3)[None], 8, 0)]) * 255).astype(np.uint8), 'RGBA').save(O + 'side.png'); print('ui ok')

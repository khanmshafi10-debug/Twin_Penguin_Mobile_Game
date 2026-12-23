"""Spreads leaf colour under the transparent edges so tree cards never show dark outlines."""
import numpy as np, os
from PIL import Image, ImageFilter
O = os.path.dirname(os.path.abspath(__file__)) + '/../export/world/'
for k in ('pine', 'leaf', 'palm'):
    a = np.asarray(Image.open(O + k + '_raw.png').convert('RGBA'), np.float32) / 255; rgb, al = a[..., :3], a[..., 3:]; acc, w = rgb * al, al.copy()
    out = np.where(al > .5, rgb, 0); filled = (al > .5).astype(np.float32)
    for r in (2, 4, 8, 16, 32, 64):
        b = np.stack([np.asarray(Image.fromarray((np.clip(acc[..., i], 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32) for i in range(3)], -1); bw = np.asarray(Image.fromarray((w[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32)[..., None]; ok = (bw > 6) & (filled < .5); out = np.where(ok, b / np.maximum(bw, 1), out); filled = np.where(ok, 1, filled)
    avg = (rgb * al).sum((0, 1)) / al.sum(); out = np.where(filled < .5, avg, out); Image.fromarray((np.clip(np.concatenate([out, al], -1), 0, 1) * 255 + .5).astype(np.uint8)).save(O + k + '.png'); print(k, 'coverage', round(float(al.mean()), 2))

"""Adds soft bloom, a gentle vignette and a little contrast to the raw key-art
render, then writes the app's loading background (JPEG)."""
import sys
from PIL import Image, ImageChops, ImageEnhance, ImageFilter

src, dst = sys.argv[1], sys.argv[2]
img = Image.open(src).convert("RGB")
w, h = img.size
# bloom: bright parts, blurred, screened back on top
bright = img.point(lambda v: max(0, v - 170) * 3)
glow = bright.filter(ImageFilter.GaussianBlur(radius=w / 110))
img = ImageChops.screen(img, glow.point(lambda v: int(v * 0.85)))
# vignette
mask = Image.new("L", (w, h), 0)
small = Image.radial_gradient("L").resize((w, h))
vig = small.point(lambda v: int(255 - max(0, v - 120) * 0.55))
img = Image.composite(img, Image.new("RGB", (w, h), (4, 8, 26)), vig)
img = ImageEnhance.Contrast(img).enhance(1.06)
img = ImageEnhance.Color(img).enhance(1.12)
img.save(dst, "JPEG", quality=88, optimize=True, progressive=True)
print("wrote", dst, img.size)

"""Builds the Twin Penguin Rush launcher icon from the game's own penguin art.

Rounded tile split down the middle (jungle green / icy blue, like the SPLIT
map) with the two penguins side by side. Writes the Android mipmaps and a
512 px copy for the download page.

Run from the project root:  python tools/make_app_icon.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SKINS = ROOT / "assets/game/images/skins"
RES = ROOT / "android/app/src/main/res"
SIZES = {"mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192}
S = 1024  # master size


def vertical_gradient(w, h, top, bottom):
    g = Image.new("RGB", (w, h))
    px = g.load()
    for y in range(h):
        t = y / (h - 1)
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for x in range(w):
            px[x, y] = c
    return g


def penguin(name, height):
    im = Image.open(SKINS / f"{name}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    scale = height / im.height
    return im.resize((int(im.width * scale), height), Image.LANCZOS)


def build():
    # Background: left half jungle, right half snow, rounded tile.
    left = vertical_gradient(S // 2, S, (88, 178, 92), (24, 92, 52))
    right = vertical_gradient(S - S // 2, S, (150, 216, 255), (38, 128, 214))
    bg = Image.new("RGBA", (S, S))
    bg.paste(left, (0, 0))
    bg.paste(right, (S // 2, 0))
    # Glowing seam down the middle.
    seam = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(seam).rectangle([S // 2 - 10, 0, S // 2 + 10, S], fill=(255, 255, 255, 230))
    bg = Image.alpha_composite(bg, seam.filter(ImageFilter.GaussianBlur(10)))
    # Snow hill on the right, grass hill on the left (simple shapes).
    hills = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(hills)
    d.ellipse([-260, 700, 620, 1300], fill=(46, 120, 58, 255))
    d.ellipse([400, 690, 1290, 1300], fill=(240, 248, 255, 255))
    bg = Image.alpha_composite(bg, hills)

    # The two penguins, with a soft shadow.
    a, b = penguin("character_classic", 560), penguin("character_scarf", 560)
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ya = S - a.height - 120
    layer.alpha_composite(a, (S // 2 - a.width + 40, ya))
    layer.alpha_composite(b, (S // 2 - 40, ya))
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    shadow.paste((0, 0, 0, 110), mask=layer.split()[3])
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))
    bg = Image.alpha_composite(bg, Image.new("RGBA", (S, S)))
    bg.alpha_composite(shadow, (0, 14))
    bg.alpha_composite(layer)

    # Rounded corners.
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], radius=220, fill=255)
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(bg, mask=mask)
    return out


def main():
    icon = build()
    for folder, px in SIZES.items():
        icon.resize((px, px), Image.LANCZOS).save(RES / f"mipmap-{folder}" / "ic_launcher.png")
    web = ROOT / "tools/icon_512.png"
    icon.resize((512, 512), Image.LANCZOS).save(web)
    print("icon written:", ", ".join(f"{k}={v}px" for k, v in SIZES.items()), "and", web)


if __name__ == "__main__":
    main()

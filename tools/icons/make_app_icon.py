#!/usr/bin/env python3
"""Rank Surge app icon, Moonlit Glass style: a hunter's face in a gold-ringed medallion
on a navy night sky, with a rank badge.

Writes unity/Assets/Ranksurge/Icon/:
  app-icon.png        1024 square, older launchers and the store listing
  app-icon-round.png  1024 round, launchers that ask for a round icon
  app-icon-back.png   432 adaptive background (navy sky, moon glow, gold rays)
  app-icon-fore.png   432 adaptive foreground (medallion and badge, inside the 66% safe zone)

To swap the art later, point --art at another painting and give the eye point and the
eye-to-chin distance in that painting's pixels:
  python3 tools/icons/make_app_icon.py --art unity/Assets/Resources/Art/kai-s-cutin.png --eyes 372 244 --chin 96 --rank S
  python3 tools/icons/make_app_icon.py ... --preview out.png   # also writes a check sheet at launcher sizes
"""
import argparse, math, os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "../.."))
OUT = os.path.join(ROOT, "unity/Assets/Ranksurge/Icon")
TITLE_FONT = os.path.join(ROOT, "unity/Assets/Resources/Fonts/Marcellus-Regular.ttf")
NAVY, NAVY_DEEP = (13, 15, 28), (7, 9, 18)
GOLD, GOLD_LIGHT, GOLD_DEEP, GOLD_INK = (242, 200, 107), (255, 231, 170), (214, 150, 52), (42, 26, 5)
SS = 4  # supersample

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))

def sky(size):
    """Navy night with a soft moon glow up and to the right, and faint gold rays behind the medallion."""
    im = Image.new("RGB", (size, size), NAVY_DEEP)
    px = im.load()
    for y in range(size):
        for x in range(size):
            u, v = x / size, y / size
            d = math.hypot(u - 0.5, v - 0.5)
            c = lerp(NAVY, NAVY_DEEP, min(1, d * 1.6))
            m = max(0, 1 - math.hypot(u - 0.78, v - 0.18) / 0.45) ** 2
            c = tuple(min(255, int(c[i] + (169, 220, 255)[i] * 0.16 * m)) for i in range(3))
            px[x, y] = c
    rays = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(rays)
    for i in range(16):
        a = i * math.pi / 8 + math.pi / 16
        w = 0.05
        pts = [(size / 2, size / 2)] + [(size / 2 + size * math.cos(a + s), size / 2 + size * math.sin(a + s)) for s in (-w, w)]
        d.polygon(pts, fill=34)
    rays = rays.filter(ImageFilter.GaussianBlur(size / 60))
    fade = Image.new("L", (size, size), 0)
    ImageDraw.Draw(fade).ellipse([size * 0.1, size * 0.1, size * 0.9, size * 0.9], fill=255)
    fade = fade.filter(ImageFilter.GaussianBlur(size / 10))
    rays = Image.composite(rays, Image.new("L", (size, size), 0), fade)
    gold = Image.new("RGB", (size, size), GOLD)
    return Image.composite(gold, im, rays)

def gold_fill(size):
    """Top-to-bottom gold gradient, light to deep."""
    g = Image.new("RGB", (1, size))
    for y in range(size): g.putpixel((0, y), lerp(GOLD_LIGHT, GOLD_DEEP, y / max(1, size - 1)))
    return g.resize((size, size))

def ring(size, cx, cy, r_out, r_in):
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    d.ellipse([cx - r_out, cy - r_out, cx + r_out, cy + r_out], fill=255)
    d.ellipse([cx - r_in, cy - r_in, cx + r_in, cy + r_in], fill=0)
    return m

def medallion(size, cx, cy, r, art, eyes, chin, rank):
    """RGBA layer: the face in a circle, a gold ring with a dark inner line, and the rank badge below."""
    S = size * SS
    cx, cy, r = cx * SS, cy * SS, r * SS
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    # Face: eye-to-chin is 27% of the circle's diameter, eyes 42% from the circle's top.
    diam = 2 * r
    k = diam * 0.27 / chin
    src_d = diam / k
    ex, ey = eyes
    box = (ex - src_d / 2, ey - src_d * 0.42, ex + src_d / 2, ey + src_d * 0.58)
    face = art.crop(tuple(int(round(v)) for v in box)).resize((int(diam), int(diam)), Image.LANCZOS)
    mask = Image.new("L", face.size, 0)
    ImageDraw.Draw(mask).ellipse([0, 0, face.size[0] - 1, face.size[1] - 1], fill=255)
    layer.paste(face, (int(cx - r), int(cy - r)), mask)
    # Soft shadow under the ring so it lifts off the sky.
    sh = ring(S, cx, cy + r * 0.04, r * 1.11, r * 0.9).filter(ImageFilter.GaussianBlur(r * 0.05))
    layer = Image.alpha_composite(Image.merge("RGBA", (*[Image.new("L", (S, S), 0)] * 3, sh.point(lambda v: v * 0.55))), layer)
    gold = gold_fill(S).convert("RGBA")
    layer.paste(gold, (0, 0), ring(S, cx, cy, r * 1.08, r * 0.985))
    layer.paste((*GOLD_INK, 255), (0, 0), ring(S, cx, cy, r * 0.99, r * 0.965))
    layer.paste((*GOLD_LIGHT, 255), (0, 0), ring(S, cx, cy, r * 1.08, r * 1.065))
    # Rank badge: navy disc with a gold ring and the letter, sitting on the ring at the bottom.
    br = r * 0.23
    bx, by = cx, cy + r * 0.9
    layer.paste(gold, (0, 0), ring(S, bx, by, br, br * 0.84))
    d = ImageDraw.Draw(layer)
    d.ellipse([bx - br * 0.84, by - br * 0.84, bx + br * 0.84, by + br * 0.84], fill=(*NAVY, 255))
    font = ImageFont.truetype(TITLE_FONT, int(br * 1.25))
    tw, th = d.textbbox((0, 0), rank, font=font)[2:]
    l, t, rr, b = d.textbbox((0, 0), rank, font=font)
    d.text((bx - (l + rr) / 2, by - (t + b) / 2), rank, font=font, fill=(*GOLD, 255))
    return layer.resize((size, size), Image.LANCZOS)

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--art", default=os.path.join(ROOT, "unity/Assets/Resources/Art/kai-s-cutin.png"))
    ap.add_argument("--eyes", nargs=2, type=float, default=[372, 244])
    ap.add_argument("--chin", type=float, default=96, help="eye-to-chin distance in the painting's pixels")
    ap.add_argument("--rank", default="S")
    ap.add_argument("--preview")
    a = ap.parse_args()
    art = Image.open(a.art).convert("RGB")
    os.makedirs(OUT, exist_ok=True)

    # Adaptive layers: 108dp canvas at 432 px; launchers show the middle 72dp and may mask it to any
    # shape, and only the middle 66dp (264 px) is safe, so the medallion and badge stay inside it.
    back = sky(432)
    back.save(os.path.join(OUT, "app-icon-back.png"), optimize=True)
    fore = medallion(432, 216, 208, 114, art, a.eyes, a.chin, a.rank)
    fore.save(os.path.join(OUT, "app-icon-fore.png"), optimize=True)

    full = sky(1024).convert("RGBA")
    full = Image.alpha_composite(full, medallion(1024, 512, 490, 400, art, a.eyes, a.chin, a.rank))
    full.convert("RGB").save(os.path.join(OUT, "app-icon.png"), optimize=True)
    m = Image.new("L", (1024 * SS, 1024 * SS), 0)
    ImageDraw.Draw(m).ellipse([0, 0, 1024 * SS - 1, 1024 * SS - 1], fill=255)
    m = m.resize((1024, 1024), Image.LANCZOS)
    round_icon = full.copy(); round_icon.putalpha(m)
    round_icon.save(os.path.join(OUT, "app-icon-round.png"), optimize=True)

    if a.preview:
        adaptive = Image.alpha_composite(back.convert("RGBA"), fore)
        view = adaptive.crop((72, 72, 360, 360))  # the 72dp a launcher shows
        def masked(img, shape, n):
            img = img.resize((n * 4, n * 4), Image.LANCZOS)
            mk = Image.new("L", img.size, 0); d = ImageDraw.Draw(mk)
            if shape == "circle": d.ellipse([0, 0, n * 4 - 1, n * 4 - 1], fill=255)
            elif shape == "squircle": d.rounded_rectangle([0, 0, n * 4 - 1, n * 4 - 1], radius=n * 4 * 0.3, fill=255)
            else: d.rounded_rectangle([0, 0, n * 4 - 1, n * 4 - 1], radius=n * 4 * 0.12, fill=255)
            img.putalpha(mk)
            return img.resize((n, n), Image.LANCZOS)
        sizes = [192, 96, 72, 48]
        # Top: the square, adaptive and round icons. Below: what launchers show, one row per mask shape.
        sheet = Image.new("RGBA", (1100, 1100), (40, 44, 60, 255))
        sheet.paste(full.resize((300, 300), Image.LANCZOS), (40, 40))
        sheet.paste(adaptive.resize((300, 300), Image.LANCZOS), (380, 40))
        rs = round_icon.resize((300, 300), Image.LANCZOS)
        sheet.paste(rs, (720, 40), rs)
        y = 400
        for shape in ("circle", "squircle", "rounded"):
            x = 40
            for n in sizes:
                ic = masked(view, shape, n)
                sheet.paste(ic, (x, y + (192 - n) // 2), ic); x += n + 60
            y += 230
        sheet.convert("RGB").save(a.preview)
    print("app icon ->", OUT)

if __name__ == "__main__":
    main()

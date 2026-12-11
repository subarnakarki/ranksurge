"""Status effect icons for the battle HUD: one round badge per effect.

Each badge has the effect's own colour and symbol, plus a corner arrow: green and up for a buff, red and down
for a debuff. Writes unity/Assets/Resources/Art/status-<id>.png (128 px).

    python3 tools/portraits/status_icons.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

OUT = os.environ.get("PORTRAIT_OUT") or os.path.join(os.path.dirname(__file__), "..", "..", "unity", "Assets", "Resources", "Art")
S = 128
SS = 4  # supersampling
N = S * SS


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def sc(pts):
    return [(x * SS, y * SS) for x, y in pts]


def badge(color):
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    glow = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([10 * SS, 10 * SS, (S - 10) * SS, (S - 10) * SS], fill=color[:3] + (160,))
    img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(6 * SS)))
    d = ImageDraw.Draw(img)
    d.ellipse([10 * SS, 10 * SS, (S - 10) * SS, (S - 10) * SS], fill=(18, 16, 24, 255))
    # inner gradient toward the effect colour
    for k in range(30):
        t = k / 29
        r = (S / 2 - 14) * (1 - t * 0.55)
        c = tuple(int(18 + (color[i] - 18) * 0.35 * t) for i in range(3)) + (255,)
        d.ellipse([(S / 2 - r) * SS, (S / 2 - r + 6) * SS, (S / 2 + r) * SS, (S / 2 + r + 6) * SS], fill=c)
    d.ellipse([10 * SS, 10 * SS, (S - 10) * SS, (S - 10) * SS], outline=color, width=6 * SS)
    return img, d


def corner_arrow(img, up):
    d = ImageDraw.Draw(img)
    col = hexc("#4ADE80") if up else hexc("#F87171")
    cx, cy, r = S - 30, S - 30, 19
    d.ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=(18, 16, 24, 255), outline=col, width=3 * SS)
    if up:
        pts = [(cx, cy - 11), (cx + 10, cy + 1), (cx + 4, cy + 1), (cx + 4, cy + 10), (cx - 4, cy + 10), (cx - 4, cy + 1), (cx - 10, cy + 1)]
    else:
        pts = [(cx, cy + 11), (cx + 10, cy - 1), (cx + 4, cy - 1), (cx + 4, cy - 10), (cx - 4, cy - 10), (cx - 4, cy - 1), (cx - 10, cy - 1)]
    d.polygon(sc(pts), fill=col)


def atk_up():
    col = hexc("#FCD34D")
    img, d = badge(col)
    # a sword pointing up
    d.polygon(sc([(64, 24), (72, 38), (72, 80), (56, 80), (56, 38)]), fill=(245, 245, 250, 255))
    d.polygon(sc([(64, 24), (72, 38), (72, 80), (64, 80)]), fill=(200, 205, 215, 255))
    d.rectangle(sc([(44, 80), (84, 88)]), fill=col)
    d.rectangle(sc([(60, 88), (68, 104)]), fill=(120, 72, 40, 255))
    d.ellipse(sc([(58, 102), (70, 112)]), fill=col)
    corner_arrow(img, True)
    return img


def def_down():
    col = hexc("#C4B5FD")
    img, d = badge(col)
    shield = [(64, 26), (94, 36), (92, 66), (64, 102), (36, 66), (34, 36)]
    d.polygon(sc(shield), fill=(150, 140, 200, 255))
    d.polygon(sc([(64, 26), (94, 36), (92, 66), (64, 102)]), fill=(118, 106, 176, 255))
    # the crack
    d.line(sc([(62, 30), (70, 50), (58, 62), (70, 78), (62, 98)]), fill=(18, 16, 24, 255), width=5 * SS, joint="curve")
    corner_arrow(img, False)
    return img


def burn():
    col = hexc("#FB923C")
    img, d = badge(col)

    def flame(cx, base, h, w, fill):
        # a teardrop: a round bottom of radius w and a point h above the base
        cy = base - w
        pts = [(cx, base - h)]
        for k in range(41):
            a = math.radians(-35 + k / 40 * 250)
            pts.append((cx + math.cos(a) * w, cy + math.sin(a) * w))
        d.polygon(sc(pts), fill=fill)

    flame(64, 100, 78, 26, (234, 88, 12, 255))
    flame(64, 100, 58, 17, (251, 191, 36, 255))
    flame(64, 100, 36, 9, (254, 243, 199, 255))
    corner_arrow(img, False)
    return img


def stun():
    col = hexc("#93C5FD")
    img, d = badge(col)
    # a spiral
    pts = []
    for k in range(200):
        t = k / 199
        a = t * 4.2 * math.pi
        r = 4 + 26 * t
        pts.append((64 + math.cos(a) * r, 62 + math.sin(a) * r * 0.9))
    d.line(sc(pts), fill=(224, 242, 254, 255), width=6 * SS, joint="curve")
    # little stars circling
    for (x, y, s) in [(36, 34, 8), (92, 40, 6), (90, 90, 7)]:
        d.polygon(sc([(x, y - s), (x + s * 0.3, y - s * 0.3), (x + s, y), (x + s * 0.3, y + s * 0.3),
                      (x, y + s), (x - s * 0.3, y + s * 0.3), (x - s, y), (x - s * 0.3, y - s * 0.3)]), fill=(253, 224, 71, 255))
    corner_arrow(img, False)
    return img


ICONS = {"atkup": atk_up, "defdown": def_down, "burn": burn, "stun": stun}


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, fn in ICONS.items():
        fn().resize((S, S), Image.LANCZOS).save(os.path.join(OUT, f"status-{name}.png"), optimize=True)
        print("wrote", name)


if __name__ == "__main__":
    main()

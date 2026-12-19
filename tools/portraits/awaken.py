"""Awakened looks: a gold version of every hunter's portrait, worn at 6 stars.

NOTE (2026-12-18, one-image convention — plans/2026-12-18-fullbody-portraits-one-image.md): the game no
longer ships baked -awakened-cutin.png / -awakened-round.png files; Art.cs applies this same finish (warm
grade, rays, sparkles, gold frame and ring) to the one source portrait at runtime. This tool stays as the
reference implementation.

Hunters drawn by render.py are drawn again with a gold aura, then every portrait (drawn or painted) gets the same
finish: gold rays, a gold frame, sparkles and a warm grade. Writes <id>-awakened-cutin.png and -round.png.

    python3 tools/portraits/awaken.py            # every hunter with a portrait
    python3 tools/portraits/awaken.py haru sera  # just these
"""
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
import render  # noqa: E402
from personas import PERSONAS  # noqa: E402

OUT = render.OUT
GOLD = (245, 184, 61)
PALE = (255, 236, 170)
PAINTED_LIST = os.path.join(os.path.dirname(__file__), "..", "art", "painted.txt")


def painted_ids():
    """Hunters with painted portraits (tools/art/painted.txt): their gold look is built from the painting."""
    if not os.path.exists(PAINTED_LIST):
        return ["sera", "mina", "doha"]
    return [l.strip() for l in open(PAINTED_LIST, encoding="utf-8") if l.strip() and not l.startswith("#")]


PAINTED = painted_ids()


def rays(w, h, seed, strength=1.0):
    """Soft gold rays fanning out from behind the head."""
    lay = Image.new("RGBA", (w, h), GOLD + (0,))
    a = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(a)
    cx, cy = w / 2, h * 0.40
    rnd = random.Random(seed)
    n = 22
    for k in range(n):
        ang = (k + rnd.uniform(-0.2, 0.2)) / n * 2 * math.pi
        width = rnd.uniform(0.04, 0.09)
        far = max(w, h) * 1.2
        pts = [(cx, cy),
               (cx + math.cos(ang - width) * far, cy + math.sin(ang - width) * far),
               (cx + math.cos(ang + width) * far, cy + math.sin(ang + width) * far)]
        d.polygon(pts, fill=min(255, int(rnd.randint(70, 150) * strength)))
    a = a.filter(ImageFilter.GaussianBlur(10))
    # fade the rays out over the face and the middle of the figure so they read as behind it
    keep = Image.new("L", (w, h), 0)
    kd = ImageDraw.Draw(keep)
    for r in range(40, 0, -1):
        t = r / 40
        kd.ellipse([cx - w * 0.62 * t, cy - h * 0.48 * t, cx + w * 0.62 * t, cy + h * 0.58 * t], fill=int(255 * (1 - t) ** 0.7))
    a = ImageChops.subtract(a, keep)
    lay.putalpha(a)
    return lay


def sparkle(d, x, y, s, alpha):
    pts = [(x, y - s), (x + s * 0.22, y - s * 0.22), (x + s, y), (x + s * 0.22, y + s * 0.22),
           (x, y + s), (x - s * 0.22, y + s * 0.22), (x - s, y), (x - s * 0.22, y - s * 0.22)]
    d.polygon(pts, fill=PALE + (alpha,))


def sparkles(w, h, seed):
    lay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    rnd = random.Random(seed + "-spark")
    placed = 0
    while placed < 34:
        x, y = rnd.uniform(20, w - 20), rnd.uniform(20, h - 20)
        # keep the face clear
        if abs(x - w / 2) < w * 0.26 and h * 0.18 < y < h * 0.62:
            continue
        sparkle(d, x, y, rnd.uniform(5, 16), rnd.randint(140, 255))
        placed += 1
    glow = lay.filter(ImageFilter.GaussianBlur(6))
    return Image.alpha_composite(glow, lay)


def frame(w, h):
    lay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    d.rounded_rectangle([6, 6, w - 7, h - 7], radius=14, outline=GOLD + (255,), width=7)
    d.rounded_rectangle([20, 20, w - 21, h - 21], radius=10, outline=PALE + (150,), width=2)
    for (x, y) in [(20, 20), (w - 21, 20), (20, h - 21), (w - 21, h - 21)]:
        s = 22
        d.polygon([(x, y - s), (x + s, y), (x, y + s), (x - s, y)], fill=GOLD + (255,))
        d.polygon([(x, y - s / 2), (x + s / 2, y), (x, y + s / 2), (x - s / 2, y)], fill=PALE + (255,))
    glow = lay.filter(ImageFilter.GaussianBlur(5))
    return Image.alpha_composite(glow, lay)


def finish(base, seed, painted=False):
    """Gold rays, warm grade, sparkles and frame over a finished cut-in."""
    img = base.convert("RGBA")
    w, h = img.size
    alpha = img.getchannel("A")
    rgb = img.convert("RGB")
    # warm grade: lift the highlights toward gold and add a touch of contrast
    warm = Image.blend(rgb, Image.new("RGB", (w, h), GOLD), 0.16 if painted else 0.10)
    warm = ImageEnhance.Contrast(warm).enhance(1.08)
    r = rays(w, h, seed, 1.7 if painted else 1.0)
    screen_src = Image.new("RGB", (w, h), (0, 0, 0))
    screen_src.paste(r.convert("RGB"), (0, 0), r.getchannel("A"))
    lit = ImageChops.screen(warm, screen_src)
    out = lit.convert("RGBA")
    out = Image.alpha_composite(out, sparkles(w, h, seed))
    fr = frame(w, h)
    out = Image.alpha_composite(out, fr)
    # painted art fades out at its edges; keep the frame solid all the same
    out.putalpha(ImageChops.lighter(alpha, fr.getchannel("A")))
    return out


def round_ring(rnd_img):
    """Awakened round icon for a painted hunter: warm grade and a gold ring on their own round art."""
    img = rnd_img.convert("RGBA")
    w, h = img.size
    a = img.getchannel("A")
    warm = Image.blend(img.convert("RGB"), Image.new("RGB", (w, h), GOLD), 0.12)
    out = ImageEnhance.Contrast(warm).enhance(1.08).convert("RGBA")
    ring = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(ring)
    d.ellipse([4, 4, w - 5, h - 5], outline=GOLD + (255,), width=8)
    d.ellipse([14, 14, w - 15, h - 15], outline=PALE + (160,), width=2)
    out = Image.alpha_composite(out, Image.alpha_composite(ring.filter(ImageFilter.GaussianBlur(3)), ring))
    out.putalpha(a)
    return out


def drawn_awakened(p):
    """Re-draws a drawn hunter with a gold aura and trim, keeping their own colours elsewhere."""
    q = dict(p)
    q["glow"] = "#F5B83D"
    q["trim"] = "#FDE68A"
    return render.render(q)


def main(ids):
    by_id = {p["id"]: p for p in PERSONAS if p["id"] not in PAINTED}
    todo = ids or (list(by_id) + PAINTED)
    for hid in todo:
        if hid in by_id:
            base = drawn_awakened(by_id[hid])
        else:
            path = os.path.join(OUT, hid + "-cutin.png")
            if not os.path.exists(path):
                print("skip", hid, "(no portrait)")
                continue
            base = Image.open(path).convert("RGBA")
        cut = finish(base, hid, painted=hid not in by_id)
        cut.save(os.path.join(OUT, hid + "-awakened-cutin.png"), optimize=True)
        # drawn hunters crop their round icon from the awakened cut-in; painted ones keep their own round art
        icon = round_ring(render.round_icon(cut) if hid in by_id else Image.open(os.path.join(OUT, hid + "-round.png")))
        icon.save(os.path.join(OUT, hid + "-awakened-round.png"), optimize=True)
        print("wrote", hid)


if __name__ == "__main__":
    main(sys.argv[1:])

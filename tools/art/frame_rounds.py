"""Frames every hunter's round card portrait the same way (plans/art/style.md, Card framing).

NOTE (2026-12-18, one-image convention — plans/2026-12-18-fullbody-portraits-one-image.md): the game no
longer ships baked -round.png / -awakened-round.png files; Art.cs derives the rounds at runtime from the
one source portrait using this same framing math and the table ported from framing.json. This tool stays
as the framing reference and check-sheet generator; framing.json remains the measurement record — keep
Art.cs's _framing table in sync when measurements change.

    python3 tools/art/frame_rounds.py                # rewrite every hunter in framing.json
    python3 tools/art/frame_rounds.py teo kai        # just these
    python3 tools/art/frame_rounds.py --sheet out.png [--k 0.18]   # contact sheet only, writes nothing else

framing.json holds each hunter's eye midpoint and chin in the source image (the painted cut-in unless "src" names
another file). The circle is scaled so the eye-to-chin distance is K of its width, the same for everyone, and placed
so the eyes sit EYE_Y from the top. A crop that needs more image than the source has is reported, since cropping
alone cannot frame it; the edge is filled from the nearest pixels so the game still has a round to show.
Writes <id>-round.png and the gold <id>-awakened-round.png when that look exists.
"""
import argparse
import json
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageOps

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
ART = os.path.join(ROOT, "unity", "Assets", "Resources", "Art")
FRAMING = os.path.join(HERE, "framing.json")
ROUND = 256
EYE_Y = 0.35   # eyes 35% from the top of the circle
K = 0.18       # eye-to-chin distance as a share of the circle's width

sys.path.insert(0, os.path.join(ROOT, "tools", "portraits"))


def load():
    data = json.load(open(FRAMING, encoding="utf-8"))
    return {k: v for k, v in data.items() if not k.startswith("_")}


def source(hid, f):
    return Image.open(os.path.join(ROOT, f["src"]) if f.get("src") else os.path.join(ART, hid + "-cutin.png")).convert("RGBA")


def box(f, k=K):
    """The crop square (left, top, side) in source pixels."""
    ex, ey = f["eyes"]
    side = (f["chin"] - ey) / k
    cx = ex + f.get("dx", 0) * side
    top = ey - EYE_Y * side + f.get("dy", 0) * side
    return cx - side / 2, top, side


def frame(hid, f, k=K):
    """(round image, how far the crop runs past the source as a share of the circle; 0 when it fits)."""
    img = source(hid, f)
    left, top, side = box(f, k)
    over = max(0, -left, -top, left + side - img.width, top + side - img.height) / side
    pad = int(side) + 2
    big = clamp_extend(img, pad)  # past the edges, the nearest pixels
    l, t = round(left + pad), round(top + pad)
    crop = big.crop((l, t, l + round(side), t + round(side))).resize((ROUND * 2, ROUND * 2), Image.LANCZOS)
    m = Image.new("L", crop.size, 0)
    ImageDraw.Draw(m).ellipse([2, 2, crop.width - 3, crop.height - 3], fill=255)
    crop.putalpha(ImageChops.multiply(crop.getchannel("A"), m))
    return crop.resize((ROUND, ROUND), Image.LANCZOS), over


def clamp_extend(img, pad):
    """The image on a bigger canvas, its outermost rows and columns stretched out to fill the margin."""
    w, h = img.size
    out = Image.new("RGBA", (w + 2 * pad, h + 2 * pad))
    out.paste(img, (pad, pad))
    out.paste(img.crop((0, 0, 1, h)).resize((pad, h)), (0, pad))
    out.paste(img.crop((w - 1, 0, w, h)).resize((pad, h)), (pad + w, pad))
    out.paste(out.crop((0, pad, w + 2 * pad, pad + 1)).resize((w + 2 * pad, pad)), (0, 0))
    out.paste(out.crop((0, pad + h - 1, w + 2 * pad, pad + h)).resize((w + 2 * pad, pad)), (0, pad + h))
    return out


def sheet(rounds, path, label=True):
    """The rounds in a roster-like grid with the eye line marked, to check they match."""
    S, cols = 180, 6
    rows = (len(rounds) + cols - 1) // cols
    out = Image.new("RGB", (cols * S, rows * (S + 22)), (24, 22, 30))
    d = ImageDraw.Draw(out)
    for i, (hid, im) in enumerate(rounds):
        x, y = (i % cols) * S, (i // cols) * (S + 22)
        r = im.resize((S - 8, S - 8), Image.LANCZOS)
        out.paste(r, (x + 4, y + 4), r)
        if label:
            d.line([(x + 4, y + 4 + round((S - 8) * EYE_Y)), (x + S - 4, y + 4 + round((S - 8) * EYE_Y))], fill=(255, 70, 70))
            d.text((x + 6, y + S + 4), hid, fill=(230, 230, 230))
    out.save(path)


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("ids", nargs="*")
    ap.add_argument("--sheet", help="write a contact sheet here instead of the rounds")
    ap.add_argument("--k", type=float, default=K)
    a = ap.parse_args(argv)
    data = load()
    ids = a.ids or list(data)
    rounds, short = [], []
    for hid in ids:
        im, over = frame(hid, data[hid], a.k)
        rounds.append((hid, im))
        if over > 0.005:
            short.append((hid, over))
    if a.sheet:
        sheet(rounds, a.sheet)
    else:
        from awaken import round_ring
        for hid, im in rounds:
            im.save(os.path.join(ART, hid + "-round.png"), optimize=True)
            if os.path.exists(os.path.join(ART, hid + "-awakened-round.png")):
                round_ring(im).save(os.path.join(ART, hid + "-awakened-round.png"), optimize=True)
            print("wrote", hid)
    for hid, over in short:
        print(f"short: {hid} needs {over:.0%} more image than the source has at the edge")


if __name__ == "__main__":
    main(sys.argv[1:])

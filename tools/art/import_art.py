"""Brings a finished painting into the game at the sizes and names the game looks for.

NOTE (2026-12-18, one-image convention — plans/2026-12-18-fullbody-portraits-one-image.md): a hunter needs
exactly ONE imported image, the full-length <id>-cutin.png. Round portraits and the awakened look are
derived at runtime in Art.cs; do not import or commit -round or -awakened files.

    python3 tools/art/import_art.py hunter toma art/toma.png [--face 0.5,0.24,0.42]
    python3 tools/art/import_art.py monster ant art/ant.png         # flat background is cut away
    python3 tools/art/import_art.py boss ant art/hive-knight.png    # flat background is cut away
    python3 tools/art/import_art.py boss-cutin ant art/hive-knight-scene.png
    python3 tools/art/import_art.py portrait veyra art/veyra.png
    python3 tools/art/import_art.py backdrop harbor-7-2 art/backdrop-harbor-7-2.png   # district harbor-7, stage 2
    python3 tools/art/import_art.py map harbor-7 art/map-harbor-7.png                 # 'kaelport' is the world map

What each kind writes to unity/Assets/Resources/Art:
    hunter      <id>-cutin.png (765 wide, 4:5, head kept in frame) and <id>-round.png (256, round face crop), then
                adds the id to tools/art/painted.txt and builds the gold awakened look with tools/portraits/awaken.py
    monster     monster-<id>.png (420 tall, transparent) and monster-<id>-round.png
    boss        <id>-boss.png (560 tall, transparent) and <id>-boss-round.png
    boss-cutin  <id>-boss-cutin.png (765 wide, 4:5, keeps its scene)
    portrait    <id>-cutin.png (765 wide, 4:5) for a story character with no card
    backdrop    Backdrops/backdrop-<district id>-<stage>.jpg (1152x2048, cover crop); stage 1-4, 4 is the boss
    map         Maps/map-<district id or kaelport>.jpg (1152x2048, cover crop); breach node and pin spots live
                in MapScreen.cs and WorldMapScreen.cs as fractions of the image

--face x,y,size moves the round crop: the centre as fractions of the cut-in's width and height, and the square's
side as a fraction of its width. --dry prints what would be written.
Every painting must be original work the game may use commercially; note its source in plans/art/sources.md.
"""
import argparse
import os
import subprocess
import sys
from collections import deque

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.environ.get("PORTRAIT_OUT") or os.path.join(ROOT, "unity", "Assets", "Resources", "Art")
PAINTED = os.path.join(HERE, "painted.txt")

CUT_W, CUT_H = 765, 956          # 4:5, the shape of the painted cut-ins already in the game
ROUND = 256
FACE = {"hunter": (0.5, 0.24, 0.42), "portrait": (0.5, 0.24, 0.42), "monster": (0.5, 0.3, 0.62), "boss": (0.5, 0.28, 0.56)}


def cover(img, w, h, anchor_y=0.0):
    """Scales the image to cover w x h and crops; anchor_y 0 keeps the top (the head), 0.5 the middle."""
    s = max(w / img.width, h / img.height)
    big = img.resize((max(w, round(img.width * s)), max(h, round(img.height * s))), Image.LANCZOS)
    x = (big.width - w) // 2
    y = round((big.height - h) * anchor_y)
    return big.crop((x, y, x + w, y + h))


def round_crop(img, face):
    """A round icon: a square around (x, y) with side size * width, circle-masked like the painted rounds."""
    fx, fy, fs = face
    side = max(8, round(fs * img.width))
    cx, cy = fx * img.width, fy * img.height
    box = [round(cx - side / 2), round(cy - side / 2)]
    box = [min(max(0, box[0]), max(0, img.width - side)), min(max(0, box[1]), max(0, img.height - side))]
    crop = img.convert("RGBA").crop((box[0], box[1], box[0] + side, box[1] + side)).resize((ROUND * 2, ROUND * 2), Image.LANCZOS)
    m = Image.new("L", crop.size, 0)
    ImageDraw.Draw(m).ellipse([2, 2, crop.width - 3, crop.height - 3], fill=255)
    crop.putalpha(ImageChops.multiply(crop.getchannel("A"), m))
    return crop.resize((ROUND, ROUND), Image.LANCZOS)


def cut_background(img, tolerance=38, holes=0):
    """Makes a flat background transparent: the colour at the corners, flood-filled in from the edges so the same
    colour inside the creature stays. Softens the edge and pulls the background tint out of edge pixels.
    holes > 0 also clears enclosed patches of background colour at least that many pixels big (a gap inside a halo
    or under an arm). Leave it at 0 for grey creatures, whose own body would match."""
    rgb = np.asarray(img.convert("RGB")).astype(np.int32)
    h, w, _ = rgb.shape
    corners = np.array([rgb[0, 0], rgb[0, w - 1], rgb[h - 1, 0], rgb[h - 1, w - 1]])
    bg = np.median(corners, axis=0)
    near = np.sqrt(((rgb - bg) ** 2).sum(axis=2)) < tolerance
    seen = np.zeros((h, w), bool)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if near[y, x] and not seen[y, x]:
                seen[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if near[y, x] and not seen[y, x]:
                seen[y, x] = True
                q.append((y, x))
    while q:
        y, x = q.popleft()
        for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
            if 0 <= ny < h and 0 <= nx < w and near[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True
                q.append((ny, nx))
    if holes:
        done = seen.copy()
        for sy, sx in zip(*np.nonzero(near & ~seen)):
            if done[sy, sx]:
                continue
            patch, q = [(sy, sx)], deque([(sy, sx)])
            done[sy, sx] = True
            while q:
                y, x = q.popleft()
                for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                    if 0 <= ny < h and 0 <= nx < w and near[ny, nx] and not done[ny, nx]:
                        done[ny, nx] = True
                        q.append((ny, nx))
                        patch.append((ny, nx))
            if len(patch) >= holes:
                ys, xs = zip(*patch)
                seen[list(ys), list(xs)] = True
    alpha = Image.fromarray(np.where(seen, 0, 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.2))
    a = np.asarray(alpha).astype(np.float32) / 255
    # despill: in half-transparent edge pixels, take out the share of the background colour
    f = np.clip(a, 0.05, 1)[..., None]
    clean = np.clip((rgb - bg * (1 - f)) / f, 0, 255)
    out = np.dstack([np.where(a[..., None] < 1, clean, rgb), (a * 255)]).astype(np.uint8)
    res = Image.fromarray(out, "RGBA")
    box = res.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    return res.crop(box) if box else res


def fit_height(img, h):
    s = h / img.height
    return img.resize((max(1, round(img.width * s)), h), Image.LANCZOS)


def mark_painted(hid):
    lines = open(PAINTED, encoding="utf-8").read().splitlines() if os.path.exists(PAINTED) else []
    if hid not in [l.strip() for l in lines if not l.startswith("#")]:
        lines.append(hid)
        open(PAINTED, "w", encoding="utf-8").write("\n".join(lines) + "\n")


def build(kind, ident, src, face=None, holes=0, tolerance=38):
    """Returns {file name: image} for one painting."""
    img = Image.open(src)
    img.load()
    face = face or FACE.get(kind)
    if kind in ("hunter", "portrait", "boss-cutin"):
        cut = cover(img.convert("RGBA"), CUT_W, CUT_H, 0.0)
        name = ident + ("-boss-cutin" if kind == "boss-cutin" else "-cutin")
        files = {name + ".png": cut}
        if kind == "hunter":
            files[ident + "-round.png"] = round_crop(cut, face)
            print("note: add " + ident + "'s eyes and chin to tools/art/framing.json and run tools/art/frame_rounds.py "
                  "so the round card matches the others (plans/art/style.md, Card framing)")
        return files
    if kind in ("monster", "boss"):
        body = fit_height(cut_background(img, tolerance=tolerance, holes=holes), 420 if kind == "monster" else 560)
        base = ("monster-" + ident) if kind == "monster" else (ident + "-boss")
        sq = Image.new("RGBA", (max(body.size), max(body.size)), (0, 0, 0, 0))
        sq.paste(body, ((sq.width - body.width) // 2, 0))  # onto a clear canvas: keep the cut-out's own edge alpha
        return {base + ".png": body, base + "-round.png": round_crop(sq, face)}
    if kind == "backdrop":
        return {"Backdrops/backdrop-" + ident + ".jpg": cover(img.convert("RGB"), 1152, 2048, 0.5)}
    if kind == "map":
        return {"Maps/map-" + ident + ".jpg": cover(img.convert("RGB"), 1152, 2048, 0.5)}
    raise SystemExit("unknown kind " + kind)


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("kind", choices=["hunter", "monster", "boss", "boss-cutin", "portrait", "backdrop", "map"])
    ap.add_argument("id")
    ap.add_argument("src")
    ap.add_argument("--face", help="x,y,size for the round crop")
    ap.add_argument("--holes", type=int, default=0, help="monster/boss: also clear enclosed background patches this many pixels or bigger")
    ap.add_argument("--tolerance", type=int, default=38, help="monster/boss: how far from the background colour still counts as background (60 also takes a soft ground shadow)")
    ap.add_argument("--dry", action="store_true")
    a = ap.parse_args(argv)
    face = tuple(float(v) for v in a.face.split(",")) if a.face else None
    files = build(a.kind, a.id, a.src, face, a.holes, a.tolerance)
    for name, im in files.items():
        path = os.path.join(OUT, name)
        print(("would write " if a.dry else "wrote ") + name, im.size)
        if not a.dry:
            os.makedirs(os.path.dirname(path), exist_ok=True)
            if name.endswith(".jpg"):
                im.save(path, quality=88, optimize=True)
            else:
                im.save(path, optimize=True)
    if a.kind == "hunter" and not a.dry:
        mark_painted(a.id)
        subprocess.run([sys.executable, os.path.join(ROOT, "tools", "portraits", "awaken.py"), a.id], check=True)


if __name__ == "__main__":
    main(sys.argv[1:])

#!/usr/bin/env python3
"""Puts new battle backdrops into the game and checks them against the old ones. Needs Pillow.

  python backdrops.py install <pictures dir> [name ...] [--lift old-market-1=1.5]
      <pictures dir>/<name>.png becomes backdrop-<name>.jpg: 1152x2048, about the size of the old files.
      --lift brightens the floor (from the measured floor line down) by a gamma, for a floor that would swallow dark fighters.
  python backdrops.py sheet <out.jpg> <git ref> <name> ...
      Before (from the git ref) and after, side by side. Green ticks are the floor line in Art.cs, white ticks every fifth.
  python backdrops.py floor <git ref>
      Brightness of the floor behind the fighters, before and after (0 to 255: mean, and the darkest tenth).

Names are <district>-<1..4>, e.g. red-spire-3.
"""
import io, re, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
REL = "unity/Assets/Resources/Art/Backdrops/backdrop-{}.jpg"
SIZE = (1152, 2048)
FLOORS = {k: float(v) for k, v in re.findall(r'\["([a-z0-9-]+-[1-4])"\] = (0\.\d+)f',
          (ROOT / "unity/Assets/Ranksurge/Scripts/Game/Art.cs").read_text(encoding="utf-8"))}


def old(ref, name):
    data = subprocess.run(["git", "-C", str(ROOT), "show", f"{ref}:{REL.format(name)}"], check=True, capture_output=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGB")


def new(name):
    return Image.open(ROOT / REL.format(name)).convert("RGB")


def lift(im, name, gamma):
    """Brightens from the floor line down, easing in over a short band so no edge shows."""
    w, h = im.size
    y = FLOORS[name] * h
    band = h * 0.05
    mask = Image.new("L", (1, h))
    mask.putdata([int(255 * min(1, max(0, (r - y + band) / band))) for r in range(h)])
    bright = im.point([round(255 * (v / 255) ** (1 / gamma)) for v in range(256)] * 3)
    return Image.composite(bright, im, mask.resize((w, h)))


def install(args):
    lifts, names = {}, []
    src, rest = Path(args[0]), args[1:]
    while rest:
        a = rest.pop(0)
        if a == "--lift":
            k, v = rest.pop(0).split("=")
            lifts[k] = float(v)
        else:
            names.append(a)
    for name in names or sorted(p.stem for p in src.glob("*.png") if p.stem in FLOORS):
        im = Image.open(src / f"{name}.png").convert("RGB")
        # Cut to 9:16 first, never stretched.
        w, h = im.size
        cw, ch = min(w, h * 9 / 16), min(h, w * 16 / 9)
        box = ((w - cw) / 2, (h - ch) / 2, (w + cw) / 2, (h + ch) / 2)
        im = im.resize(SIZE, Image.LANCZOS, box=box)
        if name in lifts:
            im = lift(im, name, lifts[name])
        out = ROOT / REL.format(name)
        for q in range(90, 69, -2):
            im.save(out, quality=q, optimize=True, progressive=False)
            if out.stat().st_size <= 640_000:
                break
        print(name, im.size, f"{out.stat().st_size // 1000} kB, quality {q}")


def sheet(out, ref, *names):
    w, h, cols = 300, 533, 8
    rows = -(-len(names) * 2 // cols)
    s = Image.new("RGB", (cols * w, rows * (h + 22)), "black")
    for i, name in enumerate(names):
        for j, im in enumerate((old(ref, name), new(name))):
            im = im.resize((w - 4, h))
            d = ImageDraw.Draw(im)
            for f in (.2, .4, .6, .8):
                d.line([(0, f * h), (8, f * h)], fill="white")
            y = FLOORS[name] * h
            d.line([(0, y), (18, y)], fill="lime", width=2)
            d.line([(w - 22, y), (w, y)], fill="lime", width=2)
            k = 2 * i + j
            at = (k % cols * w, k // cols * (h + 22))
            s.paste(im, (at[0], at[1] + 22))
            ImageDraw.Draw(s).text((at[0] + 6, at[1] + 5), f"{name} {'after' if j else 'before'}", fill="white")
    s.save(out, quality=82, optimize=True)
    print(out, s.size)


def floor(ref):
    for name in FLOORS:
        row = []
        for im in (old(ref, name), new(name)):
            g = im.convert("L").resize((288, 512))
            top = int(FLOORS[name] * 512)
            v = sorted(g.crop((20, top, 268, min(512, top + 110))).tobytes())
            row.append(f"{sum(v) / len(v):4.0f} {v[len(v) // 10]:3d}")
        print(f"{name:14} before {row[0]}   after {row[1]}")


if __name__ == "__main__":
    a = sys.argv[1:]
    if len(a) >= 2 and a[0] == "install":
        install(a[1:])
    elif len(a) >= 4 and a[0] == "sheet":
        sheet(*a[1:])
    elif len(a) == 2 and a[0] == "floor":
        floor(a[1])
    else:
        sys.exit(__doc__)

#!/usr/bin/env python3
"""Puts new route maps, the loading banner and the key art into the game and checks the maps' painted rings against the
tap spots in MapScreen.cs and WorldMapScreen.cs. Needs Pillow and numpy.

  python map-art.py install <pictures dir> <git ref> [name ...]
      <pictures dir>/<name>.png replaces the picture of that name, at the size, format and about the file size of the
      one in the game at the git ref. Names: map-<district>, map-kaelport, loading-banner, kai-key.
      A redrawn map comes back a little taller or shorter than the old one, so its rings slide off the tap spots further down:
      that is measured at the spots and taken out again. The few rows this can leave empty at the bottom are mirrored.
  python map-art.py spots <git ref> [map ...]
      How far each painted ring is from its tap spot, before (at the git ref) and after, in pixels of the 1152-wide map
      (the game draws it 1080 units wide), and how far the painting moved around the spot.
  python map-art.py sheet <out.jpg> <git ref> <name> ... [--spots] [--width 480]
      Before and after, side by side; --spots adds a third copy with the tap spots marked.
"""
import io, re, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ART = "unity/Assets/Resources/Art/"
SCREENS = ROOT / "unity/Assets/Ranksurge/Scripts/Game"


def rel(name):
    return ART + (f"Maps/{name}.jpg" if name.startswith("map-") else "loading-banner.png" if name == "loading-banner" else f"{name}.jpg")


def old(ref, name):
    data = subprocess.run(["git", "-C", str(ROOT), "show", f"{ref}:{rel(name)}"], check=True, capture_output=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGB")


def new(name):
    return Image.open(ROOT / rel(name)).convert("RGB")


def spots():
    vec = re.compile(r"new Vector2\((0?\.\d+)f, (0?\.\d+)f\)")
    points = lambda text: [(float(x), float(y)) for x, y in vec.findall(text)]
    text = (SCREENS / "MapScreen.cs").read_text(encoding="utf-8")
    out = {"map-" + k: points(v) for k, v in re.findall(r'\["([a-z0-9-]+)"\] = new\[\] \{(.*?)\}', text, re.S)}
    text = (SCREENS / "WorldMapScreen.cs").read_text(encoding="utf-8")
    out["map-kaelport"] = points(re.search(r"Pins\s*=.*?;", text, re.S).group(0))
    return out


def install(folder, ref, *names):
    table = spots()
    for name in names or sorted(p.stem for p in Path(folder).glob("*.png") if (ROOT / rel(p.stem)).exists()):
        to, was = ROOT / rel(name), old(ref, name)
        size = was.size
        limit = 1.05 * int(subprocess.run(["git", "-C", str(ROOT), "cat-file", "-s", f"{ref}:{rel(name)}"], check=True, capture_output=True).stdout)
        im = Image.open(Path(folder) / f"{name}.png").convert("RGB")
        # Cut to the shape first.
        w, h = im.size
        cw, ch = min(w, h * size[0] / size[1]), min(h, w * size[1] / size[0])
        x, y = (w - cw) / 2, (h - ch) / 2
        cut = im.resize(size, Image.LANCZOS, box=(x, y, x + cw, y + ch))
        taller = 0
        if name in table:
            ys = [s[1] * size[1] for s in table[name]]
            taller = sum(v * moved(was, cut, s)[2] for v, s in zip(ys, table[name])) / sum(v * v for v in ys)
            more = Image.new("RGB", (w, h + 40))
            more.paste(im)
            more.paste(im.crop((0, h - 40, w, h)).transpose(Image.Transpose.FLIP_TOP_BOTTOM), (0, h))
            cut = more.resize(size, Image.LANCZOS, box=(x, y, x + cw, min(y + ch * (1 + taller), h + 40)))
        q = 94
        if to.suffix == ".png":
            cut.save(to, optimize=True)
        else:
            for q in range(94, 69, -2):
                cut.save(to, quality=q, optimize=True, progressive=False)
                if to.stat().st_size <= limit:
                    break
        print(name, size, f"{to.stat().st_size // 1000} kB", "" if to.suffix == ".png" else f"quality {q}", f"height corrected by {-taller:.2%}" if taller else "")


def ring(im, spot, reach=34):
    """Centre of the painted ring nearest a spot: the ellipse whose rim is brightest against what lies just outside it."""
    g = np.asarray(im, np.float32).max(axis=2)
    x0, y0 = spot[0] * im.width, spot[1] * im.height
    t = np.linspace(0, 2 * np.pi, 48, endpoint=False)
    cos, sin = np.cos(t), np.sin(t)
    dx, dy = np.meshgrid(np.arange(-reach, reach + 1, 2), np.arange(-reach, reach + 1, 2))
    best = (-1e9, 0, 0)
    for a in range(24, 80, 4):
        for k in (.42, .5, .58, .66, .8, 1, 1.2, 1.35):
            if a * k > 72:
                continue

            def rim(s):
                x = np.clip(x0 + dx[..., None] + a * s * cos, 0, im.width - 1).astype(int)
                y = np.clip(y0 + dy[..., None] + a * k * s * sin, 0, im.height - 1).astype(int)
                return g[y, x]
            score = np.minimum(rim(1) - rim(1.3), 90).mean(axis=2)
            i = np.unravel_index(score.argmax(), score.shape)
            if score[i] > best[0]:
                best = (score[i], dx[i], dy[i])
    return int(best[1]), int(best[2])


def moved(a, b, spot, half=110, reach=24):
    """How far the painting around a spot moved: the shift that lines its edges up best."""
    def edges(im):
        gy, gx = np.gradient(np.asarray(im.convert("L"), np.float32))
        return np.minimum(np.hypot(gx, gy), 40)
    x, y = int(spot[0] * a.width), int(spot[1] * a.height)
    x, y = min(max(x, half + reach), a.width - half - reach), min(max(y, half + reach), a.height - half - reach)
    far = half + reach
    ea, eb = edges(a.crop((x - half, y - half, x + half, y + half))), edges(b.crop((x - far, y - far, x + far, y + far)))
    ea = (ea - ea.mean()) / ea.std()
    best = (-9, 0, 0)
    for j in range(2 * reach + 1):
        for i in range(2 * reach + 1):
            p = eb[j:j + 2 * half, i:i + 2 * half]
            c = float((ea * (p - p.mean())).mean() / p.std())
            if c > best[0]:
                best = (c, i - reach, j - reach)
    return best


def measure(ref, *names):
    table = spots()
    for name in names or table:
        a, b = old(ref, name), new(name)
        for n, s in enumerate(table[name], 1):
            p, q, m = ring(a, s), ring(b, s), moved(a, b, s)
            print(f"{name:15} {n}  before {p[0]:+3d},{p[1]:+3d} ({np.hypot(*p):4.1f})   after {q[0]:+3d},{q[1]:+3d} ({np.hypot(*q):4.1f})   painting moved {m[1]:+d},{m[2]:+d} (match {m[0]:.2f})")


def sheet(args):
    marks = "--spots" in args
    width = int(args[args.index("--width") + 1]) if "--width" in args else 480
    args = [a for i, a in enumerate(args) if not a.startswith("--") and (i == 0 or args[i - 1] != "--width")]
    out, ref, names = args[0], args[1], args[2:]
    table, made = spots(), []
    for name in names:
        made += [(f"{name} before", old(ref, name)), (f"{name} after", new(name))]
        if marks:
            im = new(name)
            d = ImageDraw.Draw(im)
            for n, (x, y) in enumerate(table[name], 1):
                x, y = x * im.width, y * im.height
                for w, c in ((9, "black"), (4, "magenta")):
                    d.line((x - 40, y, x + 40, y), fill=c, width=w)
                    d.line((x, y - 40, x, y + 40), fill=c, width=w)
                d.text((x + 46, y - 20), str(n), fill="white", font_size=40, stroke_width=4, stroke_fill="black")
            made.append((f"{name} after, tap spots", im))
    cols = (3 if marks else 2) * (2 if len(names) > 1 else 1)
    h = max(round(width * im.height / im.width) for _, im in made)
    s = Image.new("RGB", (cols * width, -(-len(made) // cols) * (h + 28)), "black")
    for k, (label, im) in enumerate(made):
        x, y = k % cols * width, k // cols * (h + 28)
        s.paste(im.resize((width - 4, round(width * im.height / im.width)), Image.LANCZOS), (x, y + 28))
        ImageDraw.Draw(s).text((x + 6, y + 6), label, fill="white", font_size=16)
    s.save(out, quality=84, optimize=True)
    print(out, s.size)


if __name__ == "__main__":
    a = sys.argv[1:]
    if len(a) >= 3 and a[0] == "install":
        install(*a[1:])
    elif len(a) >= 2 and a[0] == "spots":
        measure(*a[1:])
    elif len(a) >= 4 and a[0] == "sheet":
        sheet(a[1:])
    else:
        sys.exit(__doc__)

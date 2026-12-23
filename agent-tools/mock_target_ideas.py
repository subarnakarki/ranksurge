#!/usr/bin/env python3
"""Animates target-marker ideas over a real battle screenshot (painted previews, not in-engine captures).

Usage: mock_target_ideas.py <screenshot> <config.json> <out-dir>
Needs: pip install numpy pillow opencv-python-headless; uses mock_target_marker.py beside it.
Config, in screenshot pixels: ring [cx,cy,rx,ry] (drawn ring to take out), front [[x,y],...] (outline of whoever stands in
front of the target), body [[x,y],...] (the target), core [x,y] (its chest), over [x,y] (a spot above its head),
attacker [x,y] (the attacker's hand), crop [x0,y0,x1,y1]. Optional: ideas [name,...] (keys of IDEAS), scale (enlarges the crop
before painting), columns (of ideas.jpg), sparks [x0,y0,x1,y1] (a box where yellow hit sparks on the body are painted out).
Writes, per idea, <idea>.gif (one attack, looping) and <idea>.jpg (start, wind-up, hit); and ideas.jpg (all at wind-up).
"""
import json, sys
import cv2
import numpy as np
from PIL import Image
from mock_target_marker import body_mask, remove_ring, sheet

GOLD, PALE = np.array([255, 196, 92], np.float32), np.array([255, 236, 196], np.float32)
FRAMES, FPS, HIT = 40, 16, 0.62  # HIT: when the blow lands, as a share of the loop


def ease(t, a, b):
    x = np.clip((t - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


def line(shape, pts, width):
    a = np.zeros(shape[:2], np.uint8)
    cv2.polylines(a, [np.round(np.array(pts) * 16).astype(np.int32)], False, 255, width, cv2.LINE_AA, 4)
    return a.astype(np.float32) / 255


def light(im, a, tint, strength, blur=6):
    if a.max() <= 0 or strength <= 0:
        return im
    v = np.clip(a * strength + cv2.GaussianBlur(a, (0, 0), blur) * strength * 0.9, 0, 1)[..., None]
    return im + (255 - im * 0.55) * v * (tint / 255)


def dist(shape, c):
    y, x = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    return np.hypot(x - c[0], y - c[1]), np.arctan2(y - c[1], x - c[0])


def eclipse(im, c, t):
    """A small black sun over the head. Its corona closes as the blow winds up and flares on the hit."""
    r, ang = dist(im.shape, c["over"])
    show = ease(t, 0, 0.12) * (1 - ease(t, HIT + 0.05, HIT + 0.28))
    wind, hit = ease(t, 0.08, HIT), ease(t, HIT, HIT + 0.22)
    R = 23 * (0.6 + 0.4 * ease(t, 0, 0.12))
    disc = np.clip(R - r, 0, 1) * show
    im = im * (1 - 0.95 * disc[..., None]) + np.array([14, 9, 20]) * 0.95 * disc[..., None]
    turn = (ang + np.pi / 2) % (2 * np.pi)
    lit = np.clip((wind * 2 * np.pi * 1.02 - turn) * 12, 0, 1)
    ring = np.clip(2.2 - np.abs(r - R - 1), 0, 1)
    im = light(im, ring * 0.22, PALE, show, 3)
    im = light(im, ring * lit, GOLD, show, 6)
    rays = np.exp(-np.clip(r - R, 0, None) / 13) * (r > R) * (0.55 + 0.45 * np.cos(ang * 9 + 1) * np.cos(ang * 5))
    im = light(im, rays * lit * 0.5, GOLD, show * wind, 4)
    if t >= HIT:
        wave = np.exp(-((r - R - 60 * hit) / 5) ** 2)
        im = light(im, wave, PALE, (1 - hit) * 0.9, 8)
    return im


def thread(im, c, t):
    """A thread of light from the attacker to the target: slack, then taut, and it snaps when the blow lands."""
    a, b = np.array(c["attacker"], float), np.array(c["core"], float)
    grow, pull, hit = ease(t, 0, 0.2), ease(t, 0.15, HIT - 0.06), ease(t, HIT, HIT + 0.25)
    s = np.linspace(0, 1, 90)
    sag = 95 * (1 - pull) + (3 * np.sin(t * 220) if pull > 0.98 and t < HIT else 0)
    pts = a + (b - a) * s[:, None]
    pts[:, 1] += 4 * s * (1 - s) * sag
    if t < HIT:
        n = max(2, int(90 * grow))
        im = light(im, line(im.shape, pts[:n], 3), GOLD, 0.45 + 0.4 * pull, 5)
        k = int(np.clip(pull, 0, 1) * 82)
        if grow >= 1:
            im = light(im, line(im.shape, pts[k:k + 8], 5), PALE, 0.9, 7)
        if grow > 0.95:
            r, _ = dist(im.shape, b)
            im = light(im, np.clip(2 - np.abs(r - 15 + 5 * pull), 0, 1), PALE, 0.8, 5)
    elif hit < 1:
        curl = np.sin(s * 14 + t * 30) * 16 * hit
        pts[:, 1] += curl
        half = int(44 * (1 - hit)) + 2
        for part in (pts[:half], pts[-half:]):
            im = light(im, line(im.shape, part, 3), GOLD, 0.85 * (1 - hit), 6)
        r, _ = dist(im.shape, b)
        im = light(im, np.exp(-(r / (18 + 45 * hit)) ** 2), PALE, 0.8 * (1 - hit), 8)
    return im


def fracture(im, c, t):
    """The air behind the target cracks like glass, spreading as the blow winds up, and bursts on the hit."""
    rnd = np.random.default_rng(11)
    wind, hit = ease(t, 0, HIT), ease(t, HIT, HIT + 0.25)
    if hit >= 1:
        return im
    core = np.array(c["core"], float) + (0, -18)
    n, reach = 13, 165
    base = np.sort(np.linspace(-np.pi, np.pi, n, endpoint=False) + rnd.uniform(-0.16, 0.16, n))
    r, ang = dist(im.shape, core)
    size = reach * (0.35 + 0.65 * wind)
    lengths = rnd.uniform(0.72, 1.0, n) * size
    behind = (1 - c["_body"]) * (1 - c["_front"])
    # Each pane of glass shows the scene slightly shifted.
    pane = np.searchsorted(base, ang.ravel()).reshape(ang.shape) % n
    band = (r > size * 0.5).astype(int)
    off = rnd.uniform(-1, 1, (n, 2, 2)) * 11 * wind * (1 + 2.5 * hit)
    inside = np.clip((np.minimum(lengths[pane], lengths[pane - 1]) - r) / 3, 0, 1) * behind
    y, x = np.mgrid[0:im.shape[0], 0:im.shape[1]].astype(np.float32)
    shifted = cv2.remap(im.astype(np.float32), x + off[pane, band, 0].astype(np.float32), y + off[pane, band, 1].astype(np.float32),
                        cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    k = (inside * (1 - hit))[..., None]
    im = im * (1 - k) + (shifted * (0.93 + 0.14 * ((pane + band) % 2))[..., None]) * k
    cracks = np.zeros(im.shape[:2], np.float32)
    mids = []
    for i in range(n):
        d = np.array([np.cos(base[i]), np.sin(base[i])]); side = np.array([-d[1], d[0]])
        stops = np.linspace(0.05, 1, 6)
        pts = [core + d * lengths[i] * s * (1 + 0.25 * hit) + side * j for s, j in zip(stops, rnd.uniform(-5, 5, 6))]
        cracks = np.maximum(cracks, line(im.shape, pts, 1))
        mids.append(core + d * size * 0.5 * (1 + 0.25 * hit))
    for i in range(n):
        if i % 4 != 2:
            cracks = np.maximum(cracks, line(im.shape, [mids[i], mids[(i + 1) % n]], 1))
    im = light(im, cracks * behind, PALE, (0.25 + 0.35 * wind) * (1 - hit), 3)
    if t >= HIT:
        im = light(im, np.exp(-((r - size * (0.6 + 0.7 * hit)) / 9) ** 2) * behind, GOLD, 0.6 * (1 - hit), 8)
    return im


def fill(shape, polys):
    a = np.zeros(shape[:2], np.uint8)
    for p in polys:
        cv2.fillPoly(a, [np.round(np.array(p) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    return a.astype(np.float32) / 255


def moths(im, c, t):
    """Moths of light drift in from the attacker's side, settle on the target, and scatter when it is hit."""
    rnd = np.random.default_rng(4)
    a = np.zeros(im.shape[:2], np.float32)
    hit = ease(t, HIT, HIT + 0.3)
    top = np.array(c["over"], float)
    for i in range(8):
        side = -1 + 2 * (i + 0.5) / 8
        perch = top + (side * 120 + 20, 50 + rnd.uniform(-34, 26) + 55 * abs(side))
        start = np.array([-30.0, rnd.uniform(0.1, 0.75) * im.shape[0]])
        go = ease(t, 0.02 + rnd.uniform(0, 0.12), 0.36 + rnd.uniform(0, 0.12))
        ph = rnd.uniform(0, 6)
        p = start + (perch - start) * go
        p += np.array([np.sin(t * 17 + ph) * 16, np.cos(t * 23 + ph) * 26]) * (1 - go)
        out = np.array([rnd.uniform(-1, 1) * 210, -rnd.uniform(60, 230)])
        p += out * hit
        flap = abs(np.cos(t * (60 if go < 1 or hit > 0 else 14) + ph)) * 0.75 + 0.25
        size, tilt = rnd.uniform(17, 25), rnd.uniform(-0.6, 0.6)
        rot = np.array([[np.cos(tilt), -np.sin(tilt)], [np.sin(tilt), np.cos(tilt)]])
        upper = np.array([[0.06, 0], [0.3, -0.6], [0.8, -1], [1.15, -0.95], [1.05, -0.45], [0.7, -0.02]])
        lower = np.array([[0.06, 0.08], [0.6, 0.12], [0.8, 0.4], [0.62, 0.8], [0.4, 0.95], [0.25, 0.5]])
        wings = [(w * (sgn * flap, 1) * size) @ rot.T + p for sgn in (-1, 1) for w in (upper, lower)]
        a = np.maximum(a, fill(im.shape, wings) * (1 - hit))
    dark = cv2.GaussianBlur(a, (0, 0), 7)[..., None]
    return light(im * (1 - 0.6 * np.clip(dark * 2, 0, 1)), a, GOLD, 0.75, 4)


def star(im, c, t):
    """One star falls from the sky, slowly and then fast, and reaches the target exactly when the blow does."""
    end = np.array(c["over"], float) + (4, 45)
    begin = np.array([end[0] - 250, -30.0])
    pos = lambda u: begin + (end - begin) * np.array([u, u ** 0.8 if u > 0 else 0])
    u = np.clip(t / HIT, 0, 1) ** 1.7
    if t < HIT:
        p = pos(u)
        r, ang = dist(im.shape, p)
        tail = [pos(max(0, u - 0.26 * k / 14)) for k in range(15)]
        for k in range(14):
            im = light(im, line(im.shape, tail[k:k + 2], 3 if k < 5 else 2), GOLD, 0.75 * (1 - k / 14), 4)
        spikes = np.exp(-r / 8) + np.exp(-r / 26) * np.abs(np.cos(2 * ang)) ** 40
        im = light(im, np.clip(spikes, 0, 1), PALE, 1, 5)
        near = np.exp(-(r / 210) ** 2) * c["_body"]
        edge = np.clip(c["_body"] - cv2.GaussianBlur(np.roll(np.roll(c["_body"], 7, 0), 4, 1), (0, 0), 4), 0, 1)
        return light(im, edge * near, GOLD, 0.9, 4)
    hit = ease(t, HIT, HIT + 0.26)
    r, ang = dist(im.shape, end)
    im = light(im, np.exp(-r / (30 + 50 * hit)) * np.abs(np.cos(2 * ang)) ** 6, PALE, 1 - hit, 6)
    return light(im, np.exp(-((r - 130 * hit) / 6) ** 2), GOLD, 0.8 * (1 - hit), 7)


def crown(im, c, t):
    """Slivers of gold circle the head like a broken crown, spin tighter, and drive down on the hit."""
    hit, wind = ease(t, HIT, HIT + 0.2), ease(t, 0.05, HIT)
    show = ease(t, 0, 0.14) * (1 - hit)
    cx, cy = c["over"][0] + 6, c["over"][1] + 62
    rx = 104 - 34 * wind
    front, back = np.zeros(im.shape[:2], np.float32), np.zeros(im.shape[:2], np.float32)
    for i in range(7):
        th = i * 2 * np.pi / 7 + 2.2 * t + 6.5 * wind ** 2
        x, y = cx + rx * np.cos(th), cy + 0.27 * rx * np.sin(th) - 10 * wind + 130 * hit
        near = 0.5 + 0.5 * np.sin(th)
        h, w = 27 + 12 * near, 7 + 4 * near
        shard = fill(im.shape, [[(x, y - h * 0.55), (x + w, y - h * 0.1), (x, y + h), (x - w, y - h * 0.1)]]) * (0.55 + 0.45 * near)
        if near > 0.5: front = np.maximum(front, shard)
        else: back = np.maximum(back, shard)
    a = np.maximum(front, back * (1 - c["_body"]))
    dark = np.clip(cv2.GaussianBlur(a, (0, 0), 5) * 1.6, 0, 1)[..., None]
    return light(im * (1 - 0.55 * dark * show), a, GOLD, show, 5)


def veins(im, c, t):
    """Gold runs through the target's body like mended cracks in pottery, and blazes on the hit."""
    rnd = np.random.default_rng(8)
    core = np.array(c["core"], float)
    wind, hit = ease(t, 0, HIT), ease(t, HIT, HIT + 0.3)
    thick, thin = [], []
    for i in range(11):
        p, d = core.copy(), i * 2 * np.pi / 11 + rnd.uniform(-0.2, 0.2)
        pts = [p.copy()]
        for k in range(13):
            d += rnd.uniform(-0.55, 0.55)
            p = p + np.array([np.cos(d), np.sin(d)]) * rnd.uniform(13, 25)
            pts.append(p.copy())
            if rnd.random() < 0.45:
                q, e = p.copy(), d + rnd.choice([-1, 1]) * rnd.uniform(0.6, 1.2)
                twig = [q.copy()]
                for _ in range(4):
                    e += rnd.uniform(-0.4, 0.4)
                    q = q + np.array([np.cos(e), np.sin(e)]) * rnd.uniform(8, 17)
                    twig.append(q.copy())
                thin.append(twig)
        thick.append(pts)
    a = np.zeros(im.shape[:2], np.float32)
    for p in thick: a = np.maximum(a, line(im.shape, p, 2))
    for p in thin: a = np.maximum(a, line(im.shape, p, 1) * 0.8)
    r, _ = dist(im.shape, core)
    a = a * np.clip((wind * 260 - r) / 22, 0, 1) * c["_body"] * (1 - c["_front"])
    on = 1 - hit
    im = im * (1 - 0.35 * (c["_body"] * wind * on)[..., None])
    return light(im, a, GOLD, on * (0.95 + (0.8 if HIT <= t < HIT + 0.1 else 0)), 5 if t < HIT else 13)


def night(im, c, t):
    """The target's body turns into a window on a starry night, from the feet up, and shatters into stars on the hit."""
    rnd = np.random.default_rng(3)
    body = c["_body"] * (1 - c["_front"])
    ys = np.where(body.max(1) > 0.5)[0]
    top, low = ys[0], ys[-1]
    wind, hit = ease(t, 0, HIT - 0.1), ease(t, HIT, HIT + 0.3)
    y, x = np.mgrid[0:im.shape[0], 0:im.shape[1]].astype(np.float32)
    edge = low + 20 - (low - top + 50) * wind + 7 * np.sin(x / 17 + t * 12)
    on = np.clip((y - edge) / 10, 0, 1) * body
    v = np.clip((y - top) / (low - top), 0, 1)[..., None]
    sky = np.array([16, 14, 48]) * (1 - v) + np.array([74, 40, 118]) * v
    haze = np.exp(-(((x - c["core"][0]) * 0.6 + (y - c["core"][1])) / 34) ** 2)[..., None]
    sky = sky + np.array([60, 62, 120]) * haze * 0.7
    k = (on * (1 - hit))[..., None]
    im = im * (1 - 0.92 * k) + sky * 0.92 * k
    dots = np.zeros(im.shape[:2], np.float32)
    for i in range(110):
        p = np.array([rnd.uniform(c["core"][0] - 215, c["core"][0] + 215), rnd.uniform(top, low)])
        size, ph = rnd.choice([1.2, 1.7, 2.6], p=[0.55, 0.33, 0.12]), rnd.uniform(0, 6)
        xi, yi = int(np.clip(p[0], 0, im.shape[1] - 1)), int(p[1])
        if body[yi, xi] < 0.5: continue
        if on[yi, xi] < 0.5: continue
        q = p + (p - np.array(c["core"])) * 1.1 * hit
        cv2.circle(dots, (int(q[0] * 16), int(q[1] * 16)), int(size * 16), float(0.65 + 0.35 * np.sin(t * 25 + ph)), -1, cv2.LINE_AA, 4)
    im = light(im, dots, PALE, 1 - hit, 3)
    line_at = np.exp(-((y - edge) / 4) ** 2) * body * (1 if 0.02 < wind < 0.98 else 0)
    rim = np.clip(cv2.dilate(on, np.ones((5, 5))) - on, 0, 1)
    return light(im, np.maximum(line_at, rim * 0.6), GOLD, 0.8 * (1 - hit), 4)


IDEAS = {"eclipse": ("1  Eclipse", eclipse), "thread": ("2  Thread", thread), "fracture": ("3  Fracture", fracture),
         "moths": ("4  Moths", moths), "star": ("5  Falling star", star), "crown": ("6  Broken crown", crown),
         "veins": ("7  Gold veins", veins), "night": ("8  Night sky", night)}


def clear_sparks(im, box, body):
    """Paints dark cloth over the yellow hit sparks on the target's body; everything around it is left alone."""
    x0, y0, x1, y1 = box
    f = im[y0:y1, x0:x1].astype(np.float32)
    on = body[y0:y1, x0:x1]
    m = ((f[..., 0] - f[..., 2] > 35) & (f[..., 0] > 95) & (on > 0.3)).astype(np.uint8)
    m = cv2.GaussianBlur(cv2.dilate(m, np.ones((13, 13))).astype(np.float32), (0, 0), 3) * on
    h, w = m.shape
    v = np.linspace(0, 1, h)[:, None, None]
    cloth = np.array([40, 54, 64]) * (1 - v) + np.array([74, 48, 46]) * v
    folds = np.random.default_rng(2).normal(0, 1, (h, w)).astype(np.float32)
    folds = cv2.GaussianBlur(folds, (0, 0), sigmaX=2.2, sigmaY=12)
    cloth = cloth * (1 + 0.28 * folds / np.abs(folds).max() * 2)[..., None]
    out = im.astype(np.float32).copy()
    out[y0:y1, x0:x1] = f * (1 - m[..., None]) + cloth * m[..., None]
    return out


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    src, cfg, out = np.asarray(Image.open(sys.argv[1]).convert("RGB")), json.load(open(sys.argv[2])), sys.argv[3]
    x0, y0, x1, y1 = cfg["crop"]
    front, body = (body_mask(src, {"body": cfg[k]}) for k in ("front", "body"))
    clean = remove_ring(src, cfg["ring"], front)
    if "sparks" in cfg:
        clean = clean * front[..., None] + clear_sparks(clean, cfg["sparks"], body) * (1 - front[..., None])
    k = cfg.get("scale", 1)
    size = ((x1 - x0) * k, (y1 - y0) * k)
    cut = lambda a: cv2.resize(a[y0:y1, x0:x1].astype(np.float32), size, interpolation=cv2.INTER_CUBIC)
    clean = np.clip(cut(clean), 0, 255)
    c = {n: [(cfg[n][0] - x0) * k, (cfg[n][1] - y0) * k] for n in ("core", "over", "attacker")}
    c["_front"], c["_body"] = np.clip(cut(front), 0, 1), np.clip(cut(body), 0, 1)
    stills = []
    for name in cfg.get("ideas", ["eclipse", "thread", "fracture"]):
        title, f = IDEAS[name]
        def at(t):
            return Image.fromarray(np.clip(f(clean.copy(), c, t), 0, 255).astype(np.uint8))
        small = [at(i / FRAMES) for i in range(FRAMES)]
        small = [s.resize((640, 640 * s.height // s.width), Image.LANCZOS) for s in small]
        pal = small[int(FRAMES * HIT)].quantize(256, dither=Image.Dither.NONE)
        small = [s.quantize(palette=pal, dither=Image.Dither.NONE) for s in small]
        small[0].save(f"{out}/{name}.gif", save_all=True, append_images=small[1:], duration=1000 // FPS, loop=0, optimize=False)
        sheet([(f"{title}: start", at(0.2)), ("Wind-up", at(HIT - 0.06)), ("Hit", at(HIT + 0.1))], 1, f"{out}/{name}.jpg")
        stills.append((title, at(HIT - 0.06)))
    sheet(stills, cfg.get("columns", 1), f"{out}/ideas.jpg")

if __name__ == "__main__":
    main()

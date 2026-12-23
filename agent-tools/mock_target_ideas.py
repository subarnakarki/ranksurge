#!/usr/bin/env python3
"""Animates target-marker ideas over a real battle screenshot (painted previews, not in-engine captures).

Usage: mock_target_ideas.py <screenshot> <config.json> <out-dir>
Needs: pip install numpy pillow opencv-python-headless; uses mock_target_marker.py beside it.
Config, in screenshot pixels: ring [cx,cy,rx,ry] (drawn ring to take out), front [[x,y],...] (outline of whoever stands in
front of the target), body [[x,y],...] (the target), core [x,y] (its chest), over [x,y] (a spot above its head),
attacker [x,y] (the attacker's hand), crop [x0,y0,x1,y1].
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


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    src, cfg, out = np.asarray(Image.open(sys.argv[1]).convert("RGB")), json.load(open(sys.argv[2])), sys.argv[3]
    x0, y0, x1, y1 = cfg["crop"]
    front, body = (body_mask(src, {"body": cfg[k]}) for k in ("front", "body"))
    clean = remove_ring(src, cfg["ring"], front)[y0:y1, x0:x1]
    c = {k: [cfg[k][0] - x0, cfg[k][1] - y0] for k in ("core", "over", "attacker")}
    c["_front"], c["_body"] = front[y0:y1, x0:x1], body[y0:y1, x0:x1]
    stills = []
    for name, title, f in (("eclipse", "1  Eclipse", eclipse), ("thread", "2  Thread", thread), ("fracture", "3  Fracture", fracture)):
        def at(t):
            return Image.fromarray(np.clip(f(clean.copy(), c, t), 0, 255).astype(np.uint8))
        small = [at(i / FRAMES) for i in range(FRAMES)]
        small = [s.resize((720, 720 * s.height // s.width), Image.LANCZOS) for s in small]
        pal = small[int(FRAMES * HIT)].quantize(256, dither=Image.Dither.NONE)
        small = [s.quantize(palette=pal, dither=Image.Dither.FLOYDSTEINBERG) for s in small]
        small[0].save(f"{out}/{name}.gif", save_all=True, append_images=small[1:], duration=1000 // FPS, loop=0, optimize=False)
        sheet([(f"{title}: start", at(0.2)), ("Wind-up", at(HIT - 0.03)), ("Hit", at(HIT + 0.07))], 1, f"{out}/{name}.jpg")
        stills.append((title, at(HIT - 0.03)))
    sheet(stills, 1, f"{out}/ideas.jpg")


if __name__ == "__main__":
    main()

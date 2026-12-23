#!/usr/bin/env python3
"""Renders the falling-star target marker as a video over a real battle screenshot (a painted preview, not in-engine).

Usage: mock_falling_star.py <screenshot> <config.json> <out.mp4> [--stills <out.jpg>]
Needs: pip install numpy pillow opencv-python-headless, and ffmpeg (or pip install imageio-ffmpeg).
Config, in screenshot pixels: ring, front, body, sparks as in mock_target_ideas.py; crop [x0,y0,x1,y1]; text [[x0,y0,x1,y1],...]
(damage text that should only show on the hit); floor_sparks [x0,y0,x1,y1]; shots [{target: body|front, from [x,y], to [x,y],
speed, own_hit}] (own_hit: the screenshot's own sparks and damage number are this shot's hit).
"""
import json, shutil, subprocess, sys
from multiprocessing import Pool
import cv2
import numpy as np
from PIL import Image
from mock_target_ideas import GOLD, PALE, clear_sparks, ease
from mock_target_marker import body_mask, remove_ring, sheet

FPS, LEAD, FALL, AFTER = 30, 0.45, 0.8, 0.95  # seconds; 0.8 s is the longest wind-up the game allows an attack


def scene(src, cfg):
    front, body = (body_mask(src, {"body": cfg[k]}) for k in ("front", "body"))
    struck = remove_ring(src, cfg["ring"], front)
    calm = clear_sparks(struck, cfg["sparks"], body)
    x0, y0, x1, y1 = cfg["floor_sparks"]
    f = calm[y0:y1, x0:x1]
    m = ((f[..., 0] - f[..., 2] > 42) & (f[..., 0] > 185) & (np.maximum(front, body)[y0:y1, x0:x1] < 0.05)).astype(np.uint8)
    calm[y0:y1, x0:x1] = cv2.inpaint(np.clip(f, 0, 255).astype(np.uint8), cv2.dilate(m, np.ones((9, 9))), 5, cv2.INPAINT_TELEA)
    for x0, y0, x1, y1 in cfg["text"]:
        f = calm[y0:y1, x0:x1]
        m = (((f[..., 0] > 195) & (f[..., 0] - f[..., 2] > 60)) | ((f[..., 2] > 185) & (f[..., 2] - f[..., 1] > 25))).astype(np.uint8)
        calm[y0:y1, x0:x1] = cv2.inpaint(np.clip(f, 0, 255).astype(np.uint8), cv2.dilate(m, np.ones((13, 13))), 7, cv2.INPAINT_TELEA)
    x0, y0, x1, y1 = cfg["crop"]
    cut = lambda a: np.clip(a[y0:y1, x0:x1], 0, 255).astype(np.float32)
    return {"calm": cut(calm), "struck": cut(struck), "body": body[y0:y1, x0:x1], "front": front[y0:y1, x0:x1]}


def add(im, layer, blur, strength=1.0):
    """layer: an HxWx3 light layer (0-1 per channel). A crisp core plus its halo, screened on."""
    v = np.clip(layer + cv2.GaussianBlur(layer, (0, 0), blur) * 0.9, 0, 1) * strength
    return im + (255 - im) * v


def path(shot, u):
    a, b = np.array(shot["from"], float), np.array(shot["to"], float)
    bend = np.array([(a[0] + b[0]) / 2 + (b[0] - a[0]) * 0.28, a[1] + (b[1] - a[1]) * 0.35])
    return (1 - u) ** 2 * a + 2 * u * (1 - u) * bend + u * u * b


def spot(shape, p):
    y, x = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    return x - p[0], y - p[1]


def draw(sc, shot, t):
    """One frame, t seconds into a shot."""
    im = sc["calm"].copy()
    fall = (t - LEAD) / FALL
    who = sc[shot["target"]]
    layer = np.zeros_like(im)
    if fall < 1:
        born = ease(t, 0.1, LEAD)
        if born <= 0:
            return im
        u = max(0, fall) ** 1.9
        p = path(shot, u)
        tail = [path(shot, max(0, u - 0.34 * k / 26)) for k in range(27)]
        for k in range(26):
            if np.hypot(*(tail[k] - tail[k + 1])) < 0.3:
                continue
            a = np.zeros(im.shape[:2], np.uint8)
            cv2.line(a, *[tuple(int(v * 16) for v in q) for q in (tail[k], tail[k + 1])], 255, 6 if k < 5 else 4 if k < 13 else 2, cv2.LINE_AA, 4)
            layer = np.maximum(layer, a[..., None] / 255 * (GOLD / 255) * 0.85 * (1 - k / 26) ** 1.3)
        rnd = np.random.default_rng(6)
        for k in range(26):  # dust shaken off the tail
            at = rnd.uniform(0.05, 0.95)
            age = (u - at) * 2.6
            if 0 < age < 1:
                q = path(shot, at) + rnd.uniform(-9, 9, 2) + np.array([0, 34]) * age ** 2
                cv2.circle(layer, tuple(int(v * 16) for v in q), int(rnd.uniform(1.0, 2.2) * 16), tuple(float(v) for v in PALE / 255 * (1 - age)), -1, cv2.LINE_AA, 4)
        dx, dy = spot(im.shape, p)
        r = np.hypot(dx, dy)
        twinkle = 0.85 + 0.15 * np.sin(t * 34)
        size = (0.9 + 0.6 * max(0, fall)) * born * twinkle
        ray = np.exp(-np.abs(dx) / (24 * size + 0.1) - np.abs(dy) / 2.1) + np.exp(-np.abs(dy) / (36 * size + 0.1) - np.abs(dx) / 2.1)
        core = np.clip(np.exp(-(r / (6.5 * size + 0.1)) ** 2) * 1.4 + ray * 0.9, 0, 1) * born
        layer = np.maximum(layer, core[..., None] * PALE / 255)
        im = add(im, layer, 7)
        near = np.exp(-(r / 150) ** 2) * ease(fall, 0.35, 1)  # the target catches the star's light
        side = np.clip(who - cv2.GaussianBlur(np.roll(who, (5, 3), (0, 1)), (0, 0), 3), 0, 1)
        others = 1 - sc["front"] if shot["target"] == "body" else 1
        return add(im, ((side * near * others)[..., None] * GOLD / 255).astype(np.float32), 4, 0.95)
    s = t - LEAD - FALL
    if shot.get("own_hit"):
        im = im + (sc["struck"] - im) * (ease(s, -0.01, 0.05) * (1 - ease(s, 0.6, 0.9)))
    others = 1 - sc["front"] if shot["target"] == "body" else 1
    flash = (1 - ease(s, 0.02, 0.22)) * 0.36
    im = im + (np.array([255, 240, 205]) - im) * (who * others * flash)[..., None]
    dx, dy = spot(im.shape, shot["to"])
    r, ang = np.hypot(dx, dy), np.arctan2(dy, dx)
    k = ease(s, 0, 0.45)
    if k < 1:
        ring = np.exp(-((np.hypot(dx, dy * 1.5) - 95 * k ** 0.6) / 3.2) ** 2) * (1 - k)
        rays = np.exp(-r / (22 + 60 * k)) * np.abs(np.cos(2 * ang)) ** 22 * (1 - k)
        im = add(im, np.clip(ring[..., None] * GOLD / 255 * 0.8 + rays[..., None] * PALE / 255, 0, 1).astype(np.float32), 6)
    rnd = np.random.default_rng(9)
    layer = np.zeros_like(im)
    for _ in range(22):  # splinters of the star
        a, v, life = rnd.uniform(-np.pi, 0.35), rnd.uniform(90, 250), rnd.uniform(0.35, 0.85)
        if s < life:
            q = np.array(shot["to"]) + np.array([np.cos(a), np.sin(a)]) * v * s + np.array([0, 230]) * s * s
            cv2.circle(layer, tuple(int(c * 16) for c in q), int(rnd.uniform(1.2, 2.8) * 16), tuple(float(c) for c in GOLD / 255 * (1 - s / life)), -1, cv2.LINE_AA, 4)
    im = add(im, layer, 4)
    if s < 0.22:  # a small knock
        j = 5 * (1 - s / 0.22) * np.array([np.sin(s * 95), np.cos(s * 80)])
        im = cv2.warpAffine(im, np.float32([[1, 0, j[0]], [0, 1, j[1]]]), im.shape[1::-1], borderMode=cv2.BORDER_REPLICATE)
    return im


def work(job):
    cv2.setNumThreads(1)
    return np.clip(draw(SC, *job), 0, 255).astype(np.uint8)


def init(sc):
    global SC
    SC = sc


def main():
    if len(sys.argv) not in (4, 6):
        sys.exit(__doc__)
    cv2.setNumThreads(1)  # before the first OpenCV call: its thread pool does not survive the fork into workers
    src, cfg = np.asarray(Image.open(sys.argv[1]).convert("RGB")), json.load(open(sys.argv[2]))
    sc = scene(src, cfg)
    x0, y0 = cfg["crop"][:2]
    shots = [dict(s, **{"from": [s["from"][0] - x0, s["from"][1] - y0], "to": [s["to"][0] - x0, s["to"][1] - y0]}) for s in cfg["shots"]]
    jobs = [(s, i / FPS * s.get("speed", 1)) for s in shots for i in range(int((LEAD + FALL + AFTER) / s.get("speed", 1) * FPS))]
    if len(sys.argv) == 6:
        init(sc)
        moments = (("Star appears", LEAD), ("Falling", LEAD + FALL * 0.72), ("Almost there", LEAD + FALL * 0.95), ("Hit", LEAD + FALL + 0.09))
        sheet([(f"{n}", Image.fromarray(work((s, t)))) for s in shots[:2] for n, t in moments], 4, sys.argv[5])
    ff = shutil.which("ffmpeg")
    if not ff:
        import imageio_ffmpeg
        ff = imageio_ffmpeg.get_ffmpeg_exe()
    h, w = sc["calm"].shape[:2]
    p = subprocess.Popen([ff, "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS), "-i", "-",
                          "-vf", "scale=1080:-2:flags=lanczos", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "19", "-movflags", "+faststart", sys.argv[3]], stdin=subprocess.PIPE)
    with Pool(initializer=init, initargs=(sc,)) as pool:
        for frame in pool.imap(work, jobs, chunksize=4):
            p.stdin.write(frame.tobytes())
    p.stdin.close()
    if p.wait():
        sys.exit("ffmpeg failed")
    print(len(jobs), "frames")


if __name__ == "__main__":
    main()

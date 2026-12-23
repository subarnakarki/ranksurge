#!/usr/bin/env python3
"""Paints target-marker mocks over a real battle screenshot (a picture, not an in-engine capture).

Usage: mock_target_marker.py <screenshot> <config.json> <out-dir>
Needs: pip install numpy pillow opencv-python-headless
Config, in screenshot pixels: ring [cx,cy,rx,ry] (the drawn red ring to take out), feet [cx,cy,rx,ry] (the target's
footprint), head [x,y] (chevron tip), body [[x,y],...] (traced outline of the target), crop [x0,y0,x1,y1],
field [y0,y1] (the battlefield's rows, which the spotlight dims).
Writes sheet.jpg (all close-ups) and one large close-up per option.
"""
import json, sys
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

TINT = np.array([255, 226, 168], np.float32)  # pale warm gold
SS = 4  # supersampling


def remove_ring(im, ring, body):
    """Unmixes additive red: chroma (R-G) under the ring is filled in from beside it, detail stays."""
    h, w = im.shape[:2]
    cx, cy, rx, ry = ring
    y, x = np.mgrid[0:h, 0:w]
    d = np.hypot((x - cx) / rx, (y - cy) / ry)
    mask = ((d > 0.6) & (d < 1.45)).astype(np.uint8) * 255
    f = im.astype(np.float32)
    rg = f[..., 0] - f[..., 1]
    base = cv2.inpaint(np.clip(rg + 128, 0, 255).astype(np.uint8), mask, 9, cv2.INPAINT_TELEA).astype(np.float32) - 128
    base = np.minimum(cv2.GaussianBlur(base, (0, 0), 5), 11 + 13 * body)  # stone is near neutral, the target a little warmer
    add = np.clip(rg - base, 0, None) / (1 - 0.23) * cv2.GaussianBlur(mask, (0, 0), 6) / 255
    return np.clip(f - add[..., None] * np.array([1, 0.23, 0.23]), 0, 255)


def glow(im, alpha, blur, strength):
    """Adds a light mark: a crisp core plus a faint halo."""
    halo = cv2.GaussianBlur(alpha, (0, 0), blur)
    a = np.clip(alpha * strength + halo * strength * 0.7, 0, 1)[..., None]
    return im + (255 - im * 0.6) * a * (TINT / 255)


def canvas(shape):
    c = Image.new("L", (shape[1] * SS, shape[0] * SS))
    return c, ImageDraw.Draw(c)


def down(c, shape):
    return np.asarray(c.resize((shape[1], shape[0]), Image.LANCZOS), np.float32) / 255


def ellipse_pts(feet, a0, a1, k=1.0, n=80):
    cx, cy, rx, ry = feet
    return [(cx + rx * k * np.cos(t), cy + ry * k * np.sin(t)) for t in np.radians(np.linspace(a0, a1, n))]


def arc(im, cfg, body):
    """A tapered curve on the floor in front of the feet."""
    c, d = canvas(im.shape)
    outer = ellipse_pts(cfg["feet"], 0, 180)
    inner = [(x, y - 9 * np.sin(np.pi * i / 79)) for i, (x, y) in enumerate(outer)]
    d.polygon([(x * SS, y * SS) for x, y in outer + inner[::-1]], fill=255)
    return glow(im, down(c, im.shape) * (1 - body), 9, 0.75)


def chevron(im, cfg, body):
    """A small solid pointer above the head."""
    c, d = canvas(im.shape)
    x, y = cfg["head"]
    d.polygon([(px * SS, py * SS) for px, py in ((x - 24, y - 26), (x, y - 17), (x + 24, y - 26), (x, y))], fill=255)
    a = down(c, im.shape)
    shade = np.clip(cv2.GaussianBlur(a, (0, 0), 5) * 1.6, 0, 1)[..., None]
    im = im * (1 - 0.7 * shade)
    return im * (1 - a[..., None]) + np.array([255, 205, 110]) * a[..., None]


def outline(im, cfg, body):
    """A thin light line around the body, nothing on the floor."""
    edge = np.clip(cv2.dilate(body, np.ones((7, 7))) - body, 0, 1)
    return glow(im, cv2.GaussianBlur(edge, (0, 0), 0.8), 7, 0.85)


def spotlight(im, cfg, body):
    """No mark at all: everything but the target dims."""
    y0, y1 = cfg["field"]
    y = np.arange(im.shape[0], dtype=np.float32)
    rows = np.clip((y - y0) / 120, 0, 1) * np.clip((y1 - y) / 120, 0, 1)
    keep = np.clip(body + 0.5 * cv2.GaussianBlur(body, (0, 0), 22), 0, 1)
    return im * (1 - 0.55 * rows[:, None] * (1 - keep))[..., None]


def body_mask(im, cfg):
    c, d = canvas(im.shape)
    d.polygon([(x * SS, y * SS) for x, y in cfg["body"]], fill=255)
    return cv2.GaussianBlur(down(c, im.shape), (0, 0), 1.2)


def sheet(cells, cols, path, pad=24, bar=64):
    w, h = cells[0][1].size
    rows = -(-len(cells) // cols)
    out = Image.new("RGB", (cols * (w + pad) + pad, rows * (h + bar + pad) + pad), (16, 18, 28))
    d, font = ImageDraw.Draw(out), ImageFont.load_default(36)
    for i, (name, im) in enumerate(cells):
        x, y = pad + i % cols * (w + pad), pad + i // cols * (h + bar + pad)
        d.text((x + 4, y + 8), name, font=font, fill=(240, 232, 214))
        out.paste(im, (x, y + bar))
    out.save(path, quality=90)


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    src, cfg, out = np.asarray(Image.open(sys.argv[1]).convert("RGB")), json.load(open(sys.argv[2])), sys.argv[3]
    body = body_mask(src, cfg)
    clean = remove_ring(src, cfg["ring"], body)
    shots = [("Now", src), ("No marker", clean)] + [
        (name, f(clean, cfg, body)) for name, f in
        (("A  Floor arc", arc), ("B  Pointer", chevron), ("C  Outline", outline), ("D  Spotlight", spotlight))]
    cells = []
    for name, s in shots:
        im = Image.fromarray(np.clip(s, 0, 255).astype(np.uint8)).crop(cfg["crop"])
        cells.append((name, im))
        if name[1] == " ":
            big = im.resize((im.width * 2, im.height * 2), Image.LANCZOS)
            sheet([(name, big)], 1, f"{out}/{name.lower().replace('  ', '-').replace(' ', '-')}.jpg")
    sheet(cells, 2, f"{out}/sheet.jpg")


if __name__ == "__main__":
    main()

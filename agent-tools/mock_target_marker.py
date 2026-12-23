#!/usr/bin/env python3
"""Paints target-marker mocks over a real battle screenshot (a picture, not an in-engine capture).

Usage: mock_target_marker.py <screenshot> <config.json> <out-dir>
Needs: pip install numpy pillow opencv-python-headless
Config, in screenshot pixels: ring [cx,cy,rx,ry] (the drawn red ring to take out), feet [cx,cy,rx,ry] (the target's
footprint), head [x,y] (chevron tip), body [[x,y],...] (traced outline of the target), crop [x0,y0,x1,y1].
Writes sheet.jpg (close-ups) and screens.jpg (full screens).
"""
import json, sys
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

TINT = np.array([255, 226, 168], np.float32)  # pale warm gold
SS = 4  # supersampling


def remove_ring(im, ring):
    """Unmixes additive red: chroma (R-G) under the ring is filled in from beside it, detail stays."""
    h, w = im.shape[:2]
    cx, cy, rx, ry = ring
    y, x = np.mgrid[0:h, 0:w]
    d = np.hypot((x - cx) / rx, (y - cy) / ry)
    mask = ((d > 0.6) & (d < 1.45)).astype(np.uint8) * 255
    f = im.astype(np.float32)
    rg = f[..., 0] - f[..., 1]
    base = cv2.inpaint(np.clip(rg + 128, 0, 255).astype(np.uint8), mask, 9, cv2.INPAINT_TELEA).astype(np.float32) - 128
    base = np.minimum(cv2.GaussianBlur(base, (0, 0), 5), 11)  # stone and armour are near neutral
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
    c, d = canvas(im.shape)
    outer = ellipse_pts(cfg["feet"], 5, 175)
    cx, cy, rx, ry = cfg["feet"]
    inner = [(x, y - 5 * np.sin(np.pi * i / 79)) for i, (x, y) in enumerate(outer)]
    d.polygon([(x * SS, y * SS) for x, y in outer + inner[::-1]], fill=255)
    return glow(im, down(c, im.shape) * (1 - body), 7, 0.6)


def ticks(im, cfg, body):
    c, d = canvas(im.shape)
    for mid in (35, 145, 215, 325):
        d.line([(x * SS, y * SS) for x, y in ellipse_pts(cfg["feet"], mid - 13, mid + 13, 1.08)], fill=255, width=4 * SS)
    return glow(im, down(c, im.shape) * (1 - body), 6, 0.65)


def chevron(im, cfg, body):
    c, d = canvas(im.shape)
    x, y = cfg["head"]
    d.line([((x - 15) * SS, (y - 13) * SS), (x * SS, y * SS), ((x + 15) * SS, (y - 13) * SS)], fill=255, width=5 * SS, joint="curve")
    dark = cv2.GaussianBlur(down(c, im.shape), (0, 0), 5)[..., None]
    return glow(im * (1 - 0.6 * np.clip(dark * 2, 0, 1)), down(c, im.shape), 5, 0.85)


def rim(im, cfg, body):
    inside = np.clip(body - cv2.GaussianBlur(body, (0, 0), 4), 0, 1) * 2
    outside = cv2.GaussianBlur(body, (0, 0), 4) * (1 - body) * 1.1
    return glow(im, np.clip(inside + outside, 0, 1), 5, 0.75)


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
    clean = remove_ring(src, cfg["ring"])
    body = body_mask(clean, cfg)
    shots = [("Now", src), ("No marker", clean), ("A  Floor arc", arc(clean, cfg, body)), ("B  Floor ticks", ticks(clean, cfg, body)),
             ("C  Chevron", chevron(clean, cfg, body)), ("D  Rim light", rim(clean, cfg, body))]
    shots = [(n, Image.fromarray(np.clip(s, 0, 255).astype(np.uint8))) for n, s in shots]
    sheet([(n, s.crop(cfg["crop"])) for n, s in shots], 2, f"{out}/sheet.jpg")
    sheet([(n, s.resize((s.width * 3 // 5, s.height * 3 // 5), Image.LANCZOS)) for n, s in shots[2:]], 2, f"{out}/screens.jpg")


if __name__ == "__main__":
    main()

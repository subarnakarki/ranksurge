#!/usr/bin/env python3
"""Tiles images into one sheet for a quick look.   python3 contact-sheet.py <out.png> <columns> <image>..."""
import sys

from PIL import Image

out, cols, files = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
W = 480
tiles = [Image.open(f).convert("RGB") for f in files]
tiles = [t.resize((W, round(t.height * W / t.width))) for t in tiles]
h = max(t.height for t in tiles)
sheet = Image.new("RGB", (cols * W, -(-len(tiles) // cols) * h))
for i, t in enumerate(tiles):
    sheet.paste(t, (i % cols * W, i // cols * h))
sheet.save(out)

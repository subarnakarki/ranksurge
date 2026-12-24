#!/usr/bin/env python3
"""Cuts painted characters out of their scenes, for use as reference images in a video or image generator.

    pip install "rembg[cpu]"
    python3 agent-tools/cut_character_refs.py OUT_DIR IMAGE [IMAGE ...] [--sheet SHEET.jpg] [--model NAME[,NAME]]

Writes OUT_DIR/<name>.png for each image: the character on plain light grey, same size as the source. The sources are only
read. --sheet also writes a before/after contact sheet: look at it, because glowing chains and thin blades are easily lost.
--model is any rembg model, downloaded once. birefnet-general-lite (the default) gives the cleanest bodies.
Several, comma separated, keep whatever any of them found: add isnet-general-use for loose chains, halos and glowing staffs.
"""
import argparse
import gc
import os

from PIL import Image, ImageChops
from rembg import new_session, remove

GREY = (200, 200, 200, 255)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("out_dir")
    p.add_argument("images", nargs="+")
    p.add_argument("--sheet")
    p.add_argument("--model", default="birefnet-general-lite")
    a = p.parse_args()
    os.makedirs(a.out_dir, exist_ok=True)
    sources = [Image.open(path).convert("RGBA") for path in a.images]
    masks = [Image.new("L", src.size, 0) for src in sources]
    for model in a.model.split(","):  # one model in memory at a time: they need several GB each
        session = new_session(model)
        for i, src in enumerate(sources):
            masks[i] = ImageChops.lighter(masks[i], remove(src, session=session, only_mask=True).convert("L"))
        del session
        gc.collect()
    pairs = []
    for path, src, mask in zip(a.images, sources, masks):
        # Drop the faint smoke a model leaves behind, and make what it is sure of solid.
        mask = mask.point(lambda v: max(0, min(255, int((v - 110) * 255 / 100))))
        cut = src.copy()
        cut.putalpha(mask)
        flat = Image.new("RGBA", src.size, GREY)
        flat.alpha_composite(cut)
        name = os.path.splitext(os.path.basename(path))[0].replace("-cutin", "") + ".png"
        out = os.path.join(a.out_dir, name)
        if os.path.exists(out) and any(os.path.samefile(out, i) for i in a.images):
            raise SystemExit(f"{out} is one of the paintings being cut: choose another OUT_DIR")
        flat.convert("RGB").save(out)
        pairs.append((src, flat))
        print(name)
    if a.sheet:
        w, h = 300, 400
        sheet = Image.new("RGB", (w * len(pairs), h * 2), GREY[:3])
        for i, pair in enumerate(pairs):
            for row, im in enumerate(pair):
                im = im.convert("RGB")
                im.thumbnail((w, h))
                sheet.paste(im, (i * w, row * h))
        sheet.save(a.sheet, quality=88)


if __name__ == "__main__":
    main()

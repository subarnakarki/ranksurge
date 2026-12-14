#!/usr/bin/env python3
"""Moonlit Glass line icons (home screen redesign plan 1.8, build 1).

The 66 thin-line SVGs in tools/icons/moonlit/svg are drawn white on a 24x24 grid.
This renders each one to a 256 px PNG in unity/Assets/Resources/Art/Icons:

  * line-<name>.png for every icon (white, tinted in code), e.g. line-back for the top bar.
  * the game keys in tools/icons/moonlit/key-map.json (nav-*, cur-*, sys-*), replacing the
    painted icons under the same names, so no C# call site changes.

Nav icons stay white because the bottom bar tints them (gold when active). System icons are
#e9ecf6. Currency icons carry their own colour so they read on any background.
make_icons.py skips every key in key-map.json, so regenerating the painted set never undoes this.

Needs cairosvg and Pillow:  python3 -m pip install cairosvg pillow
Run:  python3 tools/icons/make_line_icons.py
"""
import io, json, os, re
import cairosvg
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SVG = os.path.join(HERE, "moonlit", "svg")
KEYS = os.path.join(HERE, "moonlit", "key-map.json")
OUT = os.path.normpath(os.path.join(HERE, "../../unity/Assets/Resources/Art/Icons"))
SIZE = 256
PAD = 0.10  # share of the canvas left clear on each side

WHITE = "#ffffff"
SYSTEM = "#e9ecf6"
CURRENCY = {
    "cur-gold": "#f2c86b", "cur-crystals": "#a9dcff", "cur-energy": "#ffd96b", "cur-echo-shards": "#c3a6ff",
    "cur-arena-ticket": "#f2c86b", "cur-skill-book": "#a9dcff", "cur-chest": "#f2c86b", "cur-xp": "#7ee0b5",
    "cur-evolve": "#ff8fa3", "cur-gear-crate": "#e9ecf6", "cur-sigil": "#ffb86b", "cur-s-ticket": "#ffd96b",
}


def rgb(hexs):
    h = hexs.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def render(name, color, halo):
    """One icon: the line art in `color`, with a soft dark halo so it reads over painted backdrops."""
    src = open(os.path.join(SVG, name + ".svg"), encoding="utf-8").read()
    src = re.sub(r"<metadata>.*?</metadata>", "", src, flags=re.S)  # provenance block, not drawing
    inner = int(SIZE * (1 - 2 * PAD))
    png = cairosvg.svg2png(bytestring=src.encode("utf-8"), output_width=inner, output_height=inner)
    art = Image.open(io.BytesIO(png)).convert("RGBA")
    a = art.getchannel("A")
    glyph = Image.new("RGBA", art.size, rgb(color) + (255,))
    glyph.putalpha(a)
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    off = ((SIZE - inner) // 2, (SIZE - inner) // 2)
    if halo:
        shadow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
        dark = Image.new("RGBA", art.size, (7, 8, 15, 255))
        dark.putalpha(a.point(lambda v: int(v * 0.55)))
        shadow.paste(dark, off, dark)
        out = Image.alpha_composite(out, shadow.filter(ImageFilter.GaussianBlur(6)))
    out.paste(glyph, off, glyph)
    return out


def main():
    keys = json.load(open(KEYS, encoding="utf-8"))
    names = sorted(f[:-4] for f in os.listdir(SVG) if f.endswith(".svg"))
    os.makedirs(OUT, exist_ok=True)
    for n in names:
        render(n, WHITE, False).save(os.path.join(OUT, "line-" + n + ".png"), optimize=True)
    for key, n in keys.items():
        if key.startswith("nav-"):
            img = render(n, WHITE, False)
        elif key.startswith("cur-"):
            img = render(n, CURRENCY[key], True)
        else:
            img = render(n, SYSTEM, True)
        img.save(os.path.join(OUT, key + ".png"), optimize=True)
    print(len(names), "line icons and", len(keys), "game keys ->", OUT)


if __name__ == "__main__":
    main()

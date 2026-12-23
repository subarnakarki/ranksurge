"""Shows what a texture looks like after Android's ASTC compression, by encoding and decoding it.

Usage: python astc_preview.py <out.png> <size> <block, such as 8x8> <image>      (pip install astc-encoder-py pillow)

Prints the error against the source at full size. Feed the result to battle-scale.js to see it on the model.
"""
import sys

import astc_encoder as astc
import numpy as np
from PIL import Image

if len(sys.argv) != 5:
    sys.exit(__doc__)
out, size, block, src = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4]
bx, by = map(int, block.split("x"))
full = Image.open(src).convert("RGBA")
im = full.copy()
im.thumbnail((size, size), Image.LANCZOS)
ctx = astc.ASTCContext(astc.ASTCConfig(astc.ASTCProfile.LDR_SRGB, bx, by), threads=4)
swizzle = astc.ASTCSwizzle.from_str("RGBA")
raw = astc.ASTCImage(astc.ASTCType.U8, *im.size, 1, im.tobytes())
packed = ctx.compress(raw, swizzle)
back = ctx.decompress(packed, astc.ASTCImage(astc.ASTCType.U8, *im.size, 1), swizzle)
res = Image.frombytes("RGBA", im.size, bytes(back.data))
res.convert("RGB").save(out)
a, b = (np.asarray(i.convert("RGB"), float) for i in (full, res.resize(full.size, Image.BICUBIC)))
print(f"{src}: {im.size[0]}x{im.size[1]} {block}, {len(packed) / 1e6:.2f} MB, {10 * np.log10(255 ** 2 / max(1e-9, ((a - b) ** 2).mean())):.1f} dB")

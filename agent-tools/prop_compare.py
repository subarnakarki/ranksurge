"""Draw weapon props before and after a change to their files, side by side, in the same frame.

usage: python prop_compare.py <out.jpg> <folder with the other version> [name ...]

Left is the other version, right the one in the repository, with the shipped texture. Plain light, not in-engine.
Get the old files with: git show <commit>:unity/Assets/Ranksurge/Models/Weapons/<name>.fbx > <folder>/<name>.fbx
"""
import glob
import os
import sys
import numpy as np
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "../tools/models")]
import creature_stills as cs
import fbx_mesh as F
from lighten_prop import corners
W = os.path.join(HERE, "../unity/Assets/Ranksurge/Models/Weapons/")


def load(path):
    """Triangle corners and their texture coordinates."""
    _, roots, _, _ = F.rw_parse(open(path, "rb").read())
    P, U = [], []
    for g in next(r for r in roots if r.name == "Objects").children:
        if g.name != "Geometry" or not F.kid(g, "Vertices"):
            continue
        V, i = F.props(F.kid(g, "Vertices"))[0].reshape(-1, 3), F.props(F.kid(g, "PolygonVertexIndex"))[0]
        vi, e = np.where(i < 0, ~i, i), np.where(i < 0)[0]
        t = np.array([(a, a + k, a + k + 1) for a, b in zip(np.r_[0, e[:-1] + 1], e) for k in range(1, b - a)]).reshape(-1)
        P.append(V[vi[t]])
        U.append(corners(F.kid(g, "LayerElementUV"), vi, 2)[t])
    return np.concatenate(P), np.concatenate(U)


def main(out, other, *names, size=380):
    cells = []
    for n in names or sorted(os.path.basename(f)[:-4] for f in glob.glob(other + "/*.fbx")):
        tex = np.asarray(Image.open(W + n + "-base.jpg").convert("RGB").resize((1024, 1024)))[::-1] / 255.
        pair, view = [], None
        for path in (os.path.join(other, n + ".fbx"), W + n + ".fbx"):
            P, U = load(path)
            view = view or (np.argsort(np.ptp(P, 0)), (P.min(0) + P.max(0)) / 2, np.ptp(P, 0).max() * 1.05)
            Q = (P - view[1])[:, [view[0][1], view[0][0], view[0][2]]]
            im = np.asarray(cs.draw(Q, np.arange(len(Q)).reshape(-1, 3), (U % 1).reshape(-1, 3, 2), tex, "front", size, (0, 0, 0), view[2]))
            pair.append((im * 255 if im.max() <= 1.01 else im).clip(0, 255).astype(np.uint8)[..., :3])
        im = Image.fromarray(np.concatenate(pair, 1))
        ImageDraw.Draw(im).text((6, 6), n + "  before | after", fill=(200, 0, 0))
        cells.append(np.asarray(im))
    while len(cells) % 3:
        cells.append(np.zeros_like(cells[0]))
    Image.fromarray(np.concatenate([np.concatenate(cells[i:i + 3], 1) for i in range(0, len(cells), 3)])).save(out, quality=88)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])

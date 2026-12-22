#!/usr/bin/env python3
"""List and close holes in a hunter's skin.

Generated models ship with tears: closed rims of open edges in a trouser leg or
a cape. The game hides back faces, so a tear is see-through. Each patch reuses
the rim's own vertices (position, normal, bone weights), so it moves with the
cloth and adds no vertex; each triangle takes one flat tone from the rim.

Edits the FBX in place through fbx_mesh.py: clips, bind pose and takes are
copied byte for byte. Needs numpy and scipy, not Blender.

  python fill_holes.py <in.fbx>                      list the rims
  python fill_holes.py <in.fbx> <out.fbx> <n,n,...>  close those rims
  python fill_holes.py <in.fbx> <out.fbx> auto       close every rim marked "hole"
A rim is a "hole" when a patch over it would face the way its own cloth does.
The rest are ends of sleeves and hems, or the outline of a loose sheet.
"""

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbx_mesh import Fbx  # noqa: E402
from unglue_cloth import Model, triangulate  # noqa: E402


def holes(m, longest=90):
    """Closed rims as lists of polygon corners, in hole-facing order."""
    f = m.f
    nxt = np.arange(len(f.vi)) + 1
    nxt[f.start + f.count - 1] = f.start
    a, b = m.wl[f.vi], m.wl[f.vi[nxt]]
    have = set(zip(a, b))
    step = {}
    for c in np.where(a != b)[0]:
        if (b[c], a[c]) not in have:
            step.setdefault(b[c], []).append((a[c], nxt[c]))
    out = []
    while step:
        v = next(iter(step))
        path, seen = [], {}
        while v in step:
            if v in seen:            # closed a loop: take it off the path
                k = seen[v]
                loop = path[k:]
                path = path[:k]
                seen = {q: i for q, i in seen.items() if i < k}
                if 3 <= len(loop) <= longest:
                    out.append(loop)
            seen[v] = len(path)
            w, c = step[v].pop()
            if not step[v]:
                del step[v]
            path.append(c)
            v = w
        if v in seen and 3 <= len(path) - seen[v] <= longest:
            out.append(path[seen[v]:])
    return sorted(out, key=lambda r: tuple(m.P[f.vi[r]].mean(0)))


def is_hole(m, r):
    p, n = m.P[m.f.vi[r]], m.N[m.f.vi[r]].mean(0)
    t = np.array(triangulate(p))
    face = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]).sum(0)
    return face @ n / (np.linalg.norm(face) + 1e-12) > 0.5


if __name__ == "__main__":
    fbx = Fbx(sys.argv[1])
    model = Model(fbx)
    rims = holes(model)
    if len(sys.argv) < 4:
        for i, r in enumerate(rims):
            p = model.P[fbx.vi[r]] / model.H
            w = fbx.W[fbx.vi[r]].mean(0)
            print(i, len(r), "at", p.mean(0).round(3), "size", np.ptp(p, 0).round(3),
                  fbx.bones[w.argmax()], "rim normal", model.N[fbx.vi[r]].mean(0).round(1),
                  "hole" if is_hole(model, r) else "")
    else:
        pick = sys.argv[3].split(",")
        if pick == ["auto"]:
            pick = [i for i, r in enumerate(rims) if is_hole(model, r)]
        tri = [tuple(r[i] for i in t) for n in pick
               for r in [rims[int(n)]] for t in triangulate(model.P[fbx.vi[r]])]
        fbx.add_tris(tri)
        fbx.save(sys.argv[2])
        print("closed %d holes with %d triangles" % (len(pick), len(tri)))

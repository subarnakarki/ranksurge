#!/usr/bin/env python3
"""Cut a leftover modelled weapon out of a hunter who now carries a prop.

CLAUDE.md rule 12: one weapon per hunter. A blade generated as part of the body
picks up chest and arm weight, so beside the prop it shows as a bent strip.
Name the weapon by lines along it; every face with a vertex within the radius
of a line goes. Edits the FBX in place through fbx_mesh.py. Needs numpy and
scipy, not Blender.

  python drop_weapon.py <in.fbx> <out.fbx> <x,y,z>:<x,y,z>:<radius> ...
Points and radius are fractions of height: x model's left, y up, z forward.
"""

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fbx_mesh import Fbx  # noqa: E402
from unglue_cloth import Model  # noqa: E402


def near_rods(m, rods):
    P, k = m.P / m.H, np.zeros(len(m.P), bool)
    for a, b, r in rods:
        d = b - a
        t = np.clip((P - a) @ d / (d @ d), 0, 1)
        k |= np.linalg.norm(P - a - t[:, None] * d, axis=1) < r
    return k


if __name__ == "__main__":
    fbx = Fbx(sys.argv[1])
    rods = []
    for a in sys.argv[3:]:
        p, q, rad = a.split(":")
        rods.append((*(np.array([float(v) for v in s.split(",")]) for s in (p, q)), float(rad)))
    gone = near_rods(Model(fbx), rods)
    cut = np.logical_or.reduceat(gone[fbx.vi], fbx.start)
    fbx.delete_polys(cut)
    fbx.save(sys.argv[2])
    print("cut %d faces, %d vertices" % (cut.sum(), gone.sum()))

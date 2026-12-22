#!/usr/bin/env python3
"""Give a weapon prop the proportions its hunter's portrait shows, without generating it again.

  python reshape_prop.py <in dir> <out dir> [names...]     (the originals, e.g. from git)
A recipe works in prop units (z along the weapon, grip at the origin, 3.3 = a hunter's height):
  scale  one factor for everything, or (x, y, z)
  bands  [(z, new z, width factor)] from bottom to top; between rows height and width are blended
  keep   only the polygons this accepts, on the original points; the rest is removed
  after  a last (n,3) -> (n,3) move
  tint   base colour change: function of an HSV float image, applied to <name>-base.jpg
The farthest point along z is the weapon's registered tip: keep HunterModels.cs, Hunter3D.Weapons.cs
and ModelQaTests.PropTips on the number this prints, scale "at" and "slide" in author_clips.GRIP with
the prop, and write HunterGrips.cs again (grips_cs.py).
"""

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F  # noqa: E402


def steel(h):
    """Glowing cracks and warm metal to plain steel."""
    warm = (h[..., 0] < 0.17) | (h[..., 0] > 0.93)
    h[..., 1] = np.where(warm, h[..., 1] * 0.12, h[..., 1])
    h[..., 2] = np.where(h[..., 1] < 0.35, h[..., 2] ** 0.55, h[..., 2])  # a black blade to a bright one
    h[..., 2] = np.where(warm, np.clip(h[..., 2] * 0.85 + 0.10, 0, 1), h[..., 2])
    return h


def railgun(h):
    """Wood to gunmetal, orange coils to the cyan of his jacket."""
    warm = (h[..., 0] < 0.17) | (h[..., 0] > 0.93)
    hot = warm & (h[..., 2] > 0.72)
    h[..., 0] = np.where(hot, 0.52, np.where(warm, 0.57, h[..., 0]))
    h[..., 1] = np.where(hot, 0.75, np.where(warm, h[..., 1] * 0.25, h[..., 1]))
    return h


def brass(h):
    """Silver metal to brass; the water, the leather and the darks stay."""
    metal = (h[..., 1] < 0.32) & (h[..., 2] > 0.22)
    h[..., 0] = np.where(metal, 0.105, h[..., 0])
    h[..., 1] = np.where(metal, 0.58, h[..., 1])
    return h


def jade(h):
    h[..., 0], h[..., 1] = 0.38, np.clip(h[..., 1] * 0.5 + 0.45, 0, 1)
    return h


RECIPE = {
    # thin and taller than she is, foot on the ground; the fork small round the jade
    "mina-staff": dict(centre=(0.12, 0), bands=[(-1.02, -1.62, 0.34), (0.55, 1.42, 0.36), (0.85, 1.62, 0.42), (1.90, 2.06, 0.42)]),
    "jax-staff": dict(bands=[(-0.94, -1.35, 0.70), (1.22, 1.68, 0.62), (2.20, 2.20, 0.56)]),
    # the hand lantern alone, hanging from its ring
    "nadia-lantern": dict(keep=lambda c: (c[:, 0] < -0.10) & (c[:, 2] > 0.2) & (c[:, 2] < 1.60), after=lambda v: np.c_[-(v[:, 0] + 0.42), v[:, 1], 1.60 - v[:, 2]] * 0.70),
    "haru-greatsword": dict(scale=(0.68, 0.75, 1.0), tint=steel),
    "lio-bow": dict(scale=1.85),
    "odette-fan": dict(scale=1.5),
    "malik-kusarigama": dict(scale=1.6),
    "noelle-sickles": dict(scale=1.6),
    "kiri-kite": dict(scale=1.45),
    "isolde-spindle": dict(bands=[(-0.50, -1.35, 1), (0.0, 0.0, 1), (2.0, 2.0, 1)]),
    "liv-candelabra": dict(bands=[(-0.35, -1.35, 1), (0.0, 0.0, 1), (2.0, 2.0, 1)]),
    "nikolai-crook": dict(bands=[(-0.50, -1.35, 1), (0.0, 0.0, 1), (2.0, 2.0, 1)]),
    "corvin-rifle": dict(scale=(0.72, 0.8, 1.3)),
    # the lever by the muzzle read as a claw
    "dex-rifle": dict(keep=lambda c: ~((c[:, 2] > 1.25) & (np.abs(c[:, 0]) > 0.085)), tint=railgun),
    "kofi-spear": dict(scale=(0.42, 0.55, 1.2)),
    "brigid-foamcannon": dict(scale=(1.45, 0.9, 1.0), tint=brass),
    "doha-shield": dict(scale=1.25),
    "rowan-spade": dict(bands=[(-0.2, -0.2, 1), (0.3, 0.3, 1), (1.7, 1.9, 1)]),
    "calla-needles": dict(scale=1.35, tint=jade),
}


def reshape(src, dst, r):
    header, roots, tail, ver = F.rw_parse(open(src, "rb").read())
    f = F.Fbx.__new__(F.Fbx)
    objs = next(x for x in roots if x.name == "Objects")
    f.geo = next(c for c in objs.children if c.name == "Geometry" and F.kid(c, "Vertices"))
    f.V = F.props(F.kid(f.geo, "Vertices"))[0].reshape(-1, 3).astype(float)
    f._read_polys()
    V = f.V.copy()
    if "keep" in r:
        c = np.add.reduceat(V[f.vi], f.start) / f.count[:, None]
        f.delete_polys(~r["keep"](c))
        V[np.setdiff1d(np.arange(len(V)), f.vi)] = V[f.vi[0]]
    if "bands" in r:
        z, nz, w = np.array(r["bands"], float).T
        o = np.r_[r.get("centre", (0, 0)), 0]
        k = np.interp(V[:, 2], z, w)[:, None]
        V = np.c_[(V - o)[:, :2] * k, np.interp(V[:, 2], z, nz)]
    V = V * np.asarray(r.get("scale", 1.0))
    if "after" in r:
        V = r["after"](V)
    f.move_verts(V)
    # fresh normals, smooth across the corners that shared one before
    lay = next(c for c in f.geo.children if c.name == "LayerElementNormal")
    if F.props(F.kid(lay, "MappingInformationType"))[0] == b"ByPolygonVertex":
        idx = F.kid(lay, "NormalsIndex")
        old = F.props(F.kid(lay, "Normals"))[0].reshape(-1, 3)
        old = old[F.props(idx)[0]] if idx is not None else old
        a, b, c = V[f.vi[f.start]], V[f.vi[f.start + 1]], V[f.vi[f.start + 2]]
        fn = np.cross(b - a, c - a)[f.poly_of]
        key = np.unique(np.c_[V[f.vi].round(4), old.round(1)], axis=0, return_inverse=True)[1].ravel()
        n = np.stack([np.bincount(key, fn[:, i]) for i in range(3)], 1)[key]
        n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
        F.set_array(F.kid(lay, "Normals"), n.reshape(-1))
        if idx is not None:
            F.set_array(idx, np.arange(len(n)))
    for x in roots:
        F._rw_compute_length(x, ver >= 7500)
    open(dst, "wb").write(F.rw_serialize(header, roots, tail, ver))
    u = V[np.unique(f.vi)]
    return u.min(0), u.max(0), len(f.count)


if __name__ == "__main__":
    a, b = sys.argv[1:3]
    for name in sys.argv[3:] or RECIPE:
        r = RECIPE[name]
        lo, hi, n = reshape("%s/%s.fbx" % (a, name), "%s/%s.fbx" % (b, name), r)
        print("%-18s tip %.3f  bottom %.3f  size %s  polys %d" % (name, hi[2], lo[2], (hi - lo).round(2), n))
        if "tint" in r:
            from PIL import Image
            im = Image.open("%s/%s-base.jpg" % (a, name)).convert("HSV")
            h = r["tint"](np.asarray(im, float) / 255)
            Image.fromarray((h * 255).round().astype(np.uint8), "HSV").convert("RGB").save("%s/%s-base.jpg" % (b, name), quality=92)

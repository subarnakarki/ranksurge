"""Cut a weapon prop's triangles without touching its size, grip, texture or texture layout.

usage: python lighten_prop.py <out dir> <max triangles> <prop.fbx>...

Works on the FBX itself (no Blender): every kept corner is one of the old corners, so points never move and the
picture still fits. Prints triangles before and after, how far the surface strayed (share of the longest side) and
how much the size changed, which must be next to nothing (CLAUDE.md model rule 7). A prop less than half over the limit is skipped.
Needs: pip install meshoptimizer numpy
"""
import os
import sys

import numpy as np
import meshoptimizer as mo

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "tools", "models"))
import fbx_mesh as F  # noqa: E402
import ctypes as C  # noqa: E402
from meshoptimizer.simplifier import lib  # noqa: E402

# The package leaves this call's argument types out, so plain numbers can't be passed.
_u, _f, _n = C.POINTER(C.c_uint), C.POINTER(C.c_float), C.c_size_t
lib.meshopt_simplifyWithAttributes.argtypes = [_u, _u, _n, _f, _n, _n, _f, _n, _f, _n, C.POINTER(C.c_ubyte), _n, C.c_float, C.c_uint, _f]
lib.meshopt_simplifyWithAttributes.restype = _n

VALUES = {"LayerElementNormal": 3, "LayerElementUV": 2, "LayerElementColor": 4, "LayerElementTangent": 3, "LayerElementBinormal": 3}


def text(layer, name):
    k = F.kid(layer, name)
    return F.props(k)[0] if k is not None else b""


def corners(layer, vi, size):
    """A layer's value at every polygon corner."""
    arr = next(c for c in layer.children if c.nprops == 1 and chr(c.props_raw[0]) in "df")
    v = F.props(arr)[0].reshape(-1, size)
    idx = next((c for c in layer.children if c.name.endswith("Index")), None)
    at = np.arange(len(vi)) if text(layer, "MappingInformationType") == b"ByPolygonVertex" else vi
    return v[F.props(idx)[0][at]] if idx is not None else v[at]


def box(path):
    _, roots, _, _ = F.rw_parse(open(path, "rb").read())
    used = []
    for g in next(r for r in roots if r.name == "Objects").children:
        if g.name == "Geometry" and F.kid(g, "Vertices"):
            i = F.props(F.kid(g, "PolygonVertexIndex"))[0]
            used.append(F.props(F.kid(g, "Vertices"))[0].reshape(-1, 3)[np.where(i < 0, ~i, i)])
    used = np.concatenate(used)
    return np.array([used.min(0), used.max(0)])


def lighten(path, out, limit):
    header, roots, tail, ver = F.rw_parse(open(path, "rb").read())
    objs = next(r for r in roots if r.name == "Objects")
    meshes = [o for o in objs.children if o.name == "Geometry" and F.kid(o, "Vertices")]
    total = sum(int((np.diff(np.r_[-1, np.where(F.props(F.kid(g, "PolygonVertexIndex"))[0] < 0)[0]]) - 2).sum()) for g in meshes)
    if total <= limit * 1.5:
        return None
    if any(o.name == "Deformer" for o in objs.children):
        raise SystemExit(path + ": has bones, only rigid props can be thinned")
    result, worst = 0, 0.0
    allV = np.concatenate([F.props(F.kid(g, "Vertices"))[0].reshape(-1, 3) for g in meshes])
    long = np.ptp(allV, 0).max()
    for g in meshes:
        V = F.props(F.kid(g, "Vertices"))[0].reshape(-1, 3)
        pvi = F.props(F.kid(g, "PolygonVertexIndex"))[0]
        vi = np.where(pvi < 0, ~pvi, pvi)
        ends = np.where(pvi < 0)[0]
        start = np.r_[0, ends[:-1] + 1]
        tri = np.array([(s, s + k, s + k + 1) for s, e in zip(start, ends) for k in range(1, e - s)])
        poly = np.repeat(np.arange(len(ends)), ends - start - 1)
        layers = {c.name: c for c in g.children if c.name.startswith("LayerElement")}
        uv = corners(layers["LayerElementUV"], vi, 2)
        # One normal per point, the average around it: a corner keeps its look when its neighbours go.
        P = V[vi[tri]]
        face = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
        _, spot = np.unique(np.round(V / long * 1e5).astype(np.int64), axis=0, return_inverse=True)
        spot = spot.reshape(-1)
        N = np.zeros((spot.max() + 1, 3))
        for k in range(3):
            np.add.at(N, spot[vi[tri[:, k]]], face)
        N = (N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-30))[spot]
        # Points split only where the picture has a seam; the simplifier sees those as seams and keeps them closed.
        key = np.c_[spot[vi], np.round(uv * 8192).astype(np.int64)]
        _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
        inv = inv.reshape(-1)
        pos = np.ascontiguousarray(V[vi[first]] / long, np.float32)
        att = np.ascontiguousarray(np.c_[uv[first], N[vi[first]]], np.float32)
        idx = inv[tri].astype(np.uint32)
        idx = idx[(idx[:, 0] != idx[:, 1]) & (idx[:, 1] != idx[:, 2]) & (idx[:, 0] != idx[:, 2])].reshape(-1)
        want = int(limit * len(tri) / total) * 3
        dest, err = np.zeros_like(idx), np.zeros(1, np.float32)
        n = mo.simplify_with_attributes(dest, idx, pos, att, np.array([.5, .5, .05, .05, .05], np.float32),
                                        target_index_count=want, target_error=0.05, result_error=err)
        new = first[dest[:n]]                       # each new corner is an old corner
        worst, result = max(worst, float(err[0])), result + n // 3
        poly_of = np.searchsorted(ends, new[::3])
        # Drop the points and values no corner uses any more.
        used, low = np.unique(vi[new], return_inverse=True)
        low = low.reshape(-1).copy()
        low[2::3] = ~low[2::3]
        F.set_array(F.kid(g, "Vertices"), V[used].reshape(-1))
        F.set_array(F.kid(g, "PolygonVertexIndex"), low.astype(pvi.dtype))
        g.children = [c for c in g.children if c.name not in ("Edges", "LayerElementSmoothing")]
        for c in g.children:
            if c.name == "Layer":
                c.children = [e for e in c.children if not (e.name == "LayerElement" and F.props(F.kid(e, "Type"))[0] == b"LayerElementSmoothing")]
        for name, lay in layers.items():
            how = text(lay, "MappingInformationType")
            if name == "LayerElementSmoothing" or how == b"AllSame":
                continue
            sel = {b"ByPolygonVertex": new, b"ByPolygon": poly_of}.get(how)
            if sel is None:
                raise SystemExit("%s: layer %s is mapped %s" % (path, name, how))
            size = {b"ByPolygonVertex": len(vi), b"ByPolygon": len(ends)}[how]
            arrs = [c for c in lay.children if c.nprops == 1 and chr(c.props_raw[0]) in "dfilb"]
            ix = [c for c in arrs if c.name.endswith("Index")]
            for c in ix or arrs:
                a = F.props(c)[0]
                a = a.reshape(size, -1)[sel].reshape(-1)
                if ix and name in VALUES:
                    keep, a = np.unique(a, return_inverse=True)
                    for v in arrs:
                        if v not in ix:
                            old = F.props(v)[0]
                            F.set_array(v, old.reshape(-1, VALUES[name])[keep].reshape(-1))
                    a = a.reshape(-1).astype(np.int32)
                F.set_array(c, a)
    for r in roots:
        F._rw_compute_length(r, ver >= 7500)
    open(out, "wb").write(F.rw_serialize(header, roots, tail, ver))
    if result > limit * 1.1:
        os.remove(out)
        print("%s: left alone, it falls apart below %d triangles (too many texture seams)" % (os.path.basename(path), result))
        return None
    # The box round the corners in use, before and after: the game places props by it.
    return total, result, worst, float(np.abs(box(path) - box(out)).max() / long)


if __name__ == "__main__":
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    os.makedirs(sys.argv[1], exist_ok=True)
    for p in sys.argv[3:]:
        r = lighten(p, os.path.join(sys.argv[1], os.path.basename(p)), int(sys.argv[2]))
        if r:
            print("%-28s %6d -> %5d triangles, strayed %.4f, size changed %.4f, %d -> %d kB" % (os.path.basename(p), *r, os.path.getsize(p) // 1024,
                  os.path.getsize(os.path.join(sys.argv[1], os.path.basename(p))) // 1024))

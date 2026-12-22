"""Library: fast textured previews of posed meshes, drawn in numpy (no GPU or Blender render needed).

Used by rig_custom_monster.py --stills and check_custom_monster.py.
"""
import numpy as np
from PIL import Image, ImageDraw


def surface(o):
    """(triangles, their corner UVs, texture) of a Blender mesh object."""
    import bpy
    me = o.data
    me.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    L = np.array([t.loops[:] for t in me.loop_triangles])
    uv = np.empty(len(me.loops) * 2, np.float32)
    me.uv_layers.active.data.foreach_get("uv", uv)
    img = max(bpy.data.images, key=lambda i: i.size[0], default=None)
    tex = None
    if img is not None:
        w, h = img.size
        px = np.empty(w * h * 4, np.float32)
        img.pixels.foreach_get(px)
        tex = px.reshape(h, w, 4)[::2, ::2, :3]
    return T, uv.reshape(-1, 2)[L], tex


def draw(P, T, UV, tex, view, size, centre, span, tint=None):
    """Orthographic view: 'front' looks along +Y, 'side' along -X. Splats enough samples per triangle to leave no holes."""
    u, depth = (P[:, 0], P[:, 1]) if view == "front" else (P[:, 1], -P[:, 0])
    s = size / span
    A = np.stack([(u - centre[0 if view == "front" else 1]) * s + size / 2, size / 2 - (P[:, 2] - centre[2]) * s, depth], 1)[T]
    n = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    light = np.array([-.35, -.75, .56]) if view == "front" else np.array([.75, -.35, .56])
    shade = .55 + .6 * np.abs(n @ light)
    edge = np.max(np.linalg.norm(A[:, [0, 1, 2], :2] - A[:, [1, 2, 0], :2], axis=2), axis=1)
    img, zb = np.full((size, size, 3), .62), np.full(size * size, np.inf)
    flat = img.reshape(-1, 3)
    for lo, hi, k in ((0, 2, 3), (2, 5, 7), (5, 12, 16), (12, 40, 50), (40, 1e9, 160)):
        q = np.nonzero((edge >= lo) & (edge < hi))[0]
        if not len(q):
            continue
        i, j = np.meshgrid(np.arange(k + 1), np.arange(k + 1))
        m = i + j <= k
        b = np.stack([i[m], j[m], k - i[m] - j[m]], 1) / k
        for part in np.array_split(q, max(1, len(q) * len(b) // 2000000)):
            pts = np.einsum('sb,tbc->tsc', b, A[part]).reshape(-1, 3)
            if tint is None:
                t = np.einsum('sb,tbc->tsc', b, UV[part]).reshape(-1, 2)
                h, w = tex.shape[:2]
                col = tex[(t[:, 1] % 1 * h).astype(int) % h, (t[:, 0] % 1 * w).astype(int) % w] * 1.7
            else:
                col = np.repeat(tint[part], len(b), 0)
            col = np.clip(col * np.repeat(shade[part], len(b))[:, None], 0, 1)
            x, y = pts[:, 0].astype(int), pts[:, 1].astype(int)
            ok = (x >= 0) & (x < size) & (y >= 0) & (y < size)
            pix, z, col = (y * size + x)[ok], pts[ok, 2], col[ok]
            o = np.lexsort((z, pix))
            pix, first = np.unique(pix[o], return_index=True)
            z, col = z[o][first], col[o][first]
            near = z < zb[pix]
            zb[pix[near]], flat[pix[near]] = z[near], col[near]
    return Image.fromarray((img * 255).astype(np.uint8))


# frames that show each take best: wind-up, impact, or a step
MOMENTS = dict(Idle=[0, 45], Idle1=[19], Idle2=[26], CombatIdle=[11], Attack=[16, 32], DoubleCombo=[19, 50], TripleCombo=[23, 82],
               Skill1=[28], Skill2=[54], HitReaction=[5], Dead=[25, 70], Victory=[48], Walking=[4, 22], Running=[6, 17], RegularJump=[10, 22])


def tile(P, surf, ground, label, size=260, span=None, tint=None, views=("front", "side")):
    T, UV, tex = surf
    out = Image.new("RGB", (size * len(views), size))
    span = span or 2.5
    c = (0, 0, ground + span * .46)
    for i, v in enumerate(views):
        im = draw(P, T, UV, tex, v, size, c, span, tint)
        d = ImageDraw.Draw(im)
        y = size / 2 - (ground - c[2]) * size / span
        d.line([(0, y), (size, y)], fill=(90, 60, 50))
        out.paste(im, (size * i, 0))
    ImageDraw.Draw(out).text((5, 4), label, fill=(0, 0, 0))
    return out


def grid(tiles, columns):
    w, h = tiles[0].size
    s = Image.new("RGB", (w * columns, h * -(-len(tiles) // columns)), (60, 60, 60))
    for i, t in enumerate(tiles):
        s.paste(t, (i % columns * w, i // columns * h))
    return s


def sheet(o, V, W, names, label, clips, path):
    from creature_rig import skinned
    surf = surface(o)
    rng = np.random.RandomState(3)
    colour = rng.rand(len(names), 3) * .8 + .2
    g = V[:, 2].min()
    tiles = [tile(V, surf, g, "rest: bones by colour", tint=colour[label][surf[0]].mean(1))]
    for n, frames in clips.items():
        for f in MOMENTS[n]:
            tiles.append(tile(skinned(V, W, names, frames[f]), surf, g, "%s %d" % (n, f)))
    grid(tiles, 4).save(path)

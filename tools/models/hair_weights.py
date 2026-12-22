"""Stop long hair tearing and stretching: take it off the arms and join its seams.

    python tools/models/hair_weights.py in.fbx base.jpg out.fbx L a b

L a b is the hair's colour (CIELAB). Points of that colour lose their shoulder
and arm weight to the head (at the crown) or the upper spine (lower down), points that sit in the
same place get the same weights, and the weights are then smoothed along the mesh.
The waist is taken off the arms the same way.
Odette's hair was half on the right arm, and opened into slits down the front when she posed.
"""
import os, sys
import numpy as np
from PIL import Image
from scipy.sparse import coo_matrix, diags
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_mesh as F

src, base, out = sys.argv[1:4]; tone = np.array([float(x) for x in sys.argv[4:7]])
f = F.Fbx(src); P, B = f.world(); H = np.ptp(P[:, 1]); y = (P[:, 1] - P[:, 1].min()) / H
lay = next(c for c in f.geo.children if c.name == "LayerElementUV")
uv = F.props(F.kid(lay, "UV"))[0].reshape(-1, 2)[F.props(F.kid(lay, "UVIndex"))[0]]
im = Image.open(base).convert("RGB"); im = im.resize((im.width // 8, im.height // 8), Image.BOX)
c = np.asarray(im, float) / 255; c = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
x = c @ np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]) / [.9505, 1, 1.089]
x = np.where(x > .008856, np.cbrt(x), 7.787 * x + 16 / 116)
lab = np.stack([116 * x[..., 1] - 16, 500 * (x[..., 0] - x[..., 1]), 200 * (x[..., 1] - x[..., 2])], -1)
R = lab.shape[0]; col = lab[(((1 - uv[:, 1]) % 1) * R).astype(int).clip(0, R - 1), ((uv[:, 0] % 1) * R).astype(int).clip(0, R - 1)]
near = (np.abs(col - tone) / [42, 7, 13] < 1).all(1)
hit = np.zeros(len(P)); n = np.zeros(len(P)); np.add.at(hit, f.vi, near); np.add.at(n, f.vi, 1)
W = f.W / f.W.sum(1)[:, None].clip(1e-9)
arms = [i for i, b in enumerate(f.bones) if b.startswith(("Left", "Right")) and b.endswith(("Shoulder", "Arm", "Hand"))]
# below the chest only what hangs off the arms is hair for certain (gold trim has the same colour)
hair = (hit > .5 * n.clip(1)) & ((y > .6) | (y > .3) & (W[:, arms].sum(1) > .02))

_, g = np.unique(np.round(P / H, 4), axis=0, return_inverse=True); g = g.ravel(); ng = g.max() + 1
hair |= (np.bincount(g, hair, ng) > 0)[g] & (y > .74)  # the other side of a seam
low = [i for i, b in enumerate(f.bones) if b in ("Hips", "Spine", "Spine1")]
t = np.clip((y - .72) / .14, 0, 1); t = t * t * (3 - 2 * t); W0 = W.copy()
mv = W[:, arms].sum(1) + W[:, low].sum(1) * t; W[np.ix_(hair, arms)] = 0
W[np.ix_(hair, low)] *= (1 - t[hair])[:, None]
h, s = f.bones.index("Head"), f.bones.index("Spine2")
W[hair, h] += (mv * t)[hair]; W[hair, s] += (mv * (1 - t))[hair]

# the waist does not follow the arms either (a corset half on the arms opens at the back)
x0 = B["Hips"][0]; waist = ~hair & (y > .55) & (y < .78) & (np.abs(P[:, 0] - x0) < .09 * H)
cut = np.clip((.78 - y) / .08, 0, 1) * waist; a0 = W[:, arms].sum(1) * cut
W[:, arms] *= (1 - cut)[:, None]; W[:, f.bones.index("Spine1")] += a0

# one set of weights per place, smoothed over the hair only
M = np.zeros((ng, W.shape[1])); np.add.at(M, g, W); M /= np.bincount(g, minlength=ng)[:, None]
nxt = np.arange(len(f.vi)) + 1; nxt[f.start + f.count - 1] = f.start
a, b = g[f.vi], g[f.vi[nxt]]; A = coo_matrix((np.ones(2 * len(a)), (np.r_[a, b], np.r_[b, a])), (ng, ng)).tocsr(); A.data[:] = 1
A = diags(1 / np.asarray(A.sum(1)).ravel().clip(1)) @ A; gh = np.zeros(ng, bool); gh[g[hair | waist]] = True
for _ in range(12):
    M[gh] = .5 * M[gh] + .5 * (A @ M)[gh]
top = hair | (y > .55); W[top] = M[g[top]]; f.set_weights(W); f.save(out)
print("hair points", int(hair.sum()), "moved off arms", round(float(W0[hair][:, arms].sum() / hair.sum()), 3))

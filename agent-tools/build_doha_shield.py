"""Build Doha's shield: a steel shield with gold edges on his forearm, behind a see-through dome of glowing gold hexagons.

usage: python build_doha_shield.py <out folder> [size=1.8] [gap=0.26]        writes doha-shield.fbx and doha-shield-base.jpg

Prop space: the forearm runs up Z through (-0.06, 0.15), wrist at z 0.02; the shield faces -Y. The dome's top is the
registered tip, 1.430 (ModelQaTests.PropTips). Needs bpy 4.2 (pip), numpy, scipy and pillow.
"""
import math
import os
import sys

import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

OUT = sys.argv[1]
SIZE = float(sys.argv[2]) if len(sys.argv) > 2 else 1.8       # shield and dome; the arm straps stay arm-sized
GAP = float(sys.argv[3]) if len(sys.argv) > 3 else .26       # how far it stands off the arm, so the rim clears his legs
os.makedirs(OUT, exist_ok=True)
C = np.array([-.055, .251])                      # middle of the dome in x and z
RIM, DEPTH = .655, .36
R = (RIM ** 2 + DEPTH ** 2) / (2 * DEPTH)
V, F, UV = [], [], []
AREA = dict(gold=(.77, .77, .98, .98), glow=(.77, .52, .98, .73), leather=(.52, .27, .98, .48), dark=(.52, .02, .98, .23))


def add(verts, faces, uv):
    n = len(V)
    V.extend([tuple(map(float, p)) for p in verts])
    for f in faces:
        F.append([n + i for i in f])
        UV.append([uv(verts[i], i) for i in f])


def area(name, a, b):
    x0, y0, x1, y1 = AREA[name]
    return x0 + (x1 - x0) * min(max(a, 0), 1), y0 + (y1 - y0) * min(max(b, 0), 1)


# --- the steel shield: rings of its outline, from the back over the gold rim to the raised middle
half = [(0, .80), (.15, .755), (.30, .70), (.355, .60), (.345, .30), (.30, .02), (.17, -.19), (0, -.31)]
pts = half + [(-x, z) for x, z in half[-2:0:-1]]
ring = []
for (a, b), (c, d) in zip(pts, pts[1:] + pts[:1]):
    for t in np.linspace(0, 1, 4)[:-1]:
        ring.append((a + (c - a) * t, b + (d - b) * t))
ring = np.array(ring)
mid = np.array([0, .26])


def level(s, y):
    q = mid + (ring - mid) * s
    return np.c_[q[:, 0] + C[0], y + .45 * q[:, 0] ** 2, q[:, 1]]


def front(p, i):
    return .01 + (p[0] - C[0] + .37) / .74 * .48, .01 + (p[2] + .33) / 1.15 * .98


def back(p, i):
    return .52 + (p[0] - C[0] + .37) / .74 * .22, .52 + (p[2] + .33) / 1.15 * .46


def gold(p, i):
    return area("gold", (p[0] - C[0] + .4) / .8, (p[2] + .35) / 1.2)


levels = [(level(.0, -.010), back), (level(1, -.010), gold), (level(1.02, -.035), gold), (level(.99, -.062), gold), (level(.90, -.066), gold),
          (level(.885, -.046), front), (level(.60, -.056), front), (level(.56, -.084), front), (level(.02, -.110), front)]
N = len(ring)
for (a, _), (b, uv) in zip(levels, levels[1:]):
    if uv is gold and np.allclose(a[:, 0], a[0, 0]):
        uv = back
    add(np.r_[a, b], [(i, (i + 1) % N, N + (i + 1) % N, N + i) for i in range(N)], uv)


def ring_prism(cx, cz, r, y0, y1, n, uv, turn=0):
    """A low n-sided stud on the shield's face."""
    a = np.arange(n) * 2 * math.pi / n + turn
    lo = np.c_[cx + r * np.cos(a), np.full(n, y0), cz + r * np.sin(a)]
    hi = np.c_[cx + r * .82 * np.cos(a), np.full(n, y1), cz + r * .82 * np.sin(a)]
    add(np.r_[lo, hi, [[cx, y1 - .004, cz]]], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 2 * n) for i in range(n)], uv)


ring_prism(C[0], .26, .115, -.100, -.135, 6, gold, math.pi / 6)
ring_prism(C[0], .26, .078, -.130, -.150, 6, lambda p, i: area("glow", .8, .5), math.pi / 6)
for x, z in ((.27, .60), (.285, .30), (.235, .04), (.09, -.17), (.12, .69)):
    for s in (-1, 1):
        ring_prism(C[0] + s * x, z, .017, -.046 + .45 * x * x, -.066 + .45 * x * x, 8, gold)


# his forearm is close to level in a fight, so the shield is turned on it to stand upright
TURN = math.radians(62)


def upright(p):
    x, z = p[0] - C[0], p[2] - .26
    return C[0] + x * math.cos(TURN) - z * math.sin(TURN), p[1], .26 + x * math.sin(TURN) + z * math.cos(TURN)


V[:] = [upright(p) for p in V]


# --- the dome: every edge of a honeycomb laid on the sphere, as a thin bar
def on_dome(x, z, lift=0.):
    d = np.array([x, -math.sqrt(max(R * R - x * x - z * z, 0)), z]) / R
    p = d * (R + lift)
    return np.array([p[0] + C[0], p[1] + (R - DEPTH), p[2] + C[1]]), d


rng = np.random.default_rng(5)
size, edges = .080, set()
for q in range(-12, 13):
    for r in range(-12, 13):
        cx, cz = size * math.sqrt(3) * (q + r / 2), size * 1.5 * r
        k = [(round(cx + size * math.cos(math.pi / 6 + i * math.pi / 3), 4), round(cz + size * math.sin(math.pi / 6 + i * math.pi / 3), 4)) for i in range(6)]
        for a, b in zip(k, k[1:] + k[:1]):
            edges.add((min(a, b), max(a, b)))


def bar(a, b, w, t, tone):
    pa, da = on_dome(*a)
    pb, db = on_dome(*b)
    along = (pb - pa) / np.linalg.norm(pb - pa)
    vs = []
    for p, d in ((pa, da), (pb, db)):
        side = np.cross(along, d)
        side /= np.linalg.norm(side)
        vs += [p + side * w, p + d * t, p - side * w, p - d * t]
    add(np.array(vs), [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], lambda p, i: area("glow", tone + (.12 if i % 4 == 1 else 0), i // 4))


lim = RIM - .012
for a, b in sorted(edges):
    ra, rb = math.hypot(*a), math.hypot(*b)
    if ra > lim and rb > lim:
        continue
    if max(ra, rb) > lim:                       # end the bar in the rim
        if ra > rb:
            a, b = b, a
        lo, hi = 0., 1.
        for _ in range(20):
            m = (lo + hi) / 2
            lo, hi = (m, hi) if math.hypot(a[0] + (b[0] - a[0]) * m, a[1] + (b[1] - a[1]) * m) < lim else (lo, m)
        b = (a[0] + (b[0] - a[0]) * lo, a[1] + (b[1] - a[1]) * lo)
    far = (math.hypot(*a) + math.hypot(*b)) / 2 / RIM
    bar(a, b, .0085, .0085, .25 + .45 * far + rng.uniform(-.12, .12))
n, m = 56, 6
rim = []
for i in range(n):
    a = 2 * math.pi * i / n
    for j in range(m):
        b = 2 * math.pi * j / m
        rr = RIM - .017 + .017 * math.cos(b)
        rim.append((C[0] + rr * math.cos(a), .017 * math.sin(b), C[1] + rr * math.sin(a)))
add(np.array(rim), [(i * m + j, i * m + (j + 1) % m, (i + 1) % n * m + (j + 1) % m, (i + 1) % n * m + j) for i in range(n) for j in range(m)],
    lambda p, i: area("glow", .72 + .1 * (i % m == 3), (i // m % 14) / 14))
# four struts tie the dome to the shield
for x, z in ((.33, .60), (.31, .08)):
    for s in (-1, 1):
        a = np.array([C[0] + s * x, -.02 + .45 * x * x, z])
        d = np.array([a[0] - C[0], 0, z - C[1]])
        b = np.array([C[0], 0, C[1]]) + d / np.linalg.norm(d) * (RIM - .02)
        u = np.cross(b - a, [0, 1, 0])
        u = u / np.linalg.norm(u) * .016
        t = np.array([0, .009, 0])
        add(np.array([upright(p) for p in (a + u, a + t, a - u, a - t, b + u, b + t, b - u, b - t)]), [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], gold)

V[:] = [(C[0] + (x - C[0]) * SIZE, y * SIZE ** .7 - GAP, C[1] + (z - C[1]) * SIZE) for x, y, z in V]

# --- two leather straps round the forearm, each on a block at the shield's back
for z in (.12, .37):
    n = 18
    vs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        for rr, dz in ((.112, -.027), (.124, -.027), (.124, .027), (.112, .027)):
            vs.append((-.06 + rr * math.cos(a), .135 + rr * math.sin(a), z + dz))
    add(np.array(vs), [(i * 4 + j, i * 4 + (j + 1) % 4, (i + 1) % n * 4 + (j + 1) % 4, (i + 1) % n * 4 + j) for i in range(n) for j in range(4)],
        lambda p, i: area("leather", (i // 4) / n, (p[2] - z + .03) / .06))
    x0, x1, y0, y1 = -.12, 0, -.012 - GAP, .03
    box = np.array([(x, y, w) for x in (x0, x1) for y in (y0, y1) for w in (z - .035, z + .035)])
    add(box, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], lambda p, i: area("dark", p[0] * 3 + .5, p[2] - z + .5))

bpy.ops.wm.read_factory_settings(use_empty=True)
me = bpy.data.meshes.new("doha-shield")
me.from_pydata(V, [], F)
lay = me.uv_layers.new(name="UVMap")
lay.data.foreach_set("uv", np.array([c for f in UV for c in f], np.float32).ravel())
o = bpy.data.objects.new("doha-shield", me)
bpy.context.collection.objects.link(o)
bpy.context.view_layer.objects.active = o
o.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.dissolve_degenerate(threshold=1e-5)
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(32))
v = np.array([p.co for p in me.vertices])
print("triangles", len(me.polygons), "min", v.min(0).round(3), "max", v.max(0).round(3))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "doha-shield.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         apply_unit_scale=True, bake_space_transform=False, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)

# --- the texture
T = 1024
yy, xx = np.mgrid[0:T, 0:T]
u, w = (xx + .5) / T, 1 - (yy + .5) / T
cloud = lambda s, k: (lambda g: (g - g.mean()) / g.std())(gaussian_filter(np.random.default_rng(k).random((T, T)), s))
img = np.zeros((T, T, 3), np.float32)
img[:] = (44, 45, 50)
face = u < .5
x, z = (u - .01) / .48 * .74 - .37, (w - .01) / .98 * 1.15 - .33
ang = np.arctan2(z - mid[1], x)
ra = np.arctan2(ring[:, 1] - mid[1], ring[:, 0])
rl = np.hypot(ring[:, 0], ring[:, 1] - mid[1])
k = np.argsort(ra)
s = np.hypot(x, z - mid[1]) / np.interp(ang, ra[k], rl[k], period=2 * math.pi)
steel = np.array([74, 77, 84], np.float32) * (1 + .10 * cloud(26, 1) + .05 * cloud((1.2, 14), 2))[..., None]
steel *= (.80 + .34 * np.clip((z + .3) / 1.1, 0, 1) - .10 * np.abs(x) / .37)[..., None]
line = lambda at, width: np.exp(-((s - at) / width) ** 2)[..., None]
steel = steel * (1 - .55 * line(.885, .03)) * (1 - .5 * line(.60, .014))
steel += line(.555, .012) * np.array([70, 70, 74]) + line(.80, .008) * np.array([-26, -26, -26]) + line(.79, .005) * np.array([34, 34, 36])
trim = ((s > .565) & (s < .60)).astype(np.float32)
trim = gaussian_filter(trim, .8)[..., None]
steel = steel * (1 - trim) + np.array([170, 128, 62]) * trim * (1 + .1 * cloud(8, 3))[..., None]
g = np.random.default_rng(11)
marks = np.zeros((T, T), np.float32)
for _ in range(46):                              # scratches: a dark cut with a bright lip
    x0, y0, a, n = g.uniform(20, 490), g.uniform(30, 990), g.uniform(-.9, .9) + g.choice([0, 1.6]), int(g.uniform(14, 75))
    for t in range(n):
        px, py = int(x0 + t * math.cos(a)), int(y0 + t * math.sin(a))
        if 0 <= px < 510 and 1 <= py < T - 1:
            marks[py, px] -= 34 * math.sin(math.pi * t / n)
            marks[py + 1, px] += 40 * math.sin(math.pi * t / n)
steel += gaussian_filter(marks, .5)[..., None]
img[face] = steel[face]
rear = (u >= .5) & (u < .755) & (w > .5)
img[rear] = (np.array([50, 48, 50]) * (1 + .12 * cloud(14, 4))[..., None])[rear]


def put(name, colours):
    x0, y0, x1, y1 = AREA[name]
    m = (u > x0 - .02) & (u < x1 + .02) & (w > y0 - .02) & (w < y1 + .02)
    img[m] = colours(np.clip((u - x0) / (x1 - x0), 0, 1), np.clip((w - y0) / (y1 - y0), 0, 1))[m]


mix = lambda a, b, t: np.array(a, np.float32) + (np.array(b, np.float32) - np.array(a, np.float32)) * t[..., None]
put("gold", lambda a, b: mix((132, 94, 42), (196, 152, 78), np.clip(.2 + .7 * b + .12 * cloud(10, 6), 0, 1)))
put("glow", lambda a, b: mix((236, 140, 30), (255, 236, 158), np.clip(a, 0, 1)))
put("leather", lambda a, b: mix((44, 29, 21), (84, 58, 40), np.clip(1 - abs(b - .5) * 1.7 + .12 * cloud(5, 7), 0, 1)))
Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "doha-shield-base.jpg"), quality=92)

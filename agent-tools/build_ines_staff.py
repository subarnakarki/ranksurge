"""Build Ines's staff: two twisted roots, a leather grip between brass collars, and a carved cage round a glowing crystal.

usage: python build_ines_staff.py <out folder>        writes ines-staff.fbx and ines-staff-base.jpg

Prop space: the staff runs up Z, 3.3 = her height, the hand at z 0.5, the crystal's point at 2.0 (the registered tip:
HunterModels.HeldProps and ModelQaTests.PropTips). Needs bpy 4.2 (pip), numpy, scipy and pillow.
"""
import math
import os
import sys

import bpy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
V, F, UV = [], [], []
AREA = dict(wood=(.01, .01, .47, .99), carved=(.51, .01, .72, .99), leather=(.76, .52, .99, .99), brass=(.76, .27, .99, .48), glow=(.76, .02, .86, .23), teal=(.89, .02, .99, .23))


def area(name, a, b):
    x0, y0, x1, y1 = AREA[name]
    return x0 + (x1 - x0) * min(max(a, 0), 1), y0 + (y1 - y0) * min(max(b, 0), 1)


def add(verts, faces, uvs):
    n = len(V)
    V.extend(tuple(map(float, p)) for p in verts)
    F.extend([n + i for i in f] for f in faces)
    UV.extend(uvs)


def tube(path, size, name, sides=7, flat=1., ends=True, lengths=1.):
    """A tube along path; size = radius at each point, flat = its thickness out from the staff's axis."""
    path, size = np.array(path, float), np.broadcast_to(size, len(path))
    d = np.gradient(path, axis=0)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    vs = []
    for p, t, r in zip(path, d, size):
        out = np.array([p[0], p[1], 0]) if np.hypot(p[0], p[1]) > 1e-4 else np.array([1., 0, 0])
        out -= t * out.dot(t)
        out /= np.linalg.norm(out)
        side = np.cross(t, out)
        a = np.arange(sides) * 2 * math.pi / sides
        vs += [p + r * (np.cos(k) * side + flat * np.sin(k) * out) for k in a]
    n, fs, us = len(path), [], []
    for i in range(n - 1):
        for j in range(sides):
            k = (j + 1) % sides
            fs.append((i * sides + j, i * sides + k, (i + 1) * sides + k, (i + 1) * sides + j))
            us.append([area(name, a / sides, b / (n - 1) * lengths) for a, b in ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))])
    if ends:
        fs += [tuple(range(sides))[::-1], tuple((n - 1) * sides + j for j in range(sides))]
        us += [[area(name, .5, .02)] * sides, [area(name, .5, .98)] * sides]
    add(vs, fs, us)


def lathe(rows, name, sides=14):
    vs = [(r * math.cos(a), r * math.sin(a), z) for z, r in rows for a in np.arange(sides) * 2 * math.pi / sides]
    fs, us, n = [], [], len(rows)
    for i in range(n - 1):
        for j in range(sides):
            k = (j + 1) % sides
            fs.append((i * sides + j, i * sides + k, (i + 1) * sides + k, (i + 1) * sides + j))
            us.append([area(name, a / sides, b / (n - 1)) for a, b in ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))])
    add(vs, fs, us)


def crystal(z0, z1, z2, r, name, sides=6, at=(0, 0), turn=0.):
    a = np.arange(sides) * 2 * math.pi / sides + turn
    mid = [(at[0] + r * math.cos(k), at[1] + r * math.sin(k), z1) for k in a]
    vs = [(*at, z0)] + mid + [(*at, z2)]
    fs, us = [], []
    for j in range(sides):
        k = (j + 1) % sides
        shade = .15 + .7 * ((j * 2) % 5) / 4
        fs += [(0, 1 + k, 1 + j), (1 + j, 1 + k, sides + 1)]
        us += [[area(name, shade, .05), area(name, shade, .5), area(name, shade, .5)], [area(name, shade, .5), area(name, shade, .5), area(name, shade, .98)]]
    add(vs, fs, us)


# the lower shaft: two roots twisted round each other, thinner to the foot
z = np.linspace(-1.50, .13, 46)
t = (z + 1.5) / 1.63
for s in (0, math.pi):
    a = s + z * 5.6
    bend = .022 * np.sin(z * 3.1)
    tube(np.c_[(.024 + .010 * t) * np.cos(a) + bend * np.sin(math.pi * t), (.024 + .010 * t) * np.sin(a), z], .030 + .013 * t, "wood", 7)
lathe([(-1.56, .012), (-1.55, .040), (-1.44, .052), (-1.42, .058), (-1.40, .046)], "brass", 12)
# the grip
lathe([(.10, .052), (.88, .056)], "leather", 12)
for c in (.12, .87):
    lathe([(c - .045, .050), (c - .040, .070), (c - .015, .074), (c, .066), (c + .015, .074), (c + .040, .070), (c + .045, .050)], "brass", 14)

# above it: three carved bands that cross, open into the cage and end in points
z = np.linspace(.88, 1.80, 40)
u = (z - .88) / .92
wide = np.interp(u, [0, .12, .24, .38, .52, .68, .84, 1], [.040, .058, .046, .088, .072, .150, .165, .215])
wide = gaussian_filter(wide, 1.3, mode="nearest")
thick = np.interp(u, [0, .3, .7, .9, 1], [.034, .034, .036, .026, .004])
for way, count in ((1, 3), (-1, 3)):
    for s in range(count):
        a = 2 * math.pi * s / count + way * u * 3.3 * math.pi / 2 + (.0 if way > 0 else math.pi / 3)
        r = wide + (.010 if way > 0 else -.006)
        tube(np.c_[r * np.cos(a), r * np.sin(a), z + .03 * np.sin(s * 2.1) * u], thick, "carved", 6, .62)
crystal(1.24, 1.50, 1.70, .098, "glow")
crystal(1.62, 1.80, 2.0, .062, "glow", turn=.4)
crystal(1.02, 1.10, 1.18, .046, "teal")

bpy.ops.wm.read_factory_settings(use_empty=True)
me = bpy.data.meshes.new("ines-staff")
me.from_pydata(V, [], F)
me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array([c for f in UV for c in f], np.float32).ravel())
o = bpy.data.objects.new("ines-staff", me)
bpy.context.collection.objects.link(o)
bpy.context.view_layer.objects.active = o
o.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
v = np.array([p.co for p in me.vertices])
print("triangles", len(me.polygons), "min", v.min(0).round(3), "max", v.max(0).round(3))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "ines-staff.fbx"), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         apply_unit_scale=True, bake_space_transform=False, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)

# --- the texture
T = 1024
yy, xx = np.mgrid[0:T, 0:T]
U, W = (xx + .5) / T, 1 - (yy + .5) / T


def noise(s, k):
    g = gaussian_filter(np.random.default_rng(k).random((T, T)), s, mode="wrap")
    return (g - g.mean()) / g.std()


img = np.full((T, T, 3), 30, np.float32)


def put(name, colours):
    x0, y0, x1, y1 = AREA[name]
    m = (U > x0 - .012) & (U < x1 + .012) & (W > y0 - .012) & (W < y1 + .012)
    img[m] = colours(np.clip((U - x0) / (x1 - x0), 0, 1), np.clip((W - y0) / (y1 - y0), 0, 1))[m]


def mix(a, b, t):
    return np.array(a, np.float32) + (np.array(b, np.float32) - np.array(a, np.float32)) * np.clip(t, 0, 1)[..., None]


grain = noise((26, 2.2), 1)
put("wood", lambda a, b: mix((50, 28, 17), (138, 86, 50), .42 + .20 * grain + .10 * noise(20, 2) + .16 * np.sin(a * 2 * math.pi)))
put("carved", lambda a, b: mix(mix((48, 27, 16), (108, 64, 34), .45 + .2 * grain), (204, 146, 66), 1.1 * np.exp(-(((a - .25) / .055) ** 2)) + .55 * np.exp(-(((a - .75) / .04) ** 2))) * (.84 + .3 * b)[..., None])
turns = np.abs(((b_ := (W - .52) / .47) * 11 + (U - .76) / .23) % 1 - .5) * 2
put("leather", lambda a, b: mix((58, 42, 31), (150, 120, 90), .62 - .62 * (turns > .86) + .13 * noise(5, 3) - .25 * np.abs(turns - .3)))
put("brass", lambda a, b: mix((96, 64, 26), (196, 150, 74), .5 + .35 * np.sin(b * 9) + .12 * noise(9, 4)))
put("glow", lambda a, b: mix(mix((246, 172, 62), (255, 226, 140), a), (255, 252, 228), b * 1.05))
put("teal", lambda a, b: mix((36, 140, 140), (150, 240, 226), .5 * a + .5 * b))
Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "ines-staff-base.jpg"), quality=92)

#!/usr/bin/env python3
"""Builds the Strongbox Brute's round iron shield as a prop for his left forearm.

His approved art carries a big round shield on the left arm, but the generated model has only the
same bracer on both forearms. Like the boss weapons (make_boss_props.py) it is a separate rigid prop,
so it cannot bend with the skin (CLAUDE.md rules 6 and 12).

Authoring convention (MonsterModels.Props): sized for a 3.3-unit character (u = 1), origin at the
bone it rides on, FBX axes = that bone's axes. The forearm bone runs along +Y to the hand; in the
rest pose its bracer spans about 20 cm around it on this 2.4 m model, and -X faces away from the body in
idle. So the disc stands on the bracer's outer face, its emblem's top towards the elbow (up, when the
arm hangs).

Needs bpy, numpy and Pillow:
  python3 make_strongbox_shield.py <out_dir>
  blender -b --factory-startup --python make_strongbox_shield.py -- <out_dir>
Writes strongbox-shield.fbx and strongbox-shield-base.jpg and prints the measured tip (farthest
point along +Y), which MonsterModels registers.
"""
import bpy
import math
import os
import sys

import numpy as np
from mathutils import Vector
from PIL import Image, ImageDraw, ImageFilter

NAME = "strongbox-shield"
U = 3.3 / 240            # prop units per centimetre on the 240 cm model
RADIUS = 46 * U
CENTRE = Vector((-23.5, 19, 7.5)) * U      # in the forearm bone's axes
NORMAL = Vector((-0.95, 0, 0.30)).normalized()
SEG = 64
TEX = 1024
DISC, DISC_R = 440, 428  # front face: centre and radius in the texture, pixels

# front profile: (radius, height above the rim plane), both as fractions of RADIUS
FRONT = [(0.0, .17), (.36, .150), (.375, .175), (.435, .170), (.45, .135), (.65, .095), (.855, .035),
         (.87, .062), (.975, .050), (1.0, .02)]
BACK = [(1.0, -.02), (.96, -.02), (.6, .045), (0.0, .09)]


def paint(path):
    """Dark forged iron: broad rim, ring, four cross braces, rivets and the engraved horned mask."""
    s = 2
    n = TEX * s
    c, r = DISC * s, DISC_R * s
    relief = Image.new("L", (n, n), 110)
    d = ImageDraw.Draw(relief)

    def disc(rad, v, w=0):
        box = [c - rad * r, c - rad * r, c + rad * r, c + rad * r]
        d.ellipse(box, outline=v, width=int(w * r)) if w else d.ellipse(box, fill=v)

    disc(1.0, 165)
    disc(.86, 110)
    for a in (45, 135, 225, 315):
        a = math.radians(a)
        t, p = (math.cos(a), math.sin(a)), (-math.sin(a) * .035, math.cos(a) * .035)
        d.polygon([(c + (t[0] * q + p[0] * k) * r, c + (t[1] * q + p[1] * k) * r) for q, k in ((.4, 1), (.88, 1), (.88, -1), (.4, -1))], fill=160)
    disc(.44, 170)
    disc(.375, 105)
    half = [(0, .27), (.07, .19), (.07, .10), (.19, .02), (.17, -.12), (.24, -.27), (.11, -.17), (0, -.08)]
    for side in (1, -1):
        d.line([(c + x * side * r, c + y * r) for x, y in half], fill=30, width=int(.022 * r), joint="curve")
        d.line([(c + side * .04 * r, c - .01 * r), (c + side * .12 * r, c - .06 * r)], fill=30, width=int(.022 * r))
    for i in range(12):
        a = math.tau * i / 12
        x, y, q = c + math.cos(a) * .925 * r, c + math.sin(a) * .925 * r, .026 * r
        d.ellipse([x - q, y - q, x + q, y + q], fill=235)
    relief = relief.filter(ImageFilter.GaussianBlur(2.5 * s)).resize((TEX, TEX), Image.LANCZOS)
    h = np.asarray(relief).astype(float) / 255

    rng = np.random.default_rng(7)

    def noise(cells):
        g = Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8))
        return np.asarray(g.resize((TEX, TEX), Image.BICUBIC)).astype(float) / 255 - .5

    wear = noise(12) * .5 + noise(48) * .3 + noise(200) * .25
    gy, gx = np.gradient(h)
    light = np.clip((gx + gy) * 9, -.6, 1.0)          # lit from the upper left, like the art
    yy, xx = np.mgrid[0:TEX, 0:TEX]
    rad = np.hypot(xx - DISC, yy - DISC) / DISC_R
    sheen = .22 * np.exp(-(((xx - DISC) / DISC_R + .38) ** 2 + ((yy - DISC) / DISC_R + .42) ** 2) / .10)
    val = .62 + (h - .43) * .55 + light + wear * .30 + sheen
    val *= 1 - .22 * np.clip(rad - .35, 0, .65)
    col = np.array([88., 80., 86.]) * np.clip(val, .12, 2.0)[..., None]
    rust = np.clip(wear * 2.2 - .35, 0, .45)[..., None]
    col = col * (1 - rust) + np.array([92., 62., 48.]) * np.clip(val, .2, 1.4)[..., None] * rust
    # back face: dark planks along the bottom strip
    wood = np.array([70., 48., 34.]) * (0.8 + noise(90)[..., None] * .5)
    wood[:, ::128] *= .35
    col[TEX - 130:] = wood[TEX - 130:]
    Image.fromarray(col.clip(0, 255).astype(np.uint8)).save(path, quality=92)


def main():
    out = (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])[0]
    os.makedirs(out, exist_ok=True)
    tex = os.path.join(out, NAME + "-base.jpg")
    paint(tex)

    up = Vector((0, -1, 0))                    # towards the elbow
    right = up.cross(NORMAL)                   # seen from in front of the shield
    verts, faces, uvs = [], [], []

    def lathe(profile, uv, outward):
        rows = []
        for q, z in profile:
            ring = []
            for i in range(1 if q == 0 else SEG):
                a = math.tau * i / SEG
                x, y = math.cos(a) * q, math.sin(a) * q
                verts.append(CENTRE + (right * x + up * y + NORMAL * z) * RADIUS)
                uvs.append(uv(x, y))
                ring.append(len(verts) - 1)
            rows.append(ring)
        for a, b in zip(rows, rows[1:]):
            for i in range(SEG):
                j = (i + 1) % SEG
                f = [a[i % len(a)], b[i], b[j], a[j % len(a)]] if len(a) > 1 and len(b) > 1 else \
                    [a[0], b[i], b[j]] if len(a) == 1 else [a[i], b[0], a[j]]
                n = (verts[f[1]] - verts[f[0]]).cross(verts[f[2]] - verts[f[0]])
                faces.append(f if n.dot(outward) >= 0 else f[::-1])

    lathe(FRONT, lambda x, y: ((DISC + x * DISC_R) / TEX, 1 - (DISC - y * DISC_R) / TEX), NORMAL)
    lathe([FRONT[-1], BACK[0]], lambda x, y: ((DISC + x * DISC_R * .98) / TEX, 1 - (DISC - y * DISC_R * .98) / TEX), NORMAL)
    # the edge band has no facing along the normal: orient it away from the axis
    for k in range(len(faces) - SEG, len(faces)):
        f = faces[k]
        n = (verts[f[1]] - verts[f[0]]).cross(verts[f[2]] - verts[f[0]])
        if n.dot(verts[f[0]] - CENTRE) < 0:
            faces[k] = f[::-1]
    lathe(BACK, lambda x, y: (.5 + x * .48, .06 + y * .055), -NORMAL)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new(NAME)
    # FBX (x, y, z) is Blender (x, -z, y) under the exporter's Y-up, -Z-forward axes
    me.from_pydata([(v.x, -v.z, v.y) for v in verts], [], faces)
    layer = me.uv_layers.new(name="UVMap")
    for l in me.loops:
        layer.data[l.index].uv = uvs[l.vertex_index]
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(bpy.data.materials.new(NAME + "-mat"))
    me.validate()
    ob = bpy.data.objects.new(NAME, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, NAME + ".fbx"), use_selection=True, object_types={'MESH'},
                             axis_forward='-Z', axis_up='Y', apply_unit_scale=True, path_mode='STRIP')
    print("tip %.3f, diameter %.3f, tris %d" % (max(v.y for v in verts), 2 * RADIUS, sum(len(f) - 2 for f in faces)))


if __name__ == "__main__":
    main()

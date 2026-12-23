"""Draw a hunter's clips with the weapon in hand, front and side, beside the portrait. No Unity, no Blender, no browser.

usage: python hunter_stills.py <out.png> <hunter id> <weapon prop name or -> <Clip@seconds> [...] [--fbx <file>]

The weapon sits where HunterGrips puts it in the game (tools/models/author_clips.py --grips-json). Plain light: these are
previews for a model PR, not in-engine screenshots. --fbx draws another file of the same hunter, for a before and after.
"""
import json
import os
import subprocess
import sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import creature_stills as cs
import fbx_actor
import measure_models as M

UNITY = os.path.join(HERE, "../unity/Assets")
# Worn and slung weapons have no grip in the table: they sit on their bone as Hunter3D.Weapons.cs puts them.
WORN = {"toma": {"R": dict(pos=(0, 0, 0), q=(0, 0, 0, 1)), "L": dict(pos=(0, 0, 0), q=(0, 0, 0, 1))},
        "mags": {"Spine2": dict(pos=(0, 0, -.16), q=(0, 0, -.1045, .9945))},
        "hollis": {"R": dict(pos=(0, 0, 0), q=(0, 0, 0, 1))},
        "juno": {s: dict(bone="Spine2", pos=(x, .55, -.05), q=(0, .3827, 0, .9239)) for s, x in (("one", -.45), ("two", .45))}}
Z_UP = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)


def quat(x, y, z, w):
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def texture(path):
    return np.asarray(Image.open(path).convert("RGB").resize((1024, 1024)))[::-1] / 255.


def main(out, hunter, prop, *moments, fbx=None):
    path = fbx or os.path.join(M.MODELS, "Hunters", hunter, hunter + ".fbx")
    m, a = M.Model(path), fbx_actor.Actor(path)
    stored = m.skin(m.stored)
    floor, H = stored[:, 1].min(), np.ptp(stored[:, 1])
    T, UV, tex = a.T, a.UV % 1, texture(os.path.join(M.MODELS, "Hunters", hunter, hunter + "-base.jpg"))
    grips = {}
    if prop != "-":
        geo = next(o for r in fbx_actor.raw.rw_parse(open(os.path.join(M.MODELS, "Weapons", prop + ".fbx"), "rb").read())[1]
                   if r.name == "Objects" for o in r.children if o.name == "Geometry")
        get = lambda n, k: fbx_actor.props(fbx_actor.child(n, k))[0]
        weapon = get(geo, "Vertices").reshape(-1, 3)[:, [0, 2, 1]] * [1, 1, -1]      # stored with its length on Z; the game has it on Y
        idx, layer = get(geo, "PolygonVertexIndex"), fbx_actor.child(geo, "LayerElementUV")
        uv, ui = get(layer, "UV").reshape(-1, 2), fbx_actor.child(layer, "UVIndex")
        ui = fbx_actor.props(ui)[0] if ui else np.arange(len(idx))
        corner, poly = [], []
        for k, v in enumerate(idx):
            poly.append(k)
            if v < 0:
                for q in range(1, len(poly) - 1):
                    corner.append([poly[0], poly[q], poly[q + 1]])
                poly = []
        corner = np.array(corner)
        tri = np.where(idx < 0, ~idx, idx)[corner]
        grips = WORN.get(hunter) or json.loads(subprocess.run([sys.executable, os.path.join(HERE, "../tools/models/author_clips.py"), "--grips-json"],
                                          capture_output=True, text=True, check=True).stdout)[hunter]
        UV = np.concatenate([UV * [.5, 1]] + [uv[ui[corner]] % 1 * [.5, 1] + [.5, 0]] * len(grips))
        T = np.concatenate([T] + [tri + len(stored) + i * len(weapon) for i in range(len(grips))])
        tex = np.concatenate([tex, texture(os.path.join(M.MODELS, "Weapons", prop + "-base.jpg"))], 1)
    k, tiles = 1.9 / H, []
    for moment in moments:
        clip, at = moment.split("@")
        G = m.hang(m.pose(clip, [float(at)]))
        P = [m.skin(G)]
        for side, g in grips.items():
            hand = G[{"R": "RightHand", "L": "LeftHand"}.get(side, g.get("bone", side))][0]
            R = hand[:3, :3] / np.linalg.norm(hand[:3, :3], axis=0)
            u = H / 3.3
            local = np.array(g["pos"]) * u + weapon * u * ([-1, 1, 1] if g.get("flip") else 1) @ quat(*g["q"]).T
            P.append(hand[:3, 3] + local @ R.T)
        tiles.append(cs.tile(np.concatenate(P) @ Z_UP.T * k, (T, UV, tex), floor * k, "%s %s s" % (clip, at), 420))
    sheet = cs.grid(tiles, 2)
    art = Image.open(os.path.join(UNITY, "Resources/Art", ("kai" if hunter == "kai-e" else hunter) + "-cutin.png")).convert("RGBA")
    art.thumbnail((700, sheet.height))
    page = Image.new("RGB", (art.width + sheet.width, sheet.height), (40, 32, 48))
    page.paste(art, (0, 0), art)
    page.paste(sheet, (art.width, 0))
    page.save(out)


if __name__ == "__main__":
    args, other = sys.argv[1:], None
    if "--fbx" in args:
        i = args.index("--fbx")
        other, args = args[i + 1], args[:i] + args[i + 2:]
    if len(args) < 4:
        raise SystemExit(__doc__)
    main(*args, fbx=other)

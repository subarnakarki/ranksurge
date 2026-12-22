"""Rig, animate and export one hand-placed creature from custom_rigs.py as a game-ready FBX.

usage: python rig_custom_monster.py <source.glb> <out-dir> <key> [--stills <dir>] [--takes Idle,Attack] [--no-fbx]

Writes <out-dir>/<key>.fbx and <key>-base.jpg with the 15 standard takes. --stills renders posed frames (front and side)
without the FBX round trip, for tuning. Needs Python 3.11 with bpy 4.2: FBX export in Blender 4.4+ writes the wrong
animation into every take.
"""
import argparse
import os
import sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import creature_rig as cr
import custom_rigs


def build(src, key):
    c = custom_rigs.CREATURES[key]()
    o, V, E = cr.load_glb(src)
    if hasattr(c, "weigh"):
        c.weigh(V, E)
    W, label = cr.weights(c.rig, V, E, c.radius, c.only(), c.rigid, c.smooth, c.soft)
    return c, o, V, E, W, label


def animate(c, V, W, takes=None):
    """name -> solved frames, with the body lifted wherever a pose would sink into the ground."""
    ground = V[:, 2].min()
    clips = {}
    for name, n in custom_rigs.LENGTH.items():
        if takes and name not in takes:
            continue
        frames = []
        for f in range(n + 1):
            G = c.frame(name, f)
            low = cr.skinned(V, W, c.rig.names, G)[:, 2].min() - ground
            d = custom_rigs.Drive(name, f)
            # no pose may sink; a falling body also settles onto the floor
            lift = -low if low < 0 else -low * d.dead ** 2
            if abs(lift) > 1e-5:
                G = {b: (R, t + [0, 0, lift]) for b, (R, t) in G.items()}      # Root carries it for every bone
            frames.append(G)
        clips[name] = frames
    return clips


def main():
    a = argparse.ArgumentParser()
    a.add_argument("src"), a.add_argument("out"), a.add_argument("key")
    a.add_argument("--stills"), a.add_argument("--takes"), a.add_argument("--no-fbx", action="store_true")
    a = a.parse_args()
    c, o, V, E, W, label = build(a.src, a.key)
    names = c.rig.names
    empty = [n for j, n in enumerate(names) if n != "Root" and not (label == j).any()]
    print("RIG", a.key, len(names), "bones", len(V), "vertices; bones without skin:", empty or "none", flush=True)
    clips = animate(c, V, W, a.takes.split(",") if a.takes else None)
    if a.stills:
        import creature_stills
        os.makedirs(a.stills, exist_ok=True)
        creature_stills.sheet(o, V, W, names, label, clips, os.path.join(a.stills, a.key + ".png"))
    if not a.no_fbx:
        os.makedirs(a.out, exist_ok=True)
        cr.export(o, c.rig, W, clips, c.height, os.path.join(a.out, a.key + ".fbx"), os.path.join(a.out, a.key + "-base.jpg"))
        print("WROTE", a.key, flush=True)


if __name__ == "__main__":
    main()
    sys.stdout.flush()
    os._exit(0)     # bpy can crash while Python shuts down, after everything is written

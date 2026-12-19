#!/usr/bin/env python3
"""Custom skeleton, skin weights and clips for the non-humanoid bosses (Rank Surge model pipeline).

Why this exists (plans/2026-12-19-meshy-models-new-art.md): Meshy's rigger only has a humanoid
template. On four-legged and many-legged creatures it folded the old wolf into a blob and refused the
ant outright (CLAUDE.md rule 8). This tool rigs a textured, decimated creature GLB locally instead:

  1. Square up: the generations stand in their art's three-quarter pose, about 25 degrees off axis.
     The foot contacts (clusters of the lowest vertices) give the body axis; the mesh is turned to face
     -Y (the merged models' facing, exported as +Z), centred, and put on the ground (z = 0).
  2. Skeleton, built from measurements of this mesh, never from fixed numbers: Root (ground, no
     weights) > Hips > Spine > Chest > Neck > Head along the torso's centre line, a tail chain to the
     rearmost point, and a 3-bone leg per foot contact. Legs hang from Root, not from Hips, so the
     feet stay planted while the body breathes, lunges and recoils (no IK solve needed, and no foot
     slide). The drake adds a 3-bone wing chain each side, following the wing's leading edge.
  3. Weights: Blender's heat weighting (geometry-aware); any vertex it leaves unweighted gets its
     nearest bone. Each vertex keeps its 3 strongest influences.
  4. Clips, under the game's names: Idle, Idle1, Idle2, CombatIdle, Attack, DoubleCombo, TripleCombo,
     Skill1, Skill2, HitReaction, Dead, Victory, Walking, Running, RegularJump. Every clip starts and
     ends on the rest pose (Dead ends lying down), with no horizontal root travel (rule 10).
  5. Export: one FBX in the merge_monster.py layout (same axis and bake settings) plus the base colour
     texture as <key>-base.jpg.

Run on Blender 4.2 (the FBX exporter in 4.4+ bakes the active action into every clip):

  blender -b --factory-startup -noaudio --python rig_creature.py -- \
      <in.glb> <out.fbx> <profile: wolf|ant|drake>

Prints a JSON summary on stdout (bones, clips, foot contacts, unweighted vertex count).
"""

import bpy
import bmesh
import collections
import json
import math
import os
import sys
from mathutils import Matrix, Quaternion, Vector

FPS = 30


# ---------------------------------------------------------------------------------------- measuring
def foot_contacts(verts, ground, height):
    """Clusters of the lowest vertices (lowest 4% of the height), largest first: [(centroid, count)]."""
    low = [v for v in verts if v.z < ground + 0.04 * height]
    cell = 0.05
    grid = collections.defaultdict(list)
    for v in low:
        grid[(round(v.x / cell), round(v.y / cell))].append(v)
    seen, out = set(), []
    for k in grid:
        if k in seen:
            continue
        stack, pts = [k], []
        seen.add(k)
        while stack:
            c = stack.pop()
            pts += grid[c]
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    n = (c[0] + dx, c[1] + dy)
                    if n in grid and n not in seen:
                        seen.add(n)
                        stack.append(n)
        out.append((sum(pts, Vector()) / len(pts), len(pts)))
    out.sort(key=lambda p: -p[1])
    return out


def torso_line(verts, y0, y1, zmin, steps):
    """Centre of the body mass above zmin, sampled at `steps` points from y0 to y1."""
    pts = []
    for i in range(steps):
        y = y0 + (y1 - y0) * i / max(steps - 1, 1)
        sl = [v for v in verts if abs(v.y - y) < 0.06 and v.z > zmin]
        if not sl:
            sl = [v for v in verts if abs(v.y - y) < 0.12]
        zs = sorted(v.z for v in sl)
        xs = sorted(v.x for v in sl)
        pts.append(Vector((xs[len(xs) // 2], y, zs[len(zs) // 2])))
    return pts


# ------------------------------------------------------------------------------------------ rigging
def add_bone(eb, name, head, tail, parent=None, connect=False):
    b = eb.new(name)
    b.head, b.tail = Vector(head), Vector(tail)
    if (b.tail - b.head).length < 1e-3:
        b.tail = b.head + Vector((0, 0, 0.02))
    b.roll = 0.0
    if parent is not None:
        b.parent = eb[parent]
        b.use_connect = connect and (eb[parent].tail - b.head).length < 1e-4
    return b


def build(profile, mesh_obj):
    me = mesh_obj.data
    verts = [mesh_obj.matrix_world @ v.co for v in me.vertices]
    zs = [v.z for v in verts]
    ground, top = min(zs), max(zs)
    H = top - ground

    # --- 1. square up -------------------------------------------------------------------------
    feet = foot_contacts(verts, ground, H)
    n_legs = {"wolf": 4, "drake": 4, "ant": 6}[profile]
    contacts = [c for c, n in feet if n > 25][:n_legs]
    if len(contacts) < 2:
        raise SystemExit("rig_creature: found %d foot contacts (need at least 2); is the mesh standing on z-min?" % len(contacts))
    # Body axis: the principal direction of a point set. The wolf's four feet stand in two clear rows,
    # so its contacts give the axis. The ant's six feet and the drake's three-quarter stance form a
    # near-square or a diamond, so those two use the body itself: the ant all of it (its abdomen makes
    # it long), the drake only below its raised wings.
    if profile == "wolf":
        pts = contacts
    elif profile == "drake":
        pts = [v for v in verts if v.z < ground + 0.45 * H]
    else:
        pts = verts
    cx = sum((c for c in contacts), Vector()) / len(contacts)
    mx = sum((p for p in pts), Vector()) / len(pts)
    sxx = sum((p.x - mx.x) ** 2 for p in pts)
    syy = sum((p.y - mx.y) ** 2 for p in pts)
    sxy = sum((p.x - mx.x) * (p.y - mx.y) for p in pts)
    ang = 0.5 * math.atan2(2 * sxy, sxx - syy)  # angle of the long axis from +X
    axis = Vector((math.cos(ang), math.sin(ang), 0))
    # The head end is the higher of the two ends (head and ears vs tail tip or abdomen), measured on the
    # outermost 15% of the length at each end. The axis points from the contacts' centre to the head.
    proj = [(v - cx).dot(axis) for v in verts]
    pmin, pmax = min(proj), max(proj)
    span = pmax - pmin
    lo_hi = max(v.z for v, p in zip(verts, proj) if p < pmin + 0.15 * span)
    hi_hi = max(v.z for v, p in zip(verts, proj) if p > pmax - 0.15 * span)
    if lo_hi > hi_hi:
        axis = -axis
    # Rotate so `axis` (head direction) becomes -Y.
    rot = math.atan2(axis.x, -axis.y)  # angle from -Y to axis
    R = Matrix.Rotation(-rot, 4, 'Z')
    T = Matrix.Translation(Vector((-cx.x, -cx.y, -ground)))
    mesh_obj.matrix_world = R @ T @ mesh_obj.matrix_world
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    verts = [v.co.copy() for v in me.vertices]
    ys = [v.y for v in verts]
    front, back = min(ys), max(ys)
    feet = [c for c, n in foot_contacts(verts, 0.0, H) if n > 25]
    legs = sorted(feet[:n_legs], key=lambda c: c.y)  # front first
    # The drake's coiled tail tip can touch the ground: keep the contacts nearest the body centre.
    if profile == "drake":
        legs = sorted(sorted(feet, key=lambda c: c.length)[:4], key=lambda c: c.y)

    leg_front = min(c.y for c in legs)
    leg_back = max(c.y for c in legs)
    body_z_min = 0.35 * H
    shoulder_y, hip_y = leg_front, leg_back
    line = torso_line(verts, shoulder_y, hip_y, body_z_min, 4)
    chest, hips = line[0], line[-1]
    spine = line[len(line) // 2]

    # Head: centre of the frontmost 10% of the mesh (by y).
    head_cut = front + 0.10 * (back - front)
    head_pts = [v for v in verts if v.y < head_cut]
    head_tip = sum(head_pts, Vector()) / len(head_pts)
    neck_base = chest + Vector((0, -0.08 * (back - front), 0.05 * H))
    head_base = neck_base.lerp(head_tip, 0.6)

    # Tail: rearmost 8% centroid; chain sampled between the hips and it.
    tail_cut = back - 0.08 * (back - front)
    tail_pts = [v for v in verts if v.y > tail_cut]
    tail_tip = sum(tail_pts, Vector()) / len(tail_pts)

    arm_data = bpy.data.armatures.new(profile + "-rig")
    arm = bpy.data.objects.new(profile + "-rig", arm_data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones

    add_bone(eb, "Root", (0, 0, 0), (0, 0.25, 0))
    add_bone(eb, "Hips", hips, spine, "Root")
    add_bone(eb, "Spine", spine, chest, "Hips", True)
    add_bone(eb, "Chest", chest, neck_base, "Spine", True)
    add_bone(eb, "Neck", neck_base, head_base, "Chest", True)
    add_bone(eb, "Head", head_base, head_tip, "Neck", True)

    # Tail chain (4 bones) from just behind the hips to the tip, through the mesh's centre line.
    tail_start = hips + Vector((0, 0.06 * (back - front), 0))
    tail_line = [tail_start]
    for i in range(1, 4):
        y = tail_start.y + (tail_tip.y - tail_start.y) * i / 4
        sl = [v for v in verts if abs(v.y - y) < 0.05 and v.z > 0.05 * H]
        if sl:
            c = sum(sl, Vector()) / len(sl)
            tail_line.append(Vector((c.x, y, c.z)))
        else:
            tail_line.append(tail_start.lerp(tail_tip, i / 4))
    tail_line.append(tail_tip)
    prev = "Hips"
    for i in range(4):
        add_bone(eb, "Tail%d" % (i + 1), tail_line[i], tail_line[i + 1], prev, i > 0)
        prev = "Tail%d" % (i + 1)

    # Legs: hip/shoulder socket above the foot at torso height, knee between, ankle near the ground.
    leg_names = []
    for i, f in enumerate(legs):
        side = "L" if f.x < 0 else "R"
        row = "F" if f.y < (leg_front + leg_back) / 2 else "B"
        if profile == "ant":
            row = ["F", "M", "B"][min(2, int(3 * (f.y - leg_front) / max(leg_back - leg_front, 1e-3)))]
        name = "Leg%s%s%d" % (row, side, i)
        top_z = max(body_z_min, (chest if row == "F" else hips).z - 0.05 * H)
        socket = Vector((f.x * 0.55, f.y, top_z))
        ankle = Vector((f.x, f.y, 0.10 * H))
        knee = socket.lerp(ankle, 0.5) + Vector((0, 0.04 * H if row == "F" else -0.04 * H, 0))
        toe = Vector((f.x, f.y - 0.04 * H, 0.0))
        add_bone(eb, name + "_Up", socket, knee, "Root")
        add_bone(eb, name + "_Low", knee, ankle, name + "_Up", True)
        add_bone(eb, name + "_Foot", ankle, toe, name + "_Low", True)
        leg_names.append(name)

    wings = []
    if profile == "drake":
        # Wing membranes: everything well above the shoulders and out to the side.
        for side, sgn in (("L", -1), ("R", 1)):
            wv = [v for v in verts if v.z > chest.z + 0.12 * H and sgn * v.x > 0.12]
            if len(wv) < 50:
                continue
            root = Vector((sgn * 0.10, chest.y + 0.02, chest.z + 0.10 * H))
            tip = max(wv, key=lambda v: (v - root).length)
            pts = [root]
            for t in (0.35, 0.7):
                p = root.lerp(tip, t)
                band = [v for v in wv if abs((v - root).length - (p - root).length) < 0.06]
                lead = max(band, key=lambda v: v.z) if band else p
                pts.append(Vector((p.x, p.y, max(p.z, lead.z - 0.03))))
            pts.append(tip.copy())
            prev = "Chest"
            for j in range(3):
                nm = "Wing%s%d" % (side, j + 1)
                add_bone(eb, nm, pts[j], pts[j + 1], prev, j > 0)
                prev = nm
            wings.append(side)

    bpy.ops.object.mode_set(mode='OBJECT')
    return arm, dict(H=H, legs=leg_names, wings=wings, contacts=[[round(c.x, 3), round(c.y, 3)] for c in legs],
                     length=back - front)


def skin(mesh_obj, arm):
    bpy.ops.object.select_all(action='DESELECT')
    mesh_obj.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    me = mesh_obj.data
    deform = [b.name for b in arm.data.bones if b.name != "Root"]
    for n in deform:
        if mesh_obj.vertex_groups.get(n) is None:
            mesh_obj.vertex_groups.new(name=n)
    rg = mesh_obj.vertex_groups.get("Root")
    if rg is not None:
        mesh_obj.vertex_groups.remove(rg)
    idx = {g.index: g.name for g in mesh_obj.vertex_groups}
    segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.data.bones if b.name != "Root"}

    def seg_d(p, a, b):
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        return (p - (a + ab * t)).length

    unweighted = 0
    for v in me.vertices:
        ws = [(idx[g.group], g.weight) for g in v.groups if g.weight > 1e-4 and idx.get(g.group) in segs]
        if not ws:
            unweighted += 1
            best = min(segs, key=lambda n: seg_d(v.co, *segs[n]))
            ws = [(best, 1.0)]
        ws.sort(key=lambda w: -w[1])
        ws = ws[:3]
        tot = sum(w for _, w in ws)
        for g in list(v.groups):
            mesh_obj.vertex_groups[g.group].remove([v.index])
        for n, w in ws:
            mesh_obj.vertex_groups[n].add([v.index], w / tot, 'REPLACE')
    return unweighted


# -------------------------------------------------------------------------------------------- clips
class Clip:
    """Keys world-axis rotations on pose bones, converted into each bone's local frame."""

    def __init__(self, arm, name, frames):
        self.arm, self.frames = arm, frames
        self.act = bpy.data.actions.new(name)
        self.act.use_fake_user = True
        arm.animation_data.action = self.act
        self.keys = collections.defaultdict(dict)  # bone -> frame -> quaternion
        self.locs = collections.defaultdict(dict)

    def rot(self, bone, frame, axis, deg):
        # Clip numbers are written as "positive = up" for the forward-pointing torso chain; a rotation
        # about +X turns a -Y-pointing bone downward, so flip it here (legs and tail need no flip).
        if tuple(axis) == X and bone in TORSO:
            deg = -deg
        # Wing values are written as "positive = up" (sg = +1 on the right wing, -1 on the left), but a
        # rotation about +Y swings the right wing down; flip it too (measured on the drake: the unflipped
        # strike raised the wings at impact, attack/idle span 1.126 against ModelQaTests' 1.1 limit).
        if tuple(axis) == Y and bone.startswith("Wing"):
            deg = -deg
        b = self.arm.data.bones[bone]
        m = b.matrix_local.to_3x3()
        local_axis = (m.inverted() @ Vector(axis)).normalized()
        q = Quaternion(local_axis, math.radians(deg))
        prev = self.keys[bone].get(frame, Quaternion())
        self.keys[bone][frame] = prev @ q

    def loc(self, bone, frame, offset):
        b = self.arm.data.bones[bone]
        m = b.matrix_local.to_3x3()
        self.locs[bone][frame] = m.inverted() @ Vector(offset)

    def bake(self):
        pb = self.arm.pose.bones
        # Key every bone, not just the animated ones: a bone without curves in this action would
        # export with whatever pose the previous clip left on it.
        bones = [p.name for p in pb]
        for n in bones:
            p = pb[n]
            p.rotation_mode = 'QUATERNION'
            fr = sorted(set(self.keys[n]) | {0, self.frames})
            for f in fr:
                p.rotation_quaternion = self.keys[n].get(f, Quaternion())
                p.keyframe_insert("rotation_quaternion", frame=f + 1)
            fl = sorted(set(self.locs[n]) | {0, self.frames})
            for f in fl:
                p.location = self.locs[n].get(f, Vector())
                p.keyframe_insert("location", frame=f + 1)
        for p in pb:  # leave the rig at rest for the next clip
            p.rotation_quaternion = Quaternion()
            p.location = Vector()
        for fc in self.act.fcurves:
            for k in fc.keyframe_points:
                k.interpolation = 'BEZIER'
                k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'
        self.act.frame_range = (1, self.frames + 1)
        return self.act


X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
TORSO = {"Hips", "Spine", "Chest", "Neck", "Head"}
# Conventions (model faces -Y, up +Z): in the clips below a positive X value pitches the torso chain
# (spine to head) UP (Clip.rot flips it), swings a downward leg BACK, and lifts the tail; a rotation
# about +Z turns toward +X; about +Y rolls.


def ease(t):
    return 0.5 - 0.5 * math.cos(math.pi * max(0.0, min(1.0, t)))


def author(arm, info, profile):
    H = info["H"]
    legs, wings = info["legs"], info["wings"]
    front_legs = [l for l in legs if "LegF" in l]
    back_legs = [l for l in legs if "LegB" in l]
    mid_legs = [l for l in legs if "LegM" in l]
    if arm.animation_data is None:
        arm.animation_data_create()
    acts = []

    def breathe(c, n, amp=1.0, look=0.0, head_low=0.0):
        for f in range(0, n + 1, 5):
            s = math.sin(2 * math.pi * f / n)
            c.rot("Spine", f, X, 1.5 * amp * s)
            c.rot("Chest", f, X, 1.0 * amp * s)
            c.rot("Neck", f, X, -1.5 * amp * s - head_low)
            c.rot("Head", f, X, 2.0 * amp * s)
            if look:
                c.rot("Neck", f, Z, look * math.sin(2 * math.pi * f / n))
            for i in range(1, 5):
                c.rot("Tail%d" % i, f, Z, 6 * amp * math.sin(2 * math.pi * f / n - 0.6 * i))
            for w in wings:
                sg = 1 if w == "R" else -1
                c.rot("Wing%s1" % w, f, Y, sg * 4 * amp * s)
            c.loc("Hips", f, (0, 0, 0.006 * H * s))
        # Hold the first frame's pose exactly at the loop seam.
        return c

    def strike(c, t0, t_hit, t1, power=1.0, side=0.0):
        """Rear back, lunge (head and chest forward/down), recover. Frames: start, impact, end."""
        wind = t0 + (t_hit - t0) // 2
        for b, up, dn in (("Chest", 6, -10), ("Neck", 14, -22), ("Head", 8, -12), ("Spine", 3, -6)):
            c.rot(b, wind, X, up * power)
            c.rot(b, t_hit, X, dn * power)
        c.rot("Neck", t_hit, Z, side * power)
        c.loc("Hips", wind, (0, 0.02 * H, -0.01 * H))
        c.loc("Hips", t_hit, (0, -0.04 * H * power, -0.02 * H))
        for l in front_legs:
            c.rot(l + "_Up", wind, X, 10 * power)
            c.rot(l + "_Up", t_hit, X, -14 * power)
            c.rot(l + "_Low", t_hit, X, 10 * power)
        for w in wings:
            sg = 1 if w == "R" else -1
            c.rot("Wing%s1" % w, wind, Y, sg * 25 * power)
            c.rot("Wing%s1" % w, t_hit, Y, -sg * 15 * power)
            c.rot("Wing%s2" % w, t_hit, Y, -sg * 10 * power)
        for i in range(1, 5):
            c.rot("Tail%d" % i, wind, X, 6)
            c.rot("Tail%d" % i, t_hit, Z, 10 * (1 if side >= 0 else -1))
        # Everything this strike moved is back at rest by t1, so a combo's next strike starts clean.
        moved = ["Chest", "Neck", "Head", "Spine"] + [l + s for l in front_legs for s in ("_Up", "_Low")]
        moved += ["Wing%s%d" % (w, j) for w in wings for j in (1, 2)] + ["Tail%d" % i for i in range(1, 5)]
        for b in moved:
            c.keys[b][t1] = Quaternion()
        c.locs["Hips"][t1] = Vector()

    def walk(c, n, stride=16.0):
        order = {}
        tripod = any(l[3] == "M" for l in legs)
        for l in legs:
            row, left = l[3], l[4] == "L"  # names are Leg<row><side><n>
            if tripod:  # six legs: front-left, middle-right and back-left move together
                order[l] = 0.5 if (row in "FB" and left) or (row == "M" and not left) else 0.0
            else:  # four legs, diagonal trot: front-left with back-right
                order[l] = 0.5 if (row == "F" and left) or (row == "B" and not left) else 0.0
        for f in range(0, n + 1, 3):
            t = f / n
            for l, ph in order.items():
                s = math.sin(2 * math.pi * (t + ph))
                lift = max(0.0, math.cos(2 * math.pi * (t + ph)))
                c.rot(l + "_Up", f, X, stride * s)
                c.rot(l + "_Low", f, X, -18 * lift)
            c.loc("Hips", f, (0, 0, 0.01 * H * math.sin(4 * math.pi * t)))
            c.rot("Neck", f, X, 2 * math.sin(4 * math.pi * t))
            for i in range(1, 5):
                c.rot("Tail%d" % i, f, Z, 8 * math.sin(2 * math.pi * t - 0.5 * i))
            for w in wings:
                sg = 1 if w == "R" else -1
                c.rot("Wing%s1" % w, f, Y, sg * 6 * math.sin(2 * math.pi * t))

    # --- idles -----------------------------------------------------------------------------------
    acts.append(breathe(Clip(arm, "Idle", 90), 90).bake())
    acts.append(breathe(Clip(arm, "Idle1", 75), 75, amp=1.2, look=8).bake())
    acts.append(breathe(Clip(arm, "Idle2", 105), 105, amp=0.8, head_low=4).bake())
    c = Clip(arm, "CombatIdle", 45)
    for f in range(0, 46, 5):
        s = math.sin(2 * math.pi * f / 45)
        c.rot("Chest", f, X, -4 + 1.5 * s)
        c.rot("Neck", f, X, -8 - 2 * s)
        c.rot("Head", f, X, 6 + 2 * s)
        c.loc("Hips", f, (0, 0, -0.015 * H + 0.004 * H * s))
        for i in range(1, 5):
            c.rot("Tail%d" % i, f, X, 5)
            c.rot("Tail%d" % i, f, Z, 10 * math.sin(2 * math.pi * f / 45 - 0.5 * i))
        for w in wings:
            sg = 1 if w == "R" else -1
            c.rot("Wing%s1" % w, f, Y, sg * (12 + 4 * s))
    for f in (0, 45):  # the seam: back to rest so blends into Idle stay clean
        c.keys["Chest"][f] = Quaternion()
        c.keys["Neck"][f] = Quaternion()
        c.keys["Head"][f] = Quaternion()
    acts.append(c.bake())

    # --- attacks ---------------------------------------------------------------------------------
    # Impact frames match MonsterModels.ImpactDelay (the shared library's measured hits, used by the game
    # for damage timing): Attack 1.07 s = frame 32, DoubleCombo 0.63 s = frame 19, TripleCombo 0.77 s =
    # frame 23 (its first hit) at 30 fps.
    c = Clip(arm, "Attack", 60)
    strike(c, 0, 32, 54)
    acts.append(c.bake())
    c = Clip(arm, "DoubleCombo", 75)
    strike(c, 0, 19, 32, 0.9, side=-12)
    strike(c, 32, 46, 68, 1.0, side=12)
    acts.append(c.bake())
    c = Clip(arm, "TripleCombo", 105)
    strike(c, 0, 23, 34, 0.8, side=-10)
    strike(c, 34, 48, 60, 0.8, side=10)
    strike(c, 60, 80, 100, 1.3)
    acts.append(c.bake())
    c = Clip(arm, "Skill1", 60)
    strike(c, 0, 28, 54, 1.2)
    acts.append(c.bake())
    c = Clip(arm, "Skill2", 75)
    strike(c, 0, 20, 36, 1.0, side=14)
    strike(c, 36, 52, 70, 1.1, side=-14)
    acts.append(c.bake())

    # --- hit, death, victory -----------------------------------------------------------------
    c = Clip(arm, "HitReaction", 36)
    for b, a in (("Chest", 10), ("Neck", 16), ("Head", 8), ("Spine", 5)):
        c.rot(b, 6, X, a)
        c.rot(b, 20, X, a * 0.3)
    c.loc("Hips", 6, (0, 0.04 * H, 0.01 * H))
    for w in wings:
        sg = 1 if w == "R" else -1
        c.rot("Wing%s1" % w, 6, Y, sg * 20)
    acts.append(c.bake())

    c = Clip(arm, "Dead", 70)
    c.rot("Neck", 12, X, 18)
    for f, k in ((30, 0.5), (50, 1.0), (70, 1.0)):
        c.rot("Root", f, Y, 82 * k)
        c.loc("Root", f, (0, 0, 0.12 * H * k))  # lift so the far flank does not sink into the floor
        c.rot("Neck", f, X, -20 * k)
        c.rot("Head", f, X, -10 * k)
        for l in legs:
            c.rot(l + "_Up", f, X, -12 * k)
            c.rot(l + "_Low", f, X, 20 * k)
        for i in range(1, 5):
            c.rot("Tail%d" % i, f, Z, 6 * k)
        for w in wings:
            sg = 1 if w == "R" else -1
            c.rot("Wing%s1" % w, f, Y, -sg * 30 * k)
    # Dead holds its last pose (no return to rest): drop the implicit rest key at the end.
    act = c.bake()
    acts.append(act)

    c = Clip(arm, "Victory", 120)
    for f, k in ((20, 1.0), (60, 1.0), (85, 0.6), (110, 0.0)):
        c.rot("Neck", f, X, 30 * k)
        c.rot("Head", f, X, 18 * k)
        c.rot("Chest", f, X, 8 * k)
        for w in wings:
            sg = 1 if w == "R" else -1
            c.rot("Wing%s1" % w, f, Y, sg * 30 * k)
            c.rot("Wing%s2" % w, f, Y, sg * 12 * k)
        for i in range(1, 5):
            c.rot("Tail%d" % i, f, X, 10 * k)
    acts.append(c.bake())

    # --- locomotion --------------------------------------------------------------------------
    c = Clip(arm, "Walking", 36)
    walk(c, 36, 14)
    acts.append(c.bake())
    c = Clip(arm, "Running", 22)
    walk(c, 22, 24)
    acts.append(c.bake())
    c = Clip(arm, "RegularJump", 45)
    c.loc("Hips", 10, (0, 0, -0.03 * H))
    c.loc("Hips", 22, (0, 0, 0.06 * H))
    for l in legs:
        c.rot(l + "_Up", 10, X, -10)
        c.rot(l + "_Low", 10, X, 16)
        c.rot(l + "_Up", 22, X, 12)
    acts.append(c.bake())

    # Dead: replace the closing rest key with its final pose.
    for fc in act.fcurves:
        pts = fc.keyframe_points
        if len(pts) >= 2 and int(pts[-1].co.x) == 71:
            pts[-1].co.y = pts[-2].co.y
    return acts


# --------------------------------------------------------------------------------------------- main
def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    src, out_fbx, profile = argv[0], argv[1], argv[2]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps, sc.render.fps_base = FPS, 1.0
    bpy.ops.import_scene.gltf(filepath=src, merge_vertices=True)
    mesh = next(o for o in sc.objects if o.type == 'MESH')
    for o in list(sc.objects):
        if o.type not in ('MESH',):
            bpy.data.objects.remove(o, do_unlink=True)
    if mesh.parent is not None:
        mw = mesh.matrix_world.copy()
        mesh.parent = None
        mesh.matrix_world = mw

    arm, info = build(profile, mesh)
    unweighted = skin(mesh, arm)

    # Base colour texture next to the FBX (the game builds its own material).
    tex_out = None
    for img in bpy.data.images:
        if img.size[0] >= 512 and ("base" in img.name.lower() or "color" in img.name.lower() or tex_out is None):
            tex_out = os.path.splitext(out_fbx)[0] + "-base.jpg"
            img.filepath_raw = tex_out
            img.file_format = 'JPEG'
            img.save()
            if "base" in img.name.lower() or "color" in img.name.lower():
                break

    acts = author(arm, info, profile)

    mesh.data.materials.clear()
    arm.animation_data.action = next(a for a in acts if a.name == "Idle")
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=1.0,
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
    )
    summary = {
        "out": out_fbx,
        "profile": profile,
        "bones": [b.name for b in arm.data.bones],
        "clips": {a.name: [round(a.frame_range[0]), round(a.frame_range[1])] for a in acts},
        "contacts": info["contacts"],
        "wings": info["wings"],
        "height": round(info["H"], 3),
        "tris": sum(p.loop_total - 2 for p in mesh.data.polygons),
        "unweighted_filled": unweighted,
        "texture": tex_out,
    }
    print("SUMMARY " + json.dumps(summary))


if __name__ == "__main__":
    main()

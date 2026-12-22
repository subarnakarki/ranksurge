"""Library: skeletons, surface-following skin weights, posing and FBX export for hand-placed creature rigs.

Used by rig_custom_monster.py; not run on its own. Everything is plain numpy except load_glb and export.
Space: the creature faces -Y, up is +Z, its left side is +X. Rotations are written about the model's own axes at rest:
  +X leans an upright body forward (and swings a hanging limb back), +Y leans it to its left, +Z turns it to its left.
"""
import numpy as np
from scipy.sparse import coo_matrix, diags
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

X, Y, Z = np.eye(3)


def axis_rot(axis, deg):
    a = np.radians(deg)
    x, y, z = axis
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + np.sin(a) * k + (1 - np.cos(a)) * k @ k


def unit(v):
    return v / max(np.linalg.norm(v), 1e-9)


def keys(f, pts):
    """Eased value at frame f through [(frame, value), ...]; flat at every key and outside the range."""
    if f <= pts[0][0]:
        return pts[0][1]
    for (a, va), (b, vb) in zip(pts, pts[1:]):
        if f <= b:
            t = (f - a) / (b - a)
            return va + (vb - va) * (0.5 - 0.5 * np.cos(np.pi * t))
    return pts[-1][1]


class Rig:
    def __init__(self):
        self.names, self.parent, self.head, self.tail = [], {}, {}, {}

    def bone(self, name, parent, head, tail):
        self.names.append(name)
        self.parent[name] = parent
        self.head[name], self.tail[name] = np.array(head, float), np.array(tail, float)

    def chain(self, names, parent, pts):
        for n, a, b in zip(names, pts, pts[1:]):
            self.bone(n, parent, a, b)
            parent = n


class Pose:
    """One frame: rotations and offsets relative to rest, plus planted-limb targets."""

    def __init__(self, rig):
        self.rig, self.R, self.T, self.limbs, self.level = rig, {}, {}, [], {}

    def rot(self, bone, axis, deg):
        self.R[bone] = axis_rot(axis, deg) @ self.R.get(bone, np.eye(3))

    def move(self, bone, v):
        self.T[bone] = self.T.get(bone, np.zeros(3)) + np.array(v, float)

    def plant(self, upper, lower, end, offset=(0, 0, 0), pitch=0.0):
        """Puts lower's tail at its rest place + offset by bending upper/lower; end (or None) keeps its rest direction.
        Targets ride on Root, so tipping Root over (a death) carries the legs along."""
        self.limbs.append((upper, lower, end, np.array(offset, float), pitch))

    def hold(self, bone, amount, R=None):
        """Turns the bone back toward its rest direction (or R) by 0..1 whatever its parents do."""
        self.level[bone] = (amount, np.eye(3) if R is None else R)

    def solve(self):
        """bone -> (3x3, translation) taking rest positions to posed positions."""
        rig, G = self.rig, {}
        upper = {l[0]: l for l in self.limbs}
        fixed = {}
        for n in rig.names:
            p = rig.parent[n]
            PR, Pt = G[p] if p else (np.eye(3), np.zeros(3))
            h = rig.head[n]
            pos = PR @ (h + self.T.get(n, 0)) + Pt
            if n in upper:
                _, lo, end, off, pitch = upper[n]
                fixed.update(self._two_bone(n, lo, end, pos, off, pitch, G["Root"]))
            R = fixed.get(n)
            if R is None:
                R = PR @ self.R.get(n, np.eye(3))
                if n in self.level:
                    k, want = self.level[n]
                    R = blend(R, want @ self.R.get(n, np.eye(3)), k)
            G[n] = (R, pos - R @ h)
        return G

    def _two_bone(self, up, lo, end, start, off, pitch, root):
        rig = self.rig
        a, b, c = rig.head[up], rig.head[lo], rig.tail[lo]
        la, lb = np.linalg.norm(b - a), np.linalg.norm(c - b)
        RR, Rt = root
        target = RR @ (c + off) + Rt
        d = target - start
        dist = np.clip(np.linalg.norm(d), abs(la - lb) + 1e-3, (la + lb) * 0.999)
        x0, x1 = unit(c - a), unit(d)
        pole = (b - a) - x0 * ((b - a) @ x0)
        pole = unit(pole)
        p1 = RR @ pole
        p1 = unit(p1 - x1 * (p1 @ x1))
        ca = np.clip((la * la + dist * dist - lb * lb) / (2 * la * dist), -1, 1)
        knee = start + x1 * la * ca + p1 * la * np.sqrt(1 - ca * ca)
        foot = start + x1 * dist

        def frame(v, n):
            v = unit(v)
            n = unit(n - v * (n @ v))
            return np.stack([v, n, np.cross(v, n)], 1)
        n0, n1 = np.cross(x0, pole), np.cross(x1, p1)
        out = {up: frame(knee - start, n1) @ frame(b - a, n0).T, lo: frame(foot - knee, n1) @ frame(c - b, n0).T}
        if end:
            out[end] = RR @ axis_rot(X, pitch)
        return out


def blend(A, B, k):
    """The rotation a fraction k of the way from A to B."""
    D = A.T @ B
    ang = np.arccos(np.clip((np.trace(D) - 1) / 2, -1, 1))
    if ang < 1e-6 or k == 0:
        return A
    if ang > np.pi - 1e-3:
        w, v = np.linalg.eigh((D + D.T) / 2)
        axis = v[:, -1]
    else:
        axis = np.array([D[2, 1] - D[1, 2], D[0, 2] - D[2, 0], D[1, 0] - D[0, 1]]) / (2 * np.sin(ang))
    return A @ axis_rot(axis, np.degrees(ang * k))


def skinned(V, W, names, G):
    out = np.zeros_like(V)
    for j, n in enumerate(names):
        w = W[:, j]
        q = w > 0
        if q.any():
            R, t = G[n]
            out[q] += w[q, None] * (V[q] @ R.T + t)
    return out


# ------------------------------------------------------------------------------------------------ mesh and weights
def load_glb(path):
    """(object, vertices, edges) with coincident vertices linked, so no seam can open."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path, merge_vertices=True)
    o = next(o for o in bpy.data.objects if o.type == 'MESH')
    mw = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = mw
    for other in [x for x in bpy.data.objects if x is not o]:
        bpy.data.objects.remove(other)
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o, *arrays(o)


def arrays(o):
    V = np.array([v.co[:] for v in o.data.vertices])
    E = np.array([e.vertices[:] for e in o.data.edges])
    near = cKDTree(V).query_pairs(1.5e-3, output_type='ndarray')
    return V, np.r_[E, near]


def seg_dist(V, a, b):
    ab = b - a
    t = np.clip((V - a) @ ab / max(ab @ ab, 1e-9), 0, 1)
    return np.linalg.norm(V - (a + t[:, None] * ab), axis=1)


def weights(rig, V, E, radius=None, only=None, rigid=(), smooth=12, soft=()):
    """Skin weights, vertices x bones.
    radius: bone -> body thickness taken off its distance.  only: bone -> mask function of V limiting its vertices.
    rigid: bones whose vertices never blend.  soft: [(bones, extra passes)] for wide bends."""
    radius, only = radius or {}, only or {}
    N, B = len(V), len(rig.names)
    D = np.full((N, B), np.inf)
    for j, n in enumerate(rig.names):
        if n == "Root":
            continue
        D[:, j] = seg_dist(V, rig.head[n], rig.tail[n]) - radius.get(n, 0)
        if n in only:
            D[~only[n](V), j] = np.inf
    label = D.argmin(1)
    A = coo_matrix((np.ones(2 * len(E)), (np.r_[E[:, 0], E[:, 1]], np.r_[E[:, 1], E[:, 0]])), shape=(N, N)).tocsr()
    A.data[:] = 1
    for _ in range(4):      # stray patches go to the bone that surrounds them
        same = label[E[:, 0]] == label[E[:, 1]]
        e = E[same]
        _, comp = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(N, N)))
        size = np.bincount(comp)
        best = {}
        for c in np.unique(comp):
            l = label[np.argmax(comp == c)]
            if size[c] > size[best.get(l, c)] or l not in best:
                best[l] = c
        stray = ~np.isin(comp, list(best.values()))
        if not stray.any():
            break
        onehot = coo_matrix((np.ones(N), (np.arange(N), label)), shape=(N, B)).tocsr()
        border = np.zeros((comp.max() + 1, B))
        other = E[~same]
        for u, v in ((0, 1), (1, 0)):
            np.add.at(border, (comp[other[:, u]], label[other[:, v]]), 1)
        for c in np.unique(comp[stray]):
            if border[c].any():
                label[comp == c] = border[c].argmax()
    W = np.zeros((N, B))
    W[np.arange(N), label] = 1
    P = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    hard = np.isin(label, [rig.names.index(n) for n in rigid])
    H = W[hard].copy()
    for _ in range(smooth):
        W = 0.5 * W + 0.5 * (P @ W)
        W[hard] = H
    for bones, n in soft:
        q = np.isin(label, [rig.names.index(b) for b in bones])
        for _ in range(n):
            W[q] = (0.5 * W + 0.5 * (P @ W))[q]
    drop = np.argsort(-W, 1)[:, 4:]
    np.put_along_axis(W, drop, 0, 1)
    W[W < 0.01] = 0
    W /= W.sum(1, keepdims=True)
    twin = cKDTree(V).query_pairs(1.5e-3, output_type='ndarray')
    if len(twin):
        _, g = connected_components(coo_matrix((np.ones(len(twin)), (twin[:, 0], twin[:, 1])), shape=(N, N)))
        first = np.zeros(g.max() + 1, int)
        first[g[::-1]] = np.arange(N)[::-1]
        W = W[first[g]]
    return W, label


# -------------------------------------------------------------------------------------------------------- export
def export(o, rig, W, clips, height, fbx, jpg):
    """clips: name -> list of solved frames. Scales the model to `height` and writes the FBX and base colour."""
    import bpy
    from mathutils import Matrix, Vector
    me = o.data
    V = np.array([v.co[:] for v in me.vertices])
    lo, s = V[:, 2].min(), height / np.ptp(V[:, 2])
    base = np.array([0, 0, lo])
    me.vertices.foreach_set("co", ((V - base) * s).ravel())
    me.update()
    sc = bpy.context.scene
    sc.render.fps, sc.render.fps_base = 30, 1.0
    arm = bpy.data.objects.new("Armature", bpy.data.armatures.new("Armature"))
    sc.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for n in rig.names:
        b = arm.data.edit_bones.new(n)
        b.head, b.tail = Vector((rig.head[n] - base) * s), Vector((rig.tail[n] - base) * s)
        if rig.parent[n]:
            b.parent = arm.data.edit_bones[rig.parent[n]]
    bpy.ops.object.mode_set(mode='OBJECT')
    o.name = me.name = "model"
    for j, n in enumerate(rig.names):
        g = o.vertex_groups.new(name=n)
        for i in np.nonzero(W[:, j])[0]:
            g.add([int(i)], float(W[i, j]), 'REPLACE')
    o.parent = arm
    o.modifiers.new("Armature", 'ARMATURE').object = arm
    arm.animation_data_create()
    rest = {n: np.array(arm.data.bones[n].matrix_local.to_3x3()) for n in rig.names}
    acts = {}
    for name, frames in clips.items():
        act = acts[name] = bpy.data.actions.new(name)
        act.use_fake_user = True
        nf = len(frames)
        for n in rig.names:
            p = rig.parent[n]
            Q, L, prev = np.zeros((nf, 4)), np.zeros((nf, 3)), None
            for f, G in enumerate(frames):
                R, t = G[n]
                PR, Pt = G[p] if p else (np.eye(3), np.zeros(3))
                local = PR.T @ R
                off = PR.T @ (R @ rig.head[n] + t - Pt) - rig.head[n]
                q = Matrix((rest[n].T @ local @ rest[n]).tolist()).to_quaternion()
                if prev is not None and prev.dot(q) < 0:
                    q.negate()
                prev = q
                Q[f], L[f] = q[:], rest[n].T @ off * s
            arm.pose.bones[n].rotation_mode = 'QUATERNION'
            for path, data in (("rotation_quaternion", Q), ("location", L)):
                for i in range(data.shape[1]):
                    c = act.fcurves.new(f'pose.bones["{n}"].{path}', index=i, action_group=n)
                    c.keyframe_points.add(nf)
                    c.keyframe_points.foreach_set("co", np.stack([np.arange(1, nf + 1), data[:, i]], 1).ravel())
                    c.keyframe_points.foreach_set("interpolation", [1] * nf)
                    c.update()
        act.frame_range = (1, nf)
    img = max(bpy.data.images, key=lambda i: i.size[0])
    img.filepath_raw, img.file_format = jpg, 'JPEG'
    img.save()
    me.materials.clear()
    arm.animation_data.action = acts["Idle"]
    sc.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=fbx, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=True,
                             bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_simplify_factor=0.2, axis_forward='-Z', axis_up='Y', apply_unit_scale=True)

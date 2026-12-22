"""Library: read a rigged game FBX into numpy, pose it, and rewrite one take in place without touching anything else.

Used by author_deaths.py. Space and rotation conventions are creature_rig.py's (faces -Y, up +Z, left +X, metres).
Works on the binary FBX 7.4 files Blender's exporter writes, where every bone has T, R and S curves in every take.
"""
import os
import struct
import sys
import zlib
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import fbx_raw as raw
from creature_rig import Rig

TICKS = 46186158000                                     # FBX time units per second
AXES = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float) / 100     # FBX world (Y up, cm) to ours
TYPES = {b'd': 'f8', b'f': 'f4', b'i': 'i4', b'l': 'i8', b'b': 'i1'}


def props(node):
    b, p, out = node.props_raw, 0, []
    for _ in range(node.nprops):
        t, p = b[p:p + 1], p + 1
        if t in TYPES:
            n, enc, size = struct.unpack_from('<3I', b, p)
            data = b[p + 12:p + 12 + size]
            out.append(np.frombuffer(zlib.decompress(data) if enc else data, '<' + TYPES[t], n))
            p += 12 + size
        elif t in (b'S', b'R'):
            n = struct.unpack_from('<I', b, p)[0]
            out.append(bytes(b[p + 4:p + 4 + n]))
            p += 4 + n
        else:
            f = {b'Y': '<h', b'C': '<?', b'I': '<i', b'F': '<f', b'D': '<d', b'L': '<q'}[t]
            out.append(struct.unpack_from(f, b, p)[0])
            p += struct.calcsize(f)
    return out


def set_array(node, code, values):
    data = np.asarray(values, '<' + TYPES[code]).tobytes()
    z = zlib.compress(data, 6)
    node.props_raw = code + struct.pack('<3I', len(values), 1, len(z)) + z
    node.nprops = 1


def child(node, name):
    return next((c for c in node.children if c.name == name), None)


def euler(r):
    x, y, z = np.radians(r)
    cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    return np.array([[cy * cz, sx * sy * cz - cx * sz, cx * sy * cz + sx * sz],
                     [cy * sz, sx * sy * sz + cx * cz, cx * sy * sz - sx * cz], [-sy, sx * cy, cx * cy]])


def to_euler(R, near):
    """XYZ euler degrees for R, the branch closest to `near` so curves stay continuous."""
    y = np.arcsin(np.clip(-R[2, 0], -1, 1))
    if abs(np.cos(y)) > 1e-5:
        a = np.array([np.arctan2(R[2, 1], R[2, 2]), y, np.arctan2(R[1, 0], R[0, 0])])
    else:
        a = np.array([np.arctan2(-R[1, 2], R[1, 1]), y, 0])
    best = None
    for c in (a, np.array([a[0] + np.pi, np.pi - a[1], a[2] + np.pi])):
        c = np.degrees(c)
        c += 360 * np.round((near - c) / 360)
        if best is None or np.abs(c - near).sum() < np.abs(best - near).sum():
            best = c
    return best


def trs(t, r, s):
    M = np.eye(4)
    M[:3, :3] = euler(r) * np.array(s)
    M[:3, 3] = t
    return M


class Actor:
    def __init__(self, path):
        self.path = path
        self.header, self.roots, self.tail_bytes, self.ver = raw.rw_parse(open(path, 'rb').read())
        objects = next(r for r in self.roots if r.name == "Objects")
        links = next(r for r in self.roots if r.name == "Connections")
        self.obj = {props(o)[0]: o for o in objects.children if o.nprops}
        up, down = {}, {}
        for c in links.children:
            p = props(c)
            up.setdefault(p[1], []).append((p[2], p[3].decode() if len(p) > 3 else ""))
            down.setdefault(p[2], []).append((p[1], p[3].decode() if len(p) > 3 else ""))
        self.up, self.down = up, down
        kind = lambda i: self.obj[i].name if i in self.obj else ""
        self.kind = kind
        name = lambda i: props(self.obj[i])[1].split(b'\0')[0].decode()
        self.models = {i: name(i) for i in self.obj if kind(i) == "Model"}
        self.lcl = {i: self._lcl(self.obj[i]) for i in self.models}
        self.parent = {i: next((u for u, _ in up.get(i, []) if u in self.models), None) for i in self.models}
        limb = [i for i in self.models if props(self.obj[i])[2] == b'LimbNode']
        self.bones = []
        while len(self.bones) < len(limb):
            self.bones += [i for i in limb if i not in self.bones and (self.parent[i] not in limb or self.parent[i] in self.bones)]
        self.takes, self.decoded = {}, {}
        for i in self.obj:
            if kind(i) == "AnimationStack":
                self.takes[name(i).rsplit("|", 1)[-1]] = next(d for d, _ in down[i] if kind(d) == "AnimationLayer")
        self._mesh()

    @staticmethod
    def _lcl(node):
        out = {"Lcl Translation": np.zeros(3), "Lcl Rotation": np.zeros(3), "Lcl Scaling": np.ones(3)}
        for q in child(node, "Properties70").children:
            p = props(q)
            if p[0].decode() in out:
                out[p[0].decode()] = np.array(p[4:7], float)
        return [out["Lcl Translation"], out["Lcl Rotation"], out["Lcl Scaling"]]

    def _mesh(self):
        geo = next(i for i in self.obj if self.kind(i) == "Geometry")
        g = self.obj[geo]
        self.V0 = props(child(g, "Vertices"))[0].reshape(-1, 3)
        idx = props(child(g, "PolygonVertexIndex"))[0]
        uvn = child(g, "LayerElementUV")
        uv = props(child(uvn, "UV"))[0].reshape(-1, 2)
        ui = child(uvn, "UVIndex")
        ui = props(ui)[0] if ui else np.arange(len(idx))
        tri, tuv, poly = [], [], []
        for k, v in enumerate(idx):
            poly.append(k)
            if v < 0:
                for a in range(1, len(poly) - 1):
                    t = [poly[0], poly[a], poly[a + 1]]
                    tri.append([idx[q] if idx[q] >= 0 else ~idx[q] for q in t])
                    tuv.append([ui[q] for q in t])
                poly = []
        self.T, self.UV = np.array(tri), uv[np.array(tuv)]
        skin = next(d for d, _ in self.down[geo] if self.kind(d) == "Deformer")
        self.names = [self.models[i] for i in self.bones]
        self.W, self.bind = np.zeros((len(self.V0), len(self.bones))), {}
        for c, _ in self.down[skin]:
            b = next(d for d, _ in self.down[c] if d in self.models)
            n = self.obj[c]
            self.bind[b] = props(child(n, "Transform"))[0].reshape(4, 4).T
            if child(n, "Indexes"):
                self.W[props(child(n, "Indexes"))[0], self.bones.index(b)] = props(child(n, "Weights"))[0]
        self.W /= np.maximum(self.W.sum(1, keepdims=True), 1e-9)

    def curves(self, take):
        """bone id -> [T, R, S] -> [x, y, z] curve nodes of one take."""
        out = {}
        for cn, _ in self.down[self.takes[take]]:
            for target, prop in self.up[cn]:
                if target in self.models and prop.startswith("Lcl"):
                    slot = ["Lcl Translation", "Lcl Rotation", "Lcl Scaling"].index(prop)
                    ch = {p[-1]: self.obj[c] for c, p in self.down[cn]}
                    out.setdefault(target, [None] * 3)[slot] = [ch["X"], ch["Y"], ch["Z"]]
        return out

    def globals(self, take=None, seconds=0.0):
        """model id -> 4x4 world matrix (FBX space), of a take at a time or of the stored pose."""
        if take not in self.decoded:
            self.decoded[take] = {b: [[(props(child(c, "KeyTime"))[0], props(child(c, "KeyValueFloat"))[0]) for c in ax or []] for ax in s]
                                  for b, s in (self.curves(take) if take else {}).items()}
        cur = self.decoded[take]
        G = {}

        def world(i):
            if i is None:
                return np.eye(4)
            if i not in G:
                t = [v.copy() for v in self.lcl[i]]
                for s, ax in enumerate(cur.get(i, [])):
                    for k, c in enumerate(ax):
                        t[s][k] = np.interp(seconds * TICKS, *c)
                G[i] = world(self.parent[i]) @ trs(*t)
            return G[i]
        for i in self.models:
            world(i)
        return G

    def length(self, take):
        c = next(iter(self.curves(take).values()))
        return max(props(child(a, "KeyTime"))[0][-1] for a in c[1]) / TICKS

    def skin(self, G):
        out = np.zeros_like(self.V0)
        for j, b in enumerate(self.bones):
            q = self.W[:, j] > 0
            if q.any():
                M = G[b] @ self.bind[b]
                out[q] += self.W[q, j, None] * (self.V0[q] @ M[:3, :3].T + M[:3, 3])
        return out @ AXES.T

    def rig(self):
        """A creature_rig.Rig standing in Idle frame 1, under a virtual @ground bone at the origin."""
        self.base = self.globals("Idle", 0)
        r = Rig()
        r.bone("@ground", None, (0, 0, 0), (0, .1, 0))
        head = {b: AXES @ self.base[b][:3, 3] for b in self.bones}
        for b in self.bones:
            kids = [k for k in self.bones if self.parent[k] == b]
            tail = head[kids[0]] if kids else head[b] + [0, 0, .02]
            r.bone(self.models[b], self.models[self.parent[b]] if self.parent[b] in self.bones else "@ground", head[b], tail)
        self.V = self.skin(self.base)
        self.parts = []             # per bone: its vertices, their weights and where it alone would put them in the stance
        for j, b in enumerate(self.bones):
            q = np.nonzero(self.W[:, j] > 0)[0]
            M = AXES @ (self.base[b] @ self.bind[b])[:3]
            self.parts.append((self.names[j], q, self.W[q, j, None], self.V0[q] @ M[:, :3].T + M[:, 3]))
        self.floor = self.skin(self.globals())[:, 2].min()       # MonsterModel3D grounds the model by its stored pose
        return r

    def posed(self, G):
        """Vertices for solved poses (bone name -> (R, t, ...)) from the rig() stance."""
        out = np.zeros_like(self.V0)
        for n, q, w, P in self.parts:
            out[q] += w * (P @ G[n][0].T + G[n][1])
        return out

    def rewrite(self, take, frames, fps=30):
        """Replaces a take with solved poses (bone name -> (R, t, scale) from the rig() stance)."""
        inv = np.linalg.inv(AXES)
        cur = self.curves(take)
        missing = [self.models[b] for b in self.bones if b not in cur or None in cur[b]]
        if missing:
            raise SystemExit("take %s has no curves for %s" % (take, missing))
        n = len(frames)
        times = (np.arange(n) * TICKS // fps).astype('i8')
        data = {b: np.zeros((3, 3, n)) for b in self.bones}
        near = {b: self.lcl[b][1] for b in self.bones}
        still = self.globals("Idle", 0)
        for f, G in enumerate(frames):
            W = dict(still)
            for b in self.bones:
                R, t, s = G[self.models[b]]
                D = np.eye(4)
                D[:3, :3] = inv @ R @ AXES * s
                D[:3, 3] = inv @ t
                W[b] = D @ self.base[b]
            for b in self.bones:
                L = np.linalg.inv(W[self.parent[b]]) @ W[b] if self.parent[b] else W[b]
                s = np.linalg.norm(L[:3, :3], axis=0)
                near[b] = to_euler(L[:3, :3] / s, near[b])
                data[b][:, :, f] = L[:3, 3], near[b], s
        for b in self.bones:
            for s in range(3):
                for k in range(3):
                    c, v = cur[b][s][k], data[b][s, k]
                    set_array(child(c, "KeyTime"), b'l', times)
                    set_array(child(c, "KeyValueFloat"), b'f', v)
                    set_array(child(c, "KeyAttrRefCount"), b'i', [n])
        self.decoded.pop(take, None)
        end = int(times[-1])
        stack = next(i for i in self.obj if self.kind(i) == "AnimationStack" and self.takes[take] in [d for d, _ in self.down[i]])
        for q in child(self.obj[stack], "Properties70").children:
            if props(q)[0] in (b'LocalStop', b'ReferenceStop'):
                q.props_raw = q.props_raw[:-8] + struct.pack('<q', end)
        for t in next(r for r in self.roots if r.name == "Takes").children:
            if t.name == "Take" and props(t)[0].decode().rsplit("|", 1)[-1] == take:
                for q in t.children:
                    if q.name in ("LocalTime", "ReferenceTime"):
                        q.props_raw = q.props_raw[:-8] + struct.pack('<q', end)

    def save(self, path):
        for r in self.roots:
            raw._rw_compute_length(r, self.ver >= 7500)
        with open(path, 'wb') as fh:
            fh.write(raw.rw_serialize(self.header, self.roots, self.tail_bytes, self.ver))

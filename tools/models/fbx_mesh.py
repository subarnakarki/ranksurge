"""Read and edit the mesh and skin of a shipped hunter FBX without Blender.

A Blender round trip re-bakes every clip and drops the BindPose take. For a
repair that only touches skin weights or a few faces that is needless risk, so
this edits those arrays in the binary and copies every other byte: clips, bind
pose, bones and takes come out identical. The byte-exact re-writer is the one
in normalize_stored_pose.py, copied because that script runs on import.

    f = Fbx(path); f.V (n,3), f.polys, f.W (n, bones), f.bones, f.link (bind)
    f.set_weights(W); f.delete_polys(mask); f.move_verts(V); f.save(out)
"""

import struct
import zlib

import numpy as np


class RwNode:
    __slots__ = ("name", "props_raw", "nprops", "children", "length", "sentinel")

    def __init__(self, name, props_raw, nprops, children, length, sentinel):
        self.name = name
        self.props_raw = props_raw
        self.nprops = nprops
        self.children = children
        self.length = length
        self.sentinel = sentinel  # record ends with the null-record bytes


def _rw_prop_size(data, pos):
    t = chr(data[pos])
    pos += 1
    if t == "Y":
        return pos + 2
    if t == "C":
        return pos + 1
    if t == "I" or t == "F":
        return pos + 4
    if t == "D" or t == "L":
        return pos + 8
    if t in "SR":
        n = struct.unpack("<I", data[pos:pos + 4])[0]
        return pos + 4 + n
    if t in "fdlib":
        n, enc, clen = struct.unpack("<III", data[pos:pos + 12])
        esz = {"f": 4, "d": 8, "l": 8, "i": 4, "b": 1}[t]
        return pos + 12 + (clen if enc else n * esz)
    raise ValueError("bad prop type %r at %d" % (t, pos - 1))


def _rw_parse_node(data, pos, wide):
    start = pos
    if wide:
        end_off, nprops, plen = struct.unpack("<QQQ", data[pos:pos + 24])
        pos += 24
        sentinel_len = 25
    else:
        end_off, nprops, plen = struct.unpack("<III", data[pos:pos + 12])
        pos += 12
        sentinel_len = 13
    if end_off == 0:
        return None, pos
    nlen = data[pos]
    pos += 1
    name = data[pos:pos + nlen].decode("utf-8", "replace")
    pos += nlen
    props_start = pos
    for _ in range(nprops):
        pos = _rw_prop_size(data, pos)
    props_raw = data[props_start:pos]
    if pos - props_start != plen:
        raise ValueError("prop list length mismatch at %d" % start)
    children = []
    sentinel = False
    hdr = 24 if wide else 12
    while pos < end_off:
        if pos + hdr + 1 <= end_off and data[pos:pos + hdr + 1] == b"\x00" * (hdr + 1):
            sentinel = True
            pos += sentinel_len
            break
        child, pos = _rw_parse_node(data, pos, wide)
        if child is None:
            sentinel = True
            break
        children.append(child)
    if pos != end_off:
        raise ValueError("node %s at %d: consumed to %d, end_off %d" % (name, start, pos, end_off))
    return RwNode(name, props_raw, nprops, children, end_off - start, sentinel), end_off


def rw_parse(data):
    ver = struct.unpack("<I", data[23:27])[0]
    wide = ver >= 7500
    roots = []
    pos = 27
    while pos < len(data):
        node, pos = _rw_parse_node(data, pos, wide)
        if node is None:
            return data[:27], roots, data[pos - (24 if wide else 12):], ver
        roots.append(node)
    return data[:27], roots, b"", ver


def _rw_emit(node, pos, wide):
    hdr = 24 if wide else 12
    end = pos + node.length
    if wide:
        head = struct.pack("<QQQ", end, node.nprops, len(node.props_raw))
    else:
        head = struct.pack("<III", end, node.nprops, len(node.props_raw))
    name_b = node.name.encode("utf-8")
    out = [head, bytes([len(name_b)]), name_b, node.props_raw]
    cur = pos + hdr + 1 + len(name_b) + len(node.props_raw)
    for ch in node.children:
        out.append(_rw_emit(ch, cur, wide))
        cur += ch.length
    if node.sentinel:
        out.append(b"\x00" * (25 if wide else 13))
        cur += 25 if wide else 13
    blob = b"".join(out)
    if len(blob) != node.length or cur != end:
        raise ValueError("node %s length %d != declared %d" % (node.name, len(blob), node.length))
    return blob


def rw_serialize(header, roots, tail, ver):
    wide = ver >= 7500
    out = [header]
    pos = 27
    for r in roots:
        out.append(_rw_emit(r, pos, wide))
        pos += r.length
    out.append(tail)
    return b"".join(out)


def _rw_compute_length(node, wide):
    hdr = 24 if wide else 12
    total = hdr + 1 + len(node.name.encode("utf-8")) + len(node.props_raw)
    for ch in node.children:
        total += _rw_compute_length(ch, wide)
    if node.sentinel:
        total += 25 if wide else 13
    node.length = total
    return total

DT = {"d": "<f8", "f": "<f4", "i": "<i4", "l": "<i8", "b": "u1"}


def props(node):
    """Decoded property list of a node (arrays as numpy)."""
    raw, pos, out = node.props_raw, 0, []
    for _ in range(node.nprops):
        t, end = chr(raw[pos]), _rw_prop_size(raw, pos)
        b = raw[pos + 1:end]
        if t in DT and t in "dfilb":
            n, enc, clen = struct.unpack("<III", b[:12])
            d = b[12:]
            out.append(np.frombuffer(zlib.decompress(d) if enc else d, DT[t], n).copy())
        elif t in "SR":
            out.append(bytes(b[4:]))
        else:
            out.append(struct.unpack({"Y": "<h", "C": "<?", "I": "<i", "D": "<d", "L": "<q", "F": "<f"}[t], b)[0])
        pos = end
    return out


def set_array(node, arr):
    """Replace a node's single array property, keeping its element type."""
    t = chr(node.props_raw[0])
    data = np.asarray(arr).astype(DT[t]).tobytes()
    z = zlib.compress(data, 6)
    node.props_raw = t.encode() + struct.pack("<III", len(arr), 1, len(z)) + z


def set_props(node, vals):
    """Replace a node's plain properties, keeping each one's element type."""
    raw, pos, out = node.props_raw, 0, b""
    for i in range(max(node.nprops, len(vals))):
        t = chr(raw[pos]) if i < node.nprops else "D"
        if i < node.nprops:
            pos = _rw_prop_size(raw, pos)
        v = vals[i]
        if t in "SR":
            out += t.encode() + struct.pack("<I", len(v)) + v
        else:
            out += t.encode() + struct.pack({"Y": "<h", "C": "<?", "I": "<i", "D": "<d", "L": "<q", "F": "<f"}[t], v)
    node.props_raw, node.nprops = out, len(vals)


def kid(node, name):
    return next((c for c in node.children if c.name == name), None)


def label(raw):
    return raw.split(b"\x00\x01")[0].decode("utf-8", "replace").split(":")[-1]


class Fbx:
    def __init__(self, path):
        self.path = path
        data = open(path, "rb").read()
        self.header, self.roots, self.tail, self.ver = rw_parse(data)
        objs = next(r for r in self.roots if r.name == "Objects")
        geo = [o for o in objs.children if o.name == "Geometry" and kid(o, "Vertices")]
        if len(geo) != 1:
            raise SystemExit("expected one mesh, found %d" % len(geo))
        self.geo = geo[0]
        self.V = props(kid(self.geo, "Vertices"))[0].reshape(-1, 3)
        self._read_polys()
        names, clusters = {}, {}
        for o in objs.children:
            if o.name == "Model":
                p = props(o)
                names[p[0]] = label(p[1])
            elif o.name == "Deformer" and props(o)[2] == b"Cluster":
                clusters[props(o)[0]] = o
        self.bones, self.clusters, link = [], [], []
        for c in next(r for r in self.roots if r.name == "Connections").children:
            p = props(c)
            if p[0] == b"OO" and p[2] in clusters and p[1] in names:
                self.bones.append(names[p[1]])
                self.clusters.append(clusters[p[2]])
                link.append(props(kid(clusters[p[2]], "TransformLink"))[0].reshape(4, 4))
        self.link = np.array(link)
        self.mesh_bind = props(kid(self.clusters[0], "Transform"))[0].reshape(4, 4) @ self.link[0]
        self.W = np.zeros((len(self.V), len(self.bones)))
        for j, c in enumerate(self.clusters):
            if kid(c, "Indexes") is not None:
                np.add.at(self.W[:, j], props(kid(c, "Indexes"))[0], props(kid(c, "Weights"))[0])

    def _read_polys(self):
        self.pvi = props(kid(self.geo, "PolygonVertexIndex"))[0]
        self.vi = np.where(self.pvi < 0, ~self.pvi, self.pvi)
        ends = np.where(self.pvi < 0)[0]
        self.start = np.concatenate([[0], ends[:-1] + 1])
        self.count = ends + 1 - self.start
        self.poly_of = np.repeat(np.arange(len(ends)), self.count)

    def edges(self):
        nxt = np.arange(len(self.vi)) + 1
        last = self.start + self.count - 1
        nxt[last] = self.start
        e = np.sort(np.stack([self.vi, self.vi[nxt]], 1), 1)
        return np.unique(e, axis=0)

    def world(self):
        """Bind-pose vertex positions and bone heads in the skeleton's space."""
        P = np.c_[self.V, np.ones(len(self.V))] @ self.mesh_bind
        return P[:, :3], {b: self.link[i][3, :3] for i, b in enumerate(self.bones)}

    def set_weights(self, W, keep=4):
        """Write weights: at most 4 bones per vertex, normalised, as Unity skins."""
        W = np.maximum(W, 0)
        cut = np.sort(W, 1)[:, -keep][:, None]
        W = np.where((W >= cut) & (W > 1e-4), W, 0)
        W /= W.sum(1, keepdims=True)
        for j, c in enumerate(self.clusters):
            old = self.W[:, j].max()
            i = np.where(W[:, j] > 0)[0]
            if old > 0 and len(i) == 0:
                # a bone with no weight is stripped by Unity and breaks the avatar
                k = int(self.W[:, j].argmax())
                W[k] *= 0.99
                W[k, j] = 0.01
                i = np.array([k])
            if kid(c, "Indexes") is not None:
                set_array(kid(c, "Indexes"), i)
                set_array(kid(c, "Weights"), W[i, j])
        self.W = W

    def split_corners(self, corners, group):
        """Give these polygon corners points of their own: one new vertex per (old vertex,
        group). Weights start as copies; returns (new indices, the old vertex of each)."""
        corners = np.asarray(corners)
        key, inv = np.unique(np.stack([self.vi[corners], group], 1), axis=0, return_inverse=True)
        n = len(self.V)
        self.move_verts(np.r_[self.V, self.V[key[:, 0]]])
        self.W = np.r_[self.W, self.W[key[:, 0]]]
        pvi, new = self.pvi.copy(), n + inv.reshape(-1)
        pvi[corners] = np.where(pvi[corners] < 0, ~new, new)
        set_array(kid(self.geo, "PolygonVertexIndex"), pvi)
        self._read_polys()
        return np.arange(n, len(self.V)), key[:, 0]

    def move_verts(self, V):
        self.V = V
        set_array(kid(self.geo, "Vertices"), V.reshape(-1))

    def delete_polys(self, mask):
        """Remove polygons (vertices stay, unused) from every per-corner layer."""
        keep_p = ~np.asarray(mask)
        keep_c = keep_p[self.poly_of]
        nc, npoly = len(self.pvi), len(self.count)
        ed = kid(self.geo, "Edges")
        old_edges = props(ed)[0] if ed is not None else None
        remap = np.cumsum(keep_c) - 1
        ekeep = keep_c[old_edges] if ed is not None else None
        for lay in self.geo.children:
            if not lay.name.startswith("LayerElement"):
                continue
            m = kid(lay, "MappingInformationType")
            m = props(m)[0] if m is not None else b""
            sel = {b"ByPolygonVertex": keep_c, b"ByPolygon": keep_p, b"ByEdge": ekeep}.get(m)
            if sel is None:
                continue
            arrs = [c for c in lay.children if c.nprops == 1 and chr(c.props_raw[0]) in "dfilb"]
            idx = [c for c in arrs if c.name.endswith("Index")]
            for c in idx or arrs:
                a = props(c)[0]
                step = len(a) // len(sel)
                if step * len(sel) != len(a):
                    raise SystemExit("layer %s/%s has %d values for %d" % (lay.name, c.name, len(a), len(sel)))
                set_array(c, a.reshape(len(sel), step)[sel].reshape(-1))
        set_array(kid(self.geo, "PolygonVertexIndex"), self.pvi[keep_c])
        if ed is not None:
            # an edge is stored as the corner it starts at; one lost with its face
            # survives on the neighbour, which readers rebuild
            set_array(ed, remap[old_edges[ekeep]])
        self._read_polys()
        return int((~keep_p).sum()), npoly, nc

    def add_tris(self, corners):
        """Add triangles built from existing corners (k,3) of the polygon list.

        Position and normal come from each corner; UV and colour come from the
        first corner of the triangle, so a patch is one flat tone instead of a
        smear across unrelated texture charts.
        """
        c = np.asarray(corners).reshape(-1, 3)
        for lay in self.geo.children:
            if not lay.name.startswith("LayerElement"):
                continue
            m = kid(lay, "MappingInformationType")
            m = props(m)[0] if m is not None else b""
            if m == b"AllSame":
                continue
            idx = [x for x in lay.children if x.name.endswith("Index")]
            if m != b"ByPolygonVertex" or len(idx) != 1:
                raise SystemExit("cannot extend layer %s mapped %s" % (lay.name, m))
            src = c if lay.name == "LayerElementNormal" else np.repeat(c[:, :1], 3, 1)
            a = props(idx[0])[0]
            set_array(idx[0], np.r_[a, a[src.reshape(-1)]])
        v = self.vi[c]
        v[:, 2] = ~v[:, 2]
        set_array(kid(self.geo, "PolygonVertexIndex"), np.r_[self.pvi, v.reshape(-1)])
        self._read_polys()

    def save(self, out):
        for r in self.roots:
            _rw_compute_length(r, self.ver >= 7500)
        open(out, "wb").write(rw_serialize(self.header, self.roots, self.tail, self.ver))

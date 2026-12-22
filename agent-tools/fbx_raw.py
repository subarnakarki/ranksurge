"""Library: lossless binary FBX node reader/writer (rw_parse, rw_serialize), used by fbx_actor.py.

Copied from tools/models/normalize_stored_pose.py, which runs as soon as it is imported. An unmodified file round-trips
byte for byte; after changing any node's props_raw call _rw_compute_length on every root before serializing.
"""
import struct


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

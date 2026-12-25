"""Open a finished APK or app bundle and fail if something in it is wrong. Python only, no Android SDK.

usage: python check_android_build.py <file.apk|file.aab> [--version-code N] [--target 36] [--source <GameVersion.cs>]

Checks: package name, version name (the one in GameVersion.cs) and code, Android target, no test build, the permissions
(internet and vibrate, nothing unexpected), the story videos that ship inside, every 64-bit native library ready for 16 KB memory pages, and that Unity's debug key did not
sign it (testers could not update over such a build). Runs in CI after each Android build (.github/workflows/unity.yml).
"""
import argparse
import hashlib
import os
import re
import struct
import sys
import zipfile

PACKAGE = "com.ranksurge.game"
NEEDED = {"android.permission.INTERNET", "android.permission.VIBRATE"}
# Android's own support library declares this one, private to the app.
# Whether the phone is on Wi-Fi or mobile data, for the story video downloads (VideoDownloads.cs).
ALLOWED = NEEDED | {PACKAGE + ".DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION", "android.permission.ACCESS_NETWORK_STATE"}
PAGE = 16384
HERE = os.path.dirname(os.path.abspath(__file__))


def binary_xml(b):
    """(element, {attribute: value}) in order, from the compiled manifest of an APK."""
    strings, ids, out, pos = [], [], [], 8
    while pos < len(b):
        kind, head, size = struct.unpack_from("<HHI", b, pos)
        if kind == 1:                                       # the string table
            n, _, flags, start = struct.unpack_from("<IIII", b, pos + 8)
            for i in range(n):
                p = pos + start + struct.unpack_from("<I", b, pos + head + 4 * i)[0]
                if flags & 256:                             # utf-8: two lengths, one or two bytes each
                    p += 2 if b[p] & 128 else 1
                    ln = b[p]
                    p += 1
                    if ln & 128:
                        ln = (ln & 127) << 8 | b[p]
                        p += 1
                    strings.append(b[p:p + ln].decode("utf-8", "replace"))
                else:
                    ln = struct.unpack_from("<H", b, p)[0]
                    p += 2
                    if ln & 32768:
                        ln = (ln & 32767) << 16 | struct.unpack_from("<H", b, p)[0]
                        p += 2
                    strings.append(b[p:p + 2 * ln].decode("utf-16-le", "replace"))
        elif kind == 0x180:                                 # Android's numbers for the first strings
            ids = struct.unpack_from("<%dI" % ((size - head) // 4), b, pos + head)
        elif kind == 0x102:
            _, name, start, step, count = struct.unpack_from("<iiHHH", b, pos + head)
            attrs = {}
            for i in range(count):
                _, key, raw, _, _, typ, data = struct.unpack_from("<iiiHBBi", b, pos + head + start + step * i)
                label = strings[key] or KNOWN.get(ids[key] if key < len(ids) else 0, "?")
                attrs[label] = strings[data] if typ == 3 else strings[raw] if raw >= 0 else data
            out.append((strings[name], attrs))
        pos += size
    return out


KNOWN = {0x01010003: "name", 0x0101021b: "versionCode", 0x0101021c: "versionName", 0x01010270: "targetSdkVersion",
         0x0101020c: "minSdkVersion", 0x0101000f: "debuggable"}


def fields(b):
    """(field number, value) of a protobuf message: bytes for texts and messages, a number for the rest."""
    pos = 0

    def number():
        nonlocal pos
        v = shift = 0
        while True:
            c = b[pos]
            pos += 1
            v |= (c & 127) << shift
            shift += 7
            if c < 128:
                return v
    while pos < len(b):
        tag = number()
        wire = tag & 7
        if wire == 0:
            yield tag >> 3, number()
        elif wire == 2:
            n = number()
            yield tag >> 3, b[pos:pos + n]
            pos += n
        else:
            n = {1: 8, 5: 4}[wire]
            yield tag >> 3, int.from_bytes(b[pos:pos + n], "little")
            pos += n


def bundle_xml(node):
    """The same list from the manifest of an app bundle, which is stored as aapt2's XmlNode message."""
    out = []
    for f, element in fields(node):
        if f != 1:
            continue
        name, attrs, inside = "", {}, []
        for g, v in fields(element):
            if g == 3:
                name = v.decode()
            elif g == 4:
                a = dict(fields(v))
                text = a.get(3, b"").decode()
                if not text and 6 in a:                     # only the compiled value: Item.prim, whose one field is the number
                    prim = dict(fields(a[6])).get(7)
                    text = next((n for _, n in fields(prim)), "") if prim else ""
                attrs[a.get(2, b"").decode()] = text
            elif g == 5:
                inside += bundle_xml(v)
        out += [(name, attrs)] + inside
    return out


def certificates(z, path):
    """The signing certificates: from the APK signing block (v2 or v3), else from the signature file inside the zip."""
    with open(path, "rb") as f:
        f.seek(max(0, os.path.getsize(path) - 65557))
        tail = f.read()
        central = struct.unpack_from("<I", tail, tail.rindex(b"PK\x05\x06") + 16)[0]
        f.seek(central - 24)
        size, magic = struct.unpack("<Q16s", f.read(24))
        if magic == b"APK Sig Block 42":
            f.seek(central - size)
            block, pos, found = f.read(size - 24), 0, []
            while pos < len(block):
                n, kind = struct.unpack_from("<QI", block, pos)
                if kind in (0x7109871a, 0xf05368c0, 0x1b93ad61):
                    v = block[pos + 12:pos + 8 + n]
                    signed = chunk(chunk(chunk(v)))         # signers, the first one, its signed data
                    after = signed[4 + len(chunk(signed)):]  # past the digests: the certificates
                    found.append(chunk(chunk(after)))
                pos += 8 + n
            if found:
                return found
    return [z.read(n) for n in z.namelist() if re.fullmatch(r"META-INF/[^/]+\.(RSA|EC|DSA)", n)]


def chunk(b):
    return b[4:4 + struct.unpack_from("<I", b)[0]]


def library_faults(z, path, bundle):
    bad, seen = [], 0
    for i in z.infolist():
        m = re.search(r"(?:^|/)lib/([^/]+)/[^/]+\.so$", i.filename)
        if not m:
            continue
        seen += 1
        if m[1] != "arm64-v8a":
            bad.append(i.filename + " is not 64-bit ARM")
            continue
        with z.open(i) as f:
            head = f.read(65536)
        at, step, count = struct.unpack_from("<Q", head, 32)[0], *struct.unpack_from("<HH", head, 54)
        for k in range(count):
            if struct.unpack_from("<I", head, at + step * k)[0] == 1 and struct.unpack_from("<Q", head, at + step * k + 48)[0] % PAGE:
                bad.append(i.filename + " is not built for 16 KB pages")
                break
        if not bundle and i.compress_type == zipfile.ZIP_STORED:
            with open(path, "rb") as f:
                f.seek(i.header_offset + 26)
                start = i.header_offset + 30 + sum(struct.unpack("<HH", f.read(4)))
            if start % PAGE:
                bad.append(i.filename + " does not start on a 16 KB boundary in the file")
    return bad if seen else ["no native libraries: is this the game?"]


def video_faults(z, bundle, folder):
    """Every video of StreamingAssets must be in the build whole, and in an APK uncompressed: Android can't play it otherwise."""
    bad = []
    for name in sorted(n for n in os.listdir(folder) if n.endswith(".mp4")) if os.path.isdir(folder) else []:
        inside = ("base/" if bundle else "") + "assets/Cutscenes/" + name
        i = next((i for i in z.infolist() if i.filename == inside), None)
        if i is None:
            bad.append("the story video %s is missing" % name)
        elif i.file_size != os.path.getsize(os.path.join(folder, name)):
            bad.append("the story video %s is not the one in the repo" % name)
        elif not bundle and i.compress_type != zipfile.ZIP_STORED:
            bad.append("the story video %s is compressed, so Android can't play it" % name)
        else:
            print("%-14s %s, %.1f MB" % ("story video", name, i.file_size / 1e6))
    return bad


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("file")
    ap.add_argument("--version-code")
    ap.add_argument("--target", default="36")
    ap.add_argument("--source", default=os.path.join(HERE, "../unity/Assets/Ranksurge/Scripts/Core/GameVersion.cs"))
    a = ap.parse_args()
    version = re.search(r'Name = "([^"]+)"', open(a.source, encoding="utf-8").read())[1]
    bundle = a.file.lower().endswith(".aab")
    faults = []

    def want(label, got, expected):
        print("%-14s %s" % (label, got))
        if str(got) != str(expected):
            faults.append("%s is %s, expected %s" % (label, got, expected))

    with zipfile.ZipFile(a.file) as z:
        xml = bundle_xml(z.read("base/manifest/AndroidManifest.xml")) if bundle else binary_xml(z.read("AndroidManifest.xml"))
        first = lambda name: next((attrs for n, attrs in xml if n == name), {})
        want("package", first("manifest").get("package"), PACKAGE)
        want("version", first("manifest").get("versionName"), version)
        code = first("manifest").get("versionCode")
        want("version code", code, a.version_code or code)
        want("Android target", first("uses-sdk").get("targetSdkVersion"), a.target)
        if str(first("application").get("debuggable", 0)).lower() not in ("0", "false"):
            faults.append("it is a test build (debuggable)")
        asked = {attrs.get("name") for n, attrs in xml if n.startswith("uses-permission")}
        print("%-14s %s" % ("permissions", ", ".join(sorted(p.rsplit(".", 1)[-1] for p in asked))))
        faults += ["missing permission " + p for p in sorted(NEEDED - asked)] + ["unexpected permission " + p for p in sorted(asked - ALLOWED)]
        faults += library_faults(z, a.file, bundle)
        faults += video_faults(z, bundle, os.path.join(HERE, "../unity/Assets/StreamingAssets/Cutscenes"))
        certs = certificates(z, a.file)
        if not certs:
            faults.append("it is not signed")
        for c in {bytes(c) for c in certs}:
            print("%-14s sha256 %s" % ("signed by", hashlib.sha256(c).hexdigest()))
            if b"Android Debug" in c:
                faults.append("Unity's debug key signed it: testers could not update over it")
    for f in faults:
        print("::error::" + f if os.environ.get("GITHUB_ACTIONS") else "WRONG: " + f)
    print("%d fault(s)" % len(faults))
    return 1 if faults else 0


if __name__ == "__main__":
    sys.exit(main())

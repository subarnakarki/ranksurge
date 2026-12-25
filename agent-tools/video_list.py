#!/usr/bin/env python3
"""Writes videos.txt, the list the game reads before it downloads story videos. Python only.

usage: python video_list.py <folder>

The folder holds the files as they go into the bucket, named <scene id>.v<version>.mp4 (open-old-market.v1.mp4). Only the highest
version of a scene is listed. Upload the videos and videos.txt together: plans/2026-12-25-story-videos.md has the steps.
"""
import hashlib
import re
import sys
from pathlib import Path


def main(folder):
    best = {}
    for f in sorted(Path(folder).glob("*.mp4")):
        m = re.fullmatch(r"([a-z0-9-]+)\.v([1-9][0-9]*)\.mp4", f.name)
        if not m:
            sys.exit(f"{f.name}: the name must be <scene id>.v<version>.mp4")
        if int(m[2]) > best.get(m[1], (0,))[0]:
            best[m[1]] = int(m[2]), f
    if not best:
        sys.exit("no videos in " + str(folder))
    lines = ["# Story videos: scene, version, size in bytes, SHA-256"]
    for scene, (version, f) in best.items():
        with open(f, "rb") as h:
            lines.append(f"{scene} {version} {f.stat().st_size} {hashlib.file_digest(h, 'sha256').hexdigest()}")
    Path(folder, "videos.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])

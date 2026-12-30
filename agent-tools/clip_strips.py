#!/usr/bin/env python3
"""Lays clips out as rows of small pictures and writes down every spoken word with its time, to review many takes at once.

Usage: python3 clip_strips.py <out.jpg> <clip.mp4> ... [--fps 2] [--width 120] [--words]     Needs ffmpeg, Pillow; --words needs faster-whisper.
"""
import argparse, os, subprocess, tempfile
from PIL import Image, ImageDraw

a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
a.add_argument("out"); a.add_argument("clips", nargs="+"); a.add_argument("--fps", type=float, default=2)
a.add_argument("--width", type=int, default=120); a.add_argument("--words", action="store_true")
o = a.parse_args()
rows = []
for c in o.clips:
    with tempfile.TemporaryDirectory() as d:
        subprocess.run(["ffmpeg", "-v", "error", "-i", c, "-vf", f"fps={o.fps},scale={o.width}:-2", d + "/%04d.png"], check=True)
        pics = [Image.open(os.path.join(d, f)).convert("RGB") for f in sorted(os.listdir(d))]
    row = Image.new("RGB", (o.width * len(pics), pics[0].height))
    for i, p in enumerate(pics):
        row.paste(p, (i * o.width, 0))
        ImageDraw.Draw(row).text((i * o.width + 3, 2), f"{i / o.fps:g}" if i else os.path.basename(c)[:-4], fill="yellow", stroke_width=2, stroke_fill="black")
    rows.append(row)
sheet, y = Image.new("RGB", (max(r.width for r in rows), sum(r.height for r in rows))), 0
for r in rows:
    sheet.paste(r, (0, y)); y += r.height
sheet.save(o.out, quality=88)
if o.words:
    import numpy as np
    from faster_whisper import WhisperModel
    m = WhisperModel("small.en", compute_type="int8")
    for c in o.clips:
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", c, "-vn", "-ac", "1", "-ar", "16000", "-f", "f32le", "-"], capture_output=True).stdout
        w = [x for s in m.transcribe(np.frombuffer(raw, np.float32), word_timestamps=True)[0] for x in s.words]
        print(os.path.basename(c)[:-4], "|", " ".join(f"{x.word.strip()}[{x.start:.1f}-{x.end:.1f}]" for x in w) or "(no words)")

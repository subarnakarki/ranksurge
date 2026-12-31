#!/usr/bin/env python3
"""Joins finished story videos into one review video, with a short title card and a chapter mark before each.

Usage: python3 join_story_videos.py <out.mp4> <video> [video ...]
The title comes from the file name: 01-ch1-opening.mp4 becomes "CHAPTER 1  OPENING". Needs ffmpeg with drawtext.
Prints the start time of every scene, and compares the length of the result with the sum of the parts.
"""
import os, re, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
if len(sys.argv) < 3: sys.exit(__doc__)
out, vids = sys.argv[1], sys.argv[2:]; CARD = 1.5
def info(f):
    t = subprocess.run(["ffmpeg", "-i", f], capture_output=True, text=True).stderr
    h, m, s = re.search(r"Duration: (\d+):(\d+):([\d.]+)", t).groups()
    return int(h) * 3600 + int(m) * 60 + float(s), re.search(r"Video:.*?(\d{3,4})x(\d{3,4})", t).groups()
def title(f):
    n = re.sub(r"^\d+-", "", os.path.splitext(os.path.basename(f))[0])
    return re.sub(r"^ch(\d+)-", r"chapter \1  ", n).replace("-", " ").upper()
w, h = info(vids[0])[1]; tmp = tempfile.mkdtemp()
def part(k):
    f, o = vids[k], f"{tmp}/{k:02d}.mkv"; d = info(f)[0]; n = round(d * 24)
    g = (f"color=black:s={w}x{h}:r=24:d={CARD},drawtext=text='{title(f)}':fontsize={int(w)//14}:fontcolor=white:x=(w-tw)/2:y=(h-th)/2,"
         f"fade=in:0:8,fade=out:28:8,format=yuv420p,setsar=1[c];[0:v]fps=24,scale={w}:{h},format=yuv420p,setsar=1,trim=end_frame={n}[v];"
         f"anullsrc=r=48000:cl=stereo,atrim=0:{CARD}[s];[0:a]aresample=48000,aformat=channel_layouts=stereo,apad,atrim=0:{n/24}[a];"
         f"[c][s][v][a]concat=n=2:v=1:a=1[V][A]")
    r = subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f, "-filter_complex", g, "-map", "[V]", "-map", "[A]", "-c:v", "libx264",
                        "-preset", "veryfast", "-crf", "18", "-threads", "2", "-c:a", "pcm_s16le", o], capture_output=True, text=True)
    if r.returncode: sys.exit(f"{f}: {r.stderr[-500:]}")
    return o, CARD + n / 24
with ThreadPoolExecutor(4) as ex: P = list(ex.map(part, range(len(vids))))
t, meta = 0, ";FFMETADATA1\n"
for f, (o, d) in zip(vids, P):
    print(f"{int(t//60):02d}:{t%60:04.1f}  {title(f)}")
    meta += f"[CHAPTER]\nTIMEBASE=1/1000\nSTART={int(t*1000)}\nEND={int((t+d)*1000)}\ntitle={title(f)}\n"; t += d
open(f"{tmp}/l.txt", "w").write("".join(f"file '{o}'\n" for o, _ in P)); open(f"{tmp}/m.txt", "w").write(meta)
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", f"{tmp}/l.txt", "-i", f"{tmp}/m.txt", "-map", "0", "-map_metadata", "1",
                "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", out], check=True)
for o, _ in P: os.remove(o)
print(f"{out}: {info(out)[0]:.1f} s, parts {t:.1f} s, {os.path.getsize(out)/1e6:.0f} MB, {w}x{h}")

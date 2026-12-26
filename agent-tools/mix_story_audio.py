#!/usr/bin/env python3
"""Lays music, effects and narration under a story video without touching its picture.

Usage: python3 mix_story_audio.py <video> <config.json> <out.mp4>          Needs ffmpeg and numpy.

config.json (times in seconds, volumes as factors, files relative to the config; every part but "narration" is optional):
  {"narration": [{"file": "kai-1.wav", "at": 0.7}],            everything else dips while these play
   "narration_volume": 1.6,
   "music": {"file": "score.mp3",
             "parts":  [[0, 47.15, 0], [46.65, 58.0, 48.79]],  [starts, ends, from this second of the file]; overlaps crossfade
             "levels": [[0, 1.1], [5, 1.6]]},                  volume over time, straight lines in between
   "effects": [{"file": "rain.wav", "at": 5, "volume": 0.4, "loop_until": 62, "fade": 3}],
                                                               an effect can have "levels" too
   "video_louder": [[39.3, 46.2, 1.35]],                       where the video's own sound is raised (its spoken lines)
   "out_db": -1.8}
Prints the loudness and true peak of the result. Aim for about -16 LUFS and a peak under -1 dB.
Then check the spoken lines with check_video_lines.py.
"""
import json, os, re, subprocess, sys, tempfile
import numpy as np

RATE = 44100


def read(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-vn", "-ac", "2", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)


def add(mix, sound, at, volume=1.0):
    i = int(at * RATE)
    n = min(len(sound), len(mix) - i)
    if n > 0:
        mix[i:i + n] += sound[:n] * volume


def music(m, folder, length):
    src, out = read(os.path.join(folder, m["file"])), np.zeros((length, 2))
    for k, (start, end, source) in enumerate(m["parts"]):
        a = int(source * RATE)
        part = src[a:a + int((end - start) * RATE)].copy()
        fade = min(len(part), int(0.5 * RATE))
        up = np.sin(np.linspace(0, np.pi / 2, fade))[:, None]
        if k > 0:
            part[:fade] *= up
        if k < len(m["parts"]) - 1:
            part[-fade:] *= up[::-1]
        add(out, part, start)
    if m.get("levels"):
        out *= np.interp(np.arange(length) / RATE, *zip(*m["levels"]))[:, None]
    return out


def main(video, config, target):
    c, folder = json.load(open(config, encoding="utf-8")), os.path.dirname(os.path.abspath(config))
    bed = read(video)
    seconds = float(subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=duration", "-of", "csv=p=0", video], capture_output=True, text=True, check=True).stdout)
    short = int(seconds * RATE) - len(bed)
    if short > 0:                                # the clip's own sound may end before its picture
        bed = np.vstack([bed, np.zeros((short, 2))])
    for a, b, v in c.get("video_louder", []):
        bed[int(a * RATE):int(b * RATE)] *= v
    if "music" in c:
        bed += music(c["music"], folder, len(bed))
    for e in c.get("effects", []):
        s = read(os.path.join(folder, e["file"]))
        if "loop_until" in e:
            n = int((e["loop_until"] - e["at"]) * RATE)
            s = np.tile(s, (n // len(s) + 1, 1))[:n]
        if e.get("fade"):
            f = min(len(s), int(e["fade"] * RATE))
            s = s.copy()
            s[-f:] *= np.linspace(1, 0, f)[:, None]
        if e.get("levels"):
            s = s * np.interp(e["at"] + np.arange(len(s)) / RATE, *zip(*e["levels"]))[:, None]
        add(bed, s, e["at"], e.get("volume", 1))
    voice = np.zeros_like(bed)
    for line in c["narration"]:
        add(voice, read(os.path.join(folder, line["file"])), line["at"], c.get("narration_volume", 1.6))
    with tempfile.TemporaryDirectory() as tmp:
        files = [os.path.join(tmp, n) for n in ("bed.f32", "voice.f32")]
        for path, data in zip(files, (bed, voice)):
            data.astype(np.float32).tofile(path)
        raw = ["-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i"]
        graph = ("[2]asplit[n][k];[1][k]sidechaincompress=threshold=0.015:ratio=10:attack=40:release=450[b];"
                 f"[b][n]amix=2:normalize=0:duration=first,alimiter=limit=0.7:level=disabled,volume={c.get('out_db', -1.8)}dB[o]")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", video, *raw, files[0], *raw, files[1], "-filter_complex", graph, "-map", "0:v", "-map", "[o]",
                        "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", target], check=True)
    said = subprocess.run(["ffmpeg", "-i", target, "-vn", "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    print(target, "loudness", re.findall(r"I:\s+(\S+ LUFS)", said)[-1], "peak", re.findall(r"Peak:\s+(\S+ dBFS)", said)[-1])


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    main(*sys.argv[1:])

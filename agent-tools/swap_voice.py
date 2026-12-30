#!/usr/bin/env python3
"""Puts spoken words from one take of a shot onto the picture of another take, over the picture take's own background sound.

Usage: python3 swap_voice.py <picture clip> <voice clip> <config.json> <out.mp4>          Needs ffmpeg and numpy.

config.json, seconds: {"rain": [2.6, 3.0],                       quiet stretch of the picture clip, looped where its voice is taken out
                       "mute": [[3.0, 4.35]],                    where the picture clip's own voice is
                       "words": [[1.62, 2.12, 3.02], ...]}       [from, to in the voice clip, start in the picture clip]
Example: plans/art/chapter-1-ending-draft-4-voice.json. Then look at the mouth: closed lips must meet b, m and p.
"""
import json, subprocess, sys
import numpy as np

R = 44100


def read(f):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", f, "-vn", "-ac", "2", "-ar", str(R), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(float)


def edges(n, seconds):
    e, f = np.ones(n), int(seconds * R)
    e[:f], e[-f:] = np.linspace(0, 1, f), np.linspace(1, 0, f)
    return e[:, None]


if len(sys.argv) != 5:
    sys.exit(__doc__)
picture, voice, config, target = sys.argv[1:]
c, out, said = json.load(open(config)), read(picture), read(voice)
quiet = out[int(c["rain"][0] * R):int(c["rain"][1] * R)].copy()
quiet = np.vstack([quiet, quiet[::-1]])
for a, b in c["mute"]:
    i, n = int(a * R), int((b - a) * R)
    e = edges(n, .05)
    out[i:i + n] = out[i:i + n] * (1 - e) + np.tile(quiet, (n // len(quiet) + 1, 1))[:n] * e
for a, b, at in c["words"]:
    x = said[int(a * R):int(b * R)]
    i = int(at * R)
    out[i:i + len(x)] += x * edges(len(x), .03)
subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", picture, "-f", "f32le", "-ar", str(R), "-ac", "2", "-i", "-", "-map", "0:v", "-map", "1:a",
                "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-shortest", target], input=out.astype(np.float32).tobytes(), check=True)

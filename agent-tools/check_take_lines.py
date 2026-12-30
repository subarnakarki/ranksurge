#!/usr/bin/env python3
"""Compares the words spoken in raw takes with the lines written in the film notes, so only the differences need reading.

Usage: python3 check_take_lines.py <folder of takes> <words.json> <notes.txt> [notes.txt ...] --only a,b
Notes are those of film_batch.py; every "quoted text" after SHOTS is a spoken line. words.json keeps the word times
({"take": [["word", start, end], ...]}); a take newer than its entry is heard again. Needs faster-whisper.
Prints per take: first and last spoken second, length, and script words missing (-) or extra (+) in the take.
"""
import argparse, difflib, json, os, re, subprocess
a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
a.add_argument("takes"); a.add_argument("words"); a.add_argument("notes", nargs="+"); a.add_argument("--only"); o = a.parse_args()
want = {}
for f in o.notes:
    for b in re.split(r"^===\s*$", open(f).read(), flags=re.M):
        if b.strip():
            n = b.strip().lstrip("@ ").split("|")[0].strip()
            want[n] = " ".join(re.findall(r'"([^"]+)"', b.split("SHOTS.")[-1]))
only = o.only.split(",") if o.only else list(want)
have = json.load(open(o.words)) if os.path.exists(o.words) else {}
norm = lambda s: re.sub(r"[^a-z0-9' ]", " ", s.lower().replace("’", "'").replace("-", " ")).split()
model = None
for n in only:
    p = f"{o.takes}/{n}.mp4"
    if not os.path.exists(p): continue
    m = os.path.getmtime(p)
    if n not in have or have[n]["t"] < m:
        if model is None:
            from faster_whisper import WhisperModel
            model = WhisperModel("small.en", compute_type="int8", cpu_threads=3)
        seg, _ = model.transcribe(p, word_timestamps=True)
        have[n] = {"t": m, "w": [[w.word.strip(), round(w.start, 2), round(w.end, 2)] for s in seg for w in s.words]}
        old = json.load(open(o.words)) if os.path.exists(o.words) else {}
        old[n] = have[n]; json.dump(old, open(o.words, "w"))
    w = have[n]["w"]; A, B = norm(want.get(n, "")), norm(" ".join(x[0] for x in w)); d = []
    for t, i, j, k, l in difflib.SequenceMatcher(None, A, B, autojunk=False).get_opcodes():
        if t != "equal": d.append(("-" + " ".join(A[i:j]) if j > i else "") + (" +" + " ".join(B[k:l]) if l > k else ""))
    print(f"{n:5s} {w[0][1] if w else 0:5.1f} {w[-1][2] if w else 0:5.1f}  {'; '.join(d) or 'all words'}", flush=True)

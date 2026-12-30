#!/usr/bin/env python3
"""Cuts one voice clip per story line out of the raw takes of the story videos, then hears each clip again as a check.

Usage: python3 cut_voice_clips.py <lines.txt> <folder of takes> <words.json> <out folder> [--only scene,scene] [--fix fixes.json] [--no-check]
lines.txt: "# scene", then "@take cam fx monster portrait [backdrop]" and "speaker: text" lines (see plans/art/story-ch3-7/v8/lines.txt).
words.json keeps the word times of each take, so a take is heard once. Clips are <scene>-<NN>.ogg, the names Story.VoiceKey gives.
fixes.json: {"scene-NN": [start, end]} sets the seconds of a line by hand, or a list of such pieces.
A pause of more than 1.2 s inside a line is shortened. A clip whose cut did not change since the last run is left alone. Needs faster-whisper, numpy and ffmpeg.
Prints every clip whose words differ from its line; clips.json in the out folder's parent lists each clip's take and pieces.
"""
import argparse, difflib, json, os, re, subprocess
import numpy as np
SR = 16000
norm = lambda s: re.sub(r"[^a-z0-9' ]", " ", s.lower().replace("’", "'").replace("-", " ")).split()


def read(path):
    """[(clip key, take, speaker, text)] in order."""
    out, scene, take, n = [], "", "", 0
    for l in open(path, encoding="utf-8").read().splitlines():
        if l.startswith("# "): scene, n = l[2:].strip(), 0
        elif l.startswith("@"): take = l[1:].split()[0]
        elif l.strip():
            who, text = re.match(r"((?:boss:)?[^:]+): (.*)", l).groups()
            out.append((f"{scene}-{n:02d}", take, who, text)); n += 1
    return out


def sound(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-vn", "-af", "highpass=f=120,lowpass=f=5000", "-ac", "1", "-ar", str(SR), "-f", "s16le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.int16).astype(np.float32) / 32768


def quiet(x, a, b):
    """The quietest moment between two times."""
    a, b = max(0, a), min(len(x) / SR, b)
    t = np.arange(a, max(a + .01, b), .01)
    return float(t[np.argmin([np.sqrt(np.mean(x[int(max(0, u - .025) * SR):int((u + .025) * SR) + 1] ** 2) + 1e-12) for u in t])])


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for n in ("lines", "takes", "words", "out"): a.add_argument(n)
    a.add_argument("--only"); a.add_argument("--fix"); a.add_argument("--no-check", action="store_true"); o = a.parse_args()
    L = [l for l in read(o.lines) if not o.only or l[0].rsplit("-", 1)[0] in o.only.split(",")]
    fix = json.load(open(o.fix)) if o.fix else {}
    words = json.load(open(o.words)) if os.path.exists(o.words) else {}
    model = []

    def hear(p, hint=None):
        if not model:
            from faster_whisper import WhisperModel
            model.append(WhisperModel("small.en", compute_type="int8", cpu_threads=3))
        seg, _ = model[0].transcribe(p, word_timestamps=True, initial_prompt=hint, condition_on_previous_text=False)
        return [[w.word.strip(), round(w.start, 2), round(w.end, 2)] for s in seg for w in s.words]

    os.makedirs(o.out, exist_ok=True); cuts = {}
    out = os.path.join(os.path.dirname(os.path.abspath(o.out)), "clips.json"); old = json.load(open(out)) if os.path.exists(out) else {}
    for take in dict.fromkeys(l[1] for l in L):
        path = next(f"{o.takes}/{take}{e}" for e in (".wav", ".mp3", ".mp4") if os.path.exists(f"{o.takes}/{take}{e}"))
        mine = [l for l in L if l[1] == take]
        if take not in words: words[take] = hear(path); json.dump(words, open(f"{o.words}.{os.getpid()}", "w")); os.replace(f"{o.words}.{os.getpid()}", o.words)
        w = [(t, s, e) for x, s, e in words[take] for t in norm(x)]; x = sound(path); dur = len(x) / SR
        want = [(t, i) for i, l in enumerate(mine) for t in norm(l[3])]; hit = {}
        for m in difflib.SequenceMatcher(None, [t for t, _ in want], [t for t, _, _ in w], autojunk=False).get_matching_blocks():
            for k in range(m.size): hit.setdefault(want[m.a + k][1], []).append(m.b + k)
        for i, (key, _, who, text) in enumerate(mine):
            if key in fix: P = fix[key] if isinstance(fix[key][0], list) else [fix[key]]
            elif i not in hit: print(f"{key} [{take}] NOT FOUND: {text}", flush=True); continue
            else:
                b, c = hit[i][0], hit[i][-1]; s, e = w[b][1], w[c][2]
                before = max([w[j][2] for j in range(b)], default=0); after = min([w[j][1] for j in range(c + 1, len(w))], default=dur)
                s = s - .18 if s - before > .4 else quiet(x, min(before, s) - .12, s + .12)
                e = e + .3 if after - e > .6 else quiet(x, e - .12, max(after, e) + .12)
                P = [[max(0, s), min(dur, e)]]
            if key not in fix or len(P) == 1:
                z = [q for q in w if P[0][0] - .05 <= q[1] and q[2] <= P[0][1] + .2]
                for q, r in zip(z, z[1:]):
                    if r[1] - q[2] > 1.2: P[-1:] = [[P[-1][0], q[2] + .35], [r[1] - .3, P[-1][1]]]
            P = [[round(s, 2), round(e, 2)] for s, e in P]; cuts[key] = [take, text, P]; dst = f"{o.out}/{key}.ogg"
            if old.get(key) == cuts[key] and os.path.exists(dst): continue
            cut = ";".join(f"[0:a]atrim={s}:{e},asetpts=PTS-STARTPTS,afade=t=in:d=0.03,afade=t=out:st={max(0, e - s - .08):.3f}:d=0.08[p{n}]" for n, (s, e) in enumerate(P))
            subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", path, "-vn", "-filter_complex", cut + ";" + "".join(f"[p{n}]" for n in range(len(P))) + f"concat=n={len(P)}:v=0:a=1,"
                "highpass=f=70,loudnorm=I=-16:TP=-1.5:LRA=11,aresample=24000,adelay=80,apad=pad_dur=0.2,alimiter=limit=0.84:level=false[o]",
                "-map", "[o]", "-ac", "1", "-ar", "24000", "-c:a", "libvorbis", "-q:a", "4", dst], check=True)
            if o.no_check: continue
            A, B = norm(text), norm(" ".join(t for t, _, _ in hear(dst)))
            diff = [("-" + " ".join(A[p:q]) if q > p else "") + (" +" + " ".join(B[r:t]) if t > r else "") for op, p, q, r, t in difflib.SequenceMatcher(None, A, B, autojunk=False).get_opcodes() if op != "equal"]
            if diff: print(f"{key} [{take} {P}] {text}\n      {'; '.join(diff)}", flush=True)
    old.update(cuts); json.dump(dict(sorted(old.items())), open(out, "w"), indent=0)
    print(len(cuts), "of", len(L), "clips")


if __name__ == "__main__":
    main()

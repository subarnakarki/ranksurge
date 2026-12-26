#!/usr/bin/env python3
"""Fails when a scripted line can't be heard in a story video. Run it on the final file, the one that goes into the game.

Usage: python3 check_video_lines.py <video> <scene> [--lines tools/voices/lines.tsv]     scene: prologue, open-old-market ...
Needs ffmpeg and `pip install faster-whisper`. The lines come from lines.tsv, which tools/voices/make_voices.py writes from Story.cs.

Prints when each line was heard and how well it matched. A speech recognizer mishears names, so 75% of the words is a pass;
listen to anything below 100%. The prologue once shipped without its first line because nobody looked at the time of each line.
"""
import argparse, difflib, math, os, re, subprocess, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
SMALL = {"10": "ten", "9": "nine", "im": "i'm", "eranks": "e ranks"}


def words(text):
    text = re.sub(r"\be-ranks?\b", "eranks", text.lower().replace("\u2019", "'"))
    return " ".join(SMALL.get(w, w) for w in re.findall(r"[a-z0-9']+", text)).split()


def heard(video):
    from faster_whisper import WhisperModel
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", video, "-vn", "-ac", "1", "-ar", "16000", "-f", "f32le", "-"], capture_output=True, check=True).stdout
    audio, model, out = np.frombuffer(raw, np.float32), WhisperModel("base.en", compute_type="int8"), []
    # In overlapping pieces: over a whole video it skips short lines after a long stretch of effects.
    size, step = 12, 6
    for at in range(0, max(1, math.ceil(len(audio) / 16000) - size + step), step):
        piece = audio[at * 16000:(at + size) * 16000]
        out.append([(at + float(w.start), x) for s in model.transcribe(piece, word_timestamps=True)[0] for w in s.words for x in words(w.word)])
    return out


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("video"); p.add_argument("scene")
    p.add_argument("--lines", default=os.path.join(HERE, "../tools/voices/lines.tsv"))
    a = p.parse_args()
    rows = [r.rstrip("\n").split("\t") for r in open(a.lines, encoding="utf-8")]
    lines = [(r[1], r[2]) for r in rows if re.fullmatch(re.escape(a.scene) + r"-\d+", r[0])]
    if not lines:
        sys.exit("no lines for " + a.scene)
    pieces, bad, last = heard(a.video), 0, 0.0
    for who, text in lines:
        want, best, when = words(text), 0.0, None
        for piece in pieces:
            said = [w for _, w in piece]
            for i in range(len(said)):
                same = [b for b in difflib.SequenceMatcher(None, want, said[i:i + len(want)], False).get_matching_blocks() if b.size]
                match = sum(b.size for b in same) / len(want)
                # Words before the end of the last line heard belong to that line, not to this one.
                if piece[i][0] >= last - 0.3 and match > best + 1e-9:
                    best, when, end = match, piece[i][0], piece[i + same[-1].b + same[-1].size - 1][0]
        ok = best >= 0.75
        bad += not ok
        last = end if ok else last
        print(f"{'ok  ' if ok else 'MISS'} {'--:--' if when is None else f'{int(when) // 60}:{when % 60:04.1f}'} {best:4.0%}  {who}: {text}")
    print(f"{len(lines) - bad} of {len(lines)} lines heard, in order")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()

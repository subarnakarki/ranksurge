#!/usr/bin/env python3
"""Makes a rough audio read-through of cutscene scripts: a narrator describes each shot, the cast speak their lines.

    pip install piper-tts numpy      (and ffmpeg with rubberband on PATH)
    python3 agent-tools/table_read.py SCRIPTS.md OUT_DIR SCENE [SCENE ...]

SCRIPTS.md holds scenes as `## Title (45 s, ...)` or `### Opening (25 s, ...)` headings over | Sec | Picture | Line | tables, such as
plans/2026-12-24-cutscene-scripts-v6.md. SCENE is a scene's number in the file, from 1 (the prologue). Writes one mp3 per
scene. The voices are the game's free Piper voices from tools/voices/make_voices.py: placeholders, not the final cast.
"""
import os
import re
import subprocess
import sys
import tempfile
import wave

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "tools", "voices"))
import make_voices as mv  # noqa: E402

CAST = {"Kai": "kai", "Sera": "sera", "Narae": "mina", "Gunho": "doha", "Veyra": "veyra", "Bureau officer": "officer"}
VOICES = dict(mv.VOICES, officer=dict(model="en_US-ryan-medium", length=1.05))
LINE = re.compile(r"\*\*([A-Z][A-Za-z ]+?)(?: \(VO\))?:\*\*\s*(.*?)(?=\s*\*\*[A-Z]|$)")


def scenes(path):
    out, chapter = [], ""
    for part in re.split(r"^(?=##+ )", open(path, encoding="utf-8").read(), flags=re.M):
        head = part.split("\n")[0].lstrip("# ").strip()
        timed = re.match(r"(.*?) \(\d+ s,", head)
        if not timed:
            chapter = head
            continue
        title = timed.group(1)
        if part.startswith("###"):
            title = f"{chapter}. {title}"
        beats = [("narrator", title + ".")]
        for row in re.findall(r"^\| \d+-\d+ \|(.*?)\|(.*?)\|\s*$", part, re.M):
            beats.append(("narrator", row[0]))
            beats += [(CAST.get(who, "boss"), text) for who, text in LINE.findall(row[1])]
        # *(how to say it)* is for the actor, not to be spoken.
        beats = [(v, re.sub(r"\*\([^*]*\)\*", "", t)) for v, t in beats]
        out.append((title, [(v, re.sub(r"[*`]", "", t).strip(" .") + ("" if t.strip()[-1] in "?!" else "."))
                            for v, t in beats if t.strip()]))
    return out


def speak(voice, text, cache, tmp, n):
    from piper import PiperVoice, SynthesisConfig
    v = VOICES[voice]
    if v["model"] not in cache:
        cache[v["model"]] = PiperVoice.load(mv.model(v["model"]))
    for name, said in mv.SAY.items():
        text = text.replace(name, said)
    raw, done = os.path.join(tmp, f"{n}r.wav"), os.path.join(tmp, f"{n:03}.wav")
    with wave.open(raw, "wb") as w:
        cache[v["model"]].synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=v["length"]))
    pitch = f"rubberband=pitch={2 ** (v['pitch'] / 12):.4f}" if v.get("pitch") else ""
    fx = ",".join(x for x in (pitch, v.get("fx", "")) if x)
    level = "loudnorm=I=-21:TP=-2" if voice == "narrator" else "loudnorm=I=-16:TP=-1.5"
    chain = ",".join(x for x in (fx, level, "aresample=44100", "apad=pad_dur=0.45") if x)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", raw, "-af", chain, "-ac", "1", "-ar", "44100", done], check=True)
    return done


def main():
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    found, out = scenes(sys.argv[1]), sys.argv[2]
    os.makedirs(out, exist_ok=True)
    cache = {}
    for number in map(int, sys.argv[3:]):
        title, beats = found[number - 1]
        with tempfile.TemporaryDirectory() as tmp:
            clips = [speak(v, t, cache, tmp, i) for i, (v, t) in enumerate(beats)]
            with open(os.path.join(tmp, "list.txt"), "w") as f:
                f.writelines(f"file '{c}'\n" for c in clips)
            slug = re.sub(r"[^a-z0-9]+", "-", title.lower()).strip("-")
            dst = os.path.join(out, f"{number:02}-{slug}.mp3")
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i",
                            os.path.join(tmp, "list.txt"), "-b:a", "128k", dst], check=True)
        print(dst)
        for v, t in beats:
            print(f"  {v}: {t}")


if __name__ == "__main__":
    main()

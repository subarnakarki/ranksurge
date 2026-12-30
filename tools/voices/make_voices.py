"""Make the story voice clips for Ranksurge with Piper (free, offline text to speech).

Reads the Season 1 script straight from Story.cs, so the clips always match the subtitles,
and writes one Ogg clip per line to unity/Assets/Resources/Voice/<scene>-<NN>.ogg
(the names Story.VoiceKey gives). Lines in *asterisks* are sounds, not speech, and get a
made sound instead of a voice.

Run (Python 3.10+, ffmpeg with rubberband on PATH):
    pip install piper-tts numpy
    python tools/voices/make_voices.py            # all clips
    python tools/voices/make_voices.py prologue   # only scenes whose id starts with this

Voice models download once into tools/voices/.models (gitignored) from the
rhasspy/piper-voices repo on Hugging Face. Licenses are listed in tools/voices/README.md.
"""
import json, os, re, subprocess, sys, tempfile, urllib.request, wave
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
STORY = os.path.join(ROOT, "unity/Assets/Ranksurge/Scripts/Core/Story.cs")
GAMEDATA = os.path.join(ROOT, "unity/Assets/Ranksurge/Scripts/Core/GameData.cs")
OUT = os.path.join(ROOT, "unity/Assets/Resources/Voice")
MODELS = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".models")
HF = "https://huggingface.co/rhasspy/piper-voices/resolve/main/"
SR = 22050

# Who speaks with which voice. length: >1 is slower. pitch: semitones. fx: extra ffmpeg filters.
VOICES = {
    "narrator": dict(model="en_US-norman-medium", length=1.08),
    "kai":      dict(model="en_US-mike-medium", length=0.97),
    "sera":     dict(model="en_US-kristin-medium", length=0.98),
    "mina":     dict(model="en_US-ljspeech-high", length=1.06),
    "doha":     dict(model="en_US-joe-medium", length=1.2, pitch=-2),
    "veyra":    dict(model="en_GB-alba-medium", length=1.12, pitch=-1,
                     fx="aecho=0.8:0.75:70|140:0.35|0.18"),
    "boss":     dict(model="en_US-john-medium", length=1.12, pitch=-6,
                     fx="lowpass=f=3800,volume=6dB,asoftclip=type=tanh,aecho=0.8:0.6:45|95:0.3|0.18"),
}

# Spellings that only help the voice say names the way the game means them.
SAY = {"Narae Seol": "Nahreh Sull", "Gunho Pyo": "Goonho Pyoh", "Sera": "Sehra"}


def strings(src):
    return re.findall(r'"((?:[^"\\]|\\.)*)"', src)


def array_block(src, name):
    m = re.search(r"string\[\]\[\]\[?\]?\s+" + name + r"\s*=\s*\{(.*?)\};", src, re.S)
    return m.group(1)


def script():
    """The scenes in Story.cs, in order: [(scene id, [(speaker, text), ...]), ...]."""
    src = open(STORY, encoding="utf-8").read()
    dists = re.findall(r'id = "([^"]+)", name = "([^"]+)"', open(GAMEDATA, encoding="utf-8").read()[
        open(GAMEDATA, encoding="utf-8").read().index("Districts ="):])
    # Scenes written out line by line (the prologue and the approved chapters), then the tables for the rest.
    written = src[src.index("PrologueId, title"):src.index("// One opening")]
    scenes, names = [], {"PrologueId": "prologue", "OpeningId": "open-", "EndingId": "end-"}
    for part in re.split(r"new StoryScene \{ id = ", "new StoryScene { id = " + written)[1:]:
        who, d = re.match(r"(\w+)(?:\((\d+)\))?", part).groups()
        lines = []
        for call in re.finditer(r"\b([NSB])\((.*?)\),\s*$", part, re.M):
            args = strings(call.group(2))
            lines.append(("narrator", args[0]) if call.group(1) == "N" else ("boss", args[2]) if call.group(1) == "B" else (args[0], args[1]))
        scenes.append((names[who] + (dists[int(d)][0] if d else ""), lines))
    # null in a table: that scene is written out line by line above.
    opens = [strings(m.group(1)) if m.group(1) else None
             for m in re.finditer(r"\bnull\b|new\[\]\s*\{([^{}]*)\}", array_block(src, "open"))]
    boss = [strings(m.group(1)) if m.group(1) else None
            for m in re.finditer(r"\bnull\b|new\[\]\s*\{([^{}]*)\}", array_block(src, "bossLine"))]
    ends = []
    for grp in re.finditer(r"\bnull\b|new\[\]\s*\{((?:\s*new\[\]\s*\{[^{}]*\},?)+)\s*\}", array_block(src, "end")):
        ends.append([strings(r) for r in re.findall(r"new\[\]\s*\{([^{}]*)\}", grp.group(1))] if grp.group(1) else None)
    extra_src = re.search(r"string\[\]\s+openExtra\s*=\s*\{(.*?)\};", src, re.S).group(1)
    extra = [m.group(1) for m in re.finditer(r'null|"((?:[^"\\]|\\.)*)"', extra_src)]
    assert len(opens) == len(boss) == len(ends) == len(extra), (len(opens), len(boss), len(ends), len(extra))
    for d, (did, dname) in enumerate(dists[-len(opens):]):  # the tables end with the last district
        if opens[d]:
            opening = [("narrator", dname + "."), (opens[d][0], opens[d][1])]
            if extra[d] is not None:
                opening.append(("narrator", extra[d]))
            opening.append(("narrator", "Somewhere at the end of the breach, it waits."))
            scenes.append(("open-" + did, opening))
        if ends[d]:
            scenes.append(("end-" + did, [("boss", boss[d][2])] + [(w, t) for w, t in ends[d]]))
    return scenes


def model(name):
    os.makedirs(MODELS, exist_ok=True)
    path = os.path.join(MODELS, name + ".onnx")
    lang, who, quality = name.split("-")
    for ext in (".onnx", ".onnx.json"):
        dst = path[:-5] + ext
        if not os.path.exists(dst):
            url = f"{HF}{lang.split('_')[0]}/{lang}/{who}/{quality}/{name}{ext}"
            print("downloading", url)
            # Download beside the cache and move it in only once complete, so a broken download is never
            # mistaken for a cached model on the next run (urlretrieve raises on a short read).
            tmp = dst + ".part"
            try:
                urllib.request.urlretrieve(url, tmp)
                os.replace(tmp, dst)
            finally:
                if os.path.exists(tmp):
                    os.remove(tmp)
    return path


def ffmpeg(src, dst, filters):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", src, "-af", filters, "-ac", "1", "-ar", str(SR),
                    "-c:a", "libvorbis", "-q:a", "5", dst], check=True)


def finish(fx):
    """Shared end of every chain: loudness, a short lead-in, a soft tail."""
    return ",".join(x for x in [fx, "loudnorm=I=-16:TP=-1.5:LRA=11", f"aresample={SR}",
                                "adelay=120", "apad=pad_dur=0.25", "alimiter=limit=0.84:level=false"] if x)


def sound(kind, seconds=3.2):
    """Made sounds for the lines in *asterisks*: a howl, screaming steel, a sun going dark."""
    t = np.arange(int(SR * seconds)) / SR
    env = np.minimum(1, t / 0.25) * np.clip((seconds - t) / 1.2, 0, 1)
    rng = np.random.default_rng(7)
    noise = rng.standard_normal(len(t))
    if kind == "howl":
        f = 260 + 180 * np.sin(np.pi * np.minimum(t / 2.4, 1)) + 6 * np.sin(2 * np.pi * 5.5 * t)
        ph = 2 * np.pi * np.cumsum(f) / SR
        x = np.sin(ph) + 0.45 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph) + 0.08 * noise
    elif kind == "steel":
        f = 900 + 500 * np.sin(2 * np.pi * 0.35 * t) + 40 * np.sin(2 * np.pi * 13 * t)
        ph = 2 * np.pi * np.cumsum(f) / SR
        rumble = np.convolve(noise, np.ones(400) / 400, "same") * 6
        x = 0.5 * np.sign(np.sin(ph)) * (0.5 + 0.5 * np.sin(2 * np.pi * 3 * t)) + rumble
    else:  # dark: a falling rumble and a long whoosh
        f = 70 * np.exp(-t / 2.5) + 28
        ph = 2 * np.pi * np.cumsum(f) / SR
        whoosh = np.convolve(noise, np.ones(60) / 60, "same") * 3 * np.exp(-((t - 1.2) ** 2) / 0.8)
        x = np.sin(ph) + 0.5 * np.sin(2 * ph) + whoosh
    x = np.tanh(1.5 * x) * env
    return (x / np.max(np.abs(x)) * 0.9 * 32767).astype(np.int16)


def main():
    from piper import PiperVoice, SynthesisConfig
    only = sys.argv[1] if len(sys.argv) > 1 else ""
    os.makedirs(OUT, exist_ok=True)
    loaded, manifest = {}, []
    for scene, lines in script():
        for i, (who, text) in enumerate(lines):
            key = f"{scene}-{i:02d}"
            manifest.append((key, who, text))
            if not scene.startswith(only):
                continue
            dst = os.path.join(OUT, key + ".ogg")
            with tempfile.TemporaryDirectory() as tmp:
                raw = os.path.join(tmp, "raw.wav")
                cue = re.fullmatch(r"\*(.*)\*", text.strip())
                if cue:
                    kind = "howl" if "howl" in cue.group(1) else "steel" if "steel" in cue.group(1) else "dark"
                    with wave.open(raw, "wb") as w:
                        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                        w.writeframes(sound(kind).tobytes())
                    ffmpeg(raw, dst, finish("aecho=0.8:0.5:60|130:0.3|0.15"))
                else:
                    v = VOICES[who]
                    if v["model"] not in loaded:
                        loaded[v["model"]] = PiperVoice.load(model(v["model"]))
                    say = text
                    for a, b in SAY.items():
                        say = re.sub(r"\b" + re.escape(a) + r"\b", b, say)
                    with wave.open(raw, "wb") as w:
                        loaded[v["model"]].synthesize_wav(say, w, syn_config=SynthesisConfig(length_scale=v["length"]))
                    pitch = v.get("pitch", 0)
                    shift = f"rubberband=pitch={2 ** (pitch / 12):.4f}" if pitch else ""
                    ffmpeg(raw, dst, finish(",".join(x for x in [shift, v.get("fx", "")] if x)))
            print(key, who, "|", text)
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "lines.tsv"), "w", encoding="utf-8") as f:
        f.write("clip\tspeaker\tline\n")
        for row in manifest:
            f.write("\t".join(row) + "\n")
    print(len(manifest), "lines")


if __name__ == "__main__":
    main()

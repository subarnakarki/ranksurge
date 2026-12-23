#!/usr/bin/env python3
"""Designs a character's voice from words with Qwen3-TTS VoiceDesign (Apache 2.0). Runs on a CPU.

  python agent-tools/open_voices.py <character> <out-dir> [takes]

Characters are in cutscenes/voices.json. Needs `pip install qwen-tts soundfile`. Keep the take you like: the Base model
can clone it, which is how a character keeps one voice across every scene.
"""
import json, pathlib, sys, time
import soundfile as sf, torch
from qwen_tts import Qwen3TTSModel

who, out, takes = sys.argv[1], pathlib.Path(sys.argv[2]), int(sys.argv[3]) if len(sys.argv) > 3 else 3
c = json.loads((pathlib.Path(__file__).parent / "cutscenes/voices.json").read_text())[who]
out.mkdir(parents=True, exist_ok=True)
model = Qwen3TTSModel.from_pretrained("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", device_map="cpu", dtype=torch.bfloat16)
for k in range(1, takes + 1):
    t = time.time(); torch.manual_seed(100 + k)
    wavs, sr = model.generate_voice_design(text=c["text"], language="English", instruct=c["voice"])
    sf.write(out / f"{who}-take{k}.wav", wavs[0], sr)
    print(who, k, f"{len(wavs[0]) / sr:.1f}s of voice in {time.time() - t:.0f}s", flush=True)

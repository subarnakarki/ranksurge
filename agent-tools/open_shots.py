#!/usr/bin/env python3
"""Animates first frames with Wan 2.2 (Apache 2.0) on a free public Hugging Face Space.

  HF_TOKEN=... python agent-tools/open_shots.py <out-dir> [shot-id ...]

Shots are in cutscenes/shots.json. Needs `pip install gradio_client`. A free account has 5 GPU minutes a day and a
5-second, 6-step shot reserves about 70 seconds. Never commit or print the token.
"""
import json, os, pathlib, shutil, sys, time
from gradio_client import Client, handle_file

here = pathlib.Path(__file__).parent / "cutscenes"
job, out, only = json.loads((here / "shots.json").read_text()), pathlib.Path(sys.argv[1]), sys.argv[2:]
out.mkdir(parents=True, exist_ok=True)
if not os.environ.get("HF_TOKEN"):
    sys.exit("HF_TOKEN is empty: add it as a repository secret")
client = Client(job["space"], token=os.environ["HF_TOKEN"], httpx_kwargs={"timeout": 120})
failed = 0
for s in job["shots"]:
    if only and s["id"] not in only:
        continue
    t = time.time()
    try:
        r = client.predict(input_image=handle_file(str(here / s["frame"])), prompt=s["prompt"], steps=s["steps"], duration_seconds=s["seconds"],
                           guidance_scale=1, guidance_scale_2=1, seed=s["seed"], randomize_seed=False, api_name="/generate_video")
        v = r[0]["video"] if isinstance(r[0], dict) else r[0]
        shutil.copy(v, out / f"{s['id']}.mp4")
        print(s["id"], f"done in {time.time() - t:.0f}s", flush=True)
    except Exception as e:  # keep the shots that worked
        failed += 1
        print(s["id"], "failed:", type(e).__name__, str(e)[:500], flush=True)
sys.exit(1 if failed else 0)

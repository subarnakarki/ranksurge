#!/usr/bin/env python3
"""Builds a Higgsfield batch file from short shot notes, so names stand in for picture ids and shared text is written once.

Usage: python3 film_batch.py <folder> <notes.txt> [--only a,b] [--out requests.json]
Folder holds refs.json ({"kai-c": "<job or media id>"}) and text.json ({"LOOK": "...", "KAI": "..."}).

notes.txt, one block per picture or clip, blocks split by a line of ===:
  @ name | video 6 precision            (or: video 8 director, image 9:16, image 3:2, image 9:16 edit)
  @ name | video 5 frames first last    (films from the picture called first to the picture called last, no other pictures)
  @ name | video 6 from first           (starts on the exact picture called first; other names in the text become "the first picture")
  free text; {kai-c} becomes <<<image_n>>> and adds the picture, $LOOK is replaced from text.json ($ texts may use {names} too)
Prints name, seconds and pictures. Next: give requests.json to generate_video_batch or generate_image_batch (12 at a time;
--out gets a -2, -3 ... file for each further dozen), then note the jobs with film_jobs.py.
"""
import argparse, json, os, re

a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
a.add_argument("folder"); a.add_argument("notes"); a.add_argument("--only"); a.add_argument("--out", default="requests.json")
o = a.parse_args()
refs, text = (json.load(open(os.path.join(o.folder, f))) for f in ("refs.json", "text.json"))
only, reqs = o.only and o.only.split(","), []
for block in re.split(r"^===\s*$", open(o.notes).read(), flags=re.M):
    if not block.strip():
        continue
    head, body = block.strip().split("\n", 1)
    name, kind = (x.strip() for x in head.lstrip("@ ").split("|"))
    if only and name not in only:
        continue
    for _ in range(3):
        body = re.sub(r"\$([A-Z_0-9]+)", lambda m: text[m.group(1)], body)
    if " from " in kind:
        body = re.sub(r"\{[a-z0-9-]+\}", "the first picture", body)
    used = []
    def pic(m):
        if m.group(1) not in refs:
            raise SystemExit(f"{name}: no picture called {m.group(1)}")
        if m.group(1) not in used:
            used.append(m.group(1))
        return f"<<<image_{used.index(m.group(1)) + 1}>>>"
    body = re.sub(r"\{([a-z0-9-]+)\}", pic, body).strip()
    if len(used) > 10:
        raise SystemExit(f"{name}: {len(used)} pictures, at most 10")
    k, p = kind.split(), {"prompt": body, "medias": [{"role": "image_references", "value": refs[u]} for u in used]}
    if k[0] == "video" and k[2] == "frames":
        if used:
            raise SystemExit(f"{name}: a frames clip cannot name other pictures")
        p["medias"] = [{"role": r, "value": refs[u]} for r, u in zip(("start_image", "end_image"), k[3:5])]
        used, k[2] = k[3:5], "precision"
    if k[0] == "video" and k[2] == "from":
        p["medias"] = [{"role": "start_image", "value": refs[k[3]]}]
        used, k[2] = [k[3]], "precision"
    if k[0] == "video":
        p.update(model="kling_4_5_preview", duration=int(k[1]), prompt_mode=k[2], aspect_ratio="9:16", resolution="480p", draft=True)
    else:
        p.update(model="gpt_image_2_6", aspect_ratio=k[1], resolution="2k", quality="high", use_case=k[2] if len(k) > 2 else "film_story")
    reqs.append((name, p))
    print(f"{len(reqs) - 1:3d} {name:16s} {kind:20s} {', '.join(used)}")
base, ext = os.path.splitext(o.out)
for n in range(0, len(reqs), 12):
    part = reqs[n:n + 12]
    path = o.out if n == 0 else f"{base}-{n // 12 + 1}{ext}"
    json.dump({"names": [x for x, _ in part], "requests": [{"index": n + i, "params": p} for i, (_, p) in enumerate(part)]}, open(path, "w"), indent=1)
    print("wrote", path)

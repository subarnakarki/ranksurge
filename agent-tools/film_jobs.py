#!/usr/bin/env python3
"""Notes which Higgsfield job belongs to which picture, clip or sound, and downloads the finished files.

Usage: python3 film_jobs.py <folder> <session.jsonl> <download folder> [history.json ...]
history.json: saved results of show_generations; files are then found by the time each job was made, without waiting for each job.
Reads the batch calls and results out of a Claude session log. A batch must have been sent as
{"ref": "sandbox:<any path>/<file>.json#/requests"} with <file>.json (from film_batch.py) also in <folder>.
Writes <folder>/jobs.json (every take, newest last) and puts finished pictures into refs.json under their name.
Files are saved as <name>.<ext>; an older take is kept as <name>~1.<ext>, <name>~2.<ext> ...
"""
import json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone

folder, log, out = sys.argv[1:4]
made = {}
for h in sys.argv[4:]:
    for x in json.load(open(h))["items"]: made[x["id"]] = (x["createdAt"], x["type"])
os.makedirs(out, exist_ok=True)
calls, takes, urls = {}, [], {}
def texts(c):
    if isinstance(c, str): return [c]
    return [x.get("text", "") for x in c or [] if isinstance(x, dict)]
for line in open(log):
    if "generate_" not in line and "job_id" not in line and "cloudfront" not in line:
        continue
    try: content = json.loads(line).get("message", {}).get("content")
    except ValueError: continue
    if not isinstance(content, list): continue
    for c in content:
        if c.get("type") == "tool_use" and re.search(r"generate_(image|video|audio)_batch$", c["name"]):
            r = c["input"].get("requests")
            if isinstance(r, str):
                try: r = json.loads(r)
                except ValueError: continue
            if isinstance(r, dict): calls[c["id"]] = os.path.basename(r["ref"].split("#")[0].replace("sandbox:", ""))
        elif c.get("type") == "tool_result":
            for t in texts(c.get("content")):
                if c["tool_use_id"] in calls:
                    f = os.path.join(folder, calls[c["tool_use_id"]])
                    try: jobs = json.loads(t)["jobs"]
                    except (ValueError, KeyError): continue
                    if not os.path.exists(f): continue
                    q = json.load(open(f))
                    byi = {r["index"]: (n, r["params"]) for n, r in zip(q["names"], q["requests"])}
                    for j in jobs:
                        if j.get("job_id") and j["job_id"] not in {x["job"] for x in takes}:
                            n, p = byi[j["index"]]
                            takes.append({"name": n, "job": j["job_id"], "seconds": p.get("duration", 0), "file": os.path.basename(f)})
                for m in re.finditer(r'"job_id":"([0-9a-f-]{36})"((?:(?!"job_id").)*)', t, flags=re.S):
                    u = re.search(r'"(https://[^"]+\.(?:png|jpe?g|mp4|webp|mp3|wav))"', m.group(2))
                    if u: urls[m.group(1)] = u.group(1)
def find(job):
    at, kind = made[job]
    ext = {"video": "mp4", "image": "png", "audio": "mp3"}[kind]
    for d in (0, 1, -1):
        u = f"{base}/hf_{datetime.fromtimestamp(int(at) + d, timezone.utc):%Y%m%d_%H%M%S}_{job}.{ext}"
        if subprocess.run(["curl", "-sfIo", os.devnull, u]).returncode == 0: return job, u
    return job, None
base = os.path.dirname(next(reversed(urls.values()), ""))
with ThreadPoolExecutor(8) as ex:
    urls.update((j, u) for j, u in ex.map(find, [x["job"] for x in takes if x["job"] in made and x["job"] not in urls]) if u)
refs = json.load(open(os.path.join(folder, "refs.json")))
last = {}
for t in takes:
    t["take"] = last[t["name"]]["take"] + 1 if t["name"] in last else 1
    t["url"] = urls.get(t["job"]); last[t["name"]] = t
for t in takes:
    if not t["url"]: continue
    ext = os.path.splitext(t["url"])[1]
    newest = [x for x in takes if x["name"] == t["name"] and x["url"]][-1]
    name = t["name"] if t is newest else f'{t["name"]}~{t["take"]}'
    if t is newest and not t["seconds"] and ext not in (".mp3", ".wav"): refs[t["name"]] = t["job"]
    stamp, path = os.path.join(out, "." + t["job"]), os.path.join(out, name + ext)
    if not os.path.exists(stamp):
        subprocess.run(["curl", "-sf", "-o", stamp, t["url"]], check=True)
    if os.path.exists(path): os.remove(path)
    os.link(stamp, path)
json.dump(refs, open(os.path.join(folder, "refs.json"), "w"), indent=1)
json.dump(takes, open(os.path.join(folder, "jobs.json"), "w"), indent=1)
wait = [t["name"] for t in last.values() if not t["url"]]
print(len(takes), "takes,", sum(bool(t["url"]) for t in takes), "finished; waiting:", " ".join(wait) or "none")

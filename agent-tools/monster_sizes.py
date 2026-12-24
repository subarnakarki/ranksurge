"""Prints how big every monster and boss stands in battle, biggest first, and flags minions that rival a boss.

Usage: node agent-tools/fbx-to-glb.js <scratch-dir> <fbx>... > sizes.txt ; python agent-tools/monster_sizes.py sizes.txt

Reads the bind sizes fbx-to-glb.js prints (pass every Models/Monsters/*/*.fbx) and the heights in Core/BattleLayout.cs.
Bulk is the cube root of width x height x length. CI checks the same rule on the imported models
(MonsterModelTests.MinionsAreSmallerThanEveryBoss).
"""
import json
import pathlib
import re
import sys

if len(sys.argv) != 2:
    sys.exit(__doc__)
code = (pathlib.Path(__file__).parent.parent / "unity/Assets/Ranksurge/Scripts/Core/BattleLayout.cs").read_text()
number = lambda name: float(re.search(name + r" = ([\d.]+)f", code)[1])
table = lambda name: {k: float(v) for k, v in re.findall(r'\["(\w+)"\] = ([\d.]+)f', re.search(name + r" = new.*?\};", code, re.S)[0])}
minion, boss, minions, bosses = number("EnemyHeight"), number("BossHeight"), table("MinionScale"), table("BossScale")

rows = []
for line in open(sys.argv[1]):
    if not line.startswith("{"):
        continue
    d = json.loads(line)
    key, (x, y, z) = d["file"][:-4], d["size"]
    is_boss = key.startswith("boss-")
    name = key[5:] if is_boss else "ant" if key == "hive-soldier" else key
    h = boss * bosses.get(name, 1) if is_boss else minion * minions.get(name, 1)
    s = h / y
    rows.append((key, is_boss, x * s, h, z * s * (0.63 if key == "wolf" else 1),  # the wolf without its tail, as in the CI test
                 (x * y * z) ** (1 / 3) * s))
if not any(r[1] for r in rows):
    sys.exit("No bosses in the input: pass every monster FBX to fbx-to-glb.js")
longest = min(max(r[2:5]) for r in rows if r[1])
bulk = min(r[5] for r in rows if r[1])
print(f"{'model':14} {'width':>6} {'height':>6} {'length':>6} {'bulk':>6}")
for key, is_boss, w, h, l, b in sorted(rows, key=lambda r: -r[5]):
    big = not is_boss and (b >= bulk or max(w, h, l) >= longest)
    print(f"{key:14} {w:6.2f} {h:6.2f} {l:6.2f} {b:6.2f}{'  AS BIG AS A BOSS' if big else ''}")

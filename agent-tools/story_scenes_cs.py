#!/usr/bin/env python3
"""Writes the scenes of a line sheet into Story.cs and their word-for-word test into StoryTests.cs.

Usage: python3 story_scenes_cs.py <lines.txt> <Story.cs> <StoryTests.cs>
Sheet format: see cut_voice_clips.py. One-time effects (shake, flash, bind, crack, rift) play on the first line of a take only.
Each scene keeps its title, kind and district; only its lines change.
"""
import re, sys
NAMES = {"kai": "Kai", "sera": "Sera Vance", "mina": "Narae Seol", "doha": "Gunho Pyo", "veyra": "Veyra", "officer": "Bureau Officer", "noodle": "Noodle Man", "young": "Young Sera"}
DISTRICTS = ["old-market", "harbor-7", "subway-9", "skyline", "red-spire", "rift-core", "hollow-sun"]
sheet, story, tests = sys.argv[1:4]
q = lambda s: "null" if s in (None, "-", "") else '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'
where = lambda s: "PrologueId" if s == "prologue" else ("OpeningId" if s.startswith("open-") else "EndingId") + f"({DISTRICTS.index(s.split('-', 1)[1])})"
code, said, scene, bg = {}, {}, "", "arena"
for l in open(sheet, encoding="utf-8").read().splitlines():
    if l.startswith("# "): scene = l[2:].strip(); code[scene], said[scene], bg = [], [], "arena"
    elif l.startswith("@"):
        f = l[1:].split(); cam, fx, show, right, first = f[1], f[2], f[3], f[4], True
        if len(f) > 5: bg = f[5]
    elif l.strip():
        who, text = re.match(r"((?:boss:)?[^:]+): (.*)", l).groups()
        if who in ("sera", "mina", "doha", "veyra"): right = who
        elif who.startswith("boss:"): right = "m:" + show
        keep = [x for x in fx.split(",") if x != "-" and (first or x in ("smoke", "embers", "dark"))]
        left = "null" if bg == "sky" or (who == "kai" and right == "-" and first and f[0].startswith("n")) else '"kai"'
        a = [q(who), q(text), left, q(right), q(bg), q(cam if first else "still"), q(",".join(keep)), q(show)]
        while a[-1] == "null": a.pop()
        code[scene].append(" " * 20 + f"S({', '.join(a)}),"); first = False
        said[scene].append(" " * 16 + q((who[5:] if who.startswith("boss:") else NAMES[who]) + ": " + text))
t = open(story, encoding="utf-8").read()
for s, L in code.items():
    t, n = re.subn(r"(new StoryScene \{ id = " + re.escape(where(s)) + r", [^\n]*\n\s*\{\n).*?(\n\s{16}\}\},)", lambda m: m[1] + "\n".join(L) + m[2], t, count=1, flags=re.S)
    assert n == 1, s
open(story, "w", encoding="utf-8").write(t)
t = open(tests, encoding="utf-8").read()
for s, L in said.items():
    t, n = re.subn(r"(Says\(Story\." + re.escape(where(s)) + r",\n).*?\);\n", lambda m: m[1] + ",\n".join(L) + ");\n", t, count=1, flags=re.S)
    assert n == 1, s
open(tests, "w", encoding="utf-8").write(t)
print(sum(map(len, code.values())), "lines in", len(code), "scenes")

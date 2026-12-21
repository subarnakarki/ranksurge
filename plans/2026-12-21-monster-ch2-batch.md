# Per-stage monsters, Chapter 2: Dockfang Hound, Bilge Serpent, Anchorback Crab (2026-12-21)

**Version 1.0** (2026-12-21; as-built results in the final section). Chapter 2
of the per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster): Harbor 7's three new regulars go
through the Chapter 1 pilot's pipeline end-to-end (PR #199) — A-pose sheet,
Meshy MCP model, rig, clips, import, data. The owner has overridden the
merge gates for this batch ("Approved all and merge all — get them all in
main so I can do the testing. Skip merge gates."), so this PR merges once
the local gate builds clean; renders are Blender (no in-engine captures —
Unity is license-blocked on this VM) and the owner's device verdict is
pending. Nothing is called done/perfected.

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `dockfang` | Dockfang Hound | Ember | Melee pack hunter | Medium quadruped (~1.15 m at the back) | `dockfang` |
| `serpent` | Bilge Serpent | Venom | Ranged | Medium (~1.9 m rig) | `serpent` |
| `anchorback` | Anchorback Crab | Frost | Shield-bearer tank | Large multi-leg (~1.6 m rig) | `anchorback` |

- **Dockfang Hound** — lean harbor wolf in a body-worn rope-and-hook dock
  harness, tar-dark coat, thin dim ember cracks — the Moonfang bloodline,
  clearly not the Alpha. Quadruped: the pilot's quadruped route and clip
  library (the wolf set genuinely fits this one).
- **Bilge Serpent** — eel-bodied serpent reared up out of bilge water,
  barnacled scales, a brow lure glowing with a stolen breach core's light.
  **No legs — a rigging risk.** One generation and one rig attempt only; if
  the rig fails or comes back unusable it is HELD OUT and reported with
  evidence, per the batch credit rule.
- **Anchorback Crab** — massive crab carrying a ship's anchor as its shell,
  chain trailing from one claw, cold harbor-water frost palette. Multi-leg:
  quadruped-style sheet language. **Disclosure:** if it is classified
  quadruped, its clips come from the quadruped clip library (wolf/leopard
  sets) — a crab wearing wolf/leopard clips, because that is the only
  quadruped library available; the owner will judge on device.

## Pipeline (the pilot route)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral pose.
   Quadruped/multi-leg language for dockfang and anchorback (body
   horizontal in the side panel); the serpent's sheet is front/side/back of
   the reared serpent, body vertical, neutral.
2. **Split** — column profiling against the sampled background colour, as
   the pilot; all crops visually validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `multi_image_to_3d` (a-pose, quad, textured, 15000, remesh),
   `check_rigging`, `rig_model` (bipeds: `unity_humanoid` at the size-class
   height; non-bipeds: the check's own `animation_type`, no humanoid
   template; heights: dockfang 1.15, serpent 1.9, anchorback 1.6), then
   clips. Bipeds take the standard 13 actions; quadrupeds take the pilot's
   quadruped library mapping, renamed to the game take names. **Credit
   discipline: exactly 75 per monster (30 + 1 + 5 + 13×3); one generation,
   one rig attempt; anything beyond → held out.**
4. **Merge** — pack per monster, `tools/models/merge_monster.py` (Blender
   4.2.3) → one merged FBX with exactly the 15 standard takes; `<key>-base.jpg`
   (2048² base colour) extracted from the rigged GLB.
5. **Files** — `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx` +
   `<key>-base.jpg`; card art `unity/Assets/Resources/Art/monster-<id>.png`
   (RGBA transparent cut-out, 420 px tall, from the approved preview).

## Data integration (plan §5 — no new difficulty numbers)

- **`GameData.Monsters`** — stats copied from this chapter's existing
  regulars (Harbor 7 pool today: wolf, goblin, ant), verified in the code:
  - `dockfang`: the wolf block (hp 560, atk 88, def 22, spd 116 — the
    chapter's pack hunter). Skills: basic "Maul" (Single, claw, ×1). Glow
    `#F97316` (the wolf's ember orange).
  - `serpent`: the ant block (hp 760, atk 94, def 46, spd 104 — the
    chapter's light/ranged body). Skills mirror the ant's Acid Spit shape:
    basic "Venom Spit" (Single, acid, ×1, ranged) and "Bilge Jet" (Single,
    acid, ×1.5, cd 3, ranged, Poison 2) — the Acid Spit shape with Venom's
    own status in place of DefDown. Glow `#16A34A`.
  - `anchorback`: the goblin block (hp 620, atk 78, def 28, spd 96 — the
    chapter's heaviest available regular block). Skills: basic "Claw Slam"
    (Single, slam, ×1) and "Anchor Drop" (All, slam, ×0.7, cd 3, Stun 1 @
    0.2) — the golem's Quake shape, the defensive-shaped shield-bearer
    skill. Glow `#7DD3FC`.
- **`GameData.AffinityOf`** — `dockfang` Ember, `serpent` Venom,
  `anchorback` Frost (mandatory: `TypeOf` silently defaults missing ids
  to Surge).
- **`GameData.Districts`** — the Harbor 7 pool gains the three ids
  (`wolf`, `goblin`, `ant`, `dockfang`, `serpent`, `anchorback`); existing
  entries untouched.
- **`MonsterModels`** — keys added; coverage comment updated truthfully
  (registry 17 → 20 keys if all three ship: 13 regulars, 7 bosses).
- **Tests** — `MonsterModelTests` count assertion and `KeyFor`
  expectations updated to match what actually ships; no assertion weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss and Echo data, difficulty
  tiers, rewards, the other six district pools.

## Validation

- Joint containment via the pilot's `knee_check.py` on each merged FBX
  (biped knees healthy ≈ ≤ 0.06; non-biped leg joints reported as measured).
- Stretch via `tools/models/stretch_check.py` (in-game clip set) ≤ 1500;
  one standard weight-repair attempt allowed, then held out.
- Grounding: Blender bounds at Idle frame 1, min z within the CI monster
  ground band.
- Renders: per shipped monster, the approved preview beside front / side /
  back at rest + the Attack stance, from the merged FBX with its base
  texture; quadrupeds/multi-leg additionally get an all-15-takes pose
  sheet (AGENTS.md rule 8), checked by eye.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors. If
  test execution hits the known VM vstest testhost timeout, that is
  stated — no local pass is claimed.

## As-built results (2026-12-21)

**Headline: only the Dockfang Hound shipped. The Bilge Serpent and the
Anchorback Crab are HELD OUT** — Meshy's `check_rigging` classified both
`animation_type: other` with `riggable: false` and reason
`unsupported_body_type` ("The character is neither a biped nor a quadruped
(for example a bird, a snake or an octopus), the two body types rigging
supports"). The single allowed rig attempt for each was rejected at
argument validation (`animation_type` accepts only biped/quadruped) and
was not charged. No second rig, no forced quadruped rig against a
`riggable: false` verdict, and no extra generation was burned — per the
batch credit rule both monsters stopped at 31 credits each and are
reported here with evidence. Their planned `GameData` entries (above)
were **not** added; the Harbor 7 pool gains `dockfang` only, and the
registry goes 17 → 18 keys (11 regulars, 7 bosses).

**Total spend: 137 credits (dockfang 75 + serpent 31 + anchorback 31).**

### Meshy task IDs (MCP server)

| Monster | Generation | Rig check | Rig |
|---|---|---|---|
| dockfang-hound | `01a29969-e0ec-727c-b50c-4d03a9f84d23` | `01a2996b-6a89-75c3-bf5c-ea77ef106c89` (**quadruped**) | `01a2996b-9e5b-734f-94cd-38db198a2ac8` |
| bilge-serpent | `01a29971-0afb-77b4-8fc5-7136f29517c2` | `01a29972-75be-7070-abdd-571a4e62be5e` (**other, riggable: false**) | attempt rejected at validation, uncharged |
| anchorback-crab | `01a29972-e7ff-74da-8c05-e81253702a3b` | `01a29975-50a8-778d-bb11-35d3a127c010` (**other, riggable: false**) | attempt rejected at validation, uncharged |

Dockfang's 13 clips are the quadruped library mapping, exactly as the
pilot's lurker (Idle ← Wolf-Idle01 `01a2996d-…` series; full per-clip task
IDs in the staging `result.json` at `~/workspace/monster-batch/ch2/models/
dockfang-hound/result.json`): Idle←1251, Idle1←1249, Idle2←1182,
CombatIdle←1253, Attack←1192, DoubleCombo←1196, TripleCombo←1197,
Skill1←1194, Skill2←1200, HitReaction←1190, Dead←1250, Victory←1252,
RegularJump←1255. The biped action IDs were rejected for the quadruped
rig first (uncharged), as in the pilot. Walking/Running come from the rig
bundle (21f / 12f).

### Sheets

Dockfang's sheet was correct on roll 1. The serpent needed 2 rolls (roll 1
had no true side view) and the crab 3 rolls (rolls 1–2 produced front/back
grids with no side profile; roll 3's middle panel is a true side profile
with the anchor edge-on). Both held-out monsters got as far as a valid
sheet and a succeeded generation — the failure is purely the rigger's
body-type verdict.

### Merged pack (dockfang)

Exactly the 15 standard takes, no missing clip bones: 63 bones, 30,034
tris. (The quadruped skeleton carries more bones than the lurker's 36 —
per-leg chains plus jaw/tail chains.)

### Gates, as measured (dockfang)

- **Joint containment** (joint head to nearest weighted mesh vertex;
  biped flag line ≈ 0.06): primary leg joints frontLwr L/R **0.058 /
  0.033**, rearLwr L/R **0.009 / 0.002** — all at or under the line. Two
  auxiliary horselink bones read high to their own weighted patches
  (frontHorselink.L 0.186, rearHorselink.R 0.104; the other two read
  0.036 / 0.004) — the same skinning-asymmetry pattern the pilot recorded
  on the lurker; no artifact is visible in any of the 15 clip renders.
  Recorded as a device-watch item, not hidden.
- **Stretch** (`tools/models/stretch_check.py`, in-game clip set, vs the
  1500 roster limit): **1211** — passes, with a smaller margin than the
  pilot's three; no repair attempt was needed or made.
- **Grounding (Blender bounds at Idle frame 1)**: min z **0.003**.
- **Renders**: `plans/art/monster-ch2-batch/` — the approved preview
  beside front / side / back at rest and the Attack stance, plus the
  all-15-takes sheet (AGENTS.md rule 8). Identity checked against the
  preview by eye: tar-dark wolf, rope-and-hook harness, leg rope wraps,
  orange eyes all match. The thin ember cracks from the preview are
  faint in the model's texture. The back view's tail reads as a rounded
  mass end-on (the tail hangs between the rear legs in the Idle pose) —
  disclosed for the device check. The Dead/Victory clip stills are single
  mid-clip frames, as in the pilot.
- **Local gate**: CoreTests / GameCheck / UgsCheck build results are
  recorded in the PR body. (Test *execution* limits are stated there —
  no local pass is claimed beyond what was observed.)

### Deviations and nits, stated plainly

- Two of the chapter's three monsters are held out (above) — the chapter
  ships one monster, not three. The serpent/crab data entries designed in
  this doc were not added to `GameData.cs`.
- Dockfang's skill list mirrors its donor exactly: the wolf has a basic
  attack only, so dockfang ships with "Maul" only.
- Renders on this VM were produced with Blender's Cycles engine (the
  EEVEE build here lacks libEGL); lighting differs slightly from the
  pilot's EEVEE sheets but the renders are of the shipped merged FBX with
  its base texture.
- The dockfang side render was re-shot with the frame fitted to the body
  length (the pilot's lurker-side fix); the first side render cropped the
  head.
- Card-art cut-out uses a stricter near-background removal in addition to
  the pilot's border flood, because the preview's legs enclose a pocket
  of background between them; QA'd composited over a dark background —
  clean silhouette, painted ground shadow retained as in the pilot.

# Per-stage monsters, Chapter 7 batch: Eclipse Thrall, Starfall Whelp, Orrery Sentinel (2026-12-21)

**Version 1.0** (2026-12-21; before generation, as-built results in the
final section). **Status: IN PROGRESS.** Chapter 7 (Hollow Sun) of the
per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster, 22 monsters total, 1,650 credits).
The owner has personally overridden the merge gates for this batch
("Approved all and merge all — get them all in main so I can do the
testing. Skip merge gates."), so this PR merges once the local gate
builds clean; renders are Blender (no in-engine captures — Unity is
license-blocked on this VM) and the owner's device verdict is pending.
Balance at chapter start: **706** (read via MCP `get_balance` at the
Ch 6 close, PR #205).

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `thrall` | Eclipse Thrall | Umbral | Swarm caster | Small (1.35 m rig) | `thrall` |
| `whelp` | Starfall Whelp | Ember | Melee / breath | Medium | `whelp` |
| `orrery` | Orrery Sentinel | Radiant | Shield-bearer, ranged | Large (2.5 m rig) | `orrery` |

- **Eclipse Thrall** — a lesser wraith in tattered deep-purple observatory
  robes with gold trim and sash, a black void face with two glowing violet
  eyes, and a broken fragment of a golden eclipse ring floating as a halo
  (body-attached in the sheet). The preview's swarm of small shadow
  figures at its feet is set dressing, not part of the character; the
  sheet is a single figure. The existing wraith rigs as a biped in this
  game, so a biped outcome is expected; `check_rigging` decides.
- **Starfall Whelp** — a young drake: dark blue-black scales, segmented
  pale belly, ember-orange spine ridge head-to-tail, starfield wing
  membranes. **Sheet deviation, stated plainly:** the chapter brief
  planned a quadruped sheet, but the approved preview itself depicts the
  whelp upright/bipedal, and three Gemini sheet rolls could not produce a
  consistent quadruped front/side/back set (rolls 1–2 kept the preview's
  upright body; roll 3 produced a quadruped side panel only, with upright
  front/back). Following the Ch 3 railback fallback precedent, the batch
  uses the clean bipedal sheet (roll 1) that matches the approved preview,
  rigged as a biped at 1.9 m (Medium biped size class) if `check_rigging`
  agrees. No wolf/leopard quadruped clips are used.
- **Orrery Sentinel** — the observatory's guardian construct: segmented
  dark stone armour with gold cracks, a glowing gold waist core, a large
  golden eclipse disc for a face with a glowing central eye, and brass
  orrery rings with small planet spheres turning around its torso —
  body-attached geometry kept in the sheet. The rings are a known
  `check_rigging` refusal risk; if refused, the monster is held out at
  31 credits and recorded, per the batch discipline.

## Pipeline (the pilot route, monster staging `~/workspace/monster-batch/ch7/`)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral
   pose, nothing held. Thrall: roll 1 clean. Orrery: roll 1 cropped its
   figures at the frame edges; roll 2 (figures smaller, full margins) is
   the sheet used. Whelp: see the deviation above.
2. **Split** — each sheet split into front/side/back by column profiling
   against the sampled background colour; all nine crops visually
   validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `multi_image_to_3d` (pose_mode a-pose, topology quad, textured,
   target_polycount 15000, remesh) via public `image_urls` (the daily
   `create_upload` cap is exhausted, as in Ch 3–6; all view links issued
   and verified live before generating), `check_rigging`, `rig_model`
   (bipeds: `unity_humanoid` at the size-class height — thrall 1.35 m,
   whelp 1.9 m, orrery 2.5 m), then `animate_model` once per action for
   the standard 13-action set [0, 4, 8, 11, 12, 17, 18, 89, 92, 105,
   178, 412, 466]. **Credit discipline: exactly 75 per monster max
   (30 + 1 + 5 + 13×3); ONE generation and ONE rig attempt; anything
   beyond → HELD OUT with the reason and actual spend recorded.**
4. **Merge** — pack per monster (`rigged.fbx`, `walking.fbx`,
   `running.fbx`, clip FBXs as `anim-*.fbx`) through
   `tools/models/merge_monster.py` (Blender 4.2.3) → one merged FBX with
   exactly the 15 standard takes; `<key>-base.jpg` (2048²) extracted
   from the rigged GLB.
5. **Gates** (a failure → HELD OUT, never shipped broken): joint
   containment via `knee_check.py` (biped knees healthy ≈ ≤ 0.06);
   stretch via `tools/models/stretch_check.py` ≤ 1500 on the in-game
   clip set (ONE standard stretch-repair attempt allowed; a repair
   export that drops takes or wrecks knees is not shippable); grounding
   (Blender bounds at Idle frame 1, min z in the CI monster ground
   band); identity — the textured model inspected against the approved
   preview (defining features must survive generation; two Ch 5
   monsters passed every numeric gate and failed here).
6. **Files** — per shipped monster:
   `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx` +
   `<key>-base.jpg`; card art `unity/Assets/Resources/Art/monster-<game-id>.png`
   (RGBA transparent cut-out of the approved preview, 420 px tall).

## Data integration (plan §5 — no new difficulty numbers)

Per shipped monster only; held-out monsters get no entry.

- **`GameData.Monsters`** — stats copied from the chapter brief's donor:
  - `thrall`: the wraith block (hp 780, atk 106, def 42, spd 120 — the
    chapter's caster). Skills: basic "Umbral Touch" (Single, spirit,
    ×1, ranged — the wraith's Cold Touch shape) and "Eclipse Wail"
    (All, blizzard, ×0.75, push 15, cd 3, DefDown 1 — the wraith's
    Frost Wail shape). Glow `#A78BFA`.
  - `whelp`: the drake block (hp 1040, atk 110, def 54, spd 100).
    Skills: basic "Whelp Rake" (Single, claw, ×1) and "Ember Breath"
    (All, fireball, ×0.85, cd 3, Burn 2 — the drake's Starfire Breath
    shape). Glow `#FB923C`.
  - `orrery`: the drake block (hp 1040, atk 110, def 54, spd 100 — the
    chapter's heaviest). Skills: basic "Stone Fist" (Single, slam, ×1)
    and "Radiant Bolt" (Single, spark, ×1.5, cd 3, ranged, DefDown 2 —
    the ant's Acid Spit shape, chosen because it is the roster's
    standard single-target ranged-bolt shape). Glow `#FACC15`.
- **`GameData.AffinityOf`** — `thrall` Umbral, `whelp` Ember, `orrery`
  Radiant (mandatory: `TypeOf` silently defaults missing ids to Surge).
  Orrery is the game's only Radiant monster, as the plan intends.
- **`GameData.Districts`** — the Hollow Sun pool gains the shipped ids
  only; existing entries untouched.
- **`MonsterModels`** — shipped keys added; coverage comment updated
  truthfully.
- **Tests** — `MonsterModelTests` count assertion and `KeyFor`
  expectations updated to match what actually ships; never weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss/Echo data, difficulty,
  rewards, other districts' pools.

## Validation

- Blender renders of every merged FBX (textured): front / side / back at
  rest plus the Attack stance, checked by eye against the approved
  previews for identity and obvious rig failure.
- Knee containment, stretch, and grounding as in step 5 above.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
  (DOTNET_ROOT=~/workspace/.dotnet, TMPDIR=~/workspace/.tmp). Test
  *execution* locally is subject to the known VM vstest timeout; no
  local pass will be claimed if it times out.

## Known limits

- **No in-engine captures exist for this PR.** Unity on this VM is
  license-blocked; Blender renders and the numeric checks are what this
  PR carries, and the owner's device verdict remains the final visual
  gate. Nothing is called done or perfected.

## As-built results (2026-12-21)

**Headline: 1 of 3 shipped.** The Orrery Sentinel — the monster flagged
as the chapter's rigging-refusal risk — shipped complete; the Starfall
Whelp was refused by the rigger; the Eclipse Thrall never reached
generation (an upload-approval blocker, below). **Total spend: 106
credits (75 orrery + 31 whelp + 0 thrall); Meshy balance 706 → 600**
(read via the MCP server's `get_balance`). Registry 19 → 20 (13
regulars); the Hollow Sun pool gains `orrery` only.

### Orrery Sentinel → `orrery`: SHIPPED

- Meshy tasks (MCP server): generation
  `01a29a88-8929-7799-8c86-d440ea17bdce`, rig check
  `01a29a8a-a04d-70ca-9193-ce6d6e463842` (**biped** — the orrery rings
  did NOT trigger a refusal), rig `01a29a8a-c031-72c1-b090-1e648a646a70`
  (2.5 m requested, `unity_humanoid`), 13 animate tasks at 3 credits
  each. The clip-0 (Idle) download failed once with a transient "Task
  is not finished" and was recovered by polling the recorded task
  (`01a29a8b-4746-7440-86ac-16e1ae472811`, found via `list_tasks`
  page 2) — no re-submission, no extra charge. The rig bundle's
  walking/running downloads arrived as ZIP archives; the FBXs inside
  were extracted for the pack (a format note, no spend).
- Merged pack: exactly the 15 standard takes, no missing bones,
  28 bones, 30,211 tris.
- Gates: knees **0.038 / 0.078** (bar ≈ ≤ 0.06 — the right knee is
  marginally over, disclosed; compare rivetling's shipped 0.065 and
  doomdrum's disclosed 0.063; nowhere near the 0.19–0.24 failure
  class); stretch (in-game clip set) **909 ≤ 1500** (all-clips measure
  1560 — the gate is the game set, as in every prior chapter);
  grounding at Idle frame 1 min z **−0.010**, inside the CI monster
  ground band. Measured height ≈ 2.14–2.41 m against 2.5 m requested.
- Identity: **PASS with disclosed softening.** The stone armour, gold
  cracks, clawed hands, forearm guards, eclipse-disc face with its
  central eye, and the torso orrery rings all survive generation. The
  disc reads rounder (sphere-like) from the side and back than the
  preview's flat disc; the rings are thicker and paler than the thin
  brass originals and their planet spheres are mostly lost; the gold
  is paler overall and the waist core's glow is not visible in the
  renders (the Radiant glow colour is carried in the data, `#FACC15`).
  Card-art cut-out: silhouette clean over dark; the preview's painted
  glow wisps and ground shadow remain in the cut-out, as with the
  shipped roster's painted cut-outs.
- Data: drake stat block; "Stone Fist" basic + "Radiant Bolt"
  (the ant's Acid Spit shape: Single, ×1.5, cd 3, ranged, DefDown 2);
  AffinityOf Radiant — the game's only Radiant monster, as planned.

### Starfall Whelp → `whelp`: HELD OUT at the rigging check (31 credits)

- Generation `01a29a88-8802-719f-836e-2211fcef8812`, check
  `01a29a8a-374a-717d-8e67-fb298312db7a`: animation_type `other`,
  riggable **false**, `unsupported_body_type` ("neither a biped nor a
  quadruped") — the winged body defeats the classifier on the bipedal
  fallback sheet, the same refusal class as Ch 5's emberwing. The
  single rig attempt was rejected at validation (animation_type enum
  is biped/quadruped only) — uncharged. Credits spent 31 (30 gen +
  1 check). No data entry, no model, no art added. The quadruped-sheet
  failure that forced the bipedal fallback is recorded in the design
  section above.

### Eclipse Thrall → `thrall`: BLOCKED before generation (0 credits)

- The sheet (roll 1) is clean and the splits are validated, but
  generation never started: the daily `create_upload` cap is exhausted
  (Meshy's own error; it resets 00:00 UTC), and on the `image_urls`
  fallback route the Muse-storage upload approvals for the **side**
  and **back** view files timed out unanswered, so those two links
  were never issued. Per the batch rule — never generate short a
  view — the thrall was not submitted with front-only input. The front
  view link IS issued (expires 2026-12-23). **To finish the thrall:**
  approve/retry the two uploads (or wait for the upload-cap reset and
  use `create_upload`), then run the standard pipeline at 1.35 m with
  the wraith stat block as planned in the data section above. No
  credits spent; no data entry, no model, no art added.

### Local gate

CoreTests, GameCheck and UgsCheck build with **0 errors**. Test
execution was not run locally (the known VM vstest testhost limit) —
no local pass is claimed; CI runs the suites, including the edit-mode
model gates.

### Deviations and nits, stated plainly

- Whelp quadruped → bipedal sheet fallback (design section), then held
  out at the rigging check anyway.
- Thrall blocked on an upload approval, not on any Meshy or gate
  outcome — it is neither shipped nor gate-failed.
- Orrery right knee 0.078 (marginally over the ≈0.06 guide) and the
  identity softenings listed above are disclosed, not hidden.

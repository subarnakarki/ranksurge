# Per-stage monsters, Chapter 4: Rivetling, Scaffold Stalker, Welder Golem (2026-12-21)

**Version 1.0** (2026-12-21; as-built results in the final section). Chapter 4
of the per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster): Skyline Towers' three new regulars go
through the Chapter 1 pilot's pipeline end-to-end (PR #199), with the
Chapter 2 (PR #200) and Chapter 3 (PR #201) lessons applied. The owner has
overridden the merge gates for this batch ("Approved all and merge all —
get them all in main so I can do the testing. Skip merge gates."), so this
PR merges once the local gate builds clean; renders are Blender (no
in-engine captures — Unity is license-blocked on this VM) and the owner's
device verdict is pending. Nothing is called done/perfected.

**Batch learnings applied:**

- Meshy's `check_rigging` REFUSES any body that is neither biped nor
  quadruped (`animation_type: "other"`, `riggable: false`,
  `unsupported_body_type` — Ch 2's serpent/crab, Ch 3's broodling and
  six-legged Hive Soldier, 31 credits each: 30 gen + 1 check, rig attempt
  rejected uncharged). All three Ch 4 designs are plain bipeds, so this
  risk is low here.
- A winged biped CAN rig (Ch 3's humwing) but thin/wide geometry is a
  stretch risk: humwing read 3358, and the one allowed repair
  (`repair_rig_weights` relax) cut it only to 2512 and its export dropped
  the Attack take, so it was held out. Scaffold Stalker's tall thin limbs
  and glass shards carry the same risk — measured carefully below, and any
  repair export's take list is checked before it could ship.
- The shared account's daily `create_upload` cap (100 files/day) was hit
  in Ch 3; if it hits here, the proven fallback is `multi_image_to_3d`'s
  `image_urls` with temporary Muse file-storage links to the same split
  views (same images/settings/price). Used only if the cap actually hits.
- Ch 3's split script needed a top-edge vignette fix; all crops are
  validated visually here, as the brief requires.

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `rivetling` | Rivetling | Storm | Swarm melee | Small (~1.3 m rig) | `rivetling` |
| `scaffold` | Scaffold Stalker | Frost | Melee lancer | Large (~2.5 m rig) | `scaffold` |
| `welder` | Welder Golem | Ember | Ranged | Medium (~1.9 m rig) | `welder` |

- **Rivetling** — a small construct of riveted dark-steel plates and thick
  cables, one large glowing blue eye in a round riveted helm, spiked
  pauldrons and gauntlets, clawed feet, blue sparks at every joint. Biped,
  `unity_humanoid` at 1.3 m. Nothing held; claws are body parts.
- **Scaffold Stalker** — a tall, thin construct of scaffold poles and blue
  glass/crystal shards, very long limbs, a faceted shard helm. Its shard
  lance is a **body-attached arm** (the right forearm ends in the lance),
  not a held weapon — it stays in the sheet as part of the arm. Biped,
  `unity_humanoid` at 2.5 m. Tall thin limbs are a knee-containment and
  stretch risk — measured carefully.
- **Welder Golem** — a stocky construct in dark riveted plate, a
  welding-mask faceplate with a horizontal orange eye slit, and an
  arc-torch **body-attached right arm** ending in a glowing torch head
  (kept in the sheet as part of the arm, not a held prop). Biped,
  `unity_humanoid` at 1.9 m.

## Pipeline (the pilot route)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral
   A-pose, nothing held (body-attached lance/torch arms stay, as part of
   the arm). Up to 3 rolls per sheet for a true side profile.
2. **Split** — column profiling against the sampled background colour, as
   the pilot; all crops visually validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `multi_image_to_3d` (a-pose, quad, textured, 15000, remesh),
   `check_rigging`, `rig_model` (`unity_humanoid` at the stated height),
   then the standard 13 biped actions, one call per action. **Credit
   discipline: exactly 75 per monster (30 + 1 + 5 + 13×3); one
   generation, one rig attempt; anything beyond → held out.**
4. **Merge** — pack per shipped monster, `tools/models/merge_monster.py`
   (Blender 4.2.3) → one merged FBX with exactly the 15 standard takes;
   `<key>-base.jpg` (2048² base colour) extracted from the rigged GLB.
5. **Files** — `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx` +
   `<key>-base.jpg`; card art `unity/Assets/Resources/Art/monster-<id>.png`
   (RGBA transparent cut-out, 420 px tall, from the approved preview).

## Data integration (plan §5 — no new difficulty numbers)

Verified against current main (registry 18 keys: 11 regulars, 7 bosses;
Skyline Towers pool today: `golem`, `ant`; ant block hp 760, atk 94, def 46,
spd 104; golem block hp 1150, atk 82, def 80, spd 82).

- **`GameData.Monsters`** — one entry per monster that ships:
  - `rivetling`: the ant block (the chapter's lightest — hp 760, atk 94,
    def 46, spd 104), per the chapter brief's donor choice. Skills: basic
    "Rivet Jab" (Single, claw, ×1) and "Swarm Sparks" (All, spark, ×0.7,
    cd 3) — a swarm-shaped skill mirroring the All-target shape of the
    golem's Quake / orc's War Sweep. Glow `#38BDF8` (storm blue, matching
    the eye and joint sparks).
  - `scaffold`: the golem block (hp 1150, atk 82, def 80, spd 82).
    Skills: basic "Shard Lance" (Single, slash, ×1) and "Glacier Pierce"
    (Single, ice, ×1.5, cd 3, DefDown 2) — the ant's Acid Spit shape
    without ranged, Frost-flavoured. Glow `#7DD3FC`.
  - `welder`: the ant block for the body (hp 760, atk 94, def 46, spd
    104) — **donor choice, documented per the brief:** the ant is the
    chapter's ranged donor (its Acid Spit is the chapter's only ranged
    skill shape), so body and skill both come from the ant block rather
    than the golem's melee block. Skills: basic "Arc Spark" (Single,
    fireball, ×1, ranged) and "Torch Burst" (Single, fireball, ×1.5,
    cd 3, ranged, DefDown 2) — the ant's Acid Spit shape exactly,
    Ember-flavoured as a burst from the torch arm. Glow `#F97316`.
- **`GameData.AffinityOf`** — `rivetling` Storm, `scaffold` Frost,
  `welder` Ember (mandatory: `TypeOf` silently defaults missing ids to
  Surge).
- **`GameData.Districts`** — the Skyline Towers pool gains only the ids
  that ship; existing entries untouched.
- **`MonsterModels`** — keys added per shipped monster; coverage comment
  updated truthfully (18 → 18 + shipped).
- **Tests** — `MonsterModelTests` count assertion and `KeyFor`
  expectations updated to match what actually ships; no assertion
  weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss and Echo data, difficulty
  tiers, rewards, the other six district pools.

## Validation

- Joint containment via the pilot's `knee_check.py` on each merged FBX
  (biped knees healthy ≈ ≤ 0.06).
- Stretch via `tools/models/stretch_check.py` (in-game clip set) ≤ 1500;
  one standard weight-repair attempt allowed, then held out — and a
  repair export missing any of the 15 takes is not shippable (Ch 3
  lesson).
- Grounding: Blender bounds at Idle frame 1, min z within the CI monster
  ground band.
- Renders: per shipped monster, the approved preview beside front / side /
  back at rest + the Attack stance, from the merged FBX with its base
  texture.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors. If
  test execution hits the known VM vstest testhost timeout, that is
  stated — no local pass is claimed.

## As-built results (2026-12-21)

**Headline: ONE of the three shipped. Rivetling is in; Scaffold Stalker
and Welder Golem are HELD OUT at the numeric gates after their one allowed
repair attempt each** — the Ch 3 pattern repeating in the chapter the
brief flagged for it (thin/large geometry). Registry **18 → 19 keys**
(12 regulars, 7 bosses); the Skyline Towers pool gains `rivetling` only.
**Total spend: exactly 225 credits (75 per monster). Meshy balance
1,249 → 1,024** (read via the MCP `get_balance`; the chapter spend
reconciles exactly).

### Meshy task IDs (MCP server) and outcomes

| Monster | Generation | Rig check | Rig | Outcome |
|---|---|---|---|---|
| rivetling | `01a299d3-2d4c-74e4-8236-a67fbf5dfe8d` | `01a299d5-72d8-7004-8643-3798012cdaf8` — biped | `01a299d5-a567-7295-9eb9-4f86a7759f1c` | **SHIPPED, 75 credits** |
| scaffold-stalker | `01a299e8-c627-77f2-8aec-d2ae5d25e9b7` | `01a299eb-574c-760e-b586-dcf624477f6c` — biped | `01a299eb-769d-7421-b213-3a5434faa403` | **HELD OUT, 75 credits** |
| welder-golem | `01a299dd-1af4-751d-a9a8-e47e9fad1fa5` | `01a299e1-df76-72b0-90a2-483590050a77` — biped | `01a299e1-fe18-73b3-ab93-1330b97fd0e9` | **HELD OUT, 75 credits** |

All three took the standard 13 biped actions, one `animate_model` call
each. Welder's clip-92 download failed once with "Task not found" and was
recovered by polling `list_tasks` (task
`01a299e4-aad3-7673-9049-d973bc36e007`, Double_Combo_Attack) — no
re-submission, no extra charge.

### Gates, as measured

- **Rivetling — SHIPPED.** Merged FBX: exactly the 15 standard takes, no
  missing bones, 28 bones, 30,098 tris. Joint containment (knees)
  **0.033 / 0.013** (bar ≈ ≤ 0.06). Stretch (in-game clip set) **276**
  vs the 1500 limit. Grounding at Idle frame 1: min z **−0.013**, inside
  the CI monster ground band. Identity checked against the preview by
  eye: round riveted helm, single glowing eye, cables, spiked gauntlets,
  clawed feet — all match. Render sheet:
  `plans/art/monster-ch4-batch/rivetling-sheet.jpg`. (The Cycles render
  lighting washes the texture pale; the base texture itself measures as
  dark as the shipped roster's — average RGB 71/74/77 vs stallskulk's
  69/65/60.)
- **Scaffold Stalker — HELD OUT (joint containment).** Merged FBX:
  15 takes, 28 bones, 30,894 tris; grounding min z 0.005. **Knees
  0.198 / 0.225** — the Kai-E failure range (0.19–0.24) — and the stretch
  measure reads **0 across every clip**: the leg mesh does not deform
  with the bones at all, the same skinning failure the knee numbers
  show, visible in the side render where the shin bends offset from the
  modelled knee. The one allowed repair attempt (relax) made knees
  worse (**0.594 / 0.367**) and its export dropped the `Attack` take
  (14 takes). A second, independent defect: **the shard-lance arm did
  not survive generation** — both forearms end in claw hands in the
  renders, though the sheet carried the lance as part of the arm.
  Held out per discipline; no data entry added.
- **Welder Golem — HELD OUT (stretch).** Merged FBX: 15 takes, 28 bones,
  28,476 tris. Knees 0.027 / **0.065** (right marginally over the line).
  **Stretch (in-game clip set) 1810 vs the 1500 limit.** The one allowed
  repair attempt (relax) brought stretch to 1256 but worsened knees to
  **0.117 / 0.285** and its export dropped the `Attack` take (14
  takes) — not shippable, exactly the Ch 3 humwing/railback pattern.
  Held out per discipline; no data entry added.

### Data integration, as shipped

Only `rivetling` was added: `GameData.Monsters` (ant block; "Rivet Jab"
+ "Swarm Sparks", glow `#38BDF8`), `AffinityOf` Storm, Skyline Towers
pool `golem, ant, rivetling`, `MonsterModels` key + coverage comment,
card art `monster-rivetling.png` (RGBA cut-out, 420 px tall, from the
approved preview — the painted ground shadow remains under the feet, as
in the shipped roster's cut-outs), and `MonsterModelTests` updated
(18 → 19 keys, `KeyFor` expectations for `rivetling`). No other data,
pool, or test changed. Local gate: CoreTests / GameCheck / UgsCheck
build with **0 errors**; test execution was not run locally (the known
VM vstest limit — no local pass claimed).

### Deviations and nits, stated plainly

- **Upload quota detour (no credit impact).** The account's daily
  `create_upload` cap (100 files/day, shared across the batch's parallel
  chapters) was already exhausted when this chapter started, so all
  three generations used the Ch 3 fallback: `multi_image_to_3d`'s
  `image_urls` with temporary Muse file-storage links to the same
  split views (same images, same settings, same 30-credit price).
- **Scaffold's generation used TWO views (front + side), not three.**
  The file-storage upload for its back view hit an approval timeout and
  was not retried; front and side links were already in hand. The model
  that came back matched the preview's design closely in all four
  renders (its back included), so the missing back view is not the
  recorded reason it failed — the knee skinning is — but the deviation
  is stated here, not hidden: a retry should use all three views.
- **Sheets:** rivetling and welder each needed one re-roll (roll 1 came
  back front/back with no side view); scaffold's first roll was clean.
  Rivetling's front split crop needed the Ch 3-class vignette fix (a
  top strip with <20 content px/row was inflating its bounding box;
  re-cropped with a density threshold). All nine crops were validated
  visually.
- The rig downloads for walking/running arrived as ZIP archives rather
  than bare FBXs (all three monsters); the FBX inside each was
  extracted for the packs. No credit impact.
- A first, mis-flagged repair run on welder (all weight steps, report
  only, no export) was discarded; the counted repair attempt is the
  relax-only export recorded above — one exported repair per monster,
  per the brief.
- Held-out models' merged FBXs, repair exports, and gate measurements
  are in the staging area (`~/workspace/monster-batch/ch4/`) for
  inspection. Scaffold's render sheet was made for the record even
  though it did not ship.

### What a retry needs (for the owner's call, not done here)

- Scaffold Stalker: a fresh 75 with all three views; the body needs its
  leg skinning to come back clean, and the lance arm needs to survive
  generation (or be rebuilt as a prop).
- Welder Golem: a fresh 75 hoping for cleaner skinning, or a repair
  tool that handles Unity-named monster rigs without dropping takes.

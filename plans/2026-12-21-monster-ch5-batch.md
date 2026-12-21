# Per-stage monsters, Chapter 5: Cinder Climber, Spire Emberwing, Doomdrum Brute (2026-12-21)

**Version 1.0** (2026-12-21; as-built results in the final section). Chapter 5
of the per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster): Red Spire's three new regulars go
through the Chapter 1 pilot's pipeline end-to-end (PR #199), with the
Chapters 2–4 lessons applied (PRs #200, #201, #203). The owner has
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
  rejected uncharged). All three Ch 5 designs are bipeds, so this risk is
  low here.
- A winged small biped CAN rig (Ch 3's humwing) but is a stretch risk:
  humwing read 3358, and the one allowed repair (`repair_rig_weights`
  relax) cut it only to 2512 while its export dropped the Attack take, so
  it was held out. The Spire Emberwing's wings carry exactly this risk —
  measured honestly below, and any repair export's FULL gate set (knees +
  take list) is re-verified before it could ship (Ch 4's welder/scaffold
  repairs fixed stretch while breaking knees and dropping Attack).
- The shared account's daily `create_upload` cap (100 files/day) will
  likely be exhausted; the proven fallback is `multi_image_to_3d`'s
  `image_urls` with temporary Muse file-storage links to the same split
  views (same images/settings/price). Every view's link is verified live
  before generating — Ch 4 generated one monster from 2 views after a
  back-view upload timed out; that is not repeated silently here: if a
  view link fails, the upload is fixed first, never generated short.

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `cinder` | Cinder Climber | Ember | Fast melee | Medium (~1.85 m rig) | `cinder` |
| `emberwing` | Spire Emberwing | Storm | Ranged | Small (~1.25 m rig) | `emberwing` |
| `doomdrum` | Doomdrum Brute | Surge | Support bruiser | Large (~2.45 m rig) | `doomdrum` |

- **Cinder Climber** — a lean, wiry red-skinned climber with glowing
  lava-crack veins, pointed ears and a sharp-toothed grin. Its climbing
  picks are **body-attached**: curved pick blades strapped to the backs of
  its hands/wrists and to its feet, part of the sheet and the model, not
  held weapons. Tattered banner scraps hang at its waist over a black
  sash; leather wraps bind forearms and shins. Biped, `unity_humanoid`
  at 1.85 m.
- **Spire Emberwing** — a small upright winged imp-drake: dark
  reddish-brown scales, plated cream chest, horned draconic head with a
  purple crystal crest, and two large bat-like wings whose membranes glow
  ember-orange. A long spiked tail curls behind clawed digitigrade feet.
  Biped, `unity_humanoid` at 1.25 m. Wings are a stretch risk (see
  learnings) — measured, not assumed.
- **Doomdrum Brute** — a huge green orc with gold surge-crack markings and
  glowing gold fists, in fur-trimmed black spiked plate. A large war drum
  is **strapped across its chest** on crossed straps and two banner poles
  are **strapped to its back** — both body-worn, both in the sheet and the
  model. Biped, `unity_humanoid` at 2.45 m.

## Pipeline (the pilot route)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral
   A-pose, nothing held (body-attached picks, drum and banner poles stay,
   as part of the body gear). Up to 3 rolls per sheet for a true side
   profile.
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

Verified against current main (registry 19 keys: 12 regulars, 7 bosses;
Red Spire pool today: `orc`, `golem`; orc block hp 1000, atk 110, def 58,
spd 98; golem block hp 1150, atk 82, def 80, spd 82).

- **`GameData.Monsters`** — one entry per monster that ships:
  - `cinder`: the orc block (the chapter's fast body — hp 1000, atk 110,
    def 58, spd 98), per the chapter brief's donor choice. Skills: basic
    "Pick Slash" (Single, slash, ×1) and "Ember Rush" (Single, slash,
    ×1.5, cd 3, Burn 2) — a fast-melee skill mirroring the ant's Acid
    Spit shape without ranged, Ember-flavoured. Glow `#F97316`.
  - `emberwing`: the orc block (the chapter's lightest), per the brief.
    Skills mirror the ant's Acid Spit shape exactly, Storm-flavoured as
    spark spit from above the melee line: basic "Spark Spit" (Single,
    spark, ×1, ranged) and "Crackling Spit" (Single, spark, ×1.5, cd 3,
    ranged, DefDown 2). Glow `#FACC15` (storm lightning yellow).
  - `doomdrum`: the golem block (the chapter's heaviest — hp 1150,
    atk 82, def 80, spd 82), per the brief. **Support-skill check,
    stated plainly: NO support/buff skill shape exists among monster
    skills** — every monster skill in `GameData.Monsters` is a Single or
    All damage skill (hunter skills have Shield/Heal/AtkUp shapes, but
    no monster does), so per the brief's fallback the rallying drumbeat
    is NOT invented as a new mechanic. Skills: basic "Drum Maul"
    (Single, slam, ×1) and "Doomdrum Slam" (All, slam, ×0.7, cd 3,
    Stun 1 @ 0.2) — the golem's Quake shape, named for the drum it
    pounds. Glow `#FBBF24` (Surge gold, matching the preview's fists).
- **`GameData.AffinityOf`** — `cinder` Ember, `emberwing` Storm,
  `doomdrum` Surge (mandatory: `TypeOf` silently defaults missing ids to
  Surge).
- **`GameData.Districts`** — the Red Spire pool gains only the ids that
  ship; existing entries untouched.
- **`MonsterModels`** — keys added per shipped monster; coverage comment
  updated truthfully (19 → 19 + shipped).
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
  repair export that drops takes or wrecks the knees is not shippable
  (Ch 3/Ch 4 lesson): the full gate set is re-verified after any repair.
- Grounding: Blender bounds at Idle frame 1, min z within the CI monster
  ground band.
- Renders: per shipped monster, the approved preview beside front / side /
  back at rest + the Attack stance, from the merged FBX with its base
  texture.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors. If
  test execution hits the known VM vstest testhost timeout, that is
  stated — no local pass is claimed.

## As-built results (2026-12-21)

**Headline: NONE of the three shipped — all three are HELD OUT, each at a
different gate.** This PR is therefore a plan-doc-only evidence record
(the Ch 3 precedent, PR #201): no models, no data, no art, no test
changes. Registry stays **19 keys** (12 regulars, 7 bosses); the Red
Spire pool is unchanged (`orc`, `golem`). **Total spend: 181 credits
(75 + 31 + 75). Meshy balance 1,024 → 843** (read via the MCP
`get_balance`; the chapter spend reconciles exactly).

### Meshy task IDs (MCP server) and outcomes

| Monster | Generation | Rig check | Rig | Outcome |
|---|---|---|---|---|
| cinder-climber | `01a29a0a-88a6-7336-9d82-f66d14c3f1cb` | `01a29a0c-437a-75d7-baa8-86cb3e3ec688` — biped | `01a29a0c-765d-77bb-a58e-3a0c2bc2f104` | **HELD OUT (identity), 75 credits** |
| spire-emberwing | `01a29a0f-6aff-7242-b0b0-e917075a3c66` | `01a29a11-b358-7121-94c4-a6e2b2eecb69` — **other, riggable FALSE** | — (rejected at validation, uncharged) | **HELD OUT (rigging refusal), 31 credits** |
| doomdrum-brute | `01a29a11-dc00-73c1-8105-a1ead970c659` | `01a29a14-0152-7198-b4b7-5374e49cd6d3` — biped | `01a29a14-2114-7623-aaf0-e56590c6aea6` | **HELD OUT (identity), 75 credits** |

All generations used the `image_urls` fallback (the account's daily
`create_upload` cap was already exhausted): temporary Muse file-storage
links to the same split views, same images/settings/price. All nine
links (3 views × 3 monsters) were issued successfully by the storage
tool before any generation, and every monster's generation was created
from all three views — no monster was generated short a view (the Ch 4
deviation, not repeated). A-pose sheets: cinder roll 2 (roll 1's side
was three-quarter), emberwing roll 2 (roll 1 hid the wings in front and
back), doomdrum roll 2 (roll 1 had only two views). All nine split crops
visually validated.

### Gates, as measured

- **Cinder Climber — HELD OUT (identity).** Pipeline complete: merged
  FBX with exactly the 15 standard takes, no missing bones, 28 bones,
  28,764 tris. Numeric gates PASS: knees **0.020 / 0.052** (bar ≈ ≤
  0.06); stretch (in-game clip set) **145** vs the 1500 limit; grounding
  at Idle frame 1 min z **+0.030**. But the generated texture is a flat,
  blotchy brown atlas and the model reads as a generic clay humanoid in
  every render: **no red skin, no lava-crack veins, no face features, no
  forearm/shin wraps, and the hand picks are absent** (empty clawed
  hands — the sheet itself, despite two prompt attempts, drew the picks
  as held pickaxes as in the preview, and Meshy then dropped them); one
  foot is deformed, ending in an elongated orange toe mass where its
  strapped pick should be. The silhouette (lean body, pointed ears,
  tattered banner skirt) is the only match. That is not the approved
  design, and the one-generation discipline leaves no re-roll. Render
  sheet: `plans/art/monster-ch5-batch/cinder-sheet.jpg`. No data entry
  added. (Measured model height 1.59 m against the 1.85 m rig request —
  moot, held out.)
- **Spire Emberwing — HELD OUT (rigging refusal).** `check_rigging`
  classified the winged drake `animation_type: "other"`,
  `riggable: false`, `unsupported_body_type` — "neither a biped nor a
  quadruped (for example a bird…)". The single rig attempt was rejected
  at argument validation (the enum accepts only biped/quadruped),
  uncharged. This is the Ch 2/Ch 3 refusal class, not Ch 3 humwing's
  biped outcome: the emberwing's drake body — digitigrade legs, long
  tail, wings — reads as a bird-like body to the rigger. Spend stopped
  at 31 credits per discipline. No data entry added.
- **Doomdrum Brute — HELD OUT (identity).** Pipeline complete: merged
  FBX with exactly the 15 standard takes, no missing bones, 28 bones,
  30,007 tris. Stretch (in-game clip set) **860** vs the 1500 limit;
  grounding at Idle frame 1 min z **+0.021**; knees **0.063 / 0.043**
  (left marginally over the ≈ 0.06 line — disclosed, not the deciding
  gate). The orc itself matches the preview well (green skin, gold
  crack markings, spiked fur-trimmed plate, both banner poles with
  emblem flags, tusks), **but the war drum did not survive generation**:
  the crossed chest straps are in the model and end at an armoured
  skirt — there is no drum. The drum is this monster's name, role and
  the brief's explicit body-worn requirement ("both in the sheet and
  model"); the sheet carried it in all three views, the model does not
  have it. The preview's glowing gold fists are also absent (plain
  green hands; texture-level). Held out per the identity gate — the
  Ch 4 scaffold precedent (signature body-attached item missing) —
  rather than shipping a Doomdrum Brute with no drum. Render sheet:
  `plans/art/monster-ch5-batch/doomdrum-sheet.jpg`. No data entry
  added. (Measured model height 2.20 m against the 2.45 m rig request
  — moot, held out.)

### Data integration, as shipped

None. No monster shipped, so `GameData.Monsters`, `AffinityOf`,
`Districts`, `MonsterModels`, card art and tests are all untouched, and
the registry assertion stays at 19 keys. The §"Data integration"
section above stands as the ready-to-apply spec if any of these
monsters is re-attempted in a future round (including the recorded
finding that no support/buff skill shape exists among monster skills,
so `doomdrum`'s second skill is the Quake-shaped "Doomdrum Slam", not
an invented rally mechanic).

### Deviations and nits, stated plainly

- **Upload quota detour (no credit impact).** All three generations
  used `multi_image_to_3d`'s `image_urls` with temporary Muse
  file-storage links, because the daily `create_upload` cap was already
  exhausted when the chapter started. The links cannot be fetched back
  from this VM (its egress proxy refuses muse.ai), so liveness was
  verified by the storage tool's per-file success receipts (all nine,
  with expiries) plus Meshy accepting and generating from all three
  views for every monster — the generations themselves are the proof
  the links were live.
- **Cinder's sheet kept held picks.** Two prompt attempts to make the
  hand picks wrist-mounted produced sheets with the picks held as
  pickaxes, exactly as the approved preview presents them; the foot
  picks are strapped in both. The sheet was accepted on its (correct)
  front/side/back views and the deviation recorded — and in the event
  Meshy dropped the hand picks from the model entirely, one of the
  identity failures above.
- **Walking/Running downloads arrived as ZIP archives** this round
  (each containing the animation FBX + a texture PNG); the FBXs were
  extracted for the merge packs. No cost or outcome impact.
- Local gate: CoreTests / GameCheck / UgsCheck build with **0 errors**
  (this PR changes no code — the builds verify the tree the evidence
  record lands on). Test execution was not run locally (the known VM
  vstest limit — no local pass claimed).

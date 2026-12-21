# Per-stage monsters, Chapter 6: Rift Shardling, Void Stalker, Breach Maw (2026-12-21)

**Version 1.0** (2026-12-21; as-built results in the final section). Chapter 6
of the per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster): Rift Core's three new regulars go
through the Chapter 1 pilot's pipeline end-to-end (PR #199), with the
Chapters 2–5 lessons applied (PRs #200, #201, #203, #204). The owner has
overridden the merge gates for this batch ("Approved all and merge all —
get them all in main so I can do the testing. Skip merge gates."), so this
PR merges once the local gate builds clean; renders are Blender (no
in-engine captures — Unity is license-blocked on this VM) and the owner's
device verdict is pending. Nothing is called done/perfected.

**Batch learnings applied:**

- Meshy's `check_rigging` REFUSES any body that is neither biped nor
  quadruped (`animation_type: "other"`, `riggable: false`,
  `unsupported_body_type` — Ch 2's serpent/crab, Ch 3's broodling and
  six-legged Hive Soldier, Ch 5's winged drake, 31 credits each: 30 gen +
  1 check, rig attempt rejected uncharged). **Two of this chapter's three
  designs are legless** (the levitating Shardling and the rock-anchored
  Breach Maw), so the refusal is the EXPECTED outcome for both: if refused,
  each stops at 31 credits with the verdict recorded — no forced rig, no
  second generation.
- **Identity is a gate, not a courtesy (Ch 5).** Two Ch 5 monsters passed
  every numeric gate but were held out because the generated model did not
  look like its approved preview (a flat blotchy texture atlas with the
  design's features gone; a namesake body-worn war drum that did not
  survive generation). The textured model is inspected against the preview
  before anything merges; numeric passes do not rescue a wrong-looking
  model.
- Biped models have been measuring shorter than the requested rig height
  (Ch 5: 1.59 m vs 1.85 requested; 2.20 m vs 2.45) — measured heights are
  recorded for anything that ships.
- ONE standard stretch-repair attempt is allowed where a numeric gate
  fails; a repair export that drops takes or wrecks knees is not
  shippable (the Ch 3/Ch 4 pattern).
- The shared account's daily `create_upload` cap is exhausted, so
  generations run via `multi_image_to_3d`'s `image_urls` fallback with
  temporary Muse file-storage links (same images, settings, price).
  **All view links must be issued and live before generating** — no
  monster is generated short a view (the Ch 4 deviation, not repeated).

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `shardling` | Rift Shardling | Storm | Swarm caster | Small (~1.3 m rig if it rigs) | `shardling` |
| `voidstalker` | Void Stalker | Umbral | Assassin melee | Large (~2.5 m rig) | `voidstalker` |
| `breachmaw` | Breach Maw | Venom | Ranged | Medium (~1.8 m rig if it rigs) | `breachmaw` |

- **Rift Shardling** — a levitating shard-creature: a horned head and a
  body of cracked dark rift crystal, violet rift-light bleeding from the
  cracks, clawed arms, and a tapered skirt of crystal shards dissolving
  into floating fragments below. **No legs, no ground contact.** Rig
  height 1.3 m if it rigs at all; the `check_rigging` refusal is expected
  (see learnings) and, if it comes, the monster is held out at 31 credits.
- **Void Stalker** — a tall, thin demon: smooth featureless mask face lit
  only by two electric-blue rift-light eyes, emaciated ribbed torso,
  overlong arms ending in huge curved claws, long digitigrade legs with
  clawed feet, dark blue-black skin with wispy shadow fringes at the
  shoulders, forearms and hips. Biped, `unity_humanoid` at 2.5 m.
- **Breach Maw** — a lamprey-like rift worm anchored by root-like tendrils
  to a floating chunk of dark rock: a thick segmented purple-blue neck
  rising in an S-curve from the rock, ending in a huge circular mouth of
  concentric rings of teeth around a glowing green throat. It bites at
  range by lunging on its stretched neck. **No legs** — same refusal
  expectation as the Shardling; rig height 1.8 m if it rigs.

## Pipeline (the pilot route)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral
   pose, nothing held. For the two legless designs the pose language is
   adapted (levitating / rock-anchored, body in the same posture in all
   three views). Up to 3 rolls per sheet for a true side profile.
2. **Split** — column profiling against the sampled background colour, as
   the pilot; all crops visually validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `multi_image_to_3d` (a-pose, quad, textured, 15000, remesh) via the
   `image_urls` fallback, `check_rigging`, `rig_model` (bipeds:
   `unity_humanoid` at the stated height), then the standard 13 biped
   actions, one call per action. **Credit discipline: exactly 75 per
   monster max (30 + 1 + 5 + 13×3); one generation, one rig attempt;
   anything beyond → held out.**
4. **Merge** — pack per shipped monster, `tools/models/merge_monster.py`
   (Blender 4.2.3) → one merged FBX with exactly the 15 standard takes;
   `<key>-base.jpg` (2048² base colour) extracted from the rigged GLB.
5. **Files** — `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx` +
   `<key>-base.jpg`; card art `unity/Assets/Resources/Art/monster-<id>.png`
   (RGBA transparent cut-out, 420 px tall, from the approved preview).

## Data integration (plan §5 — no new difficulty numbers)

Verified against current main (registry 19 keys: 12 regulars, 7 bosses;
Rift Core pool today: `demon`, `orc`; demon block hp 860, atk 120, def 48,
spd 112; orc block hp 1000, atk 110, def 58, spd 98).

- **`GameData.Monsters`** — one entry per monster that ships:
  - `shardling`: the demon block (the chapter's lightest — hp 860,
    atk 120, def 48, spd 112), per the chapter brief's donor choice.
    Skills mirror the demon's ranged-caster shape, Storm-flavoured:
    basic "Shard Bolt" (Single, spark, ×1, ranged) and "Rift Storm"
    (All, spark, ×0.8, cd 3) — the Hellfire shape without its Burn (no
    Storm status exists; none is invented). Glow `#A855F7` (the
    preview's violet rift-light).
  - `voidstalker`: the orc block (hp 1000, atk 110, def 58, spd 98), per
    the brief. Skills: basic "Void Claw" (Single, claw, ×1) and
    "Shadow Rend" (Single, claw, ×1.5, cd 3, Mark 2) — an assassin skill
    mirroring the ant's Acid Spit shape (Single, ×1.5, cd 3, status 2),
    melee, with Mark, Umbral's signature status. Glow `#60A5FA` (the
    preview's rift-light eyes).
  - `breachmaw`: the demon block (hp 860, atk 120, def 48, spd 112), per
    the brief. Skills mirror the ant's Acid Spit shape exactly,
    Venom-flavoured as a festering spit from the lunging maw: basic
    "Venom Spit" (Single, acid, ×1, ranged) and "Festering Spit"
    (Single, acid, ×1.5, cd 3, ranged, DefDown 2). Glow `#16A34A`
    (Venom green, the preview's glowing throat).
- **`GameData.AffinityOf`** — `shardling` Storm, `voidstalker` Umbral,
  `breachmaw` Venom (mandatory: `TypeOf` silently defaults missing ids
  to Surge).
- **`GameData.Districts`** — the Rift Core pool gains only the ids that
  ship; existing entries untouched.
- **`MonsterModels`** — keys added per shipped monster; coverage comment
  updated truthfully (19 → 19 + shipped).
- **Tests** — `MonsterModelTests` count assertion and `KeyFor`
  expectations updated to match what actually ships; no assertion
  weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss/Echo data, difficulty,
  rewards, other districts' pools.

## Validation

- Joint containment via the staging `knee_check.py` on each merged FBX
  (biped knees healthy ≈ ≤ 0.06).
- Stretch via `tools/models/stretch_check.py` (in-game clip set) vs the
  1500 roster limit; one standard repair attempt if it fails.
- Grounding: Blender bounds at Idle frame 1, min z within the CI monster
  ground band.
- Identity: Blender renders of each merged FBX (front / side / back at
  rest + Attack stance) beside the approved preview, checked by eye —
  the Ch 5 gate.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
  (DOTNET_ROOT=~/workspace/.dotnet, TMPDIR=~/workspace/.tmp). Test
  execution is not run locally (the known VM vstest limit — no local
  pass claimed).

## Known limits

- **No in-engine captures exist for this PR.** Unity on this VM is
  license-blocked, as previous monster PRs have stated; Blender renders
  and the numeric checks above are what this PR carries, and the owner's
  device verdict remains the final visual gate.
- This PR merges under the owner's batch override; models are NOT waived
  past their gates — failures are held out, not shipped.

## As-built results (2026-12-21)

**Headline: NONE of the three shipped — all three are HELD OUT.** The two
legless designs were refused by Meshy's rigger exactly as expected, and
the one biped failed the joint-containment gate after its one allowed
repair attempt. This PR is therefore a plan-doc + render-evidence record
(the Ch 3 / Ch 5 precedent): no models, no data, no art, no test changes.
Registry stays **19 keys** (12 regulars, 7 bosses); the Rift Core pool is
unchanged (`demon`, `orc`). **Total spend: 137 credits (31 + 75 + 31).
Meshy balance 843 → 706** (read via the MCP `get_balance`; the chapter
spend reconciles exactly).

### Meshy task IDs (MCP server) and outcomes

| Monster | Generation | Rig check | Rig | Outcome |
|---|---|---|---|---|
| rift-shardling | `01a29a20-a89c-723c-9d2f-1714cb8f860f` | `01a29a22-4970-74a5-ade9-fd42de3da703` — **other, riggable FALSE** | — (rejected at validation, uncharged) | **HELD OUT (rigging refusal), 31 credits** |
| void-stalker | `01a29a22-83c9-7618-8d46-b88f73df40c1` | `01a29a24-4ab9-7326-aa84-a8dbf46a6418` — biped | `01a29a24-695a-7720-8778-b089b8d05565` | **HELD OUT (joint containment), 75 credits** |
| breach-maw | `01a29a27-c60c-7642-8a64-4a5b374522d8` | `01a29a29-f3e1-7491-b606-d5b491dccbe6` — **other, riggable FALSE** | — (rejected at validation, uncharged) | **HELD OUT (rigging refusal), 31 credits** |

All three A-pose sheets were clean on roll 1 (true side profiles:
shardling in profile with the shard skirt edge-on, void-stalker in full
profile, breach-maw with the mouth disc edge-on). All generations used
the `image_urls` fallback (the account's daily `create_upload` cap was
already exhausted): temporary Muse file-storage links to the same split
views — all nine links issued successfully by the storage tool (expiry
2026-12-23) before any generation, and every generation was created
from all three views.

### Gates, as measured

- **Rift Shardling — HELD OUT (rigging refusal).** `check_rigging`
  classified the legless levitating shard-creature `animation_type:
  "other"`, `riggable: false`, `unsupported_body_type` — "neither a
  biped nor a quadruped". The single rig attempt was rejected at
  argument validation (the enum accepts only biped/quadruped),
  uncharged. This is the expected outcome recorded in §"The three
  monsters": a legless, ground-contact-free body has no rig route in
  this pipeline today. Spend stopped at 31 credits per discipline. No
  data entry added.
- **Void Stalker — HELD OUT (joint containment).** Full pipeline
  completed: rig at the requested 2.5 m (`unity_humanoid`), 13 clips,
  merged FBX with exactly the 15 standard takes, no missing bones,
  28 bones, 26,790 tris. **Knees 0.185 / 0.125** (bar ≈ ≤ 0.06; the
  left knee is at the edge of the Kai-E failure range 0.19–0.24) and
  stretch (in-game clip set) **8** vs the 1500 limit — the near-zero
  stretch alongside failed knees is the scaffold-stalker signature:
  the leg mesh barely deforms with the bones. Grounding at Idle
  frame 1: min z **+0.007**. Measured model height **2.13 m** against
  the 2.5 m rig request (the Ch 5 shorter-than-requested pattern).
  The ONE allowed repair attempt (`repair_monster_weights.py`, staging
  copy name-adapted to Unity bone names, export) made every number
  worse — knees **0.386 / 0.457**, stretch 222 — and its export dropped
  the `Attack` take (14 takes): not shippable, exactly the Ch 3/Ch 4
  pattern. Held out per discipline; no data entry added. Identity, for
  the record, was NOT the failure: the renders match the preview's
  design (smooth mask face with the two blue rift-light eyes, ribbed
  emaciated torso, overlong arms with huge curved claws, shadow spikes;
  the texture renders paler blue-grey than the preview's deep
  blue-black under Cycles lighting). Render sheet:
  `plans/art/monster-ch6-batch/voidstalker-sheet.jpg`. Two clip
  downloads (actions 8 and 11) failed after their animate tasks
  succeeded — "Task is not finished" / "Task not found" — and were
  recovered from the recorded task IDs in the driver's poll arguments
  (`01a29a25-58b4-769b-b46f-99746ed85e99`,
  `01a29a25-7c68-77e3-939c-25c252360378`) with no re-submission and no
  extra charge.
- **Breach Maw — HELD OUT (rigging refusal).** Same verdict class as
  the shardling: `animation_type: "other"`, `riggable: false`,
  `unsupported_body_type` — the legless rock-anchored worm is neither
  biped nor quadruped to the rigger. Rig attempt rejected at
  validation, uncharged; spend stopped at 31 credits. No data entry
  added.

### Data integration, as shipped

None. No monster shipped, so `GameData.Monsters`, `AffinityOf`,
`Districts`, `MonsterModels`, card art and tests are all untouched, and
the registry assertion stays at 19 keys. The §"Data integration"
section above stands as the ready-to-apply spec if any of these
monsters is re-attempted in a future round.

### Deviations and nits, stated plainly

- **Upload quota detour (no credit impact).** All three generations
  used `multi_image_to_3d`'s `image_urls` with temporary Muse
  file-storage links, because the daily `create_upload` cap was already
  exhausted when the chapter started. All nine links were issued (with
  expiries) before generating and Meshy accepted and generated from
  all three views for every monster — no Ch 4-style short generation.
- **Walking/Running downloads arrived as ZIP archives** (the Ch 4/Ch 5
  pattern); the FBXs were extracted for the void-stalker merge pack.
  No cost or outcome impact.
- The void-stalker repair run executed the staging tool's full step set
  (cross-leg, hem, relax) rather than relax alone; it is counted as
  the chapter's one repair attempt for that monster, and its export
  was rejected on the full re-measured gate set, not on any one number.
- Local gate: CoreTests / GameCheck / UgsCheck build with **0 errors**
  (this PR changes no code — the builds verify the tree the evidence
  record lands on). Test execution was not run locally (the known VM
  vstest limit — no local pass claimed).

### What a retry needs (for the owner's call, not done here)

- Rift Shardling / Breach Maw: Meshy's rigger cannot take a legless
  body today; both need a different rigging route (or a redesign with
  legs), not more Meshy credits on the same designs.
- Void Stalker: a fresh 75 hoping for cleaner leg skinning; the design
  itself generated faithfully.

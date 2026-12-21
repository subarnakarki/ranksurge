# Per-stage monsters, Chapter 1 pilot: Stallskulk, Canal Lurker, Strongbox Brute (2026-12-21)

**Version 1.1** (2026-12-21; v1.0 before generation, as-built results in the
final section). **Status: BUILT — PR open, awaiting the owner's device
verdict.** The pilot of
the per-stage monster plan (owner document, 2026-12-21, kept outside the
repo; owner scope locked 2026-12-21: 3 new regulars per chapter on top of the
existing roster, 22 monsters total, 1,650 credits): Chapter 1's three new
Old Market regulars go through the full pipeline end-to-end — A-pose sheet,
Meshy MCP model, rig, clips, import, data — before any other chapter is
batched. The pilot deliberately includes a quadruped (Canal Lurker):
quadruped rigging is this pipeline's one proven failure mode (the regular
ant was refused three times; the wolves' humanoid library clips folded
them into blobs — plans/2026-12-15-wolf-model-fix.md), so the pilot runs
the lurker through the MCP server's quadruped rigging route
(`rig_model` with `animation_type: quadruped`, which the December API
pipeline did not offer) and reports what actually happens.

## The three monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `stallskulk` | Stallskulk | Venom | Fast melee skirmisher | Small (~1.35 m rig) | `stallskulk` |
| `lurker` | Canal Lurker | Frost | Ranged spitter | Medium (quadruped, ~1.2 m at the back) | `lurker` |
| `strongbox` | Strongbox Brute | Surge | Melee bruiser, shield-bearer | Large (~2.4 m rig) | `strongbox` |

- **Stallskulk** — hunched goblin-kin scavenger in a hooded purple market
  shawl, lanterns and trinkets hanging from chains worn over its shoulders
  and arms, bare clawed feet. Its short rusted knives are **held** equipment,
  so per the A-pose rule (nothing held unless body-worn) the sheet and the
  model carry empty hands; the knives are recorded here as an open prop
  decision (a future held prop on the boss-prop pattern, or a re-generation
  with the knives in-mesh) — this PR does not invent a monster weapon-prop
  pipeline the plan doesn't have. Its skills still name the knives; the
  venom read is in the data (below).
- **Canal Lurker** — long sleek quadruped canal beast, wet dark fur,
  armoured segmented neck/spine plates, spine ridge, amber lantern-light
  eyes, oversized clawed webbed paws. Nothing held; no prop questions.
- **Strongbox Brute** — broad goblin brute, iron market strongbox strapped
  to its back (gold Surge glow at the coin slot), the box's round iron lid
  **strapped flat to its left forearm as a shield** — body-worn, so it is
  part of the sheet and the model, not a prop. Spiked bracer on the right
  forearm is likewise worn.

## Pipeline (the PR #196 route, monster staging)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview (`~/workspace/monster-previews/<name>.png`): front / true 90°
   side / back on plain light-gray, neutral pose, nothing held. The
   lurker's first sheet came back front/front/back; it was re-rolled once
   with the side profile spelled out, and the re-roll is the sheet used.
2. **Split** — each sheet split into separate front/side/back images by
   column profiling against the sampled background colour (the hunter
   method, adapted: these sheets are bright, so content is distance from
   the background colour, and panel splits sit at the zero-content valley
   columns). All nine crops visually validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) — `create_upload`
   ×3, `multi_image_to_3d` (pose_mode a-pose, topology quad, textured,
   target_polycount 15000, remesh), `check_rigging`, `rig_model`
   (bipeds: `unity_humanoid` template at the size-class height —
   stallskulk 1.35 m, strongbox 2.4 m; lurker: the check's own
   `animation_type`, no humanoid template, 1.2 m), then `animate_model`
   once per action for the standard 13-action set
   [0, 4, 8, 11, 12, 17, 18, 89, 92, 105, 178, 412, 466], one call per
   action so clips stay separate. Expected 75 credits per monster
   (30 + 1 + 5 + 13×3), 225 for the pilot. **Lurker stop rule:** if the
   quadruped rig is refused or comes back unusable, its spend stops there
   (one retry with adjusted settings at most) and the outcome is reported
   with evidence — that failure mode is what the pilot exists to learn.
4. **Merge** — stage a pack per monster (`rigged.fbx`, `walking.fbx`,
   `running.fbx`, the clip FBXs as `anim-*.fbx`) and run
   `tools/models/merge_monster.py` (Blender 4.2.3), the shipped monster
   tool: one merged FBX carrying the 15-take standard library (the 13
   actions mapped through its CLIP_MAP plus Walking/Running), matching
   the healthy packs take for take (monster packs carry no BindPose
   take — verified against the shipped goblin pack).
5. **Files** — per monster: `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx`
   plus `<key>-base.jpg` (the generation's 2048² base colour, extracted
   from the rigged GLB — the monster layout carries no normal/metallic
   maps, matching the shipped roster), and the game's monster art at
   `unity/Assets/Resources/Art/monster-<id>.png` — a transparent cut-out
   derived from the approved preview in the shipped roster's format (RGBA,
   420 px tall; see the review-findings section for why the format matters).

## Data integration (plan §5 — no new difficulty numbers)

- **`GameData.Monsters`** — one entry per monster, stats copied from the
  same chapter's existing regular of the same role:
  - `stallskulk`: the wolf block (hp 560, atk 88, def 22, spd 116 — the
    chapter's fast skirmisher). Skills: basic "Rusty Shiv" (Single, slash,
    ×1) and "Venom Nick" (Single, acid, ×1.5, cd 3, Poison 2) — the ant's
    Acid Spit shape with Venom's own status. Glow `#16A34A`.
  - `lurker`: the goblin block (hp 620, atk 78, def 28, spd 96 — the
    chapter base; Old Market has no ranged regular to copy). Skills:
    basic "Frost Spit" (Single, ice, ×1, ranged) and "Freezing Jet"
    (Single, blizzard, ×1.5, cd 3, ranged, DefDown 2) — again the Acid
    Spit shape, Frost-flavoured. Glow `#7DD3FC`.
  - `strongbox`: the goblin block (hp 620, atk 78, def 28, spd 96 — the
    chapter's heaviest). Skills: basic "Iron Lid" (Single, slam, ×1) and
    "Vault Slam" (All, slam, ×0.7, cd 3, Stun 1 @ 0.2) — the golem's
    Quake shape. Glow `#FBBF24`.
- **`GameData.AffinityOf`** — `stallskulk` Venom, `lurker` Frost,
  `strongbox` Surge (mandatory: `TypeOf` silently defaults missing ids
  to Surge).
- **`GameData.Districts`** — the Old Market pool gains the three ids
  (`goblin`, `wolf`, `stallskulk`, `lurker`, `strongbox`); existing
  entries untouched, so breaches 0–2 and the Warlord's guards can draw
  the new locals.
- **`MonsterModels`** — the three keys added to the registry set, and
  the coverage comment updated (10 regulars, 7 bosses). `MonsterModelSetup`
  builds their controllers and prefabs from the registry as it did for
  both earlier batches; monster rigs import as Generic and play their
  own clips, so there is no rig-table entry to write.
- **Tests** — `MonsterModelTests.EveryRegisteredMonsterModelLoads` count
  14 → 17 with its message corrected, and `KeyFor` expectations added for
  the new ids (regular key for both boss and non-boss lookups — no boss
  variants exist). `ModelQaTests` iterates the registry, so the new
  models enter the clips-complete and grounding gates automatically;
  no test is weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss and Echo data, difficulty
  tiers, rewards, the other six district pools.

## Validation (owner's merge gate)

- Blender renders of every merged FBX (the shipped file, textured):
  front / side / back at rest plus an Attack-clip pose, checked by eye
  against the approved previews for identity and obvious rig failure.
  New monsters have no "before", so the sheets are labelled as new.
  Per AGENTS.md rule 8, the quadruped additionally gets pose renders
  across its clips before import.
- Knee containment on the bipeds' merged FBXs (the Kai-E standard:
  healthy ≈ ≤ 0.06 from the knee bone head to the nearest knee-region
  mesh vertex). For the quadruped, the equivalent read — every leg joint's
  head against its leg's mesh — reported as measured, not forced into
  the biped number.
- Stretch gate: `tools/models/stretch_check.py` roster measure on the
  three new FBXs against the 1500 roster limit (the in-game clip set).
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
  (DOTNET_ROOT=~/workspace/.dotnet, TMPDIR=~/workspace/.tmp). The Unity
  edit-mode model gates (clips complete, grounding) run in CI.
- Independent review by a different agent than the author.

## Known limits

- **No in-engine captures exist for this PR.** Unity on this VM is
  license-blocked, as previous model PRs have stated; Blender renders and
  the numeric checks above are what this PR carries, CI's edit-mode model
  gate runs the in-engine measurements, and the owner's device verdict
  remains the final visual gate.
- Stallskulk's knives are not in the model (see above) — a recorded prop
  decision, not an oversight.

## As-built results (2026-12-21)

**Headline: the quadruped rigging test PASSED.** The MCP server's
`check_rigging` classified the Canal Lurker `quadruped`, and `rig_model`
succeeded on the first attempt with a true 36-bone quadruped skeleton (spine
chain, jaw, per-leg three-segment chains with horselink joints) — a different
outcome from the December humanoid-template refusals. All three monsters are
generated, rigged, animated, merged and imported. **Total spend: exactly 225
credits (75 per monster); Meshy balance 1,823 → 1,598** (both read via the MCP
server's `get_balance`).

### Meshy task IDs (MCP server)

| Monster | Generation | Rig check | Rig |
|---|---|---|---|
| stallskulk | `01a2991f-b9bd-7357-ae4d-02cae9af497f` | `01a29922-1f34-7153-9b91-3413575d3ae7` (biped) | `01a29922-3d11-74bc-b3e3-ab051509bcf5` |
| strongbox-brute | `01a29925-c02f-7589-a1e9-88df083ae660` | `01a29927-d54a-7399-8154-4c1c6516e4a9` (biped) | `01a29927-f921-7722-94d8-04d84765a2eb` |
| canal-lurker | `01a2992b-908a-726c-8901-5af7c1d36b1a` | `01a2992d-b00d-7467-bcee-ca3e9e702519` (**quadruped**) | `01a2992d-d4db-71e2-88fb-5501e264d6a7` (attempt 1) |

The bipeds took the standard 13 biped actions, one `animate_model` call each,
all SUCCEEDED. The biped action IDs are rejected for a quadruped rig (not
charged), so the lurker's 13 slots come from the server's quadruped library,
renamed to the exact game take names before merging: Idle ← Wolf-Idle01
(`01a29930-c194-741c-8f57-4692c6cac145`), Idle1 ← Wolf-Alert
(`01a29930-e6e1-71b7-b9a3-93c3de68bbac`), Idle2 ← Leopard-Idle01
(`01a29931-1f21-740e-a014-1ce970e78314`), CombatIdle ← Wolf-Idle02
(`01a29931-42a5-7003-95e3-ff30ed1fae20`), Attack ← Leopard-Pounce01
(`01a29931-790c-742f-b229-9b6666e60fb7`), DoubleCombo ← Leopard-Pounce02
(`01a29931-acc7-76a1-95e4-3ca16a2d9b4e`), TripleCombo ← Leopard-Tail Whip01
(`01a29931-ceee-7585-91ef-7c1046273048`), Skill1 ← Leopard-Roar-Loop
(`01a29931-efa2-7432-b315-631610509515`), Skill2 ← Leopard-Roar Skyward-Loop
(`01a29932-12cf-74ba-b33e-2c1661234767`), HitReaction ← Leopard-Cower
(`01a29932-35d2-7703-bd97-1097ad3078ac`), Dead ← Wolf-Death
(`01a29932-5708-71bb-bee6-6f6cf1df1148`), Victory ← Wolf-Howl
(`01a29932-8bbd-70c6-884d-35c40f5d82c6`), RegularJump ← Wolf-Jump-Loop
(`01a29932-c691-761f-82d5-dad66f6def0e`). Walking/Running come from the rig
bundle (21f / 12f — shorter than the biped library's 32f / 20f, normal for
quadruped locomotion).

### Merged packs

All three merged FBXs carry exactly the 15 standard takes with no missing
bones: stallskulk 28 bones / 30,042 tris; strongbox 28 bones / 29,645 tris;
lurker 36 bones / 26,463 tris. Biped take ranges match the healthy shipped
packs frame for frame; the lurker's ranges are its own library's (Idle 51f,
Attack 101f, Dead 39f, Victory 151f, and so on).

### Gates, as measured

- **Joint containment** (distance from the joint head to the nearest weighted
  mesh vertex; biped flag line ≈ 0.06, Kai-E's failure read 0.19–0.24):
  stallskulk knees 0.027 / 0.019; strongbox knees 0.011 / 0.039 — clean.
  Lurker primary leg joints (frontLwr / rearLwr, L/R): 0.073 / 0.028 / 0.047 /
  0.027 — around the line, front-left marginally over. One auxiliary link
  bone, rearHorselink.R, reads 0.174 to its own weighted patch although its
  head position is symmetric with the left's (0.010); no artifact is visible
  in any of the 15 clip renders — recorded here as a skinning asymmetry to
  watch on device, not hidden.
- **Stretch** (`tools/models/stretch_check.py`, in-game clip set, 4-influence
  limit, vs the 1500 roster limit): stallskulk **513**, lurker **206**,
  strongbox **273** — all pass with wide margins, no game clips missing.
- **Grounding (Blender bounds at Idle frame 1)**: stallskulk min z −0.005;
  strongbox −0.026 (~1% of its 2.48 m height, inside the CI monster ground
  band of 0.10); lurker −0.005. The in-engine ground/articulation gate is
  `ModelQaTests.MonstersStayGroundedAndArticulated`, which runs in CI.
- **Local gate**: CoreTests, GameCheck and UgsCheck build with **0 errors**.
  CoreTests *execution* did not complete locally — the vstest testhost
  connection timed out after 90 s (the known VM slowness limit, also hit by
  earlier PRs); no local pass is claimed. CI runs the suites, including the
  edit-mode model gates.
- **Renders**: `plans/art/monster-ch1-pilot/` — per monster, the approved
  preview beside front / side / back at rest and the Attack stance; plus the
  lurker's all-15-takes sheet (AGENTS.md rule 8). Identity checked against
  the previews by eye: all three match their designs.

### Deviations and nits, stated plainly

- The Stallskulk sheet's front view is slightly three-quarter and its arms
  hang fairly straight — the accepted precedent from several PR #196 hunter
  sheets; the model reads correctly in all four renders.
- The Strongbox Brute's shield is in the model as the left forearm's iron
  guard (spiked bracer on the right, as previewed); its distinct round-lid
  silhouette is softer than in the preview.
- Two Stallskulk clip downloads failed once with transient server errors and
  were recovered by polling the recorded task IDs — no re-submission, no
  extra charge.

### Independent review findings, addressed (2026-12-21)

Review verdict: approve-with-nits; data, registry, tests, take lists and the
stretch numbers were independently verified (the reviewer reproduced the
lurker 206 and stallskulk 513 scores exactly). Findings and resolutions:

- **Card art format (should-fix, FIXED).** The first import copied the
  previews as opaque RGB paintings; every shipped `monster-*.png` is an RGBA
  transparent cut-out at 420 px tall. The three files were re-made as
  cut-outs in that exact format (border-flood background removal from the
  approved previews, cropped to the figure, 420 px tall, RGBA) and checked
  composited over dark and saturated backgrounds — silhouettes clean, no
  gray halo; the paintings' soft ground shadows remain under the feet, as
  painted.
- **Lurker side panel cropped (should-fix, FIXED).** The first side render's
  frame cut the head and tail; re-rendered with the frame fitted to the body
  length and the sheet rebuilt — the full profile is in frame.
- **Lurker clip stills (nit, disclosed).** The all-takes sheet shows single
  mid-clip frames: the Dead and Victory stills read as airborne curled poses
  rather than a grounded death or howl, and no still evidences grounding.
  Anatomy is intact in all 15 (legs separate, no collapse — the quadruped
  risk the sheet exists to check), but death/howl readability and grounding
  join the device-watch list with the joint flags.
- **Strongbox coin-slot glow (nit, disclosed).** The preview art's gold Surge
  glow at the strongbox's coin slot is not visible in the model's renders —
  the chest reads plain dark iron. Texture-level; the glow colour itself is
  carried in the data (`#FBBF24`).
- **Stallskulk identity softening (nit, disclosed).** The model's face is
  calmer than the preview's feral grin and its feet are bare where the
  preview wraps them; hood, shawl, lanterns and chains all match.
- **Coverage comment wording (nit, FIXED).** The `MonsterModels` coverage
  sentence now lists the three locals among the regulars, matching §"Data
  integration".

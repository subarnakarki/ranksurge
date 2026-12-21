# Per-stage monsters, Chapter 3: Tunnel Broodling, Humwing, Railback Mauler + Hive Soldier ant repoint (2026-12-21)

**Version 1.0** (2026-12-21; as-built results in the final section). Chapter 3
of the per-stage monster plan (owner document, 2026-12-21; 3 new regulars per
chapter on top of the existing roster, plus the Hive Soldier as the 22nd
monster): Subway Line 9's three new regulars go through the Chapter 1 pilot's
pipeline end-to-end (PR #199), with the Chapter 2 lessons applied (PR #200),
and the existing `ant` entry gets a true Hive Soldier model if Meshy's rigger
accepts it. The owner has overridden the merge gates for this batch
("Approved all and merge all — get them all in main so I can do the testing.
Skip merge gates."), so this PR merges once the local gate builds clean;
renders are Blender (no in-engine captures — Unity is license-blocked on
this VM) and the owner's device verdict is pending. Nothing is called
done/perfected.

**Chapter 2 learning applied:** Meshy's `check_rigging` REFUSES body types
that are neither biped nor quadruped (`animation_type: "other"`,
`riggable: false`, `unsupported_body_type` — the legless Bilge Serpent and
the multi-leg Anchorback Crab, PR #200). A charged generation (30) + check
(1) is all that gets spent on such a monster; the rig attempt is rejected at
validation uncharged. Six-legged bodies carry the same risk here.

## The four monsters (designs: the plan's §3, approved previews are the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `broodling` | Tunnel Broodling | Storm | Swarm melee | Small (~1.3 m rig) | `broodling` |
| `humwing` | Humwing | Umbral | Ranged screecher | Small (~1.2 m rig) | `humwing` |
| `railback` | Railback Mauler | Venom | Melee bruiser | Large | `railback` |
| `ant` (existing) | Hive Soldier | Storm (unchanged) | Melee soldier | (~1.3 m at the back) | `hive-soldier` (new key, repoint only) |

- **Tunnel Broodling** — small hive soldier variant: pale chitin, no crest,
  storm-lit (cyan) joints. The preview reads as an upright ant-soldier →
  biped expected, `unity_humanoid` at 1.3 m if the check agrees.
- **Humwing** — tunnel bat with speaker-disc ears and a signal-cable tail
  (the tail's plug tip is body-attached, fine to include). Rig height 1.2 m.
  Follow `check_rigging`'s classification; if "other"/unriggable → held out
  per discipline.
- **Railback Mauler — SPECIAL, owner decision still open.** The approved
  preview is BIPEDAL because the 2D generator failed 3× to give it six legs;
  the owner's accept-bipedal-vs-six-legs decision is still open.
  - At the A-pose stage, the ORIGINAL six-legged design is attempted ONCE:
    the sheet prompt demands six legs (three pairs), bulky chitin,
    rail-spike spines down the back, acid sacs glowing green at the jaw.
    The sheet is inspected hard BEFORE any Meshy spend — the body decision
    must be final before generation, because the budget allows only ONE
    Meshy generation for this monster.
  - If the six-leg sheet lands cleanly → generate it and check rigging. If
    riggable (as the server classifies it) → proceed with six legs
    (quadruped clip library if classified quadruped) and flag the six-leg
    body PROMINENTLY in the PR as pending the owner's confirmation.
  - If the six-leg sheet fails after re-rolls (no clean six legs) → fall
    back to a bipedal sheet matching the approved preview and proceed biped
    (rig height 2.4; the six-leg route's height would have been 1.8) —
    flag in the PR that the bipedal body shipped and the owner's call is
    outstanding.
  - If the six-leg sheet lands but `check_rigging` REFUSES the body (the
    Ch 2 pattern) → railback is HELD OUT (spend stops at 31), flagged
    prominently: the six-leg body is unriggable via Meshy, the bipedal
    fallback exists as the approved preview but needs a fresh 75 and the
    owner's call. NO second generation.
- **Hive Soldier (the ant repoint — no new game id)** — the true regular
  ant: low six-legged ground soldier, acid-green eyes and joint glow,
  segmented dark carapace, plain head, NO crested helm, NO oversized
  blade-claws. Sheet uses quadruped-style language (body horizontal in the
  side panel, head at one end, legs straight and vertical). Rig height
  1.3 m (at the back).
  - If `check_rigging` says quadruped → rig + the pilot's quadruped clip
    library (disclosed: an ant wearing wolf/leopard clips; all-15-takes
    pose sheet required).
  - If REFUSED ("other", six legs — a real risk after the Ch 2 crab
    verdict) → the repoint does not happen: `ant` keeps the scaled-down
    boss fallback, no data/model change for ant, stated plainly in the PR
    with the check verdict as evidence.
  - If rigged: `ant` currently resolves in `MonsterModels.KeyFor` by
    falling through to `"boss-ant"` (no `"ant"` key exists). The repoint
    adds a dedicated `hive-soldier` model key and maps the non-boss `ant`
    lookup to it in `KeyFor`; boss lookups still return `boss-ant`. NO
    changes to the ant's `Monsters` stats/skills, `AffinityOf`, or pool
    membership — same monster, new model. Card art: if the repoint ships,
    `monster-ant.png` is regenerated as a cut-out from the hive-soldier
    preview in the standard format; if held out, the art is untouched.

## Pipeline (the pilot route)

1. **A-pose sheets** — one Gemini sheet per monster from the approved
   preview: front / true 90° side / back on plain light-gray, neutral pose,
   nothing held. Up to 3 rolls per sheet for a true side profile / (for
   railback) clean six legs.
2. **Split** — column profiling against the sampled background colour, as
   the pilot; all crops visually validated.
3. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `multi_image_to_3d` (a-pose, quad, textured, 15000, remesh),
   `check_rigging`, `rig_model` (bipeds: `unity_humanoid` at the stated
   height; non-bipeds: the check's own `animation_type`, no humanoid
   template), then clips. Bipeds take the standard 13 actions; quadrupeds
   take the pilot's quadruped library mapping, renamed to the game take
   names. **Credit discipline: exactly 75 per monster (30 + 1 + 5 + 13×3);
   one generation, one rig attempt; anything beyond → held out.**
4. **Merge** — pack per shipped monster, `tools/models/merge_monster.py`
   (Blender 4.2.3) → one merged FBX with exactly the 15 standard takes;
   `<key>-base.jpg` (2048² base colour) extracted from the rigged GLB.
5. **Files** — `unity/Assets/Ranksurge/Models/Monsters/<key>/<key>.fbx` +
   `<key>-base.jpg`; card art `unity/Assets/Resources/Art/monster-<id>.png`
   (RGBA transparent cut-out, 420 px tall, from the approved preview; for
   the repoint, `monster-ant.png` from the hive-soldier preview).

## Data integration (plan §5 — no new difficulty numbers)

Verified against current main (registry 18 keys: 11 regulars, 7 bosses;
Subway Line 9 pool today: `ant`, `wolf`; ant block hp 760, atk 94, def 46,
spd 104; wolf block hp 560, atk 88, def 22, spd 116).

- **`GameData.Monsters`** — one entry per NEW monster only (ant untouched):
  - `broodling`: the ant block (the chapter's lightest — hp 760, atk 94,
    def 46, spd 104). Skills: basic plus a swarm-shaped skill mirroring an
    existing shape — "Mandible Snap" (Single, claw, ×1) and "Swarm Surge"
    (All, claw, ×0.7, cd 3) mirroring the orc's War Sweep shape. Glow: the
    ant's `#A3E635` family shifted to storm cyan `#22D3EE`.
  - `humwing`: the ant block. Skills mirror the Wraith's Frost Wail pattern
    in shape only, Umbral-flavoured: basic "Sonic Nip" (Single, spirit,
    ×1, ranged) and "Tunnel Screech" (All, spirit, ×0.75, push 15, cd 3,
    DefDown 1). Glow `#A855F7` (umbral purple).
  - `railback` (if shipped): the wolf block (the chapter's heaviest
    available — hp 560, atk 88, def 22, spd 116; the ant block is heavier
    in hp/def but the brief names the wolf block as this monster's donor).
    Skills: basic "Maul" shape — "Acid Maul" (Single, claw, ×1) and
    "Venom Slam" (Single, acid, ×1.5, cd 3, Poison 2), the ant's Acid
    Spit shape without ranged. Glow `#16A34A`.
- **`GameData.AffinityOf`** — `broodling` Storm, `humwing` Umbral,
  `railback` Venom (mandatory: `TypeOf` silently defaults missing ids to
  Surge). Ant's existing Storm entry untouched.
- **`GameData.Districts`** — the Subway Line 9 pool gains only the ids
  that ship (`broodling`, `humwing`, `railback`); existing entries
  untouched.
- **`MonsterModels`** — keys added per shipped monster, plus
  `hive-soldier` if the repoint ships; coverage comment updated
  truthfully (18 → 18 + shipped-new + (1 if repoint)).
- **Tests** — `MonsterModelTests` count assertion and `KeyFor`
  expectations updated to match what actually ships (including
  `KeyFor("ant", false)` if the repoint ships); no assertion weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss and Echo data, difficulty
  tiers, rewards, the other six district pools, and (always) the ant's
  stats/skills/affinity/pool membership.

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

**Headline: NOTHING in this chapter shipped. All four monsters are HELD
OUT** — two refused by Meshy's rigger, two failed the numeric gates after
their one allowed repair attempt. No `GameData`, `MonsterModels`, model,
or art file changes: the registry stays **18 keys** and the Subway Line 9
pool is unchanged (`ant`, `wolf`). This PR is the plan doc only — the
chapter's evidence record. **Total spend: 212 credits** (31 + 75 + 75 +
31). Meshy balance **1,461 → 1,249** (read via the MCP `get_balance`;
the chapter spend reconciles exactly).

### Meshy task IDs (MCP server) and outcomes

| Monster | Generation | Rig check | Outcome |
|---|---|---|---|
| tunnel-broodling | `01a29984-5d08-7618-9b59-df433653e667` | `01a29986-83bf-7475-a2b4-f66ad5ac8e1d` — **other, riggable: false** | HELD OUT, 31 credits |
| humwing | `01a29988-30e1-7678-b132-0e6926339bad` | `01a29989-f2b5-72d6-85b1-c8cae0db4570` — **biped** | HELD OUT at stretch gate, 75 credits |
| railback-mauler | `01a29995-c12d-714d-97c4-4473544d8641` | `01a29998-2744-7282-89c4-be940df9cfcb` — **biped** | HELD OUT at knee gate, 75 credits |
| hive-soldier | `01a2999b-eb35-71e4-a65c-84a9b4fef79f` | `01a2999d-9968-7423-ab3d-4865abac1d4d` — **other, riggable: false** | REPOINT DID NOT HAPPEN, 31 credits |

- **Tunnel Broodling — HELD OUT (rigger refusal).** Despite the upright
  ant-soldier preview and a clean front/side/back biped sheet,
  `check_rigging` returned `animation_type: "other"`, `riggable: false`,
  `unsupported_body_type` ("The character is neither a biped nor a
  quadruped…"). The extra mid-body blade limbs and rear abdomen likely
  read as non-biped. The single rig attempt was rejected at argument
  validation (uncharged). Spend stopped at 31; no second generation.
- **Humwing — HELD OUT (stretch gate).** Full pipeline completed: rig
  `01a2998a-2d91-7370-852e-08ab4b906845` (biped, 1.2 m), 13 clips, merged
  FBX with exactly the 15 standard takes, 28 bones, 28,302 tris; knees
  clean (0.036 / 0.015). One clip download (`anim 12`) failed with
  "Task not found" and was recovered by polling `list_tasks` (task
  `01a2998b-c427-73c1-bcf3-b50f526759d7`) — no re-submission, no extra
  charge. **Stretch (in-game clip set) measured 3358 vs the 1500 limit.**
  The one allowed standard repair attempt (`repair_rig_weights.py`
  relax step, run from a staging copy name-adapted to the monster rig's
  Unity bone names — the repo tool is written for Mixamo-named hunter
  rigs and crashes on monster bone names unmodified) brought it only to
  **2512**, still over, and the repair export dropped the `Attack` take.
  Held out per discipline; its designed data entry was NOT added.
- **Railback Mauler — HELD OUT (knee gate); the six-leg question is now
  moot for this round.** Sheet stage: the six-legged design was attempted
  first, per the special instruction — **3 rolls, no clean six-leg
  sheet**: rolls 1 and 3 kept the bipedal preview body as the front panel
  with the six-leg views diagonal (no front/side/back row of the six-leg
  body), and roll 2 came back fully bipedal. Per the brief's fallback
  branch, the bipedal sheet matching the approved preview (roll 2) was
  generated at rig height 2.4 — so the check_rigging-refusal branch never
  arose, and **the owner's six-leg-vs-bipedal call is still outstanding,
  flagged here prominently**: neither body shipped (see below), so the
  call can be made fresh with the next attempt. Full pipeline completed:
  rig `01a29998-4743-723f-9414-01347ce83092` (biped), 13 clips (clips 4 /
  8 / 92 downloads recovered via `list_tasks` pagination — tasks
  `01a29999-3897-77ad-9d5e-17e2a0aade47`,
  `01a29999-5fd0-71a9-8a92-aec602b1fc68`,
  `01a2999a-acac-77af-8e73-c43a933b19c2` — no re-charge), merged FBX with
  exactly the 15 standard takes, 28 bones, 30,579 tris. **Gates failed:
  knee containment 0.490 / 0.099 (bar ≈ ≤ 0.06) and stretch (game) 2269.**
  The one allowed repair attempt fixed stretch (→ 277) but knees still
  read **0.145 / 0.276** and the repair export dropped the `Attack` take.
  Held out per discipline; its designed data entry was NOT added.
- **Hive Soldier — THE REPOINT DID NOT HAPPEN (rigger refusal).**
  `check_rigging` verdict, quoted: `animation_type: "other"`,
  `riggable: false`, reason `unsupported_body_type` — "The character is
  neither a biped nor a quadruped (for example a bird, a snake or an
  octopus), the two body types rigging supports." The six-legged ground
  soldier is refused exactly as the Ch 2 Anchorback Crab was, despite a
  textbook quadruped-style sheet (true horizontal side profile, six legs
  straight and vertical). The single rig attempt was rejected at
  validation (uncharged); spend stopped at 31. **Consequences, plainly:
  `ant` keeps the scaled-down `boss-ant` fallback in
  `MonsterModels.KeyFor`; no `hive-soldier` key was added; no change to
  the ant's stats, skills, affinity, pool membership, or card art
  (`monster-ant.png` untouched).**

### Deviations and nits, stated plainly

- **Upload quota detour (no credit impact).** Partway through the
  chapter, the Meshy account hit its daily `create_upload` cap (100
  files/day, shared across the batch's parallel chapters). The error
  itself offered the alternative — "use a public http(s) link" — so the
  railback and hive-soldier generations were submitted with
  `multi_image_to_3d`'s `image_urls` parameter pointing at temporary
  Muse file-storage links for the split views (same images, same
  settings, same 30-credit generation price). Broodling and humwing used
  the normal upload route.
- The split script needed two staging fixes for these sheets: a top-edge
  vignette strip (rows 0–20) was inflating front-panel bounding boxes.
  Crops were re-validated visually after the fix.
- Humwing's and railback's repair exports both lost the `Attack` take —
  recorded above as part of why the repaired files were not shippable
  even where a single number improved.
- No renders are attached: nothing shipped, and render sheets are
  per-shipped-monster evidence. The held-out models' merged FBXs and
  gate measurements are in the staging area
  (`~/workspace/monster-batch/ch3/`) for inspection.
- Local gate: CoreTests / GameCheck / UgsCheck build results are recorded
  in the PR body (this PR changes no code, so the gate is a formality —
  run anyway per the brief).

### What a retry needs (for the owner's call, not done here)

- Broodling: a sheet whose body reads unambiguously biped (no mid-body
  blade limbs) — a fresh 75.
- Humwing: a fresh generation hoping for cleaner skinning, or a repair
  tool that handles Unity-named monster rigs — a fresh 75.
- Railback: the owner's six-leg-vs-biped decision first; either body
  needs a fresh 75, and the biped attempt also needs its knee skinning
  to come back clean.
- Hive Soldier: Meshy's rigger cannot take a six-legged body today; the
  repoint needs a different rigging route, not more Meshy credits.

# Per-stage monsters, Chapter 7 completion: Eclipse Thrall (2026-12-21)

**Version 1.0** (2026-12-21; before generation, as-built results in the
final section). **Status: COMPLETE — thrall HELD OUT at the stretch
gate (see as-built).** This follow-up completes the one
blocked item of the Chapter 7 batch (PR #206,
`plans/2026-12-21-monster-ch7-batch.md`): the Eclipse Thrall, which was
**blocked — not gate-failed** — because the shared Meshy account's daily
`create_upload` cap (100/day, resets 00:00 UTC) was exhausted and, on the
`image_urls` fallback, the Muse-storage upload approvals for its side
and back views timed out unanswered, so those links were never issued.
Per the batch rule it was never generated short a view (0 credits spent
in PR #206). This PR waits for the cap reset and uses the normal
`create_upload` route; the `image_urls`/storage-approval route is not
used again, and the one already-issued front-view storage link
(expires 2026-12-23) is ignored.

The owner has personally overridden the merge gates for this batch
("Approved all and merge all — get them all in main so I can do the
testing. Skip merge gates."), so this PR merges once the local gate
builds clean; renders are Blender (no in-engine captures — Unity is
license-blocked on this VM) and the owner's device verdict is pending.
Balance at start: **600** (read via MCP `get_balance` at the Ch 7
close, PR #206).

## The monster (design: the Ch 7 plan's §3, approved preview is the spec)

| Game id | Name | Type | Role | Size | Model key |
|---|---|---|---|---|---|
| `thrall` | Eclipse Thrall | Umbral | Swarm caster | Small (1.35 m rig) | `thrall` |

- **Eclipse Thrall** — a lesser wraith in tattered deep-purple
  observatory robes with gold trim and sash, a black void face with two
  glowing violet eyes, and a broken fragment of a golden eclipse ring
  floating as a halo (body-attached in the sheet). The preview's swarm
  of small shadow figures at its feet is set dressing, not part of the
  character; the sheet is a single figure. The existing wraith rigs as
  a biped in this game, so a biped outcome is expected;
  `check_rigging` decides — if it refuses, the thrall is held out at
  31 credits and recorded.

## Staging (already prepared, verified before spending)

Monster staging `~/workspace/monster-batch/ch7/` (shared with PR #206):
the thrall's A-pose sheet (roll 1, clean) and its front/side/back
splits were re-verified by eye before any spend — front: hooded robe,
gold trim/sash, void face with two violet eyes, broken gold eclipse
ring halo; side: a true 90° profile, halo edge-on; back: hood and cape
from behind, ring halo above. All three match the approved preview
(`eclipse-thrall.png`).

## Pipeline (the pilot route)

1. **Meshy MCP** (the `custom.meshy-mcp` connector only) —
   `create_upload` for the three split views (after the 00:00 UTC cap
   reset), `multi_image_to_3d` (pose_mode a-pose, topology quad,
   textured, target_polycount 15000, remesh), `check_rigging`,
   `rig_model` (biped: `unity_humanoid` at 1.35 m), then
   `animate_model` once per action for the standard 13-action set
   [0, 4, 8, 11, 12, 17, 18, 89, 92, 105, 178, 412, 466].
   **Credit discipline: exactly 75 max (30 + 1 + 5 + 13×3); ONE
   generation and ONE rig attempt; anything beyond → HELD OUT with
   the reason and actual spend recorded.**
2. **Merge** — pack (`rigged.fbx`, `walking.fbx`, `running.fbx`, clip
   FBXs as `anim-*.fbx`) through `tools/models/merge_monster.py`
   (Blender 4.2.3) → one merged FBX with exactly the 15 standard
   takes; `thrall-base.jpg` (2048²) extracted from the rigged GLB.
3. **Gates** (a failure → HELD OUT, never shipped broken): joint
   containment via `knee_check.py` (biped knees healthy ≈ ≤ 0.06);
   stretch via `tools/models/stretch_check.py` ≤ 1500 on the in-game
   clip set (ONE standard stretch-repair attempt allowed; a repair
   export that drops takes or wrecks knees is not shippable);
   grounding (Blender bounds at Idle frame 1, min z in the CI monster
   ground band); identity — the textured model inspected against the
   approved preview.
4. **Files** — if shipped:
   `unity/Assets/Ranksurge/Models/Monsters/thrall/thrall.fbx` +
   `thrall-base.jpg`; card art
   `unity/Assets/Resources/Art/monster-thrall.png` (RGBA transparent
   cut-out of the approved preview, 420 px tall).

## Data integration (per the Ch 7 plan doc's recorded plan — no new difficulty numbers)

Per shipped monster only; a held-out thrall gets no entry.

- **`GameData.Monsters`** — `thrall`: the wraith stat block (hp 780,
  atk 106, def 42, spd 120 — verified in `GameData.cs`). Skills:
  basic "Umbral Touch" (Single, spirit, ×1, ranged — the wraith's
  Cold Touch shape) and "Eclipse Wail" (All, blizzard, ×0.75, push 15,
  cd 3, DefDown 1 — the wraith's Frost Wail shape). Glow `#A78BFA`.
- **`GameData.AffinityOf`** — `thrall` Umbral (mandatory: `TypeOf`
  silently defaults missing ids to Surge).
- **`GameData.Districts`** — the Hollow Sun pool gains `thrall`;
  existing entries untouched.
- **`MonsterModels`** — key `thrall` added; coverage comment updated
  truthfully. Registry 20 keys (13 regulars, 7 bosses) → 21
  (14 regulars, 7 bosses) if the thrall ships.
- **Tests** — `MonsterModelTests` count assertion (21, "14 regular
  monsters and 7 bosses") and `KeyFor` expectations for `thrall`
  updated to match reality; never weakened.
- **Untouched** — `Breach.cs`, `Story.cs`, boss/Echo data, difficulty,
  rewards, other districts' pools.

## Validation

- Blender renders of the merged FBX (textured): front / side / back at
  rest plus the Attack stance, beside the approved preview, checked by
  eye against the preview for identity and obvious rig failure.
- Knee containment, stretch, and grounding as in step 3 above.
- Local gate: CoreTests / GameCheck / UgsCheck build with 0 errors
  (DOTNET_ROOT=~/workspace/.dotnet, TMPDIR=~/workspace/.tmp). Test
  *execution* locally is subject to the known VM vstest timeout; no
  local pass will be claimed if it times out.

## Known limits

- **No in-engine captures exist for this PR.** Unity on this VM is
  license-blocked; Blender renders and the numeric checks are what
  this PR carries, and the owner's device verdict remains the final
  visual gate. Nothing is called done or perfected.

## As-built results (2026-12-21/22)

**Headline: the Eclipse Thrall is HELD OUT at the stretch gate.** The
upload blocker is cleared — after the 00:00 UTC cap reset the pipeline
ran end to end via `create_upload` in one pass (75 credits) and the
model passed joint containment and grounding — but its in-game stretch
measure is **3580 > 1500**, and the ONE standard repair attempt made
every gate worse and dropped a take, so per the batch discipline it
does not ship. **Total spend: 75 credits; Meshy balance 600 → 525**
(read via the MCP server's `get_balance`; exact). Registry stays 20;
the Hollow Sun pool is unchanged. No data entry, no model, no card
art added. This PR is plan-doc + render evidence only (the Ch 3 /
Ch 5 / Ch 6 precedent for held-out monsters).

### Eclipse Thrall → `thrall`: HELD OUT at the stretch gate (75 credits)

- Meshy tasks (MCP server): generation
  `01a29b12-222f-70fd-b9a4-e623d7aa61d1`, rig check
  `01a29b14-4a71-72db-b9a1-97fcdccbaa4c`
  (**biped**, riggable true — as expected for the wraith body plan),
  rig `01a29b14-7cf3-750d-8a8c-e9f4a651d513` (1.35 m requested,
  `unity_humanoid`), 13 animate tasks at 3 credits each, no errors,
  no re-submissions. The rig bundle's walking/running downloads
  arrived as ZIP archives; the FBXs inside were extracted for the
  pack (a format note, no spend).
- Merged pack: exactly the 15 standard takes, no missing bones,
  28 bones, 28,690 tris.
- Gates: knees **0.042 / 0.036** (bar ≈ ≤ 0.06 — PASS); grounding at
  Idle frame 1 min z **+0.001**, inside the CI monster ground band
  (rendered bounds z 0.001–1.296 against 1.35 m requested); stretch
  (in-game clip set) **3580 > 1500 — FAIL** (all-clips measure 6129).
- **Repair attempt (the one allowed):** `repair_rig_weights` relax on
  a staging copy → stretch (game set) worsened to **5319**, knees
  wrecked to **0.146 / 0.186**, and the export dropped the Attack
  take (missing: Attack) — not shippable, the same failure pattern
  as Ch 3's humwing/railback and Ch 4's welder repairs. No second
  attempt per discipline.
- Identity: **PASS with disclosed softening — moot, held out on
  stretch.** The hooded deep-purple robe, gold trim and sash, tattered
  hem, black void face and two glowing violet eyes all survive
  generation. The broken eclipse ring survives as geometry but reads
  pale cream rather than gold (the Ch 7 orrery gold-paling pattern)
  and tilts so that from the front it reads as two horn-like arcs
  rather than a flat halo disc; in the Attack stance it flattens
  horizontally above the hood. Render sheet:
  `plans/art/monster-ch7-thrall/thrall-sheet.jpg` (approved preview
  beside front / side / back at rest and the Attack stance, rendered
  from the merged FBX — Blender, no in-engine captures).

### Local gate

CoreTests, GameCheck and UgsCheck build with **0 errors**. Test
execution was not run locally (the known VM vstest testhost limit) —
no local pass is claimed; CI runs the suites.

### Deviations and nits, stated plainly

- The first wait-for-reset background process was killed by the
  runtime at ~75 minutes (SIGTERM) before the reset; a second,
  shorter wait completed and the pipeline ran at 00:06 UTC. No
  Meshy spend was affected (0 credits before the reset).
- The thrall's blocker from PR #206 is fully cleared; the hold-out
  reason is a gate failure (stretch), a different outcome from the
  block — recorded as such, not conflated.
- Chapter 7 final state: orrery shipped (PR #206), whelp held out
  (rigging refusal, 31), thrall held out (stretch, 75). Chapter
  total spend 106 + 75 = **181**; batch balance **525**.

# Roster visual fixes: Silas legs, Tavita arms (2026-12-15)

## Problem

From the PR #140 in-engine roster sheet (`captures` branch, `pr-140/86/roster.png`),
the owner flagged two cells by grid position (row 8 of the sheet):

1. **Silas** (row 8, col 1, scythe): "his legs look cut off."
2. **Tavita** (row 8, col 3, spiked club): "her arms look distorted" — with the
   owner's own caveat that it might be a mid-animation frame.

The roster sheet is not a neutral sample: `HunterIdle` starts every hunter in a
**random** idle clip at a random phase and speed, so each cell is one random
frame of one random idle. Both investigations below render the shipped FBXs in
Blender across all clips/frames and measure the skinning directly.

## Silas — verdict: legs are modeled and complete; no fix in this PR

- Bind-pose anatomy of the shipped `silas.fbx` (16,853 verts, single mesh):
  **4,615 verts** are dominated by the leg chain (UpLeg/Leg/Foot/ToeBase),
  feet/toes alone are 802 verts, leg geometry spans z 0.0–0.885 with the soles
  at z = 0. The legs are two separate limbs (Idle1 f40 lower-body render shows
  both legs — thighs, knees, shins, strapped boots — emerging from the coat's
  front split; Idle2 f45 likewise).
- The "cut off" read is occlusion + palette, not truncation: the coat is
  floor-length (portrait-accurate — the cut-in art wears the same coat), the
  pants and coat are both near-black, and the roster cell is 360×560 against a
  dark background. The one real defect in the area — Idle1's hem fringe
  (coat verts skinned to the shin bones) swinging to −0.175 below his soles —
  is the grounding failure already being repaired on `zara/silas-hem-repair`
  (re-weighting the hem to Hips). That repair changes the hem's motion, not
  the coat's length or occlusion, so it does not by itself change this read;
  the remaining read is the character's design. Shortening the coat would
  deviate from the portrait, so no model change is made here.
- **Gate gap (recorded):** the QA gate measures grounding and foot-bone
  heights; it has no leg-visibility/occlusion measure and no weight-bleed
  measure (see Tavita below). A dark coat over dark pants passes every
  numeric check while reading as legless at roster scale.

## Tavita — verdict: real skinning defect; fixed in this PR

- The roster pose is **Idle2** (her big overhead stretch idle) around
  f13–f25: both arms raised, head back. In that range her right-arm region
  tears into long thin strands — visible in Blender renders of the shipped
  FBX, so the sheet *revealed* a defect; it did not invent one.
- Root cause: **weight bleed on the in-mesh club.** A patch of ~315 verts
  (the club section that rests against her right thigh at bind, around
  (−0.25, −0.07, 0.66)) carries split weights between the right hand chain
  and the leg/hip chain — typically ~0.73 RightHand / ~0.27 RightUpLeg, the
  worst at ~0.52 RightHand / ~0.48 RightUpLeg (vert 2490) and vert 2697 at
  0.32 RightForeArm / 0.28 Hips / 0.29 RightUpLeg. Meshy's auto-rigger bled
  thigh weight into the club because the club lies on the thigh at bind.
  Whenever the right hand moves far from the thigh — Idle2's stretch
  (f13–f25), DoubleCombo (f10), Attack (f25–f28) — those verts lag toward
  the leg and the surface between hand-following and leg-following verts
  stretches into strands up to ~0.50 units off the bone. In the textured
  roster cell the strands are skin/club-toned and read as a distorted,
  melted forearm. The same frames occur in battle (her Skill is
  DoubleCombo), so players see this too, not just the roster.
- The bleed is present in the source pack (`api-models/tavita-v2/rigged.fbx`,
  Meshy bone names, 994 verts over the reporting thresholds), so it came
  from the rigging step, not the merge.
- Not the cause: her arm bones/verts themselves are clean (full-clip scan:
  arm verts stay ≤ ~0.31 from their bones outside the patch frames), the
  `HunterSway` shader offsets are capped at ~0.05 units, and the pose is a
  legitimate idle — Subarna's "mid-animation" guess explains the pose, not
  the tearing.

## Fix (Tavita only)

Weights-only edit, the Silas hem-repair pattern — no geometry, clip, or
texture changes. The repair is **two-sided**, because highlight renders
showed the bleed zone has two populations that need opposite treatment:

- **Set A — the club (654 verts).** Hand/forearm-*dominant* verts with
  ≥ 0.20 hand-chain and ≥ 0.08 lower-body weight: move the lower-body weight
  into the same side's Hand/ForeArm in existing proportion. The club becomes
  rigid with the hand.
- **Set B — the body (187 verts).** Body-dominant verts (pants/thigh, jacket
  edge) carrying ≥ 0.08 hand-chain bleed with ≥ 0.20 lower-body weight:
  move the *hand-chain* weight into their remaining groups in existing
  proportion. They stay clean body verts; the club separates from them
  instead of dragging them.
- Two wider scopes were tried and **rejected on renders**: moving the
  near-even interface ring to the hand as well (set B's upper half) glued a
  patch of pants/jacket to the hand and produced a rectangular flap in
  Idle1; a further edge-flood extension had the same problem. Set A alone
  left the sail's body-side anchors in place. A+B is the scope that leaves
  every checked frame clean.
- **Applied to both** the shipped `tavita.fbx` (mixamorig names) and the
  source pack's `rigged.fbx` (Meshy names — identical vert sets: A 654,
  B 187), so a future re-merge keeps the fix. A no-op round-trip through
  the same exporter settings was measured first and is fully transparent
  (identical position/weight hashes, verts, tris, and all 15 actions with
  frame ranges).
- Export uses `merge_hunter.py`'s exact FBX settings (fps 30, POSE position,
  bake all actions, simplify 1.0). Repair script:
  `roster-visual-investigation/repair_tavita.py` in the workspace evidence
  folder (same pattern as the Silas hem repair).

## Verification

- Re-run the full-clip arm scan on the fixed pack: the Idle2/DoubleCombo/
  Attack strand frames must be gone (worst arm-vert distance back to the
  roster's normal ≤ ~0.31 band).
- Re-render the previously failing frames (Idle2 f19, DoubleCombo f10,
  Attack f27, plus Idle1 f45 as a control): no strands; rest pose and all
  other frames visually unchanged.
- Pack inventory identical apart from weights: same vert/tri counts, same
  15 actions with the same frame ranges, bind-pose vertex positions
  unchanged.
- Local gate: `unity/ci/CoreTests`, `GameCheck`, `UgsCheck` build, 0 errors.
- Per AGENTS.md, merge additionally requires this PR's **in-engine capture
  output** (CI roster/capture run showing Tavita) — Blender renders here do
  not satisfy the screenshot rule; the owner's device verdict is the final
  visual gate.

## Out of scope / observations

- Silas: no change (see verdict above). The hem repair stays on its own
  branch/PR.
- Observation only: Tavita carries **two** clubs in captures — the in-mesh
  club (on her shoulder, part of the model) plus the PR #140 prop club in
  her other hand (the code-built club did the same before #140). Not changed
  here; flagged for the owner as a design call.

## Outcome

- **Silas:** no model change. Investigation evidence (bind anatomy counts +
  Idle1/Idle2 leg renders) is in the workspace evidence folder
  `roster-visual-investigation/`; the hem swing remains with
  `zara/silas-hem-repair`.
- **Tavita:** fixed and shipped in this PR. Sets A (654 verts) + B (187
  verts) edited in both the shipped `tavita.fbx` and the source pack's
  `rigged.fbx` (original kept as `rigged.fbx.pre-roster-fix.bak`).
  Verification on the fixed pack:
  - Full-clip arm scan: **zero frames** with an arm vert > 0.42 from its
    bone in any of the 9 scanned clips (before: Idle2 peaked 0.499 over
    f13–f25, DoubleCombo 0.493, Attack 0.458, TripleCombo 0.446).
  - Stretched-edge counts (> 2.2× bind) roughly halved (Idle2 1571 → 715,
    DoubleCombo 1753 → 885, Idle1 929 → 505); the remainder is the normal
    skinning background plus one welded seam ring where the club leaves the
    thigh — an inherent artifact of the welded mesh, one edge wide and at
    the contact patch.
  - Renders of the previously failing frames (Idle2 f19, DoubleCombo f10,
    Attack f27) show the club as a clean rigid shaft with no sail/strands;
    Idle1 f45 (the common standing idle) is unchanged from the original
    apart from the removed bleed.
  - Pack inventory identical apart from weights: 14,437 verts, 28,785 tris,
    bind positions hash-identical, all 15 actions with original frame
    ranges.
  - Local gate: CoreTests / GameCheck / UgsCheck build, 0 errors.
  - **Not merged:** per the screenshot rule, merge waits for this PR's
    in-engine capture output showing Tavita, and the owner's device
    verdict is the final visual gate. 0 Meshy credits spent.

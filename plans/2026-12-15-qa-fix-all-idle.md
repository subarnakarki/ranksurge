# QA fix-all — class 4: idle cell is not an idle pose (section: idle)

**Date:** 2026-12-15 · **Branch:** `zara/qa-fix-idle` (from `zara/qa-fix-all`) ·
**Scope:** juno, nadia, rin, tavita (reclined/falling idle), mina, ines (floating
seated idle), anselm (hunched/sunk idle). Master plan:
`plans/2026-12-15-qa-fix-all.md` class 4. **Not merged** — per the master plan's
binding rules this lands on the integrated branch only, and the integrated
capture is the confirmation gate.

## Shared diagnosis (measured, not assumed)

Two independent defects combine in this class. Both were ground-truthed per
model in Blender (evaluated-mesh bounds, scripts `list_actions.py` /
`measure_clip.py` pattern) and against the actual manual/110 and pr-158/113
Model QA strips and the pr-157 battle-coverage sheets on the captures branch.

### Defect A — `Idle2` is a back-arch stretch, and it is in the idle rotation

The clip library these packs share (identical take names and frame counts in
every pack: Idle 121f, Idle1 57f, Idle2 129f, CombatIdle 51f at 30 fps) has an
`Idle2` whose middle section (roughly frames 32–90) is a full back-arch
stretch: arms flung wide/up, head thrown back, spine arched. In a still it
reads exactly as the inventory described — reclined/falling, like Dead or
HitReaction. Renders (front view, ground plane, `~/workspace/your_files/qa-fix-idle-renders/before/`):

- juno `Idle2@32`: arms flung wide, head back; `Idle2@64`: full arch, one arm
  overhead. The manual/110 juno idle cell is this pose, pixel for pixel.
- nadia `Idle2@64`: arch, arm overhead, evaluated height 2.197 vs her 1.913
  standing (arms-up span), width 1.67 at frame 32.
- rin `Idle2@64`: arch with dagger raised; height 1.932 at frame 32 vs 1.589
  standing.
- tavita `Idle2@40`: height collapses to 1.410 mid-stretch (vs 1.620 standing).
- mina `Idle2@64`: arch, staff overhead — this is her pr-158/113 idle cell.
- ines `Idle2@64`: arch, arm overhead.
- anselm `Idle2@64`: arch span 2.041 vs 1.926 standing.

`HunterIdle` starts each hunter in a *random* state from
`{Idle} ∪ Rig.Idles` at a random point (variants at normalized 0–0.6, i.e.
frames 0–77 of Idle2 — squarely in the arch), so any model whose rotation
contains Idle2 can present this as its "idle". All seven scoped models had
Idle2 in rotation. (The same clip sits in other roster models' rotations —
bao, haru and dex's pr-158/113 idle cells show the same arch. Those models are
outside this section's scope; the coordinator may extend the same one-line
rotation change to them.)

**Fix A (registry, `HunterModels.cs`):** Idle2 leaves the idle rotation of all
seven models. The clip stays in every pack (battle coverage still validates
it as a take; nothing else slots it). Precedent: Dex's Idle1 leg-grab and
Sera/Silas's CombatIdle were removed from rotation the same way
(`ApiNoIdle1`, `ApiStanding` comments).

- juno: `{Idle1, Idle2, Idle3, CombatIdle}` → `{Idle1, Idle3, CombatIdle}`
  (Idle3@150 render: clean standing front idle; Idle1 and CombatIdle verified
  standing, below).
- rin: `{Idle1, Idle2, CombatIdle}` → `{Idle1, CombatIdle}`.
- tavita: `{Idle1, Idle2, CombatIdle}` → `{Idle1, CombatIdle}`.
- mina, nadia, anselm: `ApiStanding()` `{Idle1, Idle2}` → new helper
  `ApiIdle1Only()` `{Idle1}` (the shared `ApiStanding()` itself is unchanged —
  haru/sera/silas keep their existing rotation).
- ines: `Api()` → new helper `ApiNoVariants()` `{}` — see her per-model
  section; she loses Idle1 and CombatIdle as well, for measured reasons of
  her own.

### Defect B — all seven packs bind (stored pose) at a deep crouch

None of the seven packs had ever been stored-pose normalized (no
`Armature|BindPose` stack in any of the seven FBXs; haru/ezra/silas, the
previously normalized packs, all carry one). Each pack's first AnimationStack
is `Attack`, and its frame 1 is a deep crouch (head bowed, knees bent — the
shared opening frame of Attack/Dead; the stored bounds equal Attack@1 and
Dead@1 exactly in Blender for all seven). Per the stored-pose findings
(PR #153/#154, `plans/2026-12-15-stored-pose-normalization.md`), Unity binds
the prefab from the first stack evaluated at t=0, so these packs bind at:

| model | stored span (m) | rest span (m) | stored vs rest | roster norm |
|---|---|---|---|---|
| juno | 1.618 | 1.900 | −14.8% | −1.4…−4.0 pts |
| nadia | 1.686 | 1.900 | −11.3% | |
| rin | 1.364 | 1.600 | −14.8% | |
| tavita | 1.448 | 1.600 | −9.5% | |
| mina | 1.642 | 1.900 | −13.6% | |
| ines | 1.526 | 1.700 | −10.2% | |
| anselm | 1.731 | 1.900 | −8.9% | |

Consequences, all observed in the captures: (1) whenever a capture (or a
culled animator) shows the bind pose instead of a played clip, these seven
read as crouched/seated/hunched while healthy packs read as standing —
mina's manual/110 idle cell is her stored crouch inside the robe cone
("floating seated"), ines's manual/110 idle cell is her stored crouch in
profile ("seated, legs bent"), anselm's is the hunched crouch; (2)
`Hunter3D` normalizes scale by the bind bounds, so the crouched bind height
overscales every real idle (juno's idle cell is 0.71 of frame height, the
roster's largest; roster range 0.44–0.69 in the same strips).

**Fix B (assets):** `tools/models/normalize_stored_pose.py` run on all seven
FBXs (28 bones patched per pack, empty `Armature|BindPose` stack inserted
first, all real takes byte-identical — verified post-run: take lists unchanged
at 15–18 takes and sampled clip bounds identical to pre-run values, e.g.
anselm Idle1 1.926/+0.010 and tavita Idle2 1.619/+0.003 before and after).
Unity now binds each pack at its rest pose (span 1.900/1.600/1.700, min
0.000), the same fix that landed for haru/ezra/silas. After normalization the
scale math is exact: rendered idle height = 3.9 × idle/rest (juno
3.9×1.898/1.900 = 3.90; rin 3.87; ines 3.97).

No Meshy credits were spent; no clip was re-authored, because every model
already owns a proper standing idle take (next section).

## Per model

### juno — reclined idle
- **Diagnosis:** Defect A (strip = Idle2 arch, matched to Blender renders)
  + Defect B (bind −14.8%).
- **Remaining rotation verified:** Idle1 (h 1.885–1.898, minz −0.007 — standing
  throughout), Idle3 (h 1.895–1.910, minz −0.035, standing front),
  CombatIdle (h 1.681–1.747, minz −0.037, combat crouch-stance, feet planted).
- **Fix:** rotation drops Idle2; FBX normalized.
- **Confidence:** high.

### nadia — reclined idle
- **Diagnosis:** Defect A (Idle2@64 arch render; her strip's plank-strapped
  recline is the same take) + Defect B (−11.3%).
- **Remaining rotation verified:** Idle1 (h 1.910–1.915, minz +0.007..+0.011 —
  standing, grounded). Her pack also carries Idle3/CombatIdle takes, but they
  were never in her rotation and stay out (her coat is the ApiStanding
  leg-visibility case).
- **Fix:** `ApiIdle1Only()`; FBX normalized.
- **Confidence:** high.

### rin — reclined idle
- **Diagnosis:** Defect A (Idle2@32 span height 1.932, @64 arch render)
  + Defect B (−14.8%, the joint-worst bind).
- **Remaining rotation verified:** Idle1 (h 1.585–1.591, minz −0.004 —
  standing), CombatIdle (h 1.427–1.483, minz −0.049 — deep combat stance,
  feet planted; it reads as a crouch-stance, not a seat).
- **Fix:** rotation drops Idle2; FBX normalized.
- **Confidence:** high.

### tavita — reclined idle
- **Diagnosis:** Defect A (Idle2@40 height 1.410 mid-stretch, @32 width 1.305
  arms-wide) + Defect B (−9.5%). The black slab across his strip body is the
  duplicate club prop — class 5/7, not this section.
- **Remaining rotation verified:** Idle1 (h 1.620–1.627, minz +0.003 —
  standing), CombatIdle (h 1.555–1.578, minz −0.029 — standing stance).
- **Fix:** rotation drops Idle2; FBX normalized. (His FBX's quadruple
  `Armature|` take prefixes are untouched; `CleanName` already handles them
  and the take list verified identical after normalization.)
- **Confidence:** high.

### mina (Narae Seol) — floating seated idle
- **Diagnosis:** two captures, two causes. pr-158/113 idle cell = Defect A
  (Idle2 arch, staff overhead). manual/110 idle cell = Defect B: the stored
  crouch (Attack@1 render: crouched inside the robe cone, one leg forward)
  shown as the idle — at bind-normalized scale it reads as sitting on air.
  Her actual idle takes are all standing and grounded: Idle (h 1.82–1.85,
  minz −0.001..+0.008 over a 10-frame scan), Idle1 (h 1.879–1.889, minz
  +0.002), CombatIdle (h 1.68–1.74, minz −0.018, not in her rotation).
  The fused robe cone in the same cell is class 5 (cloth), not this section.
- **Fix:** `ApiIdle1Only()` (drops the arch); FBX normalized (bind crouch
  gone — a frozen/bind frame now shows the standing rest pose).
- **Confidence:** high for the idle-pose class; the robe-cone read is the
  cloth section's item and is not claimed fixed here.

### ines — floating seated idle
- **Diagnosis:** three stacked causes, all measured on her pack:
  1. Defect B (−10.2% bind): her manual/110 idle cell is the stored crouch
     in profile — knees bent, legs tucked, "seated".
  2. Her variant takes are **root-lifted**: Idle1 minz +0.042..+0.045 and
     Idle2 minz +0.043..+0.052 at *every* sampled frame (the only scoped
     pack whose idles never touch the ground) — her pr-158/113 idle cell
     (Idle1) bottoms at 0.72 of frame vs the roster's 0.75–0.82, i.e. she
     visibly floats. The base Idle is grounded (minz −0.011 throughout).
  3. CombatIdle is a kneel (h 1.60–1.66, legs tucked under, minz −0.037) —
     in profile it is the other "seated" read; and Idle2 is Defect A's arch.
- **Fix:** rotation emptied (`ApiNoVariants()`) — she idles on the base
  Idle only, which is standing and grounded at every one of 13 scan samples
  (h 1.71–1.74, minz −0.012..−0.003). FBX normalized. No clip re-authoring
  was needed: a correct idle take exists and is now the only one slotted.
- **Confidence:** high.

### anselm — hunched, sunk at the bottom of the frame
- **Diagnosis:** the hunched pose is Defect B (his strip idle is the stored
  crouch: head bowed, h 1.731). His idles proper are upright and grounded
  (Idle1 h 1.921–1.926, minz +0.010..+0.014; base Idle h 1.85–1.89).
  The **sink is genuinely in-engine, not a QA framing artifact**: in the
  pr-157 battle-coverage sheet every one of his 15 clip rows is cropped at
  the same waist line (position error constant across clips, so not a
  clip), and in the pr-158/113 roster sheet his slot is empty — he is below
  the frame in a second, unrelated camera setup. Pixel measurement of the
  model-qa strips: idle cell top 0.70–0.73, bottom cropped at 1.00, vs
  roster tops 0.08–0.25 and bottoms 0.65–0.82. His apparent scale is
  roughly roster-normal, so the error is positional (~2.2–2.5 world units
  down). It is **not** the GroundOffset: −2.0 native = −0.02 m, two orders
  of magnitude too small to cause or to have been compensating this, and
  the gate's BakeMesh grounding for him reads +0.0196 of height (the gate
  never reads the `Renderer.bounds` quantity `Hunter3D` places him by).
  Blender-side, his geometry/bind/idles are clean (above), so the corrupt
  quantity is the prefab `Renderer.bounds` as Unity imports this pack —
  the one quantity in the placement chain that is derived from the stored
  pose, which for anselm was the roster's widest crouch (span width 1.610,
  arms and censer spread).
- **Fix:** FBX normalized (bind is now the standing rest pose — render
  `after/anselm-REST-bind.png`: full body, legs separate, feet at 0.000,
  censer in hand) and rotation drops Idle2 (`ApiIdle1Only()`). The −2.0
  GroundOffset is kept: against the rest bind his Idle1 hem sits at
  +0.010 m, so the offset leaves a residual of ≈ −0.005 of height, inside
  the gate's ±0.030 band.
- **Confidence:** medium-high. The hunch is certainly fixed (bind + rotation).
  For the sink, normalization replaces the only model-side input to the
  placement math; if the integrated capture *still* sinks him, the fault is
  proven to be in `Hunter3D`'s `Renderer.bounds` read for this prefab and
  the follow-up is an in-engine probe (log prefab `Renderer.bounds` per
  model in `ModelQaTests`) — that outcome is explicitly listed as a
  possible remainder in the closure criteria below, not silently assumed.

## What the integrated-branch capture must show (per model)

Model QA strips (portrait | idle | attack) and the roster sheet, from the
integrated `zara/qa-fix-all` capture run:

- **All seven:** the idle cell is a standing pose — head up, arms at rest or
  in a combat stance, feet at the cell's normal ground line (bottom ≈
  0.75–0.85 of cell height, top ≈ 0.08–0.25). No arch (arms overhead + head
  back), no crouch-crouch bind pose, across *repeated* runs (the idle start
  is random, so one clean run does not prove the rotation — the battle-
  coverage Idle1/Idle rows and a second model-qa run are the check).
- **juno / nadia / rin / tavita:** idle cell ∈ {base Idle, Idle1, (Idle3 /
  CombatIdle where slotted)} — never the Idle2 arch.
- **mina:** idle cell standing in Idle1 or base Idle, full frame height
  (≈0.60–0.66 of cell, like her 113 strip's scale) — the robe cone may
  still read as cloth (class 5) but the pose must be standing, not seated.
- **ines:** idle cell standing with feet at the ground line (bottom ≈
  0.75–0.82, not 0.72) — no kneel, no float.
- **anselm:** idle cell shows his **full body** — head at ≈0.10–0.25,
  robe hem and feet visible above the bottom edge (bottom ≈0.75–0.85,
  not cropped at 1.00); the roster sheet shows him standing in his slot
  at roster height; the battle-coverage sheet shows full-body cells in
  every row. If any of these still crops him at the waist, his item stays
  STILL BROKEN with the `Hunter3D` bounds probe as the named follow-up.
- **Gate:** ModelQaTests stay green — heights/grounding for the seven move
  *toward* the roster cluster with rest binds (expected grounding residuals:
  juno −0.004, nadia +0.005, rin −0.002, tavita +0.002, mina +0.001,
  ines −0.006, anselm ≈ −0.005 of height, all inside ±0.030).

## Files changed

- `unity/Assets/Ranksurge/Scripts/Game/HunterModels.cs` — idle rotations
  (juno, rin, tavita edited in place; anselm/mina/nadia → `ApiIdle1Only()`;
  ines → `ApiNoVariants()`), two new rig helpers with derivation comments.
- `unity/Assets/Ranksurge/Models/Hunters/{juno,nadia,rin,tavita,mina,ines,anselm}/*.fbx`
  — stored-pose normalization only (rest `Lcl` + empty BindPose first
  stack; geometry, skin, and every animation take byte-identical).
- This plan/section file.

Local gate: `unity/ci` CoreTests / GameCheck / UgsCheck — 0 errors.

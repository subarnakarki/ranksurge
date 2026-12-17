# Ground-offset units fix — Ines and Odette invisible in battle (2026-12-17)

## Symptom

Owner device report, 2026-12-17 07:11 ET, on the APK built from main `c25eff7`
(PR #166 merged): Ines and Odette do not load in battle. Their nameplates and
HP bars show at their slots; their bodies are nowhere in the scene. Teo and
Mirelle in the same battle render correctly. Anselm carries the same defect
class (below) but was not in the test team.

## Root cause (one cause, three hunters)

`HunterModels.GroundOffsets` values are denominated in the wrong frame —
they are ~100x too large for the code that consumes them at runtime.

- The offsets were derived from the edit-mode gate's measurements
  (`ModelQaTests.HuntersStandOnTheGround`, `OdetteGroundingProbe`), which
  measure baked vertices as `BakeMesh` x `smr.localToWorldMatrix` — the
  "prefab instance / native" frame, in which a 1.73 m hunter spans ~173
  units (the packs carry a x100 node scale over 0.01x-stored geometry).
- `Hunter3D` (the only runtime consumer) does not measure in that frame. It
  reads `Renderer.bounds` — true world metres — where the same hunter spans
  ~1.73 units, then computes
  `localPosition.y = (-bounds.min.y + GroundOffsetOf(id)) * s`.
  Adding a "native" offset (ines +5.0, odette +9.1, anselm +6.5) as if it
  were metres lifts the model ~+9.7 / +17.7 / +12.6 world units above its
  unit root — far above the battle camera. The unit itself (nameplate, HP,
  ring) stays at the slot, and the sprite fallback never engages because the
  prefab loads fine (`Hunter3D.Has` is true), so the hunter is simply gone.
- Hunters with no table entry (offset 0) are unaffected — which is why Teo,
  Mirelle and the rest of the roster render correctly in the same build.

The frame ratio is exactly the packs' x100 node scale. The repo's own probe
already recorded both frames for the same vertices
(`OdetteGroundingProbe`, PR #164): the culprit verts read **-9.4228** in the
gate frame and **-0.094** under CPU skinning from the live bone transforms
and bindposes (the runtime evaluation). The offsets were calibrated to the
first number and spent in the second frame.

This supersedes the units premise of `plans/2026-12-15-ground-offsets-units.md`:
that plan concluded Hunter3D's bounds are the prefab's native (~cm) units.
They are not — `Renderer.bounds` is world-space metres. (The shipped meshes
confirm it: geometry stored at 0.01x under x100 nodes, e.g. odette's mesh
AABB spans 0.019 in the built player; x100 node scale -> ~1.9 m world span.)
The earlier entries the 2026-12-15 plan removed (ines -0.043, calla +0.02)
were in fact correctly denominated for the runtime; they were removed as
"metre-scale no-ops" under the same mistaken premise. They are not restored
here — the gate showed both sit dead centre with no offset in its frame too.

## Why the gate never caught it

`HuntersStandOnTheGround` adds `GroundOffsetOf` inside the gate frame, where
the values are correct by construction (they were derived there). The gate
never measures `Renderer.bounds`, so the frame mismatch between the gate
and the runtime is invisible to CI. Every PR that touched the table
(#161 ines, #164 odette, #166 anselm) passed the gate for the same reason.

## Fix

Convert the table to the runtime frame (true metres) and convert at the
gate/probe consumption sites, which genuinely measure in the native frame:

- `HunterModels.GroundOffsets`: anselm 6.5 -> **0.065**, ines 5.0 -> **0.05**,
  odette 9.1 -> **0.091** (each is the previous value / 100 — the same
  measured intent: +0.0342 / ~+0.03 / +0.0478 of height respectively). The
  table's header comment and `GroundOffsetOf` summary now state the units
  are runtime metres and warn about the two frames.
- `ModelQaTests.HuntersStandOnTheGround` and both residual computations in
  `OdetteGroundingProbe` multiply the offset by 100 at the point of use
  (native frame), leaving every gate residual numerically identical to
  before this change.
- `HunterModelTests` anselm pin updated 6.5 -> 0.065.

No runtime code changes: `Hunter3D` already applies the offset in its own
frame; the table was the only thing denominated wrong.

## Verification

- Arithmetic: each converted value reproduces the gate residual it was
  derived from (odette (-9.08 + 9.1)/190 ~ 0; ines lands ~-0.005; anselm ~0)
  and the runtime lift becomes a ~5-9 cm nudge instead of a 10-18 m launch.
- Local gate: CoreTests / GameCheck / UgsCheck build at 0 errors.
- The Unity edit-mode suite is expected to be unchanged (209/210 with the
  pre-existing ines `AttacksDipLikeTheSharedClip` failure) because the gate
  residuals are numerically identical by construction.
- No screenshot can prove this fix: it is a units correction. The device
  check on the next build is the verdict — field ines, odette AND anselm
  and confirm all three stand on the ground at their slots.

## Scope note

Ines's truncated take names seen in Blender ("CombatIdl", "DoubleCom") are a
Blender import display artifact: the FBX binary's take names are complete
("...|CombatIdle", "...|DoubleCombo"), Unity's `CleanName` resolves them,
and `HunterClipsCompleteAndSlotted` passes for her — not a defect.

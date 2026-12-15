# Model fixes batch B — Mina scale, Anselm grounding, Dex idle, Bao/Hollis verdict, WeaponCombo root motion (2026-12-15)

Code-side fixes from the full stance audit (`~/workspace/your_files/hunter-stance-audit.md`).
The three broken models (nadia, pip, ines) and Odette's garment are a separate regeneration
batch; this batch is what code and data can honestly fix. All measurements below were
re-measured for this plan in Blender on the shipped FBX files (evaluated skinned bounds,
same yardstick as the audit: Idle1 frame 1 unless stated).

## 1. Mina (Narae) scale — FIXED (data + one multiplication)

Mechanism found: there is **no per-hunter scale field**. `Hunter3D` normalizes every model
to the unit height by its **full bounds** — weapons, hair and hems included
(`Hunter3D.cs`: `s = height * BodyScale / native`, `BodyScale` a single global const 1.0).
Mina's bounds are almost all body (Idle1: bounds 2.163, head top 2.108 — her staff top is a
modeled-weapon tip fraction, not a raised blade), so after equal-bounds normalization her
body stands at the full unit height while e.g. Haru's body shares his bounds with 0.35 of
raised greatsword. Audit yardstick: her Idle1 bounds 2.163 vs roster median 1.881 (+15.0%),
the roster's only genuine body outlier.

Fix, following the existing per-hunter data pattern (tables in `HunterModels` consulted by
`Hunter3D`, like `ModeledWeapons` and `ChestSwayIds`): a `BodyScales` table in
`HunterModels` with `BodyScaleOf(id)` (default 1), multiplied into the existing
normalization (and into the sway height base, which uses the same product). One entry:

- `mina = 0.87` — 1.881 / 2.163. Post-fix check on the measured numbers: Idle1 bounds
  2.163 × 0.87 = **1.882 ≈ median 1.881**; head top 2.108 × 0.87 = 1.834, inside the
  head-top cluster of the normal models (kai-s 1.815–1.820, doha 1.819, suki 1.819).
  The factor is a pure multiplier on her current presentation, so it composes with
  whatever native height the constructor measures. Applies everywhere `Hunter3D` is
  used (battle, home, wardrobe) — she shrinks consistently, not just in battle.

## 2. Anselm grounding — FIXED (mechanism added; the audit number needed correcting)

No per-hunter Y offset exists; the grounding mechanism is `Hunter3D.cs`:
`localPosition.y = -bounds.min.y * s`, i.e. the model's **bind-pose** lowest point is
lifted to the floor. Re-measurement of `anselm.fbx` (evaluated bounds, foot/toe-weighted
vertices agree with the full-mesh minimum at every step):

| Pose | lowest point (FBX units, origin = 0) |
|---|---|
| Bind pose (what the game grounds by) | **−0.247** |
| Idle1 frame 1 / over the clip | −0.212 / −0.222 |
| Idle2 frame 1 / over the clip | −0.212 / −0.235 |
| Base Idle over the clip | −0.278 |

So the audit's "hem 0.212 below ground" is relative to the **FBX origin plane, which sits
0.247 above Anselm's soles** in the export. In game he is already lifted by that 0.247:
in Idle1/Idle2 his hem rests **+0.035 native units (≈ +0.07 world, s ≈ 2.02) above the
floor** at frame 1, +0.01…+0.05 over the clips. Blindly applying +0.212 as an offset
would float him ≈ 0.43 world units — visibly hovering. The "kneeling" read in the audit
renders is the origin plane cutting his shins in those renders plus the robe pooling;
his hips sit at 1.037 in Idle1 vs 0.823 in bind — the pose itself stands.

Fix: add the smallest consistent mechanism — a `GroundOffsets` table in `HunterModels`
(native model units, `GroundOffsetOf(id)`, default 0) added into the existing grounding
line in `Hunter3D` — with one entry chosen from the measurements above so the
standing-idle hem rests **at** ground level instead of a hair above it:

- `anselm = −0.02` — Idle1/Idle2 frame-1 hem: +0.035 → +0.015 native (≈ +0.03 world);
  lowest hem over the two clips: ≈ 0.00…−0.016 native — cloth resting on the floor.
  Documented trade-off: the base Idle's lowest sway point (already −0.031 native in game)
  settles ≈ 0.04 native deeper; it is the clip where the robe bunches and pools, so it
  reads as cloth resting, not sinking. (Silas −0.169, haru −0.087, sera −0.083,
  mina −0.055 in the audit are the same origin-plane artifact at smaller sizes; their
  bind groundings differ and they are not device-flagged — left alone.)

## 3. Dex idle — FIXED (rotation change, ApiStanding pattern)

The audit: Dex's **Idle1** stands on one leg with the other folded up at knee height, held
by his hand — a leg-grab stretch, not an idle, at frame 1 and mid-clip. His Idle2 and
CombatIdle are clean (legs read clearly; he is a pants model, not the garment class).
Dex moves from `Api()` to a new `ApiNoIdle1()` helper with the same slots as `Api()` and
idles `{Idle2, CombatIdle}`, mirroring how `ApiStanding()` encodes the PR #118/#121 fix.
The Idle1 clip stays in the model; it just never idles into it. (His Idle2 slung-rifle
tube read is a weapon-prop matter, tracked with the weapon-props work, not this batch.)

## 4. Bao and Hollis upright idles — INVESTIGATED: regeneration is the only route (no credits spent)

Both rig tasks are recoverable from the records:

- **bao** — gen `01a27638-1d1a-7520-9c7f-3f49f0331e02`, rig
  `01a2763a-06c1-73ff-8570-ca7995d54840` (`~/workspace/api-models/rig-tasks.json`, which
  already carries the caveat "generated in action pose").
- **hollis** — gen `01a27820-24ae-7120-a959-ed1bf7d3ec15`, rig
  `01a27820-c6ab-72cc-a477-dbbbd0cb71b5` (plans/2026-12-14-missing-hunters-import.md;
  "generated mid-stance with his sledgehammer fused to both hands").

The Meshy animations endpoint (`POST /openapi/v2/animations {rig_task_id, action_ids}`,
3 cr/action) could be called on either rig — but it cannot fix them. The idle-class
actions in the library set used for every hunter are 0 (Idle), 11 (Idle_02), 12 (Idle_03)
and 18 (Combat_Stance), and **all four are already in both packs** — as Idle, Idle1,
Idle2 and CombatIdle — and the audit found every one of them crouched (Bao) or stooped
(Hollis). The stance is in the generated mesh itself (both were generated mid-pose;
Hollis's hammer is fused to both hands in that stance), and Meshy's idle actions are
subtle variants around the generated pose, so another request buys another crouched
variant. Hollis's Victory proves the skeleton *can* pose upright, but Victory is a
one-shot celebration already in his pack — looping a cheer is not an idle.
**Spec if Subarna wants it anyway:** animations POSTs on the two rig ids above; no
idle-class action ids remain unrequested, so the expected result is another stance
variant at 3 cr per action. Recommendation: fold Bao and Hollis into the regeneration
batch with a neutral standing generation pose, then re-rig + the standard 13 clips
(64 cr each at current prices). No credits spent in this batch.

## 5. WeaponCombo root motion — VERDICT: already handled; no change

The audit measured 1.4–2.0 units of root travel baked into 20 models' WeaponCombo clips
and asked whether units drift off their slots. They cannot:

- **Import** (`HunterModelSetup.RootSettings`, Editor/HunterModelSetup.cs): every clip
  gets `lockRootHeightY = true`; every clip except Running/Walking/HitReaction gets
  `lockRootPositionXZ = true` with `keepOriginalPositionXZ = false` — root XZ travel is
  **baked into the pose, never extracted as root motion**. The design note in that method
  is explicit: steps stay in the pose so feet plant where they land; the battle moves
  the unit for the excepted clips.
- **Runtime**: `Hunter3D` sets `_animator.applyRootMotion = false` and adds
  `HunterRootLock`, whose `OnAnimatorMove()` is empty (HunterIdle.cs) — any root-motion
  delta is swallowed. The generated prefab sets `applyRootMotion = false` too
  (`HunterModelSetup.BuildRigPrefab`). The EditMode test
  `ClipsKeepHuntersFacingTheEnemyAndFeetPlanted` asserts both the import settings and
  `applyRootMotion == false` for every rig model.
- **Unit transforms** are moved only by battle code: `UnitView.StepTo` tweens
  `Root.position`, `ReturnHome` ends by snapping `Root.position = Home` exactly, and
  `Knock` settles back on Home. Nothing accumulates between plays.
- What the audit measured is **in-pose hip travel inside the clip** — the intended
  lunge. WeaponCombo states exit at `HunterModels.ExitTime` ≈ 0.375 of the clip
  (impact 0.53 / length 3.67) with a 0.3 s blend back to Idle
  (`HunterModelSetup.ReturnToIdle`), so the deep end of the travel curve is never
  played and the mesh blends home every time. Corvin's RifleCharge (3.5 units) is the
  same handling; its travel is by design.

Residual: a visible in-place lunge during combos, which is the look the clip was kept
for. No code change in this batch.

## Scope

Changed: `HunterModels.cs` (BodyScales/GroundOffsets tables + accessors, dex rig),
`Hunter3D.cs` (apply both at the existing scale/grounding lines), this plan, and one
EditMode test pinning the three data fixes. Not changed: any model file, any other
hunter's rig, the shared clips, MonsterModel3D (monsters have their own per-key
heights and the same root lock).

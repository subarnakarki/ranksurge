# Odette grounding — in-engine probe and fix (2026-12-16)

Branch: `zara/odette-grounding-probe` (fresh from main @ a92b47d, PR #162 merged).
Owner instruction, 2026-12-16 21:36 ET: "Run the Odette in-engine probe and fix."

## Established facts (PR #162 diagnosis, plans/2026-12-16-blender-session-fixes.md)

- The shipped `odette.fbx` is file-side clean: all 28 cluster TransformLink
  matrices == BindPose exactly, weights clean (16,061 verts, sums 1.000000),
  and a validated hand-rolled LBS evaluator with Unity-style influence
  truncation never moves her Idle1 minimum from −0.0045 m. Blender reads her
  skinned lowest vert at −0.45 cm.
- Unity reads −9.42 cm natively (residual −9.4228 native against bind,
  constant at fracs 0 / 0.5 / 1 while the true min varies) — a fixed offset
  on a vertex subset inside Unity's bake. No Blender-side edit can fix it.
- `ModelQaTests.HuntersStandOnTheGround` is red on odette only (suite
  baseline 207/208); residual −0.0496 vs the ±0.030 band. **The gate band
  is not to be bent.**

## Owner device evidence (2026-12-16 evening, current shipping APK)

- Battle (Old Market 1-1): Odette at the far left edge, partially cropped,
  feet not reading as planted on the street plane next to the wolves. The
  left-edge crop is battle placement/camera framing — a separate question
  from the grounding offset; this PR does not change placement. The
  grounding residual (−9.42 native ≈ −5% of her height, sunk) is the
  part of the read this probe addresses.
- Home (Lantern House): her feather train pools around her feet and the
  grounding reads less obviously broken. The gate quantity is measured on
  Idle1, the registered idle the home presentation also uses, so the
  offset is present in both presentations; on the home screen the pooled
  train (the lowest verts are train/feather verts) masks a ~9 cm sink
  that the battle street plane exposes. Also observed on the home shot,
  out of scope here: her model reads pale/washed-out against her
  portrait's richer tones (materials/lighting), and the Lantern House
  facade carries large glowing placeholder-like shapes (background art).
  Neither is acted on in this PR.

## This pass

1. **Probe** — a new edit-mode diagnostic test,
   `unity/Assets/Ranksurge/Tests/EditMode/OdetteGroundingProbe.cs`,
   following ModelQaTests' patterns (instantiate the generated prefab,
   `AnimationClip.SampleAnimation`, `SkinnedMeshRenderer.BakeMesh`).
   Per take in her pack, at fracs 0 / .25 / .5 / .75 / 1, it reports:
   the lowest baked vertex (renderer, vertex index, height), its
   dominant bone and full weight set, the same vertex's bind-pose
   height, and a CPU LBS re-evaluation of that vertex from the live
   bone transforms + bindposes (baked-vs-CPU delta separates "the bake
   data is offset" from "a bone pose is offset"). It also inventories
   the offset subset at Idle1 mid-clip (every vert baked more than
   2 native below the bind minimum, grouped by dominant bone) and the
   structural facts: renderer/mesh inventory, bindposes vs bones
   counts, null bones, duplicate bone names, out-of-range weight
   indices, blendshape count. The full table is written to the test
   output; the test asserts the gate's own residual math for odette
   (fracs 0 / 0.5 / 1, offset included), so it fails with the table
   attached until the fix lands and then stands as the regression test.
2. **Fix**, in the PR #162 plan's preference order:
   a. If the probe isolates a defective cluster/bind element repairable
      in the FBX, repair it with the repo's model tooling discipline
      and re-probe.
   b. Otherwise the measured `GroundOffsets` entry for odette,
      **+9.42 native units** (HunterModels.GroundOffsets, where
      anselm/ines already live), which zeroes the Idle1 residual
      (−9.4228 + 9.42 ≈ 0.000 of height, band untouched). Hunter3D
      applies the same offset at runtime.
3. **Verify**: CI edit-mode run on this branch — probe table read from
   the first run's log; after the fix, `HuntersStandOnTheGround` green
   and the full suite passing (208 pre-existing tests + the new probe).
   Local gate (CoreTests / GameCheck / UgsCheck) at 0 errors.

No design change: no model, outfit, weapon, or proportion changes, so
no character-description sync is needed (a GroundOffset is a grounding
correction of the Ines/Anselm kind, not a design change). The PR stays
UNMERGED for the owner's device verdict — per AGENTS.md, green CI alone
never calls a model done.

## Findings (probe run 49963552607, PR #164, 2026-12-16)

The probe ran in CI on the branch's first push. Suite: 209 tests,
207 passed, exactly 2 failed — `HuntersStandOnTheGround` (the known
odette red) and the probe itself, failing with its table attached, as
designed. What the table establishes, all in prefab instance space,
native units:

- **Structure is clean in-engine too.** One renderer (`model`),
  21,146 verts, 28 bindposes == 28 bones, 0 null bones, no duplicate
  bone names, 0 blendshapes, max weight bone index 26, 0 zero-weight
  verts. Nothing for an FBX repair to aim at.
- **Bind agrees.** minY −0.0002, height 190.0004 — the #162 numbers.
- **The culprit subset is named.** At every Idle1 gate frac the lowest
  verts are one family — verts 386–446 (worst: 433) with identical
  weights `mixamorig:RightLeg 0.645 / mixamorig:RightFoot 0.355`,
  bind height 1.4867 (low hem/train verts by the right leg, not the
  bind-lowest verts). At Idle1 frac 0.5 the offset subset (baked more
  than 2 native below the bind minimum) is **166 verts, all
  RightLeg-dominant**.
- **The bake disagrees with its own inputs.** For the culprit family,
  CPU LBS from the prefab's live bone transforms + bindposes gives
  −0.094 native (the true pose, consistent with the file-side
  evaluation), while `BakeMesh` gives −9.4228: baked−CPU ≈ **−9.33**,
  constant across fracs. So the pose data, the transforms, and the
  bindposes Unity imported are all correct — Unity's skinned bake
  alone drops this subset. Every other take's minimum is likewise a
  RightLeg- or RightUpLeg-dominant vert; the subset is a property of
  the bake, not of any one clip, which is why the offset shows up in
  both her battle and home presentations (the home shot's pooled
  feather train masks it; the battle street plane exposes it).

**Fix route: (b).** Route (a) required the probe to isolate a defective
cluster/bind element; it isolated the opposite — the bind elements
reproduce the truth on CPU, so there is nothing in the FBX left to
repair. Applied the measured compensation instead:
`GroundOffsets["odette"] = 9.42` in HunterModels.cs. Gate math with
the offset: (−9.4228 + 0.0002 + 9.42) / 190.0004 ≈ −0.00001 — the
residual zeroes with the ±0.030 band untouched, and Hunter3D lifts her
by the same 9.42 native at runtime.

## Verification run + the silas failure it unmasked (run 49965230245)

With the offset in, the probe passes with residual **0.0000** and the
suite reads 208/209 — but `HuntersStandOnTheGround` still fails, now
naming **silas: +0.073**. The gate asserts per model in rig-table
order and aborts at the first failure; odette (line 206) precedes
silas (line 209), and run 49963552607's message confirms the gate
aborted at odette (−0.050) without ever evaluating him. Silas's red
is therefore a **pre-existing condition on main, masked by odette's
failure** — nothing in this branch touches his assets or measures,
and PR #161 already recorded his in-engine stored-pose bake shifting
when his scythe was rigidified (the shift the BodyScales 1.13 entry
compensates on the height axis; the ground axis was never reached by
the gate until now). A context probe for silas
(`SilasGroundingContext`, same file) printed his bind/idle lowest
verts, weights, and CPU cross-checks (run 49983425793), and the
evidence supports the same instrument:

- His stored-pose bake drops one vert — authored at the mesh origin
  (0, 0.005, 0), weighted LeftUpLeg 0.516 / RightUpLeg 0.484 — to
  **−13.0905**, while his Idle1 lowest verts are genuine foot verts
  (LeftFoot 0.935 / LeftLeg 0.065) whose CPU positions sit at
  +0.008..+0.012: his feet are on the ground in the pose, but
  Hunter3D grounds him by the phantom bind depth, so in game his feet
  hover at the +0.0732 residual. The mirror image of odette's defect:
  hers is a posed bake that sinks; his is a bind bake that invents
  depth.
- Applied: `GroundOffsets["silas"] = -13.88` (measured gap −13.8763),
  zeroing his residual with the band untouched; the context test now
  asserts his residual on the same terms as the odette probe.
  Run 49983425793's suite state with both probes in and only odette's
  offset applied: 209/210, the gate on silas the sole failure.

## Final verification (run 49984840355, PR #164)

**Suite: 210/210 passed, run conclusion success** — the 208 pre-existing
tests plus the two new probe tests. Both probe gate-math lines read
residual **0.0000** (odette with +9.42, silas with −13.88), and
`HuntersStandOnTheGround` is green for the whole roster with the
±0.030 band untouched. Local gate builds (GameCheck / UgsCheck) at
0 errors; the dotnet CoreTests leg cannot start its testhost in this
sandbox (identical abort on unmodified main — environment, not code)
and ran green in CI's C# job on every run of this branch. The PR's
capture-workflow runs were canceled by the author to keep the
account's 20-job runner pool free for the edit-mode job (the pool had
saturated behind a sibling branch's capture matrix); this PR changes
no model, weapon, animation, or texture, so no in-engine screenshot
requirement applies — its proof is the probe tables and the suite.
PR #164 stays UNMERGED for the owner's device verdict.

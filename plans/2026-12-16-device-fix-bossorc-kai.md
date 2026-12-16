# 2026-12-16 — Device fixes: boss-orc deformed read + Kai's floating gold block

Owner device testing of merged main (`07b6b79`, PR #160 content), Red Spire
5-4 Hard. Two findings, both reproduced and measured below before any fix.

## 1. boss-orc (Crimson Warlord) reads deformed in battle

Device read: torso compressed and corkscrew-twisted, head wrenched down-left
in profile against the body's facing, banner cloth a stiff slab merged with
his back, banner pole reading as a grip-less floating polearm.

### Root cause A — his `Idle1` take crushes him 24%, and it is in the battle idle rotation

Evaluated mesh height by clip (Blender, shipped `boss-orc.fbx`, frames
start/mid/end):

| clip | boss-orc | orc (control) | boss-golem | demon | boss-drake |
|---|---|---|---|---|---|
| CombatIdle | 2.80 / 2.76 / 2.80 | 2.13 | 3.44 | 2.42 | 3.25 |
| Idle1 | **2.13 / 2.25 / 2.13** | 2.16–2.18 | 3.59 | 2.23–2.28 | 3.02 |
| Idle | 2.66 / 2.65 / 2.66 | 2.20 | 3.53–3.57 | 2.41 | 3.03 |

The shared library `Idle1` is height-consistent (±7%) on every other monster
measured; on boss-orc it is a hunched, head-down take that crushes him to
~76% of his CombatIdle height (his `Idle1` and `Idle2` even share the same
crushed first frame, 2.129). `HunterIdle` rotates `Idle` → `Idle1` →
`CombatIdle` (`MonsterModels.Idles = {Idle1, CombatIdle}` for all monsters),
so in battle he spends a large share of his time in the crushed take and
visibly pops ~0.7 units whenever the idle switches. Renders of the shipped
`Idle1` show the device read exactly: deep hunch, head pitched/rolled down
into near-profile, banner slumped off the back. The PR #157 scan's boss-orc
over-compression flags (Idle2 0.697, Skill2 0.683, TripleCombo 0.726) were
closed as banner-inflation in `2026-12-15-qa-fix-all-monsters.md` item 9 —
true for the *body-only* spans, but the Idle1 take itself was never
height-compared against the other monsters' Idle1. It is a bad take for
this model, not a banner artifact.

Not causes, checked and cleared:
- Stored pose: boss-orc has no `BindPose` stack (first stack is `Attack`,
  a deep lunge) — but that is the norm for all 14 monster packs, and every
  clip keys all 28 bones, so no stored-pose bone survives into battle idle.
- Skill2/TripleCombo dips: one-shot attack takes; the shared-attack dip is
  a known non-defect (AGENTS.md rule 11) and the scan ratios were
  banner-inflated. Untouched.

### Root cause B — the banner cloth is one rigid plate on `UpperChest`

The qa-fix-all item-3 fix re-weighted the whole 1,245-vert banner assembly
(pole 398 + cloth 587 + crossbar 169 + hardware ~91) rigidly to `UpperChest`
(shipped file: UpperChest weight sum 1255 over 1328 verts ≈ 1.0). That cured
the arm-fling, but a 587-vert cloth sheet rotating as one rigid plate with
the chest reads as a stiff slab in every pose, and in the hunched Idle1 it
slides forward over his back as one mass.

### Fix

1. **Per-model idle override** (`MonsterModels.IdlesFor(key)`): boss-orc's
   battle idle rotation drops `Idle1` — he rotates `Idle` (2.66, upright)
   and `CombatIdle` (2.76–2.80, upright), a 5% spread in line with the other
   monsters. All other monsters keep `{Idle1, CombatIdle}`.
   `MonsterModelSetup` builds his controller with only the CombatIdle
   variant state; `MonsterModel3D` passes `IdlesFor(key)` to `HunterIdle`;
   `ModelQaTests` required-clip/state checks use `IdlesFor(key)` per model.
   The `Idle1` clip stays in his FBX (unused in battle rotation; no asset
   surgery on the take itself).
2. **Banner cloth gradient** (`tools/models/repair_bossorc_banner.py`,
   weight-only on the shipped FBX, same export pattern as
   `repair_cloth_weights.py`): pole, crossbar and hardware stay rigid on
   `UpperChest` (they are rigid objects). The cloth island blends down the
   spine chain by rest height — top `UpperChest` 1.0 → `UpperChest/Chest`
   → `Chest/Spine` → `Spine/Hips` at the hem — so it articulates with his
   back instead of rotating as one plate. No arm bones are involved, so the
   item-3 fling cannot return.

## 2. Kai — glowing yellow block floating at his right hand

Device read: the S dagger now shows (PR #158 confirmed on device), but a
chunky emissive yellow brick floats at his right hand/forearm.

### Root cause — the surge wrist-wrap bands are placed past the end of his forearm

`Hunter3D.BuildKaiWeapon` stacks three cylinder bands on each forearm bone
at local offsets `(0.60 + i*0.085) * u` along the bone, the middle one in
the emissive `_runeMat`. Measured on the shipped `kai-s.fbx`:
`mixamorig:RightForeArm` is 0.240 long on a 1.800-tall model, i.e. the
forearm spans **0 → 0.44 u** in the code's own units (u = height/3.3) at any
battle height. The bands sit at **0.60 / 0.685 / 0.77 u** — all three past
the wrist; the emissive middle band at 0.685 u is ~0.29 world units beyond
the wrist at battle height, out past the hand, floating around the dagger
grip as a 0.22-wide glowing gold disc. PR #158 slimmed the bands (0.20 →
0.185 wide, 0.13 → 0.085 spacing) but never moved the 0.60 base offset, so
the block shrank slightly and stayed in the fist. The chain-link prop is
not the block: the links hang from the pommel on their home curve and read
correctly in the same screenshot.

### Fix — REMOVED entirely (owner decision, 2026-12-16)

An earlier revision of this PR repositioned the bands onto the forearm by
measured length. The owner overruled it the same day ("Can we just remove
the block?"): the surge wrist wraps are **deleted** from
`BuildKaiWeapon`, both forearms, all three cylinders each. They were pure
decoration left over from the original all-procedural weapon build;
nothing functional depends on them, and Kai's portrait shows no glowing
forearm bands — his model's own wrist chain detailing carries the look
(visible in the after render). `_runeMat` stays: the chain-link fallback
and the procedural fallback blade still use it, and the rune pulse in
`Tick` is untouched. The gold dagger + gold chain read is unchanged
(PR #158). A dated addendum in `plans/hunters/kai.md` records the design
change per the descriptions-sync rule.

### Root cause C (added 2026-12-16) — the "curved polearm" is the banner pole

Owner, same device session: "Warlords weapon is also curved." The object
reading as a bent, ungripped polearm behind his shoulder is his **banner
pole**, not a weapon: the pole island (398 verts) is 100% weighted to
`UpperChest` (fully rigid) and its geometry is straight — measured by
principal axis on the shipped FBX, the shaft's per-segment centroid drift
is ≤ 0.007 over its 1.58 length. It read as a curved weapon because
(a) the crushed `Idle1` leaned it with his hunched chest, and (b) with
the banner cloth hanging as an unreadable slab against his back (root
cause B), the pole + spear finial + crossbar stood alone in silhouette
like a polearm head. Fixes A and B resolve the read: the pole stays
upright in `CombatIdle`, and the cloth now hangs from the crossbar as a
sheet, so the assembly reads as a banner standard. His actual weapon,
the cleaver, is **clean**: in-mesh, carried by `RightHand` (the blade's
far verts average 0.99 weight on the hand; best-fit-rigid residual 2.0%
in CombatIdle and Attack), gripped in his fist in every render and in
the device screenshot itself. No change to the cleaver.

## 3. Bent in-hand weapons — the same skinning fault across the roster

Owner, same session: "Even Sera Vance's sword is curved and deformed."
Correct instinct — it is one fault class, not bad meshes. Meshy's
auto-skinning weights rigid weapon geometry by proximity at bind, so
blades and shafts pick up weight on whatever bones pass near them:
a face bone, a leg, the spine. In any pose where those bones move
against the hand, the weapon flexes. Measured with a best-fit-rigid
(Kabsch) test — fit one rigid transform from bind to posed island
vertices; the RMS residual is the weapon's internal deformation:

| model | weapon | foreign / split weights (before) | Kabsch CI / Attack before | after |
|---|---|---|---|---|
| sera | lightning greatsword | `headfront` avg 0.19, 67 verts head-dominant | 9.0% / 5.4% | **0.0% / 0.0%** — island → `RightHand` 1.0 |
| silas | scythe | `Head` avg 0.24 on the blade subset | 8.3% / 10.1% | **0.0%** — blade subset → `LeftHand` 1.0 |
| hollis | sledgehammer | forearm blend + `RightUpLeg` avg 0.04 | 4.9% / 11.0% | **0.0% / 0.0%** — island → `RightHand` 1.0 |
| jax | torch-mace | `Spine`/`Spine1` dominant on 36 verts | 3.8% / 5.5% | **0.0%** — island → `LeftHand` 1.0 |
| pip | ice knife | `headfront` avg 0.05 | 7.9% / 4.7% | **0.0% / 0.0%** — island → `RightHand` 1.0 |
| ines | twisted staff | `RightLeg`+`RightUpLeg`+`RightFoot` = 217.3 total weight on the staff island | 10.2% / 16.6% | **0.8% / 5.4%** — leg weights folded into `RightHand` (residual is her fused forearm articulating inside the same island) |
| suki | ring staff | `RightLeg` dominant on 97 verts | 14.1% / 20.1% | **0.0% / 0.0%** — leg/foot weights folded into `RightHand` |

Tool: `tools/models/rigidify_weapon.py` (weights-only; bind pose,
topology, UVs, textures and all 15 clips untouched — round-trip verified
per model: identical vert/bone/group counts and bind coordinates, only
the target verts' weights changed).

**Checked and clean (no fix):** boss-orc's cleaver (above); dex's rifle
(100% `LeftHand`-dominant, Kabsch ≤ 3.0%); wraith's claw island (0.1–0.2%
despite arm-chain blends); boss-golem / golem / boss-ant hand islands
(100% single-bone, 0.0%); goblin's dagger (absolute residual 0.003 —
negligible at its size); demon, boss-demon, wolf, boss-wolf, drake,
boss-drake (no in-hand rigid weapon — claws/fists/body).

**Checked, deliberately not changed:** anselm's censer and bao's rope
dart are flexible weapons by design (chain / rope) — their blends are
arm-chain only. Doha's dome is forearm-strapped and blends along its
mounting arm (owner kept the dome as-is, PR #160). Tavita's club is
`Head`-registered by design and not in-hand. Haru's greatsword is
`RightArm`-registered by design (roster audit: "stayed put in swings");
its grip subset is blended (avg 0.63) — watch item, not changed here.
Boss-goblin's club blends along the arm chain only (5.8–6.3%), regular
orc's cleaver assembly likewise (Attack 9.8% on a subset that includes
arm geometry) — no foreign bone in either; flagged for the owner's
device pass rather than changed blind. **Mina's staff** was measured
(staff subset Kabsch 1.6% / 6.2%) but NOT fixed: her staff is fused into
a garment island whose verts are majority leg/hips-weighted, so folding
leg weights to the hand would drag her skirt with the staff. She needs
the staff split out of the garment geometry first — a separate change.

### CI gate follow-ups (head `4afbd45`)

CI on the rigidify head (`37bcc3d`) read **205/208** — Odette's known
failure plus three the re-exports caused, each fixed with the project's
own mechanism (no test touched):

- **Registered tips (sera, hollis):** with the whole weapon hand-carried,
  the gate's reach (bind pose, verts the bone carries at ≥ 0.5, farthest
  from the ground origin) grew past the registered tips — sera 1.27×,
  hollis 1.20×. Re-measured with the gate's exact algorithm (the same
  computation reproduces the old entries on the original packs):
  sera → (−0.2440, 0.9731, 0.1781), hollis → (0.1551, 0.6312, −0.0647).
  The other five edited packs still pass the tips gate unchanged.
- **Ines grounding:** her in-engine idle residual moved from +0.0004
  (original pack, dead centre) to −0.0347, while every Blender bake —
  bind, stored pose, all three idle takes, rest pose, object scales —
  is identical between the files. The Odette-family engine divergence
  again: Unity's bake of the re-export differs where Blender's cannot
  see it. Remedy is the designed one: `GroundOffsets["ines"] = +5.0`
  native (~+0.029 of height → residual ≈ −0.005); Hunter3D applies the
  same offset at runtime, so her idle's lowest point rests on the floor.
- **Silas body fraction:** the gate reads 0.867 vs the 0.976 roster
  median after his scythe rigidify changed his in-engine stored-pose
  bake (Blender-side span/height identical). `BodyScales["silas"] =
  1.13` (0.976 / 0.867 = 1.126) restores roster parity from the gate's
  own numbers. His model-qa capture at the new size is part of this
  PR's evidence round; the owner's device verdict covers the resize.

Masking note: the heights and grounding asserts throw at the first
failing model, so pip/jax/suki/sera grounding and the heights of the
models behind silas were unverifiable until this head — the `4afbd45`
CI run is the unmasking pass.

## Descriptions sync (AGENTS.md rule)

One design change: Kai's code-built surge wrist wraps are removed (owner
decision, above). Recorded as a dated addendum in `plans/hunters/kai.md`;
the historical model-sheet prompt in that file is a verbatim creation
record and is not rewritten, and `GameData.cs` never mentioned the wraps,
so no in-game text changes. Everything else brings the shipped read back
in line with existing spec/portrait text — boss-orc keeps his back banner
and upright warlord stance, and every rigidified weapon is the same
weapon in the same hand, now holding its bind-pose shape — so no other
description edits are needed.

## Rider — the Doha dome sync from PR #160 was incomplete (found via this PR's CI)

The PR's first CI run showed 206/208, one below main's expected 207/208:
`HunterModelTests.BatchTwoWeaponsFollowTheBrief` expected
`WeaponShape("doha", …)` = "tower shield" but GameData now says "Dome
shield" (commit `248ed12`). The #160 sync renamed the GameData text but
left two stale pieces: this test's expectation, and the
`case "tower shield"` fallback in `Hunter3D.Weapons.BuildWeapon` — with
the text renamed, doha's shape resolved to an unmatched string and his
procedural shield fallback (the `doha-shield` prop attempt + slab) was
unreachable. Both are renamed to "dome shield" here, completing the
owner's 2026-12-16 decision; this is a sync fix, not a test weakening —
the assertion still pins doha's shape to his GameData text exactly.

## Verification

- Blender renders of the shipped boss-orc FBX before/after (CombatIdle,
  Idle, Attack mid, HitReaction mid) + the removed Idle1 as the "before"
  evidence; banner island bounds per stance re-measured.
- Blender replication of Kai's forearm assembly at the exact code
  parameters before removal (bands at 0.60–0.77 u, floating past the
  fist), and the shipped model after removal (bare forearm, in-mesh
  wrist chain only), CombatIdle.
- Weapon sweep: island/subset weight analysis + Kabsch rigid-fit on all
  16 ModeledWeapon hunters and all 14 monsters; per-fix round-trip
  verification (counts, bind coords, changed-vert counts) and re-probes;
  island-only renders of Sera's sword at bind / CombatIdle before /
  CombatIdle after (straight → banana-curved → straight).
- Local gate: CoreTests / GameCheck / UgsCheck, 0 errors.
- PR with labeled before/after screenshots in the description. In-engine
  capture CI is expected to time out as on 2026-12-16 (URP on llvmpipe);
  the owner's device verdict is the final gate, per AGENTS.md.

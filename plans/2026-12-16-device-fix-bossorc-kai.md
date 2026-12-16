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

### Fix

Place the bands on the forearm, measured from the model at runtime: the
wrap group already cancels bone scale, so the wrist-to-hand socket
distance is the true forearm length `L` in world units. Bands go at
`0.50 L / 0.68 L / 0.86 L` (distal half of the forearm, ending just shy of
the wrist), diameter `0.21 u` (between the forearm's measured p50 0.176 u
and p90 0.231 u diameters on kai-s, so the bands hug the sleeve instead of
floating loose or swallowing), middle band still emissive `_runeMat` —
glowing wrist wraps are Kai's spec (`plans/hunters/kai.md`: Surge glow
"illuminating wrist wraps"); the defect was placement, not the wraps
existing. Works at every rank and on home/wardrobe, since `L` is measured
per model at build time.

## Descriptions sync (AGENTS.md rule)

No design change results from either fix: Kai keeps his designed glowing
wrist wraps (now on his forearms), boss-orc keeps his back banner and his
upright warlord stance per his portrait. Both fixes bring the shipped read
back in line with the existing spec/portrait text, so no description edits
are needed.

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
  parameters, before (bands at 0.60–0.77 u) and after (0.50–0.86 L), in
  CombatIdle at battle framing.
- Local gate: CoreTests / GameCheck / UgsCheck, 0 errors.
- PR with labeled before/after screenshots in the description. In-engine
  capture CI is expected to time out as on 2026-12-16 (URP on llvmpipe);
  the owner's device verdict is the final gate, per AGENTS.md.

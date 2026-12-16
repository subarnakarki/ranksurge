# Kai's battle weapon: oversized prop, unread gold, in-mesh remnants (2026-12-15)

Owner report (device, APK 5885afc, Subway Line 9 3-2 Hard, Lv 85 Kai): in battle,
Kai's S-rank model holds a small glowing yellow rectangular block in one hand, and a
really big dark dagger hangs vertically along his leg to the floor. No gold reads on
the dagger (no gold runes, guard or chains), and no chain is visible anywhere. The
fix target: at S rank in battle he holds the compact dark dagger with gold runes,
gold guard and gold chain, at reference size (weapon-refs/kai-blade-s.png), in his
grip — and nothing else dagger-like hangs off him.

## What the code does (traced)

- One path for every screen: `UnitView` (battle), `HomeScreen` and `WardrobeScreen`
  all construct `Hunter3D`, whose constructor calls `BuildKaiWeapon(height)` for
  `id == "kai"`. There is no battle-specific weapon code.
- Rank: `App` points `HunterModels.KaiRank` at the save (`GameData.RankOf(kai.level)`);
  model (`kai-s`) and blade prop (`kai-blade-s`) both derive from it. Lv 85 ⇒ S for
  both. Rank propagation is correct.
- `BuildKaiWeapon` parents a scale-cancelling holder to the `weaponR` socket
  (mixamorig:RightHand), instantiates the rank's prop via `WeaponProp`
  (PR #133 scale fix in place), falls back to the procedural cleaver only when the
  prefab is missing, then instances 14 sculpted chain links from the pommel.
- The APK does contain the prefabs: `BuildScript.Build` calls `ProjectSetup.Apply()`
  → `WeaponPropSetup.Apply()`. (CI *captures* are another story — see finding 5.)

## Findings (evidence)

1. **The hanging dagger is the kai-blade-s prop, and it is oversized by authoring,
   not by a battle-path bug.** All six rank blades measure tip exactly +1.55 and
   pommel −0.31…−0.46 in Blender (axis-mapped: FBX +Y), total span ≈ 1.9 units at
   u=1 — the blade alone is 47% of a 3.3-unit hunter's height, the whole weapon
   ≈ 59%. `u = height/3.3` scales model and weapon together, so the ratio is the
   same at home (3.0) and in battle (3.9): this is not hypothesis (a)'s wrong
   battle scale or socket — the grip sits at the hand; in Kai's hanging-arm battle
   idle an over-long blade points down his leg and its tip (1.83 world units from
   the fist at battle height) nearly reaches the floor. The reference dagger is
   compact: blade ≈ 2–2.5× the grip. The prop's blade:grip is ≈ 5:1.
2. **The gold is texture paint with no emissive, so it cannot read in battle
   light.** `WeaponPropSetup.BuildMaterial` makes a URP Lit material from the base
   map only (_Metallic 0.25, _Smoothness 0.4, no _EmissionMap). The reference's
   glowing gold runes/guard are baked into that map; under the arena's dim light
   the dark blade reads flat black and the gold disappears at battle scale. (The
   base map itself is correct — dark blade, gold runes, gold guard/chain.)
3. **The yellow block is kai-s's in-mesh remnant, in his LEFT hand.** Blender
   vertex-weight audit of kai-s.fbx: verts dominated by mixamorig:LeftHand =
   1,579 vs 725 for the bare right hand. The left fist carries the Meshy remnant —
   the gold grip fragment plus baked-chain bits recorded at PR #131 — textured
   with the body atlas, so it reads as a glowing yellow block. Nothing in code
   hides in-mesh remnants.
4. **Every rank model carries an in-mesh remnant** (hand-dominated vert counts;
   bare hand ≈ 650–950): kai-e Right 1,710; kai-d Left 1,466 / Right 1,309;
   kai-c Left 1,111 / Right 1,387; kai-b Left 988 / Right 1,250; kai-a Right 1,710;
   kai-s Left 1,579. At E and A the right-hand remnant is a substantial dagger, so
   the prop doubles it in the same fist. The prop system was added on top of the
   remnants and never replaced them.
5. **The chain is instanced but unreadable, and captures never showed any of
   this.** 14 sculpted links (0.13 u long, gold base map) hang from the pommel —
   small, unlit (same no-emissive material), and lost against the gold-trimmed
   coat at battle distance. Worse, `CaptureSetup` (the playmode prebuild setup)
   generates hunter and monster prefabs but **not weapon props**, so every CI
   capture to date rendered the procedural fallback blade and sphere chain —
   review evidence never showed the real props in-engine (AGENTS.md rules 6/9).
6. Hypothesis (b) — procedural fallback in the APK — is ruled out for the device
   build: the fallback is a straight grey-steel cube cleaver; the hanging dagger
   is curved and textured dark, i.e. the prop. The fallback is what captures show
   (finding 5). Hypothesis (c)'s remnant is the same rank's, not another rank's.

## Fix

1. **Resize the six kai-blade props to reference proportions.** Blender pass over
   each FBX: verts above the guard plane (z = 0.25, Blender/authored frame) are
   compressed along the length axis ×0.52; grip, guard, pommel and chain wrap are
   untouched, UVs preserved. Result per blade: tip ≈ +0.92, total span ≈ 1.25 at
   u=1 (blade ≈ 28% of hunter height, blade:grip ≈ 2.5:1 — the reference). The
   registered reach changes 1.55 → 0.92: `HunterModels` comment,
   `ModelQaTests` kai-blade expectation, and `BuildKaiWeapon`'s `_tip` (swing
   trail anchor) follow. Note: PR #156 (in flight) scopes the gate's 1.55 check
   to kai-blade-*; on this base the check is still universal, so this PR
   special-cases kai-blade-* to the new reach and leaves the rest of that test
   (and its pre-existing toma failure) to #156.
2. **Make the gold read.** In `WeaponPropSetup.BuildMaterial`, kai-blade-* and
   kai-chain-link materials get the base map as _EmissionMap with a warm gold
   _EmissionColor (≈1.1 intensity): dark texels emit ~nothing, gold texels glow —
   the reference look (dark blade, glowing gold runes, gold chain).
3. **Remove the in-mesh remnants from the kai rank models.** Blender pass per
   model: among verts dominated by a hand bone, delete faces of connected islands
   that are detached from the hand/arm mesh (the remnant pieces), keeping the
   hand itself. Verified per model: hand-cluster vert counts return to the
   bare-hand baseline, model bounds and clip set unchanged, before/after renders.
   Applied to every rank whose remnant detaches cleanly; any rank whose remnant
   is fused to the hand is left and reported instead.
4. **Captures tell the truth.** `CaptureSetup` also invokes `WeaponPropSetup`,
   and a new capture test `KaiBattleWeapon` renders, per rank, Kai at battle
   height (3.9) in idle and attack on a stage camera, plus one real BattleScreen
   shot at S — with a diagnostics file recording, per rank: prefab found, blade
   child name (prop vs procedural fallback), blade world tip distance from the
   socket, chain link count and kind. New capture matrix part `kai-weapon`
   publishes to `kai-weapon/`.
5. Local gate (CoreTests/GameCheck/UgsCheck, 0 errors), PR with the in-engine
   battle captures attached. No merge without the owner's device verdict.

## Out of scope

- The other 23 hunters' props (their in-mesh state was settled by the modeled-
  weapon table; Kai is the only hunter with both a modeled remnant and a prop).
- PR #156's gate work beyond the kai-blade reach value above.

## As built (corrections from the deeper island-level audit)

- Finding 3 refined: kai-s's remnant is a 618-vert dagger island (plus a
  132-vert fragment) sitting in the weapon-side fist in bind pose, but Meshy's
  rigger weighted it 100% to RightUpLeg — it does not follow the hand at all;
  in poses it smears across the thigh, and in the idle it lands beside the fist
  where it reads as the yellow block (its gold grip faces carry the body
  atlas's bright gold). The earlier "LeftHand-dominated" reading came from a
  cruder cluster count; the island analysis is authoritative.
- Finding 4 refined: remnant topology differs per rank. Detached islands with
  the body island keeping its own complete hand: kai-s, kai-a, kai-b —
  stripped by tools/models/strip_kai_remnants.py (750 / 1,546 / 621 verts).
  Fused, left in place and reported: kai-c (his right hand lives inside the
  dagger island), kai-d (a full sword fused into the body island, plus a hip
  sheath), kai-e (forearm + hand + dagger are a single island). Baked
  chain-link islands are costume at every rank and were kept everywhere.
- Fix 1 as built: tools/models/resize_kai_blades.py; all six blades now
  measure tip +0.926, spans 1.24–1.38. Registered reach updated in
  Hunter3D.BuildKaiWeapon (_tip and comment) and ModelQaTests (KaiBladeReach);
  there was no separate HunterModels comment to update.
- The strip tool's exports were verified per model by re-import: action names
  and frame ranges identical to the shipped files (the tool renames actions to
  bare clip names first — a naive Blender round trip gains "Armature|" prefix
  levels and would break Unity's clip lookup), 28 bones, bounds unchanged
  except where the remnant itself stuck out, jiggle mask counts changed only
  by the deleted verts' own share.
- Finding 3 corrected again, from the after-captures: the visible "glowing
  yellow block" in the owner's screenshot is NOT the in-mesh remnant — it is
  the code-built surge wrist wrap (Hunter3D.BuildKaiWeapon: three cylinder
  bands stacked on each forearm bone, the middle one in the emissive gold
  _runeMat). At battle distance the 0.20-wide, 0.13-spaced stack read as one
  held block. The wraps are slimmed in this PR (0.185 wide, 0.032 thick,
  0.085 spacing) so they read as forearm bands. The leg-weighted dagger
  island was a real but separate defect (it smears across the thigh in
  poses); the strip stands.
- Capture-environment caveat: in the headless capture renderer (llvmpipe
  OpenGL), ALL 30 weapon props render with the magenta error colour — every
  prop, every render path, no shader errors in the log — while the same
  generated materials render textured on device (the owner's own screenshot
  shows the dark textured blade). The prop materials have never rendered in
  captures before this PR (finding 5), so the limitation was latent. The
  captures therefore prove identity, size, placement and chain instancing;
  colour fidelity gates on the owner's device verdict, per AGENTS.md.

# Meshy batch 1 import

**Version 2.2** · history:

- 2.2 (2026-12-14): Subarna's fixed Lucien export (Drive, model-parts, hunter-lucien-fixed, 8 parts) is swapped in through PR #88, run through the same pipeline: same 11 clips and timings, mesh 198k to 60k vertices, base texture now burgundy velvet with gold trim (average colour 59,26,22, was 19,11,9). Merge only on Subarna's go.
- 2.1 (2026-12-13): Subarna merged PR #85 (merge d8c22c8). The last commit before the merge followed code review: attacks skip their wind-up through the entering transition's offset (a state's cycle offset does nothing on a clip that doesn't loop), each hunter's material is freed with its model, and the capture test puts the local save back. Lucien still shows black until his Meshy texture is fixed.
- 2.0 (2026-12-13): rewritten for the 19-hunter brief and the model-parts source, as built in the import PR. 19 models ready (amara, calla, dex, eira, jax, kai-a, kai-b, kai-c, kai-e, kai-s, lio, lucien, mags, pip, teo, toma, wren, yuna, and emberchain-vanguard imported as kai-d). Root turn not baked, spin clips kept out of skill slots, sway done in the shader instead of added bones, weapons built in code, neutral Hunter shader for the lighting fix. Merge only on Subarna's go, even with CI green.
- 1.0 (2026-12-13): first version, from Subarna's import brief for batch 1 (bao, eira, calla, amara, pip, teo, toma, lio).

## What Subarna asked for

Import the finished, animated Meshy hunters at Kai's scale, as one PR. Attack, skill and ultimate clips play once, never loop, never spin unless the move is a spin, end facing the enemy and blend back to Idle. Every hunter visibly holds a weapon. Subtle jiggle (women: chest, hair, cloth; men: hair and cloth). Fix the gold wash with a neutral key light and a capped rim, true outfit colours and glow only on weapon, eyes and energy. Acceptance is a 30 s battle video and a roster screenshot. Subarna merges: the PR link is reported and nothing is merged without Subarna's go.

**Ready now (19 models):** amara, calla, dex, eira, jax, kai-a, kai-b, kai-c, kai-e, kai-s, lio, lucien, mags, pip, teo, toma, wren, yuna, and emberchain-vanguard, which is Kai's D-rank model and is renamed kai-d on import.

**Not ready yet:** bao, anselm, aya, brigid, coralie, corvin, diego, ezra, gunho, haru, hollis, ines, juno, kofi, mirelle, nadia, narae, odette, rin, sera, silas, suki, tavita. They keep their current models (or none) until a later batch.

## Source files

Drive `ranksurge > model-parts`: each hunter is split into `hunter-<name>.part-NN` files under 10 MB, joined in order (`cat hunter-<name>.part-* > hunter-<name>-pack.zip`) and unzipped. Only the animated FBX and its 2K textures are used; the static character FBX and the big zips and GLBs in the Drive root are ignored.

## Step 1: import and scale

- Each model is slimmed in Blender before it goes in the repo: materials and images stripped from the FBX, clip names normalized, meshes over 80k triangles decimated to 60k (amara, calla, dex, eira, jax, lio, mags), 60 fps sources baked at every other frame. 19 FBX files come to 99 MB.
- Textures per model: base colour (2K JPG), normal (1K), metallic-smoothness (1K, metallic in R, smoothness in A). 54 MB in all.
- Files: `unity/Assets/Ranksurge/Models/Hunters/<model>/<model>.fbx` plus the three textures.
- Importer (`HunterModelSetup`): Humanoid avatar from the model, no imported materials, Mikk tangents, textures capped at 2048.
- `HunterModelSetup` generates one prefab per model in `Resources/Models/Hunters/<model>.prefab`, with a `HunterRig` component holding its textures and controller, because the game loads hunters through `Resources`.
- Scale is unchanged from the hunter 3D models plan 2.0: normalized from renderer bounds to the hunter unit height, `Hunter3D.BodyScale = 1.0`.
- The old models for Kai, Bram (Toma), Lio, Jax, Yuna, Dex, Pip, Eira and Teo are removed from `Resources/Models`. Aya, Gunho, Haru, Ines, Narae, Rin, Sera and Suki keep their current models.

## Kai's rank models

Kai is one hunter with six models: kai-e, kai-d, kai-c, kai-b, kai-a, kai-s. `HunterModels.ModelId("kai")` picks the model for Kai's current rank (E to S by level: 10, 20, 30, 40, 50), falling back to kai-e. The game sets the rank hook at startup, so Kai changes model the next time a battle or screen builds him after a rank-up.

## Step 2: animator rules

The generated controller for each model:

- Idle loops, with a set of idle variants (Idle1 to 3, CombatIdle) that a small `HunterIdle` component picks at random every 7 to 14 s. Each hunter also starts its idle at a random point and a slightly different speed (0.88 to 1.12), so idles never run in sync.
- Only Idle, Walking and Running loop. Basic, Skill, Ultimate, Hit and Victory play once and return to Idle (0.2 s blend). Death holds.
- Root rotation is not baked into these clips, so the root never turns: a hunter that faces the enemy before a move faces it after. Hips yaw was measured on every clip; the two that spin (Skill2 about 644°, Skill3 about -421°) are never used for a slot, and Pip's Sword Judgment turns the body but the root doesn't, so it doesn't spin.
- Edit-mode tests check the importer (only Idle, Walking and Running loop) and the controller (every one-shot returns to Idle and none loop).

## Step 3: clip map

| Slot | Clip |
|---|---|
| Idle rotation | Idle, Idle1, Idle2, Idle3, CombatIdle |
| Walk / Run | Walking / Running |
| Hit / Death / Victory | HitReaction / Dead / Victory |

Skill slots (Basic, Skill, Ultimate), with hits timed to each clip's measured impact frame:

| Model | Basic | Skill | Ultimate |
|---|---|---|---|
| amara | Attack | SpellCast | TripleCombo |
| calla | Attack | ArcheryShot | TripleCombo |
| dex | Attack | SpellCast | WeaponCombo |
| eira | Attack | DoubleCombo | Frost Glaive Blizzard |
| jax | Attack | Skill1 | WeaponCombo |
| kai-e, kai-d, kai-c | Attack | DoubleCombo | ChargedGroundSlam |
| kai-b | Attack | WeaponCombo | ShieldPushLeft |
| kai-a | Attack | DoubleCombo | TripleCombo |
| kai-s | Attack | WeaponCombo | ChargedGroundSlam |
| lio | Attack | ArcheryShot | TripleCombo |
| lucien | Attack | CowboyQuickDrawShooting | WeaponCombo |
| mags | Attack | WeaponCombo | BasicJump |
| pip | Attack | DoubleCombo | Sword Judgment |
| teo | Attack | DoubleCombo | Charged Ground Slam |
| toma | Attack | HeavyHammerSwing | Charged Ground Slam |
| wren | Attack | DoubleCombo | ChargedGroundSlam |
| yuna | Attack | DoubleCombo | TripleCombo |

The ultimates Subarna named are used as named: Eira's Frost Glaive Blizzard, Pip's Sword Judgment, Teo and Toma's Charged Ground Slam. No model has a clip literally named Ultimate, so the others use their strongest one-shot combo.

## Step 4: weapons in hand

Every model was checked for a held weapon; all 19 have bare hands. So each hunter gets a weapon built in code from simple parts (`Hunter3D.Weapons`), sized to the hunter and tinted from the Moonlit palette, with glow only on the edge or charge:

- right hand: glaive, staff, katana, rail rifle, dagger, needles
- both hands: gauntlets, revolvers, climbing picks
- left hand: bow (with a quiver on the back), atomizer
- back: skateboard
- Kai keeps his chain blade builder.

These are simple shapes, not sculpted weapons. Sculpted weapon meshes can replace them later per weapon type.

## Step 5: jiggle and sway

The Meshy rig has no hair, chest or cloth bones, and adding bone chains in Blender would change the skinning of 19 models. Instead, a sway mask is painted into each mesh's vertex colours during slimming (red: chest, women only; green: hair; blue: skirt and loose cloth), from the distance to the body's bone capsules. The `Ranksurge/Hunter` shader moves those vertices a little in world space, driven by three damped springs in `HunterSway` that react to the chest, head and hips moving. Settings are subtle and capped (at most about 1 to 3% of body height).

- Chest sway: adult women only (amara, calla, eira, mags, wren, yuna). Pip, whose gender is left open and who is about 16, gets none.
- Men: hair and cloth only.

## Step 6: lighting

The gold wash came from the warm arena lights tinting the whole body plus a strong rim. The new `Ranksurge/Hunter` shader:

- a neutral white key light from the camera side, with soft wrap lighting
- arena point lights desaturated and capped, so they can't tint the outfit
- rim capped at 0.35
- base colour from the 2K texture, normal and gloss maps from the model's textures
- no body emission; glow stays on weapons and effects

## Checks before merge

- Local: `dotnet build ci/GameCheck` and `dotnet test ci/CoreTests`.
- CI: C# rules and compile check, Unity edit-mode tests (rig prefabs load with textures and controller, one-shots return to Idle and don't loop, skill hits land on time, Kai swaps model by rank, chest sway only for adult women), Test Results.
- Acceptance: a 30 s battle video and a roster screenshot, made by a capture job in CI.
- Merge only on Subarna's go, with a test checklist.

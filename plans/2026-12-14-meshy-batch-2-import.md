# Meshy batch 2 import

**Version 1.4** · history:

- 1.4 (2026-12-14): all four PRs merged (#88 to #90 on Subarna's go, #91 by Subarna). Subarna asked for CodeRabbit's findings to be fixed in one new PR. Of the three findings, the censer and the capture folder were fixed in #89; Gunho's permanent right-hand mace goes in the follow-up PR, because his spec (plans/hunters/doha.md) keeps the right hand empty outside his ultimate and his wired ultimate (ShieldPushLeft) is shield-only. #91 got no CodeRabbit review.
- 1.3 (2026-12-14): the merge review compared every model with its portrait and the batch 1 roster and found six more packs that hold another hunter's model with a new texture, which the byte check missed: Anselm, Mirelle, Nadia, Narae, Sera and Suki. Anselm was already merged in #89, so #90 takes him back out; Mirelle and Nadia leave #90; Narae, Sera and Suki leave #91 and keep their older models. See "Re-textured copies".
- 1.2 (2026-12-14): Subarna said to review the PRs and merge them if nothing critical turns up, and that Mirelle's Charm Whip is fine as a spin: it is now her ultimate (whip lands at 2.40 s of 2.97 s; the turn stays out of the pose, so she plays it facing the enemy). Review fixes: the new-hunter shots go to new-hunters/ so the Screens capture no longer wipes them, and the censer is an open cage so its ember shows.
- 1.1 (2026-12-14): all three PRs open (#89 A, #90 B, #91 C). Final clip map below. Eight Drive packs turned out to hold another hunter's model, so five batch 2 hunters are held back and three batch 1 models on main are flagged; see "Duplicate models". Slim threshold lowered to 61k so every model lands at 60k or less. The APK job skips pull requests by design and builds after each merge.
- 1.0 (2026-12-14): first version, from Subarna's batch 2 brief: the remaining 22 hunters, in three PRs, same pipeline and conventions as batch 1 (plans/2026-12-13-meshy-batch-1-import.md). Merge only on Subarna's go.

## What Subarna asked for

Import every remaining Meshy hunter so each hunter in the game has a 3D model, with the same pipeline, folder layout, naming, materials, prefab structure, animator rules, code-built weapons and chest sway rule as PR #85. Model import only: no battle logic, stats or balance changes, and nothing PR #85 set up is renamed or restructured. Haru, monsters and bosses are not touched. Each PR waits for Subarna's go after a check on device.

**Hunters (22):** anselm, aya, bao, brigid, coralie, corvin, diego, ezra, gunho, hollis, ines, juno, kofi, mirelle, nadia, narae, odette, rin, sera, silas, suki, tavita.

**Lucien replacement:** the brief also lists lucien-fixed. That swap is already done in PR #88 (batch 1 plan 2.2: 198k to 60k, burgundy and gold texture, same 11 clips), open and waiting for Subarna's go, so it is not repeated here. PR B carries 7 hunters instead of 8.

## PRs

| PR | Hunters |
|---|---|
| A | anselm, aya, bao, brigid, coralie, corvin, diego, ezra |
| B | gunho, hollis, ines, juno, kofi, mirelle, nadia (lucien-fixed: PR #88) |
| C | narae, odette, rin, sera, silas, suki, tavita |

Each PR builds on the one before (B on A, C on B) so the shared code files (HunterModels, weapons, tests) don't conflict. Merge in order A, B, C.

## Source files

Drive `ranksurge > model-parts`: `hunter-<name>.part-NN`, joined in order (`cat hunter-<name>.part-* > hunter-<name>.zip`) and unzipped. Only the animated FBX and its textures are used, as in batch 1.

## Pipeline per hunter (same as batch 1)

1. **Blender slim:** materials and images stripped from the FBX, clip names normalized (spaces and punctuation removed, so "Lightning Sword Sky Strike" becomes `LightningSwordSkyStrike`), meshes over 60k triangles decimated to 60k, 60 fps sources baked at every other frame, sway mask painted into vertex colours (red chest for adult women only, green hair, blue loose cloth).
2. **Textures:** base colour 2K JPG, normal 1K PNG, metallic-smoothness 1K PNG (metallic in R, smoothness in A).
3. **Files:** `unity/Assets/Ranksurge/Models/Hunters/<model>/<model>.fbx` plus `<model>-base.jpg`, `<model>-normal.png`, `<model>-metallic-smoothness.png`. `HunterModelSetup` makes the prefab at `Resources/Models/Hunters/<model>.prefab` with its `HunterRig`, as for batch 1.
4. **Model ids follow hunter ids.** The game's hunter ids for Narae and Gunho are `mina` and `doha`, so those two models are stored as `mina` and `doha` (the rig table is keyed by hunter id, as in batch 1). Everyone else's model id is their name.
5. **Older models retire.** Aya, Gunho (doha), Ines, Narae (mina), Rin, Sera and Suki have older three-clip models under `Resources/Models/<Name>/`. Each is removed and its entry leaves the older-model table in the PR that brings the new model. Haru keeps his older model and entry untouched.

## Animator rules (unchanged from batch 1)

- Only Idle, Walking and Running loop. Idle rotation: Idle1, Idle2, Idle3, CombatIdle where the model has them.
- Basic, Skill, Ultimate, Hit and Victory play once and blend back to Idle (0.2 s). Death holds.
- Root rotation is not baked, so a hunter facing the enemy before a move faces it after.
- Hips yaw is measured on every clip; any clip that turns the body more than 90° (Skill2 and Skill3 spins and the like) is never used for a slot.
- Hit timing: impact frame measured per clip (fastest hand or foot), as in batch 1.

## Clip map

Basic is Attack for everyone. Skill is the model's best non-spinning signature move (ArcheryShot for Bao, RifleCharge for Corvin, a combo otherwise). Ultimate is the named signature clip where the model has one (Sera's Lightning Sword Sky Strike, Mirelle's Charm Whip, and any other custom clip), otherwise the strongest one-shot combo. The final table, with measured impacts, goes in version 1.1 once every pack is inventoried.

## Weapons

Built in code from simple parts, on the hand sockets, like batch 1. Weapon shape comes from the hunter's GameData weapon, with two shape overrides from the brief (the GameData text stays the same, so nothing in stats or UI changes):

- Bao: bow (his model's skill is Archery Shot). GameData says rope dart.
- Corvin: rifle-shaped (his model has Rifle Charge). GameData says flask launcher.
- Tavita: large spiked wooden club (his model's hands are empty).
- Rin: twin daggers, one per hand.
- Others get a simple shape for their GameData weapon: censer, lance, foam cannon, harp, hook swords, boomerang, tower shield, sledgehammer, javelin, drones, whip, lantern, fans, scythe, sword, staff.

## Chest sway

Adult women only, chest only, subtle, same shader settings as batch 1: aya, brigid, coralie, ines, juno, mina (Narae), mirelle, nadia, odette, rin, sera, suki. Men (anselm, bao, corvin, diego, doha, ezra, hollis, kofi, silas, tavita) get hair and cloth only. Pip stays without chest sway.

## Roster

All 22 are already hunters in GameData with portraits, so registration means the rig entry, sway flag and weapon: they then load their 3D model in collection, hunter page and battle. The 2D portraits stay as card and collection art. After PR C, no hunter shows a 2D card in battle except Haru.

## Acceptance per PR

- CI green: C# rules and compile, Unity edit-mode tests, APK build.
- PR screenshots from the capture job: collection with the new hunters, and one battle shot with a new hunter mid-attack facing the enemy.
- PR table: hunter, triangles after slimming, texture size, animation clips wired.
- Not merged without Subarna's go.

## Clip map (final, v1.1)

Basic is Attack for everyone. Impact and length in seconds at 30 fps.

| Hunter | Idles | Skill | Ultimate |
|---|---|---|---|
| Anselm | Idle1–3, CombatIdle | DoubleCombo | WeaponCombo |
| Aya | Idle1–3, CombatIdle | DoubleCombo | TripleCombo (ReapingSwing turns 336°, left out) |
| Brigid | Idle1–3, CombatIdle | DoubleCombo | ChargedAxeChop |
| Coralie | Idle1–3, CombatIdle | SpellCast | TripleCombo |
| Corvin | Idle1–3, CombatIdle | RifleCharge | WeaponCombo |
| Diego | Idle1–3, CombatIdle | RightHandSwordSlash | TripleCombo |
| Gunho (doha) | Idle | WeaponCombo | ShieldPushLeft |
| Juno | Idle1–3, CombatIdle | SpellCast | TripleCombo |
| Kofi | Idle1–2, CombatIdle | DoubleCombo | FastLightning (SwordJudgment turns 286°, left out) |
| Mirelle | Idle1–2, CombatIdle | DoubleCombo | CharmWhipHeartUltimate (a spin by design, Subarna's call in v1.2; played facing the enemy) |
| Nadia | Idle1–2, CombatIdle | DoubleCombo | ChargedSpellCast |
| Narae (mina) | Idle1–2, CombatIdle | DoubleCombo | TripleCombo (EiraFrostGlaiveBlizzard turns 264°, left out) |
| Odette | Idle | SpellCast | WeaponCombo |
| Rin | Idle1–2, CombatIdle | DoubleCombo | FastLightning |
| Sera | Idle1–2, CombatIdle | DoubleCombo | LightningSwordSkyStrike (signature, turns 30°) |
| Suki | Idle1–2, CombatIdle | ChargedSpellCast | TripleCombo |
| Tavita | Idle1–2, CombatIdle | DoubleCombo | TripleCombo (HeavyHammerSwing ends turned 68°, left out) |

New weapon shapes: censer, lance, foam cannon, harp, rifle, hook swords, boomerang, tower shield, sledgehammer, drones, javelins, whip, lantern, twin daggers, fans, sword, scythe, war club.

## Duplicate models (found while building part C)

Eight Drive packs hold exactly the same model (byte-identical textures) as another hunter. Matched against the 2D portraits:

| Pack | Holds | Done |
|---|---|---|
| bao | Lio's model (files named hunter_lio) | Bao held back, stays a 2D card |
| ezra | Teo's model | Ezra held back, stays a 2D card |
| hollis | Bram's (toma) model | Hollis held back, stays a 2D card |
| ines | Odette's model | Ines held back, keeps her older model |
| silas | Kai's S-rank model | Silas held back, stays a 2D card |
| kofi | Kofi (correct) | Imported. Batch 1's Pip on main shows this same model |
| juno | Juno (correct) | Imported. Batch 1's Dex on main shows this same model |
| gunho | Gunho (correct) | Imported. Batch 1's Kai B rank on main shows this same model |

Needs new exports from Subarna: Bao, Ezra, Hollis, Ines, Silas, and Pip, Dex and Kai B (already on main). Each lands as its own small PR once the files are in Drive.

## Re-textured copies (found in the merge review, v1.3)

These packs hold another hunter's mesh with a different texture, so their files differ but the model does not. Found by comparing each model's preview with its portrait and with the batch 1 roster sheet.

| Pack | Holds | Done |
|---|---|---|
| anselm | Hollis's model (hi-vis vest, grey beard) | Merged in #89 by mistake, taken back out in #90; stays a 2D card |
| mirelle | Amara's model (curly brown hair, green and gold dress) | Held back from #90; stays a 2D card. Her Charm Whip ultimate timing is kept in a code comment for when her own model lands |
| nadia | Mags's model (blonde, yellow hoodie) | Held back from #90; stays a 2D card |
| narae | Most likely Eira's model (white hair, white robes) | Held back from #91; keeps her older model |
| sera | Yuna's model (black ponytail, red armour) | Held back from #91; keeps her older model |
| suki | Aya's model (same white and blue dress) | Held back from #91; keeps her older model |

Checked and correct: aya, brigid, coralie, corvin, diego, gunho, juno, kofi, odette, rin, tavita.

**Imported in batch 2 (11):** A: aya, brigid, coralie, corvin, diego. B: gunho, juno, kofi. C: odette, rin, tavita.

**Need new exports (14):** Anselm, Bao, Ezra, Hollis, Ines, Mirelle, Nadia, Narae, Sera, Silas, Suki, and Pip, Dex and Kai B from batch 1.

# Hunter 3D models

Version 2.2, 2026-12-13. History: 2.2 the Meshy import covers 19 models (18 hunters plus Kai's six rank models, which swap by rank) and replaces the old Kai, Toma, Lio, Jax, Yuna, Dex, Pip, Eira and Teo models; see [Meshy batch 1 import](2026-12-13-meshy-batch-1-import.md) 2.0; 2.1 Meshy batch 1 (bao, eira, calla, amara, pip, teo, toma, lio) gets its own import plan, [Meshy batch 1 import](2026-12-13-meshy-batch-1-import.md); the five existing models among them are replaced there, per Subarna; 2.0 device screenshot showed the 3D hunters about twice monster height and hiding the enemy row; the x1.85 boost is dropped, hunters now stand at the monsters' unit height (Hunter3D.BodyScale = 1.0), ally spacing unchanged at 2.4, names kept on one line (PR #57), per Subarna; 1.9 all 16 hunter models built, rigged and animated (PR #56), with the pipeline and clip map recorded below; 1.8 each hunter now has an approved creation record in plans/hunters/, and its sheet is generated from that record's Step 1 prompts; 1.7 animations matched to each hunter's skills, per Subarna; 1.6 roster plan approved by Subarna (sheets first, up to 1,200 credits, ~30K-triangle exports); 1.5 Kai perfection pass (weapon, hair, animations, glow) before other hunters, per Subarna; 1.4 first device screenshot: Kai faced the camera and rendered half card height; yaw removed, scale x1.85, hunter rim toned down; 1.3 PR #36 merged after CI passed; 1.2 Kai imported into Unity in PR #36, full Meshy record and next-hunter checklist added; 1.1 Kai download complete; 1.0 first version, written while the Kai model build is in progress so other agents do not duplicate or conflict with it.

## Goal

Replace the painted hunter cards with detailed 3D models in Unity, at Raid: Shadow Legends level of sculpted, textured, rigged detail. Kai is first; the other 16 hunters follow the same pipeline. Monsters keep their procedural models for now and move over later if the hunter pipeline proves out.

## Decisions already made

- Procedural primitive models (PR #36) were rejected on quality. Do not build on them; the socket/equipment design idea from that PR carries over, the meshes do not.
- Meshy and Tripo free tiers were both tested with Kai on 2026-12-11. Both generated detailed models; both block downloads on free. Verdict was Meshy, for A/T-pose generation, auto-rig plus animation library, and multi-view input.
- Subarna subscribed to Meshy Premium for one month on 2026-12-11 (sale price, more credits than Pro) to test the pipeline. Batch roster generation inside that month; credits reset monthly and do not roll over.
- Only Approved character assets from the Drive Rank Surge folder are used for generation. Draft assets stay internal.

## Architecture: modular, socket-based

- Each hunter is a base humanoid rig. Unique hunters get their own generated model and look; they do not share one reskinned body. Shared pieces are the rig standard, socket names, and animation clips, which retarget across humanoid rigs.
- Weapons, gear, and accessories are separate meshes attached to named sockets (weaponR/weaponL, head, chest, back, wristL/wristR, hipL/hipR) and swapped in Unity at runtime. Equipped items must show in battles. Adding a new weapon or accessory never means re-rendering the character.
- Characters and monsters vary in size and scale. Scale is set per character in Unity on the shared rig standard; socket naming stays identical so equip code works everywhere. Non-humanoid monsters get their own rigs with the same socket convention.
- Swaps happen in Unity, not in Meshy. Meshy creates and exports the base models and modular pieces; Unity mixes, scales, animates, and shows skills and styles.
- Rank-up visible upgrades (weapon glow, trim, accessories, auras, per the battle UI plan) ride on the same socket/material system.

## Pipeline per hunter

1. Multi-view image to 3D in Meshy from the approved character sheet (front, back, side/three-quarter), A-pose, high detail, PBR textures, private license.
2. Remesh to a riggable quad mesh (Kai: 100K quad) and auto-rig humanoid.
3. Animations from the Meshy library: idle, attack, hit reaction, death, run/walk. Clips retarget in Unity via the humanoid rig; Mixamo is the fallback source.
4. Download rigged FBX (Mixamo skeleton naming) and GLB. Import into Unity, replace the card in UnitView, Animator states wired to battle events (idle, attack, hit, death).
5. Signature weapon generated as its own mesh, socketed to the hand. Kai's chain blade: separate mesh plus physics chain (joint line) so it whips and settles; Surge Gold emission and particles timed to attack clips. Tether Storm ultimate gets hand-tuned chain animation.
6. Meshy API (Premium includes it) is the intended route for batch generation and asset downloads once the manual Kai pass proves the settings; UI is fine for one-offs.

## Status, 2026-12-11 evening

- Kai generated on Premium: multi-view, A-pose, 4K PBR, private, 35 credits. Matches the approved sheet (rust-red scarf, olive-grey open jacket, charcoal shirt, pouches, cargo trousers, strapped boots, dagger/chain). Hair rendered grey-brown, lighter than the dark charcoal spec; fix by retexture or regeneration if it still reads wrong in Unity lighting.
- Kai remeshed (99,763 faces quad) and auto-rigged (Mixamo skeleton). All animations added after retry: idle, attack, hit reaction, death, running, walking. Downloaded rigged FBX with all animations (116 MB zip) and rigged GLB (46 MB), 2026-12-11 evening. Meshy name: Rustborn Wanderer. Credits: 35 for generation, balance about 4,150 after (Meshy added credits during the session).
- Imported into Unity in PR #36 (updated in place, procedural model replaced) and merged to main 2026-12-11 (merge commit b7cc8b8) after C# compile, Unity edit-mode tests, and Android APK CI all passed: Resources/Models/Kai assets, Hunter3D loader with bone sockets, UnitView card swap, Attack/Hit/Death triggers, editor setup generating controller/material. Needs visual verification in editor/device (facing, scale, hair color) and a battle-scene profile.
- PR #36 merged; the procedural primitive Kai is gone from main.

## Open questions

- Final per-hunter poly budget for mobile once Kai is profiled in a battle scene.
- Whether monsters move to generated models in the same Premium month or stay procedural.

## How Kai was actually made (2026-12-11 record)

### Why not procedural primitives

The first Kai (PR #36, ~122 primitives mirroring Monster3D) was rejected by Subarna on sight: nowhere near Raid: Shadow Legends detail. Primitives cannot reach sculpted/textured/rigged quality. The socket/equipment design from that PR was kept; the meshes were thrown away. PR #36 was then updated in place with the real Meshy import instead of opening a new PR.

### Meshy vs Tripo: the free-tier test

Both were tested the same day with Kai's approved sheet crops (front, three-quarter, back), free tier only, no payment.

- **Tripo:** front very faithful, and the chain was actually present, wrapping the forearm with a gold clasp, which Meshy mostly lost. But the hand did not grip the blade (it read as sheathed at the hip), fingers were stubby and merged, arms hung tight to the torso with no A/T-pose option, multi-view was paid-only so the back was invented wrong (scarf became a hood with no tail), topology was dense irregular triangles, and export was blocked on free (private/commercial use is a paid benefit; the free model is public). 29,066 faces, PBR, 8K texture trial, 0 credits.
- **Meshy:** faithful hair/scarf/jacket/pouches/boots, plausible back, but chain blade read as a short dagger with barely visible chain, mitten hands, arms close to torso, hair lighter than spec. Multi-view and A/T-pose were paid-only, downloads blocked on free, CC BY 4.0 attribution license on free generations.
- **Verdict: Meshy.** Both cost about $20/month and both need paying to download anything. Meshy wins on what matters after generation: A/T-pose for clean rigging, auto-rig plus a large animation library, and multi-view so backs match the sheet instead of being invented. Tripo's one edge, the chain, is fixed by generating the chain blade as a separate weapon mesh and socketing it to the hand, which the equipment system wants anyway.

### Why Premium, and credit economics

Subarna subscribed himself to Meshy **Premium** for one month on 2026-12-11, on sale at about the Pro price ($20/month) with more credits than Pro. Pro is $20/month for 1,000 credits; Premium is normally $40/month for 3,000 credits, up to ~300 assets, more concurrent tasks and retries. A textured multi-view character generation cost **35 credits**, so even Pro's 1,000 credits covers roughly 28 characters; Premium's balance at Kai time was about 3,985 credits (about 4,150 after, Meshy added credits during the session). Downloads and animations are unlimited on paid plans and the license becomes private/commercial. Credits reset monthly and do not roll over, so the roster (17 hunters plus weapon/gear pieces, with re-rolls) should be batch-generated inside this month. Meshy Premium includes API access; once the manual settings below are proven, batch generation and downloads should go through the API instead of the UI. API keys stay in gitignored local config, never in code or commits.

### Exact Meshy settings that worked for Kai

- Image to 3D, **Multi-view ON**. Slots are Main/Top/Left/Back/Right/Bottom (no three-quarter slot): kai-front.jpg as Main, kai-back.jpg as Back, kai-threequarter.jpg as Right.
- **High Detail, Meshy 7.5-Flagship, Ultra 4K resolution, Texture ON at 4K** (Meshy 7 texture model; PBR maps: Base Color, Roughness, Metallic, Normal), **Pose ON: A-Pose**, **Private ON**, Image Enhancement ON.
- Cost shown: **35 credits**, about 4 minutes. Meshy named it "Rustborn Wanderer".
- Result matches the approved sheet: rust-red scarf, olive-grey open jacket over charcoal/grey shirt, belt pouches, dark cargo trousers, strapped boots, dagger/chain, A-pose. **Hair rendered grey-brown, lighter than the dark charcoal spec**; fix by retexture or regeneration if it still reads wrong in Unity lighting.
- Original mesh was over 300K faces, too heavy to rig directly: **remeshed free to 100K quad (99,763 faces, 98,820 vertices)**, then humanoid auto-rig on the **Mixamo skeleton** template (height 1.90). Remesh/rig/animation/download steps showed no credit cost.
- Animations added from the Meshy library: **Idle, Attack, Hit Reaction, Dead, Running, Walking**. First attempts at Attack/Dead/Running/Walking failed repeatedly with a retarget worker timeout (60s) and the first FBX download hung; retrying later succeeded for all clips. Learning: retarget timeouts are transient, retry before changing settings, and download rigged FBX with idle only first if the all-animations export stalls.
- Downloads: rigged FBX with all animations, single file, with skin, 60 FPS (116 MB zip: 44 MB animated FBX, 43 MB character FBX, 17 MB base color PNG, 15 MB normal, roughness, metallic, all 4K) and rigged GLB with all animations (46 MB). Only the animated FBX is committed; the character FBX and GLB are duplicates for this pipeline.

### Unity import decisions (PR #36 update)

- Assets live in `unity/Assets/Resources/Models/Kai/` and load with Resources.Load, matching how painted art loads. The repo carries scripts and art, not .meta files or generated assets, so `KaiModelSetup` (editor) configures importers (humanoid avatar from this model, looping Idle/Running/Walking, normal-map and linear metallic texture types, 2K cap) and generates the AnimatorController (Idle default; Attack/Hit/Death/Run/Walk triggers, one-shots return to Idle, Death holds) and a URP Lit material (base, normal, metallic-smoothness) on first editor open and from ProjectSetup.Apply before CI builds.
- **Texture downscale:** 4K maps are wasted at battle scale on a phone. Base color 2048 JPEG (17 MB to 0.85 MB), normal 1024 PNG (15 MB to 1.4 MB), roughness+metallic combined into one 1024 metallic-smoothness map for URP (R=metallic, A=1-roughness, 0.65 MB). Total committed textures about 2.9 MB. The FBX itself is 44 MB (100K quad mesh plus six 60 FPS clips) and is committed as-is because git LFS is not configured in this repo; that size is flagged in the PR. If more hunters land at this size, set up LFS (with lfs checkout in CI) or decimate before the roster batch.
- Runtime lighting uses the arena shader with the base texture, like the monsters, so hit flash, rim light, fog and dissolve behave identically; the URP Lit material exists for editor/preview use. Normal/roughness/metallic detail therefore does not show in battle yet; extending the arena shader with a normal map is a later polish step.
- Scale is normalized at runtime from renderer bounds to the unit height (3.3 world units for hunters), feet on the ground, so Meshy export units do not matter. Facing learning from the first device screenshot (2026-12-11): PR #36 yawed the model 180 degrees inside Hunter3D assuming Mixamo +Z needed flipping to arena -Z, but UnitView already turns the root away from the camera (LookRotation camera-to-unit), so the extra yaw made Kai face the user in idle and mid-attack. Fix: no inner yaw; Mixamo +Z plus the root turn faces the enemies. Monsters are built facing -Z so the same root turn faces them at the camera - do not copy the monster convention to hunters. Same screenshot: at plain unit height (3.3) Kai rendered about half the height of adjacent bust-portrait cards, so Hunter3D scales the full-body model x1.85, and the gold arena rim washed the texture out, so hunter rim is capped at 45% of monster rim. Foot placement and final scale still need a visual check on device.
- Sockets (weaponR/weaponL, wristR/wristL, head, chest, back, hipR/hipL) are created at runtime as Transforms parented to the Mixamo bones (RightHand, LeftHand, RightForeArm, LeftForeArm, Head, Spine2, RightUpLeg, LeftUpLeg), falling back to the model root if a bone is missing. Equipped weapons/gear will be separate meshes parented to these sockets and swapped in Unity; nothing is fused into the body.
- The Unity Animation module was not in Packages/manifest.json (the game had no Animator before); `com.unity.modules.animation` is now enabled, without it Hunter3D does not compile in Unity even though the dotnet compile check passes.
- Battle wiring: UnitView swaps Kai's card for the model in 3D mode (other hunters keep cards), Tick speeds the Animator while acting, BattleScreen triggers Attack when the unit acts, Hit on damage, Death on death (dissolve still plays over it).

### Checklist for the next 16 hunters

1. Use only Approved sheet assets from Drive; crop front/back/three-quarter the same way.
2. Meshy multi-view: Main=front, Back=back, Right=three-quarter. High Detail, Meshy 7.5-Flagship, Ultra 4K, Texture 4K PBR, A-Pose, Private, Image Enhancement. Expect ~35 credits and ~4 minutes each.
3. Inspect front/three-quarter/back against the sheet before rigging; re-roll early if hair color, weapon, or silhouette is wrong (4 free retries per task on paid plans).
4. Remesh to ~100K quad, auto-rig Mixamo humanoid, add Idle/Attack/Hit Reaction/Dead/Running/Walking; retry retarget timeouts rather than changing settings.
5. Download rigged FBX, all animations, single file, with skin, 60 FPS. Skip the character-only FBX and GLB unless a tool needs them.
6. Downscale textures the same way (base 2K JPEG, normal 1K, combined metallic-smoothness 1K) into Resources/Models/<Hunter>/, generalize KaiModelSetup/Hunter3D per hunter id, keep socket names identical.
7. Generate signature weapons as separate meshes for the hand sockets; do not rely on the weapon baked into the character generation (Kai's chain blade is weak in the mesh and will be replaced by a socketed piece).
8. Batch inside the Premium month; switch to the Meshy API for generation/download once two or three hunters prove the settings, keys in gitignored config only.
9. Decide LFS vs decimation before committing 16 more ~44 MB FBX files, and profile one battle scene for the real poly budget (100K faces per hunter may need a lower remesh target for full teams).

## Kai perfection pass (2026-12-11, feat/kai-perfect)

Subarna's call: Kai perfected before the other 16 hunters, all of weapon, hair, animations, glow.

- **Weapon:** socketed chain blade built procedurally in Hunter3D on weaponR (Meshy weapon mesh still the long-term piece; procedural now so the socket, scale compensation, and animation are proven): heavy single-edged cleaver with clipped tip, glowing Surge Gold edge and runes, guard, grip, swivel pommel, 14-link chain looping toward the forearm. Chain links unspool outward on attack (further on ultimate) and recall; rune emission pulses with energy and stays dim in idle. Dimensions authored in world units with bone/model scale cancelled, so gear swaps keep size at any character scale. Surge wrist wraps (glowing bands) on both forearm sockets. Weapon/gear renderers take the same flash/rim/dissolve property block as the body.
- **Hair:** base texture edited in place: neutral grey-brown hair-island pixels (atlas region around the head UVs, saturation/value gated so skin, scarf, and jacket are untouched) darkened to dark charcoal keeping strand variation. Amber fringe tint was tried and dropped: sparse tinting dotted the atlas background islands next to the face; fringe needs a proper retexture or regeneration, noted for the Meshy weapon/retexture session.
- **Animations:** Animator state speeds tuned in KaiModelSetup (Attack 1.15, Hit 1.3, Death 0.9, Run 1.1), attack/hit transitions 0.04s, one-shots return to Idle at 85% exit, loop states return after one loop. Ultimate now triggers PlayUltimate (attack clip + full chain unspool) instead of plain attack. Tether Storm gains a true 360-degree chain vortex: two counter-rotating horizontal Surge Gold chain rings around Kai on top of the enemy-lashing lines.
- **Glow:** Surge Gold #F5B83D emission only on weapon edge/runes/chain links/wrist wraps, idle-dim (about 0.45) rising with energy/attack; body rim stays capped at 45% from the facing fix, so idle is not washed gold.
- **Still needs Subarna's eyes on device:** weapon grip orientation in the hand (authored along hand-bone +Y, unverified without editor), chain loop placement vs forearm, wrist wrap position, hair darkness in arena light, attack clip sync with impact, Tether Storm ring size.

## Roster plan (v1.6, approved by Subarna 2026-12-12)

The other 16 hunters (toma, lio, jax, mina, doha, aya, yuna, sera, haru, rin, ines, dex, pip, eira, teo, suki) follow this route through the Meshy CLI (meshy-3d-agent plugin, browser sign-in, no API key):

1. **Sheet first:** only Kai has an approved character sheet, so each hunter gets a front/side/back A-pose sheet made with Meshy image-to-image in Kai's sheet style from its `look` text in GameData (Sera, Narae and Gunho start from their painted cut-ins). Subarna approves each sheet before its 3D model is made, which keeps the "approved assets only" rule.
2. **3D:** multi-image to 3D from the approved sheet, 2K PBR textures; remesh to about 30,000 triangles; auto-rig humanoid (Mixamo naming, walk/run included); Idle, Attack, Hit Reaction and Dead from the library.
3. **Size:** rigged FBX at 30 FPS, textures downscaled like Kai (base 2K JPEG, normal 1K, metallic-smoothness 1K), aiming under about 10 MB per hunter instead of Kai's 44 MB, which settles the LFS-or-decimate question for now: decimate.
4. **Cost:** about 61 credits per hunter (sheet 9, model 30, remesh 5, rig 5, four clips 12) from Meshy's API price list read 2026-12-12, about 980 in all; Subarna approved spending up to 1,200 including re-rolls.
5. **Blocker as of 2026-12-12 04:30 UTC:** the agent workspace cannot reach api.meshy.ai, www.meshy.ai or assets.meshy.ai; Subarna allows them in Claude's network settings.

## Skill-matched animations (v1.7, Subarna 2026-12-12)

Subarna asked for animations that match each hunter's attacks and abilities, not one shared attack clip.

- Every hunter gets three action clips from the Meshy library, one per skill slot (Basic, Skill, Ultimate), chosen for the weapon and the move: e.g. Lio draws and looses for Arrow and fires a skyward volley for Thunder Rain; Jax casts with the staff; Aya thrusts the lance; Yuna does a draw cut and a wide arc; Gunho bashes and braces the shield; healers (Narae, Suki) cast and bless; gauntlet fighters (Bram, Teo) punch and slam the ground. Plus Idle, Hit Reaction and Dead; walk/run come with the rig.
- Where the library has no exact move (rail rifle, glaive spin), the closest clip is used and the skill effects carry the rest.
- Kai gets the same treatment: a Basic and a Skill clip added beside his current attack/ultimate.
- In Unity the battle plays the clip for the slot being used, and hits, damage numbers and skill effects are timed to the clip's impact moment instead of a fixed delay.
- Cost: six library actions per hunter (3 credits each), about 67 credits per hunter, about 1,080 in all with Kai's extra clips, inside the approved 1,200.

## Creation records (1.8)

Every hunter has an approved creation record in [plans/hunters/](hunters/README.md), in the format of Kai's. Sheets are made from each record's Step 1 prompts (concept plus refinement, merged into one image-to-image call with Kai's approved sheet and the hunter's portrait as references), and the 3D clips follow each record's section 4.

## Roster build (1.9)

All 16 hunters were built on 2026-12-12 and imported in PR #56. What was done, so a re-roll or a new hunter can follow it:

1. **Sheet:** Meshy image-to-image (nano-banana-pro, 16:9, 9 credits), with Kai's approved sheet and the hunter's portrait as references and the record's Step 1 prompts as text. All 16 sheets are in [hunters/sheets/](hunters/sheets/).
2. **Model:** front, three-quarter and back views cropped from the sheet into one multi-image-to-3d call (30 credits): remesh to 30,000 triangles in the same call, A-pose, automatic symmetry, 2K PBR textures.
3. **Rig:** auto-rig at the hunter's height in meters (5 credits). Meshy's skeleton has 24 bones and no fingers.
4. **Clips:** six library actions per hunter at 3 credits each, downloaded armature-only (extract_armature, about 0.2 MB each instead of 11.7 MB with skin).
5. **Merge (Blender 4.2 as a Python module):** armature-only clips carry their own rest pose (a crouched first frame), so their channels can't be copied across as they are. Each clip is retargeted by matching every bone's armature-space pose frame by frame, which matches the source exactly. Bones are renamed to Mixamo names (Meshy's Spine02, Spine01, Spine become Spine, Spine1, Spine2), so Kai's sockets and Unity's humanoid mapping work unchanged. Exported as one FBX at 30 fps with no embedded textures: 2.5 to 3.2 MB per hunter, compared with Kai's 44 MB. Textures are written like Kai's.
6. **Timing:** each action clip's impact time is the frame where a hand or foot moves fastest. `HunterModels` stores it, and the controller speeds a long clip up to 1.6x and skips its wind-up, so every hit lands about 0.5 s after the skill starts. BattleScreen waits for that before effects and damage.

Clip map (Meshy library action ids; every hunter also has Idle 0, Hit Reaction 178 and Dead 8):

| Hunter | Basic | Skill | Ultimate |
|---|---|---|---|
| Bram (toma) | 192 Right Jab | 88 Chest Pound Taunt | 457 Jumping Punch (464 Leap and Punch was retired by Meshy) |
| Lio | 224 Archery Shot | 222 Draw and Shoot from Back | 226 Archery Shot 2 |
| Jax | 129 Mage Spell Cast | 125 Charged Spell Cast | 127 Charged Ground Slam |
| Narae (mina) | 130 Mage Spell Cast 1 | 131 Mage Spell Cast 2 | 126 Charged Spell Cast 1 |
| Gunho (doha) | 220 Shield Push Left | 138 Block 1 | 382 Jump and Slam Back Down |
| Aya | 240 Thrust Slash | 221 Charged Upward Slash | 127 Charged Ground Slam |
| Yuna | 97 Left Slash | 242 Charged Slash | 105 Triple Combo Attack |
| Sera | 219 Right Hand Sword Slash | 102 Sword Judgment | 86 Basic Jump |
| Haru | 237 Charged Axe Chop | 238 Axe Spin Attack | 382 Jump and Slam Back Down |
| Rin | 92 Double Combo Attack | 384 Quick Step and Spin Dodge | 91 Double Blade Spin |
| Ines | 132 Mage Spell Cast 3 | 133 Mage Spell Cast 4 | 126 Charged Spell Cast 1 |
| Dex | 104 Side Shot | 236 Draw and Shoot Left | 234 Walk Forward While Shooting |
| Pip | 240 Thrust Slash | 93 Dodge and Counter | 397 360 Power Spin Jump |
| Eira | 99 Reaping Swing | 238 Axe Spin Attack | 125 Charged Spell Cast |
| Teo | 128 Heavy Hammer Swing | 255 Angry Ground Stomp | 382 Jump and Slam Back Down |
| Suki | 134 Mage Spell Cast 5 | 303 Cheer with Both Hands | 298 Cheer with Both Hands Up |

Cost: 995 credits in all (sheets 144, models 480, rigs 80, clips about 290), inside the 1,200 approved. Kai's extra Basic and Skill clips are still to do: his model was made in Meshy's web app, so it has no API rig task to animate from.

Open items:
- Weapons: Jax, Aya, Haru, Lio and Yuna kept their weapon in the mesh, and it bends a little with the hand in big swings. Narae, Gunho, Sera, Ines, Dex, Suki, Eira and Pip lost theirs. All of them should get separate socketed weapon meshes, as planned for Kai.
- Size: the 16 hunters add about 95 MB of art without git LFS.
- Needs eyes on device: facing and scale for each hunter, whether hits line up with impacts, and Eira's and Ines's cast poses.


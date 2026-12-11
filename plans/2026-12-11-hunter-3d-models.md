# Hunter 3D models

Version 1.1, 2026-12-11. History: 1.1 Kai download complete; 1.0 first version, written while the Kai model build is in progress so other agents do not duplicate or conflict with it.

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
- Nothing imported into Unity yet. Next: import FBX, UnitView card swap, Animator wiring to battle events, weapon socketing, profile in a battle scene.
- PR #36 (procedural Kai) stays unmerged and superseded by this plan.

## Open questions

- Final per-hunter poly budget for mobile once Kai is profiled in a battle scene.
- Whether monsters move to generated models in the same Premium month or stay procedural.
- Hair color correction route for Kai.

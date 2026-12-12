# Ranksurge decisions

- 2026-12-11: Result panel layout is content-sized with capped loot ("+N more") after the first-clear screenshot showed loot clipped behind the buttons and battle HUD bleeding through. See the [battle UI plan](2026-12-11-battle-ui-hometown-story-looks.md).

- 2026-12-11: Dev signing key rotated after the repo went public: the old committed keystore and its password are compromised forever and must never sign a release. The new dev key lives only in repository secrets (ANDROID_KEYSTORE_BASE64 and friends) and signs CI builds via game-ci inputs; keystores are gitignored. First build on the new key needs a reinstall. See the [signing key rotation plan](2026-12-11-signing-key-rotation.md).
One line per decision, newest first. Each decision is committed straight to main as its own docs commit.

- 2026-12-11: Kai is perfected before the other hunters (weapon, hair, animations, glow). Chain blade is a socketed procedural piece for now, hair darkened in the texture, amber fringe deferred to a retexture, Tether Storm gets a 360 chain vortex. See the [hunter 3D models plan](2026-12-11-hunter-3d-models.md).- 2026-12-11: Gear expansion items 1-4 land in PR #42; type infusion (5) and duo resonance (6) remain. Chain set fires on basics/skills only, Howl scales existing push by 20%, guaranteed forged piece pays out once per boss including pre-update clears. See the [gear expansion plan](2026-12-11-gear-expansion.md).
- 2026-12-11: CI builds get faster: no Android APK build on PRs (main and manual dispatch only, PRs keep C# checks and edit-mode tests), Library cache keys hash Packages/ProjectSettings instead of all Assets, and the Gradle cache key is stable instead of per-run. Mono test builds, IL2CPP codegen/stripping changes, and bigger runners are documented tradeoffs, not applied. See the [fast CI builds plan](2026-12-11-fast-ci-builds.md).- 2026-12-11: Kai's Meshy model is imported under Resources/Models/Kai with 2K/1K downscaled textures; the 44 MB FBX is committed as-is since git LFS is not configured, flagged in PR #36. Decide LFS or decimation before the other 16 hunters. Full Meshy record and checklist in the [hunter 3D models plan](2026-12-11-hunter-3d-models.md).
- 2026-12-11: Story voices move to their own task ("Make the Ranksurge story voices"), since this workspace still can't reach huggingface.co. The game task leaves the voice slots to it.
- 2026-12-11: Echo ranks 1 to 5 cost 10, 20, 35 and 50 Echo shards. Shards come from beating the Echo's boss again (5) and the Shard Shop (5 for 60 shards). Each rank adds 7% stats and level cap room; rank 5 adds a 20% stronger ultimate.
- 2026-12-11: Hunter star looks are built first as layers around the body (aura, rune circle, sparks, halo, wings), and Kai's rank uses the same steps. Weapon edges, trim and accessories wait for the 3D models.
- 2026-12-11: Hunter 3D models come from Meshy (Premium, one test month subscribed by Subarna), multi-view A-pose, auto-rigged, modular weapons/gear socketed and swapped in Unity so equipped items show in battles. Procedural primitive models (PR #36) rejected and superseded. See the [hunter 3D models plan](2026-12-11-hunter-3d-models.md).
- 2026-12-11: Story voices use free open voices (Piper), made by me once huggingface.co is allowed in the workspace. Until then the scenes play with subtitles.
- 2026-12-11: Docs-only commits (plans and other Markdown) never start an APK build. Only game code and assets do.
- 2026-12-11: Every plan lives in `plans/`, and every decision gets its own docs commit pushed straight to main.
- 2026-12-11: All six gear ideas are approved (Echo-forged gear, gear that grows, duo resonance, skill-changing sets, type infusion, more slots plus a Relic). Built after the story scenes and stage arenas. See the [gear expansion plan](2026-12-11-gear-expansion.md).
- 2026-12-11: Every stage in a district gets its own arena, and each district's last stage is a full boss lair.
- 2026-12-11: The prologue and cutscenes get voices and audio. Free voice tools first; any paid voice service or voice actors need Subarna's yes.
- 2026-12-11: The Season 1 story outline is approved for now (Subarna will review it further), with an opening prologue and animated scenes between districts.
- 2026-12-11: The city is called Kaelport everywhere, matching the game's existing title screen and map.
- 2026-12-11: The home screen becomes the Lantern House hometown hub instead of the breach map.
- 2026-12-11: Bosses get their own gear and a boss bar, and say when their Echo can be bound. Echoes get ranks with new looks.
- 2026-12-11: Hunters gain visible upgrades (weapon glow, trim, accessories, auras) as they earn stars.
- 2026-12-11: The backend is Unity Gaming Services, starting with cloud save. Creating the Unity Cloud project is Subarna's step.
- 2026-12-11: Unity is the only client; the Phaser web client was the first proof of concept and is archived.

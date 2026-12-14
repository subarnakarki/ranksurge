# Ranksurge plans

Every plan for the game lives here, newest first, and [DECISIONS.md](DECISIONS.md) logs each decision. A new plan gets its own file named `YYYY-MM-DD-topic.md`, and a plan that changes is edited in place so the file always matches what is being built.

| Plan | What it covers | Status |
|---|---|---|
| [Battle animation polish](2026-12-14-animation-polish.md) | Bigger hunters and a closer camera, every idle out of step, wind-up, hit-stop, lunge and swing trails, a facing audit of every clip, no foot sliding, and hit, death and victory clips that show | 1.0: planned; PR next, merged on Subarna's go |
| [Meshy batch 1 import](2026-12-13-meshy-batch-1-import.md) | Importing 19 finished, animated Meshy models (18 hunters plus Kai's six rank models): humanoid import at Kai's scale, one-shot attack clips that return to Idle and never spin, the full clip map, a code-built weapon in every hand, shader sway and the neutral lighting fix | 2.1: merged by Subarna in PR #85; Lucien's texture still to fix |
| [Home screen redesign](2026-12-13-home-screen-redesign.md) | Full review of the Lantern House home screen and three concepts (Hero Square, Kaelport Promenade, Lantern Plaza diorama) with phone mockups: 3D team, a camera the player moves, more detail and a new UI kit | 1.12: Moonlit Glass on every screen, a new S-rank Kai app icon and the Hero Square home; all five builds merged with the current assets, swappable when the new map and character art arrives |
| [Art pass](2026-12-13-art-pass.md) | Painted art for every hunter, Kai's rank cards, creatures, bosses, boss cut-ins, Veyra and the district backdrops; style, licensing, the import tool and the Drive-to-game file names | 1.5: all 68 Drive paintings replace the old art and 20 new hunters join ([new hunter specs](hunters/new-hunters.md)), PR #79 |
| [Economy simulator](2026-12-13-economy-simulator.md) | Plays a typical free player day by day with the real rules code and reports crystals, materials, ten-pulls a week, days to each district and days to finish the 28-battle story; runs in CI with guardrails | 1.0: to do (not started) |
| [Summon results page](2026-12-13-summon-results.md) | Bigger summon result cards with the full portrait, tap to show all 10 at once, and a details sheet with stats, abilities and story when a summoned hunter is tapped | 1.1: built (PR #77) |
| [Balance and monetization](2026-12-12-balance-and-monetization.md) | Limits on Repeat on Auto and replays (energy recommended, replay crystals cut), crystal refills, a monthly pass, rewarded ads and shards, expeditions, extra Ladder tickets, daily gates and deals, and an economy simulator first | 1.2: energy, refills, Shard Shop tonic, extra Ladder tickets and expeditions built; monthly pass built but off; economy simulator next |
| [Stash crash fix and the work queue](2026-12-12-stash-fix-and-queue.md) | Why Auto-equip best freezes with a huge stash and how to fix it, a stash limit with auto-salvage by rarity and slot, and the state of the build label, cutscene titles, narration voices and skins | Items 1 and 2 built (PRs #70, #71); narration waits on Subarna's pick |
| [Skins and shop](2026-12-12-skins-and-shop.md) | Cosmetic-only skins bought directly with crystals (Palette, Outfit, Signature tiers), crystal packs on Google Play with suggested prices, the Wardrobe preview and looks picker, and server checks of every purchase | Step 1 built (PR #67): Wardrobe, preview, looks picker and one test skin; prices, Season 1 hunters and paid packs wait on Subarna |
| [Release readiness](2026-12-12-release-readiness.md) | Everything still needed to ship on Google Play: accounts and cloud save, server-side currencies, payments, analytics and crashes, release build, privacy policy, Play Console, closed test; backend stays Unity Gaming Services | Waiting on Subarna's setup and a pick |
| [Improvement plan](2026-12-12-improvement-plan.md) | Review of the whole game with a top 5 (economy simulator, repeat runs, performance and size, Play Store readiness, Gate Tower) and smaller ideas by area | Top 5 quality of life and the Auto focus target built (PRs #61 to #66) |
| [Custom icons](2026-12-12-custom-icons.md) | Distinct icon per skill/nav/gear/currency/status/set/system; standing rule: new UI things ship with a custom icon in the same PR | Applied in custom-icons PR |
| [Signing key rotation](2026-12-11-signing-key-rotation.md) | Old dev key compromised by going public, new dev key in repo secrets only, reinstall once | Rotated; workflow inputs pending |
| [Fast CI builds](2026-12-11-fast-ci-builds.md) | No APK build on PRs, Library and Gradle cache keys fixed, Mono/IL2CPP and runner tradeoffs | Merged (PRs #43/#45): no APK on PRs, caches fixed |
| [Hunter 3D models](2026-12-11-hunter-3d-models.md) | Detailed Meshy-generated hunter models replacing cards, modular socketed weapons/gear swapped in Unity, Kai first | In progress: Kai merged (PR #36); facing/scale fix from first device screenshot, Kai perfection next |
| [Gear expansion](2026-12-11-gear-expansion.md) | Six new gear systems: Echo-forged gear, gear that grows, duo resonance, skill-changing sets, type infusion, more slots and a Relic | Items 1-4 merged (PR #42); type infusion and duo resonance remain |
| [Battle UI, hometown, story and looks](2026-12-11-battle-ui-hometown-story-looks.md) | Battle bars and unit sheets, gear stat detail, the Lantern House hub, the Season 1 story, cutscenes and voices, per-stage arenas, hunter, boss and Echo looks | In progress |
| [Feature roadmap](2026-12-11-feature-roadmap.md) | What the game has, and the six new features suggested after the review | Waiting on a pick for the Gate Tower |
| [Backend](2026-12-11-backend.md) | Unity Gaming Services: cloud save, server-run economy, purchases | Phase 1 merged |
| [MVP](2026-12-11-mvp.md) | The first playable Unity build, then missions, music, settings, icon and arena | Done |

## How plans are kept

- **Source of truth:** this folder. If a plan here and a chat or doc disagree, this folder wins, and the other copy gets updated.
- **Versions:** each plan starts with its version and a short history, newest first. A small change bumps the minor number (1.2 to 1.3); a rewrite bumps the major number (1.x to 2.0). Git history keeps every earlier version.
- **Decisions:** each decision gets a dated line in [DECISIONS.md](DECISIONS.md), and any plan it changes gets a new version, in one docs commit pushed straight to main, separate from code changes.
- **Builds:** docs-only commits don't start an APK build. The Unity build runs only when game code or assets under `unity/` change.
- **New plans:** a new file named `YYYY-MM-DD-topic.md`, added to the table above in the same commit.

- **Card framing:** every hunter's round portrait follows the framing rule in [art/style.md](art/style.md) (eyes 35% from the top, same head size for all), cut with `tools/art/frame_rounds.py`.
- **Art style:** every image prompt (hunters, monsters, bosses, cut-ins, portraits, backdrops, and every new hunter spec) is the subject, then the Rank Surge art style block word for word, then the Drive save line. See [art/style.md](art/style.md).
- **Icons:** anything new that shows in UI (ability, gear, currency, status, set, system, district, nav) ships with its own custom icon in the same PR, generated via `tools/icons/make_icons.py` and wired through `Icons.cs`. No shared shapes or letter badges. See the [custom icons plan](2026-12-12-custom-icons.md).

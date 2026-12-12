# Ranksurge improvement plan

**Version 1.0** · history:

- 1.0 (2026-12-12): first version. Subarna asked for a review of what else can be improved before picking what to build next. Nothing here is built yet.

## How this was reviewed

I read the current main (code, plans and decisions) across onboarding, the core loop, battle feel, progression and economy, UI, content, performance and launch readiness. This is a code and plan review, not a device playtest, so anything about how it *feels* should be checked on a phone. Hunter model scale and the battle camera are being fixed in the hunter models task and are left out here.

**Effort:** S is a small PR, M is one focused feature, L is several PRs.

## Top 5 to do next

| # | Improvement | Why now | Impact | Effort |
|---|---|---|---|---|
| 1 | **Economy and drop playtest, with a simulator** | Six gear systems landed in two days without the planned drop and power playtest. A Core simulator that plays N days of a typical player (breaches, bosses, missions, login) would show where gold, cores, Evolve stones, skill books and shards run short or pile up, and would gate future balance changes in CI like the earlier balance pass did. | High | M |
| 2 | **Repeat runs on cleared breaches** | Every new gear system needs farming, and today each run is set up by hand. A "Repeat ×3 / ×5 / ×10" button on a cleared breach that chains auto battles and shows one combined loot screen is the single biggest quality-of-life win for the loop. It was half of roadmap item 5 and never built. | High | M |
| 3 | **Performance and size pass** | The APK is now 135 MB and the Resources folder is about 170 MB with 17 rigged hunters. Measure frame rate and memory on a low-end phone, then trim: texture compression and size limits per model, loading models on demand instead of all through Resources, and LOD or simpler shaders where the arena is busy. | High | M |
| 4 | **Play Store readiness** | The build is a dev-signed APK. Google Play needs an app bundle (AAB), a separate release key kept out of the repo, an increasing version code per build, a privacy policy, a content rating and store listing assets. Crash reporting (none today) should go in before anyone outside plays. | High (blocks launch) | M |
| 5 | **Gate Tower** | After 28 breaches and the AI arena there is little to aim for. An endless tower of fixed enemy teams with rising rewards and a weekly reset gives the gear systems a purpose. It has been waiting for a go-ahead since the feature roadmap. | High | L |

## Everything else, by area

### Onboarding
- **"What next" prompt on the Lantern House (S):** one line under the big button that names the next useful thing (a hunter to level, gear to equip, a mission to claim), driven by the same save checks as the tips.
- **Red dots everywhere it matters (S):** extend the existing unseen markers to new gear, claimable missions, an affordable enhance and an unspent core.

### Core loop and progression
- **Hunter bonds (M):** roadmap item 3. Bond levels from fighting together, short personal scenes, and a team bonus.
- **Salvage and lock for gear (S):** check bulk salvage and a lock toggle exist and are easy to reach once repeat runs fill the bag.
- **Daily first-clear bonus per district (S):** a reason to revisit older districts.

### Battle feel and readability
- **3x speed and skip for cleared stages (S):** 2x is the current top speed.
- **Clear turn order preview (S):** show where a push or pull moves each unit before the skill is confirmed.
- **Type advantage hints (S):** a small arrow on enemies the selected hunter is strong or weak against.

### Economy and monetization
- **Server-run economy and purchases (L):** phases 2 and 3 of the backend plan. Needed before any real money, after the economy playtest settles the numbers.
- **Limited banners and events (L):** roadmap item 2, after the backend.

### UI polish
- **Consistent screen transitions and button feedback (S):** a shared fade and press animation across all screens.
- **Text size setting and colour-safe type markers (S):** Ember, Frost and Storm rely on colour; add their icons wherever a type shows.

### Content
- **More stages per district or a hard mode (M):** replaying all 28 breaches at higher levels with better drops is cheap content.
- **Real player arena (L):** roadmap item 6, after accounts are on the server.

### Save safety
- **Recover a save that couldn't be read (S):** when a save fails to load, the game keeps a copy and starts fresh. A Settings row could offer to try restoring that copy, so a bad update never costs progress.

## Suggested order

1. Economy playtest and simulator, so the next features are balanced from the start.
2. Repeat runs, then the performance and size pass, in either order.
3. Play Store readiness in parallel with the above, since most of it is setup rather than game code.
4. Gate Tower once farming and balance are in place.

Waiting on Subarna's pick of what to start.

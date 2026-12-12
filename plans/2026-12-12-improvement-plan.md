# Ranksurge improvement plan

**Version 1.8** · history:

- 1.8 (2026-12-12): red dots and the next-step line built (PR #66); all six picked items are built.
- 1.7 (2026-12-12): repeat runs built (PR #65).
- 1.6 (2026-12-12): gear lock and bulk salvage built (PR #64).
- 1.5 (2026-12-12): 3x speed and Skip built (PR #63).
- 1.4 (2026-12-12): save backup code built (PR #62).
- 1.3 (2026-12-12): focus target on Auto merged (PR #61).
- 1.2 (2026-12-12): Subarna picked all five quality-of-life items from review 2, plus a focus target that works on Auto (mark an enemy, Auto hunters go for it until it falls or the mark is cleared). Building now.
- 1.1 (2026-12-12): second review, after Subarna asked for more quality-of-life ideas and new features. Adds a status check of 1.0, a quality-of-life top 5 and a new-features top 5. Nothing here is built yet.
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

## Review 2 (version 1.1)

Subarna asked for a second look focused on quality of life and new features. Same method as before: a read of current main, not a device playtest.

### Status of the 1.0 top 5

| # | Item | Status |
|---|---|---|
| 1 | Economy and drop simulator | Not started. Still the best first step, since every item below adds rewards. |
| 2 | Repeat runs on cleared breaches | Not started. Carried into the quality-of-life top 5. |
| 3 | Performance and size pass | Not started. The APK is still 135 MB. |
| 4 | Play Store readiness | Partly done: the app bundle build, version codes and a private privacy policy draft exist. The upload key, Play Console, crash reports and the store listing remain (see the [release readiness plan](2026-12-12-release-readiness.md)). |
| 5 | Gate Tower | Not started. Carried into the new-features top 5. |

### Quality of life: top 5

| # | Improvement | Why | Impact | Effort |
|---|---|---|---|---|
| 1 | **Repeat runs on cleared breaches** | Farming gear, stones and books is still one hand-started battle at a time. Repeat ×3/×5/×10 with one combined loot screen saves the most taps of anything here. | High | M |
| 2 | **Save backup code and restore** | Saves live only on the phone until cloud save is live, so a reinstall (as with today's install problem) wipes progress. An export/import code in Settings, plus restoring the copy the game already keeps when a save can't be read, protects progress now. | High | S |
| 3 | **Gear lock and bulk salvage** | Salvage is one item at a time behind a dialog, and nothing stops a good piece being salvaged by mistake. A lock toggle and "salvage all unlocked below rarity X" keep the bag tidy once repeat runs fill it. | High | S |
| 4 | **3x speed and instant result on cleared breaches** | Top speed is 2x. The battle rules can already run a fight to the end on Auto, so cleared stages can offer 3x and a skip straight to the result. | Medium | S |
| 5 | **Red dots and a "what next" line** | Unseen markers exist on some screens but not for claimable missions, affordable upgrades or unspent cores. One line on the Lantern House naming the next useful thing helps returning players. | Medium | S |

Also worth doing:
- **Team presets (S):** save two or three teams and switch with one tap; today each battle starts from the last team.
- **Roster sort and filter (S):** sort by power, level or type, and filter by type or rank; today the roster sorts by new and rank only.
- **Colour-safe type icons and text size (S):** types rely on colour; add icons wherever a type shows, plus a larger-text setting.
- **Push and pull preview (S):** show where a skill moves each unit before it is confirmed.
- **Vibration on hits and rewards, with a setting (S).**

### New features: top 5

| # | Feature | Why | Impact | Effort |
|---|---|---|---|---|
| 1 | **Gate Tower** | After 28 breaches and the AI arena there is little long-term goal. An endless climb of fixed teams with milestone rewards and a weekly reset gives all six gear systems a purpose. | High | L |
| 2 | **Daily resource gates** | A gate per weekday that drops one thing in bulk (gold, Evolve stones, skill books, Echo cores) gives focused farming and a reason to log in daily, and lets the economy be tuned per resource. | High | M |
| 3 | **Hunter bonds** | Roadmap item 3. Bond levels from fighting together unlock short personal scenes and a small team bonus, which makes the 17 hunters and the story voices matter more. | High | M |
| 4 | **Weekly boss** | One tough boss with damage tiers instead of win or lose; rewards scale with damage dealt. It tests team building in a different way from breaches and the arena. | Medium | M |
| 5 | **Hard mode for districts** | Replaying the 28 breaches at higher levels with better drops is cheap content that reuses existing maps, bosses and story. | Medium | M |

Later, once accounts and the server economy are live: limited banners and events, a real-player arena, and reminders when daily rewards reset.

### Suggested order for review 2

1. Save backup code first, since it protects progress today and is small.
2. Economy simulator, then repeat runs with gear lock and bulk salvage, so farming is fast and balanced.
3. Daily resource gates and the Gate Tower, tuned with the simulator.

**Picked (1.2):** all five quality-of-life items, plus a focus target that Auto respects. Each ships as its own PR.

**Built so far:**
- **Focus target on Auto** (PR #61): tap an enemy outside a manual pick to mark it with a gold FOCUS tag; Auto hunters aim single-target skills and basics at it until it falls or is tapped again. In manual turns, tapping a single-target skill twice fires it at the focus.
- Save backup code (PR #62): Settings has Copy backup code and Load backup code (RS1- codes, gzip and base64, with a confirm that shows what the code holds), and a Restore damaged save row when a .broken save exists.
- 3x speed and Skip (PR #63): on a breach already cleared, the speed button goes up to 3x and a SKIP button plays the rest of the fight on Auto at once and jumps to the result.
- Gear lock and bulk salvage (PR #64): a Lock button on each item (locked items show a padlock and can't be salvaged), and Bulk salvage in the stash by rarity, which skips worn, locked, Relic, Echo-forged, duo, grown and infused items.
- Repeat runs (PR #65): a cleared breach's sheet offers Repeat on Auto ×3, ×5 and ×10; the runs play out on Auto, stop at the first loss, and end on one combined loot screen with Again and Done.
- Red dots and next step (PR #66): red dots on the Hunters tab, Barracks and hunter cards when a hunter can train or Kai has points to spend, and a NEXT line on the Lantern House that names the most useful next thing and opens it.


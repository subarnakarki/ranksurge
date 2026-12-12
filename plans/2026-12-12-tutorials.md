# Ranksurge tutorials for new players

**Version 1.1** · history:

- 1.1 (2026-12-12): built as planned (PR #54). The Lantern House button reads "Handbook" instead of "?", Settings now scrolls to fit a Tips section (Handbook, Show tips again), and tip cards name where to find each system.
- 1.0 (2026-12-12): first version. Subarna asked for better tutorials because many systems may be too hard for a new player to pick up.

## Problem

The game has a short first-play guide (eight coach cards: map, first fight, ultimate, first win, summon, team, arena, Lantern House). Since then it has gained gear sets, Relics, Echo-forged gear, evolving gear, type infusion, duo resonance, Echoes and Echo ranks, skill books, the Shard Shop and missions. None of these explain themselves, and a player meets several of them in one boss win.

## Approach

Teach each system once, at the moment it first matters, in one or two sentences, and point at where to go. Nothing is front-loaded and nothing blocks play.

1. **Just-in-time tips.** Each system has a tip with a condition on the save (for example "has a core" for infusion). When the player returns to the Lantern House or the map, the first unlocked tip they haven't seen shows as a coach card, one per visit, in a fixed teaching order. The card names where to go (for example "Hunters, then tap a weapon").
2. **Handbook.** A Handbook screen lists every tip unlocked so far, so a player can re-read any of them. It opens from a "?" button on the Lantern House and from Settings. Settings also has "Show tips again".
3. **Battle tips.** The first fight already explains turns, skills, the ultimate and AUTO. The second fight adds one card on the turn bar (who acts next and how speed and pushes move it), and the first battle with a status effect adds one on statuses.
4. **Rules in Core.** The tip list, its order and its unlock conditions live in `Ranksurge.Core.Tips` with tests, like the other rules. The save keeps the ids seen (`tipsSeen`), so tips never repeat after an update. Old saves start with none seen, so existing players get the new systems explained one per visit.

## Tips, in teaching order

| Tip | Unlocks when |
|:---|:---|
| New gear: tap a slot, Auto-equip, Compare | owns gear not worn |
| Enhancing gear with gold | owns gear and has 2,000 gold |
| Hunter levels and skill books | has a skill book |
| Gear sets (2 and 4 pieces) | owns a set piece |
| Relics and their active skill | owns a Relic |
| Gear that grows and Evolve stones | has a stone or a weapon with growth |
| Echo-forged gear | owns a forged piece |
| Type infusion and cores | has a core |
| Duo resonance pairs | owns a duo half |
| Echoes: bound bosses that fight with you | has an Echo |
| Echo shards and Echo ranks | an Echo has shards |
| Shard Shop | has 30 shards |
| Missions and daily quests | cleared 2 breaches |
| Turn bar (battle) | second battle |
| Status effects (battle) | first battle with a status |

## Not in this version

- A scripted, forced tutorial battle. The current first fight with its coach card stays.
- Hiding systems until they unlock. The tips point at systems when they matter instead.
- Voiced tips.

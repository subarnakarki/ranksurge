# Story fixes: the 12 agreed changes — 2026-12-21

**Version 1.2** · history:

- 1.2 (2026-12-21): Kai's moves as built (PR C): `Core/KaiKit.cs` holds the seven inheritances in story order; each unlocks when its boss is first beaten on Normal (`s.cleared`). Warlord's Sweep (all enemies, 1.05, defense down 2 turns, cooldown 3), Moonfang Rush (one enemy, 3 hits of 0.85, +25% turn meter, cooldown 3), Hiveguard Swarm (team shield 16%, then 0.6 on every enemy and Poison, cooldown 4: the burst happens at once rather than when the shield breaks), Colossus Slam (one enemy, 3.0, stun, cooldown 4), Warlord's Hunger (+30% damage to enemies under 30%), Riftwalk (hits ignore 25% of defense, guards don't draw his aim) and Hollow Sunfall (ultimate: every enemy, 2.4, 60% bind). Inherited skills scale with Kai's skill level. Battle: four small buttons beside the Relic; Auto uses the newest ready one before the skill. Profile: an "Inherited from bosses" list, learned or locked. Stand-in icons from `tools/icons/make_icons.py` until painted ones exist.

- 1.1 (2026-12-21): the golem is renamed "Tower Golem", not "Steel Golem": its painting and 3D model are cracked paving stone and concrete, so "Steel" would have made a new mismatch. "Tower" fits the Skyline story and the art. Opening scenes can now carry one extra narrator line (Red Spire, Hollow Sun), and `make_voices.py` reads it.

- 1.0 (2026-12-21): first version. Subarna asked to fix all 12 mismatches from the [story vs game review](2026-12-21-story-vs-game-review.md) ("Do all 1[2]. Suggest the fix for me first by Asking questions 1 by 1"), then picked a fix for each, one question at a time, between 03:54 and 04:10.

## The 12 picks

| # | Mismatch | Subarna's pick | What changes |
|---|---|---|---|
| 1 | Narae and Gunho introduce themselves after a chapter on the team | **Join later** | New saves start with Kai and Sera only (plus the tutorial pull). Narae and Gunho join when the Goblin Warlord falls, right where the ending introduces them. Saves that already own them keep them. |
| 2 | Story says every Echo is bound, the game rolls 70% | **First bind always works** | The first Bind press after a boss's first defeat always works. Later tries stay at 70%. |
| 3 | Kai's A card shows later bosses' traits | **Early-A portrait** | A new A portrait (Colossus core and steel gauntlet only) shows until the Rift Sovereign falls; the current late-A portrait after that. Subarna makes the image from the prompt below. |
| 4 | The story promises Kai moves he doesn't have | **Build all seven** | Kai's full inherited kit from the [Kai rank plan](2026-12-19-kai-boss-inherited-ranks.md): Warlord's Sweep (D), Moonfang Rush (C), Hiveguard Swarm (B), Colossus Slam (A), passives Warlord's Hunger and Riftwalk (A era), Tether Storm becoming Hollow Sunfall at S. |
| 5 | "Echo" means two things | **Prologue line** | New narrator line after "Things came out of them": "We called them Echoes. You could kill one. Nobody could keep one." |
| 6 | Eira "walked out of the Hollow Sun" | **First breach frost** | Lore: "She walked out of the first breach's frost ten years ago and has kept the cold with her ever since." |
| 7 | Two lighthouse keepers | **Oren hands it on** | Oren kept the Harbor 7 light on the night of the first breaches; Nadia took the lamp from him. |
| 8 | Rin and Suki's types | **Add the status** | Rin's Twin Fang gets a Poison chance, Suki's Static Note a Charm chance, each with a lore line. |
| 9 | Radiant and Umbral absent from the story | **Wraiths + line** | Eclipse Wraith becomes Umbral. Hollow Sun opening adds "The wraiths fear one thing. Light." |
| 10 | "Kai's guild" | **Sera's guild** | Home pin says "Sera's guild"; Sera's lore adds "She leads the Lantern House." |
| 11 | Six small wording fixes | **Make all six** | Stone Golem becomes Tower Golem (see 1.1); prologue "ranked from E up, by how much light we could hold"; Kai: "Veyra didn't die in the first breach. Veyra made it."; "last spring's E rank"; the Hive Knight's "her" stays as a Season 2 hook; Kai's rank badge follows his card. |
| 12 | Christmas hunters and Red Spire nightlife | **Both** | Red Spire opening adds "The Spire never sleeps. Its clubs stayed open even after the breach climbed out of the basement." Plus a plan for a winter event scene: [The Longest Night](2026-12-21-longest-night-event.md) (plan only). |

## PRs

| PR | What | Picks |
|---|---|---|
| A | Story lines and lore text, monster rename, home pin, hunter spec text, new voice clips | 5, 6, 7, 9 (line), 10, 11 (text), 12 (line) |
| B | Rules: starter team, first bind, Rin and Suki statuses, Umbral wraith, Kai's badge | 1, 2, 8, 9 (type), 11 (badge) |
| C | Kai's seven inherited moves, with icons and battle UI for more than three skills | 4 |
| D | Kai's early-A portrait, once Subarna's image is in | 3 |

Each PR follows the repo rules: local gate, CI, a review by a different agent, and a test checklist for Subarna.

### Voice clips
Story lines changed or added: prologue (2 lines: the Echo line and the rank line, so every later prologue clip renumbers), Rift Core ending (Kai's Veyra line), Skyline ending (the "last spring's" line), Red Spire opening (new line), Hollow Sun opening (new line). `tools/voices/make_voices.py prologue`, `end-rift-core`, `end-skyline`, `open-red-spire`, `open-hollow-sun` remake them with the same free Piper voices. No paid voice service.

### Rules details (PR B)
- **Starter team:** `Save.StarterHunters` becomes Sera only. The tutorial's one-tap team fills the other slots from the free 10-pull. A new step in the Old Market ending's result adds Narae and Gunho if not already owned (with a toast: "Narae Seol and Gunho Pyo joined the Lantern House"). A save that already owns them keeps them.
- **First bind:** `Progression.BindEcho` always succeeds on the first attempt for a district (tracked per boss), so the ending stays true. Later attempts stay at `EchoBindChance`. The bind button reads "Bind" without a percentage on that first try.
- **Rin:** Twin Fang applies Poison 1 stack at 30%. **Suki:** Static Note applies Charm at 20% (bosses resist half the time, as all Charm).
- **Wraith:** `AffinityOf["wraith"] = Umbral`.
- **Kai's badge:** `Chrome.KeyRank("kai")` uses `GameData.KaiPortraitRank`, and `HunterData.RankLabel` for Kai stops hard-coding "B".

### Kai's moves (PR C)
Follows the Kai rank plan's design: each move unlocks when its boss is first beaten (Normal), not by level. Kai's battle bar gets a skill picker for his extra skills (the three-button layout stays for every other hunter). Each new move ships its own painted-style icon. Numbers start from the plan's text and get a balance check in the PR.

## Kai's early-A portrait prompt (pick 3)

Save as `kai-a-early-cutin.png`. Same full-length convention as every portrait ([full-length plan](2026-12-18-fullbody-portraits-one-image.md)).

```text
Dark moody painterly full-length portrait, the whole figure from the top of the head to the soles of both feet inside the frame, with a little space above the head and below the feet, nothing cut off at the edges. Male hunter named Kai, a 19-year-old young man, lean athletic build, black hair with a single copper-amber streak, intense amber eyes, determined half smile, standing in a ready stance on a dark rain-slick Kaelport rooftop at night, the towers of the skyline behind him. A-rank look, early: a sky-blue glowing Colossus core set in a riveted steel chest plate, colossus steel plating down his right side and a heavy riveted steel right gauntlet; one spiked dark goblin-iron pauldron on his right shoulder with green-gold verdigris in the seams and a sliver of gold crown melted into his belt buckle; a black wolf-pelt mantle threaded with glowing orange ember cracks; segmented purple-bronze chitin plates over his left forearm and shoulder with green light in the seams; black leathers. No sash, no banner, no skull clasp, no violet light anywhere. In his right hand a short broad dagger with a fang-curved blade, a blue core in the guard and blue-veined runes; a fully gold glowing chain wrapped around his right wrist and arm, trailing sparks of molten gold Surge light. Dramatic rim light from the blue core and the gold chain against deep shadows.
Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.
```

The "full-length" line in the subject wins over the block's knees-up framing, as for every full-length portrait.

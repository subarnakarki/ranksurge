# Story vs game review — 2026-12-21

**Version 1.0** · history:

- 1.0 (2026-12-21): first version, on Subarna's ask: "Review the games storyline and see if anything does not match with the game." Review only. No story text or game code is changed here; each fix waits for Subarna's pick.

## What was checked

Against `main` at `f05f6a8` (PR #187 merged):

- **Story:** `unity/Assets/Ranksurge/Scripts/Core/Story.cs` (Season 1: prologue, 7 openings, 7 endings, 69 lines), `tools/voices/lines.tsv` and the 69 clips in `unity/Assets/Resources/Voice` (all match the script), and the approved outline in [plans/2026-12-11-battle-ui-hometown-story-looks.md](2026-12-11-battle-ui-hometown-story-looks.md) section 4.
- **Game:** `GameData.cs` (50 hunters: names, ranks, lore, kits; monsters; the 7 districts and bosses; types), `Types.cs`, `Save.cs` (starter team, Echo binding, Kai's rank-up), `Tutorial.cs`, `Recruit.cs`, `ResultPanel.cs` (bind offer, ending scenes), `HomeScreen.cs`, `ArenaPlaza.cs`, `Tips.cs`, and the plans for Kai's boss-inherited ranks, the new hunter types, the 13 new hunters and the hunter specs.

Names, ranks and voices of the story's speakers match the game: Kai, Sera Vance (S), Narae Seol (`mina`, B), Gunho Pyo (`doha`, B), Veyra (story only). The seven districts, their order, ranks and boss names match `GameData.Districts`.

## Mismatches, most noticeable first

### 1. Narae and Gunho introduce themselves after fighting beside Kai for a whole chapter
- **Story:** the Old Market ending is where they meet Kai: Sera says "Welcome to the Lantern House", then "Gunho Pyo. Tank. Welcome." and "Narae Seol. I patch people up."
- **Game:** `Save.StarterHunters` puts Sera, Narae and Gunho on Kai's team from the start, so both fight all four Old Market breaches before they "meet" him. The home screen also greets the player with "Welcome to the Lantern House" right after the prologue.
- **Fix (pick one):** (a) change the ending lines into a team moment, e.g. Gunho: "Told you he'd make it." Narae: "Hold still, rookie. You're bleeding."; or (b) add the introductions to the end of the prologue and keep Sera's welcome line as a promotion ("You're one of us now"). Option (a) is two line edits and two new voice clips.

### 2. The story says every Echo is bound, but the game can let it escape
- **Story:** every ending says Kai bound the boss's Echo, and the finale says he "turned every bound Echo against the Hollow Sun".
- **Game:** binding is a 70% roll after the boss falls (`Breach.EchoBindChance`, "It escaped" in `ResultPanel`). The ending scene plays either way. The approved outline planned "the boss fading if the bind fails", but that branch was never written.
- **Fix (pick one):** (a) make the first bind after a Normal boss first clear always succeed, and keep the 70% roll for retries of escaped Echoes only (story stays true, small rules change); or (b) write a short "it slipped away" variant line per ending, which also needs a branch in the scene player and new clips.

### 3. Kai's A-rank card shows traits from bosses he hasn't beaten yet
- **Story:** the crimson banner sash arrives in the Red Spire ending, and the violet rift light in the Rift Core ending.
- **Game:** `KaiPortraitRank` unlocks the A look after the Iron Colossus (chapter 4), and the A portrait is drawn as the late-A look with the banner and rift light already on it ([Kai rank plan](2026-12-19-kai-boss-inherited-ranks.md), "The A portrait is the late-A look").
- **Fix (pick one):** (a) hold the A look until the Rift Sovereign is beaten; or (b) paint an early-A portrait (Colossus core and steel gauntlet only) for chapters 4 to 5 and switch to the late-A one after chapter 6.

### 4. The story promises Kai new moves he doesn't have
- **Story:** "his chain learned the Warlord's sweep" (chapter 1) and "his chain learned to strike through rifts" (chapter 6).
- **Game:** Kai still has only Chain Lash, Surge Hook and Tether Storm. The comment on Kai in `GameData.cs` already says the inherited abilities "are not in the kit yet".
- **Fix:** either build Warlord's Sweep and Riftwalk from the Kai rank plan, or soften the two lines until they ship ("his chain remembered the Warlord's sweep" reads as flavour, not a new button).

### 5. "Echo" means two different things
- **Story and game systems:** an Echo is what a fallen boss leaves behind, and only Kai can bind one ("No hunter had ever bound one"). Echoes in the roster are always bosses.
- **Hunter lore and specs:** "Echo" is used for ordinary breach monsters: Yuna ("before the echo knows it has been cut"), Tamsin ("made the Echoes flinch"), Isolde, Anton, Malik ("a dusk Echo"), Noelle ("Krampus Echoes"). The world line at the top of every hunter spec says breaches "spawn crystalline Echoes".
- **Fix (pick one):** (a) one story change: add to the prologue, after "Things came out of them": "We called them Echoes. You could kill one. Nobody could keep one." Then everything in the lore is right, and Kai's gift stays unique; or (b) replace "Echo" with "breach creature" or "monster" in those six lore lines and the spec world line. Option (a) is one new line and one clip; it also renumbers the later prologue clips, so the prologue voices get remade.

### 6. Eira "walked out of the Hollow Sun" but can be summoned on day one
- **Story:** the Hollow Sun only rises in chapter 7, after the Rift Core falls (the Hollow Sun district blurb says the same).
- **Game:** Eira's lore says she "walked out of the Hollow Sun's first frost", and a code comment groups her, Teo and Suki as "three hunters who arrived with the Hollow Sun". Eira is in the S recruit pool from the start, and the tutorial 10-pull guarantees an A or better card.
- **Fix:** reword Eira's lore so it doesn't depend on the finale, e.g. "She walked out of the first breach's frost ten years ago and has kept the cold with her ever since." Update the code comment to match.

### 7. Two hunters keep the same lighthouse
- **Game lore only:** Nadia is "Keeper of the Harbor 7 lighthouse"; Oren "kept Kaelport's last lighthouse burning through the night of the first Breaches".
- **Fix:** make them one story: Oren kept the Harbor 7 light ten years ago, and Nadia keeps it now (her lore can say she took the lamp from Oren). Or give Oren a different light, e.g. "the North Point light".

### 8. Rin and Suki's types don't show in their kits or stories
- **Game:** Rin is Venom but has no Poison and her story is about lightning ("Static Shade", "moves between lightning flashes"). Suki is Charm but has no Charm skill and her story is about storms. Venom and Charm are neutral types that only get their edge from those statuses (`Types.cs`), so both are weaker than their type promises.
- **Fix (pick one):** (a) keep the types and add the status: a Poison chance on Rin's Twin Fang, a Charm chance on Suki's Static Note, and a lore line that fits (Rin's daggers carry breach venom; Suki's songs lull monsters); or (b) re-type both to Storm, which matches their stories and kits (Storm goes from 9 to 11 hunters, Charm 5 to 4, Venom 4 to 3).

### 9. Radiant and Umbral never matter in the story
- **Game:** Radiant and Umbral are only strong against each other. No monster or boss has either type (the wraith is still Frost, the drake Ember), so in all 28 story battles they hit like neutral types. They only matter against rival guilds in the arena.
- **Plan:** the new types plan said "Fits the story: the Hollow Sun's black sun and wraiths. Re-type the wraith to Umbral", but that change was not made.
- **Fix:** re-type the Eclipse Wraith to Umbral as planned, so the Radiant hunters shine in the Hollow Sun. Optional: a narrator line in the Hollow Sun opening about light being the only thing the wraiths fear.

### 10. The Lantern House is Sera's guild in the story and "Kai's guild" on the home screen
- **Story:** Sera is the guild leader and welcomes Kai in.
- **Game:** the home screen's Lantern House pin says "Kai's guild" before the first district is cleared (`HomeScreen.DistrictsLine`), and Sera's card lore only calls her "An S-Rank prodigy".
- **Fix:** change the pin text to "Sera's guild" (or "Your guild"), and add to Sera's lore: "She leads the Lantern House."

### 11. Smaller wording mismatches
- **Iron Colossus is a stone golem.** The story says the Skyline steel moves and the Colossus is riveted steel with a blue core; the boss and its minions use the "Stone Golem" monster. Fix: rename the monster to "Steel Golem" or "Tower Golem".
- **"Ranked E to S."** The prologue says this, but the last district is SS and no recruitable hunter is E (they start at D). Fix: "ranked from E up, by how much light we could hold", or leave it, since it describes people, not districts.
- **Veyra "died" or "vanished".** Sera says "You died in the first breach", then Kai says "Veyra didn't vanish in the first breach." Fix: Kai's line becomes "Veyra didn't die in the first breach. Veyra made it."
- **"Last season's E rank".** "Season" is also the game's word for story seasons (Season 1). Fix: "last spring's E rank" or "a nobody E rank".
- **The Hive Knight's "her".** "The path belongs to her" points to a hive queen who never appears. Fine as a hook for Season 2; otherwise change to "The path belongs to the hive."
- **Kai's rank badge vs his card.** The badge follows his level rank (`Chrome.KeyRank`) while the portrait waits for the boss (`KaiPortraitRank`), so after the tutorial rank-up the badge says D while the card still shows the E look. Fix: show the badge from `KaiPortraitRank` too. (The editor's hero export also still hard-codes Kai as "B" in `HunterData.RankLabel`.)

### 12. Things the story doesn't cover yet (not wrong, just unmentioned)
- **Christmas hunters.** 8 of the 50 hunters are Christmas themed (Subarna's call, Dec 20), with Kaelport events the story never mentions: a Lucia procession in Old Market, a Red Spire winter fair, a lightning sleigh on Christmas Eve. If wanted, a winter event scene ("The Longest Night") could tie them in without touching Season 1.
- **Red Spire's nightlife.** Hunter lore paints Red Spire as a nightclub and lounge district (Tavita, Mirelle, Calla, Anton); the story shows it only as the tower the guilds fight over. One line in the Red Spire opening could connect them.
- **Lantern Plaza.** The 3D home square isn't named in the story; the story's "Lantern House" is the hall at its north end, so nothing conflicts.

## Outside the story, noticed while checking
- The Kai rank plan says 13 Surge Sigils exist before chapter 7, but in code Sigils only come from the tutorial (1) and Medium or Hard boss first clears, which open after the Normal story. In a Normal run, Kai's rank only rises through levels.
- The approved outline had Kai's sealing of the Hollow Sun cost him his bound Echoes; the written finale and the game keep them. No change needed unless the outline is still the goal.

## Suggested order
Items 1, 2 and 5 are what players will notice first (introductions, the bind roll, and the word "Echo"). Items 6, 7, 10 and 11 are text edits. Items 3, 4, 8 and 9 touch art or rules and want their own PRs. Story line changes need `tools/voices/make_voices.py` run for the changed scenes.

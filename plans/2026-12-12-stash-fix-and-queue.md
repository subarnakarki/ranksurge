# Stash crash fix and the work queue

**Version 1.1** · history:

- 1.1 (2026-12-12): items 1 and 2 built after Subarna said yes (PRs #70 and #71). As-built notes added under each.
- 1.0 (2026-12-12): first version. Subarna's game crashed on Auto-equip best with 2,750 items in the stash after many 10x repeat runs. He asked for a plan before any code, pushed to the repo so another developer can pick it up, and said not to start implementation until he gives the go-ahead. This plan covers the crash, a stash limit with auto-salvage, and the status of everything else queued.

Order of work, top first. Items 3 and 4 are already merged; they are listed so the queue is complete.

| # | Item | State |
|---|---|---|
| 1 | Stash crash fix (Auto-equip best, big stash screen) | Merged (PR #70) |
| 2 | Stash limit, auto-salvage by rarity and gear slot, Bulk salvage by slot | Merged (PR #71) |
| 3 | Build number in Settings | Merged (PR #68) |
| 4 | Cutscene title card removed | Merged (PR #69) |
| 5 | Better narration voices | Compared, waiting on Subarna's pick |
| 6 | Skins | Step 1 merged (PR #67); next steps in the [skins and shop plan](2026-12-12-skins-and-shop.md) |

---

## 1. Stash crash fix

### Cause (read from the code, not yet reproduced in Unity)

`Gear.BestGear` (Core/Gear.cs) picks the best worn set by trying **every combination** of candidates across the 7 slots. Per slot it keeps the top 3 by score, the best piece of each gear set, **and every Echo-forged, evolved or currently worn piece**. Echo-forged gear drops on 15% of repeat boss runs (`EchoForge.ReplayChance`), so 100 rounds of 10x repeats leave dozens of forged pieces per slot. With, say, 20 candidates in each of 7 slots that is 20^7, about 1.3 billion combinations, each one summing item scores again. The phone stops responding and Android closes the game, which looks like a crash.

It runs twice per tap: once for the preview (`StatSheet.AutoEquipPreview` calls `StatDetail.WithBestGear` and `Gear.BestGear` again) and once more on confirm (`Progression.AutoEquip`).

A second, smaller cost: the Gear tab's stash (`GearUi.Stash`) builds one tile per item. The "All 2750" filter builds 2,750 tiles, and every equip or salvage rebuilds them all through `Refresh()`. That is slow and heavy on memory, though not the main crash.

### Files

- `unity/Assets/Ranksurge/Scripts/Core/Gear.cs`: `BestGear`, `ItemScore`
- `unity/Assets/Ranksurge/Scripts/Core/Save.cs`: `Progression.AutoEquip`
- `unity/Assets/Ranksurge/Scripts/Core/StatDetail.cs`: `WithBestGear`
- `unity/Assets/Ranksurge/Scripts/Game/StatSheet.cs`: `AutoEquipPreview`
- `unity/Assets/Ranksurge/Scripts/Game/GearUi.cs`: `Stash`, `Chips`
- `unity/Assets/Ranksurge/Tests/EditMode/CoreTests.cs`

### Steps

1. **Score once.** In `BestGear`, compute `ItemScore` once per item into a dictionary; use it for sorting and in `ComboScore`.
2. **Cap candidates per slot.** Keep at most 6 per slot: the worn piece, the top 3 by score, then the highest-scoring set pieces and forged or evolved pieces until the cap. A forged or evolved piece that isn't in the top 6 can't win: its investment is already in `ItemScore`.
3. **Prune the search.** Sort each slot's candidates by score and stop a branch when its score plus the best possible score of the remaining slots plus the largest set bonus can't beat the best found. With the cap the worst case is 6^7, about 280,000 combinations, and pruning cuts most of them. Add a hard limit on combinations checked (for example 200,000); when it's reached, keep the best found so far.
4. **Compute once per tap.** `AutoEquipPreview` works out the best set once and passes the same list to the preview stats and to the confirm action, so `AutoEquip` doesn't search again. Add `Progression.AutoEquip(s, key, List<GearItem> pick)` and keep the old signature calling it.
5. **Stash screen.** Draw tiles in pages of 60 with a "Show 60 more" button at the bottom (the simple option), or recycle tiles as the list scrolls. Count the chips in one pass (`GroupBy(slot)`) instead of once per chip.
6. **Tests:**
   - `BestGear` on a generated stash of 3,000 items with 40 forged pieces per slot finishes in under 1 second in edit mode and returns one item per slot.
   - On a small stash it returns the same set as the old search (copy the old method into the test as the reference).

### As built (PR #70)

- As planned: 6 candidates per slot, scores worked out once, pruning plus a 200,000-combination cap, and the preview's pick reused on confirm through `Progression.AutoEquip(s, key, pick)`.
- The stash pages 60 tiles at a time with "Show N more · M left", keeps the scroll position after Show more, and always shows the picked item.
- Tests: BestGear matches trying every combination on 12 small stashes; a 3,000-item stash with 40 forged pieces per slot finishes well under 2 seconds; the preview's pick is what gets worn.

### Test checklist (on a phone)

- [ ] With Subarna's current save (2,750 items), open a hunter's Gear tab: it opens within a couple of seconds.
- [ ] Tap Auto-equip best: the preview shows in about a second, and Equip all puts the gear on with no crash.
- [ ] Do the same for an Echo and for Kai.
- [ ] The "All" filter scrolls smoothly, and "Show more" loads the next items.
- [ ] Equip and take off one item by hand: the stash updates quickly.

---

## 2. Stash limit, auto-salvage, Bulk salvage by slot

### Where things stand

- **Built:** Bulk salvage by rarity (pick the highest rarity to break down: Common, Rare, Epic or Legendary). It skips worn, locked and special pieces (Relics, Echo-forged, duo halves, evolved or infused gear). Gear lock. Single-item salvage.
- **Not built:** a stash limit, a "stash full" warning, auto-salvage on drop, and picking a gear slot in Bulk salvage.

### Design

- **Stash limit: 600 items** in the stash (worn gear doesn't count). The Gear tab shows "Stash 412 / 600"; the count turns amber at 540 and red when full.
- **When the stash is full, new drops still arrive but turn into gold** on the spot, at their salvage value, unless they are special (Echo-forged, Relic, duo half). Special pieces are always kept, even past the limit, so nothing rare is lost. The loot screen and the repeat-run result say "Stash full: 14 items turned into 9,800 gold".
- **Repeat runs check first.** Before a 10x run, if the stash has fewer free spaces than the run could drop, the confirm says so and offers Bulk salvage first, or to go ahead with extras turned into gold.
- **Auto-salvage setting** in Settings > Gear, and from a gear icon next to Bulk salvage:
  - one switch per rarity (Common, Rare, Epic; Legendary off by default and needs a second tap to turn on);
  - one switch per slot (Weapon, Helm, Armour, Boots, Accessory, Ring; Relics are never auto-salvaged);
  - a new drop is salvaged on arrival only when both its rarity and its slot are switched on.
  - It never touches special pieces, never touches locked gear, and only acts on new drops, so turning it on doesn't break down what you already have.
  - Optional safety, on by default: keep a drop that would beat what any of your units wears in that slot.
  - Default for new and existing players: off, so nothing changes until the player chooses.
- **Bulk salvage gains a slot row** under the rarity choice (All, or one slot), and the confirm lists how many pieces and how much gold.
- **Saves over the limit (like Subarna's 2,750) still load and nothing is deleted.** The Gear tab shows "Stash over the limit: new drops turn into gold until you're under 600", with a button that opens Bulk salvage.

### Files

- `Core/Save.cs`: `PlayerSave` gains `autoSalvage` (rarity mask and slot mask, plus the keep-upgrades switch); `Progression` gains `StashLimit = 600`, `StashCount`, `StashFree`, and an `AddLoot(s, items, out converted, out gold)` used everywhere loot enters the inventory. Today that is the breach win (`s.inventory.AddRange(loot)` near line 277) and Ascension rewards (`Core/Ascension.cs` line 156). `BulkSalvageList` and `BulkSalvage` take an optional slot. `Migrate` adds defaults.
- `Core/Save.cs` `RepeatBreach` and `RepeatOutcome`: total of items turned into gold and auto-salvaged.
- `Game/GearUi.cs`: the stash count and warning, the slot row in `BulkSalvagePicker`, the auto-salvage settings panel.
- `Game/SettingsScreen.cs`: a Gear section with the same auto-salvage panel.
- The breach result screen and the repeat-run result screen: the "stash full" and "auto-salvaged" lines.
- `Tests/EditMode/CoreTests.cs`.

### Steps

1. Add the save fields and migration (defaults off), and the limit helpers.
2. Write `AddLoot` with the order: special pieces always kept; otherwise auto-salvage if the rarity and slot are on (and the keep-upgrades check passes); otherwise kept if there's room; otherwise turned into gold. Route every place that adds gear through it.
3. Add the slot filter to Bulk salvage.
4. UI: count and warning, settings panel, Bulk salvage slot row, result lines, the repeat-run check.
5. Tests:
   - A full stash turns a new Rare into gold and keeps an Echo-forged piece.
   - Auto-salvage takes only drops matching both the rarity and the slot, never a locked or special piece, and never existing items.
   - A 2,750-item save migrates with auto-salvage off and loses nothing.
   - Bulk salvage by slot only takes that slot.

### As built (PR #71)

- `PlayerSave.autoSalvage` stores rarity bits, slot-off bits and `salvageUpgrades`, all zero by default, so every slot starts on and nothing happens until a rarity is switched on.
- Keep-upgrades compares the drop with what each **team** member wears in that slot (an empty slot counts as an upgrade), not every unit, so a benched hunter with empty slots doesn't stop auto-salvage.
- The shop's gear crate is not routed through `AddLoot`: it needs a free space before you buy, so a purchase never becomes gold.
- "Special" means Relic, Echo-forged, duo half, evolved or infused (`Progression.IsSpecial`), the same set Bulk salvage already skipped.
- The stash shows an "Auto-salvage" button beside Bulk salvage (a text button, not a gear icon), and Settings has a Gear section with the same sheet.
- The repeat-run check compares free space with the most the chain could drop (`MaxDropsPerRun` × runs). Its two choices are Go ahead and Bulk salvage.

### Test checklist (on a phone)

- [ ] Your current save loads with all 2,750 items, and the Gear tab says the stash is over the limit.
- [ ] Bulk salvage with "Rare and below" and "Boots" breaks down only Rare-or-lower boots that aren't locked or worn.
- [ ] Turn on auto-salvage for Common and Rare weapons, run a breach: Common or Rare weapons that drop go straight to gold, and the result says so.
- [ ] A locked item is never salvaged by any of this.
- [ ] With the stash full, a repeat run warns first, and extra drops turn into gold with a line on the result.
- [ ] An Echo-forged drop is kept even when the stash is full.

---

## 3. Build number in Settings (merged, PR #68)

Settings > About shows "Build N, made <date> UTC, commit <sha>" under the version. `BuildScript.WriteBuildInfo` writes a gitignored `Resources/BuildInfo.txt` before each build; `SettingsScreen` reads it.

Test: [ ] Settings > About shows a build number that matches the latest GitHub Actions run.

## 4. Cutscene title card removed (merged, PR #69)

`CutsceneScreen` no longer shows the scene title; each scene fades straight into its first shot. Subtitles, speaker names and voices are unchanged.

Test: [ ] Settings > Story > Watch any scene: no big gold title before the first shot.

Open question for Subarna: whether subtitles and speaker name plates should also go, leaving only picture and voice.

## 5. Better narration voices

### Now

`tools/voices/make_voices.py` makes all 62 story lines with **Piper** (offline): narrator "norman", Kai "mike", Sera "kristin", Narae "ljspeech", Gunho "joe", Veyra "alba", bosses "john". It's flat for an anime-style story.

### Compared (licences read from each model's Hugging Face page on 2026-12-12)

| Model | Licence | Anime fit | Notes |
|---|---|---|---|
| **Chatterbox** (Resemble AI) | MIT, commercial use fine | Best of these for English: an "exaggeration" dial takes a line from calm to shouting | Voices come from a short reference clip, so each character needs an openly licensed reference. The current Piper voices can serve. Its demo's default reference is a game character's voice and must not be used |
| **Kokoro-82M** | Apache 2.0 | Clean and natural, but calmer | 54 built-in voices, tiny and fast on a laptop CPU; easy swap for Piper |
| **Orpheus 3B** | Apache 2.0 on its card, but the download is gated | Very expressive, with tags such as laugh and sigh | Needs Subarna to accept its terms on Hugging Face, and a GPU to run well |
| **Style-Bert-VITS2** (JVNV voices) | CC BY-SA 4.0 | The most anime-sounding, but in Japanese | English is weak; share-alike terms need care |
| **GPT-SoVITS** | MIT | Anime style only by copying a voice | No built-in voices; community anime voices copy real voice actors, which we won't use |

**Recommendation: Chatterbox**, using the current Piper voices as each character's reference, with the exaggeration dial set per character (higher for Kai and bosses, lower for the narrator). Kokoro is the fallback if Chatterbox is too slow to run.

**Not done yet:** samples. This environment can't download models from Hugging Face or run its demo pages. Subarna can try the Chatterbox and Kokoro demo pages on Hugging Face in a browser. The game's narration doesn't change until he picks one.

### When he picks

- Add a backend to `make_voices.py` (keep Piper as an option), one line per speaker with its reference clip and exaggeration.
- Remake the 62 clips, keep the file names (`Story.VoiceKey`), and update the licence list in `tools/voices/README.md` and Settings > About credits.
- The existing edit-mode test checks that every line still has a clip.

Test: [ ] Watch the prologue: each voice sounds like the same character as before, with more feeling, and nothing is cut off.

## 6. Skins

Step 1 is merged (PR #67): crystal skins, the Wardrobe with a 3D preview, a Looks picker on every hunter, and Kai's "Lantern Festival" skin for 300 crystals. Next steps, prices and Season 1 hunters are in the [skins and shop plan](2026-12-12-skins-and-shop.md) 1.1 and wait on Subarna's answers there.

Test (step 1):
- [ ] Shard Shop > Wardrobe lists Lantern Festival.
- [ ] See it: Kai turns on a stage; Attack and Ultimate play; Show base compares.
- [ ] Buy for 300 crystals, then wear it.
- [ ] In battle Kai's coat is reddish and the chain glow is orange; rivals keep the base look.

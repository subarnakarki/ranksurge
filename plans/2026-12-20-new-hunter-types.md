# Ranksurge: new hunter types and the 50-hunter launch roster

**Version 1.1** · history:

- 1.1 (2026-12-20): Subarna picked **option B, the Radiant and Umbral pair** ("Radiant and Umbral"), so Iron is out. Added the 12 named hunters ([specs](hunters/radiant-umbral-hunters.md)), 7 of them Christmas themed per Subarna ("create more Christmas themed hunters"), each with a full-length portrait prompt and an A-pose model sheet prompt ("a prompt to generate full length portraits in a frame so that we can render the best model possible"). Types, Blind and Mark are built now; the hunters join once their art and models exist.
- 1.0 (2026-12-20): written from Subarna's ask ("I want to get to 50 for have launch. But would also like to add new types", then "Plan new types"). Three options, a recommendation, the 13-hunter spread for each, and every code and UI touch point. Nothing is built until Subarna picks.

## Decision (1.1)

**Radiant and Umbral** join the game as a pair: each deals 130% to the other and is neutral to every other type. Charm, Venom and Surge stay neutral. Gunho stays Frost. Infusion stays Ember, Frost and Storm.

- **Radiant:** status Blind (the target's hits have a 50% chance to miss for its turns). Radiant heals also remove one bad status from each ally healed. Colour `#FEF3C7`.
- **Umbral:** status Mark (the target takes 25% more damage from every source for its turns). Colour `#6366F1`.
- **The 13 new hunters:** Radiant 5 (Liv S, Estelle A, Nikolai B, Oren C, Tamsin D), Umbral 5 (Isolde S, Anton A, Jola B, Malik C, Rowan D), Storm 2 (Brix A, Kiri B) and Noelle (Frost A). Eight of the 13 are Christmas themed: Liv, Estelle, Nikolai, Isolde, Anton, Jola, Brix and Noelle. Full specs and both prompts per hunter: [radiant-umbral-hunters.md](hunters/radiant-umbral-hunters.md).
- **Final roster:** Ember 9, Frost 10, Storm 9, Radiant 5, Umbral 5, Charm 5, Venom 4, Surge 3 = 50.
- **Built now (code PR):** the two types, Blind and Mark, the Radiant cleanse, their icons and tests. No hunter has these yet, so battles play the same until the new hunters join.
- **Open:** making the Hollow Sun wraiths Umbral. It waits until Radiant hunters are in the game; before then it would only take away Ember's edge there.
- **Expeditions:** hunters whose type has no core bring back Charm and Radiant: Frost, Venom and Umbral: Storm, Surge: Ember (today all of them bring Ember).

The options below are kept as the record of what was considered.

## Where the game is today

Read from main (`Core/Types.cs`, `Core/GameData.cs`) on 2026-12-20.

| Type | Matchup | Battle identity | Hunters |
|---|---|---|---|
| Ember | beats Frost, weak to Storm | Burn, burst | 9 (Toma, Jax, Yuna, Haru, Teo, Diego, Tavita, Lucien, Bao) |
| Frost | beats Storm, weak to Ember | turn-meter push, stuns | 9 (Aya, Gunho, Narae, Ines, Pip, Eira, Anselm, Silas, Brigid) |
| Storm | beats Ember, weak to Frost | chain hits, stuns | 7 (Lio, Sera, Dex, Kofi, Hollis, Nadia, Juno) |
| Surge | none | Kai's type | 3 (Kai, Ezra, Mags) |
| Charm | none | foes lose turns | 5 (Suki, Mirelle, Odette, Coralie, Amara) |
| Venom | none | Poison stacks to 3 | 4 (Rin, Corvin, Calla, Wren) |

37 hunters, so 50 means **13 more**. Noelle (Frost A-rank, approved 2026-12-17, not in the game yet) is counted as one of the 13 in every option below.

Strong hits deal 130%, weak hits 80%. Every monster is Ember, Frost or Storm.

**The gap:** half the types (Surge, Charm, Venom) sit outside the triangle. A neutral type never gets a good matchup and never fears a bad one, so type choice only matters for 25 of 37 hunters, and the map's "Strong here" hint never points at a Charm or Venom hunter.

## Option A: close a second triangle with one new type, Iron

**Charm beats Venom, Venom beats Iron, Iron beats Charm.** Charm and Venom stop being neutral; Surge stays the only neutral type (Kai's identity).

- Why it reads well: poison seeps past armour (Venom beats Iron), a steel will shrugs off charm (Iron beats Charm), and a charmed poisoner stings itself (Charm beats Venom).
- **Iron identity:** tanks and bruisers. New status **Taunt**: for N turns, enemy single-target attacks must hit the taunting hunter. It builds on the existing front-liner rule (enemies already aim at Tanks and Bruisers more).
- Colour: warm steel `#A8A29E`.
- Total types: 7.

13 new: Iron 6, Venom 2, Storm 2, Charm 1, Surge 1, Noelle (Frost). Re-type Gunho (dome-shield tank) from Frost to Iron.

Final: Ember 9, Frost 9, Storm 9, Iron 7, Charm 6, Venom 6, Surge 4 = 50.

## Option B: a Radiant and Umbral pair

**Radiant and Umbral are each strong against the other** (both deal 130%), and neutral to everything else. This is the genre's light/dark pair: rare, flashy, high risk.

- **Radiant identity:** cleansers and holy damage. New status **Blind**: the target's hits have a 50% chance to miss for N turns. Radiant heals also remove one bad status.
- **Umbral identity:** assassins and curses. New status **Mark**: the target takes 25% more damage from every source for N turns.
- Fits the story: the Hollow Sun's black sun and wraiths. Re-type the wraith to Umbral so Radiant hunters have an endgame district where they shine.
- Colours: Radiant pale gold-white `#FEF3C7`, Umbral deep indigo `#6366F1` (to be checked against Storm's lavender in the icon pass).
- Total types: 8. Charm and Venom stay neutral, so the gap above stays.

13 new: Radiant 5, Umbral 5, Storm 2, Noelle (Frost).

Final: Ember 9, Frost 10, Storm 9, Radiant 5, Umbral 5, Charm 5, Venom 4, Surge 3 = 50.

## Option C: both (recommended)

Iron closes the Charm, Venom, Iron triangle, and Radiant and Umbral come in as the rare pair.

```
Triangle 1:  Ember > Frost > Storm > Ember
Triangle 2:  Charm > Venom > Iron  > Charm
Pair:        Radiant <-> Umbral (both strong)
Neutral:     Surge (Kai)
```

13 new hunters, ranks 2 S, 4 A, 2 B, 3 C, 2 D (today the other 36 are 6 S, 9 A, 10 B, 7 C, 4 D, so this adds more low ranks for early pulls):

| Type | New | Ranks | Roles |
|---|---|---|---|
| Iron | 4 | A, B, C, D | armour-breaking DPS, Taunt tank, bruiser, shield support |
| Radiant | 3 | S, A, B | cleansing healer, Blind DPS, support |
| Umbral | 3 | S, A, C | Mark assassin, debuffer, DPS |
| Frost | 1 | A | Noelle |
| Storm | 1 | C | DPS (Storm is the smallest elemental type) |
| Venom | 1 | D | early Poison DPS, so Venom has a starter |

Re-type Gunho from Frost to Iron (he is a dome-shield tank; Iron then has 5).

Final: Ember 9, Frost 9, Storm 8, Iron 5, Charm 5, Venom 5, Radiant 3, Umbral 3, Surge 3 = 50.

Monster re-types that give the new types a district (optional, each changes that district's difficulty):

- Golem to Iron: Skyline's boss is already the Iron Colossus. Venom hunters become the counter there; today it is Ember.
- Wraith to Umbral: Hollow Sun's wraiths. Radiant hunters become the counter; today it is Ember.

**Why C:** Iron fixes the real problem (Charm and Venom matter in the matchups), and Radiant and Umbral are the "new types" with the most pull for summons and story. Option A alone is the smallest launch scope if the extra art for Radiant and Umbral is too much before launch.

## Considered and left out

- A second elemental triangle (for example Tide, Stone, Bloom) that never touches the first: Charm and Venom would stay neutral, and players read two element charts.
- A five-type wheel where each type beats two and loses to two: one chart, but players must memorise it, and it breaks the triangle they already know.

## What changes in code and UI

All of this is for after the pick. Nothing below is built yet.

- **`Affinity` enum:** add the new types at the end (`Iron, Radiant, Umbral`). Saves store infusion cores indexed by type and clamp weapon infusion to 0 to 3, so the existing order must not move.
- **`Affinities` (Types.cs):** replace the if-chains with a small table. `IsNeutral` becomes Surge only. `Matchup` reads the table, with Radiant and Umbral returning +1 against each other. `Beats`, `WeakTo`, `Hex`, `Describe` cover every type; the Radiant and Umbral text says "strong against Umbral, and takes extra from Umbral".
- **Statuses:** add `Taunt`, `Blind` and `Mark` to `StatusId`, all behind `Options.StatusEffects` so the classic parity runs stay identical. Taunt overrides `ChooseTarget` for single-target enemy attacks; Blind is a miss roll before damage; Mark multiplies damage taken. Add them to the Cleanse set's list of bad statuses where they are debuffs (Blind, Mark).
- **`TargetWeight` and the map's "Strong here" hint:** work through `Matchup` and `WeakTo`, so they pick up the new types once the table is in. The hint's neutral filter then lets Charm, Venom and Iron counters show.
- **`UnitSheet` type line:** reads strong and weak types from the table; needs the mutual wording for the pair.
- **Infusion:** stays Ember, Frost and Storm for launch (no new cores, no save change). `Block` text stays.
- **Expeditions fallback:** `CoreType` gives every neutral-type hunter Ember cores today. With Charm, Venom, Iron, Radiant and Umbral outside the cores, spread them by type instead (Charm and Radiant: Frost, Venom and Umbral: Storm, Iron: Ember), so one core type doesn't flood.
- **`GameData.AffinityOf`:** the 13 new ids, plus any re-types picked (Gunho, golem, wraith).
- **Icons (standing rule):** `aff-iron`, `aff-radiant`, `aff-umbral` and the three status icons (Taunt, Blind, Mark) through `tools/icons/make_icons.py` and `Icons.cs`, in the same PR.
- **Tests (`CoreTests.cs`):** the test that asserts Charm and Venom are neutral against everything gets rewritten for the new triangle; add matchup tests for Iron and the pair, a save test that old core and infusion values load unchanged, and status tests for Taunt, Blind and Mark.
- **Art and specs:** the new hunters go in a new-hunters spec like `plans/hunters/new-hunters.md`, every prompt using the Rank Surge art style block word for word (dark painterly), with an A-pose model sheet per the rigging plan.
- `packages/battle` (the archived TypeScript proof of concept) is not touched.

## Next steps after the pick

1. Docs commit: this plan to 1.1 with the pick, and a DECISIONS line.
2. Code PR: types, statuses, icons, tests, re-types (no new hunters yet), with a test checklist.
3. Spec doc for the 13 new hunters (names, looks, kits, prompts) for Subarna's review.
4. Art from Subarna's Gemini images, then models, then the hunters join the game.

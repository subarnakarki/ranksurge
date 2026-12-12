# Ranksurge: battle UI, gear stats, hometown, story and upgrade looks

**Version 1.6** · history:
- 1.6 (2026-12-11): result panel layout fixed from device screenshot: panel height follows content, loot capped with "+N more", Echo bind inside the panel flow, near-opaque shade so battle HUD does not bleed through, title clear of the turn strip.
- 1.5 (2026-12-12): story voices as built (Piper voices per speaker, licenses, music ducking).
- 1.4 (2026-12-11): hunter and Echo looks as built (layers by stars and rank), Echo rank costs and shard sources; voices moved to their own task.
- 1.3 (2026-12-11): a different arena for every stage, with a full boss lair.
- 1.2 (2026-12-11): cutscenes, prologue and voices; the city is Kaelport.
- 1.1 (2026-12-11): bosses borrow from their minions; Echo rank-up looks.
- 1.0 (2026-12-11): first version, battle UI, gear stats, hometown, story outline and looks.

Plan for Subarna's Dec 11 asks. Build order: gear stats and battle bars first, then boss looks, the hometown, hunter rank-up looks, and the story once you've reviewed the outline below. Cloud save is merged; it turns on once the Unity Cloud project exists.

## 1. Battle bars and info

- **Every unit, yours and enemies:** health bar with numbers, a turn meter bar under it that fills toward their next turn, ultimate charge, and status icons (already there).
- **Turn order strip:** the next 8 turns as portraits along the top, with the acting unit highlighted. It updates when a skill pushes or pulls a turn meter.
- **Hold a unit for its sheet:** attack, defense, speed, crit chance and damage, current statuses with turns left, turn meter percent, and its type with what it's strong and weak against.
- **Skill buttons:** hold to see the full numbers: multiplier, hits, cooldown, status chance and the damage it would deal to the current target.

## 2. Gear and stats detail

- **Equip compare:** picking an item shows each stat as current, then with the item, with the change in green or red, and the change in team power.
- **Item card:** rarity, item level, main stat, each extra stat, enhance level, and what the next enhance adds and costs.
- **Hunter stats breakdown:** for each stat, the base value, what levels add, what stars and awakening add, what gear adds, and the total. A toggle shows stats without gear.
- **Best gear preview:** the auto-equip button shows the before and after for every stat before it applies.

## 3. Hometown hub

The home screen becomes the Lantern House, the guild hall Kai's team works from, on a night street in the city of Kaelport. The breach map moves behind a building.

- **Gatehouse:** opens the breach map, with a big Next breach button for the story's next step.
- **Summoning Gate:** summons and the Shard Shop.
- **Barracks:** hunters, team and gear.
- **Notice board:** daily missions, achievements and the login calendar, with badges.
- **Arena hall:** the guild ladder.
- **Kai and the team:** standing in the street, showing the current team and their looks.
- **The town grows:** lamps, banners and rebuilt shops light up as districts are cleared, so progress shows on the home screen.

## 4. Story outline for your review

Written as seasons so new districts, hunters and events can join later.

**Premise:** ten years ago the Surge split the sky over Kaelport and breaches began opening across the city. People who absorbed the Surge became hunters, ranked E to S by how much they carry. Kai is an E rank nobody expects much from, until Kai's chain blade does something no hunter has done: it binds the Echo of a fallen monster.

**Villain:** Veyra, the Hollow Herald, a former S rank who vanished inside the first breach. Veyra has been feeding the breaches to open a door for the Hollow Sun, a dead star on the other side that devours Surge.

**Kai's arc:** from a dismissed E rank, to the hunter the Association wants to control, to the one who chooses to seal the Hollow Sun even though it costs Kai's bound Echoes.

**Season 1, the seven districts:**

1. **Old Market (E):** the Goblin Warlord breach. Kai binds the first Echo, and Sera Vance's guild takes Kai in, with Narae Seol and Gunho Pyo.
2. **Harbor 7 (D):** smugglers are selling breach cores. The Moonfang Alpha guards a shipment meant for someone powerful.
3. **Subway Line 9 (C):** the Hive Knight's tunnels all point toward the city centre. The breaches are connected.
4. **Skyline Towers (B):** the Iron Colossus is built from the towers' own steel. The Hunter Association hides what it knows and questions Kai's rank.
5. **Red Spire (A):** the rival guilds fight over the Spire. Veyra appears for the first time and knows Sera.
6. **Rift Core (S):** Kai binds the Rift Sovereign's Echo and sees Veyra's plan through its memories.
7. **Hollow Sun (SS):** the Eclipse Wyrm. Kai seals the Hollow Sun, but Veyra escapes through it.

**Open threads for later seasons:**

- Where Veyra went, and what Veyra and Sera were to each other.
- Why only Kai can bind Echoes, and what the Echoes remember.
- Other cities with their own breaches: new districts and hunters arrive season by season.
- The Gate Tower, if you want it, as the climb through the sealed gate.
- Each hunter gets a short personal story that bonds and events can use.

**How it shows in the game:** a few short dialogue scenes per district with portraits, a boss intro card, and an ending scene per district. Each later season is one new map with its own scenes.

## 4b. Cutscenes, prologue and voices

The story plays as short animated scenes made in the game itself, with original art: slow pans and zooms across scenes, characters sliding in with breathing and talking motion, particle effects (Surge light, breach cracks, smoke, embers), screen flashes and shakes, music swells, and subtitles for every line. Every scene can be skipped, and you can replay any of them from the Lantern House.

- **Prologue (first launch, about 90 seconds):** the night the Surge split the sky over Kaelport, the first breaches opening, people turning into hunters, and Kai, an E rank, being laughed out of a guild hall. It ends at the Old Market breach, where the first battle starts.
- **District opening (one per district):** a pan across the district, a line from Sera or the narrator about what's wrong there, and a reveal of the boss's shadow.
- **District ending (one per district):** after the boss falls, the Echo binding (or the boss fading if the bind fails), the story beat from the outline above, and a hook into the next district.
- **Boss intro:** the boss slams in with its name card, as now, plus one voiced line.
- **Between cities (later seasons):** a travel scene across the map to the new city, reusing the same scene player.

**Voices and audio:** every line has a voice clip slot. A scene plays the clip when it exists and still works with subtitles alone, so voices can be added or replaced without touching the scenes.

- **Narrator:** calm, low and weary, like someone retelling a disaster they lived through.
- **Kai:** young, quick, dry humour that hides nerves; steadier as the seasons go on.
- **Sera Vance:** confident and warm, the guild leader; goes cold when Veyra comes up.
- **Narae Seol:** gentle and careful, the healer who notices everything.
- **Gunho Pyo:** big, slow and kind, short sentences.
- **Veyra, the Hollow Herald:** soft and almost kind, with an echo effect on the voice.
- **Bosses:** a growl or roar plus a processed line for the ones who speak (Goblin Warlord, Crimson Warlord, Rift Sovereign).

The scripts live in the game's data, so the voice lines and subtitles always match.

**As built (PR #53):** all 62 Season 1 lines have a clip, made with Piper from voices whose data allows commercial use: narrator norman, Kai mike, Sera kristin, Narae ljspeech, Gunho joe (slower, lower), Veyra alba (echo; CC BY 4.0, credited in Settings > About) and bosses john (much lower, distorted). The howl, screaming steel and dark-sun boss lines get made sounds. Music drops to a third while a voice plays. `tools/voices/make_voices.py` remakes every clip from `Story.cs` after a script change, and an edit-mode test fails if a line has no clip. Paid voices or voice actors can replace any clip later without touching the scenes.

## 4c. A different arena for every stage

Each district keeps its theme, but every stage gets its own place in it, so no two fights look the same.

- **Regular stages:** each one changes the layout, props, lighting and time of day: a market street, a collapsed stall row, a rooftop, a flooded crossing and so on, picked per stage from the district's set.
- **Boss lair (last stage of each district):** a full lair, richer than any other stage: a raised arena floor, the boss's banners or nest, broken pillars, a glowing breach behind it, extra light and particles, and its own intro camera move.
- **The map shows it:** each stage node uses its own small preview, so you can see where you're going.

## 5. Hunter rank-up looks

Each star a hunter earns adds something you can see, on the portrait, the round icon and in battle. Ranks D to S set how rich the effects are.

- **2 stars:** the weapon gets an energy edge in the hunter's colour.
- **3 stars:** armour trim and a rank crest on the card (this is also when the Hardened bonus starts).
- **4 stars:** an accessory: a cape, shoulder guard or charm, by role.
- **5 stars:** a standing aura with drifting particles in their colour.
- **6 stars (awakened):** the awakened art, a gold halo and the awakened ultimate cut-in (already built).
- **Kai** gets the same steps from Kai's own rank, E up to S, since Kai doesn't summon duplicates.

Abilities stay as they are for now: 3 stars and 6 stars already add power.

**As built (PR #41):** the first version adds layers around the body, so it works with today's art and with the 3D models later: 2★ a soft aura, 3★ a rune circle under the feet, 4★ rising sparks, 5★ a halo, 6★ light wings and a brighter rim. The same layers show on the hunter's page. Kai maps rank D to S onto the same steps. Weapon edges, trim and accessories come with the 3D hunter models, where gear is socketed on the model.

## 6. Boss looks

Every boss gets its own gear, not just a bigger body, plus a boss bar.

- **Goblin Warlord:** iron crown, cleaver and a war-paint glow.
- **Moonfang Alpha:** bone mantle and a glowing moon scar.
- **Hive Knight:** chitin lance and shield, and a queen's crest.
- **Iron Colossus:** steel spikes, chains and a molten core.
- **Crimson Warlord:** horned helm and a war banner.
- **Rift Sovereign:** a floating crown of rift shards.
- **Eclipse Wyrm:** an eclipse halo and star-scale armour.
- **In battle:** a ground aura, a boss intro slam, a named boss bar across the top, and an Echo chip that says the boss's Echo can be bound if you win (70% chance).

Each boss borrows its minions' shapes and colours (the Iron Colossus is still stone and steel like the Stone Golem) but gets its own silhouette: different proportions, its gear, and a crown, horns or halo, so it never reads as a scaled-up minion.

## 6b. Echo rank-up looks

Echoes already gain levels from battles. Today they have no stars, so this adds a rank for them, earned the same way you'd expect from a hunter, and each rank adds something visible.

- **Echo ranks:** 1 to 5, raised with Echo shards. You earn shards by beating that boss again (its breach can be replayed) and from the Shard Shop. Each rank raises its stats and level cap.
- **Rank 1 (just bound):** a ghostly version of the boss in your team's gold, with its weapon faded.
- **Rank 2:** the weapon becomes solid and glows.
- **Rank 3:** its armour pieces return, in your colours instead of the enemy's red.
- **Rank 4:** its crown, horns or halo come back, plus a standing aura.
- **Rank 5 (sworn):** a full new look, with particles and a stronger ultimate.
- **Levels:** every 10 levels the Echo's glow gets brighter, so even a low rank Echo shows its growth.

**As built (PR #41):**

- **Echo shards:** 5 for each win over the Echo's boss once it is bound, and 5 for 60 shards in the Shard Shop (you pick the Echo).
- **Rank-up cost:** 10, 20, 35 and 50 Echo shards for ranks 2 to 5.
- **Each rank:** +7% stats (+28% at rank 5) and a higher level cap: 40, 55, 70, 85, then 99.
- **Looks:** rank 1 is a gold ghost with the boss gear hidden; rank 2 brings the gear back faded; rank 3 makes it solid with an aura; rank 4 adds the rune circle and sparks; rank 5 (Sworn) adds the halo and a 20% stronger ultimate.

## 7. Backend next

Cloud save is in the game and turns on once you create the free Unity Cloud project. Purchase checks on the server come with the shop, after that.

## Result panel

Victory/defeat panel sizes to its content (anchored under the title), loot shows up to 5 rows then "+N more in your gear", buttons always below the last row, Echo bind is a row inside the panel, and the shade is near-opaque so the battle HUD stays hidden behind it.

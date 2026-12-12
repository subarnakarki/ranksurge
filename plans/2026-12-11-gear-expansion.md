# Ranksurge gear expansion

**Version 1.3** · history:

- 1.3 (2026-12-12): item 6 duo resonance built and merged in PR #52, as built below. All six gear ideas are now in the game; the playtest pass on drops and power is next.
- 1.2 (2026-12-12): item 5 type infusion built and merged in PR #50, as built below. Subarna chose to merge items 5 and 6 as their checks pass rather than wait for the playtest.
- 1.1 (2026-12-11): items 1 to 4 built in PR #42 (slots plus Relic, sets, Echo-forged gear, gear that grows), with review fixes. Items 5 (type infusion) and 6 (duo resonance) remain, in that order.
- 1.0 (2026-12-11): first version, all six ideas approved by Subarna.

## Status after PR #42

- **Done (items 1 to 4):** helm, boots and ring plus a Relic slot with an active skill; fourteen district sets (2-piece stat, 4-piece skill change); Echo-forged boss pieces with perks; weapons earn item XP and evolve with boss stones. Drops raised to 60% per monster and 3 per boss so the extra slots fill.
- **Remaining:** none of the six items (5 and 6 merged in PRs #50 and #52 on Dec 12). Shared work (item cards, compare, stat breakdown showing set/Echo/growth effects) is partly done: auto-equip and item score value set completion, forged perks and evolution stage; compare/power display of those effects is still to finish.
- **Decisions made in review:** Howl scales the skill's existing turn-meter push by 20% (a skill with no push gains none). Chain fires on single-target basics and skills only, not ultimates or Relic shots. The guaranteed Echo-forged piece pays out once per boss, including for players who cleared the boss before forged gear existed (next boss win), tracked in the save so salvaging doesn't re-arm it. Forged pieces roll a district set and count toward set pieces, like other Legendary gear. Pre-set Rare items get a set from any district, fixed by item id, so existing inventory isn't re-farmed; new drops follow their district.
- **Playtest watch:** drop economy jump (3 boss items plus Relic/forged/stone chances) and evolved Legendary power (6 substats, +15% main per stage) against future drops; inventory/salvage pressure and the power curve need a playtest pass before items 5 and 6 add more power.

Subarna picked all six ideas on Dec 11. They are built after the story scenes and stage arenas, in the order below, because each one builds on the one before.

## What gear is today

- Three slots: weapon, armour and accessory.
- Four rarities: Common, Rare, Epic and Legendary.
- Each item has a main stat from its item level and rarity, and one extra stat per rarity step (up to three): attack %, health %, defense %, speed or crit.
- Enhance to +10 for gold, salvage for gold, auto-equip with a before and after preview, and a stat compare before equipping.
- Drops: 45% per normal monster and two items per boss. A boss's Legendary is named after it.
- No sets and no special effects yet.

## 1. More slots plus a Relic

- **New slots:** helm, boots and ring, for six gear slots plus the Relic.
- **Main stats by slot:** weapon attack, armour health and defense, helm health, boots speed, ring crit, accessory a mix.
- **Relic:** a seventh slot whose item carries an active skill with its own cooldown, used from the skill bar like a fourth skill. Relics drop only from bosses and the Gate Tower.
- **Save migration:** existing items keep their slots, and the new slots start empty.

## 2. Sets that change skills

- Every item from Rare up belongs to a set, shown on the item card.
- **2 pieces:** a stat bonus (for example +15% attack).
- **4 pieces:** changes how a skill works rather than adding numbers. Examples: a heal that also clears one debuff, a single-target hit that chains to a second enemy for half damage, a shield that reflects part of the damage it absorbs.
- Each district drops its own two sets, so where you farm matters.

## 3. Echo-forged gear

- Each boss drops one signature piece built from its Echo (for example the Iron Colossus plate, the Moonfang fang charm).
- Worn while that boss's Echo is bound, the piece unlocks a move or passive tied to the boss: the Iron Colossus plate lets its wearer taunt, the Goblin Warlord cleaver adds a bleed to basic attacks.
- Gives a reason to bind every Echo and to replay boss breaches.

## 4. Gear that grows

- Weapons, and later every slot, earn item XP in battles they are worn in.
- At set milestones the item evolves: a new extra stat, a stronger main stat and a new look (glow, trim, colour), so a favourite item is kept rather than replaced.
- Evolution needs a material from boss breaches, so it paces with progress.

## 5. Type infusion

- Breaches drop Ember, Frost and Storm cores.
- Infusing a weapon with a core gives it that type's on-hit effect: Ember burns, Frost slows the target's turn meter, Storm chains a small hit to a second enemy.
- Infusion can be swapped, so a weapon can be tuned to the district being played.

**As built (PR #50):**

- Weapons only. One core infuses a weapon; a new type replaces the old one for another core of that type, so swapping always costs one core.
- Drops: each breach win has a 50% chance of one core of a random type; a boss win gives two.
- Ember: 35% chance per hit to burn for 2 turns. Frost: each hit pushes the target's turn meter back 10. Storm: a single-target hit chains to a random other enemy for 25% of the damage.
- An infused weapon scores 200 more for auto-equip. Old saves load with no infusion.
- Review fixes carried into PR #52: the infuse picker is a fixed-height centred panel. The result screen overflow was fixed by Subarna in PR #51 (content-sized panel, capped loot); PR #52 adds the core and duo rows to its height count.

## 6. Duo resonance

- Some items come in matched pairs (shown with a linked icon).
- When two hunters on the same team each wear one half, both get a shared bonus, for example both gain turn meter when either crits.
- Rewards building a team that works together, not just one strong hunter.

**As built (PR #52):**

- Four pairs, each one Accessory half and one Ring half: Twin Lanterns, Blood Oath, Mirror Aegis and Warhorns.
- The bonus needs two different hunters on the team, each wearing one half. One hunter wearing both halves gets nothing.
- Twin Lanterns: when either partner crits, both gain 10% turn meter (once per action). Blood Oath: when either lands a kill, both heal 10%. Mirror Aegis: both take 10% less damage while the other is standing. Warhorns: when either uses an ultimate, the other gains 25% turn meter.
- Drops: a boss win has a 25% chance to drop a half, Epic or better, favouring the missing half of a pair the player owns one side of.
- A duo half scores 150 more for auto-equip. Tiles show a linked pair of pink rings; the item card names the pair, its bonus, and the linked teammate or the missing half.

## Shared work

- Item cards, the compare screen and the stat breakdown show set, Echo, growth, infusion and resonance effects.
- Battle rules for the new effects live in `Ranksurge.Core` with tests, like the rest of the rules.
- Drop tables are rebalanced so the extra slots don't slow progress.

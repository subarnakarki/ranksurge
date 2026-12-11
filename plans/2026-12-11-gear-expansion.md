# Ranksurge gear expansion

**Version 1.0** · history:

- 1.0 (2026-12-11): first version, all six ideas approved by Subarna.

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

## 6. Duo resonance

- Some items come in matched pairs (shown with a linked icon).
- When two hunters on the same team each wear one half, both get a shared bonus, for example both gain turn meter when either crits.
- Rewards building a team that works together, not just one strong hunter.

## Shared work

- Item cards, the compare screen and the stat breakdown show set, Echo, growth, infusion and resonance effects.
- Battle rules for the new effects live in `Ranksurge.Core` with tests, like the rest of the rules.
- Drop tables are rebalanced so the extra slots don't slow progress.

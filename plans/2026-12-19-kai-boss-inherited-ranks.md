# Kai: boss-inherited rank evolution — 2026-12-19

**Version 1.1** (2026-12-19): Kai's card shows a rank's look only once he has
beaten that rank's boss as well as reached its level
(`GameData.KaiPortraitRank`, used by `Art.LookOf` in `App.cs`), so the
tutorial's rank-up to D keeps the E look until the Goblin Warlord falls. Review
fix on PR #174. The 3D rank models still follow level alone.
**Version 1.0** (2026-12-19): first version. Brings the approved design
proposal into the repo and puts its portraits in the game (PR #174).

Owner's instructions:
- 2026-12-18: Kai is the unique protagonist. Every rank-up comes from beating a
  stage boss, and he inherits something from that boss: a visible trait in his
  look and a signature ability. Each rank should read as a different character,
  and by S he has more abilities than any hunter in the game (everyone else has
  exactly 3: basic, skill, ultimate). Subarna approved the direction and the fix
  pass the same day.
- 2026-12-19: "Update the PR 174 to also include those", choosing to **replace
  Kai's cut-ins** with the evolved portraits, and "review all the storylines
  and Kai's hunter description and everything else" so they include this
  design.

## The mechanism (already canon)

Story.cs's Old Market ending: "Kai's chain blade drank in its Echo." An Echo is
"a ghost of the boss in your gold" (EchoRank.cs). So the story already has each
boss's Echo binding into Kai's chain. This design makes the binding *visible*:
each Echo plates, grows or scars itself onto his gear and dagger, and teaches
him the ability it carried. His face, hair (black with the copper-amber
streak) and amber eyes never change. Only what the bosses have done to him
changes.

## Rank → boss

From the game's own data (Story.cs / GameData.cs chapter order and the locked
v4 Kai rank map: E→S costs 15 Surge Sigils and only 13 exist before Ch.7, so A
is the highest honest rank entering Hollow Sun and S is earned from its boss).

| Rank-up | Boss defeated | Chapter |
|---|---|---|
| E → D | Goblin Warlord | Ch.1 Old Market |
| D → C | Moonfang Alpha | Ch.2 Harbor 7 |
| C → B | Hive Knight | Ch.3 Subway Line 9 |
| B → A | Iron Colossus | Ch.4 Skyline Towers |
| (stays A) | Crimson Warlord | Ch.5 Red Spire: its Echo layers into the A look |
| (stays A) | Rift Sovereign | Ch.6 Rift Core: its Echo layers into the A look |
| A → S | Eclipse Wyrm | Ch.7 Hollow Sun (ending only) |

## Per-rank design

Each rank keeps every earlier trait and adds its own on top.

- **E, The Rookie** (no boss yet). Patched olive jacket, rust-red scarf, patched
  cargos, steel kneepads, lace-up boots. Battered rusty short blade; plain iron
  chain on his right wrist, barely sparking gold. Kit as shipped: Chain Lash ·
  Surge Hook · Tether Storm.
- **D, Warlord's Iron** (Goblin Warlord). One spiked pauldron of goblin-forged
  dark iron on the right shoulder over new black leathers, green-gold verdigris
  in its seams; a sliver of the Warlord's gold crown melted into his belt
  buckle. Dagger reforged in goblin iron: darker steel, jagged serrated spine,
  still a **short broad dagger**; heavier war-forged iron chain.
  Ability: **Warlord's Sweep** (skill), a cleaver arc that hits the whole front
  rank and shreds shields.
- **C, Moonfang** (Moonfang Alpha). Black wolf-pelt mantle threaded with the
  Alpha's glowing orange ember cracks; a silver crescent mark on the back of his
  chain hand. Blade curves like a fang; chain links carry ember cracks.
  Ability: **Moonfang Rush** (skill), a lunar dash that rakes one enemy three
  times and gains turn meter.
- **B, Hive Chitin** (Hive Knight). Segmented purple-bronze chitin over his left
  forearm and shoulder, green ichor light in the seams. Chitin guard, ichor light
  along the fuller. Ability: **Hiveguard Swarm** (skill), the plates lift off as
  a team shield that bursts when broken: damage plus Venom on every attacker.
- **A, Colossus Core** (Iron Colossus, with the Crimson Warlord and Rift
  Sovereign echoes). Sky-blue Colossus core burning in the chest plate, colossus
  steel down his right side, a riveted steel right gauntlet; crimson war-banner
  sash with a skull clasp (Crimson Warlord); violet rift-light seams in the long
  coat and a small violet rift shard inlaid in the dark pauldron (Rift
  Sovereign). Blue core in the dagger's guard; runes veined blue; chain fully
  gold. The A portrait is the late-A look, walking into Hollow Sun.
  Ability: **Colossus Slam** (skill), heavy single-target damage plus stun.
  Passives: **Warlord's Hunger** (bonus damage to enemies under 30% HP) and
  **Riftwalk** (the chain ignores guard position).
- **S, Eclipse Wyrm** (Eclipse Wyrm). Iridescent black-gold wyrm-scale mantle;
  behind his head the chain halo becomes an eclipse, a black sun-disc ringed by
  gold chains; an eclipse core in the chest. **Full gold dagger and gold
  chains** (standing rule), the blade a wyrm's fang with a black core.
  Every earlier trait returns in black and gold. Ultimate: **Hollow Sunfall**,
  Tether Storm grown into a boss ultimate: every enemy bound in gold chain under
  the black sun, heavy Surge damage plus Bind.

### Full S kit (design): 9 abilities

| Slot | Ability | Source |
|---|---|---|
| Basic | Chain Lash | base |
| Skill | Surge Hook | base |
| Skill | Warlord's Sweep | Goblin Warlord (D) |
| Skill | Moonfang Rush | Moonfang Alpha (C) |
| Skill | Hiveguard Swarm | Hive Knight (B) |
| Skill | Colossus Slam | Iron Colossus (A) |
| Passive | Warlord's Hunger | Crimson Warlord (A era) |
| Passive | Riftwalk | Rift Sovereign (A era) |
| Ultimate | Tether Storm → Hollow Sunfall at S | base, ascended by Eclipse Wyrm |

## What this PR changes (PR #174)

- **Portraits:** the six evolved portraits replace `kai-cutin.png` (E) and
  `kai-{d,c,b,a,s}-cutin.png`. Sources are 1376 × 1824 (3:4), resized to
  721 × 956 like the rest of PR #174 (height 956, aspect kept, no crop). Kai-S
  is now 721 wide too (it was 525). The round framing for all six was
  re-measured on the new files (`tools/art/framing.json` and `Art.cs`
  `_framing`) and checked with a proof render of the crop.
- **Story** (`Story.cs`): each of the seven boss endings gains one narrator line
  naming what Kai inherits, right after the boss's last words. The Skyline
  ending now reads "last season's E rank", since Kai is B by then. The Rift Core
  memory line is split around the new line. Voice clips for every ending scene
  were regenerated with `tools/voices/make_voices.py end-` (7 new clips; the
  inserted lines shift every later clip number). The tool's model URL had `en/`
  twice and is fixed.
- **Hunter card** (`GameData.cs`): Kai's lore no longer calls him "a B-Rank
  hunter" (he starts at E) and says each boss leaves its mark; his `look`
  describes the rank-by-rank trophies.
- **Docs:** this plan, a sync addendum in `plans/hunters/kai.md`, a README row
  and a DECISIONS line.

## Not in this PR (next steps)

- **The extra abilities.** The kit in GameData stays the shipped three; skill
  descriptions are unchanged, so the game claims nothing it does not do. Adding
  per-rank skills, passives and the Hollow Sunfall ultimate needs combat
  engine work (more than one Skill slot, passives, rank-gated kits, AI and
  parity sim), new skill FX, and an icon per ability (icons rule). The story
  names two of them as flavour ("learned the Warlord's sweep", "learned to
  strike through rifts").
- **3D models.** Kai's six rank models were built from the Dec 15 portraits and
  do not have the boss traits. Portraits and models no longer match until the
  models are regenerated from the A-pose references (`kai-*-apose.png`, not in
  the repo yet). The model QA rules apply to that PR.
- **Key art and icon** (`kai-key.jpg`, app icon) are unchanged.

## Verification

- Proof render of the six round crops from the new framing (in the PR).
- Local gate: `GameCheck`, `CoreTests`, `UgsCheck` must build with 0 errors.
- Edit-mode tests (CI): `StoryTests` and `VoiceClipTests` cover the new lines
  and clips; `PortraitRoundTests` covers the runtime round.
- The in-engine look on device is Subarna's gate.

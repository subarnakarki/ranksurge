using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>One system explained once, when it first matters.</summary>
    public sealed class Tip
    {
        public string id, title, body, where;
        /// <summary>True once the system matters to this save. Battle tips are shown by the battle screen instead.</summary>
        public Func<PlayerSave, bool> unlocked;
        public bool battle;
    }

    /// <summary>
    /// The tutorial tips, in teaching order (see plans/2026-12-12-tutorials.md). A tip unlocks from the save,
    /// shows once on the next Lantern House or map visit, and stays readable in the Handbook.
    /// </summary>
    public static class Tips
    {
        public const string TurnBar = "turn-bar", Statuses = "statuses";
        public const int EnhanceGold = 2000, ShopShards = 30;

        static bool Any(PlayerSave s, Func<GearItem, bool> f) => s.inventory != null && s.inventory.Any(f);

        public static readonly Tip[] All =
        {
            new Tip { id = "gear", title = "New gear", where = "Hunters, then a hunter's gear tab",
                body = "Gear drops from breaches. Tap a slot to pick an item, or tap Auto-equip best to put on the best set. Compare stats shows what changes before you equip.",
                unlocked = s => Any(s, g => !g.Equipped) },
            new Tip { id = "enhance", title = "Enhance your gear", where = "Hunters, then tap an equipped item",
                body = "Spend gold to enhance an item up to +10. Each level raises its main stat, and the cost grows with each level.",
                unlocked = s => s.gold >= EnhanceGold && Any(s, g => g.Equipped) },
            new Tip { id = "skills", title = "Skill books", where = "Hunters, then a hunter's skills tab",
                body = "Skill books upgrade a hunter's skills and make them stronger. Spend them on the hunters you use most.",
                unlocked = s => s.skillBooks > 0 },
            new Tip { id = "energy", title = "Energy for replays", where = "The energy meter at the top of Lantern House and the map",
                body = "Replaying a breach you've cleared uses energy, by hand or on Auto. First clears are always free. Energy comes back over time, and you can refill it with crystals or a free refill from the daily chest.",
                unlocked = s => s.cleared >= 2 },
            new Tip { id = "sets", title = "Gear sets", where = "Hunters, then tap a set item",
                body = "Rare and better gear belongs to a district set. Two pieces give a bonus stat. Four pieces change how one of the hunter's skills works.",
                unlocked = s => Any(s, g => GearSets.Get(g.set) != null) },
            new Tip { id = "relic", title = "Relics", where = "Hunters, then the Relic slot",
                body = "A Relic is a seventh gear slot with its own active skill. In battle it shows next to the hunter's skills and has its own cooldown.",
                unlocked = s => Any(s, g => g.slot == GearSlot.Relic) },
            new Tip { id = "grow", title = "Weapons that grow", where = "Hunters, then tap a weapon",
                body = "Weapons earn growth as you fight. When the bar is full, spend Evolve stones from bosses to evolve it. Each stage makes it stronger.",
                unlocked = s => s.evolveStones > 0 || Any(s, g => GearGrowth.Grows(g) && g.growXp > 0) },
            new Tip { id = "forged", title = "Echo-forged gear", where = "Hunters, then tap the forged item",
                body = "Bosses drop gear forged from their echo. It carries a perk only forged gear has, like a chance to set the target burning. The first one from each boss is guaranteed.",
                unlocked = s => Any(s, g => !string.IsNullOrEmpty(g.forged)) },
            new Tip { id = "infusion", title = "Type infusion", where = "Hunters, then tap a weapon, then Infuse",
                body = "Breaches drop Ember, Frost and Storm cores. Spend one to infuse a weapon: Ember burns, Frost slows the turn bar, Storm hits a second enemy. You can swap later.",
                unlocked = s => s.cores != null && s.cores.Sum() > 0 },
            new Tip { id = "duo", title = "Duo resonance", where = "Hunters, then the ring or accessory slot",
                body = "Some rings and accessories come in pairs. Put one half on each of two teammates and both get a shared bonus. One hunter wearing both gets nothing.",
                unlocked = s => Any(s, g => Resonance.Get(g.duo) != null) },
            new Tip { id = "echoes", title = "Echoes", where = "Hunters, at the end of the list",
                body = "A bound boss echo fights for you like a hunter. Put it in your team of four, level it up and use its skills.",
                unlocked = s => s.echoes != null && s.echoes.Count > 0 },
            new Tip { id = "echo-rank", title = "Echo ranks", where = "Hunters, then tap an Echo",
                body = "Beat an Echo's boss again to earn its shards. Enough shards raise the Echo's rank: better stats, a higher level cap and, at rank 5, 20% more power on its strongest move.",
                unlocked = s => s.echoes != null && s.echoes.Any(e => e.shards > 0 || e.tier > 1) },
            new Tip { id = "shop", title = "The Shard Shop", where = "Lantern House, Shard Shop",
                body = "Extra copies of a hunter at max stars turn into shards. Spend them in the Shard Shop on hunters, Echo shards, skill books and gear.",
                unlocked = s => s.shards >= ShopShards },
            new Tip { id = "missions", title = "Missions", where = "Missions tab, or the notice board in the Lantern House",
                body = "Missions and daily quests pay crystals for things you do anyway: clearing breaches, summoning and upgrading. Check them after a session.",
                unlocked = s => s.cleared >= 2 },
            new Tip { id = "expeditions", title = "Expeditions", where = "Lantern House, tap the Lantern House",
                body = "Hunters who aren't on the team can go on 2, 4 or 8 hour trips. They come back with gold, Evolve stones, cores and XP, and 8 hour trips also bring a skill book.",
                unlocked = s => Expeditions.Unlocked(s) && Expeditions.Bench(s).Count > 0 },
            new Tip { id = TurnBar, title = "The turn bar", battle = true,
                body = "The strip at the top shows who acts next. Faster units fill their bar sooner. Some skills push an enemy's bar back or pull an ally's forward.",
                unlocked = s => s.stats != null && s.stats.battles >= 1 },
            new Tip { id = Statuses, title = "Status effects", battle = true,
                body = "The small icons on a unit are status effects, like Burn, Stun or Defense Down. They wear off after a few turns. Hold a unit to see its full stats.",
                unlocked = s => true },
        };

        public static Tip Get(string id) => All.FirstOrDefault(t => t.id == id);

        public static bool Seen(PlayerSave s, string id) => s.tipsSeen != null && s.tipsSeen.Contains(id);

        public static void Mark(PlayerSave s, string id)
        {
            if (s.tipsSeen == null) s.tipsSeen = new List<string>();
            if (!s.tipsSeen.Contains(id)) s.tipsSeen.Add(id);
        }

        /// <summary>The next town tip to show: the first in teaching order that is unlocked and unseen, or null.</summary>
        public static Tip Next(PlayerSave s) => All.FirstOrDefault(t => !t.battle && !Seen(s, t.id) && t.unlocked(s));

        /// <summary>Tips for the Handbook: every one seen or unlocked, in teaching order.</summary>
        public static List<Tip> Handbook(PlayerSave s) => All.Where(t => Seen(s, t.id) || (!t.battle && t.unlocked(s))).ToList();

        /// <summary>Settings' "Show tips again".</summary>
        public static void Reset(PlayerSave s) => s.tipsSeen = new List<string>();
    }
}

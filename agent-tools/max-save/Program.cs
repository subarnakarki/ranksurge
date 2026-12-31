// Prints a backup code for a test account: every hunter and Echo maxed, best gear for everyone, lots of currency, Normal and
// Medium finished so every mode and Hard are open. For testing only: load it under "Load a backup" in Settings.
//   dotnet run -c Release --project agent-tools/max-save -- <out.txt> [level, default 90]
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Ranksurge.Core;

static class Program
{
    const int Gold = 500_000_000, Crystals = 5_000_000, SpareCopies = 3;
    // The best level any breach drops: the last one on Hard.
    static readonly int ItemLevel = Difficulties.RewardLevel(GameData.Districts.Length - 1, GameData.BreachesPerDistrict - 1, Difficulty.Hard);
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

    static double Best(SubStat k) => k == SubStat.Crit ? 0.05 : k == SubStat.Spd ? 4 : k == SubStat.DefPct ? 10 : 8;

    static GearItem Make(PlayerSave s, Rng rng, GearSlot slot, string set, SubStat[] subs)
    {
        var it = Gear.RollItem(rng, ItemLevel, minRarity: 3, slot: slot);
        it.id = "max" + ++s.gearCounter;
        if (slot != GearSlot.Relic) it.set = set;
        it.subs = subs.Select(k => new SubRoll { stat = k, value = Best(k) }).ToList();
        it.enhance = Gear.MaxEnhance;
        it.locked = true;
        s.inventory.Add(it);
        if (GearGrowth.Grows(it))
        {
            it.growXp = GearGrowth.Thresholds[GearGrowth.MaxStage - 1];
            while (it.stage < GearGrowth.MaxStage) GearGrowth.Evolve(s, it.id, rng);
        }
        return it;
    }

    static int Main(string[] args)
    {
        int level = args.Length > 1 ? int.Parse(args[1]) : 90;
        var rng = new Rng(90);
        var s = Progression.NewSave(Crystals);
        s.gold = Gold;
        s.inventory.Clear();
        s.hunters = GameData.Hunters.Keys.Where(id => id != "kai").Select(id => new HunterProgress { id = id, level = level, stars = Ascension.MaxStars, skillLevels = new[] { 5, 5, 5 } }).ToList();
        s.kai.level = level; s.kai.skillLevels = new[] { 5, 5, 5 }; s.kai.unspentPoints = (level - 1) * GameData.StatPointsPerLevel;
        s.cleared = s.clearedMedium = Difficulties.Total;
        s.tutorialStep = (int)TutorialStep.Done; s.tutorialDone = true; s.guideSeen = 255;
        s.tipsSeen = Tips.All.Select(t => t.id).ToList();
        s.storySeen = GameData.Districts.SelectMany((_, d) => new[] { Story.OpeningId(d), Story.EndingId(d) }).Append("prologue").ToList();
        Progression.BindMissed(s, rng);
        foreach (var e in s.echoes) { e.tier = EchoRank.MaxTier; e.level = level; e.skillLevels = new[] { 5, 5, 5 }; }
        s.forgedClaimed = s.echoes.Select(e => e.id).Where(id => EchoForge.Of(id) != null).ToList();

        s.evolveStones = 1_000_000;
        // Attack, crit and speed for fighters; health and defence for those who heal or shield.
        var fight = new[] { SubStat.AtkPct, SubStat.Crit, SubStat.Spd };
        var guard = new[] { SubStat.HpPct, SubStat.DefPct, SubStat.Spd };
        foreach (var key in Progression.RosterKeys(s))
        {
            var def = Progression.UnitDefOf(s, key);
            bool support = Battle.SkillsFor(def).Any(k => k.kind == SkillKind.Heal || k.kind == SkillKind.Shield);
            int n = 0;
            foreach (var slot in Gear.Slots)
            {
                string set = support ? (n < 4 ? "mender" : "rail") : n < 4 ? "eclipse" : "oath";
                Make(s, rng, slot, set, support ? guard : fight).equippedBy = key;
                n++;
            }
        }
        // Spares in the stash: every slot of every set.
        foreach (var set in GearSets.All)
            foreach (var slot in Gear.Slots.Where(x => x != GearSlot.Relic))
                for (int i = 0; i < SpareCopies; i++) Make(s, rng, slot, set.id, i == 1 ? guard : fight);
        s.evolveStones = 999; s.shards = 9999; s.skillBooks = 999; s.sTickets = 50; s.sigils = 50;
        s.cores = new[] { 0, 999, 999, 999 };

        // Read back through the game's own door, as the phone will.
        var code = SaveCode.Encode(JsonSerializer.Serialize(s, Fields));
        var back = JsonSerializer.Deserialize<PlayerSave>(SaveCode.Decode(code), Fields);
        Progression.Migrate(back);
        Progression.Validate(back);
        if (back.hunters.Count != s.hunters.Count || back.inventory.Count != s.inventory.Count || back.echoes.Count != s.echoes.Count) throw new Exception("The game drops part of this save");
        if (back.hunters.Any(h => h.level != level || h.stars != Ascension.MaxStars) || back.gold != Gold || back.crystals != Crystals) throw new Exception("The game changes this save");
        if (Progression.StashCount(back) >= Progression.StashWarnAt) throw new Exception("The stash is too full");
        int fights = 0;
        for (int i = 0; i < 20; i++)
        {
            Battle.Run(Progression.TeamSetup(back, i % 7, i % 4, i, null, i % 2 == 0 ? Difficulty.Medium : Difficulty.Normal));
            fights++;
        }
        var worst = back.inventory.GroupBy(g => ItemRank.Of(g)).Select(g => g.Key + ": " + g.Count());
        File.WriteAllText(args[0], code);
        Console.WriteLine($"{back.hunters.Count} hunters and Kai at {level}, {back.echoes.Count} Echoes, {back.inventory.Count} items ({Progression.StashCount(back)} spare; ranks {string.Join(", ", worst)}), " +
            $"team power {Progression.TeamPower(back):N0}, {fights} fights played, code {code.Length:N0} characters");
        return 0;
    }
}

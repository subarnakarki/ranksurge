// Fills a stash with nothing but Legendary drops, on the real drop rules, and shows how a 'how well did it roll' rank would split it
// and what a rule for selling would take (plans/2026-12-24-team-and-gear-review.md). Ranks, upgrades and selling are the game's own (Core/ItemRank, GearFit, Selling).
//   dotnet run -c Release --project agent-tools/stash-sim -- <hunters> <kai level> <hunter level> <district 0-6> [pieces] [seed] [out.json] [hunter:Slot to leave empty]
//   e.g. -- kai,haru,noelle,toma,mina,doha,yuna,aya,lio,jax 38 34 2 560 7 gear.json haru:Helm
// out.json holds each hunter's worn gear, the choices for each slot and the sell counts, which the UI mocks draw.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Ranksurge.Core;
static class Program
{
    static readonly string Letters = "DCBAS";
    static int Rank(GearItem g) => (int)ItemRank.ForSelling(g) - 1;

    static int Main(string[] a)
    {
        if (a.Length < 4) { Console.WriteLine("usage: <hunters> <kai level> <hunter level> <district 0-6> [pieces] [seed] [out.json]"); return 1; }
        var all = a[0].Split(','); int district = int.Parse(a[3]), want = a.Length > 4 ? int.Parse(a[4]) : 560; var rng = new Rng(a.Length > 5 ? uint.Parse(a[5]) : 7);
        var odds = new int[5]; for (int i = 0; i < 200000; i++) odds[Rank(Gear.RollItem(rng, 30, true, "Boss", 3))]++;
        Console.WriteLine("Legendary drops by rank, 200,000 rolls: " + string.Join("  ", Enumerable.Range(0, 5).Reverse().Select(r => $"{Letters[r]} {odds[r] / 2000.0:0.0}%")));
        var s = Progression.NewSave(); s.inventory.Clear(); s.kai.level = int.Parse(a[1]); s.cleared = (district + 1) * GameData.BreachesPerDistrict;
        foreach (var id in all.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id });
        foreach (var h in s.hunters) h.level = int.Parse(a[2]);
        s.team = all.Take(4).ToList();
        void Farm(int pieces, int from)
        {
            for (int n = 0; Progression.StashCount(s) < pieces; n++)
            {
                int d = from + n % (district + 1 - from); int L = GameData.BreachLevel(d, GameData.BreachesPerDistrict - 1);
                s.inventory.AddRange(Gear.RollLoot(rng, L, new[] { true }, GameData.Districts[d].bossName, d).Where(g => g.rarity == 3));
            }
        }
        Farm(260, 0); foreach (var k in all) Progression.AutoEquip(s, k); Farm(want, Math.Max(0, district - 1));
        if (a.Length > 7) { var h = a[7].Split(':'); foreach (var g in s.inventory.Where(g => g.equippedBy == h[0] && g.slot.ToString() == h[1]).ToList()) s.inventory.Remove(g); }
        var stash = s.inventory.Where(g => !g.Equipped).ToList(); var plain = stash.Where(g => !Progression.IsSpecial(g)).ToList();
        var keepFor = Selling.BestUpgrades(s, true); var fits = all.Select(k => new GearFit(s, k)).ToList();
        Console.WriteLine($"{stash.Count} in the stash, {stash.Count - plain.Count} special, {plain.Count(g => fits.Any(f => f.Gain(g) > 0))} plain ones beat something worn, {keepFor.Count} are some hunter's best upgrade");
        Console.WriteLine("in the stash by rank: " + string.Join("  ", Enumerable.Range(0, 5).Reverse().Select(r => $"{Letters[r]} {stash.Count(g => Rank(g) == r)}")));
        for (int r = 0; r < 5; r++) { var go = Selling.List(s, new SellRule { upTo = (ItemGrade)(r + 1) }, keepFor); Console.WriteLine($"  sell {Letters[r]} and below, keeping each hunter's best upgrade: {go.Count} pieces, {go.Sum(Gear.SalvageValue):N0} gold"); }
        if (a.Length < 7) return 0;
        double[] V(StatBlock b) => new[] { b.hp, b.atk, b.def, b.spd, b.crit };
        // Short rows: id, slot, name, level, rank 0-4, main stats, extra stats as [stat, value], set, who wears it, score, gold, enhance cost, whose best upgrade.
        object[] Row(GearItem g) => new object[] { g.id, (int)g.slot, g.name, g.itemLevel, Rank(g), V(Gear.ItemStats(g)), g.subs.Select(x => new[] { (int)x.stat, x.value }), g.set ?? "", g.equippedBy ?? "", Gear.ItemScore(g), Gear.SalvageValue(g), Gear.EnhanceCost(g), keepFor.TryGetValue(g, out var f) ? string.Join(" ", f) : "" };
        var outp = new { limit = Progression.StashLimit, items = s.inventory.Select(Row), sets = GearSets.All.Where(x => s.inventory.Any(g => g.set == x.id)).ToDictionary(x => x.id, x => new object[] { x.name, (int)x.two.stat, x.two.value, GearSets.EffectText(x.four) }),
            hunters = all.ToDictionary(k => k, k => new { stats = V(Progression.TotalStats(s, k)), bare = V(Progression.BaseStats(s, k)), best = Gear.BestGear(Progression.AutoEquipPool(s, k)).Select(g => g.id), bestStats = V(StatDetail.WithBestGear(s, k)) }) };
        File.WriteAllText(a[6], JsonSerializer.Serialize(outp, new JsonSerializerOptions { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); return 0;
    }
}

// Checks that "better gear" is better. Two copies of one team share the same made-up stash: one is dressed by the old fixed points, one by
// what each stat is worth to the hunter (Core GearWorth). They fight each other, taking turns to be the player's side.
//   dotnet run -c Release --project agent-tools/gear-check -- [stashes per level] [fights per stash] [first seed]
// Also takes single "Better" offers and counts how often the hunter's power, and attack with crit, go down.
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Ranksurge.Core;
static class Program
{
    static readonly string[][] Teams = { new[] { "kai", "haru", "doha" }, new[] { "kai", "mina", "jax" }, new[] { "yuna", "lio", "noelle" } };
    static PlayerSave Make(int level, uint seed, int pieces)
    {
        var rng = new Rng(seed); var s = Progression.NewSave(); s.inventory.Clear(); s.kai.level = level; var team = Teams[seed % Teams.Length];
        int d = Enumerable.Range(0, 7).OrderBy(i => Math.Abs(GameData.BreachLevel(i, 3) - level)).First(); s.cleared = (d + 1) * GameData.BreachesPerDistrict;
        foreach (var id in team.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id }); foreach (var h in s.hunters) h.level = level;
        s.team = team.Append("").ToList();
        for (int n = 0; s.inventory.Count < pieces; n++) { int at = Math.Max(0, d - n % 2); s.inventory.AddRange(Gear.RollLoot(rng, GameData.BreachLevel(at, 3), new[] { true, false }, GameData.Districts[at].bossName, at)); }
        int k = 0; foreach (var g in s.inventory) g.id = "g" + k++; return s;
    }
    static List<UnitDef> Dressed(int level, uint seed, int pieces, bool old)
    {
        var s = Make(level, seed, pieces);
        foreach (var key in s.team.Where(x => x != "")) Progression.AutoEquip(s, key, old ? Gear.BestGear(Progression.AutoEquipPool(s, key)) : Progression.BestGear(s, key));
        return s.team.Where(x => x != "").Select(k => Progression.UnitDefOf(s, k)).ToList();
    }
    static void Main(string[] a)
    {
        int stashes = a.Length > 0 ? int.Parse(a[0]) : 400, fights = a.Length > 1 ? int.Parse(a[1]) : 20; uint first = a.Length > 2 ? uint.Parse(a[2]) : 100;
        var line = ""; double total = 0; int[] levels = { 5, 12, 30, 50, 72 };
        foreach (int level in levels)
        {
            int won = 0, all = 0; var gate = new object();
            Parallel.For(0, stashes, i =>
            {
                uint seed = first + (uint)i; int w = 0, n = 0; var now = Dressed(level, seed, 60, false); var was = Dressed(level, seed, 60, true);
                for (int f = 0; f < fights; f++)
                {
                    bool flip = f % 2 == 1;
                    var r = Battle.Run(new BattleSetup { seed = 1000 + f * 7919L, allies = flip ? was : now, enemies = flip ? now : was }).winner; n++; if (r == (flip ? Side.Enemy : Side.Ally)) w++;
                }
                lock (gate) { won += w; all += n; }
            });
            string Offers(bool old)
            {
                int offers = 0, power = 0, hit = 0; double gain = 0;
                for (uint seed = 1; seed <= 40; seed++)
                {
                    var s = Make(level, seed, 60); foreach (var k in s.team.Where(x => x != "")) Progression.AutoEquip(s, k, old ? Gear.BestGear(Progression.AutoEquipPool(s, k).Take(25)) : Gear.BestGear(Progression.AutoEquipPool(s, k).Take(25), GearWorth.For(s, k)));
                    foreach (var k in s.team.Where(x => x != ""))
                    {
                        var fit = old ? new GearFit(Progression.GearOf(s, k)) : new GearFit(s, k); var before = Progression.TotalStats(s, k); double p0 = StatDetail.Power(before);
                        foreach (var g in s.inventory.Where(g => !g.Equipped).Where(g => fit.Gain(g) > GearFit.Near))
                        {
                            var after = StatDetail.WithItem(s, k, g); offers++; double p1 = StatDetail.Power(after); if (p1 < p0) power++; gain += p1 / p0 - 1;
                            if (p1 < p0 && after.atk * (1 + 0.6 * after.crit) * after.spd < before.atk * (1 + 0.6 * before.crit) * before.spd) hit++;
                        }
                    }
                }
                return offers == 0 ? "no offers" : $"{offers} offers, power down in {100.0 * power / offers:0}% (damage down too in {100.0 * hit / offers:0}%), average {100 * gain / offers:+0.0;-0.0}%";
            }
            total += 100.0 * won / all; line += $" {level}:{100.0 * won / all:0.0}"; Console.WriteLine($"level {level}: the new choice beats the old in {100.0 * won / all:0.0} of 100 ({all} fights)\n   old points: {Offers(true)}\n   new points: {Offers(false)}");
        }
        Console.WriteLine(line + $"  average {total / levels.Length:0.0} with crit share {GearWorth.CritShare}, speed share {GearWorth.SpdShare}");
    }
}

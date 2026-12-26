// Plays one Normal breach on Auto, on the real rules, and writes what every fighter did as JSON: the numbers behind the
// battle report mocks (plans/2026-12-26-battle-report.md). No gear but Kai's starter blade, and level 1 skills.
//   dotnet run -c Release --project agent-tools/battle-report -- <team> <kai level> <hunter level> <district 0-6> <breach 0-3> <seed|win|loss> [out.json] [arena=easy|even|hard] [repeat=N]
//   e.g. -- kai,haru,doha,mina 38 34 2 3 win hive.json      win / loss: the first seed from 1 that ends that way
//   arena=even  fights a rival guild from the arena ladder instead of the breach; the breach only says how far the player is
//   repeat=5    repeats a cleared breach the way the game's repeat button does, levels gained on the way included: one list of fighters per run
// The counting is the game's own: FightTotals in Core/BattleReport.cs.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Ranksurge.Core;

static class Program
{
    static PlayerSave Save(string[] team, int kai, int level, int district, int breach)
    {
        var s = Progression.NewSave(); s.kai.level = kai; s.cleared = district * GameData.BreachesPerDistrict + breach;
        foreach (var id in team.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id });
        foreach (var h in s.hunters) h.level = level;
        s.team = team.ToList(); return s;
    }

    static FightTotals Play(BattleSetup setup) => FightTotals.Of(Battle.Run(setup));

    static Dictionary<string, T> Named<K, T>(Dictionary<K, T> d) => d.ToDictionary(x => x.Key.ToString(), x => x.Value);

    static object Json(FighterTotals f) => new
    {
        f.id, key = f.defId, f.name, side = f.side.ToString(), type = f.affinity.ToString(), f.boss, hunter = f.Hunter, f.level, f.fell, f.dealt, f.taken, f.blocked, f.reflected, f.healed, f.healOver, f.healGot, f.shield, f.shieldGot,
        overTime = f.ticks.Values.Sum(), f.hits, f.crits, f.kills, turns = f.acted, f.lost, f.cost, f.missed, f.madeMiss, f.cleansed, f.pushed, f.gained, f.best, f.bestMove, f.bestOn,
        moves = f.moves.ToDictionary(m => m.Key, m => new { m.Value.used, m.Value.damage, m.Value.healed, m.Value.shield }), from = f.from.Concat(Named(f.fromStatus)).ToDictionary(x => x.Key, x => x.Value), ticks = Named(f.ticks), gave = Named(f.gave), got = Named(f.got),
    };

    // Nothing may go missing: what one side dealt is what the other took.
    static bool Balanced(List<FighterTotals> rows)
    {
        foreach (var s in new[] { "Ally", "Enemy" })
        {
            double dealt = rows.Where(x => x.side.ToString() == s).Sum(x => x.dealt), taken = rows.Where(x => x.side.ToString() != s).Sum(x => x.taken);
            if (Math.Abs(dealt - taken) > 1) { Console.Error.WriteLine($"{s} dealt {dealt:0} but the others took {taken:0}"); return false; }
        }
        return true;
    }

    static void Print(List<FighterTotals> rows)
    {
        foreach (var x in rows) Console.Error.WriteLine($"  {x.name,-18} dealt {x.dealt,7:0} taken {x.taken,7:0} blocked {x.blocked,6:0} healed {x.healed,6:0}+{x.healOver:0} shield {x.shield,6:0} crit {x.crits}/{x.hits} kills {x.kills} fell {x.fell} lost {x.lost} cost {x.cost} miss {x.missed} gave [{string.Join(" ", x.gave.Select(g => $"{g.Key}{g.Value}"))}] got [{string.Join(" ", x.got.Select(g => $"{g.Key}{g.Value}"))}]");
    }

    static int Main(string[] all)
    {
        string Option(string k) => all.FirstOrDefault(x => x.StartsWith(k + "="))?.Substring(k.Length + 1);
        string arena = Option("arena"); int repeat = int.Parse(Option("repeat") ?? "0");
        var a = all.Where(x => !x.Contains('=')).ToArray();
        if (a.Length < 6) { Console.Error.WriteLine("usage: <team> <kai level> <hunter level> <district 0-6> <breach 0-3> <seed|win|loss> [out.json] [arena=easy|even|hard] [repeat=N]"); return 1; }
        int d = int.Parse(a[3]), br = int.Parse(a[4]); const string Today = "2026-12-26";
        PlayerSave Fresh() => Save(a[0].Split(','), int.Parse(a[1]), int.Parse(a[2]), d, br);
        bool fixedSeed = long.TryParse(a[5], out long seed); if (!fixedSeed) seed = 0;
        bool want = a[5] != "loss"; object data;
        for (int tries = 0; ; tries++)
        {
            if (tries == 5000) { Console.Error.WriteLine($"no {a[5]} in 5,000 fights"); return 1; }
            if (!fixedSeed) seed++;
            var save = Fresh(); var where = new { district = GameData.Districts[d].name, breach = br };
            if (repeat > 0)
            {
                save.cleared++; Energy.Tick(save, Energy.Now()); save.energy.amount = Math.Max(save.energy.amount, Energy.Cost(d, br) * repeat); var rng = new Rng(seed); var total = new RepeatOutcome(); var runs = new List<object>(); var rows = new List<List<FighterTotals>>();
                for (int i = 0; i < repeat; i++)
                {
                    var one = Play(Progression.TeamSetup(save, d, br, seed + 7919L * (i + 1)));
                    if (!Balanced(one.fighters)) return 1;
                    var o = Progression.FinishBreach(save, d, br, one.won ? Side.Ally : Side.Enemy, rng, Today);
                    runs.Add(new { won = o.won, one.turns, units = one.fighters.Select(Json) }); rows.Add(one.fighters);
                    total.runs++; total.energySpent += o.energySpent; if (!o.won) break;
                    total.wins++; total.gold += o.gold; total.xp += o.xp; total.crystals += o.crystals; total.kaiLevelsGained += o.kaiLevelsGained; total.loot.AddRange(o.loot);
                    total.stones += o.stones; total.dailyQuestCrystals += o.dailyQuestCrystals; for (int k = 0; k < o.cores.Length; k++) total.cores[k] += o.cores[k];
                }
                if (!fixedSeed && (total.wins == repeat) != want) continue;
                data = new { seed, where, asked = repeat, total.wins, total.gold, total.xp, total.crystals, total.energySpent, total.kaiLevelsGained, total.stones, total.dailyQuestCrystals, cores = Infusion.Kinds.Where(k => total.cores[(int)k] > 0).ToDictionary(k => k.ToString(), k => total.cores[(int)k]), loot = total.loot.Select(x => new { x.name, rarity = x.rarity.ToString(), slot = x.slot.ToString() }), runs };
                Console.Error.WriteLine($"seed {seed}: won {total.wins} of {total.runs}"); foreach (var x in rows) Print(x);
            }
            else
            {
                var rival = arena == null ? null : Ladder.Rivals(save, Today)[(int)Enum.Parse<RivalLevel>(arena, true)];
                var one = Play(rival == null ? Progression.TeamSetup(save, d, br, seed) : Ladder.Setup(save, rival, seed, Today));
                if (!fixedSeed && one.won != want) continue;
                if (!Balanced(one.fighters)) return 1;
                var o = rival == null ? null : Ladder.Finish(save, rival, one.won ? Side.Ally : Side.Enemy, Today);
                data = new { seed, one.won, one.turns, where.district, where.breach, units = one.fighters.Select(Json), rival = o == null ? null : new { rival.name, points = o.pointsAfter - o.pointsBefore, total = o.pointsAfter, tier = o.tierAfter, o.crystals, o.gold } };
                Console.Error.WriteLine($"seed {seed}: {(one.won ? "won" : "lost")} in {one.turns} turns{(rival == null ? "" : " against " + rival.name)}"); Print(one.fighters);
            }
            break;
        }
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        if (a.Length > 6) File.WriteAllText(a[6], json); else Console.WriteLine(json);
        return 0;
    }
}

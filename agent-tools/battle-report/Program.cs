// Plays one Normal breach on Auto, on the real rules, and writes what every fighter did as JSON: the numbers behind the
// battle report mocks (plans/2026-12-26-battle-report.md). No gear but Kai's starter blade, and level 1 skills.
//   dotnet run -c Release --project agent-tools/battle-report -- <team> <kai level> <hunter level> <district 0-6> <breach 0-3> <seed|win|loss> [out.json] [arena=easy|even|hard] [repeat=N]
//   e.g. -- kai,haru,doha,mina 38 34 2 3 win hive.json      win / loss: the first seed from 1 that ends that way
//   arena=even  fights a rival guild from the arena ladder instead of the breach; the breach only says how far the player is
//   repeat=5    repeats a cleared breach the way the game's repeat button does, levels gained on the way included: one list of fighters per run
// How things are counted:
//   dealt / taken   what left a health bar or a shield; the part of a last hit beyond the target's health is not counted
//   burn, poison    credited to whoever last put it on; "taken" for the one who has it
//   healed          health that came back; "over" is healing past full health
//   reflected       damage a Reflect shield sends back: in dealt and knockouts, but no move's own
//   cleansed        bad statuses a healer took off; pushed, gained: turn bar taken from the other side and given to their own, 1 = a whole turn.
//                   Only what moved the bar counts: a boost past a full bar is not a gain
//   shield          shield that was added; "over" is shield past the cap. blocked: damage your own shield soaked up
//   turns lost, misses   counted for the one who lost them and credited to whoever last put on the stun, charm or blind
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Ranksurge.Core;

sealed class Row
{
    public string id { get; set; } public string key { get; set; } public string name { get; set; } public string side { get; set; } public string type { get; set; }
    public bool boss { get; set; } public bool hunter { get; set; } public int level { get; set; } public double hp { get; set; } public int maxHp { get; set; } public int fell { get; set; }
    public double dealt { get; set; } public double taken { get; set; } public double blocked { get; set; } public double healed { get; set; } public double healOver { get; set; } public double healGot { get; set; }
    public double shield { get; set; } public double shieldOver { get; set; } public double shieldGot { get; set; } public double overTime { get; set; } public double reflected { get; set; }
    public int hits { get; set; } public int crits { get; set; } public int kills { get; set; } public int turns { get; set; } public int lost { get; set; } public int cost { get; set; } public int missed { get; set; } public int madeMiss { get; set; }
    public double gained { get; set; } public int cleansed { get; set; } public double best { get; set; } public string bestMove { get; set; } public string bestOn { get; set; } public double pushed { get; set; }
    public Dictionary<string, Move> moves { get; set; } = new(); public Dictionary<string, double> from { get; set; } = new(); public Dictionary<string, double> ticks { get; set; } = new();
    public Dictionary<string, int> gave { get; set; } = new(); public Dictionary<string, int> got { get; set; } = new();
}
sealed class Move { public int used { get; set; } public double damage { get; set; } public double healed { get; set; } public double shield { get; set; } }

static class Program
{
    static PlayerSave Save(string[] team, int kai, int level, int district, int breach)
    {
        var s = Progression.NewSave(); s.kai.level = kai; s.cleared = district * GameData.BreachesPerDistrict + breach;
        foreach (var id in team.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id });
        foreach (var h in s.hunters) h.level = level;
        s.team = team.ToList(); return s;
    }

    static void Add(Dictionary<string, double> d, string k, double v) { d.TryGetValue(k, out var x); d[k] = x + v; }
    static void Add(Dictionary<string, int> d, string k) { d.TryGetValue(k, out var x); d[k] = x + 1; }

    static (Side won, int turns, List<Row> rows) Play(BattleSetup setup)
    {
        var b = new Battle(setup);
        var rows = b.Units.ToDictionary(u => u.id, u => new Row { id = u.id, key = u.defId, name = u.name, side = u.side.ToString(), type = u.affinity.ToString(), boss = u.boss, hunter = u.kind == UnitKind.Hunter, level = u.level, hp = u.hp, maxHp = u.maxHp });
        var shield = rows.Keys.ToDictionary(k => k, _ => 0.0);
        var bar = new Dictionary<string, double>(); // each unit's turn bar, 0 to 1
        var by = new Dictionary<(string, StatusId), string>(); // who last put this status on this unit
        Row actor = null; Move move = null; string moveName = null; int turn = 0; BattleEvent last = null;
        void Note(BattleEvent e)
        {
            Row src = e.sourceId != null ? rows[e.sourceId] : null, t = e.targetId != null ? rows[e.targetId] : e.unitId != null ? rows[e.unitId] : null;
            switch (e.type)
            {
                case EventType.Skill:
                    actor = t; moveName = e.skillName; actor.turns++;
                    if (!actor.moves.TryGetValue(moveName, out move)) actor.moves[moveName] = move = new Move();
                    move.used++; break;
                case EventType.Damage:
                    if (e.miss) { src.missed++; if (by.TryGetValue((src.id, StatusId.Blind), out var bl)) rows[bl].madeMiss++; break; }
                    double real = e.absorbed + (t.hp - e.hp); t.hp = e.hp; shield[t.id] = e.shield;
                    src.dealt += real; t.taken += real; t.blocked += e.absorbed; Add(t.from, src.id, real);
                    if (src != actor) { src.reflected += real; if (e.hp <= 0) src.kills++; break; } // a shield that hits back
                    src.hits++; if (e.crit) src.crits++; move.damage += real;
                    if (real > src.best) { src.best = real; src.bestMove = moveName; src.bestOn = t.id; }
                    if (e.hp <= 0) src.kills++; break;
                case EventType.StatusTick:
                    double lost = t.hp - e.hp; t.hp = e.hp; t.taken += lost;
                    if (by.TryGetValue((t.id, e.status), out var who)) { rows[who].dealt += lost; rows[who].overTime += lost; Add(rows[who].ticks, e.status.ToString(), lost); Add(t.from, e.status.ToString(), lost); if (e.hp <= 0) rows[who].kills++; }
                    break;
                case EventType.Heal:
                    double up = e.hp - t.hp; t.hp = e.hp; src.healed += up; src.healOver += Math.Max(0, e.amount - up); t.healGot += up; if (src == actor) move.healed += up; break;
                case EventType.Shield:
                    double more = Math.Max(0, e.shield - shield[t.id]); shield[t.id] = e.shield; src.shield += more; src.shieldOver += Math.Max(0, e.amount - more); t.shieldGot += more; if (src == actor) move.shield += more; break;
                case EventType.StatusAdded: by[(t.id, e.status)] = e.sourceId; Add(src.gave, e.status.ToString()); Add(t.got, e.status.ToString()); break;
                case EventType.Stunned: t.lost++; if (by.TryGetValue((t.id, e.status), out var st)) rows[st].cost++; break;
                case EventType.TurnMeterPush: if (e.amountF > 0) src.pushed += e.amountF; else src.gained += Math.Max(0, e.turnMeter - bar[t.id]); bar[t.id] = e.turnMeter; break;
                // A Radiant healer takes one bad status off each ally right after healing them. (The Cleanse gear set does too; this tool plays without gear.)
                case EventType.StatusExpired: if (last?.type == EventType.Heal && last.targetId == e.unitId && actor.type == "Radiant" && Battle.IsDebuff(e.status)) actor.cleansed++; break;
                case EventType.Death: t.fell = turn; break;
            }
            last = e;
        }
        while (true)
        {
            // One call can pass several turns: a unit that dies to Burn or Poison, or loses its turn, ends its own turn inside it.
            turn = b.Turn + 1;
            var start = new List<BattleEvent>(); var id = b.NextActor(start);
            foreach (var e in start) { Note(e); if (e.type == EventType.Death || e.type == EventType.Stunned) turn++; }
            if (id == null) break;
            turn = b.Turn; foreach (var u in b.Units) bar[u.id] = u.turnMeter;
            b.Act(b.AutoAction(id)).ForEach(Note);
        }
        return (b.Outcome.Value, b.Turn, rows.Values.ToList());
    }

    // Nothing may go missing: what one side dealt is what the other took.
    static bool Balanced(List<Row> rows)
    {
        foreach (var s in new[] { "Ally", "Enemy" })
        {
            double dealt = rows.Where(x => x.side == s).Sum(x => x.dealt), taken = rows.Where(x => x.side != s).Sum(x => x.taken);
            if (Math.Abs(dealt - taken) > 1) { Console.Error.WriteLine($"{s} dealt {dealt:0} but the others took {taken:0}"); return false; }
        }
        return true;
    }

    static void Print(List<Row> rows)
    {
        foreach (var x in rows) Console.Error.WriteLine($"  {x.name,-18} dealt {x.dealt,7:0} taken {x.taken,7:0} blocked {x.blocked,6:0} healed {x.healed,6:0}+{x.healOver:0} shield {x.shield,6:0} crit {x.crits}/{x.hits} kills {x.kills} fell {x.fell} lost {x.lost} cost {x.cost} miss {x.missed} gave [{string.Join(" ", x.gave.Select(g => g.Key + g.Value))}] got [{string.Join(" ", x.got.Select(g => g.Key + g.Value))}]");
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
                save.cleared++; Energy.Tick(save, Energy.Now()); save.energy.amount = Math.Max(save.energy.amount, Energy.Cost(d, br) * repeat); var rng = new Rng(seed); var total = new RepeatOutcome(); var runs = new List<object>(); var rows = new List<List<Row>>();
                for (int i = 0; i < repeat; i++)
                {
                    var one = Play(Progression.TeamSetup(save, d, br, seed + 7919L * (i + 1)));
                    if (!Balanced(one.rows)) return 1;
                    var o = Progression.FinishBreach(save, d, br, one.won, rng, Today);
                    runs.Add(new { won = o.won, one.turns, units = one.rows }); rows.Add(one.rows);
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
                if (!fixedSeed && one.won == Side.Ally != want) continue;
                if (!Balanced(one.rows)) return 1;
                var o = rival == null ? null : Ladder.Finish(save, rival, one.won, Today);
                data = new { seed, won = one.won == Side.Ally, one.turns, where.district, where.breach, units = one.rows, rival = o == null ? null : new { rival.name, points = o.pointsAfter - o.pointsBefore, total = o.pointsAfter, tier = o.tierAfter, o.crystals, o.gold } };
                Console.Error.WriteLine($"seed {seed}: {one.won} in {one.turns} turns{(rival == null ? "" : " against " + rival.name)}"); Print(one.rows);
            }
            break;
        }
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        if (a.Length > 6) File.WriteAllText(a[6], json); else Console.WriteLine(json);
        return 0;
    }
}

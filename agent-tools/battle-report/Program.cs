// Plays one Normal breach on Auto, on the real rules, and writes what every fighter did as JSON: the numbers behind the
// battle report mocks (plans/2026-12-26-battle-report.md). No gear and level 1 skills.
//   dotnet run -c Release --project agent-tools/battle-report -- <team> <kai level> <hunter level> <district 0-6> <breach 0-3> <seed|win|loss> [out.json]
//   e.g. -- kai,haru,doha,mina 38 34 2 3 win hive.json      win / loss: the first seed from 1 that ends that way
// How things are counted:
//   dealt / taken   what left a health bar or a shield; the part of a last hit beyond the target's health is not counted
//   burn, poison    credited to whoever last put it on; "taken" for the one who has it
//   healed          health that came back; "over" is healing past full health
//   shield          shield that was added; "over" is shield past the cap. blocked: damage your own shield soaked up
//   turns lost, misses   counted for the one who lost them and credited to whoever last put on the stun, charm or blind
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Ranksurge.Core;

sealed class Row
{
    public string id { get; set; } public string key { get; set; } public string name { get; set; } public string side { get; set; } public string type { get; set; }
    public bool boss { get; set; } public int level { get; set; } public double hp { get; set; } public int maxHp { get; set; } public int fell { get; set; }
    public double dealt { get; set; } public double taken { get; set; } public double blocked { get; set; } public double healed { get; set; } public double healOver { get; set; } public double healGot { get; set; }
    public double shield { get; set; } public double shieldOver { get; set; } public double shieldGot { get; set; } public double overTime { get; set; } public double reflected { get; set; }
    public int hits { get; set; } public int crits { get; set; } public int kills { get; set; } public int turns { get; set; } public int lost { get; set; } public int cost { get; set; } public int missed { get; set; } public int madeMiss { get; set; }
    public double best { get; set; } public string bestMove { get; set; } public string bestOn { get; set; } public double pushed { get; set; }
    public Dictionary<string, Move> moves { get; set; } = new(); public Dictionary<string, double> from { get; set; } = new();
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
        var rows = b.Units.ToDictionary(u => u.id, u => new Row { id = u.id, key = u.defId, name = u.name, side = u.side.ToString(), type = u.affinity.ToString(), boss = u.boss, level = u.level, hp = u.hp, maxHp = u.maxHp });
        var shield = rows.Keys.ToDictionary(k => k, _ => 0.0);
        var by = new Dictionary<(string, StatusId), string>(); // who last put this status on this unit
        Row actor = null; Move move = null; string moveName = null;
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
                    if (src != actor) { src.reflected += real; break; } // a shield that hits back
                    src.hits++; if (e.crit) src.crits++; move.damage += real;
                    if (real > src.best) { src.best = real; src.bestMove = moveName; src.bestOn = t.id; }
                    if (e.hp <= 0) src.kills++; break;
                case EventType.StatusTick:
                    double lost = t.hp - e.hp; t.hp = e.hp; t.taken += lost;
                    if (by.TryGetValue((t.id, e.status), out var who)) { rows[who].dealt += lost; rows[who].overTime += lost; Add(t.from, e.status.ToString(), lost); if (e.hp <= 0) rows[who].kills++; }
                    break;
                case EventType.Heal:
                    double up = e.hp - t.hp; t.hp = e.hp; src.healed += up; src.healOver += Math.Max(0, e.amount - up); t.healGot += up; if (src == actor) move.healed += up; break;
                case EventType.Shield:
                    double more = Math.Max(0, e.shield - shield[t.id]); shield[t.id] = e.shield; src.shield += more; src.shieldOver += Math.Max(0, e.amount - more); t.shieldGot += more; if (src == actor) move.shield += more; break;
                case EventType.StatusAdded: by[(t.id, e.status)] = e.sourceId; Add(src.gave, e.status.ToString()); Add(t.got, e.status.ToString()); break;
                case EventType.Stunned: t.lost++; if (by.TryGetValue((t.id, e.status), out var st)) rows[st].cost++; break;
                case EventType.TurnMeterPush: if (e.amountF > 0) src.pushed += e.amountF; break;
                case EventType.Death: t.fell = b.Turn; break;
            }
        }
        while (true)
        {
            var start = new List<BattleEvent>(); var id = b.NextActor(start); start.ForEach(Note);
            if (id == null) break;
            b.Act(b.AutoAction(id)).ForEach(Note);
        }
        return (b.Outcome.Value, b.Turn, rows.Values.ToList());
    }

    static int Main(string[] a)
    {
        if (a.Length < 6) { Console.Error.WriteLine("usage: <team> <kai level> <hunter level> <district 0-6> <breach 0-3> <seed|win|loss> [out.json]"); return 1; }
        int d = int.Parse(a[3]), br = int.Parse(a[4]);
        var save = Save(a[0].Split(','), int.Parse(a[1]), int.Parse(a[2]), d, br);
        long seed = long.TryParse(a[5], out var n) ? n : 0; var want = a[5] == "win" ? Side.Ally : Side.Enemy;
        (Side won, int turns, List<Row> rows) r = default;
        if (seed > 0) r = Play(Progression.TeamSetup(save, d, br, seed));
        else do { if (++seed > 5000) { Console.Error.WriteLine($"no {a[5]} in 5,000 fights"); return 1; } r = Play(Progression.TeamSetup(save, d, br, seed)); } while (r.won != want);
        // Nothing may go missing: what one side dealt is what the other took.
        foreach (var s in new[] { "Ally", "Enemy" })
        {
            double dealt = r.rows.Where(x => x.side == s).Sum(x => x.dealt), taken = r.rows.Where(x => x.side != s).Sum(x => x.taken);
            if (Math.Abs(dealt - taken) > 1) { Console.Error.WriteLine($"{s} dealt {dealt:0} but the others took {taken:0}"); return 1; }
        }
        var json = JsonSerializer.Serialize(new { seed, won = r.won == Side.Ally, r.turns, district = GameData.Districts[d].name, breach = br, units = r.rows }, new JsonSerializerOptions { WriteIndented = true });
        if (a.Length > 6) File.WriteAllText(a[6], json); else Console.WriteLine(json);
        Console.Error.WriteLine($"seed {seed}: {r.won} in {r.turns} turns");
        foreach (var x in r.rows) Console.Error.WriteLine($"  {x.name,-18} dealt {x.dealt,7:0} taken {x.taken,7:0} blocked {x.blocked,6:0} healed {x.healed,6:0}+{x.healOver:0} shield {x.shield,6:0} crit {x.crits}/{x.hits} kills {x.kills} fell {x.fell} lost {x.lost} cost {x.cost} miss {x.missed} gave [{string.Join(" ", x.gave.Select(g => g.Key + g.Value))}] got [{string.Join(" ", x.got.Select(g => g.Key + g.Value))}]");
        return 0;
    }
}

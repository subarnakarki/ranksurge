// How often a team wins one Normal breach on Auto, on the real rules, and what would help (plans/2026-12-24-rift-ui-redesign.md).
//   dotnet run -c Release --project agent-tools/fight-odds -- <team> <bench> <kai level> <hunter level> <district 0-6> <breach 0-3> [fights]
//   e.g. -- kai,haru,noelle,toma mina,doha,yuna,aya,lio,jax 16 12 2 3 1000
//   WATCH=1007 plays only the fight with that seed and prints every turn: who acts, who is next, each hit and everyone's health.
// No gear and level 1 skills. Prints the team's wins, every one-hunter swap, each set of oaths, more levels, and the time a fight takes.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using Ranksurge.Core;
static class Program
{
    static int fights = 1000, district, breach, kai, level;
    static string[] all;

    static PlayerSave Save(IEnumerable<string> team, int hunterLevel)
    {
        var s = Progression.NewSave(); s.kai.level = kai; s.cleared = district * GameData.BreachesPerDistrict + breach;
        foreach (var id in all.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id });
        foreach (var h in s.hunters) h.level = hunterLevel;
        s.team = team.ToList(); return s;
    }

    static double Wins(IEnumerable<string> team, int hunterLevel, List<OathId> oaths = null)
    {
        var s = Save(team, hunterLevel); int won = 0;
        for (int i = 0; i < fights; i++) if (Battle.Run(Progression.TeamSetup(s, district, breach, 1000 + i * 7919L, oaths)).winner == Side.Ally) won++;
        return 100.0 * won / fights;
    }

    static void Watch(IEnumerable<string> team, long seed)
    {
        var b = new Battle(Progression.TeamSetup(Save(team, level), district, breach, seed));
        for (int turn = 1; b.Outcome == null && turn < 200; turn++)
        {
            var start = new List<BattleEvent>(); var id = b.NextActor(start); if (id == null || b.Outcome != null) break;
            Console.WriteLine($"{turn}. {id} acts [{string.Join(", ", b.GetUnit(id).skills.Select(k => k.name + (k.ready ? "" : k.cooldownLeft > 0 ? " in " + k.cooldownLeft : " not yet")))}], then {string.Join(" ", b.TurnOrder(8))}\n   {string.Join("  ", b.Units.Select(u => $"{u.id}={u.defId} {u.hp:0}/{u.maxHp:0}{(u.shield > 0 ? "+" + u.shield.ToString("0") : "")} ult {u.ultCharge:0.00}"))}");
            foreach (var e in start.Concat(b.Act(b.AutoAction(id))))
                if (e.type != EventType.Turn && e.type != EventType.TurnMeterPush) Console.WriteLine($"     {e.type} {e.unitId}{e.sourceId} {e.skillName} {e.targetId} {(e.amount != 0 ? e.amount.ToString() : "")} {(e.crit ? "crit" : "")} {(e.type >= EventType.StatusAdded ? e.status.ToString() : "")}");
        }
        Console.WriteLine($"{b.Outcome} wins");
    }

    static int Main(string[] a)
    {
        if (a.Length < 6) { Console.WriteLine("usage: <team> <bench> <kai level> <hunter level> <district 0-6> <breach 0-3> [fights]"); return 1; }
        var team = a[0].Split(','); var bench = a[1].Split(','); kai = int.Parse(a[2]); level = int.Parse(a[3]); district = int.Parse(a[4]); breach = int.Parse(a[5]);
        if (a.Length > 6) fights = int.Parse(a[6]);
        all = team.Concat(bench).ToArray();
        if (long.TryParse(Environment.GetEnvironmentVariable("WATCH"), out var seed)) { Watch(team, seed); return 0; }
        Wins(team, level); var sw = Stopwatch.StartNew(); double now = Wins(team, level); double ms = sw.Elapsed.TotalMilliseconds / fights;
        Console.WriteLine($"{string.Join(" ", team)}: wins {now:0.0} of 100 ({fights} fights, {ms:0.000} ms each)");
        foreach (var o in team.Where(x => x != "kai"))
            Console.WriteLine($"  in place of {o}: " + string.Join("  ", bench.Select(b => (b, w: Wins(team.Select(x => x == o ? b : x), level))).OrderByDescending(x => x.w).Select(x => $"{x.b} {x.w:0.0}")));
        var ids = Enum.GetValues(typeof(OathId)).Cast<OathId>().ToArray();
        for (int m = 1; m < 1 << ids.Length; m++) { var set = ids.Where((_, i) => (m >> i & 1) == 1).ToList(); Console.WriteLine($"  oaths {string.Join("+", set)}: {Wins(team, level, set):0.0}"); }
        Console.WriteLine("  hunters at level " + string.Join("  ", Enumerable.Range(1, 4).Select(n => $"{level + n}: {Wins(team, level + n):0.0}")));
        return 0;
    }
}

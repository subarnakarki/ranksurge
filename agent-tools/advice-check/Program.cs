// Does following the game's team advice help? Random teams meet boss and ordinary breaches; each suggestion is followed and the same fights played again.
//   dotnet run -c Release --project agent-tools/advice-check -- [teams per level] [fights each]        (400 and 20 take about half a minute)
// No gear, level 1 skills, Auto on both sides. Only fights the first team wins 5 to 80 times in 100 count. The numbers are for us; players never see odds.
using System; using System.Collections.Generic; using System.Linq; using System.Threading; using System.Threading.Tasks; using Ranksurge.Core;
static class Program
{
    static void Main(string[] a)
    {
        int teams = a.Length > 0 ? int.Parse(a[0]) : 400, fights = a.Length > 1 ? int.Parse(a[1]) : 20;
        var everyone = GameData.Hunters.Keys.Where(k => k != "kai").OrderBy(k => k).ToArray(); var gate = new object(); var got = new Dictionary<TeamFix.Kind, (int n, double was, double now, int worse)>();
        foreach (int level in new[] { 8, 16, 24, 34, 45, 60 })
            Parallel.For(0, teams, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var r = new Rng((uint)(level * 10000 + i)); var s = Progression.NewSave(); s.inventory.Clear(); s.hunters.Clear(); s.kai.level = level + 2; s.cleared = 28;
                var own = everyone.OrderBy(_ => r.Next()).Take(12).ToArray(); foreach (var k in own) s.hunters.Add(new HunterProgress { id = k, level = level }); s.team = new List<string> { "kai", own[0], own[1], own[2] };
                int breach = r.Int(4), d = Enumerable.Range(0, 7).OrderBy(x => Math.Abs(Win(s, x, breach, 6) - 0.4)).First(); double was = Win(s, d, breach, fights); if (was < 0.05 || was > 0.8) return;
                foreach (var f in TeamAdvice.For(s, Breach.Enemies(d, breach)).Where(f => f.Swap))
                {
                    var keep = s.team.ToList(); s.team[f.slot] = f.who; double now = Win(s, d, breach, fights); s.team = keep;
                    lock (gate) { got.TryGetValue(f.kind, out var g); got[f.kind] = (g.n + 1, g.was + was, g.now + now, g.worse + (now < was - 0.1 ? 1 : 0)); }
                }
            });
        foreach (var g in got.OrderBy(x => x.Key)) Console.WriteLine($"{g.Key}: {g.Value.n} suggestions, wins {100 * g.Value.was / g.Value.n:0} of 100 before, {100 * g.Value.now / g.Value.n:0} after; clearly worse in {100.0 * g.Value.worse / g.Value.n:0}%");
    }
    static double Win(PlayerSave s, int d, int b, int n)
    {
        int won = 0; for (int i = 0; i < n; i++) { var x = new Battle(Progression.TeamSetup(s, d, b, 1000 + i)); string id; int g = 0; while (x.Outcome == null && (id = x.NextActor()) != null && g++ < 5000) x.Act(x.AutoAction(id)); if (x.Outcome == Side.Ally) won++; }
        return won / (double)n;
    }
}

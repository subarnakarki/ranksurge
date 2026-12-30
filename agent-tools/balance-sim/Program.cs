// Plays the real rules in unity/Assets/Ranksurge/Scripts/Core without Unity (plans/2026-12-23-balance-review.md).
//   dotnet run -c Release --project agent-tools/balance-sim -- journey <players> <days> [habits 0-6] [story fights a session]
//   dotnet run -c Release --project agent-tools/balance-sim -- hunters|kits|gear|ladder|status|play|teams|require|misc|odds <battles>, or margin <battles> <stage 0-83>
//   dotnet run -c Release --project agent-tools/balance-sim -- calibrate <players> <rounds>   (prints Breach.Strength and Power; use 24 players and 12 rounds)
// Habits: 0 buys every upgrade, 1 only trains and wears the best gear, 2 spends nothing, 3 is 1 without summons, 4 is 1 without gear,
// 5 buys upgrades only from the defeat page (team, gear and stat points as in 1), 6 is 5 with training as the only upgrade.
// Run journey first: some of the others read the saves it writes. OUT sets the folder (default: a balance-sim folder in temp),
// SAVES reads saves from elsewhere, VIT=1 makes players put Kai's points in Vitality.
using System; using System.IO; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Ranksurge.Core;
public static partial class Program {
    public static bool Vit=Environment.GetEnvironmentVariable("VIT")=="1"; public static string Out=(Environment.GetEnvironmentVariable("OUT")??Path.Combine(Path.GetTempPath(),"balance-sim"))+"/";
    static double Med(IEnumerable<double> x){var l=x.OrderBy(v=>v).ToList();return l.Count==0?double.NaN:l[l.Count/2];}
    static double Pc(IEnumerable<double> x,double p){var l=x.OrderBy(v=>v).ToList();return l.Count==0?double.NaN:l[Math.Min(l.Count-1,(int)(l.Count*p))];}
    static void Main(string[] a){ var sw=System.Diagnostics.Stopwatch.StartNew(); int n=a.Length>1?int.Parse(a[1]):100; int m=a.Length>2?int.Parse(a[2]):60;
        if(a[0]=="journey") Journeys(n,m,a.Length>3?int.Parse(a[3]):0,a.Length>4?int.Parse(a[4]):999); else if(a[0]=="calibrate") Calibrate(n,m); else { Extra(a); return; } Console.WriteLine($"[{sw.Elapsed.TotalSeconds:0}s]"); }
    static void Journeys(int n,int days,int mode,int per){
        var js=new Journey[n]; Parallel.For(0,n,i=>{var j=new Journey(i+1){keepSaves=i<40&&mode<=1,mode=mode,perSession=per};j.Run(days);js[i]=j;});
        Console.WriteLine($"{n} players, {days} days, mode {mode}, {per} story fights a session");
        Console.WriteLine("breach lvl reached% dayMed day10 day90 | tries mean, first-try% | winAtFirst mean p10 | turns med | kai team power");
        for(int i=0;i<84;i++){ var c=js.Select(j=>j.Clears[i]).Where(x=>x!=null).ToList(); if(c.Count==0)break; 
            Console.WriteLine($"{(Difficulty)(i/28),-6} {i%28/4+1}-{i%4+1} L{Difficulties.Level(i%28/4,i%4,(Difficulty)(i/28)),2} {100.0*c.Count/n,4:0}% {Med(c.Select(x=>(double)x.day)),3} {Pc(c.Select(x=>(double)x.day),.1),3} {Pc(c.Select(x=>(double)x.day),.9),3} | {c.Average(x=>x.tries),5:0.0} {100.0*c.Count(x=>x.tries==1)/c.Count,4:0}% | {100*c.Average(x=>x.winAtFirstTry),4:0}% {100*Pc(c.Select(x=>x.winAtFirstTry),.1),4:0}% | {Med(c.Select(x=>(double)x.turns)),3} | {Med(c.Select(x=>(double)x.kai)),3} {Med(c.Select(x=>(double)x.team)),3} {Med(c.Select(x=>(double)x.power)),6}"); }
        Console.WriteLine("crystals/player by source: "+string.Join(", ",js.SelectMany(j=>j.crystalBy).GroupBy(k=>k.Key).Select(g=>$"{g.Key} {g.Sum(v=>v.Value)/n:0}")));
        Console.WriteLine($"normal-story turns/player {js.Average(j=>j.normalTurns):0}, all-tier turns {js.Average(j=>j.storyTurns):0}, finished Normal {js.Count(j=>j.Next>=28)}, Medium {js.Count(j=>j.Next>=56)}, Hard {js.Count(j=>j.Next>=84)}; losses {js.Average(j=>j.lossesStory):0.0}");
        Console.WriteLine($"pulls {js.Average(j=>j.pulls):0}, ladder win {100.0*js.Sum(j=>j.ladderWins)/Math.Max(1,js.Sum(j=>j.ladderFights)):0}% of {js.Sum(j=>j.ladderFights)}, first sigil kai lvl med {Med(js.Where(j=>j.firstSigilKai>0).Select(j=>(double)j.firstSigilKai))} min {js.Where(j=>j.firstSigilKai>0).Select(j=>j.firstSigilKai).DefaultIfEmpty().Min()}");
        Console.WriteLine("day,next,kai,team,power,gold,crystals,pulls,stones,books,cores,shards,hunters,sigils,maxstars,inv (medians)");
        foreach(int d in new[]{1,2,3,4,5,6,7,10,14,21,28,30,45,60,90}.Where(x=>x<=days)) Console.WriteLine(d+": "+string.Join(" ",Enumerable.Range(1,15).Select(c=>Med(js.Select(j=>double.Parse(j.Ledger[d-1].Split(',')[c]))))));
        var tm=js.SelectMany(j=>j.S.team).GroupBy(x=>x).OrderByDescending(g=>g.Count()).Take(20).Select(g=>g.Key+":"+g.Count()); Console.WriteLine("final teams "+string.Join(" ",tm));
        Console.WriteLine("max crit on team med "+Med(js.Select(j=>j.S.team.Max(k=>Progression.TotalStats(j.S,k).crit)))+" kai crit "+Med(js.Select(j=>Progression.TotalStats(j.S,"kai").crit)));
        Directory.CreateDirectory(Out+"saves"+mode); foreach(var j in js.Where(j=>j.keepSaves)) for(int i=0;i<84;i++) if(j.Clears[i]?.save!=null&&(i%4==3||i%28<4)) File.WriteAllText(Out+$"saves{mode}/p{Array.IndexOf(js,j)}_{i}.json",j.Clears[i].save);
    }
}

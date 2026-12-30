// Works out Breach.Strength and Breach.Power; usage is at the top of Program.cs.
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Ranksurge.Core;
public static partial class Program {
    // The first district that is tuned. The ones before it climb to it in even steps, so day one is quick and has no wall.
    const int Gate = 3;
    // How often a player who spends well should win each stage of a district the first time they reach it: harder each time,
    // and the boss hardest. These set the pace too: losing less finishes the story sooner, so the two can't be chosen apart
    // (plans/2026-12-29-difficulty-curve-and-boss-peaks.md).
    static readonly double[] FirstTry = { 0.52, 0.47, 0.42, 0.37 };
    const int Averaged = 4; // the last rounds are averaged, because each one is a few accounts' luck

    static double Logit(double p) { p=Math.Clamp(p,0.03,0.97); return Math.Log(p/(1-p)); }

    // Each round plays the accounts through, then moves every number part of the way: how strong players are when they reach
    // a stage depends on the numbers before it, so jumping all the way swings back and forth.
    static void Calibrate(int players,int rounds) {
        var tables=new List<double[]>(); Journey[] js=null;
        for(int round=0;round<=rounds;round++) {
            if(round==rounds) for(int i=0;i<84;i++) Breach.Strength[i]=Math.Round(Math.Exp(tables.TakeLast(Averaged).Average(t=>Math.Log(t[i]))),2);
            js=new Journey[players]; Parallel.For(0,players,i=>{var j=new Journey(i+1+round*1000){perSession=8,probe=12};j.Run(36);js[i]=j;});
            Console.WriteLine($"// round {round}: median day each district was finished {string.Join(" ",Enumerable.Range(0,21).Select(d=>Med(js.Select(j=>j.Clears[d*4+3]?.day??99.0))))}, losses {js.Average(j=>j.lossesStory):0}");
            if(round==rounds) break;
            double step=round<rounds-Averaged?0.10:0.05;
            for(int i=Gate*4;i<84;i++) { var got=js.Where(j=>j.Clears[i]!=null).ToList(); if(got.Count*2<players) continue;
                Breach.Strength[i]=Math.Max(1,Breach.Strength[i]*Math.Exp(Math.Clamp(step*(Logit(got.Average(j=>j.Clears[i].winAtFirstTry))-Logit(FirstTry[i%4])),-0.25,0.25))); }
            // District 1 stays at 1; the last stage before the gate is one step below it. A boss is already tougher than its level,
            // so it gets the strength of two stages before: any more stops players who have not learned to upgrade yet.
            int from=3,to=Gate*4; for(int i=from+1;i<to;i++) Breach.Strength[i]=Math.Pow(Breach.Strength[to],(double)(i-from-(i%4==3?2:0))/(to-from));
            tables.Add((double[])Breach.Strength.Clone());
        }
        for(int d=0;d<21;d++) Console.WriteLine("            "+string.Join(" ",Enumerable.Range(0,4).Select(b=>Breach.Strength[d*4+b].ToString("0.00")+","))+$" // {(Difficulty)(d/7)} {d%7+1}");
        Console.WriteLine("            "+string.Join(", ",Enumerable.Range(0,21).Select(d=>d<Gate?"0":Med(js.Where(j=>j.Clears[d*4]!=null).Select(j=>(double)j.Clears[d*4].power)).ToString("0")))+" // team Power when each district's first stage is beaten");
    }
}

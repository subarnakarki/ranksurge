// Works out Breach.Strength; usage is at the top of Program.cs.
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Ranksurge.Core;
public static partial class Program {
    // The day a free player should be able to finish each district: about day 7, 16 and 30 for the three difficulties.
    // 0: not a gate. Those districts step up evenly to the first one that is, so day one stays quick.
    static readonly double[] TargetDay = { 0, 0, 0, 1.7, 3.2, 4.8, 6.6,  7.8, 9.1, 10.4, 11.7, 13, 14.3, 15.6,  17.5, 19.5, 21.5, 23.5, 25.5, 27.5, 29.5 };
    // How often the median team wins on that day: the three stages of a district, harder each time, then its boss. A loss
    // costs nothing, so players try several times a day and get through at the lower numbers.
    static readonly double[] TargetWin = { 0.6, 0.48, 0.36, 0.68 };

    static double WinAtDay(List<PlayerSave> saves, int stage, int n) {
        int w=0; Parallel.For(0,n,()=>0,(k,_,acc)=>acc+(Battle.Run(new BattleSetup{seed=k*7919L+stage,allies=Team(saves[k%saves.Count]),enemies=Breach.Enemies(stage%28/4,stage%4,(Difficulty)(stage/28))}).winner==Side.Ally?1:0),x=>System.Threading.Interlocked.Add(ref w,x)); return (double)w/n; }

    // Each round plays the accounts, then moves every number part of the way to what those accounts could beat on the target
    // day: how strong they are depends on how far they got, so jumping all the way swings back and forth.
    static void Calibrate(int players,int rounds) {
        var power=new double[21];
        for(int round=0;round<=rounds;round++) {
            var js=new Journey[players]; Parallel.For(0,players,i=>{var j=new Journey(i+1+round*1000){perSession=8,probe=0,keepDays=true};j.Run(33);js[i]=j;});
            Console.WriteLine($"// round {round}: median day each district was finished {string.Join(" ",Enumerable.Range(0,21).Select(d=>Med(js.Select(j=>j.Clears[d*4+3]?.day??99.0))))}");
            if(round==rounds) break;
            var next=(double[])Breach.Strength.Clone(); double step=round<rounds-2?0.6:0.4;
            for(int d=0;d<21;d++) { double day=TargetDay[d]; if(day<1) continue;
                var saves=js.SelectMany(j=>new[]{j.DaySaves[(int)Math.Floor(day)-1],j.DaySaves[(int)Math.Ceiling(day)-1]}).ToList(); power[d]=Med(saves.Select(x=>(double)Progression.TeamPower(x)));
                for(int stage=d*4;stage<d*4+4;stage++) {
                    double was=Breach.Strength[stage],lo=0.3,hi=20; for(int it=0;it<8;it++){ double m=Math.Sqrt(lo*hi); Breach.Strength[stage]=m; if(WinAtDay(saves,stage,160)>TargetWin[stage%4]) lo=m; else hi=m; }
                    Breach.Strength[stage]=was; next[stage]=was*Math.Pow(Math.Sqrt(lo*hi)/was,step); } }
            int gate=Array.FindIndex(TargetDay,x=>x>0);
            for(int d=0;d<gate;d++) for(int b=0;b<4;b++) next[d*4+b]=Math.Pow(b==3?next[gate*4+3]:(next[gate*4]*next[gate*4+1]*next[gate*4+2])is var p?Math.Pow(p,1/3.0):1,(double)d/gate);
            for(int i=0;i<84;i++) Breach.Strength[i]=Math.Round(next[i],2);
        }
        for(int d=0;d<21;d++) Console.WriteLine("            "+string.Join(" ",Enumerable.Range(0,4).Select(b=>Breach.Strength[d*4+b].ToString("0.00")+","))+$" // {(Difficulty)(d/7)} {d%7+1}");
        Console.WriteLine("            "+string.Join(", ",power.Select(x=>x.ToString("0")))+" // team Power on the target day, by district");
    }
}

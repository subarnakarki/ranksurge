// The battle and upgrade tests; usage is at the top of Program.cs.
using System; using System.IO; using System.Collections.Generic; using System.Linq; using System.Text.Json; using System.Threading.Tasks; using Ranksurge.Core;
public static partial class Program {
    static readonly JsonSerializerOptions J=new JsonSerializerOptions{IncludeFields=true};
    static PlayerSave Copy(PlayerSave s)=>JsonSerializer.Deserialize<PlayerSave>(JsonSerializer.Serialize(s,J),J);
    static string SaveDir=>Environment.GetEnvironmentVariable("SAVES")??Out+"saves0/";
    static List<UnitDef> Foes(int idx,int level){ var l=Breach.Enemies(idx/4,idx%4); foreach(var u in l) { u.level=level; u.bonus=default; } return l; } // plain monsters: the story table is left out
    static List<UnitDef> Team(PlayerSave s)=>s.team.Where(k=>k!="").Select(k=>Progression.UnitDefOf(s,k)).ToList();
    public static int[] AllIdx=Enumerable.Range(0,28).ToArray(), BossIdx={3,7,11,15,19,23,27};
    // win rate with enemies at one level, spread evenly over the line-ups
    static double WinAt(List<UnitDef> al,int level,int n,int[] idx,Func<Battle,string,BattleAction?> ch=null,List<OathId> oaths=null,long seed=1,Battle.Options o=null){
        int w=0; Parallel.For(0,n,()=>0,(k,_,acc)=>{ var st=new BattleSetup{seed=seed+k*15485863L,allies=al,enemies=Foes(idx[k%idx.Length],level),oaths=oaths??new List<OathId>()}; return acc+(Battle.Run(st,o,ch).winner==Side.Ally?1:0);},x=>System.Threading.Interlocked.Add(ref w,x)); return (double)w/n; }
    // break-even level: the enemy level this team beats half the time (interpolated)
    static double Bel(List<UnitDef> al,int n,int[] idx,Func<Battle,string,BattleAction?> ch=null,List<OathId> oaths=null,Battle.Options o=null){
        int lo=0,hi=8; while(WinAt(al,hi,n/4,idx,ch,oaths,5,o)>0.5&&hi<400){lo=hi;hi*=2;} 
        while(hi-lo>1){int m=(lo+hi)/2; if(WinAt(al,m,n,idx,ch,oaths,5,o)>=0.5)lo=m;else hi=m;}
        if(lo==0)return hi; double a=WinAt(al,lo,n,idx,ch,oaths,5,o),b=WinAt(al,hi,n,idx,ch,oaths,5,o); return a<=b?lo:lo+Math.Max(0,Math.Min(1,(a-0.5)/(a-b))); }
    static UnitDef H(string id,int lv,int stars=1,int sk=3,int bosses=4)=>MakeU(id,lv,stars,sk,bosses);
    static UnitDef MakeU(string id,int lv,int stars,int sk,int bosses){
        if(id.StartsWith("echo:")) return new UnitDef{kind=UnitKind.Echo,id=id.Substring(5),level=lv,stars=stars,skillLevels=new[]{sk,sk,sk}};
        var u=new UnitDef{kind=UnitKind.Hunter,id=id,level=lv,stars=stars,skillLevels=new[]{sk,sk,sk}};
        if(id=="kai"){ int p=(lv-1)*5; u.stars=1; u.statPoints=new StatPoints(p*3/5,p/5,p/5); KaiKit.Apply(u,bosses);} return u; }
    static readonly string[] Roster=GameData.Hunters.Keys.Where(k=>k!="kai").ToArray();
    static double Se(double p,int n)=>Math.Sqrt(p*(1-p)/n);
    static StatBlock ToB(string id,int lv){ var h=GameData.Hunters[id]; var a=GameData.HunterStats(id,lv); var b=GameData.RankBase[HunterRank.B]; double k=1+0.09*(lv-1); return new StatBlock(b.hp*k*h.hpMul-a.hp,b.atk*k-a.atk,b.def*k*h.defMul-a.def,0,0); }
    static void Extra(string[] a){ var sw=System.Diagnostics.Stopwatch.StartNew(); int n=a.Length>1?int.Parse(a[1]):1000;
        switch(a[0]){ case "hunters":Hunters(n,false);break; case "kits":Hunters(n,true);break; case "require":Require(n);break; case "margin":Margin(n,int.Parse(a[2]));break; case "play":Play(n);break; case "misc":Misc(n);break; case "odds":Odds();break; case "teams":Teams(n);break; case "ladder":LadderT(n);break; case "checks":Checks();break; case "gear":GearT(n);break; case "head":Head(n);break; case "noise":Noise(n);break; case "types":Types(n);break; case "status":Status(n);break;}
        Console.WriteLine($"[{sw.Elapsed.TotalSeconds:0}s]"); }
    // each hunter with Kai and two random teammates, everyone at level 20
    static void Hunters(int n,bool kits){
        const int lv=20; var pool=Roster.Concat(kits?new string[0]:GameData.Districts.Select(d=>"echo:"+d.bossMonsterId)).ToArray();
        UnitDef Mk(string id){var u=H(id,lv); if(kits)u.bonus=ToB(id,lv); return u;}
        BattleSetup Setup(string id,int k,int el){ var r=new Rng(k*7907L+3); var t=new List<UnitDef>{H("kai",lv),Mk(id)}; var used=new HashSet<string>{id}; while(t.Count<4){var x=Roster[r.Int(Roster.Length)]; if(used.Add(x)) t.Add(Mk(x));} return new BattleSetup{seed=k*104729L+11,allies=t,enemies=Foes(k%28,el)}; }
        int best=20; double bd=9; for(int el=16;el<=44;el++){ int w=0; Parallel.For(0,2800,k=>{ if(Battle.Run(Setup(Roster[k%Roster.Length],k,el)).winner==Side.Ally) System.Threading.Interlocked.Increment(ref w);}); double p=w/2800.0; if(Math.Abs(p-.5)<bd){bd=Math.Abs(p-.5);best=el;} }
        Console.WriteLine($"enemy level {best}, {n} fights each, kits-only={kits}, standard error {100*Math.Sqrt(.25/n):0.0} points");
        var res=pool.Select(id=>{ int w=0; double dmg=0,tot=0; object lk=new(); Parallel.For(0,n,k=>{ var r=Battle.Run(Setup(id,k,best)); if(r.winner==Side.Ally) System.Threading.Interlocked.Increment(ref w); double d=0,t=0; foreach(var e in r.events) if(e.type==EventType.Damage&&e.sourceId[0]=='a'){t+=e.amount; if(e.sourceId=="a1")d+=e.amount;} lock(lk){dmg+=d;tot+=t;} }); return (id,w:(double)w/n,share:dmg/tot); }).OrderByDescending(x=>x.w).ToList();
        double mean=res.Average(x=>x.w); foreach(var x in res){ var h=x.id.StartsWith("echo:")?null:GameData.Hunters[x.id]; Console.WriteLine($"{x.id,-12} {(h==null?"echo":h.rank.ToString()),-4} {GameData.TypeOf(x.id),-8} win {100*x.w:0.0} ({100*(x.w-mean):+0.0;-0.0}) dmg share {100*x.share:0}%  {h?.role}"); }
        foreach(var g in res.Where(x=>!x.id.StartsWith("echo")).GroupBy(x=>GameData.Hunters[x.id].rank).OrderByDescending(g=>g.Key)) Console.WriteLine($"rank {g.Key} mean {100*g.Average(x=>x.w):0.0} min {100*g.Min(x=>x.w):0.0} max {100*g.Max(x=>x.w):0.0}");
        foreach(var g in res.GroupBy(x=>GameData.TypeOf(x.id))) Console.WriteLine($"type {g.Key} n={g.Count()} mean {100*g.Average(x=>x.w):0.0}");
        string Role(string r)=>r.Contains("Heal")?"healer":r.Contains("Tank")||r.Contains("shields")?"tank/shield":r.Contains("Support")?"support":r.Contains("Crowd")||r.Contains("stuns")?"control":r.Contains("Debuff")||r.Contains("marks")||r.Contains("weakens")?"debuffer":"damage";
        foreach(var g in res.Where(x=>!x.id.StartsWith("echo")).GroupBy(x=>Role(GameData.Hunters[x.id].role))) Console.WriteLine($"role {g.Key} n={g.Count()} mean {100*g.Average(x=>x.w):0.0}");
    }
    // the level a plain team needs at each breach (no gear, skills 1), 50% and 90%
    static void Require(int n){
        var core=new[]{"kai","sera","mina","doha"}; double prev=0; Console.WriteLine($"n={n} per level tested; Kai, Sera, Narae, Gunho, equal level, no gear, skill level 1; ungeared level needed on Auto");
        for(int i=0;i<28;i++){ double? L50=null,L90=null; double pp=0; double turns=0; for(int lv=1;lv<90&&L90==null;lv++){ var t=core.Select(c=>H(c,lv,1,1,i/4)).ToList(); int w=0; long tt=0; Parallel.For(0,n,k=>{var r=Battle.Run(new BattleSetup{seed=k*7919L+lv,allies=t,enemies=Foes(i,i+1)}); if(r.winner==Side.Ally)System.Threading.Interlocked.Increment(ref w); System.Threading.Interlocked.Add(ref tt,r.turns);}); double p=(double)w/n; if(L50==null&&p>=.5) L50=lv==1?1:lv-1+(.5-pp)/(p-pp); if(p>=.9){L90=lv==1?1:lv-1+(.9-pp)/(p-pp); turns=(double)tt/n;} pp=p; }
            Console.WriteLine($"{i/4+1}-{i%4+1} L{i+1,2} need50 {L50:0.0} need90 {L90:0.0} step {L90-prev:+0.0;-0.0} turns@90 {turns:0}  {string.Join("+",Foes(i,1).Select(f=>f.id+(f.boss?"*":"")))}"); prev=L90??0; } }
    static List<PlayerSave> Saves(int idx)=>Directory.GetFiles(SaveDir,$"p*_{idx}.json").OrderBy(f=>f).Select(f=>JsonSerializer.Deserialize<PlayerSave>(File.ReadAllText(f),J)).ToList();
    static void Margin(int n,int idx){ var saves=Saves(idx).Take(16).ToList(); Console.WriteLine($"{saves.Count} simulated saves at breach index {idx}; break-even enemy level over all 28 line-ups, {n} fights per step");
        var baseB=saves.Select(s=>Bel(Team(s),n,AllIdx)).ToArray(); Console.WriteLine($"baseline {baseB.Average():0.0}");
        void T(string name,Action<PlayerSave> f){ var d=saves.Select((s,i)=>{var c=Copy(s);f(c);return Bel(Team(c),n,AllIdx)-baseB[i];}).ToList(); double m=d.Average(),sd=Math.Sqrt(d.Sum(x=>(x-m)*(x-m))/(d.Count-1)); Console.WriteLine($"{name,-44} {m:+0.00;-0.00} levels  ±{1.96*sd/Math.Sqrt(d.Count):0.00}"); }
        T("no change (noise check)",s=>{});
        T("+5 levels, three teammates",s=>{foreach(var k in s.team){if(k.StartsWith("echo:"))s.EchoOf(k.Substring(5)).level+=5;else if(k!="kai"&&k!="")s.Hunter(k).level+=5;}});
        T("+5 levels, Kai (with 25 points)",s=>{s.kai.level+=5;s.kai.statPoints.str+=15;s.kai.statPoints.vit+=5;s.kai.statPoints.agi+=5;});
        T("+1 star, hunters on team",s=>{foreach(var h in s.hunters)h.stars=Math.Min(6,h.stars+1);});
        T("+1 level on all skills",s=>{s.kai.skillLevels=s.kai.skillLevels.Select(x=>x+1).ToArray();foreach(var h in s.hunters)h.skillLevels=h.skillLevels.Select(x=>x+1).ToArray();foreach(var e in s.echoes)e.skillLevels=e.skillLevels.Select(x=>x+1).ToArray();});
        T("+3 enhance on every worn piece",s=>{foreach(var g in s.inventory)g.enhance=Math.Min(10,g.enhance+3);});
        T("+4 item level on every worn piece",s=>{foreach(var g in s.inventory)g.itemLevel+=4;});
        T("all gear off",s=>{foreach(var g in s.inventory)g.equippedBy="";});
        foreach(var sl in Gear.Slots) T("no "+sl,s=>{foreach(var g in s.inventory.Where(g=>g.slot==sl))g.equippedBy="";});
        T("no set bonuses",s=>{foreach(var g in s.inventory)g.set=null;});
        T("no infusions",s=>{foreach(var g in s.inventory)g.infusion=Affinity.Surge;});
        T("no forged perks",s=>{foreach(var g in s.inventory)g.forged=null;});
        T("no duo pairs",s=>{foreach(var g in s.inventory)g.duo=null;});
        T("no stars (all at 1)",s=>{foreach(var h in s.hunters)h.stars=1;});
        T("no Kai inherited moves",s=>{s.cleared=0;});
        T("Kai points all Strength",s=>{int p=s.kai.statPoints.str+s.kai.statPoints.vit+s.kai.statPoints.agi;s.kai.statPoints=new StatPoints(p,0,0);});
        T("Kai points all Vitality",s=>{int p=s.kai.statPoints.str+s.kai.statPoints.vit+s.kai.statPoints.agi;s.kai.statPoints=new StatPoints(0,p,0);});
        T("Kai points all Agility",s=>{int p=s.kai.statPoints.str+s.kai.statPoints.vit+s.kai.statPoints.agi;s.kai.statPoints=new StatPoints(0,0,p);});
        T("Kai alone",s=>{s.team=new List<string>{"kai","","",""};}); T("team without Kai",s=>{s.team[s.team.IndexOf("kai")]="";});
    }
    // ---------- a sensible hand player
    public static Func<Battle,string,BattleAction?> Smart(List<UnitDef> al){
        var defs=new Dictionary<string,List<SkillDef>>(); for(int i=0;i<al.Count;i++){ var d=al[i]; var l=Battle.SkillsFor(d); if(d.relic!=null){var r=d.relic.Clone();r.slot=SkillSlot.Relic;l.Add(r);} if(d.extraSkills!=null)foreach(var x in d.extraSkills)l.Add(x.Clone()); if(d.passives?.Contains(KaiKit.Sunfall)==true){int u=l.FindIndex(z=>z.slot==SkillSlot.Ultimate); l[u]=KaiKit.HollowSunfall.Clone();} foreach(var s in l){int li=s.slot>=SkillSlot.Inherit1?1:(int)s.slot; int lv=d.skillLevels!=null&&li<d.skillLevels.Length?d.skillLevels[li]:1; s.mult*=1+.12*(lv-1); s.value*=1+.12*(lv-1);} defs["a"+i]=l; }
        return (b,id)=>{ if(id[0]!='a')return null; var us=b.Units; var me=us.First(u=>u.id==id); var foes=us.Where(u=>u.side==Side.Enemy&&u.alive).ToList(); var fr=us.Where(u=>u.side==Side.Ally&&u.alive).ToList();
            bool Has(UnitState u,StatusId s)=>u.statuses.Any(x=>x.id==s);
            double Dmg(UnitState t,double m){ double df=t.def*(Has(t,StatusId.DefDown)?.65:1); int mu=Affinities.Matchup(me.affinity,t.affinity); return 1.8*me.atk*(Has(me,StatusId.AtkUp)?1.25:1)*m*(1+.6*Math.Min(1,me.crit))*(mu>0?1.3:mu<0?.8:1)*(Has(t,StatusId.Mark)?1.25:1)*100/(100+df*.8); }
            double Threat(UnitState t){ double avg=fr.Average(f=>1.8*t.atk*100/(100+f.def*.8)); return avg*(t.boss?2.0:1.4); }
            double teamHit=fr.Average(f=>1.8*f.atk*.9); double HitVal(UnitState t,double m){ double d=Dmg(t,m),left=t.hp+t.shield; return Math.Min(d,left)+(d>=left?Threat(t)*2.5:0)+ (1-left/(t.maxHp+t.shield))*Math.Min(d,left)*.25; }
            double StVal(UnitState t,StatusApply s){ double ch=t.boss&&s.bossChance>0?s.bossChance:s.chance; if(s.id==StatusId.Charm&&t.boss)ch*=.5; if(s.ifMarked&&!Has(t,StatusId.Mark))return 0; bool has=Has(t,s.id); switch(s.id){ case StatusId.Stun:case StatusId.Charm: return has||Has(t,StatusId.Stun)||Has(t,StatusId.Charm)?0:ch*Threat(t); case StatusId.DefDown: return has?0:ch*teamHit*.2*fr.Count*s.turns; case StatusId.Mark: return has?0:ch*teamHit*.25*fr.Count*s.turns; case StatusId.Blind: return has?0:ch*Threat(t)*.5*s.turns; case StatusId.Burn: return has?0:ch*t.maxHp*.05*s.turns; case StatusId.Poison: { int st=t.statuses.Where(x=>x.id==StatusId.Poison).Sum(x=>x.stacks); return ch*t.maxHp*.04*(Math.Min(3,st+Math.Max(1,s.stacks))-st+ (st>0?.5*st:0))*s.turns; } } return 0; }
            BattleAction best=new BattleAction(id,SkillSlot.Basic); double bv=-1;
            foreach(var info in me.skills.Where(x=>x.ready)){ var s=defs[id].First(x=>x.slot==info.id); foreach(var t in foes){ double v=0; 
                if(s.kind==SkillKind.Single){ v+=HitVal(t,s.mult*Math.Max(1,s.hits)); foreach(var st in s.statuses) if(!st.onAllies)v+=StVal(t,st); v+=s.push/100*Threat(t); }
                else if(s.kind==SkillKind.All||(s.kind==SkillKind.Shield&&s.mult!=0)) foreach(var f in foes){ v+=HitVal(f,s.mult); foreach(var st in s.statuses)if(!st.onAllies)v+=StVal(f,st); v+=s.push/100*Threat(f); }
                if(s.kind==SkillKind.Heal) foreach(var f in fr){ double miss=f.maxHp-f.hp; double h=Math.Min(miss,f.maxHp*s.value+me.atk*.2); v+=h*(f.hp/f.maxHp<.35?2.2:1.1); if(s.shieldValue>0)v+=f.maxHp*s.shieldValue*.6; }
                if(s.kind==SkillKind.Shield&&s.value>0) foreach(var f in fr) v+=Math.Min(me.maxHp*s.value,Math.Max(0,f.maxHp*.4-f.shield))*.7;
                if(s.kind==SkillKind.Heal) foreach(var st in s.statuses)if(!st.onAllies) foreach(var f in foes)v+=StVal(f,st);
                foreach(var st in s.statuses) if(st.onAllies) foreach(var f in fr) if(!Has(f,st.id)) v+=1.8*f.atk*.25*st.turns*.8;
                v+=s.allyMeter/100*teamHit*fr.Count+s.selfMeter/100*teamHit; if(s.slot==SkillSlot.Basic)v*=1.0; else v*=1.0; 
                if(v>bv){bv=v;best=new BattleAction(id,s.slot,s.kind==SkillKind.Single?t.id:null);} if(s.kind!=SkillKind.Single)break; } }
            return best; }; }
    public static BattleAction? BasicOnly(Battle b,string id)=>id[0]=='a'?new BattleAction(id,SkillSlot.Basic):(BattleAction?)null;
    static void Play(int n){
        foreach(int idx in new[]{15,23,27,55}){ var saves=Saves(idx).Take(12).ToList(); if(saves.Count==0)continue; var rows=saves.Select(s=>{var t=Team(s);return (Bel(t,n,AllIdx),Bel(t,n,AllIdx,Smart(t)),Bel(t,n,AllIdx,BasicOnly));}).ToList(); var d=rows.Select(r=>r.Item2-r.Item1).ToList(); double m=d.Average(),sd=Math.Sqrt(d.Sum(x=>(x-m)*(x-m))/(d.Count-1)); Console.WriteLine($"saves at {idx}: Auto {rows.Average(r=>r.Item1):0.0}, sensible hand play {rows.Average(r=>r.Item2):0.0} ({m:+0.0;-0.0} ±{1.96*sd/Math.Sqrt(d.Count):0.0}), basic attacks only {rows.Average(r=>r.Item3):0.0}"); }
        foreach(var core in new[]{new[]{"kai","sera","mina","doha"},new[]{"kai","haru","ines","suki"},new[]{"kai","yuna","anselm","dex"},new[]{"kai","juno","calla","tavita"}}){ var t=core.Select(c=>H(c,20)).ToList(); Console.WriteLine($"{string.Join("+",core)} lvl20: Auto {Bel(t,n*2,AllIdx):0.0} hand {Bel(t,n*2,AllIdx,Smart(t)):0.0} basics {Bel(t,n*2,AllIdx,BasicOnly):0.0}"); }
    }
    static void Misc(int n){
        var teams=new[]{new[]{"kai","sera","mina","doha"},new[]{"kai","haru","rin","lucien"},new[]{"kai","yuna","anselm","dex"},new[]{"kai","juno","calla","tavita"}};
        Console.WriteLine("OATHS (break-even level change)"); foreach(var c in teams){ var t=c.Select(x=>H(x,20)).ToList(); double b=Bel(t,n,AllIdx); string line=string.Join("+",c)+$" base {b:0.0}"; foreach(var o in new[]{new[]{OathId.NoHealing},new[]{OathId.NoUltimate},new[]{OathId.HalfHealth},new[]{OathId.NoHealing,OathId.HalfHealth},new[]{OathId.NoHealing,OathId.NoUltimate,OathId.HalfHealth}}) line+=$" | {string.Join("&",o)} {Bel(t,n,AllIdx,null,o.ToList())-b:+0.0;-0.0}"; Console.WriteLine(line); }
        Console.WriteLine("TYPES off/on"); foreach(var c in teams){var t=c.Select(x=>H(x,20)).ToList(); Console.WriteLine(string.Join("+",c)+$" types on {Bel(t,n,AllIdx):0.0}, off {Bel(t,n,AllIdx,null,null,new Battle.Options{Affinities=false}):0.0}");}
        Console.WriteLine("TYPE vs DISTRICT: same kit (Sera's), each type, win% vs each district at enemy L30"); foreach(var ty in new[]{"sera","haru","eira"}){ var t=new[]{"kai",ty,"mina","doha"}.Select(x=>H(x,20)).ToList(); Console.WriteLine(ty+" "+GameData.TypeOf(ty)+" "+string.Join(" ",Enumerable.Range(0,7).Select(d=>$"d{d+1}:{Bel(t,n/2,new[]{d*4+1,d*4+2,d*4+3}):0.0}"))); }
    }
    static void GearT(int n){
        var t0=new[]{"kai","sera","mina","doha"}; double Go(Action<List<UnitDef>> f){var t=t0.Select(x=>H(x,20)).ToList();f(t);return Bel(t,n,AllIdx);} double b=Go(t=>{}); Console.WriteLine($"base {b:0.0}");
        foreach(SetEffect e in Enum.GetValues(typeof(SetEffect))) if(e!=SetEffect.None) Console.WriteLine($"4-piece {e} on Kai {Go(t=>t[0].setEffects=new(){e})-b:+0.0;-0.0}, on Sera {Go(t=>t[1].setEffects=new(){e})-b:+0.0;-0.0}, on Narae {Go(t=>t[2].setEffects=new(){e})-b:+0.0;-0.0}, on Gunho {Go(t=>t[3].setEffects=new(){e})-b:+0.0;-0.0}");
        foreach(ForgePerk e in Enum.GetValues(typeof(ForgePerk))) if(e!=ForgePerk.None) Console.WriteLine($"perk {e} on Kai {Go(t=>t[0].perks=new(){e})-b:+0.0;-0.0}, on Sera {Go(t=>t[1].perks=new(){e})-b:+0.0;-0.0}, on Gunho {Go(t=>t[3].perks=new(){e})-b:+0.0;-0.0}");
        foreach(var r in Relics.All) Console.WriteLine($"relic {r.name} (Epic +5) on Kai {Go(t=>t[0].relic=Relics.SkillFor(new GearItem{slot=GearSlot.Relic,relic=r.id,rarity=2,enhance=5}))-b:+0.0;-0.0}, on Gunho {Go(t=>t[3].relic=Relics.SkillFor(new GearItem{slot=GearSlot.Relic,relic=r.id,rarity=2,enhance=5}))-b:+0.0;-0.0}");
        foreach(var a in Infusion.Kinds) Console.WriteLine($"infusion {a} on Kai {Go(t=>t[0].infusion=a)-b:+0.0;-0.0}, on all four {Go(t=>{foreach(var u in t)u.infusion=a;})-b:+0.0;-0.0}");
        foreach(var d in Resonance.All) Console.WriteLine($"duo {d.name} on Kai+Sera {Go(t=>{t[0].duos=new(){d.id+":0"};t[1].duos=new(){d.id+":1"};})-b:+0.0;-0.0}");
        Console.WriteLine($"for scale: +1 level for all four {Go(t=>{for(int i=0;i<4;i++){t[i]=H(t0[i],21);}})-b:+0.0;-0.0}");
    }
    static void Teams(int n){
        int lv=20; var pool=Roster; var rng=new Rng(99); var cand=new HashSet<string>(); while(cand.Count<6000){ var t=new HashSet<string>(); while(t.Count<3)t.Add(pool[rng.Int(pool.Length)]); cand.Add(string.Join(",",t.OrderBy(x=>x))); }
        double Sc(string c,int m,int el,long sd){ var al=new[]{"kai"}.Concat(c.Split(',')).Select(x=>H(x,lv)).ToList(); int w=0; for(int k=0;k<m;k++) if(Battle.Run(new BattleSetup{seed=sd+k*7919L,allies=al,enemies=Foes(k%28,el)}).winner==Side.Ally)w++; return (double)w/m; }
        var r1=cand.AsParallel().Select(c=>(c,Sc(c,56,42,3))).OrderByDescending(x=>x.Item2).ToList(); Console.WriteLine($"6000 random trios with Kai, 56 fights each at enemy level 42: mean {r1.Average(x=>x.Item2):0.00}, p5 {r1[(int)(6000*.95)].Item2:0.00}, p95 {r1[300].Item2:0.00}");
        var top=r1.Take(150).Select(x=>x.c).AsParallel().Select(c=>(c,Bel(new[]{"kai"}.Concat(c.Split(',')).Select(x=>H(x,lv)).ToList(),280,AllIdx))).OrderByDescending(x=>x.Item2).ToList(); foreach(var t in top.Take(12)) Console.WriteLine($"{t.Item1} break-even {t.Item2:0.0}");
        Console.WriteLine("in the top 300 of 6000 (expected 18.4 each): "+string.Join(" ",r1.Take(300).SelectMany(x=>x.c.Split(',')).GroupBy(x=>x).OrderByDescending(g=>g.Count()).Select(g=>g.Key+":"+g.Count())));
        // swap climb from the best
        var cur=top[0].c.Split(',').ToList(); double cb=top[0].Item2; for(int pass=0;pass<2;pass++) for(int i=0;i<3;i++){ var opt=pool.Where(x=>!cur.Contains(x)).Select(x=>{var z=cur.ToList();z[i]=x;return (x,Bel(new[]{"kai"}.Concat(z).Select(q=>H(q,lv)).ToList(),560,AllIdx));}).OrderByDescending(x=>x.Item2).First(); if(opt.Item2>cb+.2){cur[i]=opt.x;cb=opt.Item2;} } Console.WriteLine($"best found: kai,{string.Join(",",cur)} break-even {cb:0.0}");
        foreach(var c in new[]{"kai,sera,mina,doha","sera,mina,doha,haru","kai,mags,bao,mina","kai,echo:drake,echo:orc,mina","kai,echo:drake,echo:orc,echo:demon"}) Console.WriteLine($"{c}: {Bel(c.Split(',').Select(x=>H(x,lv)).ToList(),560,AllIdx):0.0}");
    }
    static void LadderT(int n){
        Missions.Clock=()=>"x"; foreach(int idx in new[]{7,15,23,27,55,83}){ var saves=Saves(idx); if(saves.Count==0)continue; var w=new int[3]; var c=new int[3]; object lk=new(); Parallel.ForEach(saves,s=>{ for(int k=0;k<n;k++){ s.ladder=new LadderState{day="x",fights=k,tickets=5}; var rv=Ladder.Rivals(s,"x"); for(int i=0;i<3;i++){ var r=Battle.Run(Ladder.Setup(s,rv[i],k*7919L+i,"x")); lock(lk){c[i]++; if(r.winner==Side.Ally)w[i]++;} } } }); Console.WriteLine($"saves {idx} (n={c[0]} each): easy {100.0*w[0]/c[0]:0.0}% even {100.0*w[1]/c[1]:0.0}% hard {100.0*w[2]/c[2]:0.0}%"); }
        // new account, first district done, no gear work
        foreach(var tm in new[]{new[]{"kai","sera","mina","doha"},new[]{"kai","toma","pip","lio"}}){ var s=Progression.NewSave(); foreach(var id in tm.Skip(1)) if(s.Hunter(id)==null)s.hunters.Add(new HunterProgress{id=id}); s.team=tm.ToList(); s.kai.level=10; s.kai.statPoints=new StatPoints(45,0,0); foreach(var h in s.hunters)h.level=8; s.cleared=4; var w=new int[3]; for(int k=0;k<n*10;k++){ s.ladder=new LadderState{day="x",fights=k,tickets=5}; var rv=Ladder.Rivals(s,"x"); for(int i=0;i<3;i++) if(Battle.Run(Ladder.Setup(s,rv[i],k*7919L+i,"x")).winner==Side.Ally)w[i]++; } Console.WriteLine($"{string.Join("+",tm)} early: easy {10.0*w[0]/n:0}% even {10.0*w[1]/n:0}% hard {10.0*w[2]/n:0}%"); }
    }
    static void Status(int n){
        // bosses: share of boss turns lost to stun/charm; share of enemy health removed by poison and burn
        foreach(var c in new[]{"kai,sera,mina,doha","kai,juno,bao,kofi","kai,ezra,juno,kiri","kai,calla,corvin,wren","kai,isolde,rowan,silas","kai,estelle,tamsin,liv"}){ var t=c.Split(',').Select(x=>H(x,20)).ToList(); double b=Bel(t,n,BossIdx); int el=(int)Math.Round(b); long lost=0,all=0; double pois=0,burn=0,hit=0; int w=0; for(int k=0;k<n;k++){ var ev=new List<BattleEvent>(); var r=Battle.Run(new BattleSetup{seed=k*7919L+1,allies=t,enemies=Foes(BossIdx[k%7],el)}); if(r.winner==Side.Ally)w++; foreach(var e in r.events){ if(e.type==EventType.Stunned&&e.unitId=="e1"){lost++;all++;} if(e.type==EventType.Turn&&e.unitId=="e1")all++; if(e.type==EventType.StatusTick&&e.unitId=="e1"){ if(e.status==StatusId.Poison)pois+=e.amount; else burn+=e.amount;} if(e.type==EventType.Damage&&e.targetId=="e1")hit+=e.amount; } } double tot=pois+burn+hit; Console.WriteLine($"{c}: boss break-even {b:0.0}; at L{el} boss loses {100.0*lost/all:0}% of its turns; boss damage from poison {100*pois/tot:0}%, burn {100*burn/tot:0}%"); }
        // shields that shrink
        int shr=0,sh=0,fights=0; foreach(var c in new[]{"kai,mina,doha,hollis","kai,liv,tavita,ines","kai,sera,anselm,doha","kai,nadia,oren,sera"}){ var t=c.Split(',').Select(x=>H(x,30,1,5)).ToList(); for(int k=0;k<n;k++){ fights++; var last=new Dictionary<string,double>(); foreach(var e in Battle.Run(new BattleSetup{seed=k,allies=t,enemies=Foes(k%28,45)}).events){ if(e.type==EventType.Damage)last[e.targetId]=e.shield; if(e.type==EventType.Shield){ sh++; if(last.TryGetValue(e.targetId,out var p)&&e.shield<p-1)shr++; last[e.targetId]=e.shield; } } } } Console.WriteLine($"shield casts that lowered an existing shield: {shr} of {sh} in {fights} fights");
    }
    static void Checks(){
        Console.WriteLine("ultimate slot per echo: "+string.Join(", ",GameData.Districts.Select(d=>d.bossMonsterId+":"+string.Join("/",Battle.SkillsFor(new UnitDef{kind=UnitKind.Echo,id=d.bossMonsterId}).Select(s=>s.slot)))));
        Console.WriteLine("skills with nothing to scale: "+string.Join(", ",GameData.Hunters.Values.SelectMany(h=>h.skills.Where(s=>s.mult==0&&s.value==0).Select(s=>h.id+" "+s.name))));
        Console.WriteLine("Skill-slot moves with push: "+string.Join(", ",GameData.Hunters.Values.Where(h=>h.skills[1].push>0).Select(h=>h.id+" "+h.skills[1].push)));
        var sv=Progression.NewSave(); sv.echoes.Add(new EchoProgress{id="drake",level=45,tier=3}); Console.WriteLine("Echo rank 3 train preview: "+string.Join("; ",UpgradePreview.Train(sv,"echo:drake"))); sv.gold=1<<28; Progression.Train(sv,"echo:drake"); var t=Progression.TotalStats(sv,"echo:drake"); Console.WriteLine($"after real training HP {t.hp:0} ATK {t.atk:0} DEF {t.def:0}");
        foreach(int L in new[]{1,8,16,24,28,38,48}){ var m=GameData.MonsterStats("goblin",L); var h=GameData.HunterStats("lio",L); Console.WriteLine($"L{L}: enemy x{m.hp/620:0.00} hp x{m.atk/78/1.25:0.00} atk; hunter x{h.atk/106:0.00}; gold/xp {Breach.Rewards(L,false).gold}/{Breach.Rewards(L,false).xp}; xpToNext {GameData.XpToNext(L)}"); }
        for(int d=0;d<7;d++) Console.WriteLine($"d{d+1} boss replay: energy {Energy.Cost(d,3)}, gold/energy {Breach.Rewards(d*4+4,false).gold/(double)Energy.Cost(d,3):0.0}, xp/energy {Breach.Rewards(d*4+4,false).xp/(double)Energy.Cost(d,3):0.0}; hard tier gold/energy {Breach.Rewards(d*4+24,false).gold/(double)Energy.Cost(d,3):0.0}");
        double g=0; for(int l=1;l<99;l++){ g+=GameData.XpToNext(l)*3; if(l==19||l==39||l==98)Console.WriteLine($"gold to train 1->{l+1}: {g:0}"); }
    }
    static void Head(int n){ Console.WriteLine("breach level | break-even level of the team on arrival (its own line-up) | gap | Kai crit, share over 100%");
        foreach(int i in Enumerable.Range(0,84).Where(i=>i%4==3)){ var sv=Saves(i).Take(24).ToList(); if(sv.Count==0)continue; int L=Difficulties.Level(i%28/4,3,(Difficulty)(i/28)); var b=sv.Select(s=>Bel(Team(s),n,new[]{i%28})).ToList(); var c=sv.Select(s=>Progression.TotalStats(s,"kai").crit).ToList(); Console.WriteLine($"{(Difficulty)(i/28)} {i%28/4+1}-4 L{L} | {b.Average():0.0} | {b.Average()-L:+0.0;-0.0} | {100*c.Average():0}% max {100*c.Max():0}%, {c.Count(x=>x>1)}/{c.Count} over 100%"); } }
    static void Noise(int n){ var t0=new[]{"kai","sera","mina","doha"}; for(int i=0;i<3;i++){} double[] R(Action<List<UnitDef>> f)=>Enumerable.Range(0,8).Select(k=>{var t=t0.Select(x=>H(x,20)).ToList();f(t); int lo=20,hi=30; double prev=1; for(int l=18;l<34;l++){double p=WinAt(t,l,n,AllIdx,null,null,1000003L*(k+1)+l*17); if(p<.5)return l-1+(prev-.5)/(prev-p); prev=p;} return 34;}).ToArray();
        void P(string nm,double[] x){double m=x.Average(),sd=Math.Sqrt(x.Sum(v=>(v-m)*(v-m))/7);Console.WriteLine($"{nm}: {m:0.00} ±{1.96*sd/Math.Sqrt(8):0.00} (8 independent runs)");}
        P("base",R(t=>{})); foreach(var r in Relics.All) foreach(int w in new[]{0,1,2,3}) P($"{r.name} on {t0[w]}",R(t=>t[w].relic=Relics.SkillFor(new GearItem{slot=GearSlot.Relic,relic=r.id,rarity=2,enhance=5}))); P("Taunt perk on Kai",R(t=>t[0].perks=new(){ForgePerk.Taunt})); foreach(SetEffect e in new[]{SetEffect.Cleanse,SetEffect.Chain,SetEffect.Momentum,SetEffect.Execute,SetEffect.Leech}) P($"4-piece {e} on Sera",R(t=>t[1].setEffects=new(){e}));
        foreach(var z in new[]{(95,0,0),(0,95,0),(0,0,95),(57,19,19),(48,47,0)}) P($"Kai level 20 points STR/VIT/AGI {z}",R(t=>t[0].statPoints=new StatPoints(z.Item1,z.Item2,z.Item3))); }
    static void Types(int n){ var f=typeof(GameData).GetFields(System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public).First(x=>typeof(IDictionary<string,Affinity>).IsAssignableFrom(x.FieldType)&&((IDictionary<string,Affinity>)x.GetValue(null)).ContainsKey("sera")); var d=(IDictionary<string,Affinity>)f.GetValue(null); var types=((Affinity[])Enum.GetValues(typeof(Affinity)));
        foreach(var ty in types){ d["sera"]=ty; var t=new[]{"kai","sera","mina","doha"}.Select(x=>H(x,20)).ToList(); Console.WriteLine($"Sera as {ty,-8} all {Bel(t,n*2,AllIdx):0.0} | "+string.Join(" ",Enumerable.Range(0,7).Select(k=>$"d{k+1}:{Bel(t,n,new[]{k*4,k*4+1,k*4+2,k*4+3}):0.0}"))); } }
    static void Odds(){ long N=20_000_000; var c=new long[5]; object lk=new(); Parallel.For(0,8,t=>{var r=new Rng(t*999331L+5); var l=new long[5]; for(long i=0;i<N/8;i++) l[(int)Recruit.RollRank(r)]++; lock(lk) for(int i=0;i<5;i++)c[i]+=l[i];}); foreach(HunterRank r in Enum.GetValues(typeof(HunterRank))) Console.WriteLine($"{r}: shown {Recruit.Odds[r]}%, measured {100.0*c[(int)r]/N:0.000}% ±{196*Se(c[(int)r]/(double)N,(int)N):0.000}");
        var rg=new Rng(4); int pity=0; long s=0,gu=0; int mx=0,since=0; for(int i=0;i<4_000_000;i++){ since++; var x=Recruit.Roll(rg,ref pity,1)[0]; if(x.rank==HunterRank.S){s++;if(x.guaranteed)gu++;mx=Math.Max(mx,since);since=0;} } Console.WriteLine($"with the guarantee, 4,000,000 calls: S {s/40000.0:0.00}% of calls, {100.0*gu/s:0}% of S from the guarantee, longest wait {mx}");
        var pc=new Dictionary<string,int>(); for(int i=0;i<2_000_000;i++){var x=Recruit.Roll(rg,ref pity,1)[0];pc[x.hunterId]=pc.GetValueOrDefault(x.hunterId)+1;} foreach(var g in Recruit.Pool) Console.WriteLine($"{g.Key} pool {g.Value.Length}: lowest/highest hunter share {100.0*g.Value.Min(x=>pc[x])/g.Value.Sum(x=>pc[x]):0.0}/{100.0*g.Value.Max(x=>pc[x])/g.Value.Sum(x=>pc[x]):0.0}% (even {100.0/g.Value.Length:0.0})"); Console.WriteLine("hunters missing from the pool: "+string.Join(",",Roster.Except(Recruit.Pool.SelectMany(p=>p.Value))));
    }
}

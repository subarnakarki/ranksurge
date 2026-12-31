// A simulated player: sessions, energy, summons, gear and spending. Usage is at the top of Program.cs.
// A free player simulated day by day with the game's own rules (Core/). See Program.cs for the commands.
using System; using System.Collections.Generic; using System.Linq; using System.Text.Json; using Ranksurge.Core;
public class Clear { public int day, session, tries, turns, allyAlive; public double winAtFirstTry, winAtClear; public int kai, team, power, gear; public string save, saveFirst; }
public class Journey
{
    [ThreadStatic] public static string Today;
    public static readonly JsonSerializerOptions J = new JsonSerializerOptions { IncludeFields = true };
    public static PlayerSave Copy(PlayerSave s) => JsonSerializer.Deserialize<PlayerSave>(JsonSerializer.Serialize(s, J), J);
    public PlayerSave S; public Rng R; public Clear[] Clears = new Clear[84]; public int Next; public int Days;
    public List<string> Ledger = new List<string>();
    public long t0 = 1_700_000_000; public int pulls, sCount; public double crystalsIn, goldIn, goldSpent, energySpent; public Dictionary<string,double> crystalBy = new();
    public int firstSigilKai = -1; public int lossesStory;
    public bool keepSaves; public int probe = 40; public bool pushOnlyIfLikely; public Func<Battle,string,BattleAction?> choose;
    public int ladderFights, ladderWins; public int ladderEnergy; public int mode=0, perSession=999; int fought;
    static readonly HashSet<string> Healers = new() { "mina","suki","anselm","amara","nadia","liv" };
    static (int d,int b,Difficulty t) At(int i) => ((i%28)/4, i%4, (Difficulty)(i/28));
    void Cr(string k,int before){ int d=S.crystals-before; crystalBy[k]=crystalBy.GetValueOrDefault(k)+d; crystalsIn+=d; }

    public Journey(int seed) {
        R = new Rng(seed*7919L+13); Missions.Clock = () => Today;
        S = Progression.NewSave(storyStart:true); Today="d1"; long now=t0;
        Energy.Tick(S, now);
        var p = new TutorialPacing();
        S.tutorialStep=(int)TutorialStep.FirstSummon; Tutorial.OpenSummon(S,p,R,now); pulls+=10; Tutorial.FinishSummon(S); Tutorial.TeamUp(S,now);
    }
    public double WinRate(PlayerSave s,int i,int n,long seed,Func<Battle,string,BattleAction?> ch=null){ var (d,b,t)=At(i); int w=0; for(int k=0;k<n;k++) if(Battle.Run(Progression.TeamSetup(s,d,b,seed+k*104729L,null,t),null,ch).winner==Side.Ally) w++; return (double)w/n; }

    public void Run(int days) {
        for (int day=1; day<=days; day++) {
            Today="d"+day; Days=day; long now=t0+(day-1)*86400L;
            int c0=S.crystals; LoginRewards.Claim(S,Today); Cr("login",c0);
            while(S.sTickets>0) Progression.UseSTicket(S,R);
            int sessions = 2;
            for (int k=0;k<sessions;k++) { long tn = now + (k==0? 8:20)*3600L; Session(day,k,tn,k==sessions-1); }
            Ledger.Add($"{day},{Next},{S.kai.level},{TeamLevel():0.0},{Progression.TeamPower(S)},{S.gold},{S.crystals},{pulls},{S.evolveStones},{S.skillBooks},{S.cores.Sum()},{S.shards},{S.hunters.Count},{S.sigils},{S.hunters.Max(h=>h.stars)},{S.inventory.Count}");
        }
    }
    public double TeamLevel()=>S.team.Where(k=>k!=""&&k!="kai").Select(k=>(double)Progression.LevelOf(S,k)).DefaultIfEmpty(1).Average();
    void Session(int day,int k,long now,bool last) {
        fought=0;
        foreach(var t in Expeditions.CollectAll(S,now)) {}
        Invest(now);
        Push(day,k,now);
        // ladder: 5 tickets on the last session
        if (last && Ladder.Unlocked(S)) while (Ladder.State(S,Today).tickets>0) {
            var riv=Ladder.Rivals(S,Today)[(int)RivalLevel.Even]; int c0=S.crystals;
            Ladder.TakeTicket(S,Today); var res=Battle.Run(Ladder.Setup(S,riv,R.Int(1<<30),Today)); Ladder.Finish(S,riv,res.winner,Today); Cr("ladder",c0); ladderFights++; if(res.winner==Side.Ally) ladderWins++;
        }
        for (int loop=0; loop<4; loop++) {
            Farm(now);
            Invest(now);
            int before=Next; Push(day,k,now);
            ClaimMissions();
            if (Energy.Amount(S,now) < 14 && S.energy.freeRefills>0) { Energy.Refill(S,Today,now,free:true); continue; }
            if (Next==before) break;
        }
        if (Expeditions.Unlocked(S)) foreach(var id in Expeditions.Bench(S).OrderByDescending(x=>GameData.Hunters[x].rank).ThenByDescending(x=>S.Hunter(x).stars).ToList()) { if (Expeditions.StartBlock(S,id,8,now)==null) Expeditions.Start(S,id,8,now); }
        ClaimMissions(); Invest(now);
    }
    void ClaimMissions() {
        int c0=S.crystals;
        for(int i=0;i<Missions.Dailies.Length;i++) if(Missions.DailyDone(S,i,Today)&&!Missions.DailyClaimed(S,i,Today)) Missions.ClaimDaily(S,i,Today);
        if(Missions.AllDailiesClaimed(S,Today)&&!Missions.ChestClaimed(S,Today)) Missions.ClaimChest(S,Today);
        Cr("missions",c0); c0=S.crystals;
        for(int i=0;i<Missions.Achievements.Length;i++) if(Missions.AchievementDone(S,i)&&!Missions.AchievementClaimed(S,i)) Missions.ClaimAchievement(S,i);
        Cr("achievements",c0);
    }
    int totalTurnsPending; public long storyTurns, normalTurns, d1turns; int tries; double pFirst; string saveFirst;
    void Push(int day,int k,long now) {
        int fails=0;
        while (Next<84 && fails<3 && fought<perSession) {
            fought++; totalTurnsPending=0;
            var (d,b,t)=At(Next);
            if (tries==0) { pFirst=probe>0?WinRate(S,Next,probe,777+day*31+k):-1; if(keepSaves) saveFirst=JsonSerializer.Serialize(S,J); }
            var res=Battle.Run(Progression.TeamSetup(S,d,b,R.Int(1<<30),null,t),null,choose);
            tries++; storyTurns+=res.turns; if(Next<28&&day==1) d1turns+=res.turns; if(Next<28) normalTurns+=res.turns;
            int c0=S.crystals; int dq=0;
            int kl=S.kai.level, tl=(int)TeamLevel(), pw=Progression.TeamPower(S);
            var o=Progression.FinishBreach(S,d,b,res.winner,R,Today,now,t); dq=o.dailyQuestCrystals;
            crystalBy["first clears"]=crystalBy.GetValueOrDefault("first clears")+o.crystals; crystalBy["daily quest"]=crystalBy.GetValueOrDefault("daily quest")+dq; crystalsIn+=o.crystals+dq;
            goldIn+=o.gold;
            if(!o.won){fails++;lossesStory++; if(mode>=5) Listen(d,b,t); continue;}
            if(Tutorial.Step(S)==TutorialStep.Stage1){ Tutorial.FinishStage1(S,new TutorialPacing(),Side.Ally,now); Tutorial.RankUpKai(S,new TutorialPacing(),now); Tutorial.FinishHook(S,new TutorialPacing(),now);}
            if (o.sigils>0 && firstSigilKai<0) firstSigilKai=S.kai.level;
            Clears[Next]=new Clear{day=day,session=k,tries=tries,turns=res.turns,winAtFirstTry=pFirst,kai=kl,team=tl,power=pw,save=saveFirst};
            Next++; tries=0; fails=0;
            if(o.echoOffer!=null) Progression.BindEcho(S,d,R);
            Invest(now);
        }
    }
    // Mode 5 makes the first change the defeat page offers after each loss, and spends gold on nothing else. Its team, gear, summons and stat points are chosen as in mode 1. Mode 6 is the
    // same player with a page that only knows training.
    void Listen(int d,int b,Difficulty t) {
        var f=TeamAdvice.For(S,Breach.Enemies(d,b,t)).FirstOrDefault(x=>mode==5||!x.Paid||x.kind==TeamFix.Kind.Train); if(f==null) return;
        if(f.Paid) { int g0=S.gold; TeamAdvice.Buy(S,f); goldSpent+=g0-S.gold; }
        else if(f.kind==TeamFix.Kind.Gear) Progression.AutoEquip(S,f.who);
        else { var now=S.team.ToList(); now[f.slot]=f.who; Progression.SetTeam(S,now); }
    }
    int farmAt=-1;
    int FarmTarget() {
        // newest cleared boss breach the team wins reliably, else the newest cleared breach it wins
        var list=Enumerable.Range(0,Next).Where(i=>i%4==3).OrderByDescending(i=>Difficulties.Level(At(i).d,At(i).b,At(i).t)).Concat(Enumerable.Range(0,Next).Reverse());
        foreach(var i in list) if(WinRate(S,i,10,R.Int(1<<30))>=0.9) return i;
        return 0;
    }
    void Farm(long now) {
        if(Next==0) return; int i=FarmTarget(); var (d,b,t)=At(i); int cost=Energy.Cost(d,b); int n=0;
        while(Energy.Amount(S,now)>=cost && n<60) {
            var res=Battle.Run(Progression.TeamSetup(S,d,b,R.Int(1<<30),null,t));
            var o=Progression.FinishBreach(S,d,b,res.winner,R,Today,now,t); energySpent+=o.energySpent; goldIn+=o.gold; crystalBy["daily quest"]=crystalBy.GetValueOrDefault("daily quest")+o.dailyQuestCrystals; crystalsIn+=o.dailyQuestCrystals; n++;
            if(o.won&&o.echoOffer!=null) Progression.BindEcho(S,d,R);
        }
    }
    // ---- spending: greedy on the Power number the game shows
    static double PowerAt(PlayerSave s,string key,int level) { 
        StatBlock b = key.StartsWith("echo:")? GameData.MonsterStats(key.Substring(5),level,echo:true,echoTier:s.EchoOf(key.Substring(5)).tier): GameData.HunterStats(key,level,s.Hunter(key).stars);
        return b.hp/10+b.atk*2+b.def; }
    void PickTeam() {
        int kl=S.kai.level; double bud=S.gold*0.5;
        double Pot(string key){ int l=Progression.LevelOf(S,key); double g=bud/2; int cap=Math.Min(Math.Max(l,kl),Progression.LevelCapOf(S,key)); while(l<cap){ double c=GameData.XpToNext(l)*3; if(c>g)break; g-=c; l++; } return PowerAt(S,key,l)*(S.team.Contains(key)?1.05:1); }
        var all=S.hunters.Select(h=>h.id).Where(id=>!Expeditions.Away(S,id)||S.team.Contains(id)).ToList();
        var heal=all.Where(Healers.Contains).OrderByDescending(Pot).FirstOrDefault();
        var rest=all.Where(x=>!Healers.Contains(x)).Concat(S.echoes.Select(e=>"echo:"+e.id)).OrderByDescending(Pot).ToList();
        var team=new List<string>{"kai"}; if(heal!=null) team.Add(heal); team.AddRange(rest.Take(4-team.Count)); 
        foreach(var h in all.Where(x=>!team.Contains(x)).OrderByDescending(Pot)) if(team.Count<4) team.Add(h);
        while(team.Count<4) team.Add("");
        var old=S.team.ToList(); Progression.SetTeam(S,team);
        foreach(var g in S.inventory) if(g.Equipped&&!team.Contains(g.equippedBy)) g.equippedBy="";
    }
    void Invest(long now) {
        if(mode==2) return; ClaimMissions();
        // summons: one a day for the mission, tens otherwise
        while(mode!=3&&S.crystals>=Recruit.CostTen){ var r=Progression.Recruit(S,10,R); pulls+=10; sCount+=r.Count(x=>x.rank==HunterRank.S);} 
        if(mode!=3&&Missions.DailyProgress(S,2,Today)==0&&S.crystals>=100&&S.cleared>=2){ Progression.Recruit(S,1,R); pulls++; ClaimMissions(); }
        while(S.shards>=220){ if(S.shards>=600&&ShardShop.Choices(S,ShardShop.Offer("pick-s")).Count>0) ShardShop.Buy(S,"pick-s",ShardShop.Choices(S,ShardShop.Offer("pick-s")).OrderByDescending(x=>S.Hunter(x)?.stars??0).First(),R,Today,now); else break; }
        PickTeam();
        int p=S.kai.unspentPoints; if(p>=5){ int u=p/5; if(Program.Vit) Progression.SpendStatPoint(S,"vit",u*5); else {Progression.SpendStatPoint(S,"str",u*3); Progression.SpendStatPoint(S,"vit",u); Progression.SpendStatPoint(S,"agi",u);}} 
        foreach(var e in S.echoes) while(e.tier<5&&e.shards>=EchoRank.CostToNext(e.tier)) EchoRank.RankUp(S,e.id);
        if(mode!=4) foreach(var key in S.team.Where(x=>x!="")) Progression.AutoEquip(S,key);
        Progression.BulkSalvage(S,2);
        if(mode>=5) { ClaimMissions(); return; }
        if(mode==1||mode>=3){ for(int g=0;g<300;g++){ var low=S.team.Where(x=>x!=""&&x!="kai"&&Progression.LevelOf(S,x)<Progression.LevelCapOf(S,x)).OrderBy(x=>Progression.LevelOf(S,x)).FirstOrDefault(); if(low==null||Progression.TrainCost(S,low)>S.gold)break; Progression.Train(S,low);} ClaimMissions(); return; }
        foreach(var g in S.inventory.Where(g=>g.Equipped&&GearGrowth.Ready(g)).ToList()) while(GearGrowth.Block(S,g)==null) GearGrowth.Evolve(S,g.id,R);
        foreach(var g in S.inventory.Where(g=>g.Equipped&&g.slot==GearSlot.Weapon&&g.infusion==Affinity.Surge).ToList()) foreach(var a in new[]{Affinity.Frost,Affinity.Storm,Affinity.Ember}) if(Infusion.Block(S,g,a)==null){Infusion.Infuse(S,g.id,a);break;}
        // gold: best power per gold among train, enhance, skill
        for(int guard=0;guard<400;guard++) {
            double best=0; Action act=null;
            foreach(var key in S.team.Where(x=>x!="")) {
                double pw=Progression.Power(S,key);
                if(key!="kai"&&Progression.LevelOf(S,key)<Progression.LevelCapOf(S,key)) { int c=Progression.TrainCost(S,key); int l=Progression.LevelOf(S,key); double v=(PowerAt(S,key,l+1)-PowerAt(S,key,l))/c; if(c<=S.gold&&v>best){best=v;act=()=>Progression.Train(S,key);} }
                foreach(SkillSlot sl in new[]{SkillSlot.Basic,SkillSlot.Skill,SkillSlot.Ultimate}) {
                    if(key.StartsWith("echo:")&&sl==SkillSlot.Ultimate) continue;
                    if(S.skillBooks>0&&Progression.SkillUpgradeBlock(S,key,sl,true)==null){best=1e9;act=()=>Progression.UpgradeSkill(S,key,sl,true);} 
                    else if(Progression.SkillUpgradeBlock(S,key,sl)==null){ double v=pw*0.03/Progression.SkillUpgradeCost(S,key,sl); if(v>best){best=v;act=()=>Progression.UpgradeSkill(S,key,sl);} } }
                foreach(var g in Progression.GearOf(S,key)) if(g.enhance<10&&g.rarity>=1){ int c=Gear.EnhanceCost(g); if(c>S.gold)continue; var a=Gear.ItemStats(g); var q=Gear.ItemStats(g,g.enhance+1); double v=((q.hp-a.hp)/10+(q.atk-a.atk)*2+(q.def-a.def)+(q.spd-a.spd)*4+(q.crit-a.crit)*600)/c; if(v>best){best=v;var id=g.id;act=()=>Progression.Enhance(S,id);} }
            }
            if(act==null)break; int g0=S.gold; act(); goldSpent+=g0-S.gold;
        }
        ClaimMissions();
    }
}

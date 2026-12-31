using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>The player's arena record: points, today's tickets and the fights so far.</summary>
    [Serializable]
    public sealed class LadderState
    {
        public string day = "";
        public int tickets = Ladder.TicketsPerDay;
        public int points, best, fights, wins;
        /// <summary>Extra tickets bought today with crystals.</summary>
        public int bought;
        /// <summary>The Monday of the week weekFights belongs to, and the fights in it.</summary>
        public string week = "";
        public int weekFights;
        /// <summary>Weekly rank reward waiting to be claimed: the crystals, and the rank that earned them.</summary>
        public int rewardCrystals;
        public string rewardTier = "";
    }

    public enum RivalLevel { Easy, Even, Hard }

    /// <summary>One computer-controlled guild to fight: three hunters matched to the player's team.</summary>
    public sealed class Rival
    {
        public string name;
        public RivalLevel level;
        public List<UnitDef> team = new List<UnitDef>();
        public int power;
        public int winPoints, lossPoints, crystals, gold;
    }

    public sealed class LadderOutcome
    {
        public bool won;
        public int pointsBefore, pointsAfter, crystals, gold;
        public string tierBefore, tierAfter;
    }

    /// <summary>
    /// Unity-side addition: an arena ladder against computer-controlled guilds. Opens once the first district
    /// is cleared. Five tickets a day; each fight uses one. Three rivals are offered at a time (easy, even, hard),
    /// built from the player's own team strength, and a new set comes after every fight.
    /// </summary>
    public static class Ladder
    {
        public const int TicketsPerDay = 5;
        /// <summary>Extra tickets a day can be bought with crystals, at this price each.</summary>
        public const int ExtraTicketsPerDay = 5, ExtraTicketCrystals = 50;

        public static int ExtraTicketsLeft(PlayerSave s, string today) => Math.Max(0, ExtraTicketsPerDay - State(s, today).bought);

        /// <summary>Why another ticket can't be bought now, or null.</summary>
        public static string BuyTicketBlock(PlayerSave s, string today)
        {
            if (string.IsNullOrEmpty(today)) return "No date";
            if (!Unlocked(s)) return "The arena opens after the first district is cleared";
            if (ExtraTicketsLeft(s, today) <= 0) return "No more tickets for sale today";
            if (s.crystals < ExtraTicketCrystals) return "Not enough crystals";
            return null;
        }

        public static void BuyTicket(PlayerSave s, string today)
        {
            var why = BuyTicketBlock(s, today);
            if (why != null) throw new RulesException(why);
            var l = State(s, today);
            s.crystals -= ExtraTicketCrystals;
            l.bought++;
            l.tickets++;
        }
        public static int UnlockCleared => GameData.BreachesPerDistrict;

        static readonly string[] Guilds =
        {
            "Ashgrove Wardens", "Tidecall Pact", "Ninth Lantern", "Crimson Ferry Guild", "Halcyon Breakers",
            "Saltglass Company", "Iron Kite Hunters", "Moonwell Order", "Gravel Saints", "Northgate Vanguard",
            "Emberline Crew", "Quiet Thorn Society", "Rustbell Union", "Silver Wake", "Hollow Pine Watch",
        };

        public static readonly (string name, int min)[] Tiers =
            { ("Bronze", 0), ("Silver", 100), ("Gold", 300), ("Platinum", 600), ("Surge", 1000) };

        /// <summary>Crystals for each rank (Tiers), paid once a week for the rank held when the week ends.</summary>
        public static readonly int[] WeeklyCrystals = { 30, 60, 100, 150, 200 };

        public static int WeeklyReward(int points)
        {
            int c = 0;
            for (int i = 0; i < Tiers.Length; i++) if (points >= Tiers[i].min) c = WeeklyCrystals[i];
            return c;
        }

        /// <summary>Closes the last week once a later one starts. A week without a fight pays nothing. A reward nobody
        /// claimed is kept: the new one is added to it.</summary>
        static void TurnWeek(LadderState l, string today)
        {
            var week = CalendarDay.WeekOf(today);
            if (string.IsNullOrEmpty(l.week)) { l.week = week; return; }
            if (!CalendarDay.IsNew(l.week, week, 7)) return; // a clock set back into last week is still this week
            if (l.weekFights > 0) { l.rewardCrystals += WeeklyReward(l.points); l.rewardTier = Tier(l.points); }
            l.week = week;
            l.weekFights = 0;
        }

        /// <summary>Pays the waiting weekly reward and returns it (0 when there is none).</summary>
        public static int ClaimWeekly(PlayerSave s, string today)
        {
            var l = State(s, today);
            int c = l.rewardCrystals;
            s.crystals += c;
            l.rewardCrystals = 0;
            l.rewardTier = "";
            return c;
        }

        public static string Tier(int points)
        {
            string t = Tiers[0].name;
            foreach (var (name, min) in Tiers) if (points >= min) t = name;
            return t;
        }

        /// <summary>Points needed for the next tier, or 0 at the top.</summary>
        public static int NextTierAt(int points)
        {
            foreach (var (_, min) in Tiers) if (min > points) return min;
            return 0;
        }

        /// <summary>Rival power as a share of the player's team power (tuned with simulated fights).</summary>
        public const double EasyShare = 0.75, EvenShare = 0.95, HardShare = 1.15;

        /// <summary>
        /// Rivals carry a larger share against higher teams. Four grown hunters who heal and shield each other are worth
        /// far more than their Power says, so without this every fight from level 16 on was won (agent-tools/balance-sim ladder).
        /// </summary>
        public static double GrowthShare(double teamLevel) =>
            1 + 0.025 * Math.Max(0, Math.Min(10, teamLevel - 6)) + 0.007 * Math.Max(0, Math.Min(50, teamLevel - 16));

        static double Power(StatBlock b) => JsMath.Round(b.hp) / 10 + JsMath.Round(b.atk) * 2 + JsMath.Round(b.def);

        public static bool Unlocked(PlayerSave s) => s.cleared >= UnlockCleared;

        /// <summary>Today's state. Tickets refill when the day changes.</summary>
        public static LadderState State(PlayerSave s, string today)
        {
            var l = s.ladder ?? (s.ladder = new LadderState());
            if (!string.IsNullOrEmpty(today)) TurnWeek(l, today);
            if (today != null && CalendarDay.IsNew(l.day, today)) { l.day = today; l.tickets = TicketsPerDay; l.bought = 0; }
            return l;
        }

        /// <summary>The three rivals on offer now: easy, even and hard.</summary>
        public static List<Rival> Rivals(PlayerSave s, string today)
        {
            State(s, today);
            return Drawn(s, today);
        }

        /// <summary>The rivals drawn on a day for the player's next fight. Changes nothing, so an older day can be asked for.</summary>
        public static List<Rival> Drawn(PlayerSave s, string today)
        {
            long seed = Hash(today ?? "") * 31 + (s.ladder?.fights ?? 0) * 7919 + 17;
            var r = new Rng(seed);
            var names = Guilds.OrderBy(_ => r.Next()).Take(3).ToList();
            return Enum.GetValues(typeof(RivalLevel)).Cast<RivalLevel>()
                .Select((lv, i) => Make(s, names[i], lv, new Rng(seed + 101 * (i + 1)))).ToList();
        }

        static Rival Make(PlayerSave s, string name, RivalLevel lv, Rng r)
        {
            var keys = s.team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            var defs = keys.Select(k => Progression.UnitDefOf(s, k)).ToList();
            int level = Math.Max(1, (int)Math.Round(defs.Average(d => (double)d.level)));
            int stars = Math.Max(1, (int)Math.Round(keys.Average(k => (double)Progression.StarsOf(s, k))));

            // How much gear adds to the team, as a share of base stats; rivals carry the same share.
            var baseSum = keys.Select(k => Progression.BaseStats(s, k)).Aggregate(new StatBlock(), (a, b) => a + b);
            var bonusSum = defs.Aggregate(new StatBlock(), (a, d) => a + d.bonus);
            double Share(double bonus, double b) => b > 0 ? bonus / b : 0;
            double hpS = Share(bonusSum.hp, baseSum.hp), atkS = Share(bonusSum.atk, baseSum.atk), defS = Share(bonusSum.def, baseSum.def);
            // Power counts neither speed nor critical chance, so rivals get the team's average gear bonus for both.
            double spdB = bonusSum.spd / keys.Count, critB = bonusSum.crit / keys.Count;

            // Each rival guild is scaled to a set share of the team's power: three of them against four.
            double target = (lv == RivalLevel.Easy ? EasyShare : lv == RivalLevel.Even ? EvenShare : HardShare) * GrowthShare(level) * Progression.TeamPower(s);
            int rl = Math.Max(1, Math.Min(Breach.HunterLevelCap, level + (lv == RivalLevel.Hard ? 2 : lv == RivalLevel.Easy ? -2 : 0)));
            int skill = Math.Max(1, (int)Math.Round(defs.Average(d => d.skillLevels?.Average() ?? 1)));

            var pool = GameData.Hunters.Keys.Where(k => k != "kai").OrderBy(_ => r.Next()).Take(3).ToList();
            var stats = pool.Select(id => GameData.HunterStats(id, rl, stars)).ToList();
            var geared = stats.Select(b => new StatBlock(b.hp * (1 + hpS), b.atk * (1 + atkS), b.def * (1 + defS), b.spd, b.crit)).ToList();
            double raw = geared.Sum(Power);
            double f = raw > 0 ? target / raw : 1;
            var rival = new Rival { name = name, level = lv };
            for (int i = 0; i < pool.Count; i++)
            {
                var b = stats[i]; var g = geared[i];
                var bonus = new StatBlock(g.hp * f - b.hp, g.atk * f - b.atk, g.def * f - b.def, spdB, critB);
                rival.team.Add(new UnitDef { kind = UnitKind.Hunter, id = pool[i], level = rl, stars = stars, skillLevels = new[] { skill, skill, skill }, bonus = bonus });
                rival.power += (int)Power(b + bonus);
            }
            rival.winPoints = lv == RivalLevel.Easy ? 10 : lv == RivalLevel.Even ? 20 : 32;
            // Loss points rise with the rival level, mirroring the win ladder. They used to run the
            // other way (12/8/4), so Hard both paid the most for a win and cost the least for a loss
            // and Easy was a trap (2026-12-15 review).
            rival.lossPoints = lv == RivalLevel.Easy ? 4 : lv == RivalLevel.Even ? 8 : 12;
            rival.crystals = lv == RivalLevel.Easy ? 15 : lv == RivalLevel.Even ? 30 : 50;
            rival.gold = 400 + 40 * rl;
            return rival;
        }

        public static BattleSetup Setup(PlayerSave s, Rival rival, long seed, string today)
        {
            if (!Unlocked(s)) throw new RulesException("The arena opens after the first district is cleared");
            if (today == null) throw new RulesException("No date");
            return new BattleSetup
            {
                seed = seed,
                allies = s.team.Where(k => !string.IsNullOrEmpty(k)).Select(k => Progression.UnitDefOf(s, k)).ToList(),
                enemies = rival.team.ToList(),
            };
        }

        /// <summary>Uses a ticket. Called when a fight starts, so leaving one is no free second try (Subarna, 2026-12-31).</summary>
        public static void TakeTicket(PlayerSave s, string today)
        {
            if (!Unlocked(s)) throw new RulesException("The arena opens after the first district is cleared");
            var l = State(s, today);
            if (l.tickets <= 0) throw new RulesException("No arena tickets left today");
            l.tickets--;
        }

        /// <summary>Moves points and pays a win. A loss costs a few points, never below zero. The ticket went when the fight started.</summary>
        public static LadderOutcome Finish(PlayerSave s, Rival rival, Side winner, string today)
        {
            var l = State(s, today);
            var o = new LadderOutcome { won = winner == Side.Ally, pointsBefore = l.points, tierBefore = Tier(l.points) };
            l.fights++;
            l.weekFights++;
            s.stats.battles++;
            if (o.won)
            {
                l.wins++;
                l.points += rival.winPoints;
                s.crystals += rival.crystals;
                s.gold += rival.gold;
                o.crystals = rival.crystals; o.gold = rival.gold;
                s.stats.wins++;
                Missions.Track(s, MissionKind.Win, 1, today);
            }
            else
            {
                l.points = Math.Max(0, l.points - rival.lossPoints);
                s.stats.losses++;
            }
            l.best = Math.Max(l.best, l.points);
            o.pointsAfter = l.points;
            o.tierAfter = Tier(l.points);
            return o;
        }

        static long Hash(string text)
        {
            long h = 1125899906842597L;
            foreach (char c in text) h = unchecked(31 * h + c);
            return h & 0x7fffffff;
        }
    }
}

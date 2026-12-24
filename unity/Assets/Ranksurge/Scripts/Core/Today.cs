using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    public enum ChoreKind { Login, Trip, Goals, Daily, Quest, Chest, Send, Arena }
    public enum ChoreState { Ready, Open, Done }

    /// <summary>What was collected, for one line on screen.</summary>
    public sealed class Haul
    {
        public int crystals, gold, refills, sTickets, xp, stones, books, cores;

        public void Add(Haul o)
        {
            crystals += o.crystals; gold += o.gold; refills += o.refills; sTickets += o.sTickets;
            xp += o.xp; stones += o.stones; books += o.books; cores += o.cores;
        }

        /// <summary>"150 crystals, 3,000 gold and an energy refill"</summary>
        public string Words
        {
            get
            {
                var p = new List<string>();
                void One(int n, string one, string many) { if (n > 0) p.Add(n == 1 ? one : string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:N0} {1}", n, many)); }
                One(crystals, "1 crystal", "crystals"); One(gold, "1 gold", "gold"); One(xp, "1 XP", "XP");
                One(sTickets, "an S-rank ticket", "S-rank tickets"); One(refills, "an energy refill", "energy refills");
                One(stones, "an Evolve stone", "Evolve stones"); One(cores, "1 core", "cores"); One(books, "a skill book", "skill books");
                return p.Count < 2 ? string.Concat(p) : string.Join(", ", p.Take(p.Count - 1)) + " and " + p[p.Count - 1];
            }
        }
    }

    /// <summary>One lantern on the Today screen.</summary>
    public sealed class Chore
    {
        public ChoreKind kind;
        public ChoreState state;
        /// <summary>The daily's number, or the login day (0 to 6).</summary>
        public int index;
        /// <summary>Who is on the trip.</summary>
        public string who = "";
        public int have, want;
        /// <summary>How many rewards it stands for: more than one only for goals.</summary>
        public int count = 1;
        public Haul pays = new Haul();
        public string Id => kind + (kind == ChoreKind.Daily ? index.ToString() : "") + who;
    }

    /// <summary>
    /// Everything a day holds, in one list: the login gift, trips, missions, the chest, arena tickets and goals. Every place
    /// that says how many rewards are ready asks here, so they always say the same number
    /// (plans/2026-12-24-dark-screens-build.md, step 3). Pays nothing of its own.
    /// </summary>
    public static class Today
    {
        public static List<Chore> List(PlayerSave s, string today, long now)
        {
            var all = new List<Chore>();
            bool gift = LoginRewards.CanClaim(s, today);
            int day = gift ? LoginRewards.NextDay(s) : (s.login.claimed + LoginRewards.Days - 1) % LoginRewards.Days;
            var g = LoginRewards.Cycle[day];
            all.Add(new Chore { kind = ChoreKind.Login, index = day, state = gift ? ChoreState.Ready : ChoreState.Done,
                pays = new Haul { crystals = g.crystals, gold = g.gold, refills = g.refills, sTickets = g.sTickets } });

            if (Expeditions.Unlocked(s))
            {
                foreach (var t in Expeditions.State(s).trips)
                    all.Add(new Chore { kind = ChoreKind.Trip, who = t.hunterId, state = Expeditions.Done(t, now) ? ChoreState.Ready : ChoreState.Open,
                        pays = Of(Expeditions.Preview(t.hunterId, t.hours, t.level)) });
                int room = Math.Min(Expeditions.Slots(s, now) - Expeditions.State(s).trips.Count, Expeditions.Bench(s).Count);
                if (room > 0) all.Add(new Chore { kind = ChoreKind.Send, state = ChoreState.Open, want = room });
            }

            bool counted = s.daily != null && !CalendarDay.IsNew(s.daily.day, today);
            bool paid = counted && s.daily.claimed;
            all.Add(new Chore { kind = ChoreKind.Quest, state = paid ? ChoreState.Done : ChoreState.Open, want = Breach.DailyQuestBreaches,
                have = Math.Min(counted ? s.daily.clears : 0, Breach.DailyQuestBreaches), pays = new Haul { crystals = Breach.DailyQuestCrystals } });

            int done = 0;
            for (int i = 0; i < Missions.Dailies.Length; i++)
            {
                var d = Missions.Dailies[i];
                bool claimed = Missions.DailyClaimed(s, i, today), full = Missions.DailyDone(s, i, today);
                if (claimed || full) done++;
                all.Add(new Chore { kind = ChoreKind.Daily, index = i, state = claimed ? ChoreState.Done : full ? ChoreState.Ready : ChoreState.Open,
                    have = Missions.DailyProgress(s, i, today), want = d.target, pays = new Haul { crystals = d.crystals, gold = d.gold } });
            }
            all.Add(new Chore { kind = ChoreKind.Chest, state = Missions.ChestClaimed(s, today) ? ChoreState.Done : done == Missions.Dailies.Length ? ChoreState.Ready : ChoreState.Open,
                have = done, want = Missions.Dailies.Length, pays = new Haul { crystals = Missions.ChestCrystals, refills = 1 } });

            if (Ladder.Unlocked(s))
            {
                int tickets = Ladder.State(s, today).tickets;
                all.Add(new Chore { kind = ChoreKind.Arena, state = tickets > 0 ? ChoreState.Open : ChoreState.Done, have = tickets });
            }

            var ids = Enumerable.Range(0, Missions.Achievements.Length).ToList();
            var won = ids.Where(i => Missions.AchievementDone(s, i) && !Missions.AchievementClaimed(s, i)).ToList();
            int had = ids.Count(i => Missions.AchievementClaimed(s, i));
            all.Add(new Chore { kind = ChoreKind.Goals, state = won.Count > 0 ? ChoreState.Ready : had == ids.Count ? ChoreState.Done : ChoreState.Open,
                count = Math.Max(1, won.Count), have = had, want = ids.Count,
                pays = new Haul { crystals = won.Sum(i => Missions.Achievements[i].crystals), gold = won.Sum(i => Missions.Achievements[i].gold) } });
            return all;
        }

        /// <summary>How many rewards can be collected now.</summary>
        public static int Ready(PlayerSave s, string today, long now) => List(s, today, now).Where(c => c.state == ChoreState.Ready).Sum(c => c.count);

        /// <summary>Collects one. The chest takes any finished mission with it, since it needs them all collected.</summary>
        public static Haul Collect(PlayerSave s, Chore c, string today, long now)
        {
            switch (c.kind)
            {
                case ChoreKind.Login:
                    var g = LoginRewards.Claim(s, today);
                    return new Haul { crystals = g.crystals, gold = g.gold, refills = g.refills, sTickets = g.sTickets };
                case ChoreKind.Trip: return Of(Expeditions.Collect(s, c.who, now));
                case ChoreKind.Daily:
                    Missions.ClaimDaily(s, c.index, today);
                    return new Haul { crystals = c.pays.crystals, gold = c.pays.gold };
                case ChoreKind.Chest: return Of(Missions.ClaimAllDaily(s, today));
                case ChoreKind.Goals: return Of(Missions.ClaimAllAchievements(s));
                default: throw new RulesException("Nothing to collect here");
            }
        }

        /// <summary>Collects everything ready, in the order of the list. Says what each one paid.</summary>
        public static List<(Chore chore, Haul got)> CollectAll(PlayerSave s, string today, long now) =>
            List(s, today, now).Where(c => c.state == ChoreState.Ready).Select(c => (c, Collect(s, c, today, now))).ToList();

        static Haul Of((int crystals, int gold, int refills) r) => new Haul { crystals = r.crystals, gold = r.gold, refills = r.refills };
        static Haul Of(ExpeditionReward r) => new Haul { gold = r.gold, xp = r.xp, stones = r.stones, books = r.books, cores = r.coreCount };
    }
}

using System;

namespace Ranksurge.Core
{
    /// <summary>
    /// Unity-side addition: a 7-day login calendar. One reward per calendar day; missing a day never resets
    /// progress, the calendar just waits. After day 7 it starts again at day 1.
    /// </summary>
    public static class LoginRewards
    {
        public struct Reward
        {
            public int crystals, gold, refills;
            /// <summary>S-rank tickets: each recruits one random S-rank hunter (Progression.UseSTicket).</summary>
            public int sTickets;
            public string Label => (crystals > 0 && gold > 0 ? $"{crystals} crystals + {gold} gold" : crystals > 0 ? $"{crystals} crystals" : $"{gold} gold") + (refills > 0 ? $" + {(refills > 1 ? refills + " energy refills" : "an energy refill")}" : "")
                + (sTickets > 0 ? $" + {(sTickets > 1 ? sTickets + " S-rank tickets" : "an S-rank ticket")}" : "");
        }

        public static readonly Reward[] Cycle =
        {
            new Reward { crystals = 100 },
            new Reward { gold = 2000 },
            new Reward { crystals = 150 },
            new Reward { gold = 4000 },
            new Reward { crystals = 200 },
            new Reward { crystals = 100, gold = 5000 },
            new Reward { crystals = 500, refills = 1, sTickets = 1 },
        };

        public static int Days => Cycle.Length;

        /// <summary>Which day of the calendar (0 to 6) the next claim is.</summary>
        public static int NextDay(PlayerSave s) => (s.login?.claimed ?? 0) % Cycle.Length;

        public static bool CanClaim(PlayerSave s, string today) => s.login == null || CalendarDay.IsNew(s.login.lastDay, today);

        public static Reward Claim(PlayerSave s, string today)
        {
            if (string.IsNullOrEmpty(today)) throw new RulesException("No date");
            if (s.login == null) s.login = new LoginState();
            if (!CanClaim(s, today)) throw new RulesException("Today's reward is already collected");
            var r = Cycle[NextDay(s)];
            s.crystals += r.crystals;
            s.gold += r.gold;
            if (r.refills > 0) Energy.GiveFreeRefill(s, r.refills);
            s.sTickets += r.sTickets;
            s.login.claimed++;
            s.login.lastDay = today;
            return r;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    [Serializable] public sealed class ExpeditionTrip
    {
        public string hunterId = "";
        public int hours;
        /// <summary>Unix seconds when the trip left and when it comes back.</summary>
        public long start, end;
        /// <summary>The reward level, fixed when the trip leaves (the hardest breach cleared then).</summary>
        public int level;
    }

    [Serializable] public sealed class ExpeditionState
    {
        public List<ExpeditionTrip> trips = new List<ExpeditionTrip>();
    }

    public sealed class ExpeditionReward
    {
        public string hunterId;
        public int gold, xp, stones, books, coreCount, crystalsPaid;
        public Affinity coreType;
        public bool leveledUp;
    }

    /// <summary>
    /// Expeditions: hunters not on the team go on 2, 4 or 8 hour trips from the Lantern House and come back with gold,
    /// Evolve stones, skill books, infusion cores and XP, scaled to how far the guild has got. Three trips at once,
    /// four with the monthly pass. "Return now" brings a hunter back early for 1 crystal per 2 minutes left.
    /// A hunter away on a trip can't join the team until it comes back.
    /// </summary>
    public static class Expeditions
    {
        public static readonly int[] Hours = { 2, 4, 8 };
        public const int BaseSlots = 3, UnlockCleared = 4, SecondsPerCrystal = 120;
        public const double GoldPerHour = 0.4, XpPerHour = 0.5;

        public static bool Unlocked(PlayerSave s) => s.cleared >= UnlockCleared;

        public static int Slots(PlayerSave s, long now) =>
            BaseSlots + (MonthlyPass.Active(s, now) ? MonthlyPass.ExtraExpeditionSlots : 0);

        public static ExpeditionState State(PlayerSave s) => s.expeditions ?? (s.expeditions = new ExpeditionState());

        public static bool Away(PlayerSave s, string hunterId) =>
            s.expeditions != null && s.expeditions.trips.Any(t => t.hunterId == hunterId);

        public static ExpeditionTrip TripOf(PlayerSave s, string hunterId) =>
            s.expeditions?.trips.FirstOrDefault(t => t.hunterId == hunterId);

        /// <summary>Hunters who can go now: owned, not on the team and not already away.</summary>
        public static List<string> Bench(PlayerSave s) =>
            s.hunters.Select(h => h.id).Where(id => !s.team.Contains(id) && !Away(s, id)).ToList();

        /// <summary>What trips pay by: the hardest breach cleared, on any difficulty.</summary>
        public static int Level(PlayerSave s) => Math.Max(1, Difficulties.BestLevel(s));

        /// <summary>What a trip of this length pays at this level, before it leaves. The core type follows the hunter's type.</summary>
        public static ExpeditionReward Preview(string hunterId, int hours, int level) => new ExpeditionReward
        {
            hunterId = hunterId,
            gold = JsMath.RoundInt((60 + 25 * level) * hours * GoldPerHour),
            xp = JsMath.RoundInt((30 + 14 * level) * hours * XpPerHour),
            stones = hours / 4,
            books = hours >= 8 ? 1 : 0,
            coreCount = hours / 2,
            coreType = CoreType(hunterId),
        };

        /// <summary>
        /// Ember, Frost and Storm hunters bring back their own cores. Types without a core are spread so one core
        /// doesn't flood: Charm and Radiant bring Frost, Venom and Umbral bring Storm, Surge (and unknown ids) bring Ember.
        /// </summary>
        public static Affinity CoreType(string hunterId)
        {
            var a = GameData.AffinityOf.TryGetValue(hunterId ?? "", out var t) ? t : Affinity.Surge;
            if (Array.IndexOf(Infusion.Kinds, a) >= 0) return a;
            return a == Affinity.Charm || a == Affinity.Radiant ? Affinity.Frost
                : a == Affinity.Venom || a == Affinity.Umbral ? Affinity.Storm : Affinity.Ember;
        }

        public static string StartBlock(PlayerSave s, string hunterId, int hours, long now)
        {
            if (!Unlocked(s)) return $"Expeditions open after breach {UnlockCleared}";
            if (Array.IndexOf(Hours, hours) < 0) return "Trips last 2, 4 or 8 hours";
            if (s.Hunter(hunterId) == null) return "Only your hunters can go on expeditions";
            if (s.team.Contains(hunterId)) return "Take them off the team first";
            if (Away(s, hunterId)) return "Already on an expedition";
            if (State(s).trips.Count >= Slots(s, now)) return "All expedition slots are in use";
            return null;
        }

        public static ExpeditionTrip Start(PlayerSave s, string hunterId, int hours, long now)
        {
            var block = StartBlock(s, hunterId, hours, now);
            if (block != null) throw new RulesException(block);
            var t = new ExpeditionTrip { hunterId = hunterId, hours = hours, start = now, end = now + hours * 3600L, level = Level(s) };
            State(s).trips.Add(t);
            return t;
        }

        /// <summary>Sends the same hunters on the same trips again: all that can still go. Returns who went.</summary>
        public static List<string> SendAgain(PlayerSave s, IEnumerable<(string who, int hours)> trips, long now)
        {
            var went = new List<string>();
            foreach (var (who, hours) in trips.ToList())
                if (StartBlock(s, who, hours, now) == null) { Start(s, who, hours, now); went.Add(who); }
            return went;
        }

        /// <summary>Seconds until the trip is back. A trip that starts in the future (the clock was ahead and has been set
        /// right) starts again from now, so it never takes longer than its own length.</summary>
        public static long SecondsLeft(ExpeditionTrip t, long now)
        {
            if (now < t.start) { t.start = now; t.end = now + t.hours * 3600L; }
            return Math.Max(0, Math.Min(t.end - now, t.hours * 3600L));
        }

        public static bool Done(ExpeditionTrip t, long now) => SecondsLeft(t, now) == 0;

        public static int ReturnNowCost(ExpeditionTrip t, long now) =>
            (int)((SecondsLeft(t, now) + SecondsPerCrystal - 1) / SecondsPerCrystal);

        public static int ReadyCount(PlayerSave s, long now) =>
            s.expeditions == null ? 0 : s.expeditions.trips.Count(t => Done(t, now));

        /// <summary>Brings a finished hunter back and pays the rewards.</summary>
        public static ExpeditionReward Collect(PlayerSave s, string hunterId, long now)
        {
            var t = TripOf(s, hunterId) ?? throw new RulesException("Not on an expedition");
            if (!Done(t, now)) throw new RulesException("Not back yet");
            return Pay(s, t, 0);
        }

        /// <summary>Brings a hunter back early for crystals, then pays the full rewards.</summary>
        public static ExpeditionReward ReturnNow(PlayerSave s, string hunterId, long now)
        {
            var t = TripOf(s, hunterId) ?? throw new RulesException("Not on an expedition");
            int cost = ReturnNowCost(t, now);
            if (s.crystals < cost) throw new RulesException($"Returning now costs {cost} crystals");
            s.crystals -= cost;
            return Pay(s, t, cost);
        }

        public static List<ExpeditionReward> CollectAll(PlayerSave s, long now) =>
            State(s).trips.Where(t => Done(t, now)).ToList().Select(t => Pay(s, t, 0)).ToList();

        static ExpeditionReward Pay(PlayerSave s, ExpeditionTrip t, int paid)
        {
            var r = Preview(t.hunterId, t.hours, t.level);
            r.crystalsPaid = paid;
            State(s).trips.Remove(t);
            s.gold += r.gold;
            s.evolveStones += r.stones;
            s.skillBooks += r.books;
            s.cores = Infusion.Normalize(s.cores);
            s.cores[(int)r.coreType] += r.coreCount;
            var h = s.Hunter(t.hunterId);
            if (h != null)
            {
                int l = h.level, x = h.xp;
                r.leveledUp = Breach.GainXp(ref l, ref x, r.xp, Breach.HunterLevelCap) > 0;
                h.level = l; h.xp = x;
            }
            return r;
        }

        public static void Migrate(PlayerSave s)
        {
            var st = State(s);
            if (st.trips == null) st.trips = new List<ExpeditionTrip>();
            st.trips = st.trips.Where(t => t != null && s.Hunter(t.hunterId) != null)
                .GroupBy(t => t.hunterId).Select(g => g.First()).ToList();
        }
    }
}

using System;

namespace Ranksurge.Core
{
    /// <summary>Energy for replays: the amount, when it was last counted, and today's refills and tonics.
    /// All-zero is a fresh save: the first count fills the meter (see Energy.Tick).</summary>
    [Serializable]
    public sealed class EnergyState
    {
        public int amount;
        /// <summary>Unix seconds (UTC) of the last count. 0 = never counted.</summary>
        public long lastTick;
        /// <summary>Free refills saved from the mission chest and the login calendar.</summary>
        public int freeRefills;
        /// <summary>The day refillsToday and tonicsToday belong to.</summary>
        public string day = "";
        public int refillsToday, tonicsToday;
    }

    /// <summary>
    /// Replaying a cleared breach costs energy (by hand or on Auto); a first clear is always free. Energy comes back
    /// one point every 6 minutes up to the cap, and refills (crystals, free refills, the Shard Shop tonic) can push it
    /// past the cap. See plans/2026-12-12-balance-and-monetization.md.
    /// </summary>
    public static class Energy
    {
        public const int SecondsPerPoint = 360;
        public const int BaseCap = 100, CapPerRank = 2, MaxStored = 999;
        public const int BossExtra = 2, LossCost = 1;
        public const int MaxRefillsPerDay = 10;
        public static readonly int[] RefillPrices = { 50, 100, 150 };
        public const int TonicEnergy = 30, TonicShards = 20, TonicsPerDay = 2;

        static readonly string[] Ranks = { "E", "D", "C", "B", "A", "S" };

        public static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        static EnergyState Of(PlayerSave s) => s.energy ?? (s.energy = new EnergyState());

        /// <summary>The cap the timer fills to: 100, plus 2 for each Kai rank above E (and the monthly pass bonus).</summary>
        public static int Cap(PlayerSave s, long now = 0) =>
            BaseCap + CapPerRank * Math.Max(0, Array.IndexOf(Ranks, GameData.RankOf(s.kai.level))) + MonthlyPass.CapBonus(s, now == 0 ? Now() : now);

        /// <summary>A replay's cost: 5 plus the district number (0 to 6), plus 2 for a boss.</summary>
        public static int Cost(int district, int breach) => 5 + district + (breach == GameData.BreachesPerDistrict - 1 ? BossExtra : 0);

        /// <summary>What fighting this breach costs now: nothing for a first clear.</summary>
        public static int CostFor(PlayerSave s, int district, int breach, Difficulty tier = Difficulty.Normal) =>
            Progression.IsBreachCleared(s, district, breach, tier) ? Cost(district, breach) : 0;

        /// <summary>Counts the energy that came back since the last count. A clock that went backwards gives nothing and starts
        /// the timer again from now, so nobody waits longer than one normal timer. A jump forward gives at most a full meter,
        /// because the timer stops at the cap.</summary>
        public static int Tick(PlayerSave s, long now)
        {
            var e = Of(s);
            int cap = Cap(s, now);
            if (e.lastTick <= 0) { e.amount = Math.Max(e.amount, cap); e.lastTick = now; return e.amount; }
            if (now < e.lastTick) { e.lastTick = now; return e.amount; }
            if (e.amount >= cap) { e.lastTick = now; return e.amount; }
            long points = (now - e.lastTick) / SecondsPerPoint;
            if (points <= 0) return e.amount;
            long add = Math.Min(points, cap - e.amount);
            e.amount += (int)add;
            e.lastTick = e.amount >= cap ? now : e.lastTick + points * SecondsPerPoint;
            return e.amount;
        }

        public static int Amount(PlayerSave s, long now) => Tick(s, now);

        /// <summary>Seconds until the next point, or 0 when the meter is at or over the cap.</summary>
        public static int SecondsToNext(PlayerSave s, long now)
        {
            Tick(s, now);
            var e = Of(s);
            if (e.amount >= Cap(s, now)) return 0;
            return (int)Math.Max(1, SecondsPerPoint - (now - e.lastTick));
        }

        /// <summary>Takes energy for a finished replay. Never below zero; the timer keeps running from now when it drops
        /// below the cap.</summary>
        public static int Spend(PlayerSave s, int cost, long now)
        {
            if (cost <= 0) return 0;
            Tick(s, now);
            var e = Of(s);
            bool wasFull = e.amount >= Cap(s, now);
            int spent = Math.Min(cost, e.amount);
            e.amount -= spent;
            if (wasFull && e.amount < Cap(s, now)) e.lastTick = now;
            return spent;
        }

        static void Add(PlayerSave s, int amount, long now)
        {
            Tick(s, now);
            var e = Of(s);
            e.amount = Math.Min(MaxStored, e.amount + amount);
        }

        static EnergyState Day(PlayerSave s, string today)
        {
            var e = Of(s);
            if (today != null && CalendarDay.IsNew(e.day, today)) { e.day = today; e.refillsToday = 0; e.tonicsToday = 0; }
            return e;
        }

        public static int RefillsLeft(PlayerSave s, string today) => Math.Max(0, MaxRefillsPerDay - Day(s, today).refillsToday);

        /// <summary>Crystals for the next paid refill today: 50, then 100, then 150 for every one after.</summary>
        public static int RefillPrice(PlayerSave s, string today) => RefillPrices[Math.Min(Day(s, today).refillsToday, RefillPrices.Length - 1)];

        /// <summary>Why a refill can't happen now, or null.</summary>
        public static string RefillBlock(PlayerSave s, string today, long now, bool free)
        {
            if (string.IsNullOrEmpty(today)) return "No date";
            if (Amount(s, now) >= MaxStored) return "Energy is full";
            if (free) return Of(s).freeRefills > 0 ? null : "No free refills";
            if (RefillsLeft(s, today) <= 0) return "No refills left today";
            if (s.crystals < RefillPrice(s, today)) return "Not enough crystals";
            return null;
        }

        /// <summary>Adds a full meter (the cap) of energy, from a saved free refill or for crystals. Returns the energy added.</summary>
        public static int Refill(PlayerSave s, string today, long now, bool free = false)
        {
            var why = RefillBlock(s, today, now, free);
            if (why != null) throw new RulesException(why);
            var e = Day(s, today);
            if (free) e.freeRefills--;
            else { s.crystals -= RefillPrice(s, today); e.refillsToday++; }
            int before = Amount(s, now);
            Add(s, Cap(s, now), now);
            return e.amount - before;
        }

        public static int TonicsLeft(PlayerSave s, string today) => Math.Max(0, TonicsPerDay - Day(s, today).tonicsToday);

        /// <summary>The Shard Shop's energy tonic: 30 energy, twice a day. The shop takes the shards.</summary>
        public static string TonicBlock(PlayerSave s, string today, long now)
        {
            if (string.IsNullOrEmpty(today)) return "No date";
            if (TonicsLeft(s, today) <= 0) return "No tonics left today";
            if (Amount(s, now) >= MaxStored) return "Energy is full";
            return null;
        }

        public static void Tonic(PlayerSave s, string today, long now)
        {
            var why = TonicBlock(s, today, now);
            if (why != null) throw new RulesException(why);
            Day(s, today).tonicsToday++;
            Add(s, TonicEnergy, now);
        }

        public static void GiveFreeRefill(PlayerSave s, int count = 1) => Of(s).freeRefills = Math.Min(99, Of(s).freeRefills + count);

        public static void Migrate(PlayerSave s)
        {
            var e = Of(s);
            if (e.day == null) e.day = "";
            if (e.amount < 0) e.amount = 0;
            if (e.amount > MaxStored) e.amount = MaxStored;
            if (e.freeRefills < 0) e.freeRefills = 0;
            if (e.refillsToday < 0) e.refillsToday = 0;
            if (e.tonicsToday < 0) e.tonicsToday = 0;
            if (e.lastTick < 0) e.lastTick = 0;
        }

        public static string Clock(int seconds) => seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" : $"{seconds / 60}:{seconds % 60:00}";
    }
}

using System;

namespace Ranksurge.Core
{
    /// <summary>The monthly pass on this save: when it runs out and the last day its daily crystals were claimed.</summary>
    [Serializable]
    public sealed class PassState
    {
        /// <summary>Unix seconds (UTC) the pass runs until. 0 = never bought.</summary>
        public long until;
        public string lastClaimDay = "";
    }

    /// <summary>
    /// A 30-day pass bought once at a time (not a subscription): 300 crystals at once, then 100 crystals and a free
    /// energy refill each day it's claimed, +40 energy cap, Repeat ×20 and a 4th expedition slot.
    /// Switched off: Enabled stays false until Google Play payments and the server receipt check exist, so nothing
    /// shows in the game and Grant refuses. See plans/2026-12-12-balance-and-monetization.md.
    /// </summary>
    public static class MonthlyPass
    {
        /// <summary>Turned on only when real-money purchases are live. Tests switch it on to check the rules.</summary>
        public static bool Enabled { get; set; } = false;

        /// <summary>Play Console product id for the purchase flow, once it exists.</summary>
        public const string ProductId = "monthly_pass";
        public const int Days = 30, BonusCrystals = 300, DailyCrystals = 100, CapBonusAmount = 40, DailyRefills = 1, RepeatMax = 20, ExtraExpeditionSlots = 1;
        public const long DaySeconds = 86400;

        static PassState Of(PlayerSave s) => s.pass ?? (s.pass = new PassState());

        public static bool Active(PlayerSave s, long now) => Enabled && Of(s).until > now;

        public static int CapBonus(PlayerSave s, long now) => Active(s, now) ? CapBonusAmount : 0;

        public static int DaysLeft(PlayerSave s, long now) => Active(s, now) ? (int)((Of(s).until - now + DaySeconds - 1) / DaySeconds) : 0;

        /// <summary>Starts or extends the pass by 30 days and pays the 300 bonus crystals. Called only after a purchase has
        /// been checked by the server.</summary>
        public static void Grant(PlayerSave s, long now)
        {
            if (!Enabled) throw new RulesException("The monthly pass isn't available yet");
            var p = Of(s);
            p.until = Math.Max(p.until, now) + Days * DaySeconds;
            s.crystals += BonusCrystals;
        }

        public static bool CanClaim(PlayerSave s, string today, long now) => Active(s, now) && !string.IsNullOrEmpty(today) && CalendarDay.IsNew(Of(s).lastClaimDay, today);

        /// <summary>Today's 100 crystals and free refill.</summary>
        public static void Claim(PlayerSave s, string today, long now)
        {
            if (!Active(s, now)) throw new RulesException("No monthly pass");
            if (string.IsNullOrEmpty(today)) throw new RulesException("No date");
            if (!CalendarDay.IsNew(Of(s).lastClaimDay, today)) throw new RulesException("Today's pass reward is already collected");
            Of(s).lastClaimDay = today;
            s.crystals += DailyCrystals;
            Energy.GiveFreeRefill(s, DailyRefills);
        }
    }
}

using System;

namespace Ranksurge.Core
{
    /// <summary>Story tiers (plans/2026-12-15-story-difficulty.md). Normal is the story as first built.</summary>
    public enum Difficulty { Normal = 0, Medium = 1, Hard = 2 }

    /// <summary>
    /// Story difficulty rules: Medium opens when the Eclipse Wyrm is first cleared on Normal, Hard when it is first
    /// cleared on Medium. Each tier is its own run of the 28 breaches, with every monster a set number of levels
    /// above Normal. Gold, XP and gear use the tier's level; first-clear crystals pay on Normal only, and sealing
    /// a whole Medium or Hard tier pays a one-time crystal bonus (TierCompletionCrystals).
    /// </summary>
    public static class Difficulties
    {
        public static readonly Difficulty[] All = { Difficulty.Normal, Difficulty.Medium, Difficulty.Hard };

        /// <summary>Crystals for sealing a whole tier above Normal: one 10-pull (Recruit.CostTen), paid once when
        /// the tier's last breach first-clears. Per-stage first-clear crystals are Normal-only, so the campaign
        /// crystal total stays at the approved 18,816 plus at most two of these bonuses.</summary>
        public const int TierCompletionCrystals = 900;

        /// <summary>Monster levels added on top of the Normal breach level. Each tier starts where the one before it ended.</summary>
        public static int LevelOffset(Difficulty t) => t == Difficulty.Hard ? 56 : t == Difficulty.Medium ? 28 : 0;

        /// <summary>The level a breach fights at on this tier.</summary>
        public static int Level(int district, int breach, Difficulty t) => GameData.BreachLevel(district, breach) + LevelOffset(t);

        /// <summary>
        /// The level a breach pays at: gold, XP, gear and crates. Medium and Hard pay 10 and 20 levels above Normal while
        /// their monsters stand much higher: when the pay rose as fast as the monsters, better drops cancelled every
        /// extra level and the whole story was over in six days (plans/2026-12-23-balance-review.md, finding 1).
        /// </summary>
        public static int RewardLevel(int district, int breach, Difficulty t) => GameData.BreachLevel(district, breach) + 10 * (int)t;

        /// <summary>The reward level of the best-paying breach cleared on any tier, 0 before the first.</summary>
        public static int BestLevel(PlayerSave s)
        {
            int best = 0;
            foreach (var t in All)
            {
                int i = Math.Min(Cleared(s, t), Total) - 1;
                if (i >= 0) best = Math.Max(best, RewardLevel(i / GameData.BreachesPerDistrict, i % GameData.BreachesPerDistrict, t));
            }
            return best;
        }

        public static int Total => GameData.Districts.Length * GameData.BreachesPerDistrict;

        public static string Name(Difficulty t) => t == Difficulty.Hard ? "Hard" : t == Difficulty.Medium ? "Medium" : "Normal";

        /// <summary>Breaches sealed on this tier, in order (28 = the whole story).</summary>
        public static int Cleared(PlayerSave s, Difficulty t) =>
            t == Difficulty.Hard ? s.clearedHard : t == Difficulty.Medium ? s.clearedMedium : s.cleared;

        public static void SetCleared(PlayerSave s, Difficulty t, int value)
        {
            if (t == Difficulty.Hard) s.clearedHard = value;
            else if (t == Difficulty.Medium) s.clearedMedium = value;
            else s.cleared = value;
        }

        /// <summary>Normal is always open; each tier after it opens once the one before is fully cleared.</summary>
        public static bool Unlocked(PlayerSave s, Difficulty t) =>
            t == Difficulty.Normal || (Valid(t) && Cleared(s, (Difficulty)((int)t - 1)) >= Total);

        /// <summary>What opens a locked tier, for the toast.</summary>
        public static string UnlockHint(Difficulty t) =>
            t == Difficulty.Normal ? "" : $"Clear {GameData.Districts[GameData.Districts.Length - 1].name} on {Name((Difficulty)((int)t - 1))} to unlock {Name(t)}";

        /// <summary>The tier the player picked, or Normal when the save names one that is locked or unknown.</summary>
        public static Difficulty Selected(PlayerSave s)
        {
            var t = (Difficulty)s.tier;
            return Valid(t) && Unlocked(s, t) ? t : Difficulty.Normal;
        }

        public static void Select(PlayerSave s, Difficulty t)
        {
            if (!Valid(t)) throw new RulesException("Unknown difficulty: " + (int)t);
            if (!Unlocked(s, t)) throw new RulesException(UnlockHint(t));
            s.tier = (int)t;
        }

        /// <summary>The highest tier the player has opened.</summary>
        public static Difficulty Highest(PlayerSave s) =>
            Unlocked(s, Difficulty.Hard) ? Difficulty.Hard : Unlocked(s, Difficulty.Medium) ? Difficulty.Medium : Difficulty.Normal;

        public static bool Valid(Difficulty t) => t >= Difficulty.Normal && t <= Difficulty.Hard;

        /// <summary>Keeps loaded counters sane.</summary>
        public static void Sanitize(PlayerSave s)
        {
            s.clearedMedium = Math.Max(0, Math.Min(Total, s.clearedMedium));
            s.clearedHard = Math.Max(0, Math.Min(Total, s.clearedHard));
            if (!Valid((Difficulty)s.tier)) s.tier = 0;
        }
    }
}

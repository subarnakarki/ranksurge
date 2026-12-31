using System;
using System.Linq;

namespace Ranksurge.Core
{
    public enum MissionKind { Win, BossWin, Recruit, Enhance, Train }

    /// <summary>Today's mission counters and claims, plus which achievements have been claimed (bit flags).</summary>
    [Serializable]
    public sealed class MissionState
    {
        public string day = "";
        public int[] counts = new int[5];
        public int dailyClaimed;
        public bool chestClaimed;
        public long achievementsClaimed;
        /// <summary>Rewards from an earlier day's finished missions, already paid, waiting to be shown once.</summary>
        public int lateCrystals, lateGold, lateRefills;
    }

    /// <summary>
    /// Unity-side addition: daily missions that reset each calendar day, a bonus chest for finishing all of them,
    /// and one-time achievements for long-term goals. Counters only move when a day is known
    /// (Clock is set by the game; rules tests and the TypeScript parity runs leave it null).
    /// </summary>
    public static class Missions
    {
        public static Func<string> Clock;

        public sealed class Daily
        {
            public string title; public MissionKind kind; public int target, crystals, gold;
        }

        public sealed class Achievement
        {
            public string title; public Func<PlayerSave, int> progress; public int target, crystals, gold;
        }

        public static readonly Daily[] Dailies =
        {
            new Daily { title = "Win 5 battles", kind = MissionKind.Win, target = 5, gold = 3000 },
            new Daily { title = "Beat a district boss", kind = MissionKind.BossWin, target = 1, crystals = 80 },
            new Daily { title = "Recruit a hunter", kind = MissionKind.Recruit, target = 1, crystals = 50 },
            new Daily { title = "Enhance gear 3 times", kind = MissionKind.Enhance, target = 3, gold = 2000 },
            new Daily { title = "Train or upgrade skills twice", kind = MissionKind.Train, target = 2, gold = 2000 },
        };

        public const int ChestCrystals = 150;

        public static readonly Achievement[] Achievements =
        {
            new Achievement { title = "Make Old Market safe", progress = s => Math.Min(s.cleared, 4), target = 4, crystals = 200 },
            new Achievement { title = "Make Harbor 7 safe", progress = s => Clamp(s.cleared - 4), target = 4, crystals = 300 },
            new Achievement { title = "Make Subway Line 9 safe", progress = s => Clamp(s.cleared - 8), target = 4, crystals = 400 },
            new Achievement { title = "Make Skyline Towers safe", progress = s => Clamp(s.cleared - 12), target = 4, crystals = 500 },
            new Achievement { title = "Make Red Spire safe", progress = s => Clamp(s.cleared - 16), target = 4, crystals = 600 },
            new Achievement { title = "Close the Rift Core", progress = s => Clamp(s.cleared - 20), target = 4, crystals = 1000 },
            new Achievement { title = "Kai reaches level 10", progress = s => s.kai.level, target = 10, crystals = 150 },
            new Achievement { title = "Kai reaches level 25", progress = s => s.kai.level, target = 25, crystals = 400 },
            new Achievement { title = "Have 5 hunters", progress = s => s.hunters.Count, target = 5, crystals = 200 },
            new Achievement { title = "Have 10 hunters", progress = s => s.hunters.Count, target = 10, crystals = 400 },
            new Achievement { title = "Bind a boss echo", progress = s => s.echoes.Count, target = 1, crystals = 200 },
            new Achievement { title = "Own a Legendary item", progress = s => s.inventory.Any(g => g.rarity == 3) ? 1 : 0, target = 1, crystals = 200 },
            new Achievement { title = "Enhance an item to +10", progress = s => s.inventory.Count == 0 ? 0 : s.inventory.Max(g => g.enhance), target = Gear.MaxEnhance, crystals = 300 },
            new Achievement { title = "Win 50 battles", progress = s => s.stats.wins, target = 50, gold = 20000 },
            // Added with the seventh district. Claims are bit flags by index, so new ones go last.
            new Achievement { title = "Put out the Hollow Sun", progress = s => Clamp(s.cleared - 24), target = 4, crystals = 1500 },
        };

        static int Clamp(int v) => Math.Max(0, Math.Min(4, v));

        static MissionState State(PlayerSave s, string today)
        {
            if (s.missions == null) s.missions = new MissionState();
            var m = s.missions;
            if (m.counts == null || m.counts.Length != Dailies.Length) m.counts = new int[Dailies.Length];
            if (today != null && CalendarDay.IsNew(m.day, today))
            {
                PayFinished(s, m);
                m.day = today; m.counts = new int[Dailies.Length]; m.dailyClaimed = 0; m.chestClaimed = false;
            }
            return m;
        }

        /// <summary>Pays missions that were finished but not claimed when the day changed, and the chest if all were done.</summary>
        static void PayFinished(PlayerSave s, MissionState m)
        {
            if (string.IsNullOrEmpty(m.day)) return;
            int crystals = 0, gold = 0, refills = 0, done = 0;
            for (int i = 0; i < Dailies.Length; i++)
            {
                bool claimed = (m.dailyClaimed & (1 << i)) != 0;
                if (!claimed && m.counts[i] < Dailies[i].target) continue;
                done++;
                if (!claimed) { crystals += Dailies[i].crystals; gold += Dailies[i].gold; }
            }
            if (done == Dailies.Length && !m.chestClaimed) { crystals += ChestCrystals; refills = 1; }
            if (crystals == 0 && gold == 0 && refills == 0) return;
            s.crystals += crystals; s.gold += gold;
            if (refills > 0) Energy.GiveFreeRefill(s, refills);
            m.lateCrystals += crystals; m.lateGold += gold; m.lateRefills += refills;
        }

        /// <summary>What was paid for earlier days since the last look, once. All zero when there is nothing to show.</summary>
        public static (int crystals, int gold, int refills) TakeLate(PlayerSave s, string today)
        {
            var m = State(s, today);
            var r = (m.lateCrystals, m.lateGold, m.lateRefills);
            m.lateCrystals = m.lateGold = m.lateRefills = 0;
            return r;
        }

        /// <summary>Counts an action toward today's missions. Does nothing when no day is known.</summary>
        public static void Track(PlayerSave s, MissionKind kind, int n = 1, string today = null)
        {
            today = today ?? GameClock.Today ?? Clock?.Invoke();
            if (string.IsNullOrEmpty(today)) return;
            var m = State(s, today);
            for (int i = 0; i < Dailies.Length; i++) if (Dailies[i].kind == kind) m.counts[i] += n;
        }

        public static int DailyProgress(PlayerSave s, int i, string today) => Math.Min(State(s, today).counts[i], Dailies[i].target);
        public static bool DailyDone(PlayerSave s, int i, string today) => DailyProgress(s, i, today) >= Dailies[i].target;
        public static bool DailyClaimed(PlayerSave s, int i, string today) => (State(s, today).dailyClaimed & (1 << i)) != 0;
        public static bool AllDailiesClaimed(PlayerSave s, string today) => State(s, today).dailyClaimed == (1 << Dailies.Length) - 1;
        public static bool ChestClaimed(PlayerSave s, string today) => State(s, today).chestClaimed;

        public static int AchievementProgress(PlayerSave s, int i) => Math.Min(Achievements[i].progress(s), Achievements[i].target);
        public static bool AchievementClaimed(PlayerSave s, int i) => s.missions != null && (s.missions.achievementsClaimed & (1L << i)) != 0;
        public static bool AchievementDone(PlayerSave s, int i) => AchievementProgress(s, i) >= Achievements[i].target;

        public static void ClaimDaily(PlayerSave s, int i, string today)
        {
            if (string.IsNullOrEmpty(today)) throw new RulesException("No date");
            if (i < 0 || i >= Dailies.Length) throw new RulesException("No such mission");
            var m = State(s, today);
            if (DailyClaimed(s, i, today)) throw new RulesException("Already collected");
            if (!DailyDone(s, i, today)) throw new RulesException("Mission not done yet");
            m.dailyClaimed |= 1 << i;
            s.crystals += Dailies[i].crystals; s.gold += Dailies[i].gold;
        }

        public static void ClaimChest(PlayerSave s, string today)
        {
            if (string.IsNullOrEmpty(today)) throw new RulesException("No date");
            var m = State(s, today);
            if (m.chestClaimed) throw new RulesException("Already collected");
            if (!AllDailiesClaimed(s, today)) throw new RulesException("Collect all of today's missions first");
            m.chestClaimed = true;
            s.crystals += ChestCrystals;
            Energy.GiveFreeRefill(s);
        }

        public static void ClaimAchievement(PlayerSave s, int i)
        {
            if (i < 0 || i >= Achievements.Length) throw new RulesException("No such achievement");
            if (AchievementClaimed(s, i)) throw new RulesException("Already collected");
            if (!AchievementDone(s, i)) throw new RulesException("Not done yet");
            State(s, null).achievementsClaimed |= 1L << i;
            s.crystals += Achievements[i].crystals; s.gold += Achievements[i].gold;
        }

        /// <summary>Claims every finished daily mission, and the chest once they are all claimed. Returns what it paid.</summary>
        public static (int crystals, int gold, int refills) ClaimAllDaily(PlayerSave s, string today)
        {
            int c = s.crystals, g = s.gold, refills = 0;
            for (int i = 0; i < Dailies.Length; i++) if (DailyDone(s, i, today) && !DailyClaimed(s, i, today)) ClaimDaily(s, i, today);
            if (AllDailiesClaimed(s, today) && !ChestClaimed(s, today)) { ClaimChest(s, today); refills = 1; }
            return (s.crystals - c, s.gold - g, refills);
        }

        /// <summary>Claims every finished achievement. Returns what it paid.</summary>
        public static (int crystals, int gold, int refills) ClaimAllAchievements(PlayerSave s)
        {
            int c = s.crystals, g = s.gold;
            for (int i = 0; i < Achievements.Length; i++) if (AchievementDone(s, i) && !AchievementClaimed(s, i)) ClaimAchievement(s, i);
            return (s.crystals - c, s.gold - g, 0);
        }

        /// <summary>How many rewards wait to be claimed (for the badge on the Missions tab).</summary>
        public static int Claimable(PlayerSave s, string today)
        {
            int n = 0;
            if (!string.IsNullOrEmpty(today))
            {
                for (int i = 0; i < Dailies.Length; i++) if (DailyDone(s, i, today) && !DailyClaimed(s, i, today)) n++;
                if (AllDailiesClaimed(s, today) && !ChestClaimed(s, today)) n++;
            }
            for (int i = 0; i < Achievements.Length; i++) if (AchievementDone(s, i) && !AchievementClaimed(s, i)) n++;
            return n;
        }
    }
}

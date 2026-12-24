using System;

namespace Ranksurge.Core
{
    /// <summary>
    /// Several levels of training in one go. It costs exactly what the same levels cost one at a time, and the player sees the
    /// cost and the gain before paying (plans/2026-12-24-dark-screens-build.md, step 4).
    /// </summary>
    public static class Training
    {
        /// <summary>The gold from one level to the next.</summary>
        public static int CostAt(int level) => JsMath.RoundInt(GameData.XpToNext(level) * 3);

        /// <summary>The gold to go from the hunter's level to this one.</summary>
        public static int Cost(PlayerSave s, string key, int to)
        {
            int sum = 0;
            for (int lv = Progression.LevelOf(s, key); lv < to; lv++) sum += CostAt(lv);
            return sum;
        }

        /// <summary>The highest level the gold on hand reaches, never past the cap. The hunter's own level when it reaches none.</summary>
        public static int Reach(PlayerSave s, string key)
        {
            int lv = Progression.LevelOf(s, key), left = s.gold;
            if (key == "kai") return lv;
            for (int cap = Progression.LevelCapOf(s, key); lv < cap && CostAt(lv) <= left; lv++) left -= CostAt(lv);
            return lv;
        }

        /// <summary>The level to offer first: the next round five, or as far as the gold goes. One level up when it reaches none.</summary>
        public static int Suggest(PlayerSave s, string key)
        {
            int lv = Progression.LevelOf(s, key);
            return Math.Min(Progression.LevelCapOf(s, key), Math.Max(lv + 1, Math.Min((lv / 5 + 1) * 5, Reach(s, key))));
        }

        /// <summary>Trains up to this level. All of it or none of it.</summary>
        public static void To(PlayerSave s, string key, int to)
        {
            if (to <= Progression.LevelOf(s, key)) throw new RulesException("Pick a higher level");
            if (key != "kai" && to <= Progression.LevelCapOf(s, key) && Cost(s, key, to) > s.gold) throw new RulesException("Not enough gold");
            if (key != "kai" && to > Progression.LevelCapOf(s, key)) throw new RulesException("Past the level cap");
            while (Progression.LevelOf(s, key) < to) Progression.Train(s, key);
        }

        /// <summary>Total stats at a level, wearing what they wear now.</summary>
        public static StatBlock StatsAt(PlayerSave s, string key, int level)
        {
            var b = Progression.BaseStats(s, key, level);
            return b + Gear.GearBonus(b, Progression.GearOf(s, key));
        }
    }
}

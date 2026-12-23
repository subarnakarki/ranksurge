using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    /// <summary>
    /// Surge Sigils: the first win over each Medium and Hard boss pays one. A sigil gives one owned hunter, Kai included,
    /// 1% more attack or 1% more health for good. Five fit on one hunter. A refund returns every sigil on one hunter, and
    /// each player has two. See plans/2026-12-23-story-pacing-and-mode-rewards.md.
    /// </summary>
    public static class Sigils
    {
        public const int MaxPerHunter = 5, FreeRefunds = 2;
        public const double Bonus = 0.01;

        public static SigilCount On(PlayerSave s, string key)
        {
            if (key == "kai") return s.kai.sigils ?? (s.kai.sigils = new SigilCount());
            var h = s.Hunter(key);
            if (h == null) return new SigilCount();
            return h.sigils ?? (h.sigils = new SigilCount());
        }

        /// <summary>The unit's own stats with its sigils. Echoes can't hold any.</summary>
        public static StatBlock Apply(PlayerSave s, string key, StatBlock b)
        {
            var c = On(s, key);
            b.atk *= 1 + Bonus * c.atk;
            b.hp *= 1 + Bonus * c.hp;
            return b;
        }

        /// <summary>Why a sigil can't go on this unit now, or null.</summary>
        public static string Block(PlayerSave s, string key)
        {
            if (key != "kai" && s.Hunter(key) == null) return "Only your hunters can hold sigils";
            if (On(s, key).Total >= MaxPerHunter) return $"{MaxPerHunter} sigils is the most one hunter can hold";
            if (s.sigils <= 0) return "No sigils left. Medium and Hard bosses pay one each the first time.";
            return null;
        }

        public static void Place(PlayerSave s, string key, bool attack)
        {
            var why = Block(s, key);
            if (why != null) throw new RulesException(why);
            var c = On(s, key);
            s.sigils--;
            if (attack) c.atk++; else c.hp++;
        }

        public static int RefundsLeft(PlayerSave s) => Math.Max(0, FreeRefunds - s.sigilRefunds);

        public static string RefundBlock(PlayerSave s, string key)
        {
            if (On(s, key).Total == 0) return "No sigils on this hunter";
            if (RefundsLeft(s) == 0) return "Both refunds are used";
            return null;
        }

        /// <summary>Takes every sigil back off one hunter and uses up a refund. Returns how many came back.</summary>
        public static int Refund(PlayerSave s, string key)
        {
            var why = RefundBlock(s, key);
            if (why != null) throw new RulesException(why);
            var c = On(s, key);
            int n = c.Total;
            s.sigils += n;
            s.sigilRefunds++;
            c.atk = c.hp = 0;
            return n;
        }

        /// <summary>Keeps a loaded save inside the limits.</summary>
        public static void Migrate(PlayerSave s)
        {
            s.sigilRefunds = Math.Max(0, s.sigilRefunds);
            Fix(On(s, "kai"));
            foreach (var h in s.hunters) if (h != null) Fix(On(s, h.id));
        }

        static void Fix(SigilCount c)
        {
            c.atk = Math.Max(0, Math.Min(MaxPerHunter, c.atk));
            c.hp = Math.Max(0, Math.Min(MaxPerHunter - c.atk, c.hp));
        }
    }

    /// <summary>The Surge Sigils on one hunter.</summary>
    [Serializable]
    public sealed class SigilCount
    {
        public int atk, hp;
        public int Total => atk + hp;
    }
}

using System;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// Type infusion. Breaches drop Ember, Frost and Storm cores. Infusing a weapon with a core gives it that type's
    /// on-hit effect: Ember can set the target burning, Frost pushes the target's turn meter back, and Storm sends a
    /// small chained hit to a second enemy after a single-target hit. Infusion can be swapped at any time for one core
    /// of the new type, so a weapon can be tuned to the district being played. It doesn't change the wearer's type.
    /// </summary>
    public static class Infusion
    {
        /// <summary>The infusion types, in the order cores are stored (PlayerSave.cores is indexed by Affinity).</summary>
        public static readonly Affinity[] Kinds = { Affinity.Ember, Affinity.Frost, Affinity.Storm };

        public const double EmberChance = 0.35;
        public const int EmberTurns = 2;
        /// <summary>Turn meter (out of 100) a Frost hit takes from its target.</summary>
        public const double FrostPush = 10;
        /// <summary>Share of the hit a Storm chain deals to the second enemy.</summary>
        public const double StormShare = 0.25;
        /// <summary>Chance of one core from a normal breach win; a boss win gives BossCores.</summary>
        public const double CoreChance = 0.5;
        public const int BossCores = 2;
        public const int Cost = 1;

        public static bool CanInfuse(GearItem it) => it != null && it.slot == GearSlot.Weapon;

        public static bool IsInfused(GearItem it) => it != null && it.infusion != Affinity.Surge;

        public static int[] Normalize(int[] cores)
        {
            var c = new int[4];
            if (cores != null) for (int i = 0; i < Math.Min(4, cores.Length); i++) c[i] = Math.Max(0, cores[i]);
            c[(int)Affinity.Surge] = 0;
            return c;
        }

        public static int Cores(PlayerSave s, Affinity a) => s.cores != null && s.cores.Length > (int)a ? s.cores[(int)a] : 0;

        /// <summary>Why the item can't take this infusion now, or null if it can.</summary>
        public static string Block(PlayerSave s, GearItem it, Affinity a)
        {
            if (!CanInfuse(it)) return "Only weapons can be infused";
            if (Array.IndexOf(Kinds, a) < 0) return "Pick Ember, Frost or Storm";
            if (it.infusion == a) return $"Already infused with {a}";
            if (Cores(s, a) < Cost) return $"Needs a {a} core";
            return null;
        }

        public static void Infuse(PlayerSave s, string itemId, Affinity a)
        {
            var it = s.inventory.FirstOrDefault(g => g.id == itemId) ?? throw new RulesException("No such item");
            var why = Block(s, it, a);
            if (why != null) throw new RulesException(why);
            s.cores = Normalize(s.cores);
            s.cores[(int)a] -= Cost;
            it.infusion = a;
        }

        /// <summary>Cores a won breach drops, indexed by Affinity.</summary>
        public static int[] Roll(Rng rng, bool boss)
        {
            var got = new int[4];
            int n = boss ? BossCores : rng.Next() < CoreChance ? 1 : 0;
            for (int i = 0; i < n; i++) got[(int)Kinds[rng.Int(Kinds.Length)]]++;
            return got;
        }

        public static void Add(PlayerSave s, int[] got)
        {
            s.cores = Normalize(s.cores);
            for (int i = 1; i < 4; i++) s.cores[i] += got[i];
        }

        public static string EffectText(Affinity a) =>
            a == Affinity.Ember ? $"Hits have a {EmberChance * 100:0}% chance to burn for {EmberTurns} turns."
            : a == Affinity.Frost ? $"Hits push the target's turn meter back {FrostPush:0}%."
            : a == Affinity.Storm ? $"Single-target hits chain {StormShare * 100:0}% to a second enemy."
            : "Not infused.";
    }
}

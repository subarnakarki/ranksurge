using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>Where the player should look next: red dots for things waiting, and one "what next" line for the town.</summary>
    public static class Nudges
    {
        public enum Where { Daily, Missions, Barracks, Map }

        public struct Next
        {
            public string text;
            public Where where;
            public Next(string text, Where where) { this.text = text; this.where = where; }
        }

        /// <summary>Team members (not Kai) that can be trained a level now with the gold on hand.</summary>
        public static List<string> Trainable(PlayerSave s) =>
            s.team.Where(k => !string.IsNullOrEmpty(k) && k != "kai" && Progression.Owns(s, k)
                && Progression.LevelOf(s, k) < Progression.LevelCapOf(s, k) && s.gold >= Progression.TrainCost(s, k)).ToList();

        /// <summary>A core of some type is waiting and a team member's weapon could take it.</summary>
        public static bool CoresToSpend(PlayerSave s) =>
            Infusion.Kinds.Any(a => Infusion.Cores(s, a) > 0 && TeamWeapons(s).Any(w => Infusion.Block(s, w, a) == null));

        static IEnumerable<GearItem> TeamWeapons(PlayerSave s) =>
            s.inventory.Where(g => g.Equipped && s.team.Contains(g.equippedBy) && Infusion.CanInfuse(g));

        /// <summary>How many things wait in the Barracks: new hunters, Kai's stat points, training and cores.</summary>
        public static int Barracks(PlayerSave s) =>
            (s.unseen?.Count ?? 0) + (s.kai.unspentPoints > 0 ? 1 : 0) + Trainable(s).Count + (CoresToSpend(s) ? 1 : 0);

        /// <summary>The single most useful thing to do next, in order of what's waiting.</summary>
        public static Next WhatNext(PlayerSave s, int claimableMissions, bool loginReady)
        {
            if (loginReady) return new Next("Claim today's login reward", Where.Daily);
            if (claimableMissions > 0)
                return new Next(claimableMissions == 1 ? "Claim a mission reward at the notice board" : $"Claim {claimableMissions} mission rewards at the notice board", Where.Missions);
            if (s.kai.unspentPoints > 0) return new Next($"Spend Kai's {s.kai.unspentPoints} stat points in the Barracks", Where.Barracks);
            int fresh = s.unseen?.Count ?? 0;
            if (fresh > 0) return new Next(fresh == 1 ? "Meet your new hunter in the Barracks" : $"Meet your {fresh} new hunters in the Barracks", Where.Barracks);
            var train = Trainable(s);
            if (train.Count > 0)
            {
                var k = train.OrderBy(x => Progression.LevelOf(s, x)).First();
                return new Next($"Train {GameData.UnitName(k)} to Lv {Progression.LevelOf(s, k) + 1} for {Progression.TrainCost(s, k):N0} gold", Where.Barracks);
            }
            if (CoresToSpend(s)) return new Next("Infuse a weapon with your cores", Where.Barracks);
            int total = GameData.Districts.Length * GameData.BreachesPerDistrict;
            if (s.cleared < total)
            {
                int d = s.cleared / GameData.BreachesPerDistrict, b = s.cleared % GameData.BreachesPerDistrict;
                return new Next($"Clear breach {d + 1}-{b + 1} in {GameData.Districts[d].name}", Where.Map);
            }
            return new Next("Repeat cleared breaches for better gear", Where.Map);
        }
    }
}

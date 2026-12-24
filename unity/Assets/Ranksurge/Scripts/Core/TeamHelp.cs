using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What a hunter does for a team, read from their own skills, so a new hunter needs no extra data.</summary>
    public static class TeamHelp
    {
        static IEnumerable<SkillDef> Kit(PlayerSave s, string key) => Battle.SkillsFor(Progression.UnitDefOf(s, key)).Where(k => k.slot != SkillSlot.Relic);
        public static bool Shields(PlayerSave s, string key) => Kit(s, key).Any(k => k.kind == SkillKind.Shield || k.shieldValue > 0);
        public static bool Heals(PlayerSave s, string key) => Kit(s, key).Any(k => k.kind == SkillKind.Heal);
        /// <summary>"Tank, team shields". A boss echo has no role of its own.</summary>
        public static string Role(string key) => GameData.Hunters.TryGetValue(key, out var h) ? h.role.Replace("DPS", "Damage") : "Boss echo";
    }
}

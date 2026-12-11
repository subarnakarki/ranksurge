using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    public sealed class OathData
    {
        public OathId id;
        public string name, description;
        /// <summary>Attack bonus for the allied team (0.2 = +20%).</summary>
        public double attackBonus;
    }

    /// <summary>Oaths: take a restriction before a fight for a power boost. They stack.</summary>
    public static class Oaths
    {
        public static readonly Dictionary<OathId, OathData> All = new Dictionary<OathId, OathData>
        {
            [OathId.NoHealing] = new OathData { id = OathId.NoHealing, name = "Oath of Iron", description = "Allies cannot use healing skills.", attackBonus = 0.15 },
            [OathId.NoUltimate] = new OathData { id = OathId.NoUltimate, name = "Oath of Restraint", description = "Allies cannot use ultimates.", attackBonus = 0.25 },
            [OathId.HalfHealth] = new OathData { id = OathId.HalfHealth, name = "Oath of Blood", description = "Allies start the fight at half health.", attackBonus = 0.3 },
        };

        public static double AttackBonus(IEnumerable<OathId> oaths)
        {
            double sum = 0;
            foreach (var id in oaths.Distinct()) sum += All[id].attackBonus;
            return sum;
        }
    }
}

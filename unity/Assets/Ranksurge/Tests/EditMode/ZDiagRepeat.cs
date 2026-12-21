using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    // TEMPORARY isolation harness #3 for the RepeatRunsStayOnTheirTier failure. Not part of any fix.
    // Ends in Assert.Fail on purpose: the failure message IS the report (read it in the CI log).
    public class ZDiagRepeat
    {
        static PlayerSave FreshSave()
        {
            var s = Progression.NewSave();
            s.cleared = Difficulties.Total; s.energy.amount = 1000; s.energy.lastTick = 1; s.clearedMedium = 1;
            return s;
        }

        static void CheckRepeat(StringBuilder sb, string label)
        {
            var r = Progression.RepeatBreach(FreshSave(), 0, 0, 3, 1, null, null, 1, Difficulty.Medium);
            sb.AppendLine($"{label}: runs={r.runs} wins={r.wins}");
        }

        [Test]
        public void Diag()
        {
            var sb = new StringBuilder();
            var skulk = GameData.Monsters["stallskulk"];
            var box = GameData.Monsters["strongbox"];
            var nick = skulk.skills.First(sk => sk.name == "Venom Nick");
            var slam = box.skills.First(sk => sk.name == "Vault Slam");
            var nickSkills = skulk.skills; var boxSkills = box.skills;
            var nickStatuses = nick.statuses; var slamStatuses = slam.statuses;
            double nickMult = nick.mult;

            // Baseline loss, with status/stun trace of the raw seed-7920 battle.
            var s0 = FreshSave();
            var setup = new BattleSetup
            {
                seed = 7920,
                allies = s0.team.Where(k => !string.IsNullOrEmpty(k)).Select(k => Progression.UnitDefOf(s0, k)).ToList(),
                enemies = Breach.Enemies(0, 0, Difficulty.Medium),
                oaths = new List<OathId>(),
            };
            var r0 = Battle.Run(setup);
            sb.AppendLine($"baseline raw 7920: winner={r0.winner} turns={r0.turns}");
            foreach (var e in r0.events)
            {
                if (e.type == EventType.StatusTick) sb.AppendLine($"    tick {e.unitId} {e.status} stacks={e.stacks} amount={e.amount}");
                if (e.type == EventType.Stunned) sb.AppendLine($"    stunned {e.unitId}");
                if (e.type == EventType.StatusAdded) sb.AppendLine($"    added {e.unitId} {e.status} by {e.sourceId} ({e.skillName})");
            }
            CheckRepeat(sb, "baseline");

            // V1: Venom Nick removed entirely; Vault Slam untouched.
            skulk.skills = skulk.skills.Where(sk => sk.name != "Venom Nick").ToArray();
            CheckRepeat(sb, "V1 nick removed        ");
            skulk.skills = nickSkills;
            // V2: Vault Slam removed entirely; Venom Nick untouched.
            box.skills = box.skills.Where(sk => sk.name != "Vault Slam").ToArray();
            CheckRepeat(sb, "V2 slam removed        ");
            box.skills = boxSkills;
            // V3: Venom Nick kept at 1.5 but its Poison rider removed.
            nick.statuses = Array.Empty<StatusApply>();
            CheckRepeat(sb, "V3 nick poison removed ");
            nick.statuses = nickStatuses;
            // V4: Vault Slam kept but its Stun rider removed.
            slam.statuses = Array.Empty<StatusApply>();
            CheckRepeat(sb, "V4 slam stun removed   ");
            slam.statuses = slamStatuses;
            // V5: both riders removed, both skills kept at full mult.
            nick.statuses = Array.Empty<StatusApply>();
            slam.statuses = Array.Empty<StatusApply>();
            CheckRepeat(sb, "V5 both riders removed ");
            nick.statuses = nickStatuses; slam.statuses = slamStatuses; nick.mult = nickMult;

            Assert.Fail("DIAG REPORT:\n" + sb);
        }
    }
}

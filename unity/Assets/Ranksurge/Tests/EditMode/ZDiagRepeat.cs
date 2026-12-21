using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    // TEMPORARY diagnostic harness for the RepeatRunsStayOnTheirTier failure. Not part of any fix.
    // Ends in Assert.Fail on purpose: the failure message IS the report (read it in the CI log).
    public class ZDiagRepeat
    {
        static string DescribeMonster(string id)
        {
            var m = GameData.Monsters[id];
            var skills = string.Join(" | ", m.skills.Select(sk =>
                $"{sk.name} kind={sk.kind} mult={sk.mult} cd={sk.cooldown} ranged={sk.ranged}" +
                (sk.statuses.Length > 0 ? " st=" + string.Join(",", sk.statuses.Select(s => $"{s.id}x{s.turns}@{s.chance}")) : "")));
            return $"{id}: hp={m.hp} atk={m.atk} def={m.def} spd={m.spd} aff={GameData.TypeOf(id)} skills=[{skills}]";
        }

        static void RunBattle(StringBuilder sb, string label, PlayerSave s, List<UnitDef> enemies, long seed)
        {
            var setup = new BattleSetup
            {
                seed = seed,
                allies = s.team.Where(k => !string.IsNullOrEmpty(k)).Select(k => Progression.UnitDefOf(s, k)).ToList(),
                enemies = enemies,
                oaths = new List<OathId>(),
            };
            var r = Battle.Run(setup);
            sb.AppendLine($"--- {label}: winner={r.winner} turns={r.turns} allyActions={r.allyActions}");
            var dmgBySkill = new Dictionary<string, int>();
            foreach (var e in r.events)
            {
                if (e.type == EventType.Damage && !e.miss)
                {
                    string sk = (e.sourceId ?? "?") + "/" + (e.skillName ?? "basic");
                    dmgBySkill[sk] = dmgBySkill.TryGetValue(sk, out var v) ? v + e.amount : e.amount;
                }
                if (e.type == EventType.StatusTick)
                    sb.AppendLine($"    statustick {e.unitId} {e.status} stacks={e.stacks} amount={e.amount}");
                if (e.type == EventType.Death)
                    sb.AppendLine($"    death {e.unitId} turn={e.turn}");
                if (e.type == EventType.Stunned)
                    sb.AppendLine($"    stunned {e.unitId} turn={e.turn}");
            }
            foreach (var kv in dmgBySkill.OrderByDescending(kv => kv.Value))
                sb.AppendLine($"    dmg {kv.Key} = {kv.Value}");
        }

        [Test]
        public void Diag()
        {
            var sb = new StringBuilder();
            int total = Difficulties.Total;
            var s = Progression.NewSave();
            s.cleared = total; s.energy.amount = 1000; s.energy.lastTick = 1; s.clearedMedium = 1;
            sb.AppendLine("team: " + string.Join(",", s.team.Where(k => !string.IsNullOrEmpty(k))));
            int fight = GameData.BreachLevel(0, 0) + Difficulties.LevelOffset(Difficulty.Medium);
            sb.AppendLine("fight level (0,0,Medium) = " + fight);

            var enemies = Breach.Enemies(0, 0, Difficulty.Medium);
            sb.AppendLine("encounter (0,0,Medium): " + string.Join(", ", enemies.Select(e => $"{e.id}@L{e.level}")));
            foreach (var id in new[] { "goblin", "wolf", "stallskulk", "lurker", "strongbox" })
                sb.AppendLine(DescribeMonster(id));

            // The exact first repeat run of the failing test: seed 3 + 7919 = 7922.
            RunBattle(sb, "HEAD encounter", s, enemies, 7922);
            // Pre-#199 encounter at the same level/seed.
            RunBattle(sb, "pre-199 wolf+wolf", s,
                new List<UnitDef> { UnitDef.Monster("wolf", fight), UnitDef.Monster("wolf", fight) }, 7922);
            // Same new monsters, second skills stripped at runtime (hypothesis: the extra K skills flip it).
            var savedSkills = new Dictionary<string, SkillDef[]>();
            foreach (var id in new[] { "stallskulk", "strongbox" })
            {
                savedSkills[id] = GameData.Monsters[id].skills;
                GameData.Monsters[id].skills = GameData.Monsters[id].skills.Take(1).ToArray();
            }
            RunBattle(sb, "HEAD encounter, K skills stripped", s, Breach.Enemies(0, 0, Difficulty.Medium), 7922);
            foreach (var kv in savedSkills) GameData.Monsters[kv.Key].skills = kv.Value;
            // Same new monsters, affinities swapped to the old pool's (hypothesis: type matchup flips it).
            var savedAff = new Dictionary<string, Affinity>();
            foreach (var id in new[] { "stallskulk", "strongbox" }) savedAff[id] = GameData.AffinityOf[id];
            GameData.AffinityOf["stallskulk"] = Affinity.Ember;   // wolf's
            GameData.AffinityOf["strongbox"] = Affinity.Frost;    // goblin's
            RunBattle(sb, "HEAD encounter, affinities swapped to Ember/Frost", s, Breach.Enemies(0, 0, Difficulty.Medium), 7922);
            foreach (var kv in savedAff) GameData.AffinityOf[kv.Key] = kv.Value;

            Assert.Fail("DIAG REPORT:\n" + sb);
        }
    }
}

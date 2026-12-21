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
    // NOTE: the failing test calls RepeatBreach(s, 0, 0, times: 3, seed: 1, ...) so the battle
    // seeds are 1 + 7919*i = 7920, 15839, 23758.
    public class ZDiagRepeat
    {
        static PlayerSave FreshSave()
        {
            var s = Progression.NewSave();
            s.cleared = Difficulties.Total; s.energy.amount = 1000; s.energy.lastTick = 1; s.clearedMedium = 1;
            return s;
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
                if (e.type == EventType.Death)
                    sb.AppendLine($"    death {e.unitId}");
            }
            foreach (var kv in dmgBySkill.OrderByDescending(kv => kv.Value))
                sb.AppendLine($"    dmg {kv.Key} = {kv.Value}");
        }

        [Test]
        public void Diag()
        {
            var sb = new StringBuilder();
            int fight = GameData.BreachLevel(0, 0) + Difficulties.LevelOffset(Difficulty.Medium);
            sb.AppendLine("fight level (0,0,Medium) = " + fight);
            var enemies = Breach.Enemies(0, 0, Difficulty.Medium);
            sb.AppendLine("encounter (0,0,Medium): " + string.Join(", ", enemies.Select(e => $"{e.id}@L{e.level}")));

            // Ground truth: the real RepeatBreach, times=1/2/3 on fresh saves.
            foreach (var times in new[] { 1, 2, 3 })
            {
                var r = Progression.RepeatBreach(FreshSave(), 0, 0, times, 1, null, null, 1, Difficulty.Medium);
                sb.AppendLine($"RepeatBreach times={times}: runs={r.runs} wins={r.wins} stoppedByLoss={r.stoppedByLoss}");
            }

            // Per-seed raw battles on a fresh team (no mid-repeat mutations).
            foreach (var seed in new long[] { 7920, 15839, 23758 })
                RunBattle(sb, $"HEAD encounter seed={seed}", FreshSave(), Breach.Enemies(0, 0, Difficulty.Medium), seed);
            // Pre-#199 encounter at the same seeds.
            foreach (var seed in new long[] { 7920, 15839, 23758 })
                RunBattle(sb, $"pre-199 wolf+wolf seed={seed}", FreshSave(),
                    new List<UnitDef> { UnitDef.Monster("wolf", fight), UnitDef.Monster("wolf", fight) }, seed);
            // Isolation at seed 7920: second skills stripped.
            var savedSkills = new Dictionary<string, SkillDef[]>();
            foreach (var id in new[] { "stallskulk", "strongbox" })
            {
                savedSkills[id] = GameData.Monsters[id].skills;
                GameData.Monsters[id].skills = GameData.Monsters[id].skills.Take(1).ToArray();
            }
            RunBattle(sb, "HEAD encounter seed=7920, K skills stripped", FreshSave(), Breach.Enemies(0, 0, Difficulty.Medium), 7920);
            foreach (var kv in savedSkills) GameData.Monsters[kv.Key].skills = kv.Value;
            // Isolation at seed 7920: affinities swapped to the old pool's.
            var savedAff = new Dictionary<string, Affinity>();
            foreach (var id in new[] { "stallskulk", "strongbox" }) savedAff[id] = GameData.AffinityOf[id];
            GameData.AffinityOf["stallskulk"] = Affinity.Ember;
            GameData.AffinityOf["strongbox"] = Affinity.Frost;
            RunBattle(sb, "HEAD encounter seed=7920, affinities Ember/Frost", FreshSave(), Breach.Enemies(0, 0, Difficulty.Medium), 7920);
            foreach (var kv in savedAff) GameData.AffinityOf[kv.Key] = kv.Value;
            // Isolation at seed 7920: each new monster alone x2.
            RunBattle(sb, "stallskulk x2 seed=7920", FreshSave(),
                new List<UnitDef> { UnitDef.Monster("stallskulk", fight), UnitDef.Monster("stallskulk", fight) }, 7920);
            RunBattle(sb, "strongbox x2 seed=7920", FreshSave(),
                new List<UnitDef> { UnitDef.Monster("strongbox", fight), UnitDef.Monster("strongbox", fight) }, 7920);

            Assert.Fail("DIAG REPORT:\n" + sb);
        }
    }
}

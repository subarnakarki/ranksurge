using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Kai's inherited moves (KaiKit, plans/2026-12-21-story-fixes.md pick 4).</summary>
    public class KaiKitTests
    {
        static UnitState KaiIn(PlayerSave s)
        {
            var setup = new BattleSetup { seed = 3 };
            setup.allies.Add(Progression.UnitDefOf(s, "kai"));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            return new Battle(setup).Units.First(u => u.side == Side.Ally);
        }

        [Test]
        public void EachBossTeachesOneThingInStoryOrder()
        {
            Assert.AreEqual(7, KaiKit.All.Length);
            CollectionAssert.AreEqual(Enumerable.Range(0, 7).ToArray(), KaiKit.All.Select(x => x.district).ToArray());
            for (int d = 0; d < 7; d++) Assert.AreEqual(GameData.Districts[d].bossName, KaiKit.All[d].boss);
            Assert.AreEqual(4, KaiKit.All.Count(x => x.skill != null), "four inherited skills");
            CollectionAssert.AllItemsAreUnique(KaiKit.All.Where(x => x.skill != null).Select(x => x.skill.slot).ToArray());
        }

        [Test]
        public void ANewKaiHasOnlyHisThreeSkills()
        {
            var kai = KaiIn(Progression.NewSave());
            CollectionAssert.AreEquivalent(new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate }, kai.skills.Select(x => x.id).ToArray());
        }

        [Test]
        public void BeatingBossesAddsTheirMoves()
        {
            var s = Progression.NewSave();
            s.cleared = 2 * GameData.BreachesPerDistrict; // Goblin Warlord and Moonfang Alpha down
            var kai = KaiIn(s);
            Assert.IsTrue(kai.skills.Any(x => x.id == SkillSlot.Inherit1 && x.name == "Warlord's Sweep"));
            Assert.IsTrue(kai.skills.Any(x => x.id == SkillSlot.Inherit2 && x.name == "Moonfang Rush"));
            Assert.IsFalse(kai.skills.Any(x => x.id == SkillSlot.Inherit3));
            Assert.AreEqual("Tether Storm", kai.skills.First(x => x.id == SkillSlot.Ultimate).name);
        }

        [Test]
        public void TheWholeStoryGivesNineAbilitiesAndHollowSunfall()
        {
            var s = Progression.NewSave();
            s.cleared = GameData.Districts.Length * GameData.BreachesPerDistrict;
            var def = Progression.UnitDefOf(s, "kai");
            Assert.AreEqual(4, def.extraSkills.Count);
            CollectionAssert.AreEquivalent(new[] { KaiKit.Hunger, KaiKit.Riftwalk, KaiKit.Sunfall }, def.passives);
            var kai = KaiIn(s);
            Assert.AreEqual(7, kai.skills.Count, "basic, skill, ultimate and four inherited");
            Assert.AreEqual("Hollow Sunfall", kai.skills.First(x => x.id == SkillSlot.Ultimate).name);
            // Every other hunter keeps three.
            var setup = new BattleSetup { seed = 1 };
            setup.allies.Add(UnitDef.Hunter("sera", 10));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            Assert.AreEqual(3, new Battle(setup).Units.First(u => u.side == Side.Ally).skills.Count);
        }

        [Test]
        public void InheritedSkillsGrowWithKaisSkillLevel()
        {
            var s = Progression.NewSave();
            s.cleared = GameData.BreachesPerDistrict;
            var low = KaiIn(s).skills.First(x => x.id == SkillSlot.Inherit1).level;
            s.kai.skillLevels[(int)SkillSlot.Skill] = 3;
            var high = KaiIn(s).skills.First(x => x.id == SkillSlot.Inherit1).level;
            Assert.AreEqual(1, low);
            Assert.AreEqual(3, high);
        }

        [Test]
        public void InheritedSkillsStartChargingAndAutoUsesThem()
        {
            var s = Progression.NewSave();
            s.cleared = 4 * GameData.BreachesPerDistrict;
            s.kai.level = 30;
            var setup = new BattleSetup { seed = 5 };
            setup.allies.Add(Progression.UnitDefOf(s, "kai"));
            setup.enemies.Add(UnitDef.Monster("golem", 1));
            setup.enemies.Add(UnitDef.Monster("golem", 1));
            var b = new Battle(setup);
            var kai = b.Units.First(u => u.side == Side.Ally);
            Assert.IsTrue(kai.skills.Where(x => x.id >= SkillSlot.Inherit1).All(x => x.blockedBy != BlockedBy.None), "no inherited skill opens the fight");
            var used = new System.Collections.Generic.HashSet<SkillSlot>();
            for (int n = 0; n < 60 && b.Outcome == null; n++)
            {
                var who = b.NextActor();
                if (who == null) break;
                var act = b.AutoAction(who);
                if (who == kai.id) used.Add(act.skill);
                b.Act(act);
            }
            Assert.IsTrue(used.Any(x => x >= SkillSlot.Inherit1), "Auto uses Kai's inherited skills once they are ready");
        }

        [Test]
        public void RiftwalkMakesKaisHitsPierceDefense()
        {
            double FirstHit(bool riftwalk)
            {
                var setup = new BattleSetup { seed = 11 };
                var kai = UnitDef.Hunter("kai", 20);
                if (riftwalk) kai.passives = new System.Collections.Generic.List<string> { KaiKit.Riftwalk };
                setup.allies.Add(kai);
                setup.enemies.Add(UnitDef.Monster("golem", 10));
                var b = new Battle(setup);
                for (int n = 0; n < 20 && b.Outcome == null; n++)
                {
                    var who = b.NextActor();
                    if (who == null) break;
                    bool ally = b.GetUnit(who).side == Side.Ally;
                    var ev = b.Act(ally ? new BattleAction(who, SkillSlot.Basic) : b.AutoAction(who));
                    if (ally) return ev.Where(e => e.type == EventType.Damage).Sum(e => e.amount);
                }
                return 0;
            }
            Assert.Greater(FirstHit(true), FirstHit(false));
        }
    }
}

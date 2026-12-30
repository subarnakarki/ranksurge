using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Rules added after the balance review (plans/2026-12-23-balance-review.md).</summary>
    public class BalanceTests
    {
        static int Total => Difficulties.Total;

        static PlayerSave WithEverything()
        {
            var s = Progression.NewSave();
            foreach (var id in GameData.Hunters.Keys.Where(k => k != "kai" && s.Hunter(k) == null)) s.hunters.Add(new HunterProgress { id = id });
            foreach (var d in GameData.Districts) if (s.EchoOf(d.bossMonsterId) == null) s.echoes.Add(new EchoProgress { id = d.bossMonsterId, level = 20 });
            return s;
        }

        static IEnumerable<string> Keys(PlayerSave s) => new[] { "kai" }.Concat(s.hunters.Select(h => h.id)).Concat(s.echoes.Select(e => "echo:" + e.id));

        // ---------- Surge Sigils

        [Test]
        public void ASigilGivesOnePercentAndFiveFitOnOneHunter()
        {
            var s = Progression.NewSave();
            string id = s.hunters[0].id;
            s.sigils = 14;
            var before = Progression.BaseStats(s, id);
            for (int i = 0; i < 3; i++) Sigils.Place(s, id, true);
            for (int i = 0; i < 2; i++) Sigils.Place(s, id, false);
            var after = Progression.BaseStats(s, id);
            Assert.AreEqual(before.atk * 1.03, after.atk, 1e-6);
            Assert.AreEqual(before.hp * 1.02, after.hp, 1e-6);
            Assert.AreEqual(before.def, after.def);
            Assert.AreEqual(9, s.sigils);
            Assert.Throws<RulesException>(() => Sigils.Place(s, id, true));
            Assert.Throws<RulesException>(() => Sigils.Place(s, "echo:goblin", true));
            Sigils.Place(s, "kai", true);
            Assert.AreEqual(8, s.sigils);
        }

        [Test]
        public void SigilsReachTheBattle()
        {
            var s = Progression.NewSave();
            s.team = new List<string> { "kai", "", "", "" };
            double Hp() => new Battle(new BattleSetup { seed = 1, allies = new List<UnitDef> { Progression.UnitDefOf(s, "kai") }, enemies = Breach.Enemies(0, 0) }).Units[0].maxHp;
            s.kai.level = 40;
            double before = Hp();
            s.sigils = 5;
            for (int i = 0; i < 5; i++) Sigils.Place(s, "kai", false);
            Assert.AreEqual(before * 1.05, Hp(), 1);
        }

        [Test]
        public void TwoRefundsForTheWholeGameGiveEverySigilBack()
        {
            var s = Progression.NewSave();
            s.sigils = 6;
            string id = s.hunters[0].id;
            Assert.Throws<RulesException>(() => Sigils.Refund(s, id), "nothing placed");
            for (int i = 0; i < 5; i++) Sigils.Place(s, id, i % 2 == 0);
            Assert.AreEqual(5, Sigils.Refund(s, id));
            Assert.AreEqual(6, s.sigils);
            Sigils.Place(s, "kai", true);
            Assert.AreEqual(1, Sigils.Refund(s, "kai"));
            Sigils.Place(s, "kai", true);
            Assert.Throws<RulesException>(() => Sigils.Refund(s, "kai"));
            Assert.AreEqual(1, Sigils.On(s, "kai").Total, "still worn");
        }

        // ---------- bugs

        [Test]
        public void TheTrainingPreviewIsWhatTrainingGives()
        {
            var s = WithEverything();
            s.gold = int.MaxValue; s.sigils = 1;
            foreach (var h in s.hunters) { h.level = 30; h.stars = 1 + h.id.Length % 6; }
            foreach (var e in s.echoes) { e.level = 30; e.tier = 1 + e.id.Length % 5; }
            Sigils.Place(s, s.hunters[0].id, true);
            foreach (var key in Keys(s).Where(k => k != "kai"))
            {
                var preview = UpgradePreview.Train(s, key);
                Progression.Train(s, key);
                var t = Progression.TotalStats(s, key);
                Assert.AreEqual(System.Math.Round(t.hp).ToString("N0"), preview.First(x => x.label == "HP").to, key);
                Assert.AreEqual(System.Math.Round(t.atk).ToString("N0"), preview.First(x => x.label == "ATK").to, key);
                s.gold = int.MaxValue;
            }
        }

        [Test]
        public void EverySkillUpgradeForSaleChangesANumber()
        {
            var s = WithEverything();
            foreach (var key in Keys(s))
                foreach (var sk in Battle.SkillsFor(Progression.UnitDefOf(s, key)))
                    Assert.IsNotEmpty(UpgradePreview.Skill(s, key, sk.slot), $"{key} {sk.name}");
        }

        [Test]
        public void ASwornEchoHasOneStrongerMove()
        {
            foreach (var d in GameData.Districts)
            {
                var skills = Battle.SkillsFor(new UnitDef { kind = UnitKind.Echo, id = d.bossMonsterId, level = 30, stars = 5 });
                var best = Battle.StrongestMove(skills);
                Assert.AreEqual(1, skills.Count(x => x == best), d.bossMonsterId);
                Assert.Greater(best.mult + best.value, 0, d.bossMonsterId);
            }
        }

        [Test]
        public void CriticalChanceOverAHundredBecomesDamage()
        {
            Assert.AreEqual(Battle.Rules.CritMult, Battle.CritDamage(0.4));
            Assert.AreEqual(Battle.Rules.CritMult, Battle.CritDamage(1));
            Assert.AreEqual(Battle.Rules.CritMult + 0.25, Battle.CritDamage(1.5), 1e-9);
        }

        [Test]
        public void KaiGetsHisPointsBackOnce()
        {
            var s = Progression.NewSave();
            s.kai.unspentPoints = 20;
            Progression.SpendStatPoint(s, "vit", 15);
            Assert.AreEqual(15, Progression.ResetStatPoints(s));
            Assert.AreEqual(20, s.kai.unspentPoints);
            Progression.SpendStatPoint(s, "str", 5);
            Assert.Throws<RulesException>(() => Progression.ResetStatPoints(s));
            Assert.AreEqual(5, s.kai.statPoints.str);
        }

        // ---------- pay that follows the difficulty

        [Test]
        public void ExpeditionsAndCratesFollowMediumAndHard()
        {
            var s = Progression.NewSave();
            s.cleared = Total;
            Assert.AreEqual(Total, Expeditions.Level(s));
            Assert.AreEqual(Total, ShardShop.CrateLevel(s));
            s.clearedMedium = Total;
            Assert.AreEqual(Total + 10, Expeditions.Level(s));
            s.clearedHard = 1;
            Assert.AreEqual(Total + 10, Expeditions.Level(s), "the first Hard breach pays less than the last Medium one");
            s.clearedHard = Total;
            Assert.AreEqual(Total + 20, Expeditions.Level(s));
            Assert.AreEqual(Total + 20, ShardShop.CrateLevel(s));
        }

        [Test]
        public void EveryStoryStageHasAStrengthAndASuggestion()
        {
            Assert.AreEqual(Difficulties.All.Length * Total, Breach.Strength.Length);
            Assert.IsTrue(Breach.Strength.All(x => x >= 1));
            // The suggestion rises all the way, from the first district that has one.
            int last = 0;
            foreach (var t in Difficulties.All)
                for (int d = 0; d < GameData.Districts.Length; d++)
                {
                    int need = Breach.PowerFor(d, t);
                    Assert.IsTrue(need == 0 && last == 0 || need > last, $"{t} {d + 1}: {need} after {last}");
                    last = need;
                }
        }

        [Test]
        public void NormalClimbsWithoutASuddenWall()
        {
            // Chapter 4 once opened nearly twice as strong as the stages before it, and everyone got stuck there. Bosses are
            // tougher than their number says, so each stage is held to the last ordinary one.
            for (int i = 1; i < Total; i++)
            {
                int before = i % 4 == 0 ? i - 2 : i - 1;
                Assert.LessOrEqual(Breach.Strength[i], Breach.Strength[before] * 1.5, $"Normal {i / 4 + 1}-{i % 4 + 1}");
            }
        }

        // ---------- weekly Ladder reward

        const string Sun = "2026-12-20", NextMon = "2026-12-21", NextTue = "2026-12-22", WeekAfter = "2026-12-28";

        static PlayerSave OnTheLadder(int points)
        {
            var s = Progression.NewSave();
            s.cleared = Total;
            Ladder.State(s, Sun).points = points;
            return s;
        }

        static void Fight(PlayerSave s, string day) => Ladder.Finish(s, Ladder.Rivals(s, day)[0], Side.Ally, day);

        [Test]
        public void TheLadderPaysTheRankOnceWhenTheWeekEnds()
        {
            var s = OnTheLadder(310);
            Fight(s, Sun);
            Assert.AreEqual(0, Ladder.ClaimWeekly(s, Sun), "the week isn't over");
            int before = s.crystals;
            Assert.AreEqual(100, Ladder.ClaimWeekly(s, NextMon), "Gold");
            Assert.AreEqual(before + 100, s.crystals);
            Assert.AreEqual(0, Ladder.ClaimWeekly(s, NextTue));
            Assert.AreEqual(0, Ladder.ClaimWeekly(s, WeekAfter), "a week without a fight pays nothing");
        }

        [Test]
        public void AClockSetBackDoesNotPayTheWeekTwice()
        {
            var s = OnTheLadder(0);
            Fight(s, Sun);
            Assert.AreEqual(30, Ladder.ClaimWeekly(s, NextMon));
            Fight(s, NextMon);
            Assert.AreEqual(0, Ladder.ClaimWeekly(s, Sun));
            Assert.AreEqual(0, Ladder.ClaimWeekly(s, NextTue));
        }

        [Test]
        public void HigherRanksPayMore()
        {
            Assert.AreEqual(Ladder.Tiers.Length, Ladder.WeeklyCrystals.Length);
            for (int i = 1; i < Ladder.WeeklyCrystals.Length; i++) Assert.Greater(Ladder.WeeklyCrystals[i], Ladder.WeeklyCrystals[i - 1]);
            Assert.AreEqual(200, Ladder.WeeklyReward(5000));
        }

        [Test]
        public void RivalsShareTheTeamsSpeedAndCriticalChance()
        {
            var s = OnTheLadder(0);
            foreach (var slot in new[] { GearSlot.Boots, GearSlot.Ring })
            {
                var it = Gear.RollItem(new Rng(5), 20, slot: slot);
                it.equippedBy = "kai";
                s.inventory.Add(it);
            }
            foreach (var u in Ladder.Rivals(s, NextMon).SelectMany(r => r.team)) { Assert.Greater(u.bonus.spd, 0); Assert.Greater(u.bonus.crit, 0); }
        }
    }
}

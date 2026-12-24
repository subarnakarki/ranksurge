using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The guided first-10-minutes flow (plans/2026-12-14-first-10-minutes-tutorial.md).</summary>
    public class TutorialTests
    {
        static readonly TutorialPacing Pacing = new TutorialPacing();

        /// <summary>A relaunch: the save goes through JSON and back, then is loaded the way App loads it.
        /// The round trip catches a tutorial field that stops being saved.</summary>
        static PlayerSave Relaunch(PlayerSave s)
        {
#if UNITY_5_3_OR_NEWER
            var loaded = UnityEngine.JsonUtility.FromJson<PlayerSave>(UnityEngine.JsonUtility.ToJson(s));
#else
            var opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var loaded = System.Text.Json.JsonSerializer.Deserialize<PlayerSave>(System.Text.Json.JsonSerializer.Serialize(s, opts), opts);
#endif
            Progression.Migrate(loaded);
            Progression.Validate(loaded);
            return loaded;
        }

        /// <summary>Runs what the current step's screen does, once, from opening it to the action that ends it.
        /// <paramref name="seed"/> drives the summon and the Stage 1 fight.</summary>
        static void RunStep(PlayerSave s, long seed, ref long now)
        {
            now += 30;
            switch (Tutorial.Step(s))
            {
                case TutorialStep.Prologue:
                    Tutorial.StartPrologue(s, now);
                    Tutorial.FinishPrologue(s, now);
                    break;
                case TutorialStep.PrologueBattle:
                    var guide = new Tutorial.PrologueGuide();
                    var r = PlayPrologue(seed, guide);
                    Assert.AreEqual(Side.Ally, r.winner);
                    Tutorial.WinPrologue(s, now);
                    break;
                case TutorialStep.FirstSummon:
                    Tutorial.OpenSummon(s, Pacing, new Rng(seed), now);
                    Tutorial.FinishSummon(s);
                    break;
                case TutorialStep.TeamUp:
                    Tutorial.TeamUp(s, now);
                    break;
                case TutorialStep.Stage1:
                    var setup = Progression.TeamSetup(s, 0, 0, seed);
                    var fight = Battle.Run(setup);
                    Progression.FinishBreach(s, 0, 0, fight.winner, new Rng(seed), "2026-12-14", 1000);
                    Tutorial.FinishStage1(s, Pacing, fight.winner, now);
                    break;
                case TutorialStep.RankUp:
                    Tutorial.GrantRankUp(s, Pacing);
                    Tutorial.RankUpKai(s, Pacing, now);
                    break;
                case TutorialStep.Hook:
                    Tutorial.FinishHook(s, Pacing, now);
                    break;
            }
        }

        /// <summary>The prologue fight with the guided casts forced, as the battle screen forces them.</summary>
        static Battle.Result PlayPrologue(long seed, Tutorial.PrologueGuide guide)
        {
            return Battle.Run(Tutorial.PrologueSetup(Pacing, seed), Tutorial.PrologueOptions(), (b, id) =>
            {
                var u = b.GetUnit(id);
                var need = guide.Required(u);
                var action = need.HasValue ? new BattleAction(id, need.Value) : b.AutoAction(id);
                if (u.side == Side.Ally) guide.Note(u, action.skill);
                return action;
            });
        }

        static PlayerSave Fresh(long now)
        {
            var s = Progression.NewSave();
            Analytics.Boot(s, now);
            Analytics.Log(s, "first_boot", now);
            return s;
        }

        /// <summary>What a step's screen writes to the save as it opens, before the player acts: the point a kill can
        /// land between two saves. Steps whose screen writes nothing on open have nothing here.</summary>
        static void OpenStep(PlayerSave s, long seed, long now)
        {
            switch (Tutorial.Step(s))
            {
                case TutorialStep.Prologue: Tutorial.StartPrologue(s, now); break;
                case TutorialStep.FirstSummon: Tutorial.OpenSummon(s, Pacing, new Rng(seed), now); break;
                case TutorialStep.RankUp: Tutorial.GrantRankUp(s, Pacing); break;
            }
        }

        /// <summary>A whole run from a fresh install. With killAt, the app is killed once in that step, after its screen
        /// opened and saved but before the player finished it, then relaunched into the same step.</summary>
        static PlayerSave FullRun(long seed, int killAt = -1)
        {
            long now = 1_000_000;
            var s = Fresh(now);
            for (int guard = 0; Tutorial.Active(s) && guard < 20; guard++)
            {
                if ((int)Tutorial.Step(s) == killAt)
                {
                    var before = Tutorial.Step(s);
                    // A different seed after the relaunch: nothing already given may be rolled again.
                    OpenStep(s, seed, now);
                    s = Relaunch(s);
                    Assert.AreEqual(before, Tutorial.Step(s), "a relaunch resumes the same step");
                    killAt = -1;
                    RunStep(s, seed + 1, ref now);
                    continue;
                }
                RunStep(s, seed, ref now);
            }
            return s;
        }

        [Test]
        public void NewSavesStartTheTutorialAndOldSavesSkipIt()
        {
            var fresh = Progression.NewSave();
            Assert.AreEqual(TutorialStep.Prologue, Tutorial.Step(fresh));
            Assert.IsTrue(Tutorial.Active(fresh));

            var old = Progression.NewSave();
            old.version = 1;
            old.tutorialStep = 0;
            old = Relaunch(old);
            Assert.AreEqual(PlayerSave.Version, old.version);
            Assert.AreEqual(TutorialStep.Done, Tutorial.Step(old));
            Assert.IsFalse(Tutorial.Active(old));
        }

        [Test]
        public void AFullRunLogsAllNineEventsInOrderAndEnds()
        {
            var s = FullRun(42);
            Assert.AreEqual(TutorialStep.Done, Tutorial.Step(s));
            CollectionAssert.AreEqual(Analytics.Funnel, s.analytics.Select(e => e.name).ToArray(), Analytics.Report(s));
            var secs = s.analytics.Select(e => e.seconds).ToList();
            for (int i = 1; i < secs.Count; i++) Assert.GreaterOrEqual(secs[i], secs[i - 1]);
            Assert.GreaterOrEqual(s.kai.level, 10, "the Sigil lifts Kai to level 10");
            Assert.AreEqual("E", GameData.KaiRank(s.cleared), "Kai stays E rank until the Goblin Warlord falls");
            Assert.AreEqual(Pacing.summonPulls, s.tutorialPulls.Count);
            Assert.AreEqual(1, s.cleared, "Old Market 1 is cleared");
        }

        [Test]
        public void ResumingAtEveryStepGivesTheSameResultWithNothingTwice()
        {
            var clean = FullRun(7);
            for (int step = 0; step < (int)TutorialStep.Done; step++)
            {
                var s = FullRun(7, step);
                string at = "killed at " + (TutorialStep)step;
                Assert.AreEqual(TutorialStep.Done, Tutorial.Step(s), at);
                CollectionAssert.AreEqual(Analytics.Funnel, s.analytics.Select(e => e.name).ToArray(), at);
                CollectionAssert.AreEqual(clean.tutorialPulls, s.tutorialPulls, at);
                CollectionAssert.AreEquivalent(clean.hunters.Select(h => h.id + ":" + h.stars), s.hunters.Select(h => h.id + ":" + h.stars), at);
                Assert.AreEqual(clean.crystals, s.crystals, at);
                Assert.AreEqual(clean.sigils, s.sigils, at);
                Assert.AreEqual(clean.kai.level, s.kai.level, at);
                Assert.AreEqual(clean.stats.recruits, s.stats.recruits, at);
                Assert.AreEqual(clean.tutorialGranted, s.tutorialGranted, at);
            }
        }

        [Test]
        public void EveryGrantIsANoOpTheSecondTime()
        {
            var s = Progression.NewSave();
            s.tutorialStep = (int)TutorialStep.FirstSummon;
            var first = Tutorial.FreeSummon(s, Pacing, new Rng(3));
            int hunters = s.hunters.Count, recruits = s.stats.recruits, crystals = s.crystals;
            var again = Tutorial.FreeSummon(s, Pacing, new Rng(99));
            CollectionAssert.AreEqual(first.Select(r => r.hunterId), again.Select(r => r.hunterId));
            Assert.AreEqual(hunters, s.hunters.Count);
            Assert.AreEqual(recruits, s.stats.recruits);
            Assert.AreEqual(crystals, s.crystals, "The free pull costs no crystals");

            Assert.IsTrue(Tutorial.GrantRankUp(s, Pacing));
            int sigils = s.sigils, gold = s.gold;
            Assert.IsFalse(Tutorial.GrantRankUp(s, Pacing));
            Assert.AreEqual(sigils, s.sigils);
            Assert.AreEqual(gold, s.gold);

            // A step only advances from the step it expects.
            Assert.IsFalse(Tutorial.Advance(s, TutorialStep.Prologue));
            Assert.AreEqual(TutorialStep.FirstSummon, Tutorial.Step(s));
        }

        [Test]
        public void TheSummonGuaranteeHoldsAcross20FreshInstalls()
        {
            for (int run = 0; run < 20; run++)
            {
                var s = Progression.NewSave();
                s.tutorialStep = (int)TutorialStep.FirstSummon;
                var results = Tutorial.FreeSummon(s, Pacing, new Rng(1000 + run * 7919L));
                Assert.AreEqual(10, results.Count);
                Assert.IsTrue(results.Any(r => r.rank >= HunterRank.A), "run " + run + ": " + string.Join(",", results.Select(r => r.rank)));
            }
        }

        [Test]
        public void TheGuaranteeIsOffWithTheFlagAndForNormalPulls()
        {
            // Find a seed whose plain 10-pull has nothing above B, then check the flag decides.
            long seed = Enumerable.Range(0, 5000).Select(i => (long)i).First(i =>
            {
                int p = 0;
                return Recruit.Roll(new Rng(i), ref p, 10).All(r => r.rank < HunterRank.A);
            });
            var off = new TutorialPacing { tutorialSummonGuaranteed = false };
            var s = Progression.NewSave();
            s.tutorialStep = (int)TutorialStep.FirstSummon;
            Assert.IsTrue(Tutorial.FreeSummon(s, off, new Rng(seed)).All(r => r.rank < HunterRank.A), "flag off: plain rates");

            var on = Progression.NewSave();
            on.tutorialStep = (int)TutorialStep.FirstSummon;
            Assert.IsTrue(Tutorial.FreeSummon(on, Pacing, new Rng(seed)).Any(r => r.rank >= HunterRank.A), "flag on: guaranteed");

            // A normal paid pull with the same seed is untouched by the tutorial.
            var paid = Progression.NewSave();
            paid.crystals = 900;
            Assert.IsTrue(Progression.Recruit(paid, 10, new Rng(seed)).All(r => r.rank < HunterRank.A));
        }

        [Test]
        public void ThePrologueFightCannotBeLostAndBothGuidedCastsHappen()
        {
            for (long seed = 1; seed <= 40; seed++)
            {
                var guide = new Tutorial.PrologueGuide();
                var r = PlayPrologue(seed, guide);
                Assert.AreEqual(Side.Ally, r.winner, "seed " + seed);
                Assert.IsTrue(guide.kaiSkill, "Kai's skill was cast, seed " + seed);
                Assert.IsTrue(guide.seraUlt, "Sera's ultimate was cast, seed " + seed);
            }
            // Even if the player did nothing useful, the allies never fall.
            var idle = Battle.Run(Tutorial.PrologueSetup(Pacing, 5), Tutorial.PrologueOptions(),
                (b, id) => b.GetUnit(id).side == Side.Ally ? new BattleAction(id, SkillSlot.Basic) : (BattleAction?)null);
            Assert.AreEqual(Side.Ally, idle.winner);
        }

        [Test]
        public void AutoTeamPutsTheBestNewHunterOnTheTeam()
        {
            var s = Progression.NewSave();
            s.tutorialStep = (int)TutorialStep.FirstSummon;
            Tutorial.FreeSummon(s, Pacing, new Rng(11));
            var best = Tutorial.BestNewHunter(s);
            Assert.IsNotNull(best);
            Tutorial.AutoTeam(s);
            CollectionAssert.Contains(s.team, best);
            Assert.AreEqual("kai", s.team[0], "Kai keeps his slot");
            Assert.AreEqual(Progression.TeamSize, s.team.Count);
            Assert.AreEqual(s.team.Count, s.team.Distinct().Count());
        }

        [Test]
        public void KaisLevelBoostNeedsSigilsAndLeavesHisRankAlone()
        {
            var s = Progression.NewSave();
            Assert.AreEqual("Not enough Surge Sigils", Progression.KaiBoostBlock(s));
            Tutorial.GrantRankUp(s, Pacing);
            Assert.IsNull(Progression.KaiBoostBlock(s));
            int points = s.kai.unspentPoints;
            int gained = Progression.KaiBoost(s);
            Assert.AreEqual(10, s.kai.level);
            Assert.AreEqual(9, gained);
            Assert.AreEqual("E", GameData.KaiRank(s.cleared));
            Assert.AreEqual(points + 9 * GameData.StatPointsPerLevel, s.kai.unspentPoints);
            Assert.AreEqual(0, s.sigils);
        }

        [Test]
        public void FreeAndTicketRecruitsCountTowardTheRecruitMission()
        {
            var prior = Missions.Clock;
            Missions.Clock = () => "2026-12-14";
            try
            {
                int recruit = System.Array.FindIndex(Missions.Dailies, d => d.kind == MissionKind.Recruit);
                Assert.GreaterOrEqual(recruit, 0);

                var s = Progression.NewSave();
                Tutorial.FreeSummon(s, Pacing, new Rng(3));
                Assert.IsTrue(Missions.DailyDone(s, recruit, "2026-12-14"), "the free pull counts");
                int before = s.missions.counts[recruit];
                Tutorial.FreeSummon(s, Pacing, new Rng(4)); // a resumed reveal gives and counts nothing
                Assert.AreEqual(before, s.missions.counts[recruit]);

                var t = Progression.NewSave();
                t.sTickets = 1;
                Progression.UseSTicket(t, new Rng(5));
                Assert.IsTrue(Missions.DailyDone(t, recruit, "2026-12-14"), "the S-rank ticket counts");
            }
            finally { Missions.Clock = prior; }
        }

        [Test]
        public void DaySevenGivesAnSRankTicketThatRecruitsAnSRankHunter()
        {
            var s = Progression.NewSave();
            for (int d = 0; d < LoginRewards.Days; d++) LoginRewards.Claim(s, "2026-12-" + (10 + d));
            Assert.AreEqual(1, s.sTickets);
            Assert.AreEqual(1, LoginRewards.Cycle[LoginRewards.Days - 1].sTickets);
            int pity = s.pity;
            var r = Progression.UseSTicket(s, new Rng(4));
            Assert.AreEqual(HunterRank.S, r.rank);
            Assert.IsNotNull(s.Hunter(r.hunterId));
            Assert.AreEqual(0, s.sTickets);
            Assert.AreEqual(pity, s.pity);
            Assert.Throws<RulesException>(() => Progression.UseSTicket(s, new Rng(4)));
        }

        [Test]
        public void EachEventLogsOnce()
        {
            var s = Progression.NewSave();
            Assert.IsTrue(Analytics.Boot(s, 100));
            Assert.IsFalse(Analytics.Boot(s, 200));
            Assert.IsTrue(Analytics.Log(s, "first_boot", 100));
            Assert.IsFalse(Analytics.Log(s, "first_boot", 150));
            Assert.IsTrue(Analytics.Log(s, "prologue_start", 112));
            Assert.AreEqual(12, s.analytics[1].seconds);
            Assert.AreEqual(2, s.analytics.Count);
        }
    }
}

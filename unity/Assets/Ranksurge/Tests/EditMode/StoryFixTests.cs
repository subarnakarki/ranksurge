using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The rules side of the story fixes (plans/2026-12-21-story-fixes.md, PR B).</summary>
    public class StoryFixTests
    {
        [Test]
        public void StoryStartBeginsWithKaiAndSeraOnly()
        {
            var s = Progression.NewSave(storyStart: true);
            Progression.Validate(s);
            CollectionAssert.AreEqual(new[] { "sera" }, s.hunters.Select(h => h.id).ToArray());
            CollectionAssert.AreEqual(new[] { "kai", "sera", "", "" }, s.team);
        }

        [Test]
        public void NaraeAndGunhoJoinWhenTheGoblinWarlordFalls()
        {
            var s = Progression.NewSave(storyStart: true);
            s.cleared = 3;
            var o = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(1));
            CollectionAssert.AreEquivalent(new[] { "mina", "doha" }, o.joined);
            Assert.IsNotNull(s.Hunter("mina"));
            Assert.IsNotNull(s.Hunter("doha"));
            CollectionAssert.AreEqual(new[] { "kai", "sera", "mina", "doha" }, s.team, "they fill the empty slots");
            Progression.Validate(s);

            var again = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(2));
            Assert.IsEmpty(again.joined, "they join once");
            Assert.AreEqual(1, s.hunters.Count(h => h.id == "mina"));
        }

        [Test]
        public void JoiningKeepsAFullTeamAndAnOwnedHunter()
        {
            var s = Progression.NewSave(storyStart: true);
            s.hunters.Add(new HunterProgress { id = "mina", level = 7 });
            s.hunters.Add(new HunterProgress { id = "aya" });
            s.hunters.Add(new HunterProgress { id = "yuna" });
            Progression.SetTeam(s, new[] { "kai", "sera", "aya", "yuna" });
            s.cleared = 3;
            var o = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(1));
            CollectionAssert.AreEqual(new[] { "doha" }, o.joined, "Narae was already owned");
            Assert.AreEqual(7, s.Hunter("mina").level, "an owned hunter is untouched");
            CollectionAssert.AreEqual(new[] { "kai", "sera", "aya", "yuna" }, s.team, "a full team is not changed");
        }

        [Test]
        public void TheVerticalSliceSaveStillStartsWithThree()
        {
            var s = Progression.NewSave();
            CollectionAssert.AreEqual(new[] { "kai", "sera", "mina", "doha" }, s.team);
            s.cleared = 3;
            Assert.IsEmpty(Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(1)).joined);
        }

        [Test]
        public void TheFirstBindAlwaysWorksAndLaterTriesRoll()
        {
            int failures = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var s = Progression.NewSave();
                s.cleared = 4;
                string boss = GameData.Districts[0].bossMonsterId;
                Assert.IsTrue(Progression.FirstBindTry(s, boss));
                Assert.IsTrue(Progression.BindEcho(s, 0, new Rng(seed)), "first try binds, seed " + seed);
                Assert.IsFalse(Progression.FirstBindTry(s, boss));

                // A later try (an escaped Echo from before this rule, say) still rolls.
                s.echoes.Clear();
                if (!Progression.BindEcho(s, 0, new Rng(seed * 7919))) failures++;
            }
            Assert.Greater(failures, 20, "later tries can fail");
            Assert.Less(failures, 120, "later tries succeed about 70% of the time");
        }

        [Test]
        public void RinPoisonsAndSukiCharms()
        {
            var rin = GameData.Hunters["rin"].skills[0];
            Assert.IsTrue(rin.statuses.Any(x => x.id == StatusId.Poison && x.chance > 0 && x.chance < 1));
            var suki = GameData.Hunters["suki"].skills[0];
            Assert.IsTrue(suki.statuses.Any(x => x.id == StatusId.Charm && x.chance > 0 && x.chance < 1));
            Assert.AreEqual(Affinity.Venom, GameData.TypeOf("rin"));
            Assert.AreEqual(Affinity.Charm, GameData.TypeOf("suki"));
        }

        [Test]
        public void EclipseWraithsAreUmbral()
        {
            Assert.AreEqual(Affinity.Umbral, GameData.TypeOf("wraith"));
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Radiant, GameData.TypeOf("wraith")), "Radiant hits the Hollow Sun's wraiths harder");
        }

        [Test]
        public void KaisBadgeFollowsHisCard()
        {
            Assert.AreEqual("E", GameData.KaiPortraitRank(12, 1), "level D but the Goblin Warlord still stands");
            Assert.AreEqual("D", GameData.KaiPortraitRank(12, 4));
            Assert.AreEqual("E", GameData.Hunters["kai"].RankLabel);
        }
    }
}

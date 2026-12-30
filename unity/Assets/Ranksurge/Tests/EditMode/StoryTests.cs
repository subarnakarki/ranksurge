using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    public class StoryTests
    {
        [Test]
        public void EveryDistrictHasAnOpeningAndAnEnding()
        {
            Assert.IsNotNull(Story.Get(Story.PrologueId));
            for (int d = 0; d < GameData.Districts.Length; d++)
            {
                var open = Story.Get(Story.OpeningId(d));
                var end = Story.Get(Story.EndingId(d));
                Assert.IsNotNull(open, GameData.Districts[d].id);
                Assert.IsNotNull(end, GameData.Districts[d].id);
                Assert.AreEqual(d, open.district);
                Assert.AreEqual(StoryKind.Ending, end.kind);
            }
            Assert.AreEqual(Story.All.Length, Story.All.Select(s => s.id).Distinct().Count(), "scene ids are unique");
        }

        [Test]
        public void EveryLineHasTextAndAKnownSpeaker()
        {
            foreach (var sc in Story.All)
                for (int i = 0; i < sc.lines.Length; i++)
                {
                    var l = sc.lines[i];
                    Assert.IsFalse(string.IsNullOrWhiteSpace(l.text), $"{sc.id} line {i}");
                    Assert.IsTrue(l.speaker.StartsWith("boss:") || Story.Speakers.ContainsKey(l.speaker), $"{sc.id} line {i}: {l.speaker}");
                    Assert.IsTrue(Story.ReadSeconds(l.text) >= 2);
                }
        }

        [Test]
        public void VoiceClipsHaveStableNames()
        {
            Assert.AreEqual("prologue-03", Story.VoiceKey(Story.PrologueId, 3));
            Assert.AreEqual(Story.OpeningId(0) + "-00", Story.VoiceKey(Story.OpeningId(0), 0));
        }

        [Test]
        public void SeenScenesAreSavedOnceAndUnlockForReplay()
        {
            var s = Progression.NewSave();
            var first = Story.Unlocked(s).Select(x => x.id).ToList();
            CollectionAssert.Contains(first, Story.PrologueId);
            CollectionAssert.Contains(first, Story.OpeningId(0));
            CollectionAssert.DoesNotContain(first, Story.EndingId(0));

            Story.MarkSeen(s, Story.PrologueId);
            Story.MarkSeen(s, Story.PrologueId);
            Assert.AreEqual(1, s.storySeen.Count);

            s.cleared = GameData.BreachesPerDistrict;
            CollectionAssert.Contains(Story.Unlocked(s).Select(x => x.id).ToList(), Story.EndingId(0));
        }

        /// <summary>
        /// A new player once went from the tutorial's team page straight into Old Market 1 and never saw chapter 1 open.
        /// Every button that starts a breach asks Story.BeforeFight (CutsceneScreen.ToFight), so this is the rule for all of them.
        /// </summary>
        [Test]
        public void ANewPlayerSeesEachOpeningOnceBeforeADistrictsFirstFight()
        {
            var s = Progression.NewSave(storyStart: true);
            while (Tutorial.Step(s) != TutorialStep.Stage1) Tutorial.Advance(s, Tutorial.Step(s));
            Assert.AreEqual(Story.OpeningId(0), Story.BeforeFight(s, 0, 0), "the tutorial's first breach");
            // Closed in the middle of the scene: it is not marked seen, so it plays again.
            Assert.AreEqual(Story.OpeningId(0), Story.BeforeFight(s, 0, 0));
            // Watched to the end or skipped.
            Story.MarkSeen(s, Story.OpeningId(0));
            Assert.IsNull(Story.BeforeFight(s, 0, 0), "once only, a lost fight goes straight back in");
            Assert.AreEqual(TutorialStep.Stage1, Tutorial.Step(s), "the scene does not move the guide on");

            for (int d = 1; d < GameData.Districts.Length; d++)
                Assert.AreEqual(Story.OpeningId(d), Story.BeforeFight(s, d, 0), GameData.Districts[d].id);
        }

        [Test]
        public void OnlyTheFirstBreachOnNormalHasAnOpening()
        {
            var s = Progression.NewSave(storyStart: true);
            for (int b = 1; b < GameData.BreachesPerDistrict; b++) Assert.IsNull(Story.BeforeFight(s, 0, b));
            Assert.IsNull(Story.BeforeFight(s, 0, 0, Difficulty.Medium));
            Assert.IsNull(Story.BeforeFight(s, 0, 0, Difficulty.Hard));
        }

        /// <summary>The lines Subarna approved (plans/2026-12-24-cutscene-scripts-v6.md, Chapter 2 in ...-29-cutscene-scripts-v7-draft.md), word for word and in order.</summary>
        [Test]
        public void TheApprovedScenesSayTheApprovedLines()
        {
            void Says(string id, params string[] lines) =>
                CollectionAssert.AreEqual(lines, Story.Get(id).lines.Select(l => Story.SpeakerOf(l).name + ": " + l.text).ToArray(), id);
            Says(Story.PrologueId,
                "Kai: Ten years ago, the sky broke. I was nine.",
                "Kai: We called it the Surge. Monsters came through the cracks.",
                "Kai: That's weird.",
                "Kai: Echoes. You can kill one. Nobody can keep one.",
                "Kai: Hunters are ranked from S down to E. I'm an E.",
                "Sera Vance: Most E-ranks run the first time a breach opens in front of them.",
                "Kai: Most. Not all.",
                "Sera Vance: What is that chain doing?",
                "Kai: No idea.",
                "Sera Vance: Then stay behind me, rookie. And try not to die.",
                "Kai: That was the night the market woke. And so did my chain.");
            Says(Story.OpeningId(0),
                "Sera Vance: Goblins don't share. So why is it all going into one pile?",
                "Kai: Because somebody bigger told them to.",
                "Kai: Then I'll talk to somebody bigger.");
            Says(Story.EndingId(0),
                "Goblin Warlord: Little hunter. Your bones will make a fine crown.",
                "Kai: Find another one.",
                "Goblin Warlord: Beaten... by an E-rank?",
                "Sera Vance: You... bound it? How did you--",
                "Narae Seol: Hold still. I'm Narae. I fix people.",
                "Gunho Pyo: Gunho. I stand in front of them.",
                "Sera Vance: The Lantern House has a bed free.",
                "Kai: Lead the way.");
            Says(Story.OpeningId(1),
                "Narae Seol: Sera keeps asking how you did it.",
                "Kai: So do I.",
                "Narae Seol: Where did you get that thing?",
                "Kai: Off the street. The day the sky broke.",
                "Narae Seol: They're keeping breach hounds on a leash.",
                "Kai: Who taught them that?",
                "Kai: Stay up here.",
                "Narae Seol: I'm your medic. I go where the bleeding is.");
            Says(Story.EndingId(1),
                "Moonfang Alpha: *a howl that shakes the cranes*",
                "Kai: You're not hunting. You're guarding.",
                "Narae Seol: Every one. The same black sun.",
                "Kai: Then we don't chase smugglers anymore. We chase that.",
                "Kai: Does it ever go out?",
                "Sera Vance: Not while I'm here.");
        }

        [Test]
        public void MigrateTidiesTheSeenList()
        {
            var s = Progression.NewSave();
            s.storySeen = null;
            Progression.Migrate(s);
            Assert.IsNotNull(s.storySeen);
            s.storySeen = new List<string> { "prologue", "", "prologue", null };
            Progression.Migrate(s);
            CollectionAssert.AreEqual(new[] { "prologue" }, s.storySeen);
        }
    }
}

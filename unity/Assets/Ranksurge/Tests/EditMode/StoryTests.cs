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

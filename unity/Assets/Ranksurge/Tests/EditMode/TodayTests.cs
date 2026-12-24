using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The Today screen's list (plans/2026-12-24-dark-screens-build.md, step 3).</summary>
    public class TodayTests
    {
        const string Day = "2026-12-24";
        const long Now = 1_800_000_000;

        static PlayerSave Save(params string[] bench)
        {
            var s = Progression.NewSave();
            s.cleared = 8; s.crystals = 0; s.gold = 0;
            foreach (var h in bench) if (s.Hunter(h) == null) s.hunters.Add(new HunterProgress { id = h, level = 10 });
            s.missions = new MissionState();
            // Goals already reached would hide what the day itself pays.
            for (int i = 0; i < Missions.Achievements.Length; i++) if (Missions.AchievementDone(s, i)) s.missions.achievementsClaimed |= 1L << i;
            return s;
        }

        static Chore One(PlayerSave s, ChoreKind k, long now = Now) => Today.List(s, Day, now).First(c => c.kind == k);

        [Test]
        public void ANewDayHasOnlyTheGiftReady()
        {
            var s = Save();
            Assert.AreEqual(1, Today.Ready(s, Day, Now));
            Assert.AreEqual(ChoreState.Ready, One(s, ChoreKind.Login).state);
            Assert.AreEqual("100 crystals", One(s, ChoreKind.Login).pays.Words);
        }

        [Test]
        public void CollectAllPaysExactlyWhatItSaysAndLeavesNothingReady()
        {
            var s = Save("yuna", "lio");
            Expeditions.Start(s, "yuna", 8, Now - 9 * 3600);
            Expeditions.Start(s, "lio", 4, Now - 3600);
            foreach (var d in Missions.Dailies) Missions.Track(s, d.kind, d.target, Day);
            // The gift, one trip, five missions and the chest.
            int ready = Today.Ready(s, Day, Now);
            Assert.AreEqual(2 + Missions.Dailies.Length + 1, ready);
            var promised = new Haul();
            foreach (var c in Today.List(s, Day, Now).Where(c => c.state == ChoreState.Ready)) promised.Add(c.pays);
            int books = s.skillBooks, stones = s.evolveStones, refills = s.energy.freeRefills;
            var got = new Haul();
            foreach (var (_, h) in Today.CollectAll(s, Day, Now)) got.Add(h);
            Assert.AreEqual(promised.Words, got.Words);
            Assert.AreEqual(got.crystals, s.crystals);
            Assert.AreEqual(got.gold, s.gold);
            Assert.AreEqual(got.books, s.skillBooks - books);
            Assert.AreEqual(got.stones, s.evolveStones - stones);
            Assert.AreEqual(got.refills, s.energy.freeRefills - refills);
            Assert.IsTrue(Expeditions.Away(s, "lio"), "the trip still out is left alone");
            Assert.AreEqual(0, Today.List(s, Day, Now).Count(c => c.state == ChoreState.Ready && c.kind != ChoreKind.Goals));
            Assert.AreEqual(ChoreState.Done, One(s, ChoreKind.Login).state);
            Assert.AreEqual(0, One(s, ChoreKind.Login).index, "still names the day that was taken");
        }

        [Test]
        public void TheSameTripsGoOutAgainButNotForSomeoneNowOnTheTeam()
        {
            var s = Save("yuna", "lio");
            var trips = new[] { ("yuna", 8), ("lio", 2) };
            s.team[s.team.IndexOf(s.team.First(k => k != "kai"))] = "lio";
            CollectionAssert.AreEqual(new[] { "yuna" }, Expeditions.SendAgain(s, trips, Now));
            Assert.AreEqual(8, Expeditions.TripOf(s, "yuna").hours);
            Assert.IsEmpty(Expeditions.SendAgain(s, trips, Now), "nobody goes twice");
        }

        [Test]
        public void TheChestAloneTakesTheFinishedMissionsWithIt()
        {
            var s = Save();
            foreach (var d in Missions.Dailies) Missions.Track(s, d.kind, d.target, Day);
            var got = Today.Collect(s, One(s, ChoreKind.Chest), Day, Now);
            Assert.AreEqual(Missions.ChestCrystals + Missions.Dailies.Sum(d => d.crystals), got.crystals);
            Assert.IsTrue(Missions.ChestClaimed(s, Day));
        }

        [Test]
        public void AMapNameMovesAsideForAnotherPin()
        {
            var pins = new[] { (300f, 500f), (560f, 500f) };
            var at = MapLabels.Place(pins, new[] { 120f, 120f }, new[] { 200f, 300f }, 1080);
            for (int i = 0; i < 2; i++) Assert.AreEqual(0, at[i].Shared(MapLabels.Pin(pins[1 - i].Item1, pins[1 - i].Item2, 120)), 0.01, "name " + i);
            Assert.AreEqual(0, at[0].Shared(at[1]), 0.01);
        }

        [Test]
        public void AMapNameStaysClearOfTheBars()
        {
            // Two pins close together at the bottom: the second name moves, but never down over the button.
            var pins = new[] { (300f, 500f), (560f, 500f) };
            foreach (var b in MapLabels.Place(pins, new[] { 120f, 120f }, new[] { 200f, 300f }, 1080, 440, 620))
            {
                Assert.GreaterOrEqual(b.bottom, 440 - 0.01f);
                Assert.LessOrEqual(b.top, 620 + 0.01f);
            }
        }
    }
}

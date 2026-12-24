using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Saves are never lost, clocks can't freeze or repeat rewards (plans/2026-12-23-save-safety-review.md, 1 to 6 and 12).</summary>
    public class SaveSafetyTests
    {
        const long T0 = 1_800_000_000;
        const string Mon = "2027-01-04", Tue = "2027-01-05", Wed = "2027-01-06";

        // A stand-in for the phone's storage. Saves are "ok:<cleared>:<version>"; anything else can't be read.
        Dictionary<string, string> _store;
        bool _writesFail;

        SaveVault Vault() => new SaveVault("k", k => _store.TryGetValue(k, out var v) ? v : "",
            (k, v) => { if (_writesFail) throw new Exception("disk full"); _store[k] = v; },
            text =>
            {
                var p = text.Split(':');
                if (p[0] != "ok") throw new Exception("bad text");
                var s = Progression.NewSave();
                s.cleared = int.Parse(p[1]); s.version = int.Parse(p[2]);
                return s;
            });

        static string Text(int cleared, int version = PlayerSave.Version) => $"ok:{cleared}:{version}";

        [SetUp] public void Fresh() { _store = new Dictionary<string, string>(); _writesFail = false; }

        [Test]
        public void ABadSaveNeverBecomesANewGameAndTheLastGoodOneIsOffered()
        {
            Assert.AreEqual(SaveState.None, Vault().Load(out _));
            _store["k"] = Text(20);
            Assert.AreEqual(SaveState.Loaded, Vault().Load(out var s));
            Assert.AreEqual(20, s.cleared);

            _store["k"] = "cut short";
            Assert.AreEqual(SaveState.Unreadable, Vault().Load(out s));
            Assert.IsNull(s);
            Assert.AreEqual("cut short", _store["k"], "the stored save is left alone");
            Assert.IsTrue(Vault().HasBroken);
            Assert.AreEqual(20, Vault().LastGood().cleared);
        }

        [Test]
        public void AKeptAsideCopyIsNeverOverwritten()
        {
            foreach (var bad in new[] { "one", "two", "two", "three", "four" }) { _store["k"] = bad; Vault().Load(out _); }
            Assert.AreEqual("one", _store["k.broken"]);
            CollectionAssert.AreEquivalent(new[] { "one", "two", "three" }, _store.Where(x => x.Key.Contains(".broken")).Select(x => x.Value).ToList());
            for (int i = 0; i < SaveVault.BrokenSlots; i++) Vault().ClearBroken(i);
            Assert.IsFalse(Vault().HasBroken);
        }

        [Test]
        public void RestoringOneDamagedSaveKeepsTheOthers()
        {
            foreach (var bad in new[] { "one", "two", "three" }) { _store["k"] = bad; Vault().Load(out _); }
            Assert.IsNull(Vault().ReadBroken(out int none));
            Assert.AreEqual(-1, none);
            _store["k.broken.2"] = Text(33); // an update can read this one
            Assert.AreEqual(33, Vault().ReadBroken(out int slot).cleared);
            Vault().ClearBroken(slot);
            Assert.IsNull(Vault().ReadBroken(out _));
            Assert.IsTrue(Vault().HasBroken);
            Assert.AreEqual("one", _store["k.broken"]);
            Assert.AreEqual("three", _store["k.broken.3"]);
        }

        [Test]
        public void TheGameKnowsWhenADamagedSaveCouldNotBeKeptAside()
        {
            foreach (var bad in new[] { "one", "two", "three", "three" })
            {
                _store["k"] = bad;
                var v = Vault(); v.Load(out _);
                Assert.IsTrue(v.Kept, bad);
            }
            _store["k"] = "four";
            var full = Vault(); full.Load(out _);
            Assert.IsFalse(full.Kept, "every slot is taken");
            _store.Clear(); _store["k"] = "five"; _writesFail = true;
            var stuck = Vault(); stuck.Load(out _);
            Assert.IsFalse(stuck.Kept, "the phone can't write");
        }

        [Test]
        public void ReturningGearDoesNotShareASlotWithWhatIsWornNow()
        {
            var s = Progression.NewSave();
            s.inventory.Clear();
            var worn = new GearItem { id = "now", slot = GearSlot.Weapon, equippedBy = "kai" };
            s.inventory.Add(worn);
            s.parked = new ParkedContent();
            s.parked.gear.Add(new GearItem { id = "back", slot = GearSlot.Weapon, equippedBy = "kai" });
            s.parked.gear.Add(new GearItem { id = "free", slot = GearSlot.Boots, equippedBy = "kai" });
            SaveParking.Sort(s);
            Assert.AreEqual("kai", worn.equippedBy);
            Assert.AreEqual("", s.inventory.Single(g => g.id == "back").equippedBy);
            Assert.AreEqual("kai", s.inventory.Single(g => g.id == "free").equippedBy, "an empty slot is worn again");
        }

        [Test]
        public void ANewerSaveAsksForAnUpdateAndIsLeftAlone()
        {
            _store["k"] = Text(20, PlayerSave.Version + 1);
            Assert.AreEqual(SaveState.TooNew, Vault().Load(out var s));
            Assert.IsNull(s);
            Assert.AreEqual(1, _store.Count);
            Assert.Throws<NewerSaveException>(() => Vault().Read(_store["k"]));
        }

        [Test]
        public void AGoodSaveLoadsEvenWhenNothingCanBeWritten()
        {
            _store["k"] = Text(20); _writesFail = true;
            Assert.AreEqual(SaveState.Loaded, Vault().Load(out var s));
            Assert.AreEqual(20, s.cleared);
            _store["k"] = "bad";
            Assert.AreEqual(SaveState.Unreadable, Vault().Load(out _), "and a bad one doesn't stop the start");
        }

        [Test]
        public void ACorrectedClockNeverFreezesAnExpedition()
        {
            var s = Progression.NewSave(); s.cleared = 8;
            var id = s.hunters[0].id; s.team = new List<string> { "kai", "", "", "" };
            Expeditions.Start(s, id, 8, T0 + 365L * 86400);
            var t = Expeditions.TripOf(s, id);
            Assert.AreEqual(8 * 3600, Expeditions.SecondsLeft(t, T0));
            Assert.AreEqual(3600, Expeditions.SecondsLeft(t, T0 + 7 * 3600));
            Assert.IsTrue(Expeditions.Done(t, T0 + 8 * 3600));
        }

        [Test]
        public void OnlyALaterDayIsANewDay()
        {
            Assert.IsTrue(CalendarDay.IsNew("", Mon));
            Assert.IsTrue(CalendarDay.IsNew(Mon, Tue));
            Assert.IsFalse(CalendarDay.IsNew(Mon, Mon));
            Assert.IsFalse(CalendarDay.IsNew(Wed, Tue));
            Assert.IsFalse(CalendarDay.IsNew(Wed, Mon));
            Assert.IsTrue(CalendarDay.IsNew("2028-01-04", Mon), "a clock that was far ahead doesn't lock the player out");
        }

        [Test]
        public void SwitchingBetweenTwoDatesPaysEachRewardOnce()
        {
            var s = Progression.NewSave(crystals: 0);
            int claims = 0;
            for (int i = 0; i < 70; i++)
            {
                var day = i % 2 == 0 ? Mon : Tue;
                if (LoginRewards.CanClaim(s, day)) { LoginRewards.Claim(s, day); claims++; }
                Missions.Track(s, MissionKind.BossWin, 1, day);
                if (Missions.DailyDone(s, 1, day) && !Missions.DailyClaimed(s, 1, day)) Missions.ClaimDaily(s, 1, day);
                Ladder.State(s, day).tickets = 0;
            }
            Assert.AreEqual(2, claims);
            Assert.AreEqual(LoginRewards.Cycle[0].crystals + 2 * Missions.Dailies[1].crystals, s.crystals);
            Assert.AreEqual(0, Ladder.State(s, Mon).tickets);
        }

        [Test]
        public void FinishedMissionsArePaidWhenTheDayChangesAndShownOnce()
        {
            var s = Progression.NewSave(crystals: 0);
            Missions.Track(s, MissionKind.BossWin, 1, Mon);
            Missions.Track(s, MissionKind.Win, 4, Mon);
            Missions.Track(s, MissionKind.Win, 1, Tue);
            Assert.AreEqual(Missions.Dailies[1].crystals, s.crystals);
            Assert.AreEqual(0, s.gold, "an unfinished mission pays nothing");
            Assert.AreEqual((Missions.Dailies[1].crystals, 0, 0), Missions.TakeLate(s, Tue));
            Assert.AreEqual((0, 0, 0), Missions.TakeLate(s, Tue));
        }

        [Test]
        public void AFullDayLeftUnclaimedPaysTheChestTooAndNothingTwice()
        {
            var s = Progression.NewSave(crystals: 0);
            for (int i = 0; i < Missions.Dailies.Length; i++) Missions.Track(s, Missions.Dailies[i].kind, Missions.Dailies[i].target, Mon);
            Missions.ClaimDaily(s, 1, Mon);
            int refills = s.energy.freeRefills;
            Missions.Claimable(s, Tue); Missions.Claimable(s, Wed);
            Assert.AreEqual(Missions.Dailies.Sum(d => d.crystals) + Missions.ChestCrystals, s.crystals);
            Assert.AreEqual(Missions.Dailies.Sum(d => d.gold), s.gold);
            Assert.AreEqual(refills + 1, s.energy.freeRefills);
        }

        [Test]
        public void ClaimAllPaysTheSameAsOneByOne()
        {
            var s = Progression.NewSave(crystals: 0);
            for (int i = 0; i < Missions.Dailies.Length; i++) Missions.Track(s, Missions.Dailies[i].kind, Missions.Dailies[i].target, Mon);
            Missions.ClaimDaily(s, 0, Mon);
            var paid = Missions.ClaimAllDaily(s, Mon);
            Assert.AreEqual(Missions.Dailies.Skip(1).Sum(d => d.crystals) + Missions.ChestCrystals, paid.crystals);
            Assert.AreEqual(1, paid.refills);
            Assert.AreEqual((0, 0, 0), Missions.ClaimAllDaily(s, Mon));
            Assert.AreEqual(0, Missions.Claimable(s, Mon) - Enumerable.Range(0, Missions.Achievements.Length).Count(i => Missions.AchievementDone(s, i) && !Missions.AchievementClaimed(s, i)));
            Missions.ClaimAllAchievements(s);
            Assert.AreEqual(0, Missions.Claimable(s, Mon));
        }

        [Test]
        public void ABossBeatenWithoutABindTryIsBoundLater()
        {
            var s = Progression.NewSave(); s.cleared = 8;
            Assert.AreEqual(new[] { 0, 1 }, Progression.BindMissed(s, new Rng(1)).ToArray());
            Assert.AreEqual(2, s.echoes.Count);
            Assert.AreEqual(0, Progression.BindMissed(s, new Rng(1)).Count);
            var tried = Progression.NewSave(); tried.cleared = 4; tried.bindTried.Add(GameData.Districts[0].bossMonsterId);
            Assert.AreEqual(0, Progression.BindMissed(tried, new Rng(1)).Count, "a try the player already used isn't given back");
        }

        [Test]
        public void UnknownContentIsKeptAndComesBack()
        {
            var s = Progression.NewSave();
            s.hunters.Add(new HunterProgress { id = "future", level = 40, stars = 6 });
            s.echoes.Add(new EchoProgress { id = "futureboss", level = 30 });
            s.skins.Add("future-skin");
            s.inventory.Add(new GearItem { id = "r", slot = GearSlot.Relic, rarity = 3, relic = "future-relic", equippedBy = "kai" });
            s.inventory.Add(new GearItem { id = "w", slot = GearSlot.Weapon, rarity = 1, equippedBy = "future" });
            Progression.Migrate(s); Progression.Validate(s);
            Assert.IsNull(s.Hunter("future"));
            Assert.AreEqual(40, s.parked.hunters.Single().level);
            Assert.AreEqual("futureboss", s.parked.echoes.Single().id);
            Assert.AreEqual("future-skin", s.parked.skins.Single());
            Assert.AreEqual("future-relic", s.parked.gear.Single().relic);
            Assert.AreEqual("", s.inventory.Single(g => g.id == "w").equippedBy, "gear on a unit that is gone is free again");
            Progression.Migrate(s);
            Assert.AreEqual(1, s.parked.hunters.Count, "nothing doubles");

            // An update that knows the hunter: here, under a new name.
            var known = GameData.Hunters.Keys.First(k => k != "kai" && s.Hunter(k) == null);
            SaveParking.Renamed["hunter:future"] = known;
            try { Progression.Migrate(s); } finally { SaveParking.Renamed.Remove("hunter:future"); }
            Assert.AreEqual(40, s.Hunter(known).level);
            Assert.AreEqual(0, s.parked.hunters.Count);
        }

        /// <summary>Every id players can have on a save. A released id may only go away with a line in SaveParking.Renamed.
        /// Add new ids here when they ship; never take one out.</summary>
        [Test]
        public void ReleasedIdsStayKnown()
        {
            void Check(string kind, string ids, Func<string, bool> known)
            {
                foreach (var id in ids.Split(' '))
                    Assert.IsTrue(known(SaveParking.Now(kind, id)), $"{kind} {id} is gone without a rename");
            }
            Check("hunter", "amara anselm anton aya bao brigid brix calla coralie corvin dex diego doha eira estelle ezra haru hollis ines isolde jax jola juno kai kiri kofi lio liv lucien mags malik mina mirelle nadia nikolai noelle odette oren pip rin rowan sera silas suki tamsin tavita teo toma wren yuna", GameData.Hunters.ContainsKey);
            Check("monster", "anchorback ant breachmaw broodling demon dockfang drake emberwing goblin golem lurker orc orrery rivetling serpent shardling stallskulk strongbox whelp wolf wraith", GameData.Monsters.ContainsKey);
            Check("relic", "idol lantern mark seal", x => Relics.Get(x) != null);
            Check("set", "blood brawler eclipse flare lantern mender oath rail rift storm sunless tide tunnel warden", x => GearSets.Get(x) != null);
            Check("duo", "aegis horns lanterns oath", x => Resonance.Get(x) != null);
            Check("skin", "kai.lantern", x => Skins.Get(x) != null);
        }
    }
}

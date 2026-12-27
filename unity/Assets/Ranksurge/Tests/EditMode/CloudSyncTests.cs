using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Two pretend phones against a pretend cloud: every fault measured in plans/2026-12-23-save-safety-review.md,
    /// 7 to 10, and the rules of plans/2026-12-26-cloud-saves.md.</summary>
    public class CloudSyncTests
    {
#if UNITY_5_3_OR_NEWER
        static string ToJson(PlayerSave s) => UnityEngine.JsonUtility.ToJson(s);
        static PlayerSave Parse(string t) => UnityEngine.JsonUtility.FromJson<PlayerSave>(t);
#else
        static readonly System.Text.Json.JsonSerializerOptions Fields = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        static string ToJson(PlayerSave s) => System.Text.Json.JsonSerializer.Serialize(s, Fields);
        static PlayerSave Parse(string t) => System.Text.Json.JsonSerializer.Deserialize<PlayerSave>(t, Fields);
#endif

        /// <summary>One account per name, with write locks like the real service.</summary>
        sealed class Cloud
        {
            public readonly Dictionary<string, CloudCopy> Copies = new Dictionary<string, CloudCopy>();
            public int Uploads;
            int _locks;
            public string Write(string account, string json, string writeLock)
            {
                Copies.TryGetValue(account, out var have);
                if ((have?.writeLock ?? "") != (writeLock ?? "")) throw new CloudConflictException();
                Uploads++;
                Copies[account] = new CloudCopy { json = json, writeLock = "L" + ++_locks };
                return Copies[account].writeLock;
            }
        }

        sealed class Phone : ICloudHost, ICloudSaveBackend
        {
            readonly Cloud _cloud;
            readonly Dictionary<string, string> _disk = new Dictionary<string, string>();
            readonly SaveVault _vault;
            public readonly SaveKeeper Keeper;
            public CloudEngine Engine;
            public string Account = "p1", Stored;
            public bool Online = true, LoseReplies, Fighting, DiskFull;
            /// <summary>When set, uploads arrive but their replies wait for it.</summary>
            public TaskCompletionSource<bool> Hold;
            public Action KeepCloud, KeepLocal, UseHere, New;
            public int Questions, Swaps;

            public Phone(Cloud cloud, PlayerSave save = null)
            {
                _cloud = cloud;
                Save = save ?? Progression.NewSave();
                _vault = new SaveVault("k", k => "", (k, v) => { }, Parse);
                Keeper = new SaveKeeper("k", k => _disk.TryGetValue(k, out var v) ? v : "",
                    (k, v) => { if (DiskFull) throw new Exception("disk full"); _disk[k] = v; });
                Stored = ToJson(Save);
                Engine = new CloudEngine(this, this);
            }

            /// <summary>The game was closed: what is on the phone is read again.</summary>
            public Phone Restart()
            {
                Save = Read(Stored); CloseQuestion();
                Engine = new CloudEngine(this, this);
                Engine.Check();
                return this;
            }
            public void CloseQuestion() { KeepCloud = KeepLocal = UseHere = New = null; }
            public void Play(int cleared, int crystals)
            {
                Save.cleared = cleared; Save.crystals = crystals;
                Stored = ToJson(Save);
                Engine.MarkDirty();
            }
            public void Wait(float seconds) { Clock += seconds; NowMs += (long)(seconds * 1000); Engine.Tick(); }
            public List<PlayerSave> Kept => Keeper.All(NowMs).Select(k => Read(k.json)).ToList();

            public PlayerSave Save { get; set; }
            public float Clock { get; private set; } = 100;
            public long NowMs { get; private set; } = 1_800_000_000_000;
            public CloudSwitch Switch { get; set; }
            public bool Guest => true;
            /// <summary>How far a delete gets before the connection breaks: 0 all the way, 1 the save only, 2 all of it but no reply.</summary>
            public int DeleteBreaks;
            public async Task Delete()
            {
                Net(); await Task.CompletedTask;
                _cloud.Copies.Remove(Account);
                if (DeleteBreaks == 1) throw new Exception("Lost after the save");
                if (!Account.EndsWith("-new")) Account += "-new";
                if (DeleteBreaks == 2) throw new Exception("Reply lost");
            }
            public string DeviceId { get; } = Guid.NewGuid().ToString("N");
            string ICloudHost.ToJson(PlayerSave s) => ToJson(s);
            public PlayerSave Read(string json) => _vault.Read(json);
            public void Store(PlayerSave s) { if (DiskFull) throw new Exception("disk full"); Stored = ToJson(s); }
            public void Keep(string json, bool chosen) => Keeper.Keep(json, NowMs, chosen);
            public bool CanInterrupt => !Fighting;
            public bool Asking => KeepCloud != null || UseHere != null;
            public void AskWhich(PlayerSave local, PlayerSave cloud, Action keepCloud, Action keepLocal)
            {
                Questions++;
                KeepCloud = () => { CloseQuestion(); keepCloud(); }; KeepLocal = () => { CloseQuestion(); keepLocal(); };
            }
            public void AskAccount(PlayerSave local, Action useHere, Action startNew)
            {
                Questions++;
                UseHere = () => { CloseQuestion(); useHere(); }; New = () => { CloseQuestion(); startNew(); };
            }
            public void Swap(PlayerSave next) { Swaps++; Save = next; Store(next); }
            public void StartNew() { var old = Save.meta; Save = Progression.NewSave(); SaveSync.Inherit(Save, old); Store(Save); }
            public void Log(string message) { }
            public int Changes;
            public void StatusChanged() => Changes++;

            public string Name => "test";
            public bool Available => true;
            void Net() { if (!Online) throw new Exception("No connection"); }
            public async Task<string> SignIn() { Net(); await Task.CompletedTask; return Account; }
            public async Task<CloudCopy> Load() { Net(); await Task.CompletedTask; return _cloud.Copies.TryGetValue(Account, out var c) ? c : null; }
            async Task<string> ICloudSaveBackend.Save(string json, string writeLock)
            {
                Net();
                var l = _cloud.Write(Account, json, writeLock);
                if (Hold != null) await Hold.Task;
                if (LoseReplies) throw new Exception("Reply lost");
                return l;
            }
        }

        Cloud _cloud;
        SynchronizationContext _context;

        // Without a context every continuation runs at once, so the tests need no waiting.
        [SetUp] public void Fresh() { _cloud = new Cloud(); _context = SynchronizationContext.Current; SynchronizationContext.SetSynchronizationContext(null); }
        [TearDown] public void Back() => SynchronizationContext.SetSynchronizationContext(_context);

        static PlayerSave Played(int cleared, int crystals = 1000)
        {
            var s = Progression.NewSave();
            s.cleared = cleared; s.crystals = crystals;
            return s;
        }

        PlayerSave InCloud(string account = "p1") => Parse(_cloud.Copies[account].json);

        /// <summary>Two phones in step at 4 breaches and 1,000 crystals.</summary>
        (Phone a, Phone b) Pair()
        {
            var a = new Phone(_cloud, Played(4)); a.Engine.Check();
            var b = new Phone(_cloud); b.Engine.Check();
            Assert.AreEqual(4, b.Save.cleared, "a new phone gets the game back");
            Assert.AreEqual(CloudState.Synced, a.Engine.Status);
            Assert.AreEqual(CloudState.Synced, b.Engine.Status);
            Assert.AreEqual(0, a.Questions + b.Questions);
            return (a, b);
        }

        [Test]
        public void APhoneLeftOpenNeverOverwritesTheOther()
        {
            var (a, b) = Pair();
            b.Play(12, 3000); b.Wait(9);
            Assert.AreEqual(12, InCloud().cleared);
            a.Play(4, 990); a.Wait(9);
            Assert.AreEqual(12, InCloud().cleared, "the upload was refused");
            Assert.AreEqual(1, a.Questions);
            a.KeepCloud();
            Assert.AreEqual(12, a.Save.cleared);
            Assert.AreEqual(990, a.Kept.Single().crystals, "the copy that lost is kept");
        }

        [Test]
        public void KeepingThisPhoneKeepsTheCloudCopyAsideAndTheOtherPhoneFollows()
        {
            var (a, b) = Pair();
            b.Play(12, 3000); b.Wait(9);
            a.Play(5, 990); a.Wait(9);
            a.KeepLocal();
            Assert.AreEqual(5, InCloud().cleared);
            Assert.AreEqual(12, a.Kept.Single().cleared);
            b.Restart();
            Assert.AreEqual(5, b.Save.cleared, "b had nothing new, so it follows");
            Assert.AreEqual(12, b.Kept.Single().cleared, "and still keeps its own");
            Assert.AreEqual(0, b.Questions);
        }

        [Test]
        public void ComingBackToTheFrontPicksUpTheOtherPhone()
        {
            var (a, b) = Pair();
            b.Play(8, 2000); b.Wait(9);
            a.Engine.Resume();
            Assert.AreEqual(4, a.Save.cleared, "just checked: not again at once");
            a.Wait(60); a.Engine.Resume();
            Assert.AreEqual(8, a.Save.cleared);
        }

        [Test]
        public void ALostReplyIsNotSomeoneElsesProgress()
        {
            var (a, _) = Pair();
            a.LoseReplies = true;
            a.Play(6, 1500); a.Engine.Flush();
            Assert.AreEqual(6, InCloud().cleared);
            Assert.AreEqual(CloudState.Offline, a.Engine.Status);
            a.LoseReplies = false;
            a.Restart();
            Assert.AreEqual(CloudState.Synced, a.Engine.Status);
            a.LoseReplies = true; a.Play(7, 1500); a.Engine.Flush();
            a.LoseReplies = false; a.Play(8, 1600); a.Restart();
            Assert.AreEqual(8, InCloud().cleared, "played on after the lost reply: goes up");
            Assert.AreEqual(0, a.Questions);
        }

        [Test]
        public void OpeningTheGameIsNotProgress()
        {
            var (a, b) = Pair();
            b.Play(9, 2000); b.Wait(9);
            a.Online = false; a.Restart();
            Energy.Tick(a.Save, 1_900_000_000); a.Save.ladder.day = "2027-01-05"; a.Save.missions.day = "2027-01-05"; a.Save.tipsSeen.Add("x");
            a.Stored = ToJson(a.Save); a.Engine.MarkDirty();
            a.Online = true; a.Wait(61);
            Assert.AreEqual(9, a.Save.cleared);
            Assert.AreEqual(0, a.Questions);
            int before = _cloud.Uploads;
            a.Save.energy.amount = 1; a.Engine.MarkDirty(); a.Wait(9);
            Assert.AreEqual(before, _cloud.Uploads, "timers alone are not uploaded");
        }

        [Test]
        public void AnotherAccountAlwaysAsks()
        {
            var a = new Phone(_cloud, Played(20)); a.Engine.Check();
            var other = new Phone(_cloud, Played(1)) { Account = "p2" }; other.Engine.Check();

            a.Play(21, 1000); a.Account = "p2"; a.Restart();
            Assert.AreEqual(1, a.Questions, "p2 has a game of its own");
            a.KeepCloud();
            Assert.AreEqual(1, a.Save.cleared);
            Assert.AreEqual(21, a.Kept.Single().cleared);

            var c = new Phone(_cloud, Played(7)) { Account = "p3" }; c.Engine.Check();
            c.Account = "p4"; c.Restart();
            Assert.IsFalse(_cloud.Copies.ContainsKey("p4"), "never copied into an empty account without a yes");
            c.New();
            Assert.AreEqual(0, c.Save.cleared);
            Assert.AreEqual(7, c.Kept.Single().cleared);
            Assert.AreEqual(0, InCloud("p4").cleared);
            Assert.AreEqual(7, InCloud("p3").cleared);

            var d = new Phone(_cloud, Played(7)) { Account = "p5" }; d.Engine.Check();
            d.Account = "p6"; d.Restart(); d.UseHere();
            Assert.AreEqual(7, InCloud("p6").cleared);
            d.Restart();
            Assert.AreEqual(1, d.Questions, "asked once");
        }

        [Test]
        public void ANeverSyncedPhoneAsksInsteadOfReplacingRiches()
        {
            var rich = new Phone(_cloud, Played(3, 50000)); rich.Engine.Check();
            var old = new Phone(_cloud, Played(4)); old.Engine.Check();
            Assert.AreEqual(1, old.Questions);
            Assert.AreEqual(50000, InCloud().crystals);
            StringAssert.Contains("50,000 crystals", SaveSync.DescribeOwned(InCloud()));
        }

        [Test]
        public void AQuestionThatWentAwayIsAskedAgain()
        {
            var (a, b) = Pair();
            b.Play(12, 3000); b.Wait(9);
            a.Fighting = true; a.Play(5, 1); a.Wait(9);
            Assert.AreEqual(0, a.Questions, "never in a fight");
            Assert.AreEqual(CloudState.Waiting, a.Engine.Status);
            a.Fighting = false; a.Engine.Visit();
            Assert.AreEqual(1, a.Questions);
            a.Engine.Visit(); a.Wait(60); a.Engine.Resume();
            Assert.AreEqual(1, a.Questions, "not twice while it is open");
            var stale = a.KeepCloud;
            a.CloseQuestion(); a.Engine.Visit();
            Assert.AreEqual(2, a.Questions);
            stale();
            Assert.AreEqual(0, a.Swaps, "the old question no longer counts");
        }

        [Test]
        public void ACloudSaveIsNeverSwappedInDuringAFight()
        {
            var (a, b) = Pair();
            b.Play(8, 2000); b.Wait(9);
            a.Fighting = true; a.Wait(60); a.Engine.Resume();
            Assert.AreEqual(4, a.Save.cleared);
            a.Fighting = false; a.Engine.Visit();
            Assert.AreEqual(8, a.Save.cleared);
        }

        [Test]
        public void NewerAndUnreadableCloudCopiesAreLeftAlone()
        {
            var a = new Phone(_cloud, Played(4));
            var newer = Played(30); newer.version = PlayerSave.Version + 1;
            _cloud.Write("p1", ToJson(newer), null);
            a.Engine.Check();
            Assert.AreEqual(CloudState.UpdateNeeded, a.Engine.Status);
            a.Play(5, 1); a.Wait(200);
            Assert.AreEqual(30, InCloud().cleared);

            var c = new Phone(_cloud, Played(4)) { Account = "p9" };
            _cloud.Write("p9", "garbage", null);
            c.Engine.Check(); c.Play(5, 1); c.Wait(200);
            Assert.AreEqual(CloudState.Unreadable, c.Engine.Status);
            Assert.AreEqual("garbage", _cloud.Copies["p9"].json);
            c.Engine.ReplaceUnreadable();
            Assert.AreEqual(5, InCloud("p9").cleared);
            Assert.AreEqual("garbage", c.Keeper.All(c.NowMs).Single().json);
        }

        [Test]
        public void PlayingOnDuringAnUploadGoesUpNext()
        {
            var (a, _) = Pair();
            a.Hold = new TaskCompletionSource<bool>();
            a.Play(6, 1); a.Wait(9);
            Assert.AreEqual(CloudState.Saving, a.Engine.Status);
            a.Play(7, 1);
            var hold = a.Hold; a.Hold = null; hold.SetResult(true);
            Assert.AreEqual(6, InCloud().cleared);
            a.Wait(20);
            Assert.AreEqual(7, InCloud().cleared);

            // A new game started while an upload is on its way still replaces the cloud copy.
            a.Hold = new TaskCompletionSource<bool>();
            a.Play(8, 1); a.Wait(9);
            a.StartNew(); a.Engine.MarkDirty();
            hold = a.Hold; a.Hold = null; hold.SetResult(true);
            a.Wait(20);
            Assert.AreEqual(0, InCloud().cleared);
            Assert.AreEqual(0, a.Questions);
        }

        [Test]
        public void AFullPhoneReplacesNothing()
        {
            var (a, b) = Pair();
            b.Play(12, 3000); b.Wait(9);
            a.Play(5, 1); a.Wait(9);
            a.DiskFull = true; a.KeepCloud();
            Assert.AreEqual(5, a.Save.cleared);
            Assert.AreEqual(12, InCloud().cleared);
        }

        [Test]
        public void OfflinePlayCatchesUp()
        {
            var a = new Phone(_cloud, Played(4)) { Online = false };
            a.Engine.Check(); a.Play(6, 1); a.Wait(30);
            Assert.AreEqual(CloudState.Offline, a.Engine.Status);
            a.Online = true; a.Wait(31);
            Assert.AreEqual(6, InCloud().cleared);
        }

        [Test]
        public void KeptSavesLastThirtyDaysAndChosenOnesOutliveTheRest()
        {
            var disk = new Dictionary<string, string>();
            var k = new SaveKeeper("k", x => disk.TryGetValue(x, out var v) ? v : "", (x, v) => disk[x] = v);
            const long day = 24L * 3600 * 1000, t = 1_800_000_000_000;
            k.Keep("a|1", t, true); k.Keep("b", t + 1, false); k.Keep("c", t + 2, false);
            CollectionAssert.AreEqual(new[] { "c", "a|1" }, k.All(t + 3).Select(x => x.json).ToList(), "one unasked copy at a time");
            for (int i = 0; i < 4; i++) k.Keep("d" + i, t + 10 + i, true);
            CollectionAssert.AreEqual(new[] { "d3", "d2", "d1", "d0", "c", "a|1" }, k.All(t + 20).Select(x => x.json).ToList());
            k.Keep("now", t + 30, true, k.All(t + 20)[1].slot);
            k.Clear(SaveKeeper.AutoSlot);
            CollectionAssert.AreEqual(new[] { "now", "d3", "d1", "d0", "a|1" }, k.All(t + 40).Select(x => x.json).ToList());
            Assert.AreEqual(0, k.All(t + 31 * day).Count);
            Assert.AreEqual(5, k.All(t + 40).Count, "a wrong date only hides them");
            k.Keep("auto", t + 50, false); k.Keep("now", t + 60, true);
            Assert.AreEqual(6, k.All(t + 60).Count, "unasked copies and repeats push nothing out");
            var first = k.All(t + 60).First(x => x.json == "a|1");
            Assert.IsTrue(k.Holds(first));
            for (int i = 0; i < 6; i++) k.Keep("e" + i, t + 70 + i, true);
            Assert.AreEqual(SaveKeeper.Slots, k.All(t + 80).Count);
            Assert.IsFalse(k.Holds(first), "the oldest gave way, and a list on screen can tell");
        }

        [Test]
        public void SyncedAlwaysMeansTheCloudHasIt()
        {
            var a = new Phone(_cloud, Played(20)); a.Engine.Check();
            _cloud.Copies.Clear(); a.Restart();
            Assert.AreEqual(20, InCloud().cleared, "the cloud copy was gone: it goes up again");

            _cloud.Copies["p1"] = new CloudCopy { json = "garbage", writeLock = "x" };
            a.Restart(); a.Engine.ReplaceUnreadable();
            Assert.AreEqual(20, InCloud().cleared);

            var c = new Phone(_cloud) { Account = "p7" }; c.Engine.Check();
            c.Account = "p8"; c.Restart();
            Assert.AreEqual(0, InCloud("p8").cleared);
            c.Online = false; c.Play(3, 1); c.Online = true; c.Restart();
            Assert.AreEqual(0, c.Questions, "already this account's game");
        }

        [Test]
        public void ALostReplyIsKnownEvenAfterTheOtherPhonePlayedOn()
        {
            var (a, b) = Pair();
            a.LoseReplies = true; a.Play(6, 1500); a.Engine.Flush(); a.LoseReplies = false;
            b.Restart();
            for (int i = 7; i < 60; i++) { b.Play(i, 1500 + i); b.Wait(9); }
            a.Restart();
            Assert.AreEqual(0, a.Questions);
            Assert.AreEqual(59, a.Save.cleared);
        }

        [Test]
        public void RichesWithoutAFightAreProgress()
        {
            var tester = new Phone(_cloud, Played(0, 100000)); tester.Engine.Check();
            var other = new Phone(_cloud, Played(1, 50)); other.Engine.Check();
            Assert.AreEqual(1, other.Questions);
            Assert.AreEqual(100000, InCloud().crystals);
            Assert.IsFalse(SaveSync.HasProgress(Progression.NewSave()));
            Assert.IsFalse(SaveSync.HasProgress(Progression.NewSave(storyStart: true)));
        }

        [Test]
        public void StartingOverOnOnePhoneLeavesTheOldGameOnTheOther()
        {
            var a = new Phone(_cloud, Played(20)); a.Engine.Check();
            var b = new Phone(_cloud); b.Engine.Check();
            b.StartNew(); b.Engine.MarkDirty(); b.Wait(9);
            a.Restart();
            for (int i = 1; i < 4; i++) { b.Play(i, 2000 + i); b.Wait(9); a.Restart(); }
            Assert.AreEqual(3, a.Save.cleared);
            Assert.IsTrue(a.Kept.Any(s => s.cleared == 20), "not pushed out by the copies that followed");
            var old = Played(0); old.installedAt = 5; var anew = Played(0, 10); anew.installedAt = 9;
            Assert.IsFalse(SaveSync.Overtaken(old, anew, "x"), "a new game, even with the same counters");
            anew.installedAt = 5; Assert.IsTrue(SaveSync.Overtaken(old, anew, "x"));
        }

        [Test]
        public void TwoFirstUploadsThatCrossLoseNothing()
        {
            var a = new Phone(_cloud, Played(5)); a.Engine.Check();
            _cloud.Copies.Clear(); // what the service does when both saw an empty account
            var b = new Phone(_cloud, Played(6)); b.Engine.Check();
            a.Restart();
            b.Play(7, 1); b.Wait(9); a.Restart(); b.Play(8, 1); b.Wait(9); a.Restart();
            Assert.IsTrue(a.Kept.Any(s => s.cleared == 5));
        }

        [Test]
        public void DeletingCloudDataStaysDeletedUntilTurnedOnAgain()
        {
            var a = new Phone(_cloud, Played(9)); a.Engine.Check();
            a.Online = false;
            Assert.IsFalse(a.Engine.DeleteCloud().Result, "offline: not done, and it says so");
            Assert.IsTrue(_cloud.Copies.ContainsKey("p1"));

            a.Online = true; a.Wait(61);
            Assert.AreEqual(0, _cloud.Copies.Count);
            Assert.AreEqual(CloudState.Off, a.Engine.Status);
            a.Play(10, 1); a.Wait(200); a.Engine.Resume(); a.Restart(); a.Play(11, 1); a.Wait(200);
            Assert.AreEqual(0, _cloud.Copies.Count, "nothing goes up by itself");
            Assert.AreEqual(11, a.Save.cleared, "the game on the phone stays");

            a.Engine.TurnOn();
            Assert.AreEqual(11, InCloud("p1-new").cleared);
            Assert.AreEqual(0, a.Questions, "its old account is forgotten");
        }

        [TestCase(1)] [TestCase(2)]
        public void AnInterruptedDeleteIsFinishedAndNeverUndone(int breaks)
        {
            foreach (bool closed in new[] { false, true })
            {
                _cloud = new Cloud();
                var a = new Phone(_cloud, Played(9)); a.Engine.Check();
                a.DeleteBreaks = breaks;
                Assert.IsFalse(a.Engine.DeleteCloud().Result);
                a.Play(10, 1); a.Engine.Flush(); a.Wait(61);
                if (closed) a.Restart();
                Assert.AreEqual(CloudSwitch.Deleting, a.Switch);
                Assert.AreEqual(0, _cloud.Copies.Count, "still wanted gone");
                a.DeleteBreaks = 0; a.Wait(61);
                Assert.AreEqual(CloudSwitch.Off, a.Switch);
                a.Wait(200); a.Restart();
                Assert.AreEqual(0, _cloud.Copies.Count);
                Assert.AreEqual(0, a.Questions);
                Assert.AreEqual(10, a.Save.cleared);
            }
        }

        [Test]
        public void ADeleteIsNotFinishedUntilThePhoneForgotTheAccount()
        {
            var a = new Phone(_cloud, Played(9)); a.Engine.Check();
            a.DiskFull = true;
            Assert.IsFalse(a.Engine.DeleteCloud().Result);
            Assert.AreEqual(CloudSwitch.Deleting, a.Switch);
            a.DiskFull = false; a.Restart();
            Assert.AreEqual(CloudSwitch.Off, a.Switch);
            a.Restart(); a.Engine.TurnOn();
            Assert.AreEqual(0, a.Questions);
            Assert.AreEqual(CloudState.Synced, a.Engine.Status);
        }

        [Test]
        public void DeleteDuringAnUploadWaitsForItAndThenDeletes()
        {
            var a = new Phone(_cloud, Played(9)); a.Engine.Check();
            a.Hold = new TaskCompletionSource<bool>();
            a.Play(10, 1); a.Wait(9);
            Assert.AreEqual(CloudState.Saving, a.Engine.Status);
            int before = a.Changes;
            a.Engine.DeleteCloud();
            Assert.AreEqual(CloudSwitch.Deleting, a.Switch);
            Assert.Greater(a.Changes, before, "Settings hears of it at once");
            a.Hold.SetResult(true); a.Hold = null;
            Assert.AreEqual(CloudSwitch.Off, a.Switch);
            Assert.AreEqual(0, _cloud.Copies.Count);
            Assert.AreEqual(CloudState.Off, a.Engine.Status);
        }

        [Test]
        public void EverySingleSaveFieldCountsAsProgressUnlessListed()
        {
            string Print(PlayerSave s) => SaveSync.Print(Parse(ToJson(s)), ToJson);
            var ignored = new[] { "version", "meta", "daily", "analytics", "installedAt", "guideSeen", "tipsSeen", "unseen" };
            var plain = Print(Progression.NewSave());
            foreach (var f in typeof(PlayerSave).GetFields().Where(f => !f.IsStatic && f.FieldType == typeof(int)))
            {
                var s = Progression.NewSave();
                f.SetValue(s, (int)f.GetValue(s) + 1);
                if (ignored.Contains(f.Name)) continue;
                Assert.AreNotEqual(plain, Print(s), f.Name + " changed but the sync would not notice");
            }
        }
    }
}

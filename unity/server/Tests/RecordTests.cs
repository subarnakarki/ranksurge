using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.Server;

namespace Ranksurge.Server.Tests
{
    /// <summary>A database in memory with Cloud Save's write lock.</summary>
    sealed class PretendStore : IRecordStore
    {
        public string Json;
        public int Lock, Writes;
        /// <summary>Another request that gets in just before the next write.</summary>
        public System.Func<Task> Between;

        public Task<(string json, string writeLock)> Load() => Task.FromResult((Json, Json == null ? null : Lock.ToString()));

        public async Task<bool> Save(string json, string writeLock)
        {
            var other = Between; Between = null;
            if (other != null) await other();
            if (writeLock != (Json == null ? null : Lock.ToString())) return false;
            Json = json; Lock++; Writes++;
            return true;
        }

        public PlayerSave Progress => PlayerRecord.Read(Json).progress;
    }

    public class RecordTests
    {
        static Task<string> Summon(PretendStore store, string request, int seed) =>
            Records.Change(store, request, s => Trial.TenSummons(s, new Rng(seed)));

        [Test]
        public async Task ASummonIsPaidForAndKept()
        {
            var store = new PretendStore();
            var reply = await Summon(store, "a", 1);
            var s = store.Progress;
            Assert.AreEqual(10, s.stats.recruits);
            Assert.AreEqual(Progression.NewSave(storyStart: true).crystals - Recruit.CostTen, s.crystals);
            foreach (var id in reply.Split(':')[1].Split(',')) Assert.NotNull(s.Hunter(id), id);
        }

        [Test]
        public async Task TheSameRequestTwiceChargesOnce()
        {
            var store = new PretendStore();
            var first = await Summon(store, "a", 1);
            Assert.AreEqual(first, await Summon(store, "a", 2));
            Assert.AreEqual(1, store.Writes);
            Assert.AreEqual(10, store.Progress.stats.recruits);
        }

        [Test]
        public async Task TwoPhonesAtOnceBothCount()
        {
            var store = new PretendStore();
            await Summon(store, "start", 1);
            store.Between = () => Summon(store, "tablet", 2);
            await Summon(store, "phone", 3);
            Assert.AreEqual(30, store.Progress.stats.recruits);
        }

        [Test]
        public async Task TheSameRequestTwiceAtOnceChargesOnce()
        {
            var store = new PretendStore();
            await Summon(store, "start", 1);
            string other = null;
            store.Between = async () => other = await Summon(store, "a", 2);
            Assert.AreEqual(await Summon(store, "a", 3), other);
            Assert.AreEqual(20, store.Progress.stats.recruits);
        }

        [Test]
        public void ABrokenRuleWritesNothing()
        {
            var store = new PretendStore();
            Assert.ThrowsAsync<RulesException>(() => Records.Change(store, "a", s => { s.crystals = 0; Progression.Recruit(s, 10, new Rng(1)); return ""; }));
            Assert.IsNull(store.Json);
            Assert.ThrowsAsync<RulesException>(() => Summon(store, "", 1));
        }

        [Test]
        public void AFullRecordComesBackTheSame()
        {
            var record = new PlayerRecord { progress = ServerTrial.Team(3, 0) };
            for (int i = 0; i < PlayerRecord.Remembered + 5; i++) record.Remember("r" + i, "x");
            var json = record.ToJson();
            var again = PlayerRecord.Read(json);
            Assert.AreEqual(json, again.ToJson());
            Assert.AreEqual(PlayerRecord.Remembered, again.answers.Count);
            Assert.IsNull(again.AnswerTo("r0"));
            // The same team still fights the same fight.
            Assert.AreEqual(ServerTrial.Play(record.progress, 3, 0), ServerTrial.Play(again.progress, 3, 0));
        }

        /// <summary>The trial as the phone runs it, with the server in this process.</summary>
        static Task<string> RunTrial(bool honest)
        {
            var store = new PretendStore();
            double ms = 0;
            return ServerTrial.Run(async (function, with) =>
            {
                object Of(string name) => with.First(w => w.name == name).value;
                Assert.DoesNotThrow(() => Newtonsoft.Json.Linq.JObject.Parse(ServerTrial.Body(with)));
                if (function == "TrialLoad") return store.Json == null ? "none" : store.Progress.crystals.ToString();
                if (function == "TrialSummon") return await Summon(store, honest ? (string)Of("request") : System.Guid.NewGuid().ToString(), 5);
                return string.Join("\n", ServerTrial.Check((int)Of("seed") + (honest ? 0 : 1), (int)Of("first"), (string)Of("fights")));
            }, 21, () => ms++, () => Task.CompletedTask);
        }

        [Test]
        public async Task TheTrialReportsAGoodServerAndABadOne()
        {
            var good = await RunTrial(true);
            StringAssert.Contains("200 of 200", good);
            StringAssert.Contains("paid once: yes", good);
            var bad = await RunTrial(false);
            StringAssert.Contains("server: 0 of 200", bad);
            StringAssert.Contains("paid once: NO", bad);
        }
    }
}

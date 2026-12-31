using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Server.Tests
{
    public class TrialTests
    {
        /// <summary>The trial as the phone runs it, with the server in this process.</summary>
        static Task<string> RunTrial(bool honest)
        {
            var store = new PretendStore();
            double ms = 0;
            return ServerTrial.Run(async (function, with) =>
            {
                object Of(string name) => with.First(w => w.name == name).value;
                Assert.DoesNotThrow(() => Newtonsoft.Json.Linq.JObject.Parse(ServerTrial.Body(with)));
                if (function == "TrialLoad") return store.Json == null ? "none" : Json.Read<Trial.TrialRecord>(store.Json).progress.crystals.ToString();
                if (function == "TrialSummon") return await Trial.Change(store, honest ? (string)Of("request") : System.Guid.NewGuid().ToString(), s => Trial.TenSummons(s, new Rng(5)));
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

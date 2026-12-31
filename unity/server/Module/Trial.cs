using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Ranksurge.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace Ranksurge.Server
{
    public sealed class ModuleSetup : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config) => config.Dependencies.AddSingleton(GameApiClient.Create());
    }

    /// <summary>
    /// The trial of plans/2026-12-31-no-save-files.md: one read, one summon, and fights played again. It keeps its own "trial"
    /// record and never touches a player's save. Every reply is plain text.
    /// </summary>
    public sealed class Trial
    {
        const string Key = "trial";
        readonly IGameApiClient _api;

        public Trial(IGameApiClient api) { _api = api; }

        [CloudCodeFunction("TrialLoad")]
        public async Task<string> Load(IExecutionContext context)
        {
            var (json, _) = await Store(context).Load();
            return json == null ? "none" : PlayerRecord.Read(json).progress.crystals.ToString();
        }

        [CloudCodeFunction("TrialSummon")]
        public Task<string> Summon(IExecutionContext context, string request) =>
            Records.Change(Store(context), request, s => TenSummons(s, new Rng(RandomNumberGenerator.GetInt32(int.MaxValue))));

        [CloudCodeFunction("TrialFights")]
        public Task<string> Fights(IExecutionContext context, int seed, int first, string fights)
        {
            BetaOnly(context);
            return Task.FromResult(string.Join("\n", ServerTrial.Check(seed, first, fights)));
        }

        /// <summary>Ten summons, paid for with crystals the trial hands out when they run short.</summary>
        public static string TenSummons(PlayerSave s, Rng rng)
        {
            if (s.crystals < Recruit.CostTen) s.crystals += 10 * Recruit.CostTen;
            var got = Progression.Recruit(s, 10, rng);
            return s.crystals + ":" + string.Join(",", got.Select(r => r.hunterId));
        }

        IRecordStore Store(IExecutionContext context) { BetaOnly(context); return new CloudSaveStore(_api, context, Key); }

        static void BetaOnly(IExecutionContext context)
        {
            if (context.EnvironmentName != "beta") throw new InvalidOperationException("The trial runs in beta only");
        }
    }
}

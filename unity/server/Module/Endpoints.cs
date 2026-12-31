using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ranksurge.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace Ranksurge.Server
{
    public sealed class ModuleSetup : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config) => config.Dependencies.AddSingleton(GameApiClient.Create());
    }

    /// <summary>What the phone can call. Requests and replies are JSON text of GameRequest and GameReply.</summary>
    public sealed class Endpoints
    {
        const string Key = "player";
        readonly IGameApiClient _api;
        readonly ILogger<Endpoints> _log;

        public Endpoints(IGameApiClient api, ILogger<Endpoints> log) { _api = api; _log = log; }

        CloudSaveStore Store(IExecutionContext context) => new CloudSaveStore(_api, context, Key);
        Game For(IExecutionContext context) => new Game(Store(context), log: (action, e) => _log.LogError(e, "Action {Action} broke", action));

        [CloudCodeFunction("Open")]
        public async Task<string> Open(IExecutionContext context, string request) => Json.Write(await For(context).Open(Json.Read<GameRequest>(request)));

        [CloudCodeFunction("Play")]
        public async Task<string> Play(IExecutionContext context, string request) => Json.Write(await For(context).Play(Json.Read<GameRequest>(request)));

        /// <summary>Deletes everything the server keeps about the player. Safe to repeat.</summary>
        [CloudCodeFunction("Delete")]
        public async Task<string> Delete(IExecutionContext context) { await Store(context).Delete(); return "ok"; }

        /// <summary>
        /// Gets a sleeping server ready while the game's title shows: runs the rules once and reaches the database. Changes
        /// nothing. Says how long each part took, to find out what makes a first call slow.
        /// </summary>
        [CloudCodeFunction("Wake")]
        public async Task<string> Wake(IExecutionContext context)
        {
            double up = (DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalSeconds;
            var clock = Stopwatch.StartNew();
            var a = Json.Read<Account>(Json.Write(Account.New(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "2026-01-01")));
            Battle.Run(Progression.TeamSetup(a.progress, 0, 0, 1));
            a.Mark();
            long rules = clock.ElapsedMilliseconds;
            await Store(context).Load();
            return $"up {up:0.0} s, rules {rules} ms, database {clock.ElapsedMilliseconds - rules} ms";
        }
    }
}

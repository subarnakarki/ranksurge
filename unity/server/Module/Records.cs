using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Ranksurge.Core;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace Ranksurge.Server
{
    /// <summary>Where one player's record is kept. Writing names the copy it replaces, so two requests at once can't undo each other.</summary>
    public interface IRecordStore
    {
        /// <summary>The record and its lock, or nulls when there is none.</summary>
        Task<(string json, string writeLock)> Load();
        /// <summary>False when the record changed since it was loaded. Nothing was written then.</summary>
        Task<bool> Save(string json, string writeLock);
    }

    /// <summary>Cloud Save's Protected data: the player may read it, only the server may write it.</summary>
    public sealed class CloudSaveStore : IRecordStore
    {
        readonly IGameApiClient _api;
        readonly IExecutionContext _c;
        readonly string _key;

        public CloudSaveStore(IGameApiClient api, IExecutionContext context, string key) { _api = api; _c = context; _key = key; }

        public async Task<(string json, string writeLock)> Load()
        {
            var got = await _api.CloudSaveData.GetProtectedItemsAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId, new List<string> { _key });
            var item = got.Data.Results.FirstOrDefault(i => i.Key == _key);
            return item == null ? (null, null) : (item.Value.ToString(), item.WriteLock);
        }

        public async Task<bool> Save(string json, string writeLock)
        {
            try
            {
                await _api.CloudSaveData.SetProtectedItemAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId, new SetItemBody(_key, json, writeLock));
                return true;
            }
            catch (ApiException e) when (e.Response?.StatusCode == HttpStatusCode.Conflict) { return false; }
        }
    }

    public static class Records
    {
        const int Tries = 4;

        /// <summary>
        /// Runs one change on a player's record and returns the reply. The same request id never changes anything twice. When
        /// another request got in between, it starts again from the new record.
        /// </summary>
        public static async Task<string> Change(IRecordStore store, string request, Func<PlayerSave, string> change)
        {
            if (string.IsNullOrEmpty(request) || request.Length > 64) throw new RulesException("The request has no id");
            for (int i = 0; i < Tries; i++)
            {
                var (json, writeLock) = await store.Load();
                var record = json == null ? new PlayerRecord() : PlayerRecord.Read(json);
                var before = record.AnswerTo(request);
                if (before != null) return before;
                var reply = change(record.progress);
                record.Remember(request, reply);
                if (await store.Save(record.ToJson(), writeLock)) return reply;
            }
            throw new RulesException("The server is busy, try again");
        }
    }
}

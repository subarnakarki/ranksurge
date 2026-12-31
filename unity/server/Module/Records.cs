using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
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
        /// <summary>Deletes everything the server keeps about the player.</summary>
        Task Delete();
    }

    /// <summary>
    /// Cloud Save's Protected data: the player may read it, only the server may write it. It has no "write only if there is
    /// nothing yet", so a new record always gets a name of its own, and the oldest one is the player's. A first request that
    /// arrives late then makes a record nobody uses, instead of writing over the progress made since.
    /// </summary>
    public sealed class CloudSaveStore : IRecordStore
    {
        readonly IGameApiClient _api;
        readonly IExecutionContext _c;
        readonly string _kind;
        string _key;

        public CloudSaveStore(IGameApiClient api, IExecutionContext context, string kind) { _api = api; _c = context; _kind = kind + "-"; }

        async Task<Item> Oldest()
        {
            var got = await _api.CloudSaveData.GetProtectedItemsAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId);
            return got.Data.Results.Where(i => i.Key.StartsWith(_kind, StringComparison.Ordinal)).OrderBy(i => i.Created?.Date).ThenBy(i => i.Key, StringComparer.Ordinal).FirstOrDefault();
        }

        public async Task<(string json, string writeLock)> Load()
        {
            var item = await Oldest();
            _key = item?.Key;
            return item == null ? (null, null) : (item.Value.ToString(), item.WriteLock);
        }

        public async Task<bool> Save(string json, string writeLock)
        {
            // Cloud Save only keeps the second a record was made in; the name says it more exactly.
            string key = writeLock == null ? _kind + DateTime.UtcNow.Ticks.ToString("x16") + "-" + Guid.NewGuid().ToString("N") : _key;
            try { await _api.CloudSaveData.SetProtectedItemAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId, new SetItemBody(key, json, writeLock)); }
            // Changed since it was read, or deleted.
            catch (ApiException e) when (e.Response?.StatusCode == HttpStatusCode.Conflict || e.Response?.StatusCode == HttpStatusCode.NotFound) { return false; }
            if (writeLock != null) return true;
            var first = await Oldest();
            if (first?.Key == key) return true;
            try { await _api.CloudSaveData.DeleteProtectedItemAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId, key); }
            catch (ApiException) { } // left behind it does no harm: it is never the oldest
            return false;
        }

        public Task Delete() => _api.CloudSaveData.DeleteProtectedItemsAsync(_c, _c.ServiceToken, _c.ProjectId, _c.PlayerId);
    }
}

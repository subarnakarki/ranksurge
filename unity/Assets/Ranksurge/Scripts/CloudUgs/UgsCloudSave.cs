using System.Collections.Generic;
using System.Threading.Tasks;
using Ranksurge.Core;
using Ranksurge.Game;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using UnityEngine;

namespace Ranksurge.CloudUgs
{
    /// <summary>
    /// Cloud save through Unity Gaming Services: a guest account (Authentication) and the save as one
    /// Cloud Save key. This assembly only compiles once the com.unity.services.cloudsave package is in the
    /// project (see the asmdef), and then plugs itself into CloudSync before the first scene loads.
    /// </summary>
    public sealed class UgsCloudSave : ICloudSaveBackend
    {
        const string SaveKey = "save";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => CloudSync.Backend = new UgsCloudSave();

        public string Name => "Unity Cloud Save";
        public bool Available => true;

        public async Task<string> SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            var auth = AuthenticationService.Instance;
            // Not IsSignedIn: that stays true after a session ran out, and every call would then fail until a restart.
            if (!auth.IsAuthorized) await auth.SignInAnonymouslyAsync();
            return auth.PlayerId;
        }

        public async Task<CloudCopy> Load()
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { SaveKey });
            return items.TryGetValue(SaveKey, out var item) ? new CloudCopy { json = item.Value.GetAs<string>(), writeLock = item.WriteLock } : null;
        }

        public async Task<string> Save(string json, string writeLock)
        {
            // Without a lock the service replaces whatever is there, so a first upload looks once more. Two phones that both
            // make an account's first save in the same moment can still cross; the one replaced is then refused and asks.
            if (string.IsNullOrEmpty(writeLock) && await Load() != null) throw new CloudConflictException();
            try
            {
                var locks = await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, SaveItem> { [SaveKey] = new SaveItem(json, string.IsNullOrEmpty(writeLock) ? null : writeLock) });
                return locks[SaveKey];
            }
            catch (CloudSaveConflictException e) { throw new CloudConflictException(e); }
        }
    }
}

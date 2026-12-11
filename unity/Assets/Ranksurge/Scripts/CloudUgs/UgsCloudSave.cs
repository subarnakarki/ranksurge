using System.Collections.Generic;
using System.Threading.Tasks;
using Ranksurge.Game;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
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
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            return auth.PlayerId;
        }

        public async Task<string> Load()
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { SaveKey });
            return items.TryGetValue(SaveKey, out var item) ? item.Value.GetAs<string>() : null;
        }

        public Task Save(string json) =>
            CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { [SaveKey] = json });
    }
}

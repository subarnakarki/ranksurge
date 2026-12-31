using System.Collections.Generic;
using System.Threading.Tasks;
using Ranksurge.Core;
using Ranksurge.Game;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Scripting;

// Nothing refers to this assembly, so a build that strips more code could drop it without a word.
[assembly: AlwaysLinkAssembly]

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
        static void Register()
        {
            // Play mode and tests must not make accounts in the real service.
            if (Application.isEditor) return;
            CloudSync.Backend = new UgsCloudSave();
            CloudServer.Token = () => AuthenticationService.Instance.AccessToken;
        }

        public string Name => "Unity Cloud Save";
        public bool Available => true;

        static async Task Initialize()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                // The profile keeps each environment's sign-in apart on the phone, so changing it never sends one's account to the other.
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(CloudHost.Environment).SetProfile(CloudHost.Environment));
        }

        public async Task<string> SignIn()
        {
            await Initialize();
            var auth = AuthenticationService.Instance;
            // Not IsSignedIn: that stays true after a session ran out, and every call would then fail until a restart.
            if (!auth.IsAuthorized) await auth.SignInAnonymouslyAsync();
            return auth.PlayerId;
        }

        /// <summary>Until Google Play Games sign-in exists, every account is a guest.</summary>
        public bool Guest => true;

        public async Task Delete()
        {
            await Initialize();
            var auth = AuthenticationService.Instance;
            // No session left: an earlier try got through. Signing in would only make a new account to delete.
            if (!auth.IsAuthorized && !auth.SessionTokenExists) return;
            try { if (!auth.IsAuthorized) await auth.SignInAnonymouslyAsync(); }
            catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.InvalidSessionToken) { return; } // the account is gone
            // The save first: once the account is gone nobody may delete it any more.
            await CloudSaveService.Instance.Data.Player.DeleteAllAsync();
            await auth.DeleteAccountAsync();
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

// Minimal stand-ins for the Unity Gaming Services calls the game uses, so CI can compile
// Scripts/CloudUgs without the packages (packages.unity.com isn't reachable from CI's checks).
// They mirror the public API of Services Core 1.x, Authentication 3.x and Cloud Save 3.x.
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Unity.Services.Core
{
    public enum ServicesInitializationState { Uninitialized, Initializing, Initialized }
    public static class UnityServices
    {
        public static ServicesInitializationState State => default;
        public static Task InitializeAsync(InitializationOptions options = null) => Task.CompletedTask;
    }
    public class InitializationOptions { }
    public class RequestFailedException : System.Exception { public int ErrorCode { get; } }
}

namespace Unity.Services.Core.Environments
{
    public static class EnvironmentsOptionsExtensions { public static InitializationOptions SetEnvironmentName(this InitializationOptions self, string name) => self; }
}

namespace Unity.Services.Authentication
{
    using Unity.Services.Core;
    public static class AuthenticationExtensions { public static InitializationOptions SetProfile(this InitializationOptions self, string profile) => self; }
    public interface IAuthenticationService
    {
        bool IsSignedIn { get; }
        bool IsAuthorized { get; }
        bool SessionTokenExists { get; }
        string PlayerId { get; }
        string AccessToken { get; }
        Task DeleteAccountAsync();
        Task SignInAnonymouslyAsync(SignInOptions options = null);
    }
    public class SignInOptions { }
    public class AuthenticationException : RequestFailedException { }
    public static class AuthenticationErrorCodes { public static readonly int InvalidSessionToken = 10007; }
    public static class AuthenticationService { public static IAuthenticationService Instance => null; }
}

namespace Unity.Services.CloudSave.Models
{
    public interface IDeserializable { T GetAs<T>(); }
    public class Item { public string Key { get; } public IDeserializable Value { get; } public string WriteLock { get; } }
    public class SaveItem { public SaveItem(object value, string writeLock) { } }
}

namespace Unity.Services.CloudSave
{
    using Unity.Services.CloudSave.Models;
    public class CloudSaveConflictException : System.Exception { }
    public interface IPlayerDataService
    {
        Task DeleteAllAsync();
        Task<Dictionary<string, Item>> LoadAsync(ISet<string> keys);
        Task<Dictionary<string, string>> SaveAsync(IDictionary<string, SaveItem> data);
    }
    public interface IDataService { IPlayerDataService Player { get; } }
    public interface ICloudSaveService { IDataService Data { get; } }
    public static class CloudSaveService { public static ICloudSaveService Instance => null; }
}

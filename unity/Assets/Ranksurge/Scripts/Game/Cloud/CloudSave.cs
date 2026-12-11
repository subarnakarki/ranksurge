using System;
using System.Threading.Tasks;

namespace Ranksurge.Game
{
    /// <summary>
    /// Where the cloud copy of the save lives. The game only talks to this, so the service behind it
    /// (Unity Gaming Services today) can change without touching the screens.
    /// </summary>
    public interface ICloudSaveBackend
    {
        /// <summary>Shown in Settings, like "Unity Cloud Save".</summary>
        string Name { get; }
        /// <summary>False when the game was built without a cloud project: everything stays on this phone.</summary>
        bool Available { get; }
        /// <summary>Signs in (a guest account the first time, the same one after) and returns the player id.</summary>
        Task<string> SignIn();
        /// <summary>The cloud copy as JSON, or null when this account has none yet.</summary>
        Task<string> Load();
        /// <summary>Replaces the cloud copy.</summary>
        Task Save(string json);
    }

    /// <summary>Used when no cloud service is built in: the save stays on this phone only.</summary>
    public sealed class LocalOnlyBackend : ICloudSaveBackend
    {
        public string Name => "This phone only";
        public bool Available => false;
        public Task<string> SignIn() => Task.FromResult("");
        public Task<string> Load() => Task.FromResult<string>(null);
        public Task Save(string json) => Task.CompletedTask;
    }

    /// <summary>A backend that fails every call, for trying the offline paths in the editor.</summary>
    public sealed class OfflineBackend : ICloudSaveBackend
    {
        public string Name => "Offline test";
        public bool Available => true;
        public Task<string> SignIn() => Task.FromException<string>(new Exception("No connection"));
        public Task<string> Load() => Task.FromException<string>(new Exception("No connection"));
        public Task Save(string json) => Task.FromException(new Exception("No connection"));
    }
}

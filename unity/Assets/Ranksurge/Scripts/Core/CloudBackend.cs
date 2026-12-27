using System;
using System.Threading.Tasks;

namespace Ranksurge.Core
{
    /// <summary>The save as the cloud holds it, with the service's lock for exactly this copy.</summary>
    public sealed class CloudCopy
    {
        public string json, writeLock;
    }

    /// <summary>The cloud copy is not the one this upload meant to replace. Nothing was written.</summary>
    public sealed class CloudConflictException : Exception
    {
        public CloudConflictException(Exception inner = null) : base("The cloud save changed since this phone last read it", inner) { }
    }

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
        /// <summary>The cloud copy, or null when this account has none yet.</summary>
        Task<CloudCopy> Load();
        /// <summary>
        /// Replaces the cloud copy that has this lock and returns the new one's lock. Throws CloudConflictException when
        /// the cloud holds another copy. A null lock means this account had no copy when it was last read.
        /// </summary>
        Task<string> Save(string json, string writeLock);
        /// <summary>True while the account lives only on this phone, so it is gone with the app.</summary>
        bool Guest { get; }
        /// <summary>Deletes the cloud copy and the account for good, and signs out. Safe to repeat: what is gone already counts as done.</summary>
        Task Delete();
    }

    /// <summary>Used when no cloud service is built in: the save stays on this phone only.</summary>
    public sealed class LocalOnlyBackend : ICloudSaveBackend
    {
        public string Name => "This phone only";
        public bool Available => false;
        public Task<string> SignIn() => Task.FromResult("");
        public Task<CloudCopy> Load() => Task.FromResult<CloudCopy>(null);
        public Task<string> Save(string json, string writeLock) => Task.FromResult("");
        public bool Guest => false;
        public Task Delete() => Task.CompletedTask;
    }

    /// <summary>A backend that fails every call, for trying the offline paths in the editor.</summary>
    public sealed class OfflineBackend : ICloudSaveBackend
    {
        public string Name => "Offline test";
        public bool Available => true;
        public Task<string> SignIn() => Task.FromException<string>(new Exception("No connection"));
        public Task<CloudCopy> Load() => Task.FromException<CloudCopy>(new Exception("No connection"));
        public Task<string> Save(string json, string writeLock) => Task.FromException<string>(new Exception("No connection"));
        public bool Guest => true;
        public Task Delete() => Task.FromException(new Exception("No connection"));
    }
}

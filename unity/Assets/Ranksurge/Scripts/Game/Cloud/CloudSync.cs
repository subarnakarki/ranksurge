using System;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Keeps the save on this phone and its cloud copy in step. Signs in when the game starts, picks which copy
    /// to keep (asking the player if both moved on), then uploads a few seconds after each change and when the
    /// game is paused. Without a connection the game plays on as normal and catches up later.
    /// </summary>
    public static class CloudSync
    {
        public enum State { Off, Connecting, Synced, Saving, Offline, Waiting }

        /// <summary>Set by the cloud service's own assembly when it is built in (see Scripts/CloudUgs).</summary>
        public static ICloudSaveBackend Backend = new LocalOnlyBackend();

        public static State Status { get; private set; } = State.Off;
        public static string PlayerId { get; private set; } = "";
        /// <summary>When the cloud copy last matched this phone (local time), or null.</summary>
        public static DateTime? LastSynced { get; private set; }
        /// <summary>Fired when Status changes, for the Settings row.</summary>
        public static event Action Changed;

        const float PushDelay = 8f;
        const float RetryDelay = 60f;
        static bool _dirty, _busy;
        static float _pushAt = -1, _retryAt = -1;

        public static string Describe()
        {
            switch (Status)
            {
                case State.Off: return Backend.Available ? "Not signed in" : "Saved on this phone only";
                case State.Connecting: return "Connecting…";
                case State.Saving: return "Saving to the cloud…";
                case State.Offline: return "Offline, saved on this phone. It uploads when you're back online.";
                case State.Waiting: return "Choose which save to keep";
                default:
                    return LastSynced.HasValue ? $"Saved to the cloud at {LastSynced.Value:h:mm tt}" : "Saved to the cloud";
            }
        }

        static void Set(State s) { Status = s; Changed?.Invoke(); }

        /// <summary>Signs in and settles which copy to keep. Safe to call again (for example from Settings).</summary>
        public static async void Start()
        {
            if (!Backend.Available || _busy || App.I == null) return;
            _busy = true;
            Set(State.Connecting);
            try
            {
                PlayerId = await Backend.SignIn() ?? "";
                var json = await Backend.Load();
                PlayerSave cloud = null;
                if (!string.IsNullOrEmpty(json))
                {
                    cloud = JsonUtility.FromJson<PlayerSave>(json);
                    // Written by a newer version: leave it alone. This phone's save can't replace it either.
                    if (cloud != null && cloud.version > PlayerSave.Version) throw new NewerSaveException();
                    if (cloud != null) { Progression.Migrate(cloud); Progression.Validate(cloud); }
                }
                var local = App.I.Save;
                switch (SaveSync.Choose(local, cloud))
                {
                    case SyncChoice.Same: Done(cloud); break;
                    case SyncChoice.KeepCloud: if (Free) UseCloud(cloud); else Set(State.Waiting); break;
                    case SyncChoice.KeepLocal: _busy = false; await Push(); return;
                    case SyncChoice.Ask: Ask(local, cloud); return;
                }
            }
            catch (Exception e) { WentOffline(e); }
            _busy = false;
        }

        static void Done(PlayerSave cloud)
        {
            SaveSync.MarkSynced(App.I.Save, PlayerId);
            SaveStore.WriteQuiet(App.I.Save);
            LastSynced = DateTime.Now;
            _dirty = false;
            Set(State.Synced);
        }

        static void UseCloud(PlayerSave cloud)
        {
            SaveSync.MarkSynced(cloud, PlayerId);
            // Synced before the swap: opening the new save can write to it straight away (the first-run guide
            // gives its rewards as its screen opens), and those writes must still go up.
            LastSynced = DateTime.Now;
            _dirty = false;
            Set(State.Synced);
            App.I.ReplaceSave(cloud);
            Chrome.Toast("Loaded your cloud save");
        }

        static void Ask(PlayerSave local, PlayerSave cloud)
        {
            // Not busy while the choice is open: if the dialog goes away with the screen, Settings' Sync now asks again.
            _busy = false;
            Set(State.Waiting);
            if (!Free) return;
            string When(PlayerSave s) => s.meta.savedAt > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(s.meta.savedAt).ToLocalTime().ToString("MMM d, h:mm tt")
                : "earlier";
            var body = "Both have progress the other doesn't.\n\n" +
                       $"This phone, {When(local)}\n{SaveSync.Describe(local)}\n\n" +
                       $"Cloud, {When(cloud)}\n{SaveSync.Describe(cloud)}";
            Chrome.Dialog("Choose a save", body, "Keep cloud", () =>
            {
                if (Status != State.Waiting) return;
                UseCloud(cloud);
            }, "Keep this phone", () =>
            {
                if (Status != State.Waiting) return;
                // Count the phone's copy as newer than the cloud's, then upload it over the cloud copy.
                var mine = App.I.Save;
                mine.meta.syncedRevision = Math.Max(mine.meta.syncedRevision, cloud.meta.revision);
                mine.meta.revision = Math.Max(mine.meta.revision, mine.meta.syncedRevision + 1);
                _ = Push();
            });
        }

        /// <summary>
        /// True where a question or another save may come up: home, the title, and the guided start (a player who
        /// reinstalled gets their game back there). Anywhere else, such as a fight, the answer waits for the next visit home.
        /// </summary>
        static bool Free => App.I.ScreenName == nameof(HomeScreen) || App.I.ScreenName == nameof(TitleScreen) || TutorialFlow.Active;

        /// <summary>Home calls this as it opens: a choice still waiting is worked out again and asked again.</summary>
        public static void Visit() { if (Status == State.Waiting) Start(); }

        static void WentOffline(Exception e)
        {
            Debug.LogWarning("Cloud save unavailable: " + e.Message);
            _retryAt = Time.unscaledTime + RetryDelay;
            Set(State.Offline);
        }

        /// <summary>Called after each local write: uploads a few seconds later, so quick changes go up together.</summary>
        public static void MarkDirty()
        {
            if (!Backend.Available) return;
            _dirty = true;
            if (_pushAt < 0) _pushAt = Time.unscaledTime + PushDelay;
        }

        /// <summary>Uploads now if anything changed (used when the game is paused or closed).</summary>
        public static void Flush() { if (_dirty && Status == State.Synced) _ = Push(); }

        public static void Tick()
        {
            if (!Backend.Available || _busy) return;
            float now = Time.unscaledTime;
            if (Status == State.Offline && _retryAt > 0 && now >= _retryAt) { _retryAt = -1; Start(); return; }
            if (Status == State.Off) return;
            if (_dirty && Status == State.Synced && _pushAt > 0 && now >= _pushAt) _ = Push();
        }

        /// <summary>Uploads this phone's save as the cloud copy.</summary>
        public static async Task Push()
        {
            if (_busy || !Backend.Available) return;
            _busy = true; _pushAt = -1;
            var save = App.I.Save;
            Set(State.Saving);
            int before = save.meta.syncedRevision;
            try
            {
                SaveSync.MarkSynced(save, PlayerId);
                var json = JsonUtility.ToJson(save);
                _dirty = false;
                await Backend.Save(json);
                // The player may have started over or loaded a backup during the upload: that one stays.
                if (App.I.Save == save) SaveStore.WriteQuiet(save);
                LastSynced = DateTime.Now;
                Set(State.Synced);
            }
            catch (Exception e)
            {
                // The upload didn't happen: the phone's copy is still ahead of the cloud's.
                save.meta.syncedRevision = before;
                _dirty = true;
                WentOffline(e);
            }
            _busy = false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ranksurge.Core
{
    public enum CloudState
    {
        Off, Connecting, Synced, Saving, Offline,
        /// <summary>The player has to choose which save to keep.</summary>
        Waiting,
        /// <summary>The cloud copy is from a newer version of the game. It is left alone.</summary>
        UpdateNeeded,
        /// <summary>The cloud copy can't be read. It is left alone until the player replaces it.</summary>
        Unreadable,
    }

    public enum CloudSwitch
    {
        On,
        /// <summary>The player deleted their cloud data: nothing goes online until they turn it on again.</summary>
        Off,
        /// <summary>The player asked for the delete and it isn't finished. It is tried until it is.</summary>
        Deleting,
    }

    /// <summary>What the sync needs from the game around it. Tests stand in for this with a pretend phone.</summary>
    public interface ICloudHost
    {
        /// <summary>The save being played. Null while there is none.</summary>
        PlayerSave Save { get; }
        /// <summary>Seconds that only go forward.</summary>
        float Clock { get; }
        long NowMs { get; }
        /// <summary>Kept on the phone, and written before the setter returns.</summary>
        CloudSwitch Switch { get; set; }
        /// <summary>A random id for this install.</summary>
        string DeviceId { get; }
        string ToJson(PlayerSave s);
        /// <summary>Text to a save this game can play. Throws NewerSaveException or another RulesException.</summary>
        PlayerSave Read(string json);
        /// <summary>Writes the save on this phone as it is. Throws when the phone can't.</summary>
        void Store(PlayerSave s);
        /// <summary>Puts a losing copy aside. Throws when the phone can't, and then nothing is replaced.</summary>
        void Keep(string json, bool chosen);
        /// <summary>True where another save or a question may come up: never in a fight.</summary>
        bool CanInterrupt { get; }
        /// <summary>True while a question is on screen.</summary>
        bool Asking { get; }
        void AskWhich(PlayerSave local, PlayerSave cloud, Action keepCloud, Action keepLocal);
        void AskAccount(PlayerSave local, Action useHere, Action startNew);
        /// <summary>Plays on with this save from now on.</summary>
        void Swap(PlayerSave next);
        void StartNew();
        void Log(string message);
        void StatusChanged();
    }

    /// <summary>
    /// Keeps the save on this phone and its cloud copy in step. Every upload names the copy it replaces, so a phone that
    /// is behind is refused and has to compare first, and the copy that loses is always kept on the phone. Without a
    /// connection the game plays on and catches up later. Runs on one thread. See plans/2026-12-26-cloud-saves.md.
    /// </summary>
    public sealed class CloudEngine
    {
        public const float PushDelay = 8f, RetryDelay = 60f, ResumeGap = 30f;
        const int MaxConflicts = 3;

        readonly ICloudHost _host;
        readonly ICloudSaveBackend _cloud;
        bool _dirty, _busy, _checkAgain;
        float _pushAt = -1, _retryAt = -1;
        long _checkedAt;
        int _conflicts;
        string _lock, _unreadable;
        object _question;

        public CloudEngine(ICloudHost host, ICloudSaveBackend cloud) { _host = host; _cloud = cloud; }

        public CloudState Status { get; private set; } = CloudState.Off;
        public string PlayerId { get; private set; } = "";
        /// <summary>When the cloud copy last matched this phone (Unix milliseconds), or 0.</summary>
        public long LastSynced { get; private set; }

        void Set(CloudState s) { Status = s; _host.StatusChanged(); }

        string Print(PlayerSave s) => SaveSync.Print(_host.Read(_host.ToJson(s)), _host.ToJson);

        /// <summary>Signs in, reads the cloud copy and settles which one to keep. Safe to call at any time.</summary>
        public async Task Check()
        {
            if (!_cloud.Available || _host.Switch == CloudSwitch.Off || _host.Save == null) return;
            bool deleting = _host.Switch == CloudSwitch.Deleting;
            if (_host.Asking && !deleting) return;
            if (_busy) { _checkAgain = true; return; }
            if (deleting) { await Erase(); return; }
            _busy = true;
            _checkedAt = _host.NowMs;
            _retryAt = -1;
            _question = null;
            bool push = false;
            Set(CloudState.Connecting);
            try
            {
                PlayerId = await _cloud.SignIn() ?? "";
                var copy = await _cloud.Load();
                // The player may have asked for the delete meanwhile: Again starts it.
                if (_host.Switch == CloudSwitch.On) push = Settle(copy);
            }
            catch (NewerSaveException) { Set(CloudState.UpdateNeeded); }
            catch (Exception e) { WentOffline(e); }
            _busy = false;
            if (push) await Push(force: true);
            else await Again();
        }

        /// <summary>Compares the two copies and acts on it. True when this phone's copy has to go up.</summary>
        bool Settle(CloudCopy copy)
        {
            _lock = copy?.writeLock;
            _unreadable = null;
            PlayerSave cloud = null;
            if (!string.IsNullOrEmpty(copy?.json))
            {
                try { cloud = _host.Read(copy.json); }
                catch (NewerSaveException) { throw; }
                catch (RulesException) { _unreadable = copy.json; Set(CloudState.Unreadable); return false; }
                // A copy not written by this code has no id: its lock names it just as well.
                if (string.IsNullOrEmpty(cloud.meta.uploadId)) cloud.meta.uploadId = "lock:" + copy.writeLock;
            }
            var local = _host.Save;
            if (cloud != null && SaveSync.Recognise(local, PlayerId, cloud)) _host.Store(local);
            switch (SaveSync.Choose(local, cloud, PlayerId, Print))
            {
                case SyncChoice.Same:
                    SaveSync.MarkSynced(local, PlayerId, cloud.meta.uploadId, Print(local));
                    local.meta.past = cloud.meta.past;
                    _host.Store(local);
                    _dirty = false;
                    Matched();
                    return false;
                case SyncChoice.KeepLocal:
                    return true;
                case SyncChoice.KeepCloud:
                    if (_host.CanInterrupt) UseCloud(cloud, chosen: !SaveSync.Overtaken(local, cloud, _host.DeviceId)); else Set(CloudState.Waiting);
                    return false;
                case SyncChoice.AskAccount:
                    Set(CloudState.Waiting);
                    if (_host.CanInterrupt)
                    {
                        var mine = _question = new object();
                        _host.AskAccount(local, () => Answer(mine, () => UploadAnyway(null)), () => Answer(mine, () =>
                        {
                            _host.Keep(_host.ToJson(_host.Save), true);
                            _host.StartNew();
                            UploadAnyway(null);
                        }));
                    }
                    return false;
                default:
                    Set(CloudState.Waiting);
                    if (_host.CanInterrupt)
                    {
                        var mine = _question = new object();
                        _host.AskWhich(local, cloud, () => Answer(mine, () => UseCloud(cloud, chosen: true)), () => Answer(mine, () =>
                        {
                            _host.Keep(copy.json, true);
                            UploadAnyway(cloud);
                        }));
                    }
                    return false;
            }
        }

        /// <summary>Runs an answer once, and only while its question still stands. A phone that can't write changes nothing.</summary>
        void Answer(object question, Action act)
        {
            if (_question != question || _busy || Status != CloudState.Waiting) return;
            _question = null;
            try { act(); }
            catch (Exception e) { WentOffline(e); }
        }

        void UseCloud(PlayerSave cloud, bool chosen)
        {
            var local = _host.Save;
            if (SaveSync.HasProgress(local)) _host.Keep(_host.ToJson(local), chosen);
            SaveSync.MarkSynced(cloud, PlayerId, cloud.meta.uploadId, Print(cloud));
            // Synced before the swap: opening the new save can write to it straight away (the first-run guide
            // gives its rewards as its screen opens), and those writes must still go up.
            _dirty = false;
            Matched();
            _host.Swap(cloud);
        }

        /// <summary>The player chose this phone's game: it goes up over the copy they were shown, and no other.</summary>
        void UploadAnyway(PlayerSave cloud)
        {
            var local = _host.Save;
            // An empty fingerprint: this copy is different from the cloud's, whatever it holds.
            SaveSync.MarkSynced(local, PlayerId, cloud?.meta.uploadId, "");
            local.meta.past = cloud?.meta.past ?? new List<PastUpload>();
            _host.Store(local);
            _ = Push(force: true);
        }

        /// <summary>Replaces a cloud copy that can't be read with this phone's game. The unreadable text is kept as well.</summary>
        public async Task ReplaceUnreadable()
        {
            if (_busy || Status != CloudState.Unreadable || _unreadable == null) return;
            try { _host.Keep(_unreadable, true); }
            catch (Exception e) { WentOffline(e); return; }
            _unreadable = null;
            await Push(force: true);
        }

        void Matched()
        {
            LastSynced = _host.NowMs;
            _conflicts = 0;
            _pushAt = -1;
            Set(CloudState.Synced);
        }

        void WentOffline(Exception e)
        {
            _host.Log("Cloud save unavailable: " + e.Message);
            _retryAt = _host.Clock + RetryDelay;
            Set(CloudState.Offline);
        }

        async Task Again()
        {
            if (!_checkAgain || _busy) return;
            _checkAgain = false;
            await Check();
        }

        /// <summary>Called after each local write: uploads a few seconds later, so quick changes go up together.</summary>
        public void MarkDirty()
        {
            if (!_cloud.Available || _host.Switch != CloudSwitch.On) return;
            _dirty = true;
            if (_pushAt < 0) _pushAt = _host.Clock + PushDelay;
        }

        /// <summary>Uploads now if anything changed (used when the game is paused or closed).</summary>
        public Task Flush() => _dirty && Status == CloudState.Synced ? Push() : Task.CompletedTask;

        /// <summary>The game came back to the front: another phone may have played meanwhile. Goes by the date, because the
        /// game's own clock stands still in the background.</summary>
        public Task Resume() =>
            Status != CloudState.Off && Math.Abs(_host.NowMs - _checkedAt) >= ResumeGap * 1000 ? Check() : Task.CompletedTask;

        /// <summary>Home calls this as it opens: a choice still waiting is worked out again and asked again.</summary>
        public Task Visit() => Status == CloudState.Waiting ? Check() : Task.CompletedTask;

        public Task Tick()
        {
            if (!_cloud.Available || _busy) return Task.CompletedTask;
            float now = _host.Clock;
            if (Status == CloudState.Offline && _retryAt >= 0 && now >= _retryAt) return Check();
            if (_dirty && Status == CloudState.Synced && _pushAt >= 0 && now >= _pushAt) return Push();
            return Task.CompletedTask;
        }

        /// <summary>Uploads this phone's save over the copy it was last compared with.</summary>
        /// <param name="force">The comparison said it has to go up, even if nothing changed here since the last sync.</param>
        async Task Push(bool force = false)
        {
            if (_busy || !_cloud.Available || _host.Save == null || _host.Switch != CloudSwitch.On) return;
            _busy = true;
            _pushAt = -1;
            bool conflict = false;
            try
            {
                var save = _host.Save;
                var print = Print(save);
                _dirty = false;
                // Only timers moved. Uploading them would look like progress to the other phone.
                if (!force && save.meta.uploadId != "" && print == save.meta.syncedPrint) { Matched(); }
                else
                {
                    Set(CloudState.Saving);
                    var id = Guid.NewGuid().ToString("N");
                    SaveSync.MarkSent(save, id, print);
                    _host.Store(save);
                    var up = _host.Read(_host.ToJson(save));
                    SaveSync.MarkSynced(up, PlayerId, id, print);
                    var past = up.meta.past = SaveSync.Past(save.meta, _host.DeviceId, id);
                    _lock = await _cloud.Save(_host.ToJson(up), _lock);
                    // The player may have started over or loaded a backup meanwhile. That game took this one's place in the
                    // sync (SaveSync.Inherit), so it is compared with this upload and goes up next.
                    var now = _host.Save;
                    SaveSync.MarkSynced(now, PlayerId, id, print);
                    now.meta.past = past;
                    _host.Store(now);
                    bool more = Print(now) != print;
                    Matched();
                    if (more) MarkDirty(); else _dirty = false;
                }
            }
            catch (CloudConflictException e)
            {
                _dirty = true;
                if (++_conflicts > MaxConflicts) { _conflicts = 0; WentOffline(e); } else conflict = true;
            }
            // Whether it arrived is not known: the next check finds out from its id.
            catch (Exception e) { _dirty = true; WentOffline(e); }
            _busy = false;
            if (conflict) { _checkAgain = false; await Check(); }
            else await Again();
        }

        /// <summary>
        /// The player asked to delete their cloud data. That is written down first, and from then on nothing is uploaded: a
        /// delete cut short by a lost connection or a closed game is finished later, never undone by the next sync. The game
        /// on this phone stays. True when it is done already.
        /// </summary>
        public async Task<bool> DeleteCloud()
        {
            if (!_cloud.Available || _host.Save == null) return false;
            _host.Switch = CloudSwitch.Deleting;
            _question = null;
            await Check();
            return _host.Switch == CloudSwitch.Off;
        }

        async Task Erase()
        {
            _busy = true;
            _retryAt = -1;
            Set(CloudState.Connecting);
            try
            {
                await _cloud.Delete();
                _host.Switch = CloudSwitch.Off;
                PlayerId = "";
                _lock = _unreadable = null;
                _dirty = _checkAgain = false;
                _pushAt = -1;
                LastSynced = 0;
                var old = _host.Save.meta;
                _host.Save.meta = new SaveMeta { revision = old.revision, savedAt = old.savedAt, deviceId = old.deviceId };
                Set(CloudState.Off);
                _host.Store(_host.Save);
            }
            catch (Exception e)
            {
                // After the delete, only writing the phone's save can fail; its next save does that again.
                if (_host.Switch == CloudSwitch.Off) _host.Log("Save not written: " + e.Message); else WentOffline(e);
            }
            _busy = false;
        }

        /// <summary>Cloud save on again after a finished delete, with a new account.</summary>
        public Task TurnOn()
        {
            if (_host.Switch != CloudSwitch.Off) return Task.CompletedTask;
            _host.Switch = CloudSwitch.On;
            return Check();
        }

        /// <summary>The Sync now button.</summary>
        public Task SyncNow() => Check();
    }
}

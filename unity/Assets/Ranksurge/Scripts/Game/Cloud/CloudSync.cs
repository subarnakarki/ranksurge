using System;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The game's side of cloud save: gives CloudEngine this phone's save, clock and dialogs, and words its state for
    /// Settings. The rules themselves are in Core/CloudEngine.cs, where two pretend phones test them.
    /// </summary>
    public static class CloudSync
    {
        static ICloudSaveBackend _backend = new LocalOnlyBackend();
        static CloudEngine _engine;

        /// <summary>Set by the cloud service's own assembly when it is built in (see Scripts/CloudUgs).</summary>
        public static ICloudSaveBackend Backend { get => _backend; set { _backend = value; _engine = null; } }

        static CloudEngine Engine => _engine ?? (_engine = new CloudEngine(new Host(), _backend));

        public static CloudState Status => Engine.Status;
        public static string PlayerId => Engine.PlayerId;
        /// <summary>Fired when Status changes, for the Settings row.</summary>
        public static event Action Changed;

        public static string Describe()
        {
            if (IsDeleting) return Status == CloudState.Offline ? "Your cloud data isn't deleted yet. It tries again when you're online." : "Deleting your cloud data…";
            switch (Status)
            {
                case CloudState.Off: return IsOff ? "Off. Your game is saved on this phone only." : Backend.Available ? "Not signed in" : "Saved on this phone only";
                case CloudState.Connecting: return "Connecting…";
                case CloudState.Saving: return "Saving to the cloud…";
                case CloudState.Offline: return "Offline, saved on this phone. It uploads when you're back online.";
                case CloudState.Waiting: return "Choose which save to keep";
                case CloudState.UpdateNeeded: return "Your cloud save is from a newer version. Update the game to use it. This phone's game is saved here.";
                case CloudState.Unreadable: return "Your cloud save can't be read. This phone's game is saved here.";
                default: return Engine.LastSynced > 0 ? $"Saved to the cloud at {CloudDialogs.Local(Engine.LastSynced):h:mm tt}" : "Saved to the cloud";
            }
        }

        const string OffKey = "cloud-off";
        static CloudSwitch Switch => Backend.Available ? (CloudSwitch)PlayerPrefs.GetInt(OffKey, 0) : CloudSwitch.On;
        /// <summary>The player deleted their cloud data here and hasn't turned cloud save on again.</summary>
        public static bool IsOff => Switch == CloudSwitch.Off;
        /// <summary>They asked for it and it isn't finished yet.</summary>
        public static bool IsDeleting => Switch == CloudSwitch.Deleting;
        public static bool Guest => Backend.Guest;
        public static void TurnOn() => Run(Engine.TurnOn());

        /// <summary>Deletes the account and its cloud save, now or as soon as that works.</summary>
        public static async void Delete()
        {
            bool done = false;
            try { done = await Engine.DeleteCloud(); } catch (Exception e) { Debug.LogException(e); }
            Chrome.Toast(done ? "Cloud data deleted. Your game is still on this phone." : "Deleting your cloud data. If you're offline, it finishes later.");
        }

        /// <summary>Signs in and settles which copy to keep. Safe to call again (for example from Settings).</summary>
        public static void Start() => Run(Engine.Check());
        public static void Visit() => Run(Engine.Visit());
        public static void Resume() => Run(Engine.Resume());
        public static void MarkDirty() => Engine.MarkDirty();
        public static void Flush() => Run(Engine.Flush());
        public static void Tick() => Run(Engine.Tick());

        /// <summary>The button in Settings: checks now, or offers the way out of a cloud copy that can't be read.</summary>
        public static void SyncNow()
        {
            if (Status != CloudState.Unreadable || IsDeleting) { Start(); return; }
            Chrome.Dialog("Replace the cloud save?", "The save in the cloud can't be read. You can put this phone's game there instead. The unreadable one is kept on this phone for 30 days, in case an update can read it.",
                "Replace", () => Run(Engine.ReplaceUnreadable()), "Not now");
        }

        /// <summary>The engine reports its own trouble; anything else that breaks in it must not vanish.</summary>
        static async void Run(Task task)
        {
            if (task.IsCompleted && !task.IsFaulted) return;
            try { await task; } catch (Exception e) { Debug.LogException(e); }
        }

        sealed class Host : ICloudHost
        {
            RectTransform _dialog;

            public PlayerSave Save => App.I == null ? null : App.I.Save;
            public float Clock => Time.unscaledTime;
            public long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            public CloudSwitch Switch
            {
                get => CloudSync.Switch;
                set { PlayerPrefs.SetInt(OffKey, (int)value); PlayerPrefs.Save(); }
            }
            public string DeviceId => SaveStore.DeviceId;
            public string ToJson(PlayerSave s) => JsonUtility.ToJson(s);
            public PlayerSave Read(string json) => SaveStore.Read(json);
            public void Store(PlayerSave s) => SaveStore.WriteQuiet(s);
            public void Keep(string json, bool chosen) => SaveStore.Kept30.Keep(json, NowMs, chosen);
            public void Log(string message) => Debug.LogWarning(message);
            public void StatusChanged() => Changed?.Invoke();

            /// <summary>Home, the title, and the guided start outside its fights (a player who reinstalled gets their game back there).
            /// Anywhere else, such as a fight, the answer waits for the next visit home.</summary>
            public bool CanInterrupt => App.I.ScreenName == nameof(HomeScreen) || App.I.ScreenName == nameof(TitleScreen) ||
                (TutorialFlow.Active && App.I.ScreenName != nameof(BattleScreen));

            // Gone with its screen, or closed with Back: the choice is then asked again on the next visit home.
            public bool Asking => _dialog != null;

            public void AskWhich(PlayerSave local, PlayerSave cloud, Action keepCloud, Action keepLocal) =>
                _dialog = CloudDialogs.Which(local, cloud, keepCloud, keepLocal);
            public void AskAccount(PlayerSave local, Action useHere, Action startNew) => _dialog = CloudDialogs.Account(local, useHere, startNew);

            public void Swap(PlayerSave next)
            {
                App.I.ReplaceSave(next);
                Chrome.Toast("Loaded your cloud save");
            }

            public void StartNew()
            {
                App.I.ResetSave();
                App.I.Show(new TitleScreen());
            }
        }
    }
}

using System;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Boots the game with no scene setup needed: camera, bloom, UI canvas, audio and the first screen.
    /// One instance lives for the whole session; screens are swapped with Show().
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        /// <summary>World units across the screen. Height follows the device aspect.</summary>
        public const float WorldWidth = 10.8f;

        public Camera Cam { get; private set; }
        public Canvas Canvas { get; private set; }
        /// <summary>Screen UI inside the safe area (notches and home bars).</summary>
        public RectTransform UiRoot { get; private set; }
        /// <summary>Full-screen UI root, for backgrounds that should run under the notch.</summary>
        public RectTransform UiFullRoot { get; private set; }
        public Transform World { get; private set; }
        public PlayerSave Save { get; private set; }

        float _timeScale = 1f;
        /// <summary>Battle speed (1 or 2). Hit-stop dips below it briefly and returns here.</summary>
        public float TimeScale { get => _timeScale; set { _timeScale = value; ApplyTime(); } }

        bool _paused;
        /// <summary>Stops game time (the battle's pause sheet) without losing the battle speed.</summary>
        public bool Paused { get => _paused; set { _paused = value; ApplyTime(); } }

        /// <summary>The one place game time is set: hit-stop, battle speed and pause all end here.</summary>
        public void ApplyTime() => Time.timeScale = _paused ? 0f : _timeScale;

        GameScreen _screen;
        Rect _safe;
        Vector2Int _res;
        Vector3 _camHome = new Vector3(0, 0, -10);
        Quaternion _camRot = Quaternion.identity;
        bool _persp;
        float _hFov = 45f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            new GameObject("Ranksurge").AddComponent<App>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Missions.Clock = () => LoginCalendar.Today;
            DontDestroyOnLoad(gameObject);
            ErrorReport.Init();
            Application.targetFrameRate = _frameRate = 60;
            Application.lowMemory += FreeMemory;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            UnityEngine.Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.vSyncCount = 0;
            // Skin with up to 4 bones per vertex at every quality level. The repo carries no
            // QualitySettings asset, so the build takes Unity's defaults, and the lower default
            // levels skin with 2 bones: a vertex blended across 3 or 4 bones (skirt hems, hips,
            // shoulders) then snaps to its 2 strongest and tears. The models are repaired and
            // measured at 4 bones (plans/2026-12-20-eira-odette-rerig.md).
            QualitySettings.skinWeights = SkinWeights.FourBones;

            SetupCamera();
            World = new GameObject("World").transform;
            DontDestroyOnLoad(World.gameObject);
            DontDestroyOnLoad(Fx.Root.gameObject);

            Canvas = MakeUi();
            Sfx.Init(gameObject);
            Music.Init(gameObject);
            VideoDownloads.Init(gameObject);
            PerfReadout.Init(gameObject);
            var stored = SaveStore.Load(out var save);
            Save = save;
            Art.LookOf = id =>
            {
                var look = Skins.LookOf(Save, id);
                // Kai's card changes with his rank: kai-d ... kai-s art (plans/art/style.md); E is the base look. Each rank's
                // look carries a trophy from a boss, so it waits for that boss to fall (plans/2026-12-19-kai-boss-inherited-ranks.md).
                if (id == "kai" && look == "" && Save?.kai != null) look = GameData.KaiRank(Save.cleared).ToLowerInvariant();
                return look == "e" ? "" : look;
            };
            // Kai's 3D model follows the same rank: kai-e ... kai-s (plans/2026-12-13-meshy-batch-1-import.md).
            HunterModels.KaiRank = () => Save?.kai != null ? GameData.KaiRank(Save.cleared) : "E";
            // A save that can't be read is never replaced on its own: the player chooses. Until then there is no save,
            // so nothing is written and nothing syncs.
            if (stored == SaveState.Unreadable || stored == SaveState.TooNew) { Show(new SaveTroubleScreen(stored)); return; }
            StartGame();
        }

        /// <summary>Opens the game on the loaded save. A new install drops straight into the guided first 10 minutes
        /// (the prologue cutscene); everyone else gets the title.</summary>
        void StartGame()
        {
            TutorialFlow.Boot(this);
            Show(Tutorial.Active(Save) ? TutorialFlow.Route() : new TitleScreen());
            CloudSync.Start();
        }

        /// <summary>The player's choice on the save trouble screen: a rescued save, or null for a new game.</summary>
        public void Recover(PlayerSave rescued)
        {
            Save = rescued ?? Progression.NewSave(storyStart: true);
            Persist();
            StartGame();
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            DontDestroyOnLoad(cam.gameObject);
            cam.orthographic = true;
            cam.transform.position = _camHome;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Ink;
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 160f;
            Cam = cam;
            FitCamera();
            try { PostFx.Setup(cam); }
            catch (Exception e) { Debug.LogWarning("Post effects unavailable: " + e.Message); }
        }

        void FitCamera()
        {
            // Squatter than 9:16 (tablets, open foldables): keep the 9:16 height and show more at the sides, like the canvas.
            float aspect = Mathf.Min((float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height), Ui.Reference.x / Ui.Reference.y);
            Cam.orthographicSize = WorldWidth / aspect * 0.5f;
            // In 3D the horizontal view stays fixed, so taller phones see more ground and sky, not less width.
            Cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(_hFov * 0.5f * Mathf.Deg2Rad) / Mathf.Max(0.1f, aspect)) * Mathf.Rad2Deg;
            var res = new Vector2Int(UnityEngine.Screen.width, UnityEngine.Screen.height);
            if (res != _res) PostFx.FitSharpness(res.x, res.y);
            _res = res;
        }

        /// <summary>Switches the world camera to perspective for a 3D scene. The horizontal field of view is kept on every phone shape.</summary>
        public void Camera3D(Vector3 position, Vector3 lookAt, float horizontalFov)
        {
            _persp = true;
            _hFov = horizontalFov;
            Cam.orthographic = false;
            FitCamera();
            SetCameraPose(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
        }

        /// <summary>This frame's shake, in the camera's own axes. The painted backdrop moves with it (CameraBackdrop).</summary>
        public Vector3 Shake { get; private set; }

        /// <summary>The open screen's name, for the performance readout.</summary>
        public string ScreenName => _screen != null ? _screen.GetType().Name : "";

        /// <summary>Moves the camera; shake is added on top every frame.</summary>
        public void SetCameraPose(Vector3 position, Quaternion rotation)
        {
            _camHome = position; _camRot = rotation;
            Shake = Vector3.zero;
            Cam.transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// The colour the camera clears to. A 3D arena sets its sky's top colour, so a tall phone that
        /// sees past the sky quad shows sky, not a black band under the header; each screen change resets it.
        /// </summary>
        public void SkyColor(Color c) { if (Cam != null) Cam.backgroundColor = c; }

        /// <summary>Back to the flat orthographic view used by menus.</summary>
        public void Camera2D()
        {
            _persp = false;
            Cam.orthographic = true;
            SetCameraPose(new Vector3(0, 0, -10), Quaternion.identity);
            FitCamera();
        }

        public bool Is3D => _persp;

        /// <summary>Half the visible world height (9.6 on a 9:16 phone, more on taller phones).</summary>
        public float HalfHeight => Cam.orthographicSize;

        /// <summary>The visible world width: WorldWidth on phones, more on a tablet. For art that must reach the edges.</summary>
        public float VisibleWidth => Cam.orthographicSize * 2f * Mathf.Max(0.1f, (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height));

        Canvas MakeUi()
        {
            var canvas = Ui.MakeCanvas("Canvas", 10);
            DontDestroyOnLoad(canvas.gameObject);
            Ui.EnsureEventSystem();
            UiFullRoot = Ui.Rect(canvas.transform, "Full").Fill();
            UiRoot = Ui.Rect(canvas.transform, "Safe").Fill();
            ApplySafeArea();
            return canvas;
        }

        void ApplySafeArea()
        {
            var sa = UnityEngine.Screen.safeArea;
            _safe = sa;
            float w = Mathf.Max(1, UnityEngine.Screen.width), h = Mathf.Max(1, UnityEngine.Screen.height);
            float x0 = sa.xMin, x1 = sa.xMax;
            if (Ui.Wide(w, h))
            {
                // A 1080 wide column in the middle of the safe area.
                float column = Mathf.Min(sa.width, Ui.Reference.x * h / Ui.Reference.y), mid = (x0 + x1) / 2;
                x0 = mid - column / 2; x1 = mid + column / 2;
            }
            UiRoot.anchorMin = new Vector2(x0 / w, sa.yMin / h);
            UiRoot.anchorMax = new Vector2(x1 / w, sa.yMax / h);
            UiRoot.offsetMin = UiRoot.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (UnityEngine.Screen.safeArea != _safe) ApplySafeArea();
            if (UnityEngine.Screen.width != _res.x || UnityEngine.Screen.height != _res.y)
            {
                FitCamera();
                foreach (var s in FindObjectsOfType<CanvasScaler>()) Ui.FitCanvas(s);
                ApplySafeArea();
            }
            PaceFrames();
            // Screens may move the camera in Tick; shake goes on top afterwards.
            _screen?.Tick(Time.deltaTime);
            CloudSync.Tick();
            ErrorReport.Tick();
            Shake = Fx.ShakeOffset(Time.unscaledDeltaTime);
            Cam.transform.SetPositionAndRotation(_camHome + _camRot * Shake, _camRot);
            // During the guided steps Back does nothing, except where a screen routes it safely (TutorialBack).
            // An overlay with its own Back (item details, item list) closes first, top one only.
            if (Input.GetKeyDown(KeyCode.Escape)) { if (OverlayBack.CloseTop(UiFullRoot) || OverlayBack.CloseTop(UiRoot)) { } else if (TutorialFlow.Active) _screen?.TutorialBack(); else _screen?.Back(); }
        }

        int _frameRate;
        float _lastTouch;
        /// <summary>Home left alone this long drops to 30 frames a second, so a phone lying on the table stays cool.</summary>
        public const float IdleSeconds = 20f;

        void PaceFrames()
        {
            if (Input.touchCount > 0 || Input.anyKey || !(_screen is HomeScreen)) _lastTouch = Time.unscaledTime;
            int want = Time.unscaledTime - _lastTouch > IdleSeconds ? 30 : 60;
            if (want != _frameRate) Application.targetFrameRate = _frameRate = want;
        }

        int _battles;
        /// <summary>After this many battles, the portraits, backdrops and models no longer on screen are let go.</summary>
        const int BattlesPerTidy = 4;

        /// <summary>Lets go of loaded art nobody is showing. It stalls for a moment, so it runs as a screen opens, or when
        /// Android says memory is short.</summary>
        static void FreeMemory()
        {
            Art.ForgetPainted();
            Resources.UnloadUnusedAssets();
        }

        void OnApplicationPause(bool paused)
        {
            NightPostPage.Stamp();
            if (!paused) { (_screen as HomeScreen)?.NightPost(); CloudSync.Resume(); return; }
            PlayerPrefs.Save(); // Android may end a paused game without a quit
            Persist(); CloudSync.Flush(); ErrorReport.Flush();
        }
        void OnApplicationQuit() { NightPostPage.Stamp(); Persist(); CloudSync.Flush(); ErrorReport.Flush(); }

        /// <summary>Writes the save on this phone, and queues an upload to the cloud copy when something changed.</summary>
        public void Persist() { if (Save != null && SaveStore.Write(Save)) CloudSync.MarkDirty(); }

        /// <summary>Swaps in a save from the cloud and reopens the current place so every screen shows it.</summary>
        public void ReplaceSave(PlayerSave next)
        {
            Save = next;
            SaveStore.WriteQuiet(next);
            Show(Tutorial.Active(next) && !(_screen is TitleScreen) ? TutorialFlow.Route()
                : _screen is TitleScreen ? (GameScreen)new TitleScreen() : new HomeScreen());
        }

        /// <summary>Replaces the current screen. Clears world objects, effects and UI of the old one.</summary>
        public void Show(GameScreen next)
        {
            // Showing the same place again (after a claim, an upgrade...) keeps each list where the player left it.
            var leaving = _screen;
            var place = _screen?.Place;
            var lists = place != null && next.Place == place ? Scroll.Read(UiRoot) : null;
            StopAllCoroutines();
            _paused = false;
            TimeScale = 1f;
            // A screen that opened only half may fail to close as well; the next one must still open.
            try { _screen?.Close(); }
            catch (Exception e) { Debug.LogException(e); }
            Fx.ClearAll();
            // A bloom pulse stopped half way would leave the whole game too bright.
            PostFx.Reset();
            Ui.Clear(World);
            Ui.Clear(UiRoot);
            Ui.Clear(UiFullRoot);
            if (_persp) Camera2D();
            SkyColor(Palette.Ink);
            _screen = next;
            Music.Play(next.Song);
            try { next.Open(this); }
            catch (Exception e) { OpenFailed(next, e); return; }
            // A screen may send the player on as it opens; its lists are then not this one's.
            if (lists != null && _screen == next) Scroll.Write(UiRoot, lists);
            if (leaving is BattleScreen && !(_screen is BattleScreen) && ++_battles % BattlesPerTidy == 0) FreeMemory();
        }

        float _failedAt = -100f;

        /// <summary>
        /// A screen broke while opening. Records why, tells the player and goes home instead of leaving a half-built screen.
        /// If home itself breaks, or it happens again at once, the title is next, and it waits for a tap: this can't loop.
        /// </summary>
        void OpenFailed(GameScreen next, Exception e)
        {
            Debug.LogException(e);
            if (_screen != next) return; // it had already sent the player on to a screen that works
            bool again = Time.unscaledTime - _failedAt < 10f;
            _failedAt = Time.unscaledTime;
            Chrome.Toast("That screen couldn't open. Your progress is safe.", Palette.GoldLight);
            if (Save == null)
            {
                // The save trouble screen itself broke. There is no game to go to, so the way on is trying again.
                void Again() => Show(next);
                Chrome.Dialog("Something went wrong", "Your save is still on this phone and nothing has been erased.", "Try again", Again, null, closed: Again);
                return;
            }
            if (next is TitleScreen) return;
            Show(again || next is HomeScreen || TutorialFlow.Active ? (GameScreen)new TitleScreen() : new HomeScreen());
        }

        /// <summary>Starts a fresh save (used by Settings).</summary>
        public void ResetSave()
        {
            // Keep the account and its place in the revision count, so the new game replaces the cloud copy too.
            var old = Save?.meta ?? new SaveMeta();
            Save = Progression.NewSave(storyStart: true);
            SaveSync.Inherit(Save, old);
            // A new game is a new install for the guide: stamp the time and log first_boot before it starts (Boot persists).
            TutorialFlow.Boot(this);
        }

        /// <summary>
        /// Puts in a save from a backup code or the kept-aside copy. Keeps this phone's account and place in the revision
        /// count, so the loaded save replaces the cloud copy too, then reopens the town. The game it replaces is kept for
        /// 30 days, in the place of the kept save it came from (<paramref name="keptSlot"/>) if any; when the phone can't keep it, nothing changes and this is false.
        /// </summary>
        public bool ImportSave(PlayerSave next, int keptSlot = -1)
        {
            try
            {
                if (Save != null && SaveSync.HasProgress(Save)) SaveStore.Kept30.Keep(JsonUtility.ToJson(Save), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), true, keptSlot);
                else if (keptSlot >= 0) SaveStore.Kept30.Clear(keptSlot);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save could not be kept aside: " + e.Message);
                Chrome.Toast("This phone has no room to keep your current game, so nothing was changed");
                return false;
            }
            SaveSync.Inherit(next, Save?.meta);
            Save = next;
            Persist();
            PlayerPrefs.Save(); // also when the save itself had not changed: the kept copies did
            Show(Tutorial.Active(next) ? TutorialFlow.Route() : new HomeScreen());
            return true;
        }

        /// <summary>World point to a position inside the safe-area UI root.</summary>
        public Vector2 WorldToUi(Vector3 world)
        {
            var sp = Cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(UiRoot, sp, null, out var local);
            return local;
        }

        /// <summary>
        /// World point to an anchored position at the centre of a UI rect (as used by AtC(0.5, 0.5, ...)).
        /// Works for the orthographic and the 3D camera. False when the point is behind the camera.
        /// </summary>
        public bool WorldToRect(Vector3 world, RectTransform rect, out Vector2 pos)
        {
            var sp = Cam.WorldToScreenPoint(world);
            // The canvas is an overlay in the game; the capture tests draw it through the camera instead.
            var canvas = Canvas;
            var uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, sp, uiCam, out var local);
            pos = local - rect.rect.center;
            return sp.z > 0;
        }
    }

    /// <summary>A full-screen view. World objects go under World, UI under Ui; both are cleared on Show.</summary>
    public abstract class GameScreen
    {
        protected App App;
        protected RectTransform Root => App.UiRoot;
        protected RectTransform FullRoot => App.UiFullRoot;
        protected Transform World => App.World;
        protected PlayerSave Save => App.Save;

        public void Open(App app) { App = app; Build(); }
        /// <summary>Names what is on screen. Showing the same place again keeps its lists where they were.</summary>
        public virtual string Place => GetType().Name;
        /// <summary>The music for this screen.</summary>
        public virtual Music.Track Song => Music.Track.City;
        protected abstract void Build();
        public virtual void Tick(float dt) { }
        public virtual void Close() { }
        public virtual void Back() { }
        /// <summary>Back while the tutorial runs. Off by default so a guided step can't be left by accident.</summary>
        public virtual void TutorialBack() { }
    }

    /// <summary>Stores the save in PlayerPrefs as JSON. A save that can't be read is kept aside and the player is asked.</summary>
    public static class SaveStore
    {
        /// <summary>The PlayerPrefs key that holds the save (the capture test puts the old one back afterwards).</summary>
        public const string Key = "ranksurge.save.v1";
        const string DeviceKey = "ranksurge.device";

        /// <summary>A random id for this install, so a save can tell which phone last wrote it.</summary>
        public static string DeviceId
        {
            get
            {
                var id = PlayerPrefs.GetString(DeviceKey, "");
                if (string.IsNullOrEmpty(id)) { id = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString(DeviceKey, id); }
                return id;
            }
        }

        static string Get(string key) => PlayerPrefs.GetString(key, "");
        static void Put(string key, string value) { if (value == "") PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); }

        static readonly SaveVault Vault = new SaveVault(Key, Get, Put, JsonUtility.FromJson<PlayerSave>);

        /// <summary>
        /// Saves another copy replaced, kept for 30 days so Settings can bring them back. Not written to the phone's storage
        /// on its own: the save that takes over is stored right after, and both reach it in one write. A phone that dies in
        /// between has the old state or the new one, never half of each.
        /// </summary>
        public static readonly SaveKeeper Kept30 = new SaveKeeper(Key, Get, (k, v) => { if (v == "") PlayerPrefs.DeleteKey(k); else PlayerPrefs.SetString(k, v); });

        /// <summary>Text to a save this game can play. Throws NewerSaveException or another RulesException.</summary>
        public static PlayerSave Read(string json) => Vault.Read(json);

        /// <summary>
        /// Loads the stored save, or makes a new one on a first start. When there is a save that can't be used, the result
        /// says why, <paramref name="save"/> is null and nothing stored is overwritten (see SaveVault).
        /// </summary>
        public static SaveState Load(out PlayerSave save)
        {
            var state = Vault.Load(out save);
            if (state == SaveState.Unreadable || state == SaveState.TooNew) { Debug.LogWarning("Save not loaded: " + state); return state; }
            if (state == SaveState.None) save = Progression.NewSave(storyStart: true);
            // Outside the reading: a phone that can't write now must not make a good save look broken.
            try { Write(save); }
            catch (Exception e) { Debug.LogWarning("Save could not be written: " + e.Message); }
            return state;
        }

        /// <summary>The save from the last launch that worked, or null.</summary>
        public static PlayerSave LastGood() => Vault.LastGood();

        /// <summary>Writes the save if it changed since the last write, stamping a new revision. True when it changed.</summary>
        public static bool Write(PlayerSave s)
        {
            if (JsonUtility.ToJson(s) == PlayerPrefs.GetString(Key, "")) return false;
            SaveSync.Stamp(s, DeviceId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            WriteQuiet(s);
            return true;
        }

        /// <summary>A backup code for the save, to copy somewhere safe.</summary>
        public static string ToCode(PlayerSave s) => SaveCode.Encode(JsonUtility.ToJson(s));

        /// <summary>Reads a backup code into a save. Throws RulesException when the code or the save in it is bad.</summary>
        public static PlayerSave FromCode(string code) => Vault.Read(SaveCode.Decode(code));

        /// <summary>True when an earlier save could not be read and was kept aside.</summary>
        public static bool HasBroken => Vault.HasBroken;

        /// <summary>The save that was kept aside, if it can be read now (a newer version may know how). Null if not.</summary>
        public static PlayerSave ReadBroken(out int slot) => Vault.ReadBroken(out slot);

        public static void ClearBroken(int slot) => Vault.ClearBroken(slot);

        /// <summary>False when the save that couldn't be read exists only as the stored one, so a new game would erase it.</summary>
        public static bool Kept => Vault.Kept;

        /// <summary>Writes the save as it is, with no new revision (after a sync).</summary>
        public static void WriteQuiet(PlayerSave s)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
    }
}

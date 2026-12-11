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
        public float TimeScale { get => _timeScale; set { _timeScale = value; Time.timeScale = value; } }

        GameScreen _screen;
        Rect _safe;
        Vector2Int _res;
        Vector3 _camHome = new Vector3(0, 0, -10);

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
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            UnityEngine.Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.vSyncCount = 0;

            SetupCamera();
            World = new GameObject("World").transform;
            DontDestroyOnLoad(World.gameObject);
            DontDestroyOnLoad(Fx.Root.gameObject);

            Canvas = MakeUi();
            Sfx.Init(gameObject);
            Save = SaveStore.Load();
            Show(new TitleScreen());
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
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            Cam = cam;
            FitCamera();
            try { PostFx.Setup(cam); }
            catch (Exception e) { Debug.LogWarning("Post effects unavailable: " + e.Message); }
        }

        void FitCamera()
        {
            float aspect = (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height);
            Cam.orthographicSize = WorldWidth / aspect * 0.5f;
            _res = new Vector2Int(UnityEngine.Screen.width, UnityEngine.Screen.height);
        }

        /// <summary>Half the visible world height (9.6 on a 9:16 phone, more on taller phones).</summary>
        public float HalfHeight => Cam.orthographicSize;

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
            UiRoot.anchorMin = new Vector2(sa.xMin / w, sa.yMin / h);
            UiRoot.anchorMax = new Vector2(sa.xMax / w, sa.yMax / h);
            UiRoot.offsetMin = UiRoot.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (UnityEngine.Screen.safeArea != _safe) ApplySafeArea();
            if (UnityEngine.Screen.width != _res.x || UnityEngine.Screen.height != _res.y) FitCamera();
            Cam.transform.position = _camHome + Fx.ShakeOffset(Time.unscaledDeltaTime);
            _screen?.Tick(Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Escape)) _screen?.Back();
        }

        void OnApplicationPause(bool paused) { if (paused) Persist(); }
        void OnApplicationQuit() => Persist();

        public void Persist() { if (Save != null) SaveStore.Write(Save); }

        /// <summary>Replaces the current screen. Clears world objects, effects and UI of the old one.</summary>
        public void Show(GameScreen next)
        {
            StopAllCoroutines();
            TimeScale = 1f;
            _screen?.Close();
            Fx.ClearAll();
            Ui.Clear(World);
            Ui.Clear(UiRoot);
            Ui.Clear(UiFullRoot);
            _screen = next;
            next.Open(this);
        }

        /// <summary>Starts a fresh save (used by Settings).</summary>
        public void ResetSave()
        {
            Save = Progression.NewSave();
            Persist();
        }

        /// <summary>World point to a position inside the safe-area UI root.</summary>
        public Vector2 WorldToUi(Vector3 world)
        {
            var sp = Cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(UiRoot, sp, null, out var local);
            return local;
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
        protected abstract void Build();
        public virtual void Tick(float dt) { }
        public virtual void Close() { }
        public virtual void Back() { }
    }

    /// <summary>Stores the save in PlayerPrefs as JSON. A broken save is kept aside and a new one started.</summary>
    public static class SaveStore
    {
        const string Key = "ranksurge.save.v1";

        public static PlayerSave Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var s = JsonUtility.FromJson<PlayerSave>(json);
                    if (s != null && s.team != null && s.team.Count == Progression.TeamSize) { Progression.Validate(s); return s; }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save could not be read, starting fresh: " + e.Message);
                    PlayerPrefs.SetString(Key + ".broken", json);
                }
            }
            var fresh = Progression.NewSave();
            Write(fresh);
            return fresh;
        }

        public static void Write(PlayerSave s)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
    }
}

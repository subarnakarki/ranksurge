// The parts of the game that the previewed screens touch but that need the real engine: the app itself, 3D, sound, saving.
using System; using System.Collections.Generic; using Ranksurge.Core; using UnityEngine; using UnityEngine.UI;
namespace Ranksurge.Game
{
    public abstract class GameScreen
    {
        protected App App; protected RectTransform Root => App.UiRoot; protected RectTransform FullRoot => App.UiFullRoot; protected Transform World => App.World; protected PlayerSave Save => App.Save;
        public void Open(App app) { App = app; Build(); } public virtual string Place => GetType().Name; public virtual Music.Track Song => Music.Track.City; protected abstract void Build(); public virtual void Tick(float dt) { } public virtual void Close() { } public virtual void Back() { } public virtual void TutorialBack() { }
    }
    public class App : MonoBehaviour
    {
        public static App I; public RectTransform UiRoot, UiFullRoot; public Transform World; public PlayerSave Save; public GameScreen Current; public float HalfHeight = 9.6f, VisibleWidth = 10.8f;
        /// <summary>The 3D camera a screen asked for and who stands in the world: draw.js puts the hunters' pictures where the models would stand.</summary>
        public static (Vector3 from, Vector3 at, float fov)? View; public static readonly List<(string key, float height, Transform root)> Bodies = new List<(string, float, Transform)>(); public static string Backdrop; public Camera Cam = new Camera();
        public void Camera3D(Vector3 from, Vector3 at, float fov) => View = (from, at, fov); public void SetCameraPose(Vector3 p, Quaternion r) => View = (p, p + r * Vector3.forward, View?.fov ?? 26); public void Persist() { }
        public void Show(GameScreen s) { Current?.Close(); View = null; Bodies.Clear(); Ui.Clear(UiRoot); Ui.Clear(UiFullRoot); Current = s; s.Open(this); }
    }
    public static class Music { public enum Track { City, Battle, Title, Boss, Home } }
    public class UnitView { }
    public class Arena { public Arena(Transform t, int d, int stage = 0, string backdrop = null) { App.Backdrop = backdrop; }
        static string[][] _names; /// <summary>Read from the game's own table, so it can't go stale.</summary>
        public static string StageName(int d, int b) => (_names ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Text.RegularExpressions.Regex.Matches(System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(Resources.Folder + "/../Ranksurge/Scripts/Game/Arena.cs"), @"StageNames =\s*\{(.*?)\};", System.Text.RegularExpressions.RegexOptions.Singleline).Value, @"new\[\] \{(.*?)\}"), m => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Text.RegularExpressions.Regex.Matches(m.Value, "\"(.*?)\""), q => q.Groups[1].Value)))))[d][b];
        public void Tick(float dt, UnitView[] u) { } }
    public class Hunter3D { public static bool Has(string k) => true; public Hunter3D(Transform t, string key, Color c, float h) { App.Bodies.Add((key, h, t)); } public void Wear(object skin) { } public void Tick(float t, float m) { } public void PlayVictory() { } }
    public sealed class HomeCameraPad : MonoBehaviour { public Action<float> Swing, Zoom, Tilt; public Action<bool> Hold; public Action<Vector2> Tap; }
    public static class CameraBackdrop { public static IList<Vector3> Live; }
    public static class Toasts { public static string Last; public static void Show(string t, Color c) => Last = t; }
        public static class Sfx { public static string Click = "", Stun = "", Equip = "", Coin = "", LevelUp = "", Shield = "", Ult = "", Reveal = "", RevealBig = "", Defeat = "", Whoosh, Victory = ""; public static void Play(string c, float v = 1, float p = 1) { } }
    public sealed class EnergyClock : MonoBehaviour { public void Bind(PlayerSave s, Text t, Func<PlayerSave, long, string> f) { } }
    public static class Fx { public const int OrderBack = 0; } public static class EnergySheet { public static void Short(PlayerSave s, int need, int times, int can, Action<int> go) { } public static void Open(PlayerSave s, Action done = null) { } } public static class LoginCalendar { public static string Today => "2026-12-24"; public static bool Ready = true; public static void Open(Action closed = null) { } } public static class ItemDetail { public static void Open(params object[] a) { } public static void Show(params object[] a) { } }
    public static class Guide { public const int MapIntro = 1, AfterFirstWin = 8, TeamIntro = 32, ArenaIntro = 64, HomeIntro = 128; public static bool Once(int step, string title, string body, RectTransform focus = null, bool top = false, Action done = null) => false; public static bool NextTip(Action done = null) => true; }
    public static class CloudSync { public enum State { Off, Waiting } public static State Status => State.Off; public static void Visit() { } }
    public static class TutorialPrompt { public static void Show(string who, string words, RectTransform at, Action done, bool top = false, List<RectTransform> avoid = null) { } } public static class RepeatResult { public static void Open(params object[] a) { } }
    public static class TutorialFlow { public static bool AutoPlay => false; public static bool Active => false; public static TutorialPacing Pacing => new TutorialPacing(); public static long Now => 0; public static void MarkCoveredGuides(PlayerSave s) { } public static void Go() { } public static System.Collections.IEnumerator After(float s, Action a) { yield break; } }
    
    public static class RankLook { public static int ForKey(PlayerSave s, string k) => 1; } public static class UiRankLook { public static void Add(params object[] a) { } }
    public static class Share { public static bool Can => true; public static void Picture(RectTransform what, string title) { } }
    public class Blank : GameScreen { protected override void Build() { Ui.Text(Root, "(" + GetType().Name + ")", 60, Color.white).rectTransform.Fill(); } }
    public class ArenaScreen : Blank { } public class ExpeditionsScreen : Blank { } public class ShardShopScreen : Blank { } public class HandbookScreen : Blank { public HandbookScreen(params object[] a) { } public HandbookScreen(Func<GameScreen> a) { } } public class SettingsScreen : Blank { public SettingsScreen(Func<GameScreen> a) { } }
    public class BattleScreen : Blank { public BattleScreen(int d, int b, IEnumerable<OathId> o = null, Difficulty t = Difficulty.Normal) { } } public class CutsceneScreen : Blank { public CutsceneScreen(string id, Func<GameScreen> next) { } public static void PlayOnce(string id, Func<GameScreen> next) { } }
    public class RecruitScreen : Blank { } public class SkinPreviewScreen : Blank { public SkinPreviewScreen(params object[] a) { } } public class WardrobeScreen : Blank { public WardrobeScreen(params object[] a) { } }
}

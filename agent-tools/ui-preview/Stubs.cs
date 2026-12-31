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
        public static (Vector3 from, Vector3 at, float fov)? View; public static readonly List<(string key, float height, Transform root)> Bodies = new List<(string, float, Transform)>(); public static string Backdrop; public Camera Cam = new GameObject("camera").AddComponent<Camera>(); public bool Is3D => true; public float TimeScale = 1; public bool WorldToRect(Vector3 p, RectTransform r, out Vector2 at) { var v = Cam.WorldToScreenPoint(p); at = v; return v.z > 0; }
        public void Camera3D(Vector3 from, Vector3 at, float fov) { View = (from, at, fov); Cam.aspect = 1080 / ((RectTransform)transform).sizeDelta.y; Cam.fieldOfView = 2 * MathF.Atan(MathF.Tan(fov / 114.59156f) / Cam.aspect) * 57.29578f; SetCameraPose(from, Quaternion.LookRotation(at - from)); } public void SetCameraPose(Vector3 p, Quaternion r) => Cam.transform.SetPositionAndRotation(p, r); public void Persist() { } public bool Paused; public bool ImportSave(PlayerSave s, int keptSlot = -1) => true; public void ResetSave() { } public string ScreenName => Current?.GetType().Name ?? "";
        public void Show(GameScreen s) { Current?.Close(); View = null; Bodies.Clear(); Ui.Clear(UiRoot); Ui.Clear(UiFullRoot); Current = s; s.Open(this); }
    }
    public static class Music { public static void Release(object o) { } public static void BattleOver() { } public static void BattleEnd(bool won) { } public static void PlayOurs() { } public static void Dip(object o, float a) { } public static bool PlayersOwn => false; public static void Play(params object[] a) { } public enum Track { City, Battle, Title, Boss, Home } }
     public static class PerfReadout { public const int Taps = 7; public static bool On; public static void Toggle(){} public static bool Shown { get; set; } } public static class TutorialPacingAsset { public static TutorialPacing Load() => new TutorialPacing(); }
    public sealed partial class Arena { public bool Painted => App.Backdrop != null; public Color UnitTint => Color.white; public Color FogColor => Color.black; public static Quaternion StanceFacing(Vector3 f, bool e, bool a) => Quaternion.identity; public Arena(Transform t, int d, int stage = 0, string backdrop = null) { App.Backdrop = backdrop; }
        static string[][] _names; /// <summary>Read from the game's own table, so it can't go stale.</summary>
        public static string StageName(int d, int b) => (_names ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Text.RegularExpressions.Regex.Matches(System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(Resources.Folder + "/../Ranksurge/Scripts/Game/Arena.cs"), @"StageNames =\s*\{(.*?)\};", System.Text.RegularExpressions.RegexOptions.Singleline).Value, @"new\[\] \{(.*?)\}"), m => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Text.RegularExpressions.Regex.Matches(m.Value, "\"(.*?)\""), q => q.Groups[1].Value)))))[d][b];
        public void Tick(float dt, IEnumerable<UnitView> u) { } }
    public class Hunter3D : Body3D { public static bool Has(string k) => true; public Hunter3D(Transform t, string key, Color c, float h) { App.Bodies.Add((key, h, t)); } public void Wear(object skin) { } public void Tick(float t, float m) { } }
    public sealed class HomeCameraPad : MonoBehaviour { public Action<float> Swing, Zoom, Tilt; public Action<bool> Hold; public Action<Vector2> Tap; }
    public static class CameraBackdrop { public static IList<Vector3> Live; }
    public static class Toasts { public static string Last; public static void Show(string t, Color c) => Last = t; }
        public static class Sfx { public static string Turn, Soak, Ready, Poison, HeavyHit, Good, Fire, Fallen, Crit, Boom, Bad, Click = "", Stun = "", Equip = "", Coin = "", LevelUp = "", Shield = "", Ult = "", Reveal = "", RevealBig = "", Defeat = "", Whoosh, Victory = ""; public static void Play(string c, float v = 1, float p = 1) { } }
    public static class Fx { public const int OrderBack = 0, OrderFx = 1, OrderUnits = 2; public static System.Collections.IEnumerator Prewarm() { yield break; } public static System.Collections.IEnumerator HitStop(float s) { yield break; } public static void Misses(params object[] a) { } public enum Kind { Spark, Ember, Glow, Smoke } public static SpriteRenderer GlowSprite(params object[] a) => new GameObject("glow").AddComponent<SpriteRenderer>(); public static void Burst(params object[] a) { } public static void Flash(params object[] a) { } public static void Shake(float a) { } } public static class PostFx { public static System.Collections.IEnumerator Pulse(float a, float b) { yield break; } } public static class Volumes { public static float Music = 0.7f, Effects = 0.7f, Voices = 1; } public static class Haptics { public static void Play(Buzz b) { } } public static class ErrorReport { public static int Count => 0; public static string BuildLine => "Build 218"; public static string Text() => ""; } public static class SaveStore { static readonly Dictionary<string, string> _kept = new Dictionary<string, string>(); static readonly System.Text.Json.JsonSerializerOptions _fields = new System.Text.Json.JsonSerializerOptions { IncludeFields = true }; public static string Json(PlayerSave s) => System.Text.Json.JsonSerializer.Serialize(s, _fields); public static PlayerSave Read(string s) => System.Text.Json.JsonSerializer.Deserialize<PlayerSave>(s, _fields); public static readonly SaveKeeper Kept30 = new SaveKeeper("k", k => _kept.TryGetValue(k, out var v) ? v : "", (k, v) => _kept[k] = v); public static bool HasBroken => false; public static string ToCode(PlayerSave s) => ""; public static PlayerSave FromCode(string s) => null; public static PlayerSave ReadBroken(out int i) { i = 0; return null; } public static void ClearBroken(int i) { } } 

    public static class CloudServer { public static bool Available => false; public static void Test() { } }
    public static class CloudSync { public static CloudState Status => CloudState.Synced; public static void SyncNow() { } public static bool IsOff, IsDeleting, Guest = true; public static void TurnOn() { IsOff = false; Changed?.Invoke(); } public static void Delete() { IsOff = true; Changed?.Invoke(); } public static void Visit() { } public static event Action Changed; public static class Backend { public static bool Available => true; } public static void Start() { } public static string Describe() => "Saved to the cloud just now"; public static string PlayerId = "a1b2c3d4e5"; }
    

    
    public class RankLook { public void Tick(params object[] a) { } public static int ForKey(PlayerSave s, string k) => 1; public static int EchoStars(int s) => s; public static int KaiStars(int s) => s; public static float RimBoost(int s) => 1; public static RankLook Attach(params object[] a) => null; } public static class UiRankLook { public static void Add(params object[] a) { } }
    public static class Share { public static bool Can => true; public static void Picture(RectTransform what, string title) { } }
    public class Blank : GameScreen { protected override void Build() { Ui.Text(Root, "(" + GetType().Name + ")", 60, Color.white).rectTransform.Fill(); } }

    public class BattleScreenX : Blank {   } public class CutsceneScreen : Blank { public CutsceneScreen(string id, Func<GameScreen> next) { } public static void PlayOnce(string id, Func<GameScreen> next) { } public static void ToFight(params object[] a) { } }
    public static class VideoDownloads { public static bool Shown, HasFiles, Stuck; public static bool AskOnce() => false; public static string Describe() => !Shown ? null : HasFiles ? "31 MB on this phone" : "31 MB, waiting for Wi-Fi"; public static void Delete() { HasFiles = false; } public static void Download() { HasFiles = true; } }
    

    // ---------- the fight: models that only stand there, and effects that only land their hits ----------
    public class Body3D
    {
        public readonly Transform Root = new GameObject("body").transform; public List<Renderer> Renderers = new List<Renderer>(), GearRenderers = new List<Renderer>(), PropRenderers = new List<Renderer>(); public string Key; public bool CanCheer => false; public float DeathFall => 0;
        public void SetActive(bool on) { } public float ImpactDelay(SkillSlot s) => 0; public bool RangedClip(SkillSlot s) => false; public void PlayAttack(params object[] a) { } public void PlaySkill(params object[] a) { } public void PlayUltimate(params object[] a) { } public void PlayHit(params object[] a) { } public void PlayDeath(params object[] a) { } public void PlayVictory() { }
    }
    /// <summary>Every monster is drawn from its painting, on the feet and at the height the fight gives its model.</summary>
    public class MonsterModel3D : Body3D { public MonsterModel3D(Transform t, string key, Color c, float h) { } public void Tick(float a, float b) { } }
    public class Monster3D : Body3D { public static bool Has(string k) => true; public Monster3D(Transform t, string key, bool boss, Color c, float h) { App.Bodies.Add((boss ? "boss:" + key : "monster:" + key, h, t)); } public void Tick(params object[] a) { } }
    public static class MonsterModels { public static string KeyFor(string d, bool b) => null; public static string ResourcePath(string k) => k; public static float Reach(string k) => 0; }
    public static class HunterModels { public static int KaiRank() => 1; }
    public interface IFxUnit { Vector3 Center { get; } Vector3 Top { get; } Vector3 Feet { get; } Transform Body { get; } bool IsEnemy { get; } }
    public static class SkillFx
    {
        public static Func<IEnumerable<IFxUnit>> Field; public static Action<int> WithLayer(string who, object t, Color c, Action<int> hit) => hit; public static void Aura(string id, object v, float dt, ref float t) { } public static System.Collections.IEnumerator Death(params object[] a) { yield break; }
        public static System.Collections.IEnumerator Play(string fx, SkillKind k, bool ult, IFxUnit a, List<IFxUnit> t, Color c, Action<int> impact) { for (int i = 0; i < t.Count; i++) impact(i); yield break; }
    }
}

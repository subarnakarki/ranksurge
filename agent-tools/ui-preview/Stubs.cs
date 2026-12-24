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
        /// <summary>The 3D camera a screen asked for: draw.js uses it to put the hunter's picture where the model would stand.</summary>
        public static (Vector3 from, Vector3 at, float fov)? Cam; public static (string key, float height)? Body; public static string Backdrop;
        public void Camera3D(Vector3 from, Vector3 at, float fov) => Cam = (from, at, fov); public void Persist() { }
        public void Show(GameScreen s) { Current?.Close(); Cam = null; Body = null; Ui.Clear(UiRoot); Ui.Clear(UiFullRoot); Current = s; s.Open(this); }
    }
    public static class Music { public enum Track { City, Battle, Title, Boss, Home } }
    public class UnitView { }
    public class Arena { public Arena(Transform t, int d, int stage = 0, string backdrop = null) { App.Backdrop = backdrop; } public void Tick(float dt, UnitView[] u) { } }
    public class Hunter3D { public static bool Has(string k) => true; public Hunter3D(Transform t, string key, Color c, float h) { App.Body = (key, h); } public void Wear(object skin) { } public void Tick(float t, float m) { } public void PlayVictory() { } }
    public sealed class HomeCameraPad : MonoBehaviour { public Action<float> Swing, Zoom; }
    public static class Toasts { public static string Last; public static void Show(string t, Color c) => Last = t; }
        public static class Sfx { public static string Click = "", Stun = "", Equip = "", Coin = "", LevelUp = "", Shield = "", Ult = "", Reveal = ""; public static void Play(string c, float v = 1, float p = 1) { } }
    public sealed class Pulse : MonoBehaviour { public float amount, speed, min, max; } public sealed class EnergyClock : MonoBehaviour { public void Bind(PlayerSave s, Text t, Func<PlayerSave, long, string> f) { } }
    public static class Fx { public const int OrderBack = 0; } public static class EnergySheet { public static void Open(PlayerSave s, Action done) { } } public static class LoginCalendar { public static string Today => "2026-12-24"; } public static class ItemDetail { public static void Open(params object[] a) { } public static void Show(params object[] a) { } }
    public static class Guide { public const string TeamIntro = ""; public static void Once(string id, string title, string text, bool top = false) { } }
    public static class RankLook { public static int ForKey(PlayerSave s, string k) => 1; } public static class UiRankLook { public static void Add(params object[] a) { } }
    public class Blank : GameScreen { protected override void Build() { Ui.Text(Root, "(" + GetType().Name + ")", 60, Color.white).rectTransform.Fill(); } }
    public class HomeScreen : Blank { } public class WorldMapScreen : Blank { } public class RecruitScreen : Blank { } public class MissionsScreen : Blank { } public class SkinPreviewScreen : Blank { public SkinPreviewScreen(params object[] a) { } } public class WardrobeScreen : Blank { public WardrobeScreen(params object[] a) { } }
}

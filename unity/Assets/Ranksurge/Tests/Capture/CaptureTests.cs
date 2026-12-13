using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using Ranksurge.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ranksurge.Tests
{
    /// <summary>
    /// Acceptance captures for hunter models, run only by the capture workflow (category Capture):
    /// a 30 s auto battle saved as numbered JPG frames (the workflow joins them into battle.mp4),
    /// and a roster contact sheet with every imported model in its idle (roster.png).
    /// Only the 3D view is captured; the on-screen buttons are an overlay that doesn't render into the camera.
    /// See plans/2026-12-13-meshy-batch-1-import.md.
    /// </summary>
    [Category("Capture")]
    [PrebuildSetup(typeof(CaptureSetup))]
    public sealed class CaptureTests
    {
        const int Fps = 30, Seconds = 30, W = 720, H = 1280;

        static string OutDir
        {
            get
            {
                var env = System.Environment.GetEnvironmentVariable("RANKSURGE_CAPTURE_DIR");
                var dir = string.IsNullOrEmpty(env) ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../capture")) : env;
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        static IEnumerator Boot()
        {
            Assert.IsTrue(Hunter3D.Has("eira"), "Hunter prefabs weren't generated before play mode");
            for (int i = 0; i < 600 && App.I == null; i++) yield return null;
            Assert.IsNotNull(App.I, "The game didn't start");
            Debug.Log("[capture] graphics device: " + SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType);
            Assert.AreNotEqual(UnityEngine.Rendering.GraphicsDeviceType.Null, SystemInfo.graphicsDeviceType, "No graphics device, so nothing can be captured");
            for (int i = 0; i < 10; i++) yield return null;
        }

        static void Fov(Camera cam, float hFov, float aspect) =>
            cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(hFov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;

        static Texture2D Read(RenderTexture rt, Texture2D into = null)
        {
            into = into ?? new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            into.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            into.Apply();
            RenderTexture.active = was;
            return into;
        }

        static float Brightness(Texture2D t)
        {
            var px = t.GetPixels32();
            long sum = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 97) { sum += px[i].r + px[i].g + px[i].b; n++; }
            return sum / (3f * 255f * Mathf.Max(1, n));
        }

        /// <summary>True when at least 2% of a cell differs from its corner (the camera background), so a
        /// missing or off-camera model fails while a dark outfit still passes.</summary>
        static bool HasModel(Texture2D t)
        {
            var px = t.GetPixels32();
            var bg = px[0];
            int differ = 0, n = 0;
            for (int i = 0; i < px.Length; i += 13)
            {
                n++;
                if (Mathf.Abs(px[i].r - bg.r) + Mathf.Abs(px[i].g - bg.g) + Mathf.Abs(px[i].b - bg.b) > 30) differ++;
            }
            return differ > n / 50;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator BattleVideo()
        {
            yield return Boot();
            // The capture swaps in its own save; the one on this machine goes back afterwards.
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            try
            {
                yield return Battle();
            }
            finally
            {
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
        }

        static IEnumerator Battle()
        {
            var save = Progression.NewSave();
            foreach (var id in new[] { "eira", "pip", "teo" }) save.hunters.Add(new HunterProgress { id = id });
            save.team = new List<string> { "kai", "eira", "pip", "teo" };
            save.tutorialDone = true;
            save.cleared = 2; // the third Old Market breach: a bigger enemy group than the first
            save.guideSeen = -1;
            save.tipsSeen = Tips.All.Select(t => t.id).ToList();
            App.I.ReplaceSave(save);
            yield return null;
            BattleScreen.Auto = true;
            App.I.Show(new BattleScreen(0, 2));

            var dir = Path.Combine(OutDir, "frames");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var cam = App.I.Cam;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            Time.captureFramerate = Fps;
            Texture2D tex = null;
            float bright = 0;
            try
            {
                for (int f = 0; f < Fps * Seconds + 1; f++)
                {
                    Fov(cam, Arena.HFov, (float)W / H);
                    yield return null;
                    if (f == 0) continue; // the first read holds the frame before the camera moved to the RT
                    tex = Read(rt, tex);
                    bright += Brightness(tex);
                    File.WriteAllBytes(Path.Combine(dir, $"f{f:0000}.jpg"), tex.EncodeToJPG(90));
                }
            }
            finally
            {
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                rt.Release();
            }
            bright /= Fps * Seconds;
            Debug.Log($"[capture] battle frames written to {dir}, mean brightness {bright:0.000}");
            Assert.Greater(bright, 0.02f, "The battle frames came out black");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RosterSheet()
        {
            yield return Boot();
            App.I.Show(new BlankScreen());
            yield return null;

            // Every imported model: Kai at each rank, then the other hunters in name order.
            var cells = new List<(string id, string rank)>();
            foreach (var r in new[] { "E", "D", "C", "B", "A", "S" }) cells.Add(("kai", r));
            foreach (var m in HunterModels.RigModels.Where(m => !m.StartsWith("kai-")).OrderBy(m => m)) cells.Add((m, null));

            const int cols = 5, cw = 360, ch = 560;
            int rows = (cells.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * cw, rows * ch, TextureFormat.RGB24, false);
            var bg = new Color32(22, 26, 40, 255);
            sheet.SetPixels32(Enumerable.Repeat(bg, sheet.width * sheet.height).ToArray());

            var stage = new GameObject("roster-stage").transform;
            var camGo = new GameObject("roster-cam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.086f, 0.10f, 0.157f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cam.fieldOfView = 28f;
            cam.enabled = false;
            var rt = new RenderTexture(cw, ch, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var saved = HunterModels.KaiRank;
            float h = BattleScreen.AllyHeight;
            var models = new List<Hunter3D>();
            try
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    var (id, rank) = cells[i];
                    if (rank != null) { var rr = rank; HunterModels.KaiRank = () => rr; }
                    var slot = new GameObject("cell-" + i).transform;
                    slot.SetParent(stage, false);
                    slot.position = new Vector3(i * 20f, 0, 0);
                    models.Add(new Hunter3D(slot, id, Chrome.KeyColor(id), h));
                }
                HunterModels.KaiRank = saved;
                for (int i = 0; i < 90; i++) { foreach (var m in models) m.Tick(Time.time, 0); yield return null; }

                var tex = new Texture2D(cw, ch, TextureFormat.RGB24, false);
                var empty = new List<string>();
                for (int i = 0; i < cells.Count; i++)
                {
                    var p = new Vector3(i * 20f, 0, 0);
                    float dist = h * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    // Models face +Z, so the camera stands on +Z looking back at them, a little from the side.
                    var eye = p + new Vector3(dist * 0.22f, h * 0.58f, dist);
                    cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(p + Vector3.up * h * 0.5f - eye));
                    cam.Render();
                    Read(rt, tex);
                    if (!HasModel(tex)) empty.Add(cells[i].rank != null ? "kai-" + cells[i].rank.ToLowerInvariant() : cells[i].id);
                    int c = i % cols, r = rows - 1 - i / cols;
                    sheet.SetPixels(c * cw, r * ch, cw, ch, tex.GetPixels());
                }
                sheet.Apply();
                var path = Path.Combine(OutDir, "roster.png");
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                File.WriteAllText(Path.Combine(OutDir, "roster.txt"),
                    "Left to right, top to bottom:\n" + string.Join("\n", cells.Select(x => x.rank != null ? "kai-" + x.rank.ToLowerInvariant() : x.id)));
                Debug.Log($"[capture] roster sheet written to {path}, brightness {Brightness(sheet):0.000}");
                Assert.IsEmpty(empty, "These roster cells show only the background: " + string.Join(", ", empty));
            }
            finally
            {
                HunterModels.KaiRank = saved;
                cam.targetTexture = null;
                rt.Release();
                Object.Destroy(camGo);
                Object.Destroy(stage.gameObject);
            }
        }

        /// <summary>An empty screen, so nothing else is drawn while the roster is shot.</summary>
        sealed class BlankScreen : GameScreen
        {
            protected override void Build() { }
        }
    }

    /// <summary>
    /// Runs in the editor before play mode starts: batch mode skips ProjectSetup, so the hunter prefabs and
    /// controllers are generated here (HunterModelSetup.Apply, called by name to keep this assembly runtime-only).
    /// </summary>
    public sealed class CaptureSetup : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            var t = System.Type.GetType("Ranksurge.EditorTools.HunterModelSetup, Ranksurge.Editor");
            Assert.IsNotNull(t, "HunterModelSetup not found");
            t.GetMethod("Apply", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, null);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
#endif
        }
    }
}

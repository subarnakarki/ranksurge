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
    /// Acceptance captures, run only by the capture workflow (category Capture): a 30 s auto battle
    /// saved as numbered JPG frames (the workflow joins them into battle.mp4), a roster contact sheet
    /// with every imported model in its idle (roster.png), and screenshots of the map screens and a
    /// battle per district stage (screens/). The battle video and roster show only the 3D view; the
    /// screenshots draw the on-screen UI through the camera too.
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
            save.tutorialStep = (int)TutorialStep.Done;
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
                    Fov(cam, Arena.BattleHFov, (float)W / H);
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

        /// <summary>
        /// Kai's weapon as battle actually equips it (plans/2026-12-15-kai-battle-weapon.md): per
        /// rank, a stage close-up at battle height in idle and at the Basic impact frame, one real
        /// BattleScreen frame set at S rank, and a diagnostics file recording which blade each rank
        /// equipped (the rank prop vs the procedural fallback), the equipped blade's measured tip
        /// distance from the grip, and the chain link count and kind. This capture exists because
        /// every earlier capture silently rendered the fallback: CaptureSetup never generated the
        /// weapon prefabs, so review evidence and the shipped build disagreed about Kai's weapon.
        /// </summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator KaiBattleWeapon()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            var savedRank = HunterModels.KaiRank;
            try
            {
                var dir = Path.Combine(OutDir, "kai-weapon");
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                var diag = new List<string>();
                foreach (var r in new[] { "E", "D", "C", "B", "A", "S" })
                {
                    var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath("kai-blade-" + r.ToLowerInvariant()));
                    diag.Add("rank " + r + ": kai-blade-" + r.ToLowerInvariant() + " prefab " + (prefab != null ? "found" : "MISSING (procedural fallback would spawn)"));
                }
                var linkPrefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath("kai-chain-link"));
                diag.Add("kai-chain-link prefab " + (linkPrefab != null ? "found" : "MISSING (sphere links would spawn)"));

                App.I.Show(new BlankScreen());
                yield return null;
                var stage = new GameObject("kai-weapon-stage").transform;
                var camGo = new GameObject("kai-weapon-cam");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.086f, 0.10f, 0.157f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
                cam.fieldOfView = 28f;
                cam.enabled = false;
                const int cw = 540, chh = 960;
                var rt = new RenderTexture(cw, chh, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                var tex = new Texture2D(cw, chh, TextureFormat.RGB24, false);
                float h = BattleScreen.AllyHeight;
                try
                {
                    int cell = 0;
                    foreach (var r in new[] { "E", "D", "C", "B", "A", "S" })
                    {
                        var rr = r; HunterModels.KaiRank = () => rr;
                        var slot = new GameObject("kai-cell-" + r).transform;
                        slot.SetParent(stage, false);
                        var p = new Vector3(cell++ * 20f, 0, 0);
                        slot.position = p;
                        var hunter = new Hunter3D(slot, "kai", Chrome.KeyColor("kai"), h);
                        diag.Add(DescribeKaiWeapon(hunter, r));
                        float dist = h * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                        var eye = p + new Vector3(dist * 0.22f, h * 0.58f, dist);
                        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(p + Vector3.up * h * 0.5f - eye));
                        for (int i = 0; i < 45; i++) { hunter.Tick(Time.time, 0); yield return null; }
                        cam.Render(); Read(rt, tex);
                        File.WriteAllBytes(Path.Combine(dir, "kai-" + r.ToLowerInvariant() + "-idle.jpg"), tex.EncodeToJPG(90));
                        hunter.PlayAttack();
                        for (int i = 0; i < 15; i++) { hunter.Tick(Time.time, 0); yield return null; }
                        cam.Render(); Read(rt, tex);
                        File.WriteAllBytes(Path.Combine(dir, "kai-" + r.ToLowerInvariant() + "-attack.jpg"), tex.EncodeToJPG(90));
                        Object.Destroy(slot.gameObject);
                    }
                }
                finally
                {
                    cam.targetTexture = null;
                    rt.Release();
                    Object.Destroy(camGo);
                    Object.Destroy(stage.gameObject);
                }

                // One real battle at S rank with Kai at his shipped level cap.
                var save = Progression.NewSave();
                foreach (var id in new[] { "eira", "pip", "teo" }) save.hunters.Add(new HunterProgress { id = id });
                save.team = new List<string> { "kai", "eira", "pip", "teo" };
                save.kai.level = 85;
                save.tutorialDone = true;
                save.tutorialStep = (int)TutorialStep.Done;
                save.cleared = 2;
                save.guideSeen = -1;
                save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                App.I.ReplaceSave(save);
                yield return null;
                BattleScreen.Auto = true;
                App.I.Show(new BattleScreen(0, 2));
                var brt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
                var btex = new Texture2D(W, H, TextureFormat.RGB24, false);
                for (int f = 0; f < Fps * 8; f++)
                {
                    yield return null;
                    if (f == Fps * 2 || f == Fps * 5 || f == Fps * 7)
                    {
                        App.I.Cam.targetTexture = brt;
                        App.I.Cam.Render();
                        App.I.Cam.targetTexture = null;
                        Read(brt, btex);
                        File.WriteAllBytes(Path.Combine(dir, "kai-s-battle-" + (f / Fps) + ".jpg"), btex.EncodeToJPG(90));
                    }
                }
                brt.Release();
                Object.Destroy(btex);
                File.WriteAllText(Path.Combine(dir, "diagnostics.txt"), string.Join("\n", diag));
                Debug.Log("[capture] kai-weapon diagnostics:\n" + string.Join("\n", diag));
            }
            finally
            {
                HunterModels.KaiRank = savedRank;
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
        }

        static string DescribeKaiWeapon(Hunter3D hunter, string rank)
        {
            Transform holder = null;
            foreach (var t in hunter.Root.GetComponentsInChildren<Transform>(true))
                if (t.name == "kai-chain-blade") { holder = t; break; }
            if (holder == null) return "rank " + rank + ": no kai-chain-blade holder found";
            string blade = null;
            int parts = 0, links = 0;
            float tip = 0f;
            var socketPos = holder.parent.position;
            foreach (var t in holder.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("kai-blade-"))
                {
                    blade = t.name;
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    {
                        var b = r.bounds;
                        for (int i = 0; i < 8; i++)
                        {
                            var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                            tip = Mathf.Max(tip, Vector3.Distance(socketPos, corner));
                        }
                    }
                }
                else if (t.name == "kai-chain-link") links++;
                else if (t.name == "part") parts++;
            }
            return "rank " + rank + ": blade=" + (blade ?? "NONE (procedural fallback, " + parts + " parts)")
                + ", tip-from-grip=" + tip.ToString("0.00") + " world units at battle height"
                + ", chain links=" + links + (links > 0 ? " (sculpted prop)" : " (fallback spheres)");
        }

        /// <summary>
        /// The model QA gate (plans/2026-12-15-model-qa-gate.md): for every hunter rig model (Kai at
        /// all six ranks), every monster and every weapon prop, an in-engine sheet in model-qa/ —
        /// portrait art, idle and the Basic attack at its impact frame, front view at battle scale,
        /// rendered through the game's own Hunter3D / MonsterModel3D views. A model PR attaches the
        /// changed models' sheets (or links the copies on the captures branch): no screenshots, no
        /// merge. Every model is rendered every run, so the set doubles as the regression record.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator ModelQaShots()
        {
            yield return Boot();
            App.I.Show(new BlankScreen());
            yield return null;

            var dir = Path.Combine(OutDir, "model-qa");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            const int cw = 360, ch = 560;
            var bg = new Color32(22, 26, 40, 255);
            var stage = new GameObject("qa-stage").transform;
            var camGo = new GameObject("qa-cam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.086f, 0.10f, 0.157f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cam.fieldOfView = 28f;
            cam.enabled = false;
            var rt = new RenderTexture(cw, ch, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var read = new Texture2D(cw, ch, TextureFormat.RGB24, false);
            var index = new List<string>();
            var saved = HunterModels.KaiRank;

            Texture2D RenderCell(float h)
            {
                float dist = h * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                // Models face +Z, so the camera stands on +Z looking back at them, a little from the side.
                var eye = new Vector3(dist * 0.22f, h * 0.58f, dist);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Vector3.up * h * 0.5f - eye));
                cam.Render();
                Read(rt, read);
                var copy = new Texture2D(cw, ch, TextureFormat.RGB24, false);
                copy.SetPixels(read.GetPixels());
                copy.Apply();
                return copy;
            }

            Texture2D PortraitCell(string artName)
            {
                var cell = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                cell.SetPixels32(Enumerable.Repeat(bg, cw * ch).ToArray());
                var src = Resources.Load<Texture2D>("Art/" + artName);
                if (src != null)
                {
                    var prt = new RenderTexture(cw, ch, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(src, prt);
                    var prev = RenderTexture.active;
                    RenderTexture.active = prt;
                    var tmp = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                    tmp.ReadPixels(new Rect(0, 0, cw, ch), 0, 0);
                    tmp.Apply();
                    RenderTexture.active = prev;
                    prt.Release();
                    var sp = tmp.GetPixels32();
                    var dp = cell.GetPixels32();
                    for (int i = 0; i < sp.Length; i++)
                    {
                        float a = sp[i].a / 255f;
                        dp[i] = new Color32(
                            (byte)(sp[i].r * a + dp[i].r * (1f - a)),
                            (byte)(sp[i].g * a + dp[i].g * (1f - a)),
                            (byte)(sp[i].b * a + dp[i].b * (1f - a)), 255);
                    }
                    cell.SetPixels32(dp);
                    cell.Apply();
                    Object.Destroy(tmp);
                }
                return cell;
            }

            void SaveStrip(string name, params Texture2D[] cells)
            {
                var strip = new Texture2D(cw * cells.Length, ch, TextureFormat.RGB24, false);
                for (int i = 0; i < cells.Length; i++) strip.SetPixels(i * cw, 0, cw, ch, cells[i].GetPixels());
                strip.Apply();
                File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), strip.EncodeToJPG(88));
                foreach (var c in cells) Object.Destroy(c);
                Object.Destroy(strip);
            }

            try
            {
                // Hunters: Kai at each rank, then every other rig model.
                var hunters = new List<(string model, string id, string rank)>();
                foreach (var r in new[] { "E", "D", "C", "B", "A", "S" }) hunters.Add(("kai-" + r.ToLowerInvariant(), "kai", r));
                foreach (var m in HunterModels.RigModels.Where(m => !m.StartsWith("kai-")).OrderBy(m => m)) hunters.Add((m, m, null));
                foreach (var (model, id, rank) in hunters)
                {
                    if (rank != null) { var rr = rank; HunterModels.KaiRank = () => rr; }
                    var slot = new GameObject("qa-" + model).transform;
                    slot.SetParent(stage, false);
                    var view = new Hunter3D(slot, id, Chrome.KeyColor(id), BattleScreen.AllyHeight);
                    for (int i = 0; i < 45; i++) { view.Tick(Time.time, 0); yield return null; }
                    var idle = RenderCell(BattleScreen.AllyHeight);
                    view.PlayAttack();
                    float wait = Mathf.Max(0.2f, view.ImpactDelay(SkillSlot.Basic) * 0.95f);
                    for (float acc = 0; acc < wait; acc += Time.deltaTime) { view.Tick(Time.time, 0); yield return null; }
                    var atk = RenderCell(BattleScreen.AllyHeight);
                    string art = rank != null ? (rank == "E" ? "kai-cutin" : "kai-" + rank.ToLowerInvariant() + "-cutin") : model + "-cutin";
                    SaveStrip(model, PortraitCell(art), idle, atk);
                    index.Add($"{model}.jpg — portrait {art}, idle, Basic attack at impact");
                    Object.Destroy(slot.gameObject);
                    yield return null;
                }
                HunterModels.KaiRank = saved;

                // Monsters at battle height (bosses at boss height).
                foreach (var key in MonsterModels.Keys.OrderBy(k => k))
                {
                    bool boss = key.StartsWith("boss-");
                    string mid = boss ? key.Substring(5) : key;
                    float h = boss ? 5.3f : BattleScreen.EnemyHeight;
                    var slot = new GameObject("qa-" + key).transform;
                    slot.SetParent(stage, false);
                    var view = new MonsterModel3D(slot, key, Chrome.UnitColor(mid, false), h);
                    for (int i = 0; i < 45; i++) { view.Tick(Time.time, 0); yield return null; }
                    var idle = RenderCell(h);
                    view.PlayAttack();
                    float wait = Mathf.Max(0.2f, view.ImpactDelay(SkillSlot.Basic) * 0.95f);
                    for (float acc = 0; acc < wait; acc += Time.deltaTime) { view.Tick(Time.time, 0); yield return null; }
                    var atk = RenderCell(h);
                    string art = boss ? mid + "-boss" : "monster-" + mid;
                    if (Resources.Load<Texture2D>("Art/" + art) == null) art = boss ? "monster-" + mid : mid + "-boss";
                    SaveStrip(key, PortraitCell(art), idle, atk);
                    index.Add($"{key}.jpg — portrait {art}, idle, Basic attack at impact");
                    Object.Destroy(slot.gameObject);
                    yield return null;
                }

                // Weapon props on their own, framed on their bounds: the sculpt is the point.
                foreach (var name in HunterModels.WeaponProps)
                {
                    var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(name));
                    Assert.IsNotNull(prefab, "weapon prop prefab not generated: " + name);
                    var inst = Object.Instantiate(prefab, stage);
                    var bounds = new Bounds(inst.transform.position, Vector3.zero);
                    bool first = true;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        if (first) { bounds = r.bounds; first = false; }
                        else bounds.Encapsulate(r.bounds);
                    }
                    float h = Mathf.Max(bounds.size.y, bounds.size.x, 0.2f);
                    var wasPos = inst.transform.position;
                    inst.transform.position = wasPos - bounds.center + Vector3.up * h * 0.5f;
                    var cell = RenderCell(h);
                    SaveStrip(name, cell);
                    index.Add($"{name}.jpg — weapon prop alone, framed on its bounds");
                    Object.Destroy(inst);
                    yield return null;
                }
            }
            finally
            {
                HunterModels.KaiRank = saved;
                cam.targetTexture = null;
                rt.Release();
                Object.Destroy(camGo);
                Object.Destroy(stage.gameObject);
            }
            File.WriteAllText(Path.Combine(dir, "model-qa.txt"),
                "Model QA sheets (portrait | idle | attack at impact), one per model:\n" + string.Join("\n", index));
            Debug.Log($"[capture] model QA sheets written to {dir}: {index.Count} models");
        }

        /// <summary>
        /// Screenshots with the UI for the maps and backdrops PR (plans/2026-12-14-maps-backdrops.md),
        /// written to screens/ with the canvas drawn through the camera. What was one Screens test is
        /// three since the CI parallelization (plans/2026-12-15-ci-speedup.md, round 2 addendum):
        /// ScreensUi takes the world/route maps and the item shots (~2–4 min), and the 14 battle-stage
        /// shots — 7 districts × stage 1 and stage 4 × 180 frames, ~20 of the old test's 21m44s — are
        /// halved by district into ScreensStagesA (districts 1–4) and ScreensStagesB (districts 5–7),
        /// so the capture workflow's matrix can run them as three parallel jobs. Same shots, same
        /// filenames; each test clears only the files it owns, so the parts compose in any order.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ScreensUi()
        {
            yield return ScreensImpl(uiShots: true, districtFrom: 0, districtTo: -1);
        }

        /// <summary>Battle-stage shots for districts 1–4 (Old Market through Skyline), first and last breach.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ScreensStagesA()
        {
            yield return ScreensImpl(uiShots: false, districtFrom: 0, districtTo: 3);
        }

        /// <summary>Battle-stage shots for districts 5–7 (Red Spire through Hollow Sun), first and last breach.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ScreensStagesB()
        {
            yield return ScreensImpl(uiShots: false, districtFrom: 4, districtTo: GameData.Districts.Length - 1);
        }

        static IEnumerator ScreensImpl(bool uiShots, int districtFrom, int districtTo)
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var cam = App.I.Cam;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var dir = Path.Combine(OutDir, "screens");
            Directory.CreateDirectory(dir);
            // The three Screens tests share screens/: each clears only the shots it owns (the old
            // single test deleted the whole folder), so the parts can run in any order, in one job
            // or as parallel matrix jobs, without wiping each other's output.
            if (uiShots)
                foreach (var name in new[] { "world-map", "map-old-market", "map-subway-9", "world-map-medium", "map-old-market-medium", "item-list", "item-details", "item-details-5" })
                    File.Delete(Path.Combine(dir, name + ".jpg"));
            for (int d = districtFrom; d <= districtTo; d++)
                foreach (var b in new[] { 0, GameData.BreachesPerDistrict - 1 })
                    File.Delete(Path.Combine(dir, $"battle-{GameData.Districts[d].id}-{b + 1}.jpg"));
            Texture2D tex = null;
            var flat = new List<string>();
            var unpainted = new List<string>();
            try
            {
                var save = Progression.NewSave();
                foreach (var id in new[] { "eira", "pip", "teo" }) save.hunters.Add(new HunterProgress { id = id });
                save.team = new List<string> { "kai", "eira", "pip", "teo" };
                save.tutorialDone = true;
                save.tutorialStep = (int)TutorialStep.Done;
                // Into the last district with every breach open, the boss included: the earlier districts
                // sealed, hollow-sun 3 of 4. Each district's stage 4 shot needs its boss breach unlocked.
                save.cleared = GameData.Districts.Length * GameData.BreachesPerDistrict - 1;
                save.guideSeen = -1;
                save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                save.login = new LoginState { lastDay = LoginCalendar.Today };
                App.I.ReplaceSave(save);
                BattleScreen.Auto = false;
                yield return null;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                cam.targetTexture = rt;
                Time.captureFramerate = Fps;

                IEnumerator Shot(GameScreen screen, string name, int frames)
                {
                    App.I.Show(screen);
                    for (int f = 0; f < frames; f++)
                    {
                        if (App.I.Is3D) Fov(cam, Arena.HFov, (float)W / H);
                        else cam.orthographicSize = App.WorldWidth / ((float)W / H) * 0.5f;
                        yield return null;
                    }
                    tex = Read(rt, tex);
                    File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88));
                    if (Brightness(tex) < 0.03f) flat.Add(name);
                }

                if (uiShots)
                {
                    yield return Shot(new WorldMapScreen(), "world-map", 20);
                    yield return Shot(new MapScreen(0), "map-old-market", 20);
                    yield return Shot(new MapScreen(2), "map-subway-9", 20);
                    // Story difficulty (plans/2026-12-15-story-difficulty.md): Medium open and picked, Hard still locked.
                    int clearedBefore = save.cleared;
                    save.cleared = Difficulties.Total; save.clearedMedium = 3; save.tier = (int)Difficulty.Medium;
                    yield return Shot(new WorldMapScreen(), "world-map-medium", 20);
                    yield return Shot(new MapScreen(0), "map-old-market-medium", 20);
                    save.cleared = clearedBefore; save.clearedMedium = 0; save.tier = 0;

                    // Item details (plans/2026-12-15-item-details.md): the full list, then one item's details,
                    // over the map, from a mixed batch of loot so every section shows.
                    IEnumerator Snap(string name, int frames)
                    {
                        for (int f = 0; f < frames; f++)
                        {
                            if (App.I.Is3D) Fov(cam, Arena.HFov, (float)W / H);
                            else cam.orthographicSize = App.WorldWidth / ((float)W / H) * 0.5f;
                            yield return null;
                        }
                        tex = Read(rt, tex);
                        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88));
                        if (Brightness(tex) < 0.03f) flat.Add(name);
                    }
                    var rng = new Rng(7);
                    var loot = new List<GearItem>();
                    for (int i = 0; i < 9; i++) loot.Add(Gear.RollItem(rng, 20 + i * 3, i < 2, "Goblin Warlord", minRarity: i < 3 ? 2 : 0));
                    loot[0].equippedBy = "kai";
                    save.inventory.AddRange(loot);
                    App.I.Show(new MapScreen(0));
                    ItemList.Open(loot, "Loot");
                    yield return Snap("item-list", 12);
                    ItemDetail.Open(loot, 0);
                    yield return Snap("item-details", 12);
                    App.I.Show(new MapScreen(0));
                    ItemDetail.Open(loot, 4);
                    yield return Snap("item-details-5", 12);
                    // Take the sample loot back out so the save is back to the usual gear.
                    foreach (var it in loot) save.inventory.Remove(it);
                }
                for (int d = districtFrom; d <= districtTo; d++)
                    foreach (var b in new[] { 0, GameData.BreachesPerDistrict - 1 })
                    {
                        var battle = new BattleScreen(d, b);
                        string name = $"battle-{GameData.Districts[d].id}-{b + 1}";
                        // Past the intro and, on stage 4, the boss cut-in; with auto off the fight waits for a tap.
                        yield return Shot(battle, name, Fps * 6);
                        if (!battle.PaintedStage) unpainted.Add(name);
                        Time.timeScale = 1f;
                        App.I.TimeScale = 1f;
                    }
                yield return Shot(new BlankScreen(), "blank", 2);
                File.Delete(Path.Combine(dir, "blank.jpg"));
            }
            finally
            {
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                rt.Release();
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
            Debug.Log($"[capture] screens written to {dir}");
            Assert.IsEmpty(flat, "These shots came out black: " + string.Join(", ", flat));
            Assert.IsEmpty(unpainted, "These battles didn't get their painted backdrop: " + string.Join(", ", unpainted));
        }

        /// <summary>
        /// The 3/4 battle layout (plans/2026-12-14-battle-layout-three-quarter.md), written to
        /// layout/: stage 1 and the stage-4 boss fight in Old Market, Subway Line 9 and Hollow Sun,
        /// so the front-view diagonal can be judged in real stages.
        /// </summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator BattleLayout()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var cam = App.I.Cam;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var dir = Path.Combine(OutDir, "layout");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            Texture2D tex = null;
            var flat = new List<string>();
            try
            {
                var save = Progression.NewSave();
                foreach (var id in new[] { "eira", "pip", "teo" }) save.hunters.Add(new HunterProgress { id = id });
                save.team = new List<string> { "kai", "eira", "pip", "teo" };
                save.tutorialDone = true;
                save.tutorialStep = (int)TutorialStep.Done;
                save.cleared = GameData.Districts.Length * GameData.BreachesPerDistrict - 1;
                save.guideSeen = -1;
                save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                save.login = new LoginState { lastDay = LoginCalendar.Today };
                App.I.ReplaceSave(save);
                BattleScreen.Auto = false;
                yield return null;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                cam.targetTexture = rt;
                Time.captureFramerate = Fps;

                IEnumerator Shot(int d, int b)
                {
                    string name = $"layout-{GameData.Districts[d].id}-{b + 1}";
                    App.I.Show(new BattleScreen(d, b));
                    for (int f = 0; f < Fps * 6; f++)
                    {
                        if (App.I.Is3D) Fov(cam, Arena.BattleHFov, (float)W / H);
                        yield return null;
                    }
                    tex = Read(rt, tex);
                    File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88));
                    if (Brightness(tex) < 0.03f) flat.Add(name);
                    Time.timeScale = 1f;
                    App.I.TimeScale = 1f;
                }

                foreach (var d in new[] { 0, 2, 6 })
                    foreach (var b in new[] { 0, GameData.BreachesPerDistrict - 1 })
                        yield return Shot(d, b);
                App.I.Show(new BlankScreen());
                yield return null;
            }
            finally
            {
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                rt.Release();
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
            Debug.Log($"[capture] layout shots written to {dir}");
            Assert.IsEmpty(flat, "These layout shots came out black: " + string.Join(", ", flat));
        }

        /// <summary>The hunters the current Meshy PR brings in (plans/2026-12-14-leg-fix-regeneration.md).</summary>
        static readonly string[] BatchHunters = { "odette", "dex" };

        /// <summary>Battle teams for the shots: each puts both regenerated hunters (Odette, Dex) beside already verified hunters (Kai, Eira, Sera) to compare facing and scale.</summary>
        static readonly string[][] BatchTeams =
        {
            new[] { "kai", "odette", "dex", "eira" },
            new[] { "kai", "dex", "odette", "sera" },
        };

        /// <summary>
        /// Acceptance shots for a Meshy import PR, written to new-hunters/ (its own folder; the Screens tests share screens/): the hunter collection with the
        /// batch's hunters recruited (collection.jpg), each one's hunter screen (hunter-ID.jpg), and an auto battle per BatchTeams entry, a frame every
        /// 2/3 s (new-battle-A-NN.jpg, new-battle-B-NN.jpg), to find each one mid-attack. Also lists in
        /// cards.txt every hunter who would still fight as a 2D card (no 3D model).
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NewHunters()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var cam = App.I.Cam;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var dir = Path.Combine(OutDir, "new-hunters");
            Directory.CreateDirectory(dir);
            Texture2D tex = null;
            var cards = GameData.Hunters.Keys.Where(id => !Hunter3D.Has(id)).OrderBy(id => id).ToList();
            File.WriteAllText(Path.Combine(OutDir, "cards.txt"),
                "Hunters with no 3D model (they fight as a 2D card):\n" + string.Join("\n", cards));
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                cam.targetTexture = rt;
                Time.captureFramerate = Fps;

                PlayerSave NewSave(IEnumerable<string> team)
                {
                    var save = Progression.NewSave();
                    // NewSave already recruits the starters (Sera and Narae among them), so add each hunter once.
                    foreach (var id in BatchHunters.Concat(new[] { "eira", "odette" }))
                        if (!save.hunters.Any(h => h.id == id)) save.hunters.Add(new HunterProgress { id = id });
                    save.team = team.ToList();
                    save.tutorialDone = true;
                    save.tutorialStep = (int)TutorialStep.Done;
                    save.cleared = 2;
                    save.guideSeen = -1;
                    save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                    save.login = new LoginState { lastDay = LoginCalendar.Today };
                    return save;
                }

                void Frame(string name)
                {
                    if (App.I.Is3D) Fov(cam, Arena.BattleHFov, (float)W / H);
                    else cam.orthographicSize = App.WorldWidth / ((float)W / H) * 0.5f;
                    tex = Read(rt, tex);
                    if (name != null) File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88));
                }

                App.I.ReplaceSave(NewSave(BatchTeams[0]));
                BattleScreen.Auto = false;
                yield return null;
                App.I.Show(new RosterScreen());
                for (int f = 0; f < 20; f++) { Frame(null); yield return null; }
                Frame("collection");

                // Each new hunter on their own hunter screen.
                foreach (var id in BatchHunters)
                {
                    App.I.Show(new HunterScreen(id));
                    for (int f = 0; f < 20; f++) { Frame(null); yield return null; }
                    Frame("hunter-" + id);
                }

                var teams = BatchTeams;
                for (int t = 0; t < teams.Length; t++)
                {
                    App.I.ReplaceSave(NewSave(teams[t]));
                    BattleScreen.Auto = true;
                    yield return null;
                    App.I.Show(new BattleScreen(0, 2));
                    for (int f = 0; f <= Fps * 14; f++)
                    {
                        yield return null;
                        if (f >= Fps * 2 && f % 20 == 0) Frame($"new-battle-{(char)('A' + t)}-{f / 20:00}");
                    }
                    Time.timeScale = 1f;
                    App.I.TimeScale = 1f;
                }
                App.I.Show(new BlankScreen());
                yield return null;
            }
            finally
            {
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                rt.Release();
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
            Debug.Log("[capture] new hunter shots written to " + dir + "; 2D cards: " + string.Join(", ", cards));
        }

        /// <summary>
        /// The first-10-minutes guide, played start to finish from a fresh install with every guided tap made
        /// for the player (TutorialFlow.AutoPlay). Writes 10 fps frames (joined into tutorial.mp4) and
        /// tutorial-events.txt, the analytics log with seconds since install. The clock is the video's own,
        /// so the times match what the video shows.
        /// </summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator TutorialPlaythrough()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            try
            {
                yield return Playthrough();
            }
            finally
            {
                TutorialFlow.AutoPlay = false;
                TutorialFlow.Clock = null;
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
        }

        static IEnumerator Playthrough()
        {
            const int TFps = 10, TW = 540, TH = 960, Cap = 15 * 60;
            var dir = Path.Combine(OutDir, "tutorial-frames");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            int frame = 0;
            long t0 = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            TutorialFlow.Clock = () => t0 + frame / TFps;
            TutorialFlow.AutoPlay = true;
            BattleScreen.Auto = true;

            var save = Progression.NewSave();
            Assert.IsTrue(Tutorial.Active(save), "A new save should start the guide");
            Analytics.Boot(save, TutorialFlow.Now);
            Analytics.Log(save, "first_boot", TutorialFlow.Now);
            App.I.Show(new BlankScreen());
            App.I.ReplaceSave(save); // a fresh install: routes straight into the Prologue cutscene

            var cam = App.I.Cam;
            var rt = new RenderTexture(TW, TH, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            // The UI renders through the camera so the prompts, buttons and panels are in the frames.
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var priorMode = canvas.renderMode;
            var priorCam = canvas.worldCamera;
            var priorPlane = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            Time.captureFramerate = TFps;
            Texture2D tex = null;
            int written = 0;
            // The camera's projection follows the window; frame it for the 540x960 target, as Shot does.
            void Aim()
            {
                if (App.I.Is3D) Fov(cam, Arena.BattleHFov, (float)TW / TH);
                else cam.orthographicSize = App.WorldWidth / ((float)TW / TH) * 0.5f;
            }
            try
            {
                // One still a few seconds into each step, for a quick look without the video.
                var stills = Path.Combine(OutDir, "tutorial-steps");
                if (Directory.Exists(stills)) Directory.Delete(stills, true);
                Directory.CreateDirectory(stills);
                var step = TutorialStep.Prologue;
                int stepStart = 0;
                bool stillTaken = false;
                for (; frame < TFps * Cap && Tutorial.Active(App.I.Save); frame++)
                {
                    Aim();
                    yield return null;
                    if (frame == 0) continue;
                    tex = Read(rt, tex);
                    var jpg = tex.EncodeToJPG(80);
                    File.WriteAllBytes(Path.Combine(dir, $"t{written++:00000}.jpg"), jpg);
                    var now = Tutorial.Step(App.I.Save);
                    // The first frame of each step is kept at once (short steps still get one), then
                    // replaced by the frame four seconds in when the step lasts that long.
                    if (now != step || frame == 1)
                    {
                        step = now; stepStart = frame; stillTaken = false;
                        File.WriteAllBytes(Path.Combine(stills, $"{(int)step}-{step}.jpg"), jpg);
                    }
                    else if (!stillTaken && frame - stepStart >= TFps * 4)
                    {
                        File.WriteAllBytes(Path.Combine(stills, $"{(int)step}-{step}.jpg"), jpg);
                        stillTaken = true;
                    }
                }
                // A few seconds of free play after the guide ends.
                for (int f = 0; f < TFps * 3; f++)
                {
                    Aim();
                    yield return null;
                    tex = Read(rt, tex);
                    File.WriteAllBytes(Path.Combine(dir, $"t{written++:00000}.jpg"), tex.EncodeToJPG(80));
                }
            }
            finally
            {
                Time.captureFramerate = 0;
                canvas.renderMode = priorMode;
                canvas.worldCamera = priorCam;
                canvas.planeDistance = priorPlane;
                cam.targetTexture = null;
                rt.Release();
            }

            var s = App.I.Save;
            var report = Analytics.Report(s);
            var total = s.analytics?.FirstOrDefault(e => e.name == "tutorial_complete")?.seconds ?? -1;
            File.WriteAllText(Path.Combine(OutDir, "tutorial-events.txt"),
                report + "\n\nGuide finished: " + (total >= 0 ? $"{total / 60}:{total % 60:00}" : "no") +
                $"\nStep at the end: {(TutorialStep)s.tutorialStep}\nFrames: {written} at {TFps} fps\n");
            Debug.Log("[capture] tutorial events:\n" + report);

            Assert.AreEqual(TutorialStep.Done, (TutorialStep)s.tutorialStep, "The guide didn't reach the end; stopped at " + (TutorialStep)s.tutorialStep);
            CollectionAssert.AreEqual(Analytics.Funnel, s.analytics.Select(e => e.name).ToArray(), "All nine events, once each, in order");
            Assert.LessOrEqual(total, 600, "tutorial_complete should land within 10 minutes");
        }

        /// <summary>The pacing asset the game loads is the one in Resources, with the brief's values.</summary>
        [Test]
        public void TutorialPacingAssetLoads()
        {
            var asset = Resources.Load<TutorialPacingAsset>("TutorialPacing");
            Assert.IsNotNull(asset, "Resources/TutorialPacing.asset is missing or its script didn't bind");
            var p = asset.pacing;
            Assert.IsTrue(p.tutorialSummonGuaranteed);
            Assert.AreEqual(HunterRank.A, p.guaranteedMinRank);
            Assert.AreEqual(10, p.summonPulls);
        }

        /// <summary>An empty screen, so nothing else is drawn while the roster is shot.</summary>
        sealed class BlankScreen : GameScreen
        {
            protected override void Build() { }
        }
    }

    /// <summary>
    /// Runs in the editor before play mode starts: batch mode skips ProjectSetup, so the hunter and monster prefabs
    /// and controllers are generated here (HunterModelSetup.Apply and MonsterModelSetup.Apply, called by name to keep
    /// this assembly runtime-only). WeaponPropSetup belongs on the list too: without it every capture silently
    /// rendered Kai's procedural fallback blade and sphere chain instead of the real props — the shipped build
    /// generates them through BuildScript/ProjectSetup, so captures and device disagreed about his weapon for a
    /// day without anyone noticing (plans/2026-12-15-kai-battle-weapon.md).
    /// </summary>
    public sealed class CaptureSetup : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            foreach (var name in new[] { "HunterModelSetup", "MonsterModelSetup", "WeaponPropSetup" })
            {
                var t = System.Type.GetType("Ranksurge.EditorTools." + name + ", Ranksurge.Editor");
                Assert.IsNotNull(t, name + " not found");
                t.GetMethod("Apply", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, null);
            }
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
#endif
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
                    float h = MonsterModels.HeightFor(key);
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

                // Weapon props on their own, framed on their bounds: the sculpt is the point. The bosses'
                // props (MonsterModels.Props) are included, so every prop the build generates is captured
                // (CLAUDE.md rule 12).
                foreach (var name in HunterModels.WeaponProps.Concat(MonsterModels.PropNames).Distinct())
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

        // ---------- Battle coverage (plans/2026-12-15-battle-coverage.md) ----------

        /// <summary>Canonical sheet row order: idles, locomotion, the combo chain, skills,
        /// reactions, jumps. Any other clip a pack carries follows alphabetically.</summary>
        static readonly string[] CoverageClipOrder = { "Idle", "Idle1", "Idle2", "Idle3", "CombatIdle",
            "Walking", "Running", "Attack", "DoubleCombo", "TripleCombo", "Skill_01", "Skill_02",
            "HitReaction", "Victory", "Dead", "Regular_Jump", "BasicJump" };

        static int ClipRank(string name)
        {
            int i = System.Array.IndexOf(CoverageClipOrder, name);
            return i >= 0 ? i : CoverageClipOrder.Length;
        }

        static List<KeyValuePair<string, AnimationClip>> OrderedClips(Dictionary<string, AnimationClip> clips) =>
            clips.OrderBy(p => ClipRank(p.Key)).ThenBy(p => p.Key).ToList();

        // The FBX paths mirror HunterModelSetup.RigFbx / MonsterModelSetup.Fbx, spelled out
        // because this assembly stays runtime-only (see CaptureSetup's reflection).
        static string HunterFbxPath(string model) => "Assets/Ranksurge/Models/Hunters/" + model + "/" + model + ".fbx";
        static string MonsterFbxPath(string key) => "Assets/Ranksurge/Models/Monsters/" + key + "/" + key + ".fbx";

#if UNITY_EDITOR
        /// <summary>Every clip in an FBX, by cleaned name — the full pack inventory, not just
        /// the clips the AnimatorController slots (Skill_01, the jumps and the spare idles exist
        /// only here). Mirrors HunterModelSetup.LoadClips.</summary>
        static Dictionary<string, AnimationClip> ClipsOf(string fbx)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    string name = clip.name;
                    int bar = name.LastIndexOf('|');
                    clips[bar >= 0 ? name.Substring(bar + 1) : name] = clip;
                }
            return clips;
        }
#endif

        sealed class ClipScan
        {
            public string Clip;
            public int Samples;
            public float MinSpan = float.MaxValue, MaxSpan = float.MinValue;
            public float MaxHoriz = float.MinValue;
            public float MinDrift = float.MaxValue, MaxDrift = float.MinValue;
        }

        sealed class ModelScan
        {
            public string Model, Error;
            public readonly List<ClipScan> Clips = new List<ClipScan>();
        }

        /// <summary>Baked skinned-mesh extents of an instance, in world space — the gate's
        /// measurement (BakeMesh per skinned renderer, verts through localToWorldMatrix).</summary>
        static void BakeExtents(GameObject go, Mesh mesh, List<Vector3> verts, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.BakeMesh(mesh);
                mesh.GetVertices(verts);
                var m = smr.localToWorldMatrix;
                for (int i = 0; i < verts.Count; i++)
                {
                    var v = m.MultiplyPoint3x4(verts[i]);
                    if (v.x < min.x) min.x = v.x;
                    if (v.x > max.x) max.x = v.x;
                    if (v.y < min.y) min.y = v.y;
                    if (v.y > max.y) max.y = v.y;
                    if (v.z < min.z) min.z = v.z;
                    if (v.z > max.z) max.z = v.z;
                }
            }
        }

        /// <summary>The deformation scan for one model, on a raw prefab instance (stored pose =
        /// bind, as the gate measures): every clip sampled every 10 frames at the clip's own rate
        /// (at most 20 samples), worst span / drift / horizontal extent per clip, all as
        /// fractions of bind height. Never asserts — a broken pack is recorded on the scan and
        /// the caller reports it, so one bad model cannot hide the rest.</summary>
        static ModelScan ScanModel(string model, GameObject prefab, Dictionary<string, AnimationClip> clips)
        {
            var scan = new ModelScan { Model = model };
            if (prefab == null) { scan.Error = "prefab not generated"; return scan; }
            if (clips.Count == 0) { scan.Error = "no clips in the FBX"; return scan; }
            var go = Object.Instantiate(prefab);
            HunterCloth.Attach(go, go.transform); // the game hangs skirts and coats on their own bones
            try
            {
                var anim = go.GetComponentInChildren<Animator>();
                if (anim != null) anim.enabled = false;
                var mesh = new Mesh();
                var verts = new List<Vector3>();
                BakeExtents(go, mesh, verts, out var bMin, out var bMax);
                float bindH = bMax.y - bMin.y;
                if (bindH <= 0.001f) { scan.Error = "bind height ~0"; return scan; }
                foreach (var pair in OrderedClips(clips))
                {
                    var clip = pair.Value;
                    var cs = new ClipScan { Clip = pair.Key };
                    float stride = clip.frameRate > 1f ? 10f / clip.frameRate : 0.3f;
                    int steps = Mathf.Clamp(Mathf.CeilToInt(clip.length / stride), 1, 20);
                    for (int s = 0; s <= steps; s++)
                    {
                        clip.SampleAnimation(go, clip.length * s / steps);
                        HunterCloth.PoseNow(go);
                        BakeExtents(go, mesh, verts, out var mn, out var mx);
                        float span = (mx.y - mn.y) / bindH;
                        float horiz = Mathf.Max(mx.x - mn.x, mx.z - mn.z) / bindH;
                        float drift = (mn.y - bMin.y) / bindH;
                        if (span < cs.MinSpan) cs.MinSpan = span;
                        if (span > cs.MaxSpan) cs.MaxSpan = span;
                        if (horiz > cs.MaxHoriz) cs.MaxHoriz = horiz;
                        if (drift < cs.MinDrift) cs.MinDrift = drift;
                        if (drift > cs.MaxDrift) cs.MaxDrift = drift;
                        cs.Samples++;
                    }
                    scan.Clips.Add(cs);
                }
                Object.DestroyImmediate(mesh);
            }
            catch (System.Exception e) // fully qualified: a plain "using System" would make Object ambiguous in this file
            {
                scan.Error = "scan failed: " + e.GetType().Name + ": " + e.Message;
            }
            finally { Object.DestroyImmediate(go); }
            return scan;
        }

        /// <summary>The model root to pose inside a built view: its Animator's GameObject, with
        /// the Animator and the idle rotation disabled so SampleAnimation poses it
        /// deterministically, frame by frame.</summary>
        static GameObject PoseRoot(Transform viewRoot)
        {
            var anim = viewRoot.GetComponentInChildren<Animator>();
            if (anim == null) return null;
            anim.enabled = false;
            var idle = anim.GetComponent<HunterIdle>();
            if (idle != null) idle.enabled = false;
            return anim.gameObject;
        }

        /// <summary>One character's battle sheet: a row per clip in the pack, six frames per row
        /// (fractions 0, 0.2, 0.4, impact — or 55% when no skill slot uses the clip — 0.8, 1.0),
        /// front view at battle height through the ModelQaShots camera. Fills rowIndex with the
        /// clip and the frame number of every cell, so any cell maps back to clip + frame.</summary>
        static Texture2D CoverageSheet(GameObject poseRoot, List<KeyValuePair<string, AnimationClip>> ordered,
            Dictionary<string, float> impacts, Camera cam, RenderTexture rt, float h, List<string> rowIndex)
        {
            const int cols = 6, cw = 300, ch = 440;
            int rows = ordered.Count;
            var sheet = new Texture2D(cols * cw, rows * ch, TextureFormat.RGB24, false);
            var bg = new Color32(22, 26, 40, 255);
            sheet.SetPixels32(Enumerable.Repeat(bg, sheet.width * sheet.height).ToArray());
            float dist = h * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var eye = new Vector3(dist * 0.22f, h * 0.58f, dist);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Vector3.up * h * 0.5f - eye));
            var tex = new Texture2D(cw, ch, TextureFormat.RGB24, false);
            for (int r = 0; r < rows; r++)
            {
                var clip = ordered[r].Value;
                bool hasImpact = impacts.TryGetValue(ordered[r].Key, out var imp);
                float mid = hasImpact ? imp : 0.55f;
                var fracs = new[] { 0f, 0.2f, 0.4f, mid, 0.8f, 1f };
                int total = Mathf.Max(1, Mathf.RoundToInt(clip.length * clip.frameRate));
                var frames = new string[cols];
                for (int c = 0; c < cols; c++)
                {
                    clip.SampleAnimation(poseRoot, fracs[c] * clip.length);
                    HunterCloth.PoseNow(poseRoot);
                    cam.Render();
                    Read(rt, tex);
                    sheet.SetPixels(c * cw, (rows - 1 - r) * ch, cw, ch, tex.GetPixels());
                    frames[c] = Mathf.RoundToInt(fracs[c] * (total - 1)) + (c == 3 && hasImpact ? "*" : "");
                }
                rowIndex.Add($"row {r + 1}: {ordered[r].Key} — frames {string.Join(", ", frames)} of {total}" +
                    (hasImpact ? " (* = impact)" : " (col 4 = 55%)"));
            }
            sheet.Apply();
            Object.Destroy(tex);
            return sheet;
        }

        /// <summary>
        /// Battle coverage (plans/2026-12-15-battle-coverage.md): for every hunter rig model and
        /// every monster, a sheet of the character in EVERY clip its pack carries — six frames
        /// per clip including the impact frame, at battle scale through the game's own views —
        /// plus a per-clip deformation scan written as a report (deformation-scan.txt). The
        /// roster sheet and ModelQaShots only ever show idles and one attack frame; battle plays
        /// every clip, and this week's deformations (Tavita's tear, the wraith's smear, the
        /// wolves' fold) all lived in the frames nobody sampled. Scan flags are findings, not
        /// assertions — this run is the baseline distribution (see the plan).
        /// </summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator BattleCoverage()
        {
            yield return Boot();
#if UNITY_EDITOR
            yield return BattleCoverageImpl();
#else
            Assert.Ignore("Battle coverage enumerates FBX clips through the AssetDatabase; it runs in the editor capture only.");
            yield break;
#endif
        }

#if UNITY_EDITOR
        IEnumerator BattleCoverageImpl()
        {
            App.I.Show(new BlankScreen());
            yield return null;

            var dir = Path.Combine(OutDir, "battle-coverage");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            var stage = new GameObject("coverage-stage").transform;
            var camGo = new GameObject("coverage-cam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.086f, 0.10f, 0.157f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cam.fieldOfView = 28f;
            cam.enabled = false;
            var rt = new RenderTexture(300, 440, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            // The work list: Kai at each of his six ranks, every other hunter rig model,
            // then every monster.
            var hunters = new List<(string model, string id, string rank)>();
            foreach (var r in new[] { "E", "D", "C", "B", "A", "S" }) hunters.Add(("kai-" + r.ToLowerInvariant(), "kai", r));
            foreach (var m in HunterModels.RigModels.Where(m => !m.StartsWith("kai-")).OrderBy(m => m)) hunters.Add((m, m, null));
            var monsters = MonsterModels.Keys.OrderBy(k => k).ToList();

            // Phase 1 — the deformation scan for every model, with its report written BEFORE
            // any sheet renders: the flagged list is the headline output, and this test's first
            // run (PR #157, run 49704969186) died on its timeout mid-sheets with the scan never
            // written. Per-model timing is logged so the cost split stays visible in the log.
            var scans = new List<ModelScan>();
            var clipSets = new Dictionary<string, Dictionary<string, AnimationClip>>();
            var missing = new List<string>();
            var watch = new System.Diagnostics.Stopwatch();
            foreach (var (model, _, _) in hunters)
            {
                var clips = ClipsOf(HunterFbxPath(model));
                clipSets[model] = clips;
                if (clips.Count == 0) missing.Add(model);
                watch.Restart();
                scans.Add(ScanModel(model, Resources.Load<GameObject>("Models/Hunters/" + model), clips));
                Debug.Log($"[capture] battle coverage scan {model}: {watch.Elapsed.TotalSeconds:0.0}s");
                yield return null;
            }
            foreach (var key in monsters)
            {
                var clips = ClipsOf(MonsterFbxPath(key));
                clipSets[key] = clips;
                if (clips.Count == 0) missing.Add(key);
                watch.Restart();
                scans.Add(ScanModel(key, Resources.Load<GameObject>(MonsterModels.ResourcePath(key)), clips));
                Debug.Log($"[capture] battle coverage scan {key}: {watch.Elapsed.TotalSeconds:0.0}s");
                yield return null;
            }
            int flagged = WriteScanReport(dir, scans);
            Debug.Log($"[capture] battle coverage scan complete: {scans.Count} models, {flagged} flagged (model, clip) pairs — see deformation-scan.txt");

            // Phase 2 — the sheets, through the game's own views at battle scale. The index is
            // rewritten after every model, so even a timeout leaves an index that matches the
            // sheets actually on disk.
            var index = new List<string>
            {
                "Battle coverage sheets: one per model, a row per clip in the pack, six frames per row.",
                "Columns are clip fractions 0, 0.2, 0.4, impact (or 55% when no skill slot uses the clip), 0.8, 1.0;",
                "frame numbers are at the clip's own frame rate. The matching numbers are in deformation-scan.txt.",
                "",
            };
            var saved = HunterModels.KaiRank;
            try
            {
                foreach (var (model, id, rank) in hunters)
                {
                    var clips = clipSets[model];
                    if (rank != null) { var rr = rank; HunterModels.KaiRank = () => rr; }
                    var rig = HunterModels.RigOf(model);
                    var impacts = new Dictionary<string, float>();
                    for (int i = 0; i < 3; i++)
                        if (clips.TryGetValue(rig.SlotClips[i], out var c) && c.length > 0.01f)
                            impacts[rig.SlotClips[i]] = Mathf.Clamp(rig.Slots[i].Impact / c.length, 0.05f, 0.98f);
                    var slot = new GameObject("cov-" + model).transform;
                    slot.SetParent(stage, false);
                    var view = new Hunter3D(slot, id, Chrome.KeyColor(id), BattleScreen.AllyHeight);
                    var rows = new List<string>();
                    watch.Restart();
                    var sheet = CoverageSheet(PoseRoot(view.Root), OrderedClips(clips), impacts, cam, rt, BattleScreen.AllyHeight, rows);
                    File.WriteAllBytes(Path.Combine(dir, model + ".jpg"), sheet.EncodeToJPG(88));
                    Object.Destroy(sheet);
                    Debug.Log($"[capture] battle coverage sheet {model}: {watch.Elapsed.TotalSeconds:0.0}s");
                    index.Add($"{model}.jpg — hunter {id}" + (rank != null ? $" at rank {rank}" : "") + $", {clips.Count} clips:");
                    index.AddRange(rows);
                    index.Add("");
                    File.WriteAllText(Path.Combine(dir, "battle-coverage.txt"), string.Join("\n", index));
                    Object.Destroy(slot.gameObject);
                    yield return null;
                }
                HunterModels.KaiRank = saved;

                foreach (var key in monsters)
                {
                    var clips = clipSets[key];
                    bool boss = key.StartsWith("boss-");
                    string mid = boss ? key.Substring(5) : key;
                    float h = MonsterModels.HeightFor(key);
                    var impacts = new Dictionary<string, float>();
                    foreach (var s in new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate })
                        if (clips.TryGetValue(MonsterModels.SlotClip(key, s), out var c) && c.length > 0.01f)
                            impacts[MonsterModels.SlotClip(key, s)] = Mathf.Clamp(MonsterModels.ImpactDelay(key, s) / c.length, 0.05f, 0.98f);
                    var slot = new GameObject("cov-" + key).transform;
                    slot.SetParent(stage, false);
                    var view = new MonsterModel3D(slot, key, Chrome.UnitColor(mid, false), h);
                    var rows = new List<string>();
                    watch.Restart();
                    var sheet = CoverageSheet(PoseRoot(view.Root), OrderedClips(clips), impacts, cam, rt, h, rows);
                    File.WriteAllBytes(Path.Combine(dir, key + ".jpg"), sheet.EncodeToJPG(88));
                    Object.Destroy(sheet);
                    Debug.Log($"[capture] battle coverage sheet {key}: {watch.Elapsed.TotalSeconds:0.0}s");
                    index.Add($"{key}.jpg — monster, {clips.Count} clips:");
                    index.AddRange(rows);
                    index.Add("");
                    File.WriteAllText(Path.Combine(dir, "battle-coverage.txt"), string.Join("\n", index));
                    Object.Destroy(slot.gameObject);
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

            Debug.Log($"[capture] battle coverage written to {dir}: {scans.Count} models scanned, {flagged} flagged (model, clip) pairs — see deformation-scan.txt");
            Assert.IsEmpty(missing, "These models have no clips to cover: " + string.Join(", ", missing));
            var errored = scans.Where(s => s.Error != null).Select(s => s.Model + " (" + s.Error + ")").ToList();
            Assert.IsEmpty(errored, "These models could not be scanned: " + string.Join(", ", errored));
        }
#endif

        static float MedianOf(List<float> values)
        {
            var v = values.OrderBy(x => x).ToList();
            if (v.Count == 0) return 0f;
            return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2f;
        }

        static float IqrOf(List<float> values)
        {
            var v = values.OrderBy(x => x).ToList();
            if (v.Count < 4) return 0f;
            float q1 = MedianOf(v.Take(v.Count / 2).ToList());
            float q3 = MedianOf(v.Skip((v.Count + 1) / 2).ToList());
            return q3 - q1;
        }

        static float PercentileOf(List<float> values, float p)
        {
            var v = values.OrderBy(x => x).ToList();
            if (v.Count == 0) return 0f;
            return v[Mathf.Clamp(Mathf.RoundToInt(p * (v.Count - 1)), 0, v.Count - 1)];
        }

        /// <summary>Writes deformation-scan.txt — the flag bands and their derivation, the
        /// flagged (model, clip) pairs with their numbers and the clip's roster median for
        /// context, the distribution summary, the scan errors, and the full per-(model, clip)
        /// table — and returns the number of flagged pairs. Findings, not assertions (plan).</summary>
        static int WriteScanReport(string dir, List<ModelScan> scans)
        {
            // Absolute backstops, from the gate's calibrated in-engine quantities (plan §Flag rule).
            const float SpanHigh = 1.25f, SpanLow = 0.50f, DriftLow = -0.10f, HorizHigh = 1.30f;

            var byClip = new Dictionary<string, List<ClipScan>>();
            foreach (var s in scans)
            {
                if (s.Error != null) continue;
                foreach (var c in s.Clips)
                {
                    if (!byClip.TryGetValue(c.Clip, out var l)) byClip[c.Clip] = l = new List<ClipScan>();
                    l.Add(c);
                }
            }

            var flags = new List<string>();
            foreach (var s in scans)
            {
                if (s.Error != null) continue;
                foreach (var c in s.Clips)
                {
                    var why = new List<string>();
                    if (c.MaxSpan > SpanHigh) why.Add($"span-high {c.MaxSpan:0.000} > {SpanHigh:0.00} (backstop)");
                    if (c.Clip != "Dead" && c.MinSpan < SpanLow) why.Add($"span-low {c.MinSpan:0.000} < {SpanLow:0.00} (backstop)");
                    if (c.MinDrift < DriftLow) why.Add($"drift-low {c.MinDrift:0.000} < {DriftLow:0.00} (backstop)");
                    if (c.MaxHoriz > HorizHigh) why.Add($"horiz-high {c.MaxHoriz:0.000} > {HorizHigh:0.00} (backstop)");
                    var peers = byClip[c.Clip];
                    if (peers.Count >= 6)
                    {
                        void Rel(string label, float v, List<float> all, float floor, bool high)
                        {
                            float med = MedianOf(all), dev = high ? v - med : med - v;
                            if (dev > Mathf.Max(3f * IqrOf(all), floor))
                                why.Add($"{label} {v:0.000} vs clip median {med:0.000} (dev {dev:0.000})");
                        }
                        Rel("span-high*", c.MaxSpan, peers.Select(p => p.MaxSpan).ToList(), 0.10f, true);
                        if (c.Clip != "Dead") Rel("span-low*", c.MinSpan, peers.Select(p => p.MinSpan).ToList(), 0.10f, false);
                        Rel("drift-low*", c.MinDrift, peers.Select(p => p.MinDrift).ToList(), 0.05f, false);
                        Rel("drift-high*", c.MaxDrift, peers.Select(p => p.MaxDrift).ToList(), 0.05f, true);
                        Rel("horiz-high*", c.MaxHoriz, peers.Select(p => p.MaxHoriz).ToList(), 0.15f, true);
                    }
                    if (why.Count > 0)
                        flags.Add($"{s.Model} {c.Clip}: " + string.Join("; ", why) +
                            $"  [span {c.MinSpan:0.000}..{c.MaxSpan:0.000}, drift {c.MinDrift:0.000}..{c.MaxDrift:0.000}, horiz <={c.MaxHoriz:0.000}, {c.Samples} samples]");
                }
            }

            var all = scans.Where(s => s.Error == null).SelectMany(s => s.Clips).ToList();
            var lines = new List<string>
            {
                "Battle coverage — per-clip deformation scan",
                "=============================================",
                "",
                "Method: every model on a raw prefab instance (stored pose = bind, the gate's setup).",
                "Every clip in the pack sampled every 10 frames at the clip's own rate (max 20 samples);",
                "skinned meshes baked per sample. Span = full height span / bind height; drift = lowest",
                "point vs the bind's lowest point, in bind heights; horiz = larger of the X/Z extents /",
                "bind height. The sheets in this folder show the same frames at battle scale.",
                "",
                "Flag rule (plans/2026-12-15-battle-coverage.md): absolute backstops from the gate's",
                $"calibrated in-engine quantities — span > {SpanHigh:0.00} or < {SpanLow:0.00} (Dead exempt from span-low:",
                "lying down is correct), drift < " + DriftLow.ToString("0.00") + $", horiz > {HorizHigh:0.00} — plus clip-relative outliers",
                "(*): an extreme more than 3x the clip's roster IQR from the clip's median (floors 0.10",
                "span / 0.05 drift / 0.15 horiz). Flags are findings for follow-up model work, not a",
                "gate assertion; this run is the baseline distribution.",
                "",
                $"Models scanned: {scans.Count(s => s.Error == null)} of {scans.Count}; (model, clip) rows: {all.Count}; samples: {all.Sum(s => s.Samples)}",
                "",
                "Distribution of per-clip extremes (all models):",
                $"  span max:  median {MedianOf(all.Select(c => c.MaxSpan).ToList()):0.000}, p95 {PercentileOf(all.Select(c => c.MaxSpan).ToList(), 0.95f):0.000}, worst {all.Max(c => c.MaxSpan):0.000}",
                $"  span min:  median {MedianOf(all.Select(c => c.MinSpan).ToList()):0.000}, worst {all.Min(c => c.MinSpan):0.000}",
                $"  drift min: median {MedianOf(all.Select(c => c.MinDrift).ToList()):0.000}, worst {all.Min(c => c.MinDrift):0.000}",
                $"  drift max: median {MedianOf(all.Select(c => c.MaxDrift).ToList()):0.000}, worst {all.Max(c => c.MaxDrift):0.000}",
                $"  horiz max: median {MedianOf(all.Select(c => c.MaxHoriz).ToList()):0.000}, p95 {PercentileOf(all.Select(c => c.MaxHoriz).ToList(), 0.95f):0.000}, worst {all.Max(c => c.MaxHoriz):0.000}",
                "",
                $"FLAGGED ({flags.Count}):",
            };
            lines.AddRange(flags.Count > 0 ? flags : new List<string> { "  (none)" });
            var errored = scans.Where(s => s.Error != null).ToList();
            if (errored.Count > 0)
            {
                lines.Add("");
                lines.Add("SCAN ERRORS:");
                lines.AddRange(errored.Select(s => $"  {s.Model}: {s.Error}"));
            }
            lines.Add("");
            lines.Add("FULL TABLE (model clip samples span[min..max] drift[min..max] horiz<=max):");
            foreach (var s in scans)
            {
                if (s.Error != null) { lines.Add($"{s.Model} — ERROR: {s.Error}"); continue; }
                foreach (var c in s.Clips)
                    lines.Add($"{s.Model} {c.Clip} n={c.Samples} span {c.MinSpan:0.000}..{c.MaxSpan:0.000} drift {c.MinDrift:0.000}..{c.MaxDrift:0.000} horiz <={c.MaxHoriz:0.000}");
            }
            File.WriteAllText(Path.Combine(dir, "deformation-scan.txt"), string.Join("\n", lines));
            return flags.Count;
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
        /// The Lantern Plaza home (plans/2026-12-17-lantern-plaza-3d.md), written to home/: the opening shot
        /// that matches Subarna's eye-level view, the wide shot down the market street, and four turns of
        /// the 360° orbit plus the highest tilt, so every side of the square is seen in the engine.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator HomePlaza()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var cam = App.I.Cam;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var dir = Path.Combine(OutDir, "home");
            Directory.CreateDirectory(dir);
            Texture2D tex = null;
            var flat = new List<string>();
            bool plaza = false;
            try
            {
                var save = Progression.NewSave();
                foreach (var id in new[] { "eira", "pip", "teo" }) save.hunters.Add(new HunterProgress { id = id });
                save.team = new List<string> { "kai", "eira", "pip", "teo" };
                save.tutorialDone = true;
                save.tutorialStep = (int)TutorialStep.Done;
                save.cleared = 3 * GameData.BreachesPerDistrict;   // three districts cleared: three pennants
                save.guideSeen = -1;
                save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                save.login = new LoginState { lastDay = LoginCalendar.Today };
                App.I.ReplaceSave(save);
                yield return null;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                cam.targetTexture = rt;
                Time.captureFramerate = Fps;
                App.I.Show(new SquareScreen());
                for (int f = 0; f < 10; f++) yield return null;
                foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                    if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("plaza-core")) plaza = true;

                var poses = new (string name, (float, float, float)? pose)[]
                {
                    ("home-front", null),
                    ("home-street-wide", (0f, HometownLayout.WidePitch, HometownLayout.WideDistance)),
                    ("home-east", (90f, 8f, 9f)),
                    ("home-back", (180f, 8f, 9f)),
                    ("home-west", (-90f, 8f, 9f)),
                    ("home-top", (30f, HometownLayout.MaxPitch, HometownLayout.WideDistance)),
                };
                foreach (var (name, pose) in poses)
                {
                    SquareScreen.HeldPose = pose;
                    for (int f = 0; f < 45; f++)
                    {
                        Fov(cam, HometownLayout.HFov, (float)W / H);
                        yield return null;
                    }
                    tex = Read(rt, tex);
                    File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(90));
                    if (Brightness(tex) < 0.03f) flat.Add(name);
                }
            }
            finally
            {
                SquareScreen.HeldPose = null;
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                rt.Release();
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
            Debug.Log($"[capture] home written to {dir}");
            Assert.IsTrue(plaza, "The home screen built the old street, not the baked Lantern Plaza");
            Assert.IsEmpty(flat, "These home shots came out black: " + string.Join(", ", flat));
        }

        /// <summary>
        /// The universal battle layout (plans/2026-12-21-universal-battle-layout.md), written to
        /// layout/: the five acceptance cases. Harbor 7 2-2 (a standard three-enemy wave), Harbor 7
        /// 2-4 (a solo giant boss, with one ally knocked out so the turn bar shows it), Hollow Sun
        /// 7-4 on Medium (the Eclipse Wyrm and its two adds, with an add marked as the focus so the
        /// target arc shows), the same fights on narrow (3:4) and tall (9:19.5, 9:21) phones, and
        /// the longest hunter names with all eight type badges (a battle, the Hunters screen and a
        /// badge sheet). Each shot is a JPG named for its case and aspect.
        /// </summary>
        [UnityTest, Timeout(2400000)]
        public IEnumerator BattleLayout()
        {
            yield return Boot();
            var priorJson = PlayerPrefs.GetString(SaveStore.Key, "");
            var priorSave = App.I.Save;
            var priorAuto = BattleScreen.Auto;
            var canvas = App.I.UiRoot.GetComponentInParent<Canvas>();
            var cam = App.I.Cam;
            var dir = Path.Combine(OutDir, "layout");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var flat = new List<string>();
            var report = new List<string>();
            RenderTexture rt = null;
            Texture2D tex = null;
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            PlayerSave LayoutSave(IEnumerable<string> team)
            {
                var save = Progression.NewSave();
                foreach (var id in team.Concat(new[] { "eira", "pip", "teo" }))
                    if (!save.hunters.Any(h => h.id == id)) save.hunters.Add(new HunterProgress { id = id, level = 60 });
                save.team = team.ToList();
                save.tutorialDone = true;
                save.tutorialStep = (int)TutorialStep.Done;
                save.cleared = GameData.Districts.Length * GameData.BreachesPerDistrict - 1;
                save.guideSeen = -1;
                save.tipsSeen = Tips.All.Select(t => t.id).ToList();
                save.login = new LoginState { lastDay = LoginCalendar.Today };
                return save;
            }

            void Target(int w, int h)
            {
                if (rt != null && rt.width == w && rt.height == h) return;
                cam.targetTexture = null;
                if (rt != null) rt.Release();
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                tex = null;
            }

            void Aim()
            {
                if (App.I.Is3D) Fov(cam, Arena.BattleHFov, (float)rt.width / rt.height);
                else cam.orthographicSize = App.WorldWidth / ((float)rt.width / rt.height) * 0.5f;
            }

            void Save(string name)
            {
                tex = Read(rt, tex);
                File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88));
                if (Brightness(tex) < 0.03f) flat.Add(name);
            }

            object BattleOf(BattleScreen s) => typeof(BattleScreen).GetField("_battle", Any)?.GetValue(s);

            // Knocks out the first ally on the field the way a lethal hit would look: health to
            // zero in the rules, the unit falls, and the turn bar marks it.
            void KnockOut(BattleScreen s)
            {
                var battle = BattleOf(s) as Ranksurge.Core.Battle;
                var units = typeof(Ranksurge.Core.Battle).GetField("_units", Any)?.GetValue(battle) as System.Collections.IList;
                var views = typeof(BattleScreen).GetField("_views", Any)?.GetValue(s) as Dictionary<string, UnitView>;
                if (battle == null || units == null || views == null) { report.Add("knock-out: battle internals not found"); return; }
                foreach (var u in units)
                {
                    var t = u.GetType();
                    if (!Equals(t.GetField("side").GetValue(u), Side.Ally)) continue;
                    if ((string)t.GetField("defId").GetValue(u) == "kai") continue;
                    var id = (string)t.GetField("id").GetValue(u);
                    t.GetField("hp").SetValue(u, 0.0);
                    if (views.TryGetValue(id, out var v)) App.I.StartCoroutine(v.Die());
                    var mark = typeof(BattleScreen).GetMethod("MarkKnockedOut", Any);
                    if (mark != null) mark.Invoke(s, new object[] { id });
                    else typeof(BattleScreen).GetMethod("RefreshTurnStrip", Any)?.Invoke(s, null);
                    report.Add("knock-out: " + t.GetField("name").GetValue(u));
                    return;
                }
            }

            // Marks the smallest enemy (an add, not the boss) as the team's focus.
            void FocusAnAdd(BattleScreen s)
            {
                var battle = BattleOf(s) as Ranksurge.Core.Battle;
                if (battle == null) return;
                var add = battle.Units.Where(u => u.side == Side.Enemy && !u.boss && u.alive).OrderBy(u => u.maxHp).FirstOrDefault();
                if (add == null) return;
                battle.Focus = add.id;
                typeof(BattleScreen).GetMethod("RefreshFocus", Any)?.Invoke(s, null);
                report.Add("focus: " + add.name);
            }

            IEnumerator Fight(string name, int w, int h, IEnumerable<string> team, int d, int b, Difficulty tier = Difficulty.Normal, bool ko = false, bool focus = false)
            {
                Target(w, h);
                App.I.ReplaceSave(LayoutSave(team));
                BattleScreen.Auto = false;
                yield return null;
                var screen = new BattleScreen(d, b, null, tier);
                App.I.Show(screen);
                for (int f = 0; f < Fps * 6; f++)
                {
                    Aim();
                    yield return null;
                    if (f == Fps * 3 && ko) KnockOut(screen);
                    if (f == Fps * 3 && focus) FocusAnAdd(screen);
                }
                Aim();
                yield return null;
                Save(name);
                Time.timeScale = 1f;
                App.I.TimeScale = 1f;
            }

            IEnumerator Still(string name, int w, int h, GameScreen screen, int frames = 20)
            {
                Target(w, h);
                App.I.Show(screen);
                for (int f = 0; f < frames; f++) { Aim(); yield return null; }
                Save(name);
            }

            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                Time.captureFramerate = Fps;
                var team = new[] { "kai", "eira", "pip", "teo" };
                var longNames = new[] { "estelle", "isolde", "amara", "wren" };

                // The stats hint shows for a phone's first few battles: start from none seen, so the
                // first three shots (cases 1 to 3) show it.
                var priorHint = PlayerPrefs.GetInt(BattleScreen.StatsHintKey, 0);
                PlayerPrefs.DeleteKey(BattleScreen.StatsHintKey);
                // 1. A standard three-enemy wave.
                yield return Fight("1-harbor-2-2-9x16", 720, 1280, team, 1, 1);
                // 2. A solo giant boss, one ally knocked out.
                yield return Fight("2-harbor-2-4-9x16", 720, 1280, team, 1, 3, ko: true);
                // 3. Boss and adds, an add marked as the focus.
                yield return Fight("3-hollow-sun-7-4-medium-9x16", 720, 1280, team, 6, 3, Difficulty.Medium, focus: true);
                // 4. Narrow and tall phones.
                yield return Fight("4-hollow-sun-7-4-medium-3x4", 960, 1280, team, 6, 3, Difficulty.Medium, focus: true);
                yield return Fight("4-hollow-sun-7-4-medium-9x19.5", 720, 1560, team, 6, 3, Difficulty.Medium, focus: true);
                yield return Fight("4-hollow-sun-7-4-medium-9x21", 720, 1680, team, 6, 3, Difficulty.Medium, focus: true);
                yield return Fight("4-harbor-2-2-3x4", 960, 1280, team, 1, 1);
                yield return Fight("4-harbor-2-2-9x21", 720, 1680, team, 1, 1);
                // 5. The longest names, and every type badge.
                yield return Fight("5-long-names-harbor-2-2-9x16", 720, 1280, longNames, 1, 1);
                App.I.ReplaceSave(LayoutSave(longNames));
                yield return null;
                yield return Still("5-hunters-screen-9x16", 720, 1280, new RosterScreen());
                yield return Still("5-type-badges-9x16", 720, 1280, new BadgeSheet());
                App.I.Show(new BlankScreen());
                PlayerPrefs.SetInt(BattleScreen.StatsHintKey, priorHint);
                yield return null;
            }
            finally
            {
                Time.captureFramerate = 0;
                cam.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                if (rt != null) rt.Release();
                BattleScreen.Auto = priorAuto;
                if (priorSave != null) App.I.ReplaceSave(priorSave);
                if (string.IsNullOrEmpty(priorJson)) PlayerPrefs.DeleteKey(SaveStore.Key);
                else PlayerPrefs.SetString(SaveStore.Key, priorJson);
                PlayerPrefs.Save();
            }
            File.WriteAllText(Path.Combine(dir, "layout.txt"), string.Join("\n", report) + "\n");
            Debug.Log($"[capture] layout shots written to {dir}");
            Assert.IsEmpty(flat, "These layout shots came out black: " + string.Join(", ", flat));
        }

        /// <summary>Every type badge at the sizes the game draws it (nameplate, turn bar, skill tray, roster card), on a dark field.</summary>
        sealed class BadgeSheet : GameScreen
        {
            protected override void Build()
            {
                var bg = Ui.Panel(Root, new Color(0.05f, 0.05f, 0.08f, 1f), "bg");
                bg.rectTransform.Fill();
                var title = Ui.Text(Root, "Type badges at phone scale", 40, Palette.TextMain, TextAnchor.MiddleCenter, true);
                title.rectTransform.At(0.5f, 1, 0, -120, 1000, 60);
                var types = (Affinity[])System.Enum.GetValues(typeof(Affinity));
                float[] sizes = { 30, 37, 52, 64 };
                for (int i = 0; i < types.Length; i++)
                {
                    float y = -260 - i * 180;
                    var label = Ui.Text(Root, Affinities.Name(types[i]), 34, Icons.AffinityColor(types[i]), TextAnchor.MiddleLeft, true);
                    label.rectTransform.At(0, 1, 60, y, 260, 60);
                    for (int k = 0; k < sizes.Length; k++)
                    {
                        var badge = Icons.TypeBadge(Root, types[i]);
                        badge.rectTransform.AtC(0, 1, 420 + k * 150, y, sizes[k], sizes[k]);
                    }
                }
            }
        }

        /// <summary>The hunters the current Meshy PR brings in (plans/2026-12-20-new-hunters-join.md).</summary>
        static readonly string[] BatchHunters = { "liv", "estelle", "nikolai", "oren", "tamsin", "isolde", "anton", "jola", "malik", "rowan", "brix", "kiri", "noelle" };

        /// <summary>Battle teams for the shots: every Dec 20 hunter fights at least once, and the last team puts Tamsin and Liv beside already verified hunters (Kai, Eira) to compare facing and scale.</summary>
        static readonly string[][] BatchTeams =
        {
            new[] { "liv", "isolde", "estelle", "anton" },
            new[] { "brix", "noelle", "nikolai", "jola" },
            new[] { "kiri", "oren", "malik", "rowan" },
            new[] { "kai", "tamsin", "eira", "liv" },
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
                    foreach (var id in BatchHunters.Concat(new[] { "eira", "kai" }))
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
    /// Runs in the editor before play mode starts: batch mode skips ProjectSetup, so the whole project
    /// setup runs here (ProjectSetup.Assets, called by name to keep this assembly runtime-only).
    /// It must be ALL the assets, not a cherry-picked subset, and none of the scene or player half: ProjectSetup is the only thing that
    /// creates the URP pipeline asset and assigns it as the default render pipeline, and the repo
    /// carries no ProjectSettings beyond ProjectVersion.txt. Without it the captures render with the
    /// Built-in pipeline, where the weapon props' URP Lit materials have no usable pass and Unity
    /// silently substitutes the magenta error shader — while the hunters and monsters, on the
    /// pipeline-agnostic Ranksurge/Hunter shader, look fine (plans/2026-12-15-prop-shader-fix.md).
    /// ProjectSetup.Assets itself runs HunterModelSetup, MonsterModelSetup and WeaponPropSetup.
    /// After it, the reduced-cost capture pipeline replaces the production one (still URP):
    /// the production asset's shadows/HDR/bloom cost &gt;= 5 s/frame on the headless llvmpipe
    /// rasterizer, so no capture battery could finish under it (PR #159's measurements).
    /// </summary>
    public sealed class CaptureSetup : IPrebuildSetup
    {
        public void Setup()
        {
#if UNITY_EDITOR
            var t = System.Type.GetType("Ranksurge.EditorTools.ProjectSetup, Ranksurge.Editor");
            Assert.IsNotNull(t, "ProjectSetup not found");
            var open = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            t.GetMethod("Assets", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, null);
            // Swap to the reduced-cost capture pipeline (still URP, so URP Lit props render truly;
            // the production pipeline's shadows/HDR/bloom cost >= 5 s/frame on the headless
            // llvmpipe rasterizer and no capture battery could finish — ProjectSetup.UseCapturePipeline,
            // plans/2026-12-15-qa-fix-all.md).
            t.GetMethod("UseCapturePipeline", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, null);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            // The test runner's scene must still be open, or play mode starts without the test and hangs until GitHub stops it.
            Assert.IsTrue(open == UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "the setup replaced the test runner's scene, so no capture would start");
#endif
        }
    }
}

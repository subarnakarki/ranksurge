using System;
using System.Collections;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Plays one story scene with no title card: straight into each line with its shot (the district's painted stage with a slow push in, the night
    /// sky splitting open, or key art), portraits that slide in and move while they talk, effects, subtitles and the
    /// line's voice clip when one exists (Resources/Voice/&lt;Story.VoiceKey&gt;). Tap to finish a line or go on; Skip ends it.
    /// A scene with a video plays that instead, and falls back to the above when it can't (plans/2026-12-25-story-videos.md).
    /// </summary>
    public sealed class CutsceneScreen : GameScreen
    {
        readonly StoryScene _scene;
        readonly Func<GameScreen> _next;
        readonly string _videoPath;
        readonly VideoWatch _watch = new VideoWatch();
        CutsceneVideo _video;
        GameObject _videoSkip;

        Transform _set;            // world objects for the current backdrop
        string _setKind;           // "arena", "sky", "key", "dark"
        Arena _arena;
        Monster3D _monster;
        MonsterModel3D _monsterRig;
        string _monsterId;
        SpriteRenderer _keyArt;
        readonly List<Transform> _crack = new List<Transform>();

        Image _fade, _flash, _dark, _left, _right, _plate;
        Text _name, _line, _narration, _hint;
        RectTransform _box;
        AudioSource _voice;
        string _leftId, _rightId;
        Color _leftTint = Color.white, _rightTint = Color.white;

        string _cam = "still";
        float _shotT, _shotLen = 4f;
        bool _tapped, _done;
        int _talking; // 0 nobody, 1 left, 2 right

        public CutsceneScreen(string sceneId, Func<GameScreen> next)
        {
            _scene = Story.Get(sceneId);
            _next = next ?? (() => new HomeScreen());
            _videoPath = _scene == null ? null : CutsceneVideo.Find(_scene.id);
        }

        /// <summary>Plays a scene before <paramref name="next"/> if the player hasn't seen it yet, otherwise goes straight on.</summary>
        public static void PlayOnce(string sceneId, Func<GameScreen> next)
        {
            var app = App.I;
            if (Story.Get(sceneId) != null && !Story.Seen(app.Save, sceneId)) app.Show(new CutsceneScreen(sceneId, next));
            else app.Show(next());
        }

        /// <summary>Starts a breach, with its district's opening scene first when that is still to be seen (Story.BeforeFight).</summary>
        public static void ToFight(int district, int breach, IEnumerable<OathId> oaths = null, Difficulty tier = Difficulty.Normal)
        {
            GameScreen Fight() => new BattleScreen(district, breach, oaths, tier);
            string scene = Story.BeforeFight(App.I.Save, district, breach, tier);
            App.I.Show(scene != null ? new CutsceneScreen(scene, Fight) : Fight());
        }

        protected override void Build()
        {
            if (_scene == null) { App.Show(_next()); return; }
            if (_videoPath == null) { Illustrated(); return; }
            try { _video = CutsceneVideo.Play(_videoPath); }
            catch (Exception e) { Debug.LogWarning("Story video not started: " + e.Message); }
            if (_video == null) { Music.Play(Music.Track.Story); Illustrated(); return; }
            var skip = Ui.Button(Root, "Skip", Skip, Ui.Style.Secondary, 40);
            skip.GetComponent<RectTransform>().At(1, 1, -24, -40, 200, 70);
            _videoSkip = skip.gameObject;
        }

        /// <summary>The scene from the game's own pictures, voices and subtitles.</summary>
        void Illustrated()
        {
            var host = new GameObject("voice");
            host.transform.SetParent(World, false);
            _voice = host.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0;
            _voice.volume = Volumes.Voices * Volumes.Voices;

            BuildUi();
            App.StartCoroutine(Run());
        }

        public override void Back() => Skip();

        /// <summary>Back during the tutorial skips the scene, like the Skip button.</summary>
        public override void TutorialBack() => Skip();

        void Skip()
        {
            if (_video == null || _watch.Skip()) Finish();
        }

        public override void Close()
        {
            Music.Release(this);
            CameraBackdrop.Live = null;
            // Another screen came in between: the video goes too. After Finish it stays for its fade and goes by itself.
            if (_video != null) _video.Drop();
        }

        /// <summary>A video has its own sound, so the music stops for it. The next screen starts its own.</summary>
        public override Music.Track Song => _videoPath != null ? Music.Track.None : Music.Track.Story;

        void WatchVideo(float dt)
        {
            switch (_watch.Tick(dt, _video.Time, _video.Length, _video.Ended, _video.Failed))
            {
                case VideoStep.Finish: Finish(); break;
                case VideoStep.Illustrate:
                    _video.Drop();
                    _video = null;
                    UnityEngine.Object.Destroy(_videoSkip);
                    Music.Play(Music.Track.Story);
                    Illustrated();
                    break;
            }
        }

        // ---------- UI ----------

        void BuildUi()
        {
            // Letterbox bars make it read as a film, and hold the narration.
            var top = Ui.Image(FullRoot, Art.Pixel, Color.black, "bar-top");
            top.rectTransform.Strip(true, 0, 170);
            var bottom = Ui.Image(FullRoot, Art.Pixel, Color.black, "bar-bottom");
            bottom.rectTransform.Strip(false, 0, 300);

            _dark = Ui.Image(FullRoot, Art.GradientV, new Color(0, 0, 0, 0), "dark");
            _dark.rectTransform.Fill();
            _dark.raycastTarget = false;

            _left = Portrait("left", 0);
            _right = Portrait("right", 1);

            // The subtitle box is shared with the tutorial's guided prompts (SubtitleBox).
            var sub = new SubtitleBox(Root);
            _box = sub.Box; _plate = sub.Plate; _name = sub.Name; _line = sub.Line;

            _narration = Rift.Words(Root, "", 42, Rift.Text, TextAnchor.MiddleCenter).Shadowed();
            _narration.fontStyle = FontStyle.Italic;
            _narration.rectTransform.At(0.5f, 0, 0, 30, 1000, 240);
            _narration.rectTransform.pivot = new Vector2(0.5f, 0);

            _flash = Ui.Image(FullRoot, Art.Pixel, new Color(1, 0.97f, 0.85f, 0), "flash");
            _flash.rectTransform.Fill();
            _flash.raycastTarget = false;
            _fade = Ui.Image(FullRoot, Art.Pixel, Color.black, "fade");
            _fade.rectTransform.Fill();
            _fade.raycastTarget = false;

            // The whole screen advances the scene; Skip sits above it.
            var hit = Ui.Image(Root, Art.Pixel, new Color(0, 0, 0, 0), "tap");
            hit.rectTransform.Fill();
            hit.Tappable(() => _tapped = true);
            var skip = Ui.Button(Root, "Skip", Finish, Ui.Style.Secondary, 40);
            skip.GetComponent<RectTransform>().At(1, 1, -24, -40, 200, 70);
            _hint = Rift.Words(Root, "Tap to continue", Rift.Small, Rift.Text, TextAnchor.MiddleRight);
            _hint.rectTransform.At(1, 0, -30, 290, 400, 30);
            _hint.raycastTarget = false;
            _box.gameObject.SetActive(false);
        }

        Image Portrait(string name, int side)
        {
            var img = Ui.Image(Root, null, Color.white, name);
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(side, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(640, 900);
            rt.anchoredPosition = new Vector2(side == 0 ? 260 : -260, 520);
            img.gameObject.SetActive(false);
            return img;
        }

        static Sprite PortraitSprite(string id, out Color tint)
        {
            tint = Color.white;
            if (string.IsNullOrEmpty(id)) return null;
            if (id == "veyra")
            {
                var painted = Art.Painted("veyra-cutin", 0f);
                if (painted != null) return painted;
                tint = Palette.Hex("#B9A6FF");
                return Art.MonsterBody("wraith", true);
            }
            if (id.StartsWith("m:")) return Art.BossCutin(id.Substring(2));
            return Art.HeroBody(id, "");
        }

        // ---------- flow ----------

        IEnumerator Run()
        {
            // No title card (Subarna, Dec 12): the first shot fades in from black right away.
            for (int i = 0; i < _scene.lines.Length && !_done; i++)
                yield return PlayLine(i, _scene.lines[i]);
            if (!_done) Finish();
        }

        IEnumerator PlayLine(int index, StoryLine l)
        {
            // New backdrop: fade through black.
            string kind = string.IsNullOrEmpty(l.bg) ? "arena" : l.bg;
            if (kind != _setKind)
            {
                if (_fade.color.a < 0.99f) yield return Tween.Value(0.25f, k => _fade.color = new Color(0, 0, 0, Mathf.Max(_fade.color.a, k)));
                BuildSet(kind);
            }
            ShowMonster(kind == "arena" ? l.show : null);
            StartShot(l.cam);
            if (_fade.color.a > 0) yield return Tween.Value(0.35f, k => _fade.color = new Color(0, 0, 0, 1 - k));

            SetPortraits(l);
            Effects(l);

            var speaker = Story.SpeakerOf(l);
            bool narrator = speaker.id == "narrator";
            _box.gameObject.SetActive(!narrator);
            _narration.gameObject.SetActive(narrator);
            if (!narrator)
            {
                _name.text = speaker.name;
                _plate.color = Palette.Hex(speaker.hex);
                _plate.gameObject.SetActive(!string.IsNullOrEmpty(speaker.name));
            }
            var target = narrator ? _narration : _line;
            target.text = "";
            _talking = narrator ? 0 : Talker(l.speaker);

            var clip = Resources.Load<AudioClip>("Voice/" + Story.VoiceKey(_scene.id, index));
            float hold = (float)Story.ReadSeconds(l.text);
            if (clip != null) { _voice.clip = clip; _voice.Play(); hold = clip.length + 0.6f; if (Volumes.Voices > 0) Music.Dip(this, 0.35f); }

            // Type the line out; a tap shows it all.
            _tapped = false;
            float shown = 0, rate = clip != null ? Mathf.Max(18, l.text.Length / Mathf.Max(0.5f, clip.length)) : 42;
            while (shown < l.text.Length && !_tapped && !_done)
            {
                shown += Time.deltaTime * rate;
                target.text = l.text.Substring(0, Mathf.Min(l.text.Length, (int)shown));
                yield return null;
            }
            target.text = l.text;
            _tapped = false;

            // Then wait for the voice or the reading time, or a tap.
            float t = 0;
            while (!_tapped && !_done && (t < hold || (_voice.isPlaying && t < hold + 4)))
            {
                t += Time.deltaTime;
                if (!_voice.isPlaying && clip != null && t > clip.length) _talking = 0;
                yield return null;
            }
            _voice.Stop();
            Music.Release(this);
            _talking = 0;
            _tapped = false;
        }

        /// <summary>Which portrait is talking: the one whose id is the speaker, or the boss portrait for a boss line.</summary>
        int Talker(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return 0;
            if (speaker == _leftId) return 1;
            if (speaker == _rightId) return 2;
            if (speaker.StartsWith("boss:"))
                return _rightId != null && _rightId.StartsWith("m:") ? 2 : _leftId != null && _leftId.StartsWith("m:") ? 1 : 0;
            return 0;
        }

        void Finish()
        {
            if (_done) return;
            _done = true;
            if (_scene != null) { Story.MarkSeen(Save, _scene.id); App.Persist(); }
            if (_video != null) _video.FadeOut();
            App.Show(_next());
        }

        // ---------- backdrops ----------

        void BuildSet(string kind)
        {
            if (_set != null) UnityEngine.Object.Destroy(_set.gameObject);
            _crack.Clear();
            _arena = null; _monster = null; _monsterRig = null; _monsterId = null; _keyArt = null;
            Fx.ClearAll();
            _set = new GameObject("set").transform;
            _set.SetParent(World, false);
            _setKind = kind;

            if (kind == "arena")
            {
                // The battle's own painting: a district's first stage, or the boss's stage for an ending.
                int stage = _scene.kind == StoryKind.Ending ? GameData.BreachesPerDistrict - 1 : 0;
                _arena = new Arena(_set, _scene.district, stage: stage, backdrop: Art.StageBackdrop(GameData.Districts[_scene.district].id, stage));
                if (_arena.Painted)
                {
                    CameraBackdrop.Live = new[] { Arena.StoryFeet };
                    // A screen wider than 1:2 sees more to the sides instead of less at the top, or the monster loses its head.
                    float wide = Mathf.Max(1, App.I.Cam.aspect / 0.5f);
                    App.Camera3D(Arena.StoryCamPos, Arena.StoryCamLook, 2 * Mathf.Atan(Mathf.Tan(Arena.HFov * 0.5f * Mathf.Deg2Rad) * wide) * Mathf.Rad2Deg);
                }
                else App.Camera3D(Arena.CamPos, Arena.CamLook, Arena.HFov);
                return;
            }
            App.Camera2D();
            if (kind == "key")
            {
                _keyArt = Chrome.WorldBackdrop(_set, "kai-key", 0, 0.1f);
            }
            else if (kind == "sky")
            {
                BuildSky();
            }
        }

        /// <summary>The night of the Surge: a dark sky over the Kaelport skyline, with a gold crack that can open across it.</summary>
        void BuildSky()
        {
            float hh = App.I.HalfHeight, w = App.I.VisibleWidth;
            var sky = new GameObject("sky").AddComponent<SpriteRenderer>();
            sky.transform.SetParent(_set, false);
            sky.sprite = Art.GradientV;
            sky.color = Palette.Hex("#2A1E4A");
            sky.sortingOrder = Fx.OrderBack - 12;
            var b = sky.sprite.bounds.size;
            sky.transform.localScale = new Vector3(w / b.x * 1.1f, hh * 2 / b.y * 1.05f, 1);
            var night = new GameObject("night").AddComponent<SpriteRenderer>();
            night.transform.SetParent(_set, false);
            night.sprite = Art.Pixel;
            night.color = Palette.Hex("#07060D");
            night.sortingOrder = Fx.OrderBack - 13;
            night.transform.localScale = new Vector3(w * 30, hh * 60, 1);

            // Skyline: towers of random height, darker in front.
            var rnd = new System.Random(7);
            for (int layer = 0; layer < 2; layer++)
            {
                float x = -w * 0.6f;
                while (x < w * 0.6f)
                {
                    float bw = 0.35f + (float)rnd.NextDouble() * 0.7f;
                    float bh = (layer == 0 ? 2.2f : 1.2f) + (float)rnd.NextDouble() * (layer == 0 ? 4.5f : 3f);
                    var tower = new GameObject("tower").AddComponent<SpriteRenderer>();
                    tower.transform.SetParent(_set, false);
                    tower.sprite = Art.Pixel;
                    tower.color = layer == 0 ? Palette.Hex("#141024") : Palette.Hex("#0A0812");
                    tower.sortingOrder = Fx.OrderBack - 9 + layer;
                    var pb = Art.Pixel.bounds.size;
                    tower.transform.localScale = new Vector3(bw / pb.x, bh / pb.y, 1);
                    tower.transform.position = new Vector3(x + bw / 2, -hh + 2.6f + bh / 2 - (layer == 1 ? 0.4f : 0), 0);
                    // A few lit windows.
                    if (layer == 1)
                        for (int k = 0; k < 3; k++)
                        {
                            if (rnd.NextDouble() < 0.4) continue;
                            var win = new GameObject("win").AddComponent<SpriteRenderer>();
                            win.transform.SetParent(_set, false);
                            win.sprite = Art.Pixel;
                            win.color = Palette.Gold.WithA(0.55f);
                            win.sortingOrder = Fx.OrderBack - 7;
                            win.transform.localScale = new Vector3(0.06f / pb.x, 0.08f / pb.y, 1);
                            win.transform.position = new Vector3(x + bw * (0.25f + 0.25f * k), -hh + 2.6f + (float)rnd.NextDouble() * bh * 0.8f, 0);
                        }
                    x += bw + 0.05f;
                }
            }

            // The crack: a jagged gold line across the upper sky, hidden until a line opens it.
            var p = new Vector3(-w * 0.55f, hh * 0.45f, 0);
            for (int i = 0; i < 9; i++)
            {
                var q = p + new Vector3(w * 0.13f, (float)(rnd.NextDouble() - 0.5) * 1.6f, 0);
                var seg = new GameObject("crack").AddComponent<SpriteRenderer>();
                seg.transform.SetParent(_set, false);
                seg.sprite = Art.Glow;
                seg.color = Palette.GoldLight.WithA(0);
                seg.sortingOrder = Fx.OrderBack - 6;
                var d = q - p;
                seg.transform.position = (p + q) / 2;
                seg.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                var gb = Art.Glow.bounds.size;
                seg.transform.localScale = new Vector3(d.magnitude * 1.3f / gb.x, 0.35f / gb.y, 1);
                _crack.Add(seg.transform);
                p = q;
            }
        }

        /// <summary>The on-stage monster's root, whichever body is showing.</summary>
        Transform ShownMonster => _monsterRig != null ? _monsterRig.Root : _monster?.Root;

        void ShowMonster(string id)
        {
            if (id == _monsterId) return;
            if (_monster != null) UnityEngine.Object.Destroy(_monster.Root.gameObject);
            _monster = null;
            if (_monsterRig != null) UnityEngine.Object.Destroy(_monsterRig.Root.gameObject);
            _monsterRig = null;
            _monsterId = id;
            if (string.IsNullOrEmpty(id) || _set == null) return;
            // The real boss models first (they shipped in PRs #105/#110; cutscenes kept the
            // code-built bodies until the 2026-12-15 review). Primitives remain the fallback.
            var key = MonsterModels.KeyFor(id, true);
            if (key != null)
            {
                _monsterRig = new MonsterModel3D(_set, key, Palette.HpEnemy, 5.3f);
                _monsterRig.Root.position = Arena.StoryFeet;
                var d = Arena.CamPos - _monsterRig.Root.position; d.y = 0;
                _monsterRig.Root.rotation = Quaternion.LookRotation(d);
                return;
            }
            if (!Monster3D.Has(id)) return;
            _monster = new Monster3D(_set, id, true, Palette.HpEnemy, 5.3f);
            _monster.Root.position = Arena.StoryFeet;
            var d2 = Arena.CamPos - _monster.Root.position; d2.y = 0;
            _monster.Root.rotation = Quaternion.LookRotation(d2);
        }

        // ---------- camera ----------

        void StartShot(string cam)
        {
            _cam = string.IsNullOrEmpty(cam) ? "still" : cam;
            _shotT = 0;
            _shotLen = 6f;
        }

        void PoseCamera(float k)
        {
            if (_setKind != "arena") return;
            if (_arena != null && _arena.Painted)
            {
                // The painting is flat, so the camera doesn't circle: it moves in, or out for a "rise", and the painting grows with it.
                float near = _cam == "push" ? 1 + 0.12f * k : _cam == "rise" ? 1.12f - 0.12f * k : 1 + 0.05f * k;
                _arena.Backdrop.Closer = near;
                var at = Arena.StoryFeet + (Arena.StoryCamPos - Arena.StoryFeet) / near;
                App.SetCameraPose(at, Quaternion.LookRotation(Arena.StoryCamLook - Arena.StoryCamPos));
                return;
            }
            Vector3 focus = new Vector3(0, 2f, Arena.EnemyZ);
            Vector3 pos, look;
            switch (_cam)
            {
                case "pan":
                    pos = new Vector3(Mathf.Lerp(-7f, 7f, k), 6f, -6f); look = new Vector3(Mathf.Lerp(-3f, 3f, k), 1.5f, 8f); break;
                case "push":
                    pos = Vector3.Lerp(new Vector3(0, 7f, -12f), new Vector3(0, 4.5f, 0f), k); look = focus + Vector3.up * 1.5f; break;
                case "rise":
                    pos = Vector3.Lerp(new Vector3(0, 1.4f, -3f), new Vector3(0, 11f, -9f), k); look = Vector3.Lerp(new Vector3(0, 3f, 9f), new Vector3(0, 1f, 8f), k); break;
                case "orbit":
                    float a = Mathf.Lerp(-40f, 40f, k) * Mathf.Deg2Rad;
                    pos = focus + new Vector3(Mathf.Sin(a) * 12f, 4f, -Mathf.Cos(a) * 12f); look = focus + Vector3.up; break;
                default:
                    pos = Vector3.Lerp(Arena.CamPos, Arena.CamPos + new Vector3(0.8f, -0.5f, 1.5f), k); look = Arena.CamLook + Vector3.up * 1.2f; break;
            }
            App.SetCameraPose(pos, Quaternion.LookRotation(look - pos));
        }

        // ---------- portraits and effects ----------

        void SetPortraits(StoryLine l)
        {
            Place(_left, ref _leftId, ref _leftTint, l.left, 0);
            Place(_right, ref _rightId, ref _rightTint, l.right, 1);
        }

        void Place(Image img, ref string current, ref Color baseTint, string id, int side)
        {
            if (id == current) return;
            current = id;
            var sprite = PortraitSprite(id, out var tint);
            if (sprite == null) { img.gameObject.SetActive(false); return; }
            img.sprite = sprite;
            baseTint = tint;
            img.color = tint;
            img.gameObject.SetActive(true);
            var rt = img.rectTransform;
            rt.localScale = new Vector3(side == 0 ? 1 : -1, 1, 1);
            float home = side == 0 ? 260 : -260, from = side == 0 ? -400 : 400;
            App.StartCoroutine(Tween.Value(0.45f, k => { if (rt) rt.anchoredPosition = new Vector2(Mathf.Lerp(from, home, k), 520); }, Ease.OutCubic));
        }

        void Effects(StoryLine l)
        {
            bool sky = _setKind == "sky";
            if (l.Has("crack") && sky) App.StartCoroutine(OpenCrack());
            if (l.Has("shake")) Fx.Shake(0.5f);
            if (l.Has("flash")) App.StartCoroutine(Tween.Value(0.6f, k => _flash.color = _flash.color.WithA(0.85f * (1 - k))));
            if (l.Has("bind")) App.StartCoroutine(Bind());
            float targetDark = l.Has("dark") ? 0.55f : 0f;
            App.StartCoroutine(Tween.Value(0.6f, k => _dark.color = new Color(0, 0, 0, Mathf.Lerp(_dark.color.a, targetDark, k))));
            if (l.Has("smoke")) Burst(Fx.Kind.Smoke, new Color(0.25f, 0.22f, 0.2f, 0.6f), 30, 1.2f, 1.6f, 2.5f);
            if (l.Has("rift")) Burst(Fx.Kind.Glow, Palette.Hex("#A78BFA"), 26, 1.6f, 0.5f, 1.6f);
            Sfx.Play(l.Has("shake") ? Sfx.HeavyHit : Sfx.Whoosh, 0.35f);
        }

        void Burst(Fx.Kind kind, Color color, int count, float speed, float size, float life)
        {
            Vector3 c = _setKind == "arena" ? new Vector3(0, 2f, Arena.EnemyZ) : new Vector3(0, -App.I.HalfHeight + 3f, 0);
            for (int i = 0; i < 4; i++)
                Fx.Burst(kind, c + new Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-0.5f, 1.5f), 0), color, count / 4, speed, size, life, 90, 120, 0.8f);
        }

        IEnumerator OpenCrack()
        {
            Sfx.Play(Sfx.Boom, 0.6f, 0.7f);
            for (int i = 0; i < _crack.Count; i++)
            {
                var sr = _crack[i] ? _crack[i].GetComponent<SpriteRenderer>() : null;
                if (sr == null) yield break;
                sr.color = Palette.SurgeCore.WithA(1);
                Fx.Burst(Fx.Kind.Spark, _crack[i].position, Palette.SurgeGold, 10, 3f, 0.12f, 0.6f);
                yield return new WaitForSeconds(0.06f);
            }
        }

        /// <summary>The Echo leaves the fallen boss as gold light and is pulled into Kai's chain.</summary>
        IEnumerator Bind()
        {
            Sfx.Play(Sfx.Chain, 0.7f);
            var shown = ShownMonster;
            Vector3 from = shown != null ? shown.position + Vector3.up * 2.5f : new Vector3(0, 3f, Arena.EnemyZ);
            Vector3 size = _monster != null ? _monster.Root.localScale : Vector3.one;
            // To the bottom of the picture, where Kai's portrait is.
            var to = _arena != null && _arena.Painted ? Arena.StoryCamPos + new Vector3(-0.6f, -2.6f, 3f) : Arena.CamPos + new Vector3(0, -3f, 6f);
            for (int i = 0; i < 20; i++)
            {
                float k = i / 19f;
                var p = Vector3.Lerp(from, to, k);
                Fx.Burst(Fx.Kind.Glow, p, Palette.SurgeGold, 6, 0.6f, 0.4f, 0.8f);
                if (_monster != null) _monster.Root.localScale = size * Mathf.Lerp(1f, 0.15f, k);
                yield return new WaitForSeconds(0.05f);
            }
            if (_monster != null) _monster.SetActive(false);
            Sfx.Play(Sfx.RevealBig, 0.6f);
        }

        // ---------- per frame ----------

        public override void Tick(float dt)
        {
            if (_scene == null) return;
            if (_video != null) { if (!_done) WatchVideo(Time.unscaledDeltaTime); return; }
            _shotT += dt;
            float k = Ease.InOutCubic(Mathf.Clamp01(_shotT / _shotLen));
            PoseCamera(k);
            _arena?.Tick(dt, Array.Empty<UnitView>());
            _monster?.Tick(Time.time, 0.3f);
            _monsterRig?.Tick(Time.time, 0.3f);
            if (_keyArt != null) _keyArt.transform.localScale *= 1 + dt * 0.012f;

            float t = Time.time;
            Animate(_left, _leftTint, _talking == 1, t, 0);
            Animate(_right, _rightTint, _talking == 2, t, 1);
            if (_hint) _hint.color = Palette.TextDim.WithA(0.45f + 0.3f * Mathf.Sin(t * 3));

            if (_setKind == "sky" || _setKind == "key")
            {
                float hh = App.I.HalfHeight;
                if (UnityEngine.Random.value < dt * 14)
                    Fx.Burst(Fx.Kind.Ember, new Vector3(UnityEngine.Random.Range(-5.4f, 5.4f), -hh + UnityEngine.Random.Range(0f, 3f), 0), Palette.SurgeGold, 1, 1.2f, 0.14f, 3.5f, 90, 40, 0.1f);
                foreach (var c in _crack)
                    if (c) { var sr = c.GetComponent<SpriteRenderer>(); if (sr.color.a > 0) sr.color = Palette.SurgeCore.WithA(0.75f + 0.25f * Mathf.Sin(t * 6 + c.position.x)); }
            }
        }

        /// <summary>Breathing for everyone on screen; the speaker bobs a little and stands in full light, the listener dims.</summary>
        static void Animate(Image img, Color tint, bool talking, float t, int side)
        {
            if (img == null || !img.gameObject.activeSelf) return;
            var rt = img.rectTransform;
            float breathe = 1 + Mathf.Sin(t * 1.8f + side) * 0.012f;
            float bob = talking ? Mathf.Abs(Mathf.Sin(t * 11f)) * 8f : 0;
            float sx = side == 0 ? 1 : -1;
            rt.localScale = new Vector3(sx * (talking ? 1.04f : 1f), breathe * (talking ? 1.04f : 1f), 1);
            var p = rt.anchoredPosition; p.y = 520 + bob; rt.anchoredPosition = p;
            float lit = talking ? 1f : 0.55f;
            var want = new Color(tint.r * lit, tint.g * lit, tint.b * lit, 1);
            var c = img.color;
            img.color = new Color(Mathf.MoveTowards(c.r, want.r, 0.05f), Mathf.MoveTowards(c.g, want.g, 0.05f), Mathf.MoveTowards(c.b, want.b, 0.05f), 1);
        }
    }
}

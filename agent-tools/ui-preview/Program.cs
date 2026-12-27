// Runs the game's real menu screens without Unity and writes what each one draws, for draw.js to turn into pictures.
//   dotnet run -- <out-dir> <WxH> <steps.txt>    then    node draw.js <out-dir> [pictures of hunters]
// Steps, one a line: save <hunters> <kai level> <hunter level> <district> <pieces> | open home|team|gear <who>|roster|hunter <who>|fight <district 0-6> <breach 0-3>|map [district 0-6]|today|goals | day [hunter back from a trip] [hunter away] | sealed <normal> [medium] | close <team slot> (Home, step close) |
// away <hours> [boss district] [who struck last] [turns] (then open home: the Night Post) | points <Kai's stat points> [sigils] | echo <boss> <level> <shards> | gold <amount> |
// result <district> <breach> won|lost | repeat <district> <breach> <times> (needs the breach sealed and the energy) | rival easy|even|hard (an arena fight's end) | back |
// kept (keeps the current save as a replaced one) | choose | account (the cloud save questions) |
// tap <button's words or name>[#n] | scroll <down> | shot <name>. See steps.txt. Not animated and not lit like the game: a check of the
// layout and the words, not of how it looks on a phone.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Text.Json;
using Ranksurge.Core; using Ranksurge.Game; using UnityEngine; using UnityEngine.UI;

static class Program
{
    static App _app; static RectTransform _canvas; static string _out;
    static int Main(string[] a)
    {
        if (a.Length < 3) { Console.WriteLine("usage: <out-dir> <WxH> <steps.txt>"); return 1; }
        _out = a[0]; Directory.CreateDirectory(Path.Combine(_out, "gen")); var wh = a[1].Split('x').Select(int.Parse).ToArray(); Screen.width = wh[0]; Screen.height = wh[1];
        var up = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(up, "unity/Assets/Resources"))) up = Path.GetDirectoryName(up); Resources.Folder = Path.Combine(up, "unity/Assets/Resources");
        // As App does it: 1080 across, the height that leaves, and a gap for the camera and the home bar on a tall phone.
        float h = 1080f * wh[1] / wh[0]; bool tall = h > 2000;
        _canvas = Rect("canvas", null); _canvas.sizeDelta = new Vector2(1080, h); _app = _canvas.gameObject.AddComponent<App>(); App.I = _app;
        _app.UiFullRoot = Rect("full", _canvas).Fill(); _app.UiRoot = Rect("safe", _canvas).Fill(); if (tall) { _app.UiRoot.anchorMin = new Vector2(0, 40 / h); _app.UiRoot.anchorMax = new Vector2(1, 1 - 84 / h); } // by its anchors, as App does _app.World = new GameObject("world").transform;
        foreach (var line in File.ReadAllLines(a[2]).Select(x => x.Trim()).Where(x => x != "" && x[0] != '#'))
        {
            var p = line.Split(' ', 2); var rest = p.Length > 1 ? p[1] : "";
            try { Step(p[0], rest); foreach (var m in _canvas.gameObject.All().SelectMany(g => g.Parts).OfType<LazyGrid>().ToArray()) GameObject.Call(m, "LateUpdate"); }
            catch (Exception e) { Console.WriteLine($"FAILED: {line}\n{e.GetBaseException()}"); }
        }
        return 0;
    }
    static RectTransform Rect(string n, Transform p) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); if (p) r.SetParent(p, false); return r; }

    static void Step(string what, string rest)
    {
        var w = rest.Split(' ');
        if (what == "save") { _app.Save = MakeSave(w); _app.Save.guideSeen = -1; foreach (var t in Tips.All) Tips.Mark(_app.Save, t.id); }
        else if (what == "open") _app.Show(w[0] switch { "team" => new TeamScreen(), "home" => new HomeScreen(), "map" => w.Length > 1 ? new MapScreen(int.Parse(w[1])) : new WorldMapScreen(), "today" => new TodayScreen(), "goals" => new GoalsScreen(), "fight" => new FightScreen(int.Parse(w[1]), int.Parse(w[2]), Difficulty.Normal), "gear" => new GearScreen(w[1]), "roster" => new RosterScreen(), "recruit" => new RecruitScreen(), "shop" => new ShardShopScreen(), "arena" => new ArenaScreen(), "trips" => new ExpeditionsScreen(), "settings" => new SettingsScreen(() => new HomeScreen()), "handbook" => new HandbookScreen(() => new HomeScreen()), "hunter" => new HunterScreen(w[1]), _ => throw new Exception("no such screen") });
        else if (what == "close") { ((HomeScreen)_app.Current).StepClose(int.Parse(w[0])); }
        else if (what == "day") Day(w);
        else if (what == "sealed") { _app.Save.cleared = int.Parse(w[0]); _app.Save.clearedMedium = w.Length > 1 ? int.Parse(w[1]) : 0; }
        else if (what == "away") { Ranksurge.Game.NightPostPage.Stamp(); PlayerPrefs.SetInt("nightpost.seen", (int)(Energy.Now() - long.Parse(w[0]) * 3600)); if (w.Length > 1) NightPostPage.Note(int.Parse(w[1]), Difficulty.Normal, w[2], int.Parse(w[3])); }
        else if (what == "points") { _app.Save.kai.unspentPoints = int.Parse(w[0]); _app.Save.sigils = w.Length > 1 ? int.Parse(w[1]) : 0; }
        else if (what == "echo") { _app.Save.echoes.Add(new EchoProgress { id = w[0], rank = "E", level = int.Parse(w[1]), shards = int.Parse(w[2]) }); }
        else if (what == "gold") _app.Save.gold = int.Parse(w[0]);
        else if (what == "repeat") { _app.Show(new Blank()); Ui.Clear(_app.UiRoot); BreachSheet.Repeat(_app.UiRoot, _app.Save, int.Parse(w[0]), int.Parse(w[1]), int.Parse(w[2]), new List<OathId>()); }
        else if (what == "rival") Rival(Enum.Parse<RivalLevel>(w[0], true));
        else if (what == "result") Result(int.Parse(w[0]), int.Parse(w[1]), w[2] == "won");
        else if (what == "tap") Tap(rest);
        else if (what == "new") { _app.Save = Progression.NewSave(); _app.Save.tutorialStep = w[0] == "" ? (int)TutorialStep.Done : (int)Enum.Parse<TutorialStep>(w[0]); }
        else if (what == "battle") _app.Show(new BattleScreen(int.Parse(w[0]), int.Parse(w[1]), w.Length > 2 ? w[2].Split(',').Select(Enum.Parse<OathId>) : null));
        else if (what == "hold") { UnitSheet.Show(Peek<Battle>("_battle").Units[int.Parse(w[0])], true); }
        else if (what == "status") { var b = Peek<Battle>("_battle"); var u = b.Units[int.Parse(w[0])]; foreach (var x in w[1].Split(',')) u.statuses.Add(new StatusState { id = Enum.Parse<StatusId>(x), turns = 2 }); Call("RefreshUnits"); }
        else if (what == "pop") { var v = Peek<Dictionary<string, UnitView>>("_views")[Peek<Battle>("_battle").Units[int.Parse(w[0])].id]; MonoBehaviour.Steps = 30; Call("Popup", v, "1,284", Palette.SurgeGold, 84, "Strong", 0f); Call("StatusPopup", v, Enum.Parse<StatusId>(w[1]), UnitView.StatusName(Enum.Parse<StatusId>(w[1])), w.Length > 2 ? string.Join(" ", w.Skip(2)) : v.Name, 2, UnitView.StatusEffect(Enum.Parse<StatusId>(w[1]))); MonoBehaviour.Steps = 2000; }
        else if (what == "crystals") _app.Save.crystals = int.Parse(w[0]);
        else if (what == "shards") _app.Save.shards = int.Parse(w[0]);
        else if (what == "energy") { _app.Save.energy.amount = int.Parse(w[0]); _app.Save.energy.lastTick = Energy.Now(); }
        else if (what == "route") TutorialFlow.Go();
        else if (what == "login") LoginCalendar.Open();
        else if (what == "esheet") EnergySheet.Open(_app.Save);
        else if (what == "dialog") Chrome.Dialog("Start over?", "This erases your hunters, gear and progress on this phone and in your cloud save.", "Erase", () => { }, style: Ui.Style.Danger);
        else if (what == "kept") { long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); SaveStore.Kept30.Keep(SaveStore.Json(_app.Save), now, true); }
        else if (what == "choose") { var other = SaveStore.Read(SaveStore.Json(_app.Save)); other.cleared = 28; other.clearedMedium = 14; other.crystals = 1284500; other.gold = 9876543; other.meta.savedAt = _app.Save.meta.savedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); CloudDialogs.Which(_app.Save, other, () => { }, () => { }); }
        else if (what == "account") CloudDialogs.Account(_app.Save, () => { }, () => { });
        else if (what == "guide") Guide.Show("Home", "Your team stands here.", null, false, null);
        else if (what == "pause") PauseSheet.Open("Leave battle", "This fight will not count.", () => { });
        else if (what == "back") { if (!OverlayBack.CloseTop(_app.UiRoot)) _app.Current.Back(); }
        else if (what == "scroll") { foreach (var s in _canvas.GetComponentsInChildren<ScrollRect>().TakeLast(1)) s.content.anchoredPosition = new Vector2(s.content.anchoredPosition.x, Mathf.Clamp(float.Parse(rest), 0, Mathf.Max(0, s.content.rect.height - s.viewport.rect.height))); }
        else if (what == "shot") Shot(rest);
        else throw new Exception("no such step");
    }

    const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    static T Peek<T>(string field) => (T)_app.Current.GetType().GetField(field, Inside).GetValue(_app.Current);
    static void Call(string method, params object[] a) => _app.Current.GetType().GetMethod(method, Inside).Invoke(_app.Current, a);

    /// <summary>A day part way through: day [hunter on a finished trip] [hunter still away].</summary>
    static void Day(string[] w)
    {
        var s = _app.Save; string today = LoginCalendar.Today; long now = Energy.Now(); s.login = new LoginState { claimed = 2, lastDay = "2026-12-23" };
        Missions.Track(s, MissionKind.Win, 5, today); Missions.Track(s, MissionKind.BossWin, 1, today); Missions.Track(s, MissionKind.Train, 1, today);
        s.missions.achievementsClaimed = 1 | 2 | 1 << 6 | 1 << 8; s.expeditions = new ExpeditionState();
        if (w[0] != "") Expeditions.Start(s, w[0], 8, now - 9 * 3600); if (w.Length > 1) Expeditions.Start(s, w[1], 4, now - 2400);
    }

    /// <summary>Plays the breach on the real rules until it ends the way asked, then opens the page after it. The rewards are the real ones.</summary>
    static void Result(int d, int b, bool won)
    {
        var s = _app.Save;
        for (int seed = 1; seed < 400; seed++)
        {
            var x = new Battle(Progression.TeamSetup(s, d, b, seed)); var review = new FightReview(x.Units); var ev = new List<BattleEvent>(); string id; int g = 0;
            while (x.Outcome == null && (id = x.NextActor(ev)) != null && g++ < 5000) { review.Note(ev, x.Turn); ev.Clear(); review.Note(x.Act(x.AutoAction(id)), x.Turn); } review.Note(ev, x.Turn);
            if ((x.Outcome == Side.Ally) != won) continue;
            _app.Show(new Blank()); Ui.Clear(_app.UiRoot); new ResultPanel(_app.UiRoot, s, d, b, Progression.FinishBreach(s, d, b, x.Outcome.Value, new Rng(seed), "2026-12-24"), new List<OathId>(), review).Open(); return;
        }
        throw new Exception("no fight of 400 ended that way");
    }

    static void Rival(RivalLevel level)
    {
        var s = _app.Save; var rival = Ladder.Rivals(s, LoginCalendar.Today)[(int)level]; var x = new Battle(Ladder.Setup(s, rival, 1, LoginCalendar.Today)); var review = new FightReview(x.Units); var ev = new List<BattleEvent>(); string id;
        while ((id = x.NextActor(ev)) != null) { review.Note(ev, x.Turn); ev.Clear(); review.Note(x.Act(x.AutoAction(id)), x.Turn); } review.Note(ev, x.Turn);
        _app.Show(new Blank()); Ui.Clear(_app.UiRoot); ArenaResult.Open(_app.UiRoot, rival, Ladder.Finish(s, rival, x.Outcome.Value, LoginCalendar.Today), review);
    }

    static PlayerSave MakeSave(string[] a)
    {
        var all = a[0].Split(','); int district = int.Parse(a[3]), want = int.Parse(a[4]); var rng = new Rng(7); var s = Progression.NewSave(); s.inventory.Clear(); s.kai.level = int.Parse(a[1]); s.cleared = (district + 1) * GameData.BreachesPerDistrict; s.gold = 48200; s.tutorialStep = (int)TutorialStep.Done; s.crystals = 1240;
        foreach (var id in all.Where(x => x != "kai" && s.Hunter(x) == null)) s.hunters.Add(new HunterProgress { id = id }); foreach (var h in s.hunters) h.level = int.Parse(a[2]); s.team = Enumerable.Range(0, 4).Select(i => i < all.Length ? all[i] : null).ToList();
        void Farm(int n, int from) { for (int i = 0; Progression.StashCount(s) < n; i++) { int d = from + i % (district + 1 - from); s.inventory.AddRange(Gear.RollLoot(rng, GameData.BreachLevel(d, GameData.BreachesPerDistrict - 1), new[] { true }, GameData.Districts[d].bossName, d).Where(g => g.rarity == 3)); } }
        if (want > 0) { Farm(want / 2, 0); foreach (var k in all) Progression.AutoEquip(s, k); Farm(want, Math.Max(0, district - 1)); } return s;
    }

    /// <summary>The last button drawn whose name, or any words in it, match. "words#2" takes the second.</summary>
    static void Tap(string words)
    {
        int n = 1; var cut = words.LastIndexOf('#'); if (cut > 0) { n = int.Parse(words[(cut + 1)..]); words = words[..cut]; }
        // What a sheet covers can't be tapped: only look from the last full-screen sheet on.
        var all = _canvas.GetComponentsInChildren<Button>().Where(b => b.gameObject.activeInHierarchy).ToList(); var sheet = _app.UiRoot.Kids.LastOrDefault(k => k.GetComponent<OverlayBack>()); if (sheet) all = all.Where(b => { for (var t = b.transform; t; t = t.parent) if (t == sheet) return true; return false; }).ToList();
        bool Has(Button b, bool whole) => new[] { b.gameObject.name, string.Join(" ", b.GetComponentsInChildren<Text>().Select(t => t.text)) }.Concat(b.GetComponentsInChildren<Text>().Select(t => t.text)).Any(x => whole ? string.Equals(x, words, StringComparison.OrdinalIgnoreCase) : x.Contains(words, StringComparison.OrdinalIgnoreCase));
        var hit = all.Where(b => Has(b, true)).ToList(); if (hit.Count < n) hit = all.Where(b => Has(b, false)).ToList();
        if (hit.Count < n) throw new Exception("nothing to tap. Buttons: " + string.Join(" | ", all.Select(b => b.gameObject.name)));
        if (!hit[n - 1].interactable) Console.WriteLine("note: \"" + words + "\" is switched off"); else hit[n - 1].onClick.Invoke();
    }

    // ---------- drawing list ----------

    static readonly Dictionary<Texture, string> Files = new Dictionary<Texture, string>();
    static string FileOf(Texture t)
    {
        var x = (Texture2D)t; if (x.Path != null) return x.Path; if (Files.TryGetValue(t, out var f)) return f;
        f = Path.Combine(Path.GetFullPath(_out), "gen", Files.Count + ".png"); Save(x, f); return Files[t] = f;
    }
    static void Save(Texture2D t, string file)
    {
        using var o = File.Create(file); void Chunk(string n, byte[] d) { var b = System.Text.Encoding.ASCII.GetBytes(n).Concat(d).ToArray(); uint c = 0xFFFFFFFF; foreach (var v in b) { c ^= v; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; } o.Write(Big(d.Length)); o.Write(b); o.Write(Big((int)~c)); }
        static byte[] Big(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); Chunk("IHDR", Big(t.width).Concat(Big(t.height)).Concat(new byte[] { 8, 6, 0, 0, 0 }).ToArray());
        var raw = new MemoryStream(); using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true)) for (int y = t.height - 1; y >= 0; y--) { var row = new byte[t.width * 4 + 1]; for (int x = 0; x < t.width; x++) { var c = t.Pixels[y * t.width + x]; row[x * 4 + 1] = c.r; row[x * 4 + 2] = c.g; row[x * 4 + 3] = c.b; row[x * 4 + 4] = c.a; } z.Write(row); } Chunk("IDAT", raw.ToArray()); Chunk("IEND", new byte[0]);
    }

    static void Shot(string name)
    {
        var list = new List<(int order, object item)>(); int fail = 0;
        // x and y are the top left corner, in the 1080-wide canvas.
        void Walk(RectTransform r, float x, float y, float sx, float sy, float alpha, float[] clip, int order)
        {
            if (!r.gameObject.activeSelf) return; var g = r.gameObject; var size = r.Size; float w = size.x * Math.Abs(sx), h = size.y * Math.Abs(sy);
            foreach (var c in g.Parts.OfType<Canvas>()) if (c.overrideSorting) order = c.sortingOrder; foreach (var c in g.Parts.OfType<CanvasGroup>()) alpha *= c.alpha;
            var fx = g.Parts.OfType<Shadow>().Select(s => new { line = s is Outline, dx = s.effectDistance.x * Math.Abs(sx), dy = -s.effectDistance.y * Math.Abs(sy), c = Hex(s.effectColor, 1) }).ToArray(); bool hidden = clip != null && (x >= clip[2] || y >= clip[3] || x + w <= clip[0] || y + h <= clip[1]);
            foreach (var p in g.Parts.OfType<Graphic>().Where(p => p.enabled && p.color.a * alpha > 0.002f && !hidden))
            {
                var col = Hex(p.color, alpha); object item = null;
                if (p is Image i && !i.sprite) item = new { t = "rect", x, y, w, h, col, clip };
                else if (p is Image q) { var s = q.sprite; float iw = w, ih = h, ix = x, iy = y; if (q.preserveAspect && q.type == Image.Type.Simple) { float k = Math.Min(w / s.rect.width, h / s.rect.height); iw = s.rect.width * k; ih = s.rect.height * k; ix = x + (w - iw) * r.pivot.x; iy = y + (h - ih) * (1 - r.pivot.y); }
                    var b = s.border; item = new { t = "img", x = ix, y = iy, w = iw, h = ih, col, clip, fx, flip = sx < 0, over = sy < 0, src = FileOf(s.texture), uv = new[] { s.rect.x, s.texture.height - s.rect.y - s.rect.height, s.rect.width, s.rect.height }, cut = q.type == Image.Type.Sliced && b != Vector4.zero ? new[] { b.x, b.w, b.z, b.y } : null, k = Math.Abs(sx) * 100 / s.pixelsPerUnit / q.pixelsPerUnitMultiplier, fill = q.type == Image.Type.Filled ? q.fillAmount : 1, round = q.fillMethod == Image.FillMethod.Radial360 }; }
                else if (p is RawImage u) item = u.texture ? new { t = "img", x, y, w, h, col, clip, fx, flip = sx < 0, over = sy < 0, src = FileOf(u.texture), uv = new[] { u.uvRect.x * u.texture.width, (1 - u.uvRect.y - u.uvRect.height) * u.texture.height, u.uvRect.width * u.texture.width, u.uvRect.height * u.texture.height } } : new { t = "rect", x, y, w, h, col, clip };
                else if (p is Text z && !string.IsNullOrEmpty(z.text)) item = new { t = "text", x, y, w = size.x, h = size.y, s = Math.Abs(sx), col, clip, fx, text = z.text, font = z.font ? z.font.name : "NunitoSans-SemiBold", size = z.fontSize, min = z.resizeTextForBestFit ? z.resizeTextMinSize : 0, max = z.resizeTextMaxSize, al = (int)z.alignment, wrap = z.horizontalOverflow == HorizontalWrapMode.Wrap, over = z.verticalOverflow == VerticalWrapMode.Overflow, line = z.lineSpacing };
                if (item != null) list.Add((order, item));
            }
            var mask = g.GetComponent<Mask>(); if (mask && list.Count > 0) { var by = list[^1].item; if (!mask.showMaskGraphic) list.RemoveAt(list.Count - 1); list.Add((order, new { t = "mask", by })); }
            var btn = g.GetComponent<Button>(); if (btn && btn.enabled && !hidden && w > 0 && (w < 100 || h < 100)) { var pad = g.Parts.OfType<Graphic>().FirstOrDefault()?.raycastPadding ?? default; float tw = w - pad.x - pad.z, th = h - pad.y - pad.w; if (tw < 99 || th < 99) { Console.WriteLine($"{name}: small button {tw:0}x{th:0} \"{g.name}\""); fail++; } }
            if (g.GetComponent<RectMask2D>() || g.GetComponent<Mask>()) clip = clip == null ? new[] { x, y, x + w, y + h } : new[] { Math.Max(clip[0], x), Math.Max(clip[1], y), Math.Min(clip[2], x + w), Math.Min(clip[3], y + h) };
            foreach (var c in r.Kids.OfType<RectTransform>().ToArray())
            {
                var s = c.Size; float px = size.x * (c.anchorMin.x + (c.anchorMax.x - c.anchorMin.x) * c.pivot.x) + c.anchoredPosition.x, py = size.y * (c.anchorMin.y + (c.anchorMax.y - c.anchorMin.y) * c.pivot.y) + c.anchoredPosition.y; var k = c.localScale; if (k.x == 0 || k.y == 0) continue;
                float left = px - s.x * (k.x < 0 ? 1 - c.pivot.x : c.pivot.x) * Math.Abs(k.x), top = size.y - py - s.y * (1 - c.pivot.y) * Math.Abs(k.y); Walk(c, x + left * Math.Abs(sx), y + top * Math.Abs(sy), sx * k.x, sy * k.y, alpha, clip, order);
            }
            if (mask) list.Add((order, new { t = "unmask" }));
        }
        foreach (var gr in _canvas.GetComponentsInChildren<CanvasGroup>()) if (gr.alpha < 0.05f) gr.alpha = 1; _app.Current?.Tick(0.016f); for (int n = 0; n < 60; n++) _app.Current?.Tick(0.016f);
        Walk(_canvas, 0, 0, 1, 1, 1, null, 0); object body = null;
        if (App.View != null)
        {
            (float x, float y) At(Vector3 p) { var v = _app.Cam.WorldToScreenPoint(p); return (540 + v.x, _canvas.sizeDelta.y / 2 - v.y); }
            // Monsters have no pictures here: their painting stands in, at the size the fight gives the model.
            string Painting(string key) { var m = key.Split(':'); return m.Length < 2 ? null : FileOf(Art.UnitBody(new UnitDefView { defId = m[1], boss = m[0] == "boss", look = "" }).texture); }
            var who = App.Bodies.Where(b => b.root && b.root.gameObject.activeInHierarchy).Select(b => { var f = At(b.root.position); return new { who = b.key, pic = Painting(b.key), x = f.x, feet = f.y, head = At(b.root.position + Vector3.up * b.height * (_app.Current is BattleScreen ? b.root.localScale.y : 1)).y }; }).OrderBy(b => b.feet).ToList();
            body = new { who, floor = App.Backdrop == null ? 0.62f : Art.BackdropFloor(App.Backdrop), back = App.Backdrop == null ? null : Resources.Load<Texture2D>("Art/" + App.Backdrop)?.Path };
        }
        File.WriteAllText(Path.Combine(_out, name + ".json"), JsonSerializer.Serialize(new { h = _canvas.sizeDelta.y, fonts = Path.Combine(Resources.Folder, "Fonts"), body, items = list.OrderBy(x => x.order).Select(x => x.item) }));
    }
    static string Hex(Color c, float alpha) { Color32 x = c; return $"rgba({x.r},{x.g},{x.b},{(c.a * alpha).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)})"; }
}

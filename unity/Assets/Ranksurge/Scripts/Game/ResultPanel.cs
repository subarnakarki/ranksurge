using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The page after a fight. A win shows what it paid, the loot and the way on; a loss shows who fell when and up to three
    /// things to change, and the main button does the picked one and goes again (plans/2026-12-24-dark-screens-build.md).
    /// </summary>
    public sealed class ResultPanel
    {
        const float LootRow = 234;

        readonly RectTransform _root;
        readonly PlayerSave _save;
        readonly int _district, _breach;
        readonly BreachOutcome _o;
        readonly List<OathId> _oaths;
        readonly FightReview _review;
        Image _page;
        RectTransform _ui;
        List<TeamFix> _fixes = new List<TeamFix>();
        /// <summary>The change picked on the defeat page, or -1 to go again as it was.</summary>
        int _pick;

        public ResultPanel(RectTransform root, PlayerSave save, int district, int breach, BreachOutcome o, List<OathId> oaths, FightReview review = null)
        {
            _root = root; _save = save; _district = district; _breach = breach; _o = o; _oaths = oaths; _review = review;
        }

        string Where => $"{GameData.Districts[_district].name}, {(_breach == GameData.BreachesPerDistrict - 1 ? "last breach" : $"breach {_breach + 1} of {GameData.BreachesPerDistrict}")}{(_o.tier == Difficulty.Normal ? "" : ", " + Difficulties.Name(_o.tier))}";
        bool Affordable => BreachSheet.EnoughForReplay(_save, _district, _breach, _o.tier);

        public void Open()
        {
            // Near-opaque: the battle's own words must not show through.
            _page = Popup.Shade(_root, Rift.Ink.WithA(0.93f), "result", () => { });
            var g = _page.gameObject.AddComponent<CanvasGroup>();
            var glow = Ui.Image(_page.transform, Art.Glow, (_o.won ? Rift.Go : Rift.Bad).WithA(0.4f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -120, 1700, 760);
            _ui = Ui.Rect(_page.transform, "result-ui").Fill();
            if (_o.won)
            {
                // One sound for the best thing in the list: a rank, a level, or the loot.
                if (_o.rankAfter != _o.rankBefore) Sfx.Play(Sfx.RevealBig, 0.8f);
                else if (_o.kaiLevelsGained > 0 || _o.leveledUp.Count > 0) Sfx.Play(Sfx.Reveal, 0.7f, 1.2f);
                else Sfx.Play(Sfx.Coin, 0.6f);
                Won();
            }
            else
            {
                if (!Tutorial.Active(_save))
                    _fixes = TeamAdvice.For(_save, Breach.Enemies(_district, _breach, _o.tier), _review, _oaths).Take(3).ToList();
                // A free change is picked already. One that costs something never is: the main button would spend it unasked.
                if (_fixes.Count > 0 && _fixes[0].Paid) _pick = -1;
                Lost();
            }
            g.alpha = 0;
            App.I.StartCoroutine(Tween.Then(Tween.Wait(0.25f), () => App.I.StartCoroutine(Tween.Fade(g, 1, 0.3f, false))));
        }

        float Title(string title, string sub, float down = 0)
        {
            var t = Rift.Head(_ui, title, 124, Rift.Text, TextAnchor.LowerLeft);
            t.rectTransform.Strip(true, -40 - down, 270, Rift.Side);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.Fits(72);
            Rift.Words(_ui, sub, 42, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.Strip(true, -316 - down, 60, Rift.Side);
            return 400 + down;
        }

        /// <summary>The guided first fight has one way on: Continue to Kai's level up after a win, Retry after a loss.</summary>
        bool Guided()
        {
            if (!Tutorial.Active(_save)) return false;
            var one = _o.won ? Rift.Main(_ui, "Continue", TutorialFlow.Go) : Rift.Main(_ui, "Retry", () => App.I.Show(new BattleScreen(_district, _breach, _oaths)));
            one.Rt().Strip(false, 40, 164, Rift.Side);
            if (TutorialFlow.AutoPlay) App.I.StartCoroutine(TutorialFlow.After(2.5f, () => { if (one) one.onClick.Invoke(); }));
            return true;
        }

        // ---------- a loss ----------

        void Lost()
        {
            Ui.Clear(_ui);
            var fell = _review?.Fell ?? new List<FightReview.Fall>();
            float y = Title(fell.Count > 0 ? $"The line broke at turn\u00A0{fell[0].turn}" : "The line broke", Where);
            var said = new List<string>();
            if (fell.Count > 0) said.Add($"{Rift.First(fell[0].key)} fell first.");
            string hurt = _review?.MostHurt;
            if (hurt != null) said.Add($"{Rift.First(hurt)} took the most damage, {_review.Taken(hurt):N0}.");
            if (_review != null && !_review.Shielded && !_review.Healed) said.Add("Nobody shielded or healed.");
            else if (_review != null && !_review.Shielded) said.Add("Nobody shielded.");
            else if (_review != null && !_review.Healed) said.Add("Nobody healed.");
            if (said.Count == 0) said.Add("Train your hunters or change their gear, then try again.");
            Rift.Words(_ui, string.Join(" ", said), 46, Rift.Text).Fits(34).rectTransform.Strip(true, -y, 130, Rift.Side);
            y += 160;

            // In the order they fell; whoever stood to the end comes last.
            var order = fell.Select(f => f.key).Concat(_save.team.Where(k => !string.IsNullOrEmpty(k) && fell.All(f => f.key != k))).Take(4).ToList();
            const float gap = 16; float face = (Rift.Wide - 3 * gap) / 4;
            for (int i = 0; i < order.Count; i++)
            {
                var cell = Rift.Panel(_ui, Rift.Box, "fell" + i);
                cell.rectTransform.At(0, 1, Rift.Side + i * (face + gap), -y, face, 292);
                Rift.Portrait(cell.transform, order[i], face, 180);
                bool down = i < fell.Count;
                if (down) Ui.Image(cell.transform, Art.Pixel, Rift.Ink.WithA(0.45f), "down").rectTransform.At(0.5f, 1, 0, 0, face, 180);
                Rift.Words(cell.transform, Rift.First(order[i]), 38, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 52, 50, 6);
                Rift.Words(cell.transform, down ? $"Turn {fell[i].turn}" : _review == null ? "" : "Standing", 36, down ? Rift.Bad : Rift.Good, TextAnchor.MiddleCenter, true).rectTransform.Strip(false, 8, 46, 6);
            }
            y += 292 + 40;
            if (Guided()) return;

            if (_fixes.Count > 0)
            {
                Rift.Head(_ui, "What to change", 64, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y, 80, Rift.Side);
                y += 96;
                float h = Mathf.Min(172, (_ui.rect.height - y - 370) / 3 - 14);
                for (int i = 0; i < _fixes.Count; i++)
                {
                    int k = i; bool on = _pick == i;
                    var (title, about) = FixWords.Choice(_save, _fixes[i]);
                    var row = Rift.Panel(_ui, on ? Rift.Raised : Rift.Box, "change" + i);
                    row.rectTransform.Strip(true, -y, h, Rift.Side);
                    row.Tappable(() => { _pick = _pick == k ? -1 : k; Lost(); });
                    var pic = Ui.Rect(row.transform, "who").At(0, 0.5f, 0, 0, h, h);
                    Rift.Portrait(pic, _fixes[i].who, h, h);
                    Rift.Words(row.transform, title, 46, Rift.Text, TextAnchor.LowerLeft, true).Fits().rectTransform.Fill(h + 28, h / 2, 170, 8);
                    Rift.Words(row.transform, about, 38, Rift.Dim).Fits().rectTransform.Fill(h + 28, 8, 170, h / 2);
                    Rift.Words(row.transform, on ? "Picked" : "Pick", 38, on ? Rift.Good : Rift.Dim, TextAnchor.MiddleRight, true).rectTransform.At(1, 0.5f, -28, 0, 150, 60);
                    if (on) Rift.Outline(row.transform, Rift.Good, 6);
                    y += h + 14;
                }
            }
            Row(Rift.Button(_ui, "Leave", Map), Rift.Button(_ui, _review != null ? "Change team" : "Change the team", () =>
            {
                int d = _district, b = _breach; var t = _o.tier; var oaths = _oaths;
                App.I.Show(new TeamScreen(TeamScreen.Fight.At(d, b, t), () => App.I.Show(new FightScreen(d, b, t, oaths))));
            }));
            var fix = _pick >= 0 && _pick < _fixes.Count ? _fixes[_pick] : null;
            Rift.Main(_ui, FixWords.Retry(fix), () =>
            {
                // Energy first: a change must not be made for a fight that can't start.
                if (!Affordable || fix != null && FixWords.Apply(_save, fix) == null) return;
                App.I.Show(new BattleScreen(_district, _breach, _oaths, _o.tier));
            }).Rt().Strip(false, 40, 164, Rift.Side);
            OverlayBack.Set(_page.gameObject, Map);
        }

        /// <summary>The grey buttons over the main one, with the battle report between them.</summary>
        void Row(Button left, Button right)
        {
            int n = _review != null ? 3 : 2; const float gap = 20; float w = (Rift.Wide - gap * (n - 1)) / n;
            left.Rt().At(0, 0, Rift.Side, 226, w, 124);
            right.Rt().At(1, 0, -Rift.Side, 226, w, 124);
            if (_review == null) return;
            var place = Arena.StageName(_district, _breach) + (_o.tier == Difficulty.Normal ? "" : ", " + Difficulties.Name(_o.tier));
            BattleReportPage.Button(_ui, _root, new BattleReport(_review.Totals) { place = place }).Rt().At(0.5f, 0, 0, 226, w, 124);
        }

        void Map() => Leave(() => App.I.Show(new MapScreen(_district)));

        // ---------- a win ----------

        void Won()
        {
            bool boss = _breach == GameData.BreachesPerDistrict - 1;
            float y = Scene(boss);
            y = Title(_o.districtCleared >= 0 ? $"{GameData.Districts[_o.districtCleared].name} is safe\u00A0again" : boss ? $"{GameData.Districts[_district].bossName} is\u00A0down" : _o.firstClear ? $"{Arena.StageName(_district, _breach)} is\u00A0sealed" : "Won again", Where, y);
            y = Winners(y);

            // What it paid.
            var paid = new List<(string icon, string n, string name)>();
            if (_o.crystals > 0) paid.Add(("crystals", $"{_o.crystals:N0}", "Crystals"));
            paid.Add(("gold", $"{_o.gold:N0}", "Gold"));
            paid.Add(("xp", $"{_o.xp:N0}", "XP"));
            if (_o.energySpent > 0) paid.Add(("energy", $"-{_o.energySpent}", "Energy"));
            const float gap = 14; float w = (Rift.Wide - gap * (paid.Count - 1)) / paid.Count;
            for (int i = 0; i < paid.Count; i++)
            {
                var box = Rift.Panel(_ui, Rift.Box, "paid:" + paid[i].name);
                box.rectTransform.At(0, 1, Rift.Side + i * (w + gap), -y, w, 156);
                var pic = Ui.Image(box.transform, Icons.Currency(paid[i].icon), Color.white, "icon");
                pic.preserveAspect = true;
                pic.rectTransform.At(0, 0.5f, 16, 0, 76, 76);
                Rift.Head(box.transform, paid[i].n, 66, Rift.Text, TextAnchor.LowerLeft).Fits(36).rectTransform.Fill(104, 62, 8, 12);
                Rift.Words(box.transform, paid[i].name, 36, Rift.Dim).Fits().rectTransform.Fill(104, 10, 8, 94);
            }
            y += 156 + 24;

            bool guided = Guided();
            var list = Scroll.Make(_ui, "won", 0, guided ? 230 : 376, 0, y);
            var c = list.content;
            float at = 0;
            if (_o.echoOffer != null) EchoOffer(c, ref at);
            void Line(string words, Color ink) { Rift.Words(c, words, 42, ink, TextAnchor.MiddleLeft, true).Fits().rectTransform.Strip(true, -at, 64, Rift.Side); at += 64; }
            if (_o.rankAfter != _o.rankBefore) Line($"Kai is now {_o.rankAfter} rank", Palette.Rank(_o.rankAfter));
            if (_o.kaiLevelsGained > 0) Line($"Kai reached level {_save.kai.level}, {_o.statPointsGained} stat points to spend", Rift.Ask);
            var off = _o.leveledUp.Where(k => !_save.team.Contains(k)).ToList(); // the team's own say so on their pictures
            if (off.Count > 0) Line("Level up: " + string.Join(", ", off.Select(Rift.First)), Rift.Better);
            if (_o.joined != null && _o.joined.Count > 0) Line($"{string.Join(" and ", _o.joined.Select(GameData.UnitName))} joined your hunters", Rift.Ask);
            if (_o.tierUnlocked) Line($"{Difficulties.Name(_o.tierOpened)} is open on the map: stronger foes, bigger rewards", Rift.Ask);
            if (_o.dailyQuestCrystals > 0) Line($"Daily quest done: {_o.dailyQuestCrystals} crystals", Rift.Good);
            if (_o.cores != null && _o.cores.Sum() > 0)
                Line(string.Join(", ", Infusion.Kinds.Where(a => _o.cores[(int)a] > 0).Select(a => $"{_o.cores[(int)a]} <color={Affinities.Hex(a)}>{a}</color> core{(_o.cores[(int)a] > 1 ? "s" : "")}")), Rift.Text);
            if (_o.stones > 0) Line($"{_o.stones} Evolve stone{(_o.stones > 1 ? "s" : "")}, {_save.evolveStones} in all", Rift.Text);
            if (_o.sigils > 0) Line($"{_o.sigils} Surge Sigil{(_o.sigils > 1 ? "s" : "")}, {_save.sigils} in all", Rift.Text);
            if (_o.echoShards > 0)
            {
                var ep = _save.EchoOf(_o.echoShardsFor);
                Line($"{_o.echoShards} {GameData.Monsters[_o.echoShardsFor].name} Echo shards, {(ep.tier >= EchoRank.MaxTier ? "at max rank" : $"{ep.shards} of {EchoRank.CostToNext(ep.tier)}")}", Rift.Text);
            }
            if (_o.readyToEvolve.Count > 0) Line($"Ready to evolve: {string.Join(", ", _o.readyToEvolve.Select(g => g.name))}", Rift.Ask);
            if (_o.forged != null) Line($"Echo-forged: {_o.forged.name}", Rift.Ask);
            if (Resonance.Get(_o.duo?.duo) is Duo duo) Line($"Half of a duo: {_o.duo.name}, for {duo.name}", Rift.Ask);
            if (_o.autoSalvaged > 0) Line($"{_o.autoSalvaged} drop{(_o.autoSalvaged > 1 ? "s" : "")} sold by your rule for {_o.autoGold:N0} gold", Rift.Dim);
            if (_o.overflow > 0) Line($"Stash full: {_o.overflow} piece{(_o.overflow > 1 ? "s" : "")} turned into {_o.overflowGold:N0} gold", Rift.Bad);
            if (at > 0) at += 20;
            Loot(c, ref at, guided);
            c.sizeDelta = new Vector2(0, at + 20);
            if (!guided) WayOn();
        }

        /// <summary>The place that was won, across the top and fading into the page, with the beaten boss in it. Returns how far down it pushes the title.</summary>
        float Scene(bool boss)
        {
            float tall = _ui.rect.height, h = tall * 0.36f, down = Mathf.Clamp(tall * 0.36f - 500, 60, 340);
            var win = Ui.Rect(_ui, "scene");
            win.Strip(true, 140, h + 140, -400);
            win.gameObject.AddComponent<RectMask2D>();
            var art = Art.Painted(Art.StageBackdrop(GameData.Districts[_district].id, _breach));
            float w = Mathf.Max(1080, _page.rectTransform.rect.width), ratio = art != null ? art.rect.height / art.rect.width : 1.78f;
            var pic = Ui.Image(win, art, new Color(0.8f, 0.8f, 0.8f), "place");
            pic.rectTransform.At(0.5f, 1, 0, w * ratio * 0.12f, w, w * ratio);
            if (boss)
            {
                // Behind the title and dimmed: it is beaten.
                var foe = Ui.Image(win, Art.MonsterBody(GameData.Districts[_district].bossMonsterId, true), new Color(0.5f, 0.47f, 0.6f), "beaten");
                foe.preserveAspect = true;
                foe.rectTransform.At(0.5f, 1, 200, -150, 760, h);
            }
            // Clear at the top, ink at the bottom.
            var fade = Ui.Image(win, Art.GradientV, Rift.Ink, "fade").rectTransform;
            fade.Strip(false, 0, h * 0.8f);
            fade.pivot = new Vector2(0.5f, 0.5f);
            fade.anchoredPosition = new Vector2(0, h * 0.4f);
            fade.localScale = new Vector3(1, -1, 1);
            return down;
        }

        /// <summary>The team that did it, with who grew and who landed the last hit on a boss.</summary>
        float Winners(float y)
        {
            var team = _save.team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            const float gap = 16, h = 286; float face = (Rift.Wide - 3 * gap) / 4;
            for (int i = 0; i < team.Count; i++)
            {
                string key = team[i];
                bool grew = _o.leveledUp.Contains(key) || key == "kai" && _o.kaiLevelsGained > 0, last = _review?.LastBlow == key;
                var cell = Rift.Panel(_ui, Rift.Box, "won-" + key);
                cell.rectTransform.At(0, 1, Rift.Side + i * (face + gap), -y, face, h);
                Rift.Portrait(cell.transform, key, face, 180);
                Rift.Words(cell.transform, Rift.First(key), 40, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 50, 50, 6);
                Rift.Words(cell.transform, grew ? $"Now level {Progression.LevelOf(_save, key)}" : last ? "Last hit" : $"Level {Progression.LevelOf(_save, key)}", 36, grew ? Rift.Better : last ? Rift.Ask : Rift.Dim, TextAnchor.MiddleCenter, true)
                    .Fits().rectTransform.Strip(false, 8, 46, 6);
            }
            return y + h + 20;
        }

        /// <summary>Every piece that dropped. One that beats what a team member wears can go on them from here.</summary>
        void Loot(RectTransform c, ref float at, bool guided)
        {
            var box = Ui.Rect(c, "loot").Strip(true, -at, _o.loot.Count * LootRow);
            at += _o.loot.Count * LootRow;
            LootRows(box, guided);
        }

        /// <summary>Drawn again after each Wear: a second drop for the same place is then measured against the one just put on.</summary>
        void LootRows(RectTransform box, bool guided)
        {
            Ui.Clear(box);
            var loot = _o.loot; float at = 0;
            for (int i = 0; i < loot.Count; i++)
            {
                var it = loot[i]; int index = i;
                var row = Rift.Panel(box, Rift.Box, "loot-row");
                row.rectTransform.Strip(true, -at, LootRow - 14, Rift.Side);
                row.Tappable(() => ItemDetail.Open(loot, index));
                at += LootRow;
                var who = guided || it.Equipped ? null : _save.team.Where(k => !string.IsNullOrEmpty(k)).Select(k => (k, gain: new GearFit(_save, k).Gain(it))).Where(x => x.gain > GearFit.Near).OrderByDescending(x => x.gain).Select(x => x.k).FirstOrDefault();
                Rift.Piece(row.transform, it, who != null || it.Equipped ? 270 : 30);
                if (it.Equipped) Rift.Words(row.transform, "On " + Rift.First(it.equippedBy), 38, Rift.Better, TextAnchor.MiddleRight, true).Fits().rectTransform.At(1, 0.5f, -22, 0, 230, 60);
                if (who == null) continue;
                Rift.Button(row.transform, "Wear", () =>
                {
                    if (!Chrome.Try(() => Progression.Equip(_save, it.id, who))) return;
                    Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
                    LootRows(box, guided);
                }, 42, Rift.Better, Rift.Ink).Rt().At(1, 0, -22, 26, 220, 112);
                var up = Ui.Image(row.transform, Art.Up, Rift.Better, "better");
                up.rectTransform.At(1, 1, -206, -26, 32, 32);
                Rift.Words(row.transform, "For " + Rift.First(who), 36, Rift.Better, TextAnchor.MiddleRight, true).Fits().rectTransform.At(1, 1, -22, -18, 178, 48);
            }
        }

        void WayOn()
        {
            OverlayBack.Set(_page.gameObject, Map);
            // The same breach again from here (Subarna, 2026-12-15), through the energy gate.
            Row(Rift.Button(_ui, "Map", Map), Rift.Button(_ui, "Fight again", () => { if (Affordable) Leave(() => App.I.Show(new BattleScreen(_district, _breach, _oaths, _o.tier))); }));
            string ending = _o.districtCleared >= 0 ? Story.EndingId(_o.districtCleared) : null;
            Button go;
            if (ending != null && !Story.Seen(_save, ending))
                go = Rift.Main(_ui, "Continue", () => { BindIfFirst(); App.I.Show(new CutsceneScreen(ending, () => new HomeScreen())); });
            else if (TryNext(out int d, out int b, out var t))
            {
                // The next page, not the next fight: the team and oaths are looked at first.
                var oaths = _oaths;
                go = Rift.Main(_ui, "Next breach", () => Leave(() => App.I.Show(new FightScreen(d, b, t, oaths))), b == GameData.BreachesPerDistrict - 1 ? GameData.Districts[d].bossName : Arena.StageName(d, b));
            }
            else go = Rift.Main(_ui, "Home", () => Leave(() => App.I.Show(new HomeScreen())));
            go.Rt().Strip(false, 40, 164, Rift.Side);
        }

        /// <summary>Where "Next breach" goes (2026-12-15: it used to stop at the district boundary):
        /// the next breach in this district, else the next district's first breach on this tier,
        /// else the next tier's first breach once that tier is unlocked.</summary>
        bool TryNext(out int d, out int b, out Difficulty t)
        {
            d = _district; b = _breach; t = _o.tier;
            if (_breach + 1 < GameData.BreachesPerDistrict && Progression.IsBreachOpen(_save, _district, _breach + 1, t)) { b = _breach + 1; return true; }
            if (_district + 1 < GameData.Districts.Length && Progression.IsBreachOpen(_save, _district + 1, 0, t)) { d = _district + 1; b = 0; return true; }
            if (t != Difficulty.Hard)
            {
                var nt = t == Difficulty.Normal ? Difficulty.Medium : Difficulty.Hard;
                if (Difficulties.Unlocked(_save, nt)) { d = 0; b = 0; t = nt; return true; }
            }
            return false;
        }

        /// <summary>The first bind for a boss always works and the ending says Kai bound it, so leaving the result
        /// screen without pressing Bind binds it anyway (story fixes, pick 2). Later tries are left to the player.</summary>
        /// <returns>True when it bound the Echo just now.</returns>
        bool BindIfFirst()
        {
            if (_o.echoOffer == null || _save.EchoOf(_o.echoOffer) != null || !Progression.FirstBindTry(_save, _o.echoOffer)) return false;
            bool ok = false;
            return Chrome.Try(() => ok = Progression.BindEcho(_save, _district, new Rng(System.DateTime.Now.Ticks & 0x7fffffff))) && ok;
        }

        /// <summary>Binds a first Echo if needed, opens the next screen, then tells the player, so the toast
        /// lands on the new screen (App.Show clears the old one, toasts included).</summary>
        void Leave(System.Action show)
        {
            bool bound = BindIfFirst();
            show();
            if (bound) Chrome.Toast($"{GameData.Districts[_district].bossName}'s echo joined your hunters", Palette.Gold);
        }

        void EchoOffer(RectTransform c, ref float at)
        {
            var d = GameData.Districts[_district];
            var box = Rift.Panel(c, Rift.Raised, "echo");
            box.rectTransform.Strip(true, -at, 220, Rift.Side);
            at += 244;
            var pic = Ui.Image(box.transform, Art.MonsterRound(d.bossMonsterId, true), Color.white, "pic");
            pic.rectTransform.At(0, 0.5f, 22, 0, 168, 168);
            pic.preserveAspect = true;
            Rift.Words(box.transform, $"{d.bossName}'s echo lingers", 44, Rift.Text, TextAnchor.LowerLeft, true).Fits().rectTransform.Fill(214, 122, 20, 20);
            Rift.Words(box.transform, "Bind it to fight on your side", 38, Rift.Dim).Fits().rectTransform.Fill(214, 14, 350, 104);
            Button bind = null;
            bind = Rift.Button(box.transform, Progression.FirstBindTry(_save, d.bossMonsterId) ? "Bind" : $"Bind, {Breach.EchoBindChance * 100:0}% chance", () =>
            {
                bool ok = false;
                if (!Chrome.Try(() => ok = Progression.BindEcho(_save, _district, new Rng(System.DateTime.Now.Ticks & 0x7fffffff)))) return;
                bind.SetEnabled(false);
                bind.SetLabel(ok ? "Bound" : "It escaped");
                Sfx.Play(ok ? Sfx.RevealBig : Sfx.Defeat, ok ? 0.9f : 0.5f, ok ? 1f : 1.4f);
                Chrome.Toast(ok ? $"{d.bossName}'s echo joined your hunters" : "The echo slipped away. Beat the boss again to retry.", ok ? Palette.Gold : (Color?)null);
                if (ok) App.I.StartCoroutine(Tween.Punch(pic.transform, 0.3f, 0.4f));
            }, 42, Rift.Ask, Rift.Ink);
            bind.Rt().At(1, 0, -20, 18, 300, 108);
        }
    }
}

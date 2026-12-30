using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The team, pinned at the top, over every other hunter: sorted for the next fight, by level, or the ones still to meet.
    /// A tap opens a hunter's page; the "+" on a card puts them in the team (plans/2026-12-30-one-hunter-page.md). Reads
    /// everything from the hunters themselves, so a new one shows up here with nothing added.
    /// </summary>
    public sealed class RosterScreen : GameScreen
    {
        enum By { Fight, Level, NotMet }
        static By _by = By.Fight;
        /// <summary>Hunters recruited since the last visit. Captured once, so the NEW badges survive rebuilds.</summary>
        HashSet<string> _new;
        TeamScreen.Fight _fight;
        string _foe;
        List<string> _keys, _trainable;
        float _cell;
        /// <summary>The empty slot being filled, or -1.</summary>
        int _slot = -1;
        /// <summary>A hunter for a full team: the four light up and the page asks who they replace.</summary>
        string _wants;
        string _said;
        Action _undo;
        /// <summary>Better gear is waiting for somebody in the team. Null when it has to be looked for again.</summary>
        bool? _better;
        /// <summary>Where the list was when a hunter was opened, for the way back.</summary>
        Dictionary<string, float> _at;
        const float Row = 468, Gap = 20, Face = 300, Strip = 262, StripAt = 200, LineAt = StripAt + Strip + 14, ChoicesAt = LineAt + 118, GridAt = ChoicesAt + 134;
        const int Cols = 3;

        /// <param name="slot">An empty team slot to fill.</param>
        public RosterScreen(int slot = -1) { _slot = slot; if (slot >= 0 && _by == By.NotMet) _by = By.Level; }

        public override string Place => $"{base.Place} {_by}";
        public override void Back()
        {
            if (_wants != null || _slot >= 0) { _wants = null; _slot = -1; App.Show(this); return; }
            App.Show(new HomeScreen());
        }

        protected override void Build()
        {
            if (_new == null)
            {
                _new = new HashSet<string>(Save.unseen ?? new List<string>());
                if (_new.Count > 0) { Save.unseen.Clear(); App.I.Persist(); }
            }
            _fight = null;
            if (HomeScreen.NextFight(Save, out int d, out int b, out var tier))
            {
                _fight = TeamScreen.Fight.At(d, b, tier);
                _foe = b == GameData.BreachesPerDistrict - 1 ? GameData.Districts[d].bossName : "the next fight";
            }
            if (_fight?.line == null && _by == By.Fight) _by = By.Level;
            _keys = Sorted();
            _trainable = Nudges.Trainable(Save);

            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.8f);
            Rift.Title(Root, "Hunters", $"{Save.hunters.Count + 1} of {GameData.Hunters.Count} met", 260);
            Rift.Button(Root, "Stash", () => new StashSheet(Save, null, null).Open(), 44).Rt().At(1, 1, -Rift.Side, -34, 240, 124);
            TeamStrip.Draw(Root, Save, StripAt, Strip, null, _slot, _wants != null, TapTeam, Note);
            Line();
            Choices();
            _cell = (Rift.Wide - Gap * (Cols - 1)) / Cols;
            var view = Scroll.Make(Root, "grid", 0, 176, 0, GridAt);
            LazyGrid.On(view, _keys.Count, Cols, Gap, Rift.Side, _ => Row, Cell,
                _by == By.NotMet ? _keys.Count == 0 ? "You have met everyone" : "New hunters join at Recruit" : _keys.Count == 0 ? "Everyone is on the team. Meet more hunters at Recruit" : null);
            if (_at != null) { Scroll.Write(Root, _at); _at = null; }
            Chrome.BottomNav(Root, Chrome.Tab.Heroes);
            Guide.Once(Guide.TeamIntro, "Build your team",
                "Your four stand at the top. Tap one for their gear, skills and training, or tap + on another hunter to bring them in. " +
                "Types matter: Ember beats Frost, Frost beats Storm, Storm beats Ember.", top: true);
        }

        void Open(string key)
        {
            _at = Scroll.Read(Root);
            _said = null; _undo = null; _slot = -1; _wants = null; _better = null;
            var order = Save.team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            if (_by != By.NotMet) order.AddRange(_keys);
            App.Show(new HunterScreen(key, () => App.Show(this), order));
        }

        // ---------- the team ----------

        void TapTeam(int slot)
        {
            if (_wants != null) { Put(_wants, slot); return; }
            var key = Save.team[slot];
            if (!string.IsNullOrEmpty(key)) { Open(key); return; }
            _slot = _slot == slot ? -1 : slot;
            if (_by == By.NotMet) _by = By.Level; // nobody there can join
            _said = null; _undo = null;
            App.Show(this);
        }

        /// <summary>The "+" on a card: into the waiting or first empty slot; a full team asks who makes room.</summary>
        void Join(string key)
        {
            int to = _slot >= 0 ? _slot : Save.team.IndexOf("");
            if (to >= 0) { Put(key, to); return; }
            _wants = _wants == key ? null : key;
            _said = null; _undo = null;
            App.Show(this);
        }

        void Put(string key, int slot)
        {
            string was = Save.team[slot];
            var undo = TeamStrip.Put(Save, key, slot);
            if (undo != null) Done(TeamStrip.InFor(key, was), undo);
        }

        void Dress()
        {
            var worn = new WornGear(Save);
            int n = 0;
            if (!Chrome.Try(() => n = Progression.DressTeam(Save))) return;
            Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
            Done(n == 1 ? "Better gear on one hunter" : $"Better gear on {n} hunters", () => worn.Restore(Save));
        }

        void Done(string said, Action undo) { _said = said; _undo = undo; _wants = null; _slot = -1; _better = null; App.Show(this); }

        /// <summary>One line under the four: a question, what just happened, or the next fight, with the button that goes with it.</summary>
        void Line()
        {
            string text, button = null;
            Action act = null;
            Color tone = Rift.Text;
            if (_wants != null) { text = $"Who should {Rift.First(_wants)} replace?"; tone = Rift.Ask; button = "Cancel"; act = Back; }
            else if (_slot >= 0) { text = "Tap + on who should join"; tone = Rift.Ask; button = "Cancel"; act = Back; }
            else if (_said != null)
            {
                text = _said;
                var undo = _undo;
                if (undo != null) { button = "Undo"; act = () => { if (Chrome.Try(undo)) Done("Put back", null); }; }
            }
            else
            {
                text = _fight?.line == null ? $"Team power {Progression.TeamPower(Save):N0}" : _foe == "the next fight" ? _fight.line : $"{_foe} is {_fight.type} type";
                if (_fight?.line != null) tone = Rift.Good;
            }
            float x = 0;
            void Add(string label, float w, Color ink, Action go) { Rift.Button(Root, label, go, 38, Rift.Lift, ink).Rt().At(1, 1, -Rift.Side - x, -LineAt, w, 104); x += w + 14; }
            if (_wants == null && _slot < 0 && (_better ?? (_better = Progression.TeamHasBetterGear(Save)).Value)) Add("Dress the team", 330, Rift.Better, Dress);
            if (button != null) Add(button, 180, Rift.Text, act);
            Rift.Words(Root, text, 42, tone, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, Rift.Side, -LineAt, Rift.Wide - x - 6, 104);
        }

        (string, Color) Note(string key)
        {
            int suits = Suits(key);
            return key == "kai" && Save.kai.unspentPoints > 0 ? ($"{Save.kai.unspentPoints} points", Rift.Ask)
                : suits > 0 ? ("Good here", Rift.Good) : suits < 0 ? ("Weak here", Rift.Bad)
                : _trainable.Contains(key) ? ("Can train", Rift.Ask) : (GameData.TypeOf(key).ToString(), Rift.Dim);
        }

        // ---------- everyone else ----------

        void Choices()
        {
            var all = new List<(string label, By by, float share)>();
            if (_fight?.line != null) all.Add(("Next fight", By.Fight, 1.2f));
            all.Add(("Level", By.Level, 1)); all.Add(("Not met", By.NotMet, 1));
            float sum = all.Sum(c => c.share), w = Rift.Wide - 14 * (all.Count - 1), x = Rift.Side;
            foreach (var c in all)
            {
                Rift.Choice(Root, c.label, _by == c.by, () => { _by = c.by; App.Show(this); }).Rt().At(0, 1, x, -ChoicesAt, w * c.share / sum, 116);
                x += w * c.share / sum + 14;
            }
        }

        /// <summary>1 good against the next fight, -1 weak to it, 0 neither.</summary>
        int Suits(string key)
        {
            if (_fight?.line == null) return 0;
            var mine = GameData.TypeOf(key);
            return Affinities.Matchup(mine, _fight.type) > 0 ? 1 : Affinities.Matchup(_fight.type, mine) > 0 ? -1 : 0;
        }

        List<string> Sorted()
        {
            if (_by == By.NotMet) return GameData.Hunters.Keys.Where(k => !Progression.Owns(Save, k)).OrderByDescending(Suits).ThenBy(GameData.UnitName).ToList();
            var mine = Progression.RosterKeys(Save).Where(k => !Save.team.Contains(k)).OrderByDescending(k => _new.Contains(k));
            return (_by == By.Fight ? mine.ThenByDescending(Suits).ThenByDescending(k => Progression.Power(Save, k))
                : mine.ThenByDescending(k => Progression.LevelOf(Save, k)).ThenByDescending(k => Progression.Power(Save, k))).ToList();
        }

        void Cell(RectTransform cell, int i)
        {
            var key = _keys[i];
            bool met = _by != By.NotMet, away = met && Expeditions.Away(Save, key);
            var card = Rift.Panel(cell, Rift.Box, "hunter:" + key);
            card.rectTransform.Fill();
            card.Tappable(() => { if (met) Open(key); else HunterScreen.Meet(key); });
            Rift.Portrait(card.transform, key, _cell, Face);
            if (!met) Ui.Image(card.transform, Art.Pixel, Rift.Ink.WithA(0.5f), "unmet").rectTransform.At(0.5f, 1, 0, 0, _cell, Face);
            var type = Icons.TypeBadgeFor(card.transform, key);
            if (type) type.rectTransform.At(0, 1, 12, -12, 64, 64);
            var rank = Chrome.KeyRank(key, Save);
            var diamond = Ui.Image(card.transform, Art.Diamond, Palette.Rank(rank), "rank");
            diamond.rectTransform.At(1, 1, -10, -10, 70, 70);
            Rift.Head(diamond.transform, rank, 40, Palette.GoldInk, TextAnchor.MiddleCenter).rectTransform.Fill();
            string tag = !met ? null : away ? "On a trip" : _new.Contains(key) ? "New" : null;
            if (tag != null)
            {
                bool fresh = tag == "New";
                var strip = Ui.Image(card.transform, Art.Pixel, fresh ? Rift.Ask : Rift.Ink.WithA(0.85f), "tag");
                strip.rectTransform.At(0, 1, 0, -(Face - 54), away ? _cell : 110, 54);
                Rift.Words(strip.transform, tag, Rift.Small, fresh ? Rift.Ink : Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Fill();
            }
            if (met && !away)
            {
                var join = Rift.Panel(card.transform, Rift.Lift, "join:" + key);
                join.rectTransform.At(1, 1, 0, -(Face - 112), 112, 112);
                join.Tappable(() => Join(key));
                Rift.Head(join.transform, "+", 88, Rift.Text, TextAnchor.MiddleCenter).rectTransform.Fill(0, 8, 0, 0);
            }
            Rift.Words(card.transform, Rift.First(key), 42, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(true, -Face - 8, 56, 8);
            string second = !met ? TeamHelp.Role(key).Split(',')[0] : $"Level {Progression.LevelOf(Save, key)}";
            Rift.Words(card.transform, second, Rift.Small + 2, Rift.Dim, TextAnchor.MiddleCenter).Fits().rectTransform.Strip(true, -Face - 62, 46, 8);
            int suits = Suits(key);
            var (third, tone) = _by != By.Level && suits > 0 ? ($"Good vs {_fight.type}", Rift.Good) : _by != By.Level && suits < 0 ? ($"Weak to {_fight.type}", Rift.Bad)
                : key == "kai" && met && Save.kai.unspentPoints > 0 ? ($"{Save.kai.unspentPoints} points to spend", Rift.Ask) : (GameData.TypeOf(key).ToString(), Rift.Dim);
            Rift.Words(card.transform, third, Rift.Small, tone, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(true, -Face - 108, 46, 8);
            if (_wants == key) Rift.Outline(card.transform, Rift.Ask);
        }
    }

    /// <summary>Vertical scroll area built in code.</summary>
    public static class Scroll
    {
        public static ScrollRect Make(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            // Its own canvas, so scrolling a long list doesn't rebuild the rest of the screen each frame.
            var root = Ui.Rect(parent, name).Fill(left, bottom, right, top).OwnCanvas(touch: true);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Ui.Rect(root, "viewport").Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect(viewport, "content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, 100);
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40;
            sr.decelerationRate = 0.12f;
            return sr;
        }

        /// <summary>Where each list under a screen is scrolled to, by the list's name.</summary>
        public static Dictionary<string, float> Read(Transform root)
        {
            var at = new Dictionary<string, float>();
            foreach (var sr in root.GetComponentsInChildren<ScrollRect>()) if (sr.content) at[sr.name] = sr.content.anchoredPosition.y;
            return at;
        }

        /// <summary>Puts lists back, never past the end of one that got shorter.</summary>
        public static void Write(Transform root, Dictionary<string, float> at)
        {
            foreach (var sr in root.GetComponentsInChildren<ScrollRect>())
                if (sr.content && at.TryGetValue(sr.name, out var y))
                    sr.content.anchoredPosition = new Vector2(0, Mathf.Clamp(y, 0, Mathf.Max(0, sr.content.rect.height - sr.viewport.rect.height)));
        }
    }
}

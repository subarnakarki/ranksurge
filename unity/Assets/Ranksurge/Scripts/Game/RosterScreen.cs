using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Every hunter, met or not: sorted for the next fight, by level, or the ones still to meet. The team is changed on its own
    /// screen (TeamScreen). Reads everything from the hunters themselves, so a new one shows up here with nothing added.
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
        const float Row = 508, Gap = 20;
        const int Cols = 3;

        public override string Place => $"{base.Place} {_by}";
        public override void Back() => App.Show(new HomeScreen());

        protected override void Build()
        {
            if (_new == null)
            {
                _new = new HashSet<string>(Save.unseen ?? new List<string>());
                if (_new.Count > 0) { Save.unseen.Clear(); App.I.Persist(); }
            }
            if (HomeScreen.NextFight(Save, out int d, out int b, out var tier))
            {
                _fight = TeamScreen.Fight.At(d, b, tier);
                _foe = b == GameData.BreachesPerDistrict - 1 ? GameData.Districts[d].bossName : "the next fight";
            }
            if (_fight?.line == null && _by == By.Fight) _by = By.Level;

            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.8f);
            Rift.Title(Root, "Hunters", $"{Save.hunters.Count + 1} of {GameData.Hunters.Count} met", 260);
            Rift.Button(Root, "Team", () => App.Show(new TeamScreen(null, () => App.Show(new RosterScreen()), -1, _new)), 44).Rt().At(1, 1, -Rift.Side, -34, 240, 124);
            Choices();
            string about = _by == By.NotMet ? "Tap one to see who they are" : _by == By.Level ? "Highest level first"
                : _foe == "the next fight" ? _fight.line : $"Against {_fight.type}, {_foe}'s type";
            Rift.Words(Root, about, 40, _by == By.Fight ? Rift.Good : Rift.Dim, TextAnchor.MiddleLeft).Fits(30).rectTransform.Strip(true, -346, 60, Rift.Side);

            _keys = Sorted();
            _trainable = Nudges.Trainable(Save);
            _cell = (Rift.Wide - Gap * (Cols - 1)) / Cols;
            var view = Scroll.Make(Root, "grid", 0, 176, 0, 420);
            LazyGrid.On(view, _keys.Count, Cols, Gap, Rift.Side, _ => Row, Cell,
                _keys.Count == 0 ? "You have met everyone" : _by == By.NotMet ? "New hunters join at Recruit" : null);
            Chrome.BottomNav(Root, Chrome.Tab.Heroes);
            Guide.Once(Guide.TeamIntro, "Build your team",
                "Four hunters go into each fight. Tap a hunter to see their skills and level them up. " +
                "Types matter: Ember beats Frost, Frost beats Storm, Storm beats Ember.", top: true);
        }

        void Choices()
        {
            var all = new List<(string label, By by, float share)>();
            if (_fight?.line != null) all.Add(("For " + _foe, By.Fight, 1.7f));
            all.Add(("Level", By.Level, 1)); all.Add(("Not met", By.NotMet, 1));
            float sum = all.Sum(c => c.share) + 1, w = Rift.Wide - 14 * all.Count, x = Rift.Side;
            foreach (var c in all)
            {
                Rift.Choice(Root, c.label, _by == c.by, () => { _by = c.by; App.Show(this); }).Rt().At(0, 1, x, -216, w * c.share / sum, 116);
                x += w * c.share / sum + 14;
            }
            Rift.Button(Root, "Stash", () => new StashSheet(Save, null, null).Open()).Rt().At(0, 1, x, -216, w / sum, 116);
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
            var mine = Progression.RosterKeys(Save).OrderByDescending(k => _new.Contains(k));
            return (_by == By.Fight ? mine.ThenByDescending(Suits).ThenByDescending(k => Progression.Power(Save, k))
                : mine.ThenByDescending(k => Progression.LevelOf(Save, k)).ThenByDescending(k => Progression.Power(Save, k))).ToList();
        }

        void Cell(RectTransform cell, int i)
        {
            var key = _keys[i];
            bool met = _by != By.NotMet;
            const float face = 340;
            var card = Rift.Panel(cell, Rift.Box, "hunter:" + key);
            card.rectTransform.Fill();
            card.Tappable(() => { if (met) App.Show(new HunterScreen(key)); else HunterScreen.Meet(key); });
            Rift.Portrait(card.transform, key, _cell, face);
            if (!met) Ui.Image(card.transform, Art.Pixel, Rift.Ink.WithA(0.5f), "unmet").rectTransform.At(0.5f, 1, 0, 0, _cell, face);
            var type = Icons.TypeBadgeFor(card.transform, key);
            if (type) type.rectTransform.At(0, 1, 12, -12, 64, 64);
            var rank = Chrome.KeyRank(key, Save);
            var diamond = Ui.Image(card.transform, Art.Diamond, Palette.Rank(rank), "rank");
            diamond.rectTransform.At(1, 1, -10, -10, 70, 70);
            Rift.Head(diamond.transform, rank, 40, Palette.GoldInk, TextAnchor.MiddleCenter).rectTransform.Fill();
            string tag = !met ? null : _new.Contains(key) ? "New" : Save.team.Contains(key) ? "On the team" : Expeditions.Away(Save, key) ? "On a trip" : null;
            if (tag != null)
            {
                bool fresh = _new.Contains(key);
                var strip = Ui.Image(card.transform, Art.Pixel, fresh ? Rift.Ask : Rift.Ink.WithA(0.85f), "tag");
                strip.rectTransform.Strip(true, -(face - 54), 54);
                Rift.Words(strip.transform, tag, Rift.Small, fresh ? Rift.Ink : Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Fill();
            }
            Rift.Words(card.transform, Rift.First(key), 42, Rift.Text, TextAnchor.MiddleCenter, true).Fits(28).rectTransform.Strip(true, -face - 8, 56, 8);
            string second = !met ? TeamHelp.Role(key).Split(',')[0] : $"Level {Progression.LevelOf(Save, key)}";
            Rift.Words(card.transform, second, Rift.Small + 2, Rift.Dim, TextAnchor.MiddleCenter).Fits(28).rectTransform.Strip(true, -face - 62, 46, 8);
            int suits = Suits(key);
            var (third, tone) = _by != By.Level && suits > 0 ? ($"Good vs {_fight.type}", Rift.Good) : _by != By.Level && suits < 0 ? ($"Weak to {_fight.type}", Rift.Bad)
                : key == "kai" && met && Save.kai.unspentPoints > 0 ? ($"{Save.kai.unspentPoints} points to spend", Rift.Ask)
                : met && _trainable.Contains(key) ? ("Can train", Rift.Ask) : (GameData.TypeOf(key).ToString(), Rift.Dim);
            Rift.Words(card.transform, third, Rift.Small, tone, TextAnchor.MiddleCenter, true).Fits(28).rectTransform.Strip(true, -face - 108, 46, 8);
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

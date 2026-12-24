using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The one place a team is changed. Tapping a hunter puts them in at once; a full team asks who they replace. Every
    /// change is saved as it is made and can be undone, so there is nothing to confirm.
    /// </summary>
    public sealed class TeamScreen : GameScreen
    {
        /// <summary>The fight this team is for, so the list can say who is good or weak in it.</summary>
        public sealed class Fight
        {
            public int district, breach;
            public Affinity type = Affinity.Surge;
            /// <summary>"Hive Knight is Storm type". Null when no type matters here.</summary>
            public string line;

            public static Fight At(int d, int b, Difficulty t)
            {
                var foes = Breach.Enemies(d, b, t);
                var f = new Fight { district = d, breach = b };
                var boss = foes.FirstOrDefault(x => x.boss);
                if (boss != null) f.type = GameData.TypeOf(boss.id);
                else
                {
                    var most = foes.Select(x => GameData.TypeOf(x.id)).Where(a => !Affinities.IsNeutral(a)).GroupBy(a => a).OrderByDescending(g => g.Count()).FirstOrDefault();
                    if (most != null) f.type = most.Key;
                }
                if (!Affinities.IsNeutral(f.type)) f.line = boss != null ? $"{GameData.Districts[d].bossName} is {f.type} type" : $"Watch for {f.type} types";
                return f;
            }
        }

        readonly Fight _fight;
        readonly Action _back;
        readonly HashSet<string> _new;
        int _slot = -1, _filter;
        string _wants, _said;
        List<string> _undo;

        /// <param name="back">Where the main button and Back go. Left out, the hunter list.</param>
        /// <param name="slot">A slot to start on.</param>
        /// <param name="fresh">Hunters to mark as new.</param>
        /// <param name="wants">A hunter to bring into a full team: the screen opens asking who they replace.</param>
        public TeamScreen(Fight fight = null, Action back = null, int slot = -1, IEnumerable<string> fresh = null, string wants = null)
        {
            _fight = fight; _back = back; _slot = slot; _wants = wants; _new = new HashSet<string>(fresh ?? new string[0]);
        }

        public override string Place => $"{base.Place} {_filter}";
        public override void Back()
        {
            if (_wants != null) { _wants = null; App.Show(this); return; }
            if (_back != null) _back(); else App.Show(new RosterScreen());
        }

        // ---------- what a hunter is good for ----------

        bool Typed => _fight?.line != null;
        /// <summary>1 good against this fight, -1 weak to it, 0 neither.</summary>
        int Suits(string key)
        {
            if (!Typed) return 0;
            var mine = GameData.TypeOf(key);
            return Affinities.Matchup(mine, _fight.type) > 0 ? 1 : Affinities.Matchup(_fight.type, mine) > 0 ? -1 : 0;
        }

        // ---------- the page ----------

        protected override void Build()
        {
            for (int i = 0; i < Progression.TeamSize && _slot < 0 && _wants == null && _undo == null; i++)
                if (string.IsNullOrEmpty(Save.team[i])) _slot = i; // an empty slot is what the player came to fill
            Chrome.UiBackdrop(FullRoot, _fight != null ? Art.StageBackdrop(GameData.Districts[_fight.district].id, _fight.breach) : Art.MenuBackdrop(Save), 0.35f);
            Rift.Header(Root, "Your team", _fight?.line ?? $"Up to {Progression.TeamSize} hunters fight together", Back);
            if (Typed)
            {
                var badge = Icons.TypeBadge(Root, _fight.type);
                if (badge)
                {
                    badge.rectTransform.At(0, 1, 200, -120, 54, 54);
                    var line = Root.Find("text") as RectTransform;
                    if (line) line.offsetMin += new Vector2(70, 0);
                }
            }
            const float w = 232, h = 420, gap = 16;
            for (int i = 0; i < Progression.TeamSize; i++) Slot(i, Side(i, w, gap), w, h);

            var dock = Rift.Dock(Root, 0, 728);
            Said(dock);
            Filters(dock);
            Bench(dock);
            Footer(dock);
        }

        static float Side(int i, float w, float gap) => (1080 - 4 * w - 3 * gap) / 2 + i * (w + gap);

        void Slot(int i, float x, float w, float h)
        {
            var key = Save.team[i];
            bool empty = string.IsNullOrEmpty(key), on = _wants == null && _slot == i;
            var card = Rift.Panel(Root, Rift.Ink.WithA(0.9f), "slot" + i);
            card.rectTransform.At(0, 1, x, -200, w, h);
            card.Tappable(() => TapSlot(i));
            if (empty)
            {
                Rift.Head(card.transform, "+", 130, Rift.Text, TextAnchor.MiddleCenter).rectTransform.Strip(true, -60, 180);
                Rift.Words(card.transform, on ? "Pick below" : "Add\na hunter", 38, Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Strip(false, 20, 100, 8);
            }
            else
            {
                Rift.Portrait(card.transform, key, w, 306);
                var tb = Icons.TypeBadgeFor(card.transform, key);
                if (tb) tb.rectTransform.At(0, 1, 10, -10, 60, 60);
                Rift.Words(card.transform, Rift.First(key), 42, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 54, 54, 8);
                Rift.Words(card.transform, $"Lv {Progression.LevelOf(Save, key)}", Rift.Small + 2, Rift.Dim, TextAnchor.MiddleCenter).rectTransform.Strip(false, 12, 44, 8);
            }
            if (on || _wants != null) Rift.Outline(card.transform, on ? Rift.Text : Rift.Ask);
        }

        /// <summary>What just happened, or what the next tap does, with Undo or Cancel beside it.</summary>
        void Said(RectTransform dock)
        {
            string on = _slot >= 0 ? Save.team[_slot] : "";
            string line = _wants != null ? $"Who should {Rift.First(_wants)} replace?" : _said
                ?? (_slot >= 0 ? string.IsNullOrEmpty(on) ? "Tap a hunter to add them" : $"Changing {Rift.First(on)}" : "Tap a hunter to put them in");
            if (AllIn && _said == null && _wants == null && _slot < 0) line = "Everyone is on the team";
            bool button = _wants != null || _undo != null;
            var t = Rift.Head(dock, line, 62, _wants != null ? Rift.Ask : Rift.Text, TextAnchor.MiddleLeft).Fits(38);
            t.rectTransform.At(0, 1, Rift.Side, -34, Rift.Wide - (button ? 210 : 0), 100);
            if (button) Rift.Button(dock, _wants != null ? "Cancel" : "Undo", _wants != null ? (Action)(() => { _wants = null; App.Show(this); }) : Undo).Rt().At(1, 1, -Rift.Side, -44, 190, 104);
        }

        /// <summary>Nobody is left to swap in: the way on is meeting more hunters.</summary>
        bool AllIn => Progression.RosterKeys(Save).All(k => Save.team.Contains(k));

        void Filters(RectTransform dock)
        {
            var names = new List<string> { "All", "Shields", "Heals" }; var ids = new List<int> { 0, 2, 3 };
            if (Typed) { names.Insert(1, "Good vs " + _fight.type); ids.Insert(1, 1); }
            float total = names.Sum(n => n.Length + 4f), x = Rift.Side, room = Rift.Wide - 14 * (names.Count - 1);
            for (int i = 0; i < names.Count; i++)
            {
                int id = ids[i]; float w = room * (names[i].Length + 4f) / total;
                Rift.Choice(dock, names[i], _filter == id, () => { _filter = id; App.Show(this); }).Rt().At(0, 1, x, -166, w, 116);
                x += w + 14;
            }
        }

        void Bench(RectTransform dock)
        {
            var keys = Progression.RosterKeys(Save).Where(k => _filter == 0 || (_filter == 1 ? Suits(k) > 0 : _filter == 2 ? TeamHelp.Shields(Save, k) : TeamHelp.Heals(Save, k)))
                .OrderBy(k => Save.team.Contains(k)).ThenByDescending(k => _new.Contains(k)).ThenBy(k => Expeditions.Away(Save, k))
                .ThenByDescending(k => Suits(k)).ThenByDescending(k => Progression.Power(Save, k)).ToList();
            var view = Scroll.Make(dock, "bench", 0, 378, 0, 302);
            int unmet = GameData.Hunters.Keys.Count(k => !Progression.Owns(Save, k));
            string end = _filter != 0 ? keys.Count == 0 ? "Nobody you have does that yet." : null : unmet > 0 ? $"{unmet} hunter{(unmet > 1 ? "s" : "")} not met yet" : null;
            LazyGrid.On(view, keys.Count, 3, 20, Rift.Side, _ => Typed ? 442 : 394, (cell, i) => Card(cell, keys[i]), end);
        }

        void Card(RectTransform cell, string key)
        {
            bool inTeam = Save.team.Contains(key), away = !inTeam && Expeditions.Away(Save, key);
            var card = Rift.Panel(cell, Rift.Box, "card-" + key);
            card.rectTransform.Fill();
            card.Tappable(() => TapHunter(key));
            float w = cell.rect.width;
            Rift.Portrait(card.transform, key, w, 236);
            var tb = Icons.TypeBadgeFor(card.transform, key);
            if (tb) tb.rectTransform.At(0, 1, 10, -10, 60, 60);
            if (inTeam || _new.Contains(key)) Tag(card.transform, inTeam ? "In team" : "New", inTeam ? Rift.Text : Rift.Ask);
            Rift.Words(card.transform, $"{Rift.First(key)}  <size=34><color=#B9B2C8>Lv {Progression.LevelOf(Save, key)}</color></size>", 42, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.Strip(true, -244, 56, 14);
            Rift.Words(card.transform, TeamHelp.Role(key), Rift.Small, Rift.Dim, TextAnchor.UpperLeft).Fits().rectTransform.Strip(true, -298, 94, 14);
            if (away) Rift.Words(card.transform, AwayLine(key), Rift.Small, Rift.Ask, TextAnchor.MiddleLeft, true).Fits().rectTransform.Strip(false, 8, 46, 14);
            else if (Suits(key) != 0)
                Rift.Words(card.transform, (Suits(key) > 0 ? "Good vs " : "Weak to ") + _fight.type, Rift.Small + 2, Suits(key) > 0 ? Rift.Good : Rift.Bad, TextAnchor.MiddleLeft, true).Fits().rectTransform.Strip(false, 8, 46, 14);
            if (away) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
            if (_wants == key) Rift.Outline(card.transform, Rift.Ask);
        }

        static void Tag(Transform card, string text, Color color)
        {
            var tag = Ui.Image(card, Art.Pixel, color, "tag");
            tag.rectTransform.At(1, 1, 0, 0, 36 + text.Length * 18, 54);
            Rift.Words(tag.transform, text, Rift.Small, Rift.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill();
        }

        string AwayLine(string key)
        {
            long left = Expeditions.SecondsLeft(Expeditions.TripOf(Save, key), Energy.Now());
            return left <= 0 ? "Back, collect the trip" : left < 3600 ? $"Back in {Math.Max(1, left / 60)} min" : $"Back in {(left + 3599) / 3600} h";
        }

        void Footer(RectTransform dock)
        {
            string on = _wants == null && _slot >= 0 ? Save.team[_slot] : "";
            if (!string.IsNullOrEmpty(on))
            {
                Rift.Button(dock, "Take out " + Rift.First(on), TakeOut).Rt().At(0, 0, Rift.Side, 226, Rift.Wide / 2 - 10, 132);
                Rift.Button(dock, Rift.Whose(on) + " gear", () => App.Show(new GearScreen(on, () => App.Show(this)))).Rt().At(1, 0, -Rift.Side, 226, Rift.Wide / 2 - 10, 132);
            }
            else if (AllIn) Rift.Button(dock, "Recruit more hunters", () => App.Show(new RecruitScreen())).Rt().Strip(false, 226, 132, Rift.Side);
            else Rift.Words(dock, "Changes are saved as you make them.", 38, Rift.Dim, TextAnchor.MiddleCenter).rectTransform.Strip(false, 240, 100, Rift.Side);
            // A full team is asking who makes room: no bright button until that is answered.
            if (_wants != null) Rift.Words(dock, "Tap one of the four at the top", 44, Rift.Ask, TextAnchor.MiddleCenter, true).rectTransform.Strip(false, 40, 164, Rift.Side);
            else if (_fight != null) Rift.Main(dock, "Back to the fight", Back).Rt().Strip(false, 40, 164, Rift.Side);
            else Rift.Button(dock, "Done", Back, 48).Rt().Strip(false, 50, 144, Rift.Side);
        }

        // ---------- changing the team ----------

        void TapSlot(int i)
        {
            if (_wants != null) { Put(_wants, i); return; }
            _slot = _slot == i ? -1 : i;
            _said = null; _undo = null;
            App.Show(this);
        }

        void TapHunter(string key)
        {
            int at = Save.team.IndexOf(key);
            if (at >= 0) { if (_wants != null) Put(_wants, at); else TapSlot(at); return; }
            if (Expeditions.Away(Save, key)) { Chrome.Toast($"{Rift.First(key)} is away. {AwayLine(key)}."); return; }
            int to = _wants == null && _slot >= 0 ? _slot : Save.team.IndexOf("");
            if (to >= 0) { Put(key, to); return; }
            _wants = _wants == key ? null : key; // a full team: ask who makes room
            _said = null; _undo = null;
            App.Show(this);
        }

        void Put(string key, int slot)
        {
            string was = Save.team[slot];
            var t = Save.team.ToList(); t[slot] = key;
            Change(t, string.IsNullOrEmpty(was) ? $"{Rift.First(key)} is in" : $"{Rift.First(key)} is in for {Rift.First(was)}", string.IsNullOrEmpty(was) ? -1 : slot);
        }

        void TakeOut()
        {
            string who = Save.team[_slot];
            if (Save.team.Count(k => !string.IsNullOrEmpty(k)) == 1) { Chrome.Toast("Keep at least one hunter"); return; }
            var t = Save.team.ToList(); t[_slot] = "";
            Change(t, $"{Rift.First(who)} is out", _slot);
        }

        void Change(List<string> team, string said, int slot)
        {
            var before = Save.team.ToList();
            if (!Chrome.Try(() => Progression.SetTeam(Save, team))) return;
            Sfx.Play(Sfx.Shield, 0.5f, 1.3f);
            _undo = before; _said = said; _slot = slot; _wants = null;
            App.Show(this);
        }

        void Undo()
        {
            var back = _undo;
            if (!Chrome.Try(() => Progression.SetTeam(Save, back))) return;
            _undo = null; _said = "Put back"; _slot = -1;
            App.Show(this);
        }
    }
}

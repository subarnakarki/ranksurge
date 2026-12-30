using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The page before a breach: who waits there, the oaths, your four, one suggestion that can be undone, and Start fight
    /// (plans/2026-12-24-dark-screens-build.md). Changing the team comes back here with the oaths kept.
    /// </summary>
    public sealed class FightScreen : GameScreen
    {
        readonly int _d, _b;
        readonly Difficulty _t;
        readonly Action _back;
        readonly HashSet<OathId> _oaths = new HashSet<OathId>();
        RectTransform _ui;
        string _said;
        Action _undo;
        /// <summary>The one suggestion, worked out again only after the team or gear changed, or "No healing" was taken or dropped.</summary>
        TeamFix _fix;
        bool _known;

        /// <param name="back">Where Back goes. Left out, the district's map.</param>
        public FightScreen(int d, int b, Difficulty t, IEnumerable<OathId> oaths = null, Action back = null)
        {
            _d = d; _b = b; _t = t; _back = back;
            if (oaths != null) _oaths.UnionWith(oaths);
        }

        public override void Back() { if (_back != null) _back(); else App.Show(new MapScreen(_d)); }

        bool Cleared => Progression.IsBreachCleared(Save, _d, _b, _t);

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.StageBackdrop(GameData.Districts[_d].id, _b), 0.12f);
            Ui.Image(FullRoot, Art.GradientV, Rift.Ink.WithA(0.85f), "shade-top").rectTransform.Strip(true, 0, 620);
            _ui = Ui.Rect(Root, "fight-ui").Fill();
            Refresh();
        }

        void Refresh()
        {
            Ui.Clear(_ui);
            bool boss = _b == GameData.BreachesPerDistrict - 1;
            var place = GameData.Districts[_d];
            Foes(boss);
            Rift.Header(_ui, boss ? place.bossName : Arena.StageName(_d, _b),
                $"{place.name}, {(boss ? "last breach" : $"breach {_b + 1} of {GameData.BreachesPerDistrict}")}{(_t == Difficulty.Normal ? "" : ", " + Difficulties.Name(_t))}, enemy level {Difficulties.Level(_d, _b, _t)}", Back);
            Rift.Words(_ui, Pays(), 40, Rift.Ask, TextAnchor.MiddleLeft, true).Shadowed(3, 0.8f).Fits().rectTransform.At(0, 1, 204, -178, 836, 56);
            Dock(boss);
        }

        /// <summary>What a win pays, and what a replay costs.</summary>
        string Pays()
        {
            var r = Breach.Rewards(Difficulties.RewardLevel(_d, _b, _t), !Cleared, _t == Difficulty.Normal);
            bool seals = _t != Difficulty.Normal && _d == GameData.Districts.Length - 1 && _b == GameData.BreachesPerDistrict - 1 && !Cleared;
            int gems = r.crystals + (seals ? Difficulties.TierCompletionCrystals : 0), cost = Energy.CostFor(Save, _d, _b, _t);
            return $"{(Cleared ? "A win pays" : "First win pays")} {(gems > 0 ? $"{gems:N0} crystals, " : "")}{r.gold:N0} gold and gear{(cost > 0 ? $". Costs {cost} energy" : "")}";
        }

        /// <summary>A new player learns to fight first: the oaths come after a few sealed breaches.</summary>
        bool Sworn => Save.cleared >= OathsFrom || _oaths.Count > 0;
        const int OathsFrom = 3;
        /// <summary>Which type helps here gets a line of its own only when the power beside "Your team" needs the room.</summary>
        bool Tight => Progression.TeamPower(Save) < Breach.PowerFor(_d, _t);
        float DockH => (Cleared ? 1302 : 1190) - (Sworn ? 0 : 402) + (Tight && Tip != null ? 52 : 0);
        string Tip
        {
            get
            {
                var type = TeamAdvice.FoeType(Breach.Enemies(_d, _b, _t));
                return Affinities.IsNeutral(type) ? null : $"{Affinities.WeakTo(type)} beats {type}";
            }
        }

        void Foes(bool boss)
        {
            var foes = Breach.Enemies(_d, _b, _t);
            float top = 250, room = _ui.rect.height - DockH - top - 70, wide = 1080f / Mathf.Max(1, foes.Count(f => !f.boss));
            // The boss stands behind and over the others.
            foreach (var (foe, i) in foes.Select((f, i) => (f, i)).OrderByDescending(x => x.f.boss))
            {
                int nth = foes.Take(i).Count(f => !f.boss);
                float h = foe.boss ? room : room * (boss ? 0.55f : 0.8f), w = foe.boss ? 900 : Mathf.Min(wide, 480);
                float x = foe.boss ? 0 : boss && foes.Count == 3 ? (nth == 0 ? -360 : 360) : (nth + 0.5f) * wide - 540;
                var pic = Ui.Image(_ui, Art.MonsterBody(foe.id, foe.boss), Color.white, "foe" + i);
                pic.preserveAspect = true;
                pic.rectTransform.pivot = new Vector2(0.5f, 0);
                pic.rectTransform.anchorMin = pic.rectTransform.anchorMax = new Vector2(0.5f, 0);
                pic.rectTransform.anchoredPosition = new Vector2(x, DockH + 70);
                pic.rectTransform.sizeDelta = new Vector2(w, h);
            }
            // One tag for each kind, so the names never cover each other.
            var kinds = foes.GroupBy(f => (f.id, f.boss)).OrderByDescending(g => g.Key.boss).ToList();
            if (boss && kinds.Count == 3) kinds = new[] { kinds[1], kinds[0], kinds[2] }.ToList(); // each under its own picture, the boss in the middle
            bool many3 = kinds.Count > 2, words = !many3 && kinds.All(k => k.Count() == 1); // the badge shows the type; the word only when every tag has room for it
            float tall = many3 && kinds.Any(k => Name(k.First()).Length > 13) ? 108 : 68, tag = (1080 - 64 - 12 * (kinds.Count - 1)) / kinds.Count;
            for (int i = 0; i < kinds.Count; i++)
            {
                var f = kinds[i].First();
                var type = GameData.TypeOf(f.id);
                var box = Rift.Panel(_ui, Rift.Ink.WithA(0.82f), "tag");
                float w = Mathf.Min(tag, 520), x = (i - (kinds.Count - 1) / 2f) * (w + 12);
                box.rectTransform.AtC(0.5f, 0, x, DockH + 78 + tall / 2 - 34, w, tall);
                var badge = Icons.TypeBadgeFor(box.transform, f.id);
                if (badge) badge.rectTransform.AtC(0, 0.5f, 42, 0, 50, 50);
                int many = kinds[i].Count();
                Rift.Words(box.transform, $"{(many > 1 ? many + " × " : "")}{Name(f)}{(words && !Affinities.IsNeutral(type) ? ", " + type : "")}", 38, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.Fill(badge ? 78 : 24, 0, 14, 0);
            }
        }

        string Name(UnitDef f) => f.boss ? GameData.Districts[_d].bossName : GameData.Monsters[f.id].name;

        void Dock(bool boss)
        {
            var dock = Rift.Dock(_ui, DockH);
            float y = 62;
            if (Sworn) Vows(dock, ref y);
            Team(dock, ref y);
            Advice(dock, y);
            Repeats(dock);
            Rift.Main(dock, "Start fight", Fight).Rt().Strip(false, 36, 164, Rift.Side);
        }

        void Vows(Transform dock, ref float y)
        {
            double plus = Oaths.All.Values.Where(o => _oaths.Contains(o.id)).Sum(o => o.attackBonus);
            Rift.Words(dock, "Take an oath for more attack", 42, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, Rift.Side, -y, 640, 56);
            if (plus > 0) Rift.Words(dock, $"+{plus * 100:0}% attack", 42, Rift.Good, TextAnchor.MiddleRight, true).rectTransform.At(1, 1, -Rift.Side, -y, 320, 56);
            y += 70;
            var all = Oaths.All.Values.ToList();
            float w = (Rift.Wide - gap * (all.Count - 1)) / all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i];
                bool on = _oaths.Contains(o.id);
                var card = Rift.Panel(dock, on ? Rift.Raised : Rift.Box, "oath-" + o.id);
                card.rectTransform.At(0, 1, Rift.Side + i * (w + gap), -y, w, 306);
                card.Tappable(() => { if (!_oaths.Remove(o.id)) _oaths.Add(o.id); if (o.id == OathId.NoHealing) _known = false; Refresh(); });
                var sign = Ui.Image(card.transform, Icons.Oath(o.id), on ? Color.white : Color.white.WithA(0.75f), "icon");
                sign.preserveAspect = true;
                sign.rectTransform.At(0, 1, 18, -16, 104, 104);
                Rift.Head(card.transform, $"+{o.attackBonus * 100:0}%", 64, on ? Rift.Good : Rift.Text, TextAnchor.MiddleRight).rectTransform.At(1, 1, -20, -30, w - 150, 76);
                Rift.Words(card.transform, o.description.Replace("Allies cannot use", "No").Replace("Allies start the fight at", "Start at").TrimEnd('.'), 36, Rift.Text).Fits().rectTransform.At(0, 1, 20, -132, w - 36, 96);
                Rift.Words(card.transform, on ? "Taken" : "Tap to take", 34, on ? Rift.Good : Rift.Dim, TextAnchor.MiddleLeft, true).rectTransform.At(0, 0, 20, 14, w - 36, 48);
                if (on) Rift.Outline(card.transform, Rift.Good, 6);
            }
            y += 306 + 26;
        }

        const float gap = 16;

        /// <summary>Your four. Any of them opens the team.</summary>
        void Team(Transform dock, ref float y)
        {
            int have = Progression.TeamPower(Save), need = Breach.PowerFor(_d, _t);
            Rift.Words(dock, "Your team", 42, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, Rift.Side, -y, 230, 56);
            if (Tip != null) Rift.Words(dock, Tip, 38, Rift.Good, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, Tight ? Rift.Side : Rift.Side + 240, -y - (Tight ? 52 : 0), 480, 56);
            Rift.Words(dock, need == 0 || have >= need ? $"Power {have:N0}" : $"Power {have:N0}, suggested {need:N0}", 38, need == 0 || have >= need ? Rift.Dim : have >= need * 0.85f ? Rift.Ask : Rift.Bad, TextAnchor.MiddleRight, true)
                .Fits().rectTransform.At(1, 1, -Rift.Side, -y, Tight ? 720 : 260, 56);
            y += 68 + (Tight && Tip != null ? 52 : 0);
            float face = (Rift.Wide - 3 * gap) / 4;
            for (int i = 0; i < Save.team.Count; i++)
            {
                var key = Save.team[i]; int slot = i;
                var cell = Rift.Panel(dock, Rift.Box, "member" + i);
                cell.rectTransform.At(0, 1, Rift.Side + i * (face + gap), -y, face, 262);
                cell.Tappable(() => EditTeam(slot));
                if (string.IsNullOrEmpty(key)) { Rift.Words(cell.transform, "Add a hunter", 38, Rift.Ask, TextAnchor.MiddleCenter, true).rectTransform.Fill(10, 10, 10, 10); continue; }
                Rift.Portrait(cell.transform, key, face, 200);
                var badge = Icons.TypeBadgeFor(cell.transform, key);
                if (badge) badge.rectTransform.At(1, 1, -8, -8, 52, 52);
                Rift.Words(cell.transform, $"{Rift.First(key)}, {Progression.LevelOf(Save, key)}", 36, Rift.Text, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 6, 50, 6);
            }
            y += 262 + 18;
        }

        void Repeats(Transform dock)
        {
            if (Cleared)
            {
                // Won before: fight it again several times on Auto, with one page of loot at the end.
                var choices = Progression.RepeatChoices(Save);
                Rift.Words(dock, "On Auto", 38, Rift.Dim, TextAnchor.MiddleLeft, true).rectTransform.At(0, 0, Rift.Side, 228, 180, 108);
                float step = (Rift.Wide - 190 + 12) / choices.Length;
                for (int i = 0; i < choices.Length; i++)
                {
                    int n = choices[i];
                    Rift.Button(dock, "×" + n, () => { Settle(); BreachSheet.Repeat(Root, Save, _d, _b, n, _oaths.ToList(), _t); }, 44).Rt().At(0, 0, Rift.Side + 190 + i * step, 228, step - 12, 108);
                }
            }
        }

        /// <summary>The one most useful change to the team, or Undo right after it.</summary>
        void Advice(Transform dock, float y)
        {
            var line = Ui.Rect(dock, "advice").Strip(true, -y, 112, Rift.Side);
            void Say(string words, Color c, string button, Action act)
            {
                Rift.Words(line, words, 38, c, TextAnchor.MiddleLeft).Fits().rectTransform.Fill(0, 0, button == null ? 0 : 400, 0);
                if (button != null) Rift.Button(line, button, act, 38).Rt().At(1, 0.5f, 0, 0, 380, 108);
            }
            if (_said != null) { Say(_said, Rift.Better, "Undo", () => { if (Chrome.Try(_undo)) Settle(); }); return; }
            // Changes at once and asks nothing, so it must be free: upgrades wait for the defeat page.
            if (!_known) { _fix = TeamAdvice.For(Save, Breach.Enemies(_d, _b, _t), null, _oaths, true).FirstOrDefault(); _known = true; }
            var fix = _fix;
            if (fix == null) return;
            Say(FixWords.Why(fix), Rift.Text, FixWords.Do(Save, fix), () =>
            {
                string done = FixWords.Done(fix);
                var undo = FixWords.Apply(Save, fix);
                if (undo == null) return;
                _said = done; _undo = undo; _known = false;
                Sfx.Play(Sfx.Shield, 0.5f, 1.2f);
                Refresh();
            });
        }

        /// <summary>Drops the Undo and the suggestion: loot, a sale or an undo has made them old.</summary>
        void Settle() { _said = null; _undo = null; _known = false; Refresh(); }

        void EditTeam(int slot)
        {
            int d = _d, b = _b; var t = _t; var oaths = _oaths.ToList(); var back = _back;
            App.Show(new TeamScreen(TeamScreen.Fight.At(d, b, t), () => App.I.Show(new FightScreen(d, b, t, oaths, back)), slot));
        }

        /// <summary>A district's first breach plays its opening scene the first time (Normal only; Medium and Hard go straight in).</summary>
        void Fight()
        {
            int d = _d, b = _b; var oaths = _oaths; var t = _t;
            if (!BreachSheet.EnoughForReplay(Save, d, b, t)) return;
            CutsceneScreen.ToFight(d, b, oaths, t);
        }
    }

    /// <summary>The words for a suggested change, and making it. Facts about types, skills and gear; never a chance of winning.</summary>
    public static class FixWords
    {
        public static string Why(TeamFix f) => f.kind switch
        {
            TeamFix.Kind.Shield => $"Nobody shields. {Rift.First(f.who)} can.",
            TeamFix.Kind.Heal => $"Nobody heals. {Rift.First(f.who)} can.",
            TeamFix.Kind.Type => $"{Rift.First(f.who)} is {GameData.TypeOf(f.who)}, strong against {f.type}.",
            TeamFix.Kind.Gear => $"{Rift.First(f.who)} has better gear waiting.",
            TeamFix.Kind.Enhance => $"{Rift.First(f.who)}'s gear can be enhanced.",
            TeamFix.Kind.Skill => $"{Rift.First(f.who)} can raise a skill.",
            _ => $"{Rift.First(f.who)} can be trained.",
        };

        /// <summary>The button on the page before a fight.</summary>
        public static string Do(PlayerSave s, TeamFix f) => f.kind == TeamFix.Kind.Gear ? "Put it on" : f.Paid ? Capital(Price(s, f))
            : f.instead == "" ? "Add " + Rift.First(f.who) : $"Swap out {Rift.First(f.instead)}";

        /// <summary>The main button on the defeat page.</summary>
        public static string Retry(TeamFix f) => f == null ? "Retry" : f.kind == TeamFix.Kind.Gear ? $"Dress {Rift.First(f.who)} and retry" : f.kind == TeamFix.Kind.Train ? $"Train {Rift.First(f.who)} and retry" : f.kind == TeamFix.Kind.Enhance ? "Enhance and retry" : f.kind == TeamFix.Kind.Skill ? "Upgrade and retry" : $"Bring {Rift.First(f.who)} and retry";

        /// <summary>One of the choices on the defeat page: what it is, and what it takes.</summary>
        public static (string title, string about) Choice(PlayerSave s, TeamFix f) => f.kind switch
        {
            TeamFix.Kind.Shield => ("Bring a shield", $"{Rift.First(f.who)}{For(f)}"),
            TeamFix.Kind.Heal => ("Bring a healer", $"{Rift.First(f.who)}{For(f)}"),
            TeamFix.Kind.Type => ($"Bring {GameData.TypeOf(f.who)}", $"{Rift.First(f.who)}{For(f)}, strong against {f.type}"),
            TeamFix.Kind.Gear => ($"Better gear for {Rift.First(f.who)}", "It is in your stash"),
            TeamFix.Kind.Enhance => ($"Enhance {Rift.First(f.who)}'s {Gear.SlotName(Piece(s, f).slot).ToLowerInvariant()}", $"From +{Piece(s, f).enhance} to +{Piece(s, f).enhance + f.steps} {Price(s, f)}"),
            TeamFix.Kind.Skill => ($"Upgrade {Move(s, f)}", $"{Rift.First(f.who)}, to level {Progression.SkillLevelsOf(s, f.who)[(int)f.skill] + 1} {Price(s, f)}"),
            _ => ($"Train {Rift.First(f.who)}", $"To level {Progression.LevelOf(s, f.who) + f.steps} {Price(s, f)}"),
        };

        static GearItem Piece(PlayerSave s, TeamFix f) => s.inventory.First(g => g.id == f.gear);
        static string Move(PlayerSave s, TeamFix f)
        {
            var def = Progression.UnitDefOf(s, f.who);
            return ((f.skill == SkillSlot.Ultimate ? KaiKit.UltimateFor(def) : null) ?? Battle.SkillsFor(def).First(x => x.slot == f.skill)).name;
        }
        static string Price(PlayerSave s, TeamFix f) => f.book ? $"with a skill book (you have {s.skillBooks:N0})" : $"for {f.cost:N0} gold";
        static string Capital(string words) => char.ToUpperInvariant(words[0]) + words.Substring(1);

        static string For(TeamFix f) => f.instead == "" ? " in the empty place" : $" in for {Rift.First(f.instead)}";

        public static string Done(TeamFix f) => f.kind == TeamFix.Kind.Gear ? $"{Rift.First(f.who)} wears the better gear." : f.kind == TeamFix.Kind.Train ? $"{Rift.First(f.who)} leveled up." : f.kind == TeamFix.Kind.Enhance ? $"{Rift.First(f.who)}'s gear is stronger." : f.kind == TeamFix.Kind.Skill ? $"{Rift.First(f.who)}'s skill went up."
            : f.instead == "" ? $"{Rift.First(f.who)} joined the team." : $"{Rift.First(f.who)} is in for {Rift.First(f.instead)}.";

        /// <summary>Makes the change. Returns how to take it back, or null when the rules refused it. An upgrade can't be taken back.</summary>
        public static Action Apply(PlayerSave s, TeamFix f)
        {
            if (f.Paid) return Chrome.Try(() => TeamAdvice.Buy(s, f)) ? () => { } : (Action)null;
            if (f.kind == TeamFix.Kind.Gear)
            {
                var worn = new WornGear(s);
                return Chrome.Try(() => Progression.AutoEquip(s, f.who)) ? () => worn.Restore(s) : (Action)null;
            }
            var was = s.team.ToList(); var now = s.team.ToList();
            now[f.slot] = f.who;
            return Chrome.Try(() => Progression.SetTeam(s, now)) ? () => Progression.SetTeam(s, was) : (Action)null;
        }
    }
}

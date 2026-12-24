using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The full numbers for one unit in battle, opened by holding on it: health, attack, defense, speed, crit,
    /// turn bar, ultimate, type matchups, statuses and skills with cooldowns. Close or a tap beside it closes it.
    /// </summary>
    public static class UnitSheet
    {
        public static void Show(UnitState u, bool showAlliesUlt)
        {
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Rift.Ink.WithA(0.8f), "unit-sheet");
            void Close() { if (shade) Object.Destroy(shade.gameObject); }
            shade.Tappable(Close);

            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, 1000, 1000);
            panel.raycastTarget = true;
            HunterPeek.OnTap(panel, null); // reading it doesn't close it

            var pic = Ui.Image(panel.transform, Art.UnitRound(new UnitDefView { isHunter = u.kind == UnitKind.Hunter, defId = u.defId, boss = u.boss || u.kind == UnitKind.Echo, look = u.side == Side.Enemy ? "" : null }), Color.white, "pic");
            pic.rectTransform.At(0, 1, 36, -32, 180, 180);
            pic.preserveAspect = true;
            if (GameData.AffinityOf.ContainsKey(u.defId)) Icons.TypeBadge(panel.transform, u.affinity, "type").rectTransform.AtC(0, 1, 192, -186, 64, 64);
            Rift.Head(panel.transform, u.name, 84, Rift.Text, TextAnchor.MiddleLeft).Fits(52).rectTransform.At(0, 1, 250, -24, 710, 98);
            Rift.Words(panel.transform, $"{(u.boss ? "Boss" : u.side == Side.Enemy ? "Enemy" : u.kind == UnitKind.Echo ? "Your Echo" : "Your team")}, level {u.level}{(u.guard ? ", draws attacks" : "")}", 40, u.side == Side.Enemy ? Rift.Bad : Rift.Good, TextAnchor.MiddleLeft, true)
                .rectTransform.At(0, 1, 250, -122, 710, 54);
            Rift.Words(panel.transform, $"<color={Affinities.Hex(u.affinity)}>{Affinities.Name(u.affinity)} type</color>", 38, Rift.Text, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 250, -174, 710, 52);

            var view = Scroll.Make(panel.rectTransform, "numbers", 36, 180, 36, 240);
            var c = view.content;
            float y = 0;
            void Line(string label, string value)
            {
                var a = Rift.Words(c, label, 38, Rift.Dim);
                a.rectTransform.At(0, 1, 0, -y, 260, 60);
                var b = Rift.Words(c, value, 38, Rift.Text);
                b.rectTransform.At(0, 1, 264, -y, 664, 60);
                y += Mathf.Max(56, b.preferredHeight + 10);
            }
            void Part(string title)
            {
                Rift.Head(c, title, 56, Rift.Text, TextAnchor.LowerLeft).rectTransform.Strip(true, -y - 8, 72);
                y += 90;
            }
            string Up(double v) => $"<color=#7EE0B5>{v:N0} now</color>";
            string Down(double v) => $"<color=#FF8792>{v:N0} now</color>";
            bool atkUp = u.statuses.Any(s => s.id == StatusId.AtkUp), defDown = u.statuses.Any(s => s.id == StatusId.DefDown);
            Line("Health", $"{Mathf.CeilToInt((float)u.hp):N0} of {u.maxHp:N0}");
            if (u.shield >= 1) Line("Shield", $"{Mathf.CeilToInt((float)u.shield):N0}");
            Line("Attack", $"{u.atk:N0}{(atkUp ? ", " + Up(u.atk * (1 + u.atkUp)) : "")}");
            Line("Defense", $"{u.def:N0}{(defDown ? ", " + Down(u.def * (1 - Battle.Rules.DefDown)) : "")}");
            Line("Speed", $"{u.spd:0}");
            Line("Critical", $"{Mathf.Min(100, (float)u.crit * 100):0.#}% chance to deal {Battle.CritDamage(u.crit) * 100:0}%");
            Line("Turn bar", $"{u.turnMeter * 100:0}% full. At 100% it is their turn");
            if (u.side == Side.Ally && u.kind != UnitKind.Monster) Line("Ultimate", u.ultCharge >= 1 ? "<color=#FFCF6B>Ready</color>" : $"{u.ultCharge * 100:0}% charged");
            var typeLine = Affinities.SheetLine(u.affinity);
            if (typeLine != null) Line("Type", typeLine);

            if (u.statuses.Count > 0) Part("Right now");
            foreach (var st in u.statuses)
                Line($"<color={UnitView.StatusHex(st.id)}>{UnitView.StatusName(st.id)}</color>", $"{(st.id == StatusId.AtkUp ? $"+{u.atkUp * 100:0.#}% attack" : UnitView.StatusEffect(st.id))}, {st.turns} {(st.turns == 1 ? "turn" : "turns")} left");
            Part("Skills");
            foreach (var sk in u.skills)
            {
                string cd = sk.cooldown <= 0 ? "ready every turn" : sk.cooldownLeft > 0 ? $"ready in {sk.cooldownLeft} {(sk.cooldownLeft == 1 ? "turn" : "turns")}" : $"ready, then every {sk.cooldown} turns";
                Rift.Words(c, sk.name, 42, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.Strip(true, -y, 56);
                Rift.Words(c, $"Level {sk.level}, {cd}", 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.Strip(true, -y - 54, 48);
                y += 106;
                if (!string.IsNullOrEmpty(sk.description))
                {
                    var d = Rift.Words(c, sk.description, 38, Rift.Text);
                    d.rectTransform.Strip(true, -y, 60);
                    d.rectTransform.sizeDelta = new Vector2(0, d.preferredHeight + 4);
                    y += d.preferredHeight;
                }
                y += 26;
            }
            c.sizeDelta = new Vector2(0, y);
            // As tall as what it says, up to the whole screen.
            panel.rectTransform.sizeDelta = new Vector2(1000, Mathf.Min(y + 420, root.rect.height - 80));
            Ui.Button(panel.transform, "Close", Close, Ui.Style.Secondary, 44).Rt().Strip(false, 32, 128, 36);
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.06f, 0.2f));
        }
    }
}

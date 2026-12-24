using System.Linq;
using System.Text;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The full numbers for one unit in battle, opened by holding on it: health, attack, defense, speed, crit,
    /// turn meter, ultimate, type matchups, statuses and skills with cooldowns. Tap anywhere to close.
    /// </summary>
    public static class UnitSheet
    {
        public static void Show(UnitState u, bool showAlliesUlt)
        {
            var root = App.I.UiRoot;
            var shade = Popup.Shade(root, Palette.NavyDeep.WithA(0.72f), "unit-sheet");
            shade.Tappable(() => Object.Destroy(shade.gameObject));

            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 40, 960, 1380);
            var frame = Ui.Image(panel.transform, Art.GlassEdge, (u.side == Side.Enemy ? Palette.HpEnemy : Palette.Gold).WithA(0.7f), "frame");
            frame.rectTransform.Fill(-4, -4, -4, -4);
            frame.raycastTarget = false;

            var pic = Ui.Image(panel.transform, Art.UnitRound(new UnitDefView { isHunter = u.kind == UnitKind.Hunter, defId = u.defId, boss = u.boss || u.kind == UnitKind.Echo, look = u.side == Side.Enemy ? "" : null }), Color.white, "pic");
            pic.rectTransform.At(0, 1, 40, -40, 170, 170);
            pic.preserveAspect = true;
            if (GameData.AffinityOf.ContainsKey(u.defId))
            {
                var tb = Icons.TypeBadge(panel.transform, u.affinity, "type");
                tb.rectTransform.AtC(0, 1, 185, -185, 56, 56);
            }

            string tag = u.boss ? "  <color=#F87171>Boss</color>" : u.kind == UnitKind.Echo ? "  <color=#F2C86B>Echo</color>" : "";
            var title = Ui.Text(panel.transform, $"{u.name}{tag}", 50, Palette.GoldLight, TextAnchor.UpperLeft, true).Shadowed();
            title.rectTransform.At(0, 1, 240, -44, 680, 70);
            var sub = Ui.Text(panel.transform,
                $"Lv {u.level} · <color={Affinities.Hex(u.affinity)}>{u.affinity}</color> · {(u.side == Side.Enemy ? "Enemy" : "Your team")}{(u.guard ? " · draws attacks" : "")}\n<color=#B9B2A6>{Affinities.Describe(u.affinity)}</color>",
                30, Palette.TextMain, TextAnchor.UpperLeft);
            sub.rectTransform.At(0, 1, 240, -120, 680, 100);

            var sb = new StringBuilder();
            bool atkUp = u.statuses.Any(s => s.id == StatusId.AtkUp), defDown = u.statuses.Any(s => s.id == StatusId.DefDown);
            Line(sb, "Health", $"{Mathf.CeilToInt((float)u.hp):N0} / {u.maxHp:N0}  ({u.hp / Mathf.Max(1, u.maxHp) * 100:0}%)");
            if (u.shield >= 1) Line(sb, "Shield", $"{Mathf.CeilToInt((float)u.shield):N0}");
            Line(sb, "Attack", atkUp ? $"{u.atk:N0}  <color=#FCD34D>→ {u.atk * (1 + u.atkUp):N0} with Attack up</color>" : $"{u.atk:N0}");
            Line(sb, "Defense", defDown ? $"{u.def:N0}  <color=#C4B5FD>→ {u.def * (1 - Battle.Rules.DefDown):N0} with Defense down</color>" : $"{u.def:N0}");
            Line(sb, "Speed", $"{u.spd:0}  <color=#B9B2A6>(+{u.spd * Battle.Rules.MeterRate:0.#}% turn meter per tick)</color>");
            Line(sb, "Crit chance", $"{Mathf.Min(100, (float)u.crit * 100):0.#}%  <color=#B9B2A6>(crits deal {Battle.CritDamage(u.crit) * 100:0}%)</color>");
            Line(sb, "Turn meter", $"{u.turnMeter * 100:0}%  <color=#B9B2A6>(acts at 100%)</color>");
            if (u.side == Side.Ally && u.kind != UnitKind.Monster) Line(sb, "Ultimate", u.ultCharge >= 1 ? "<color=#F2C86B>Ready</color>" : $"{u.ultCharge * 100:0}%");
            var typeLine = Affinities.SheetLine(u.affinity);
            if (typeLine != null) Line(sb, "Type", typeLine);

            sb.Append("\n<b><color=#F2C86B>Statuses</color></b>\n");
            if (u.statuses.Count == 0) sb.Append("<color=#B9B2A6>None</color>\n");
            foreach (var st in u.statuses)
                sb.Append($"<color={UnitView.StatusHex(st.id)}>{UnitView.StatusName(st.id)}</color>: {(st.id == StatusId.AtkUp ? $"+{u.atkUp * 100:0.#}% attack" : UnitView.StatusEffect(st.id))}, {st.turns} {(st.turns == 1 ? "turn" : "turns")} left\n");

            sb.Append("\n<b><color=#F2C86B>Skills</color></b>\n");
            foreach (var sk in u.skills)
            {
                string cd = sk.cooldown > 0 ? (sk.cooldownLeft > 0 ? $"ready in {sk.cooldownLeft}" : $"ready · cooldown {sk.cooldown}") : "no cooldown";
                string kind = sk.kind == SkillKind.All ? "all enemies" : sk.kind == SkillKind.Single ? "one enemy" : sk.kind == SkillKind.Heal ? "heals allies" : "shields allies";
                sb.Append($"<b>{sk.name}</b> <color=#B9B2A6>Lv {sk.level} · {kind} · {cd}</color>\n");
                if (!string.IsNullOrEmpty(sk.description)) sb.Append($"<color=#D6D0C4>{sk.description}</color>\n");
            }

            var body = Ui.Text(panel.transform, sb.ToString(), 30, Palette.TextMain, TextAnchor.UpperLeft);
            body.rectTransform.Fill(44, 110, 44, 250);
            body.raycastTarget = false;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 20;
            body.resizeTextMaxSize = 30;

            var close = Ui.Text(panel.transform, "Tap anywhere to close", 28, Palette.TextDim, TextAnchor.MiddleCenter);
            close.rectTransform.Strip(false, 30, 50);
            close.raycastTarget = false;
            App.I.StartCoroutine(Tween.Punch(panel.transform, 0.06f, 0.2f));
        }

        static void Line(StringBuilder sb, string label, string value) => sb.Append($"<color=#B9B2A6>{label}</color>   {value}\n");
    }
}

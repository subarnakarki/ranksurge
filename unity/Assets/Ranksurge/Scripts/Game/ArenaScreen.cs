using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>The arena: your rank and tickets, and three rival guilds to fight (easy, even, hard).</summary>
    public sealed class ArenaScreen : GameScreen
    {
        public static Color TierColor(string tier) => tier switch
        {
            "Silver" => Palette.Hex("#CBD5E1"),
            "Gold" => Palette.Gold,
            "Platinum" => Palette.Hex("#7DD3FC"),
            "Surge" => Palette.Hex("#F472B6"),
            _ => Palette.Hex("#D08A4E"),
        };

        static Color LevelColor(RivalLevel lv) => lv == RivalLevel.Easy ? Palette.Hex("#4ADE80") : lv == RivalLevel.Even ? Palette.Gold : Palette.Hex("#F87171");

        public override void Back() => App.Show(new HomeScreen());

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.82f);
            Chrome.TopBar(Root, Save, "Arena", Back);
            string today = LoginCalendar.Today;
            if (!Ladder.Unlocked(Save)) { Locked(); Chrome.BottomNav(Root, Chrome.Tab.Home); return; }

            var l = Ladder.State(Save, today);
            Header(l);
            var view = Scroll.Make(Root, "rivals", 0, 180, 0, 560);
            float y = Weekly(view.content, l, today, 10);
            foreach (var r in Ladder.Rivals(Save, today)) y = RivalCard(view.content, y, r, l.tickets > 0, today);
            var note = Ui.Text(view.content, "New rivals after every fight. Tickets refill each day.", 28, Palette.TextDim, TextAnchor.MiddleCenter);
            note.rectTransform.Strip(true, -y, 50, 30);
            view.content.sizeDelta = new Vector2(0, y + 80);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
        }

        void Locked()
        {
            var p = Ui.Panel(Root, Palette.NavyDeep.WithA(0.6f), "locked");
            p.rectTransform.AtC(0.5f, 0.5f, 0, 80, 900, 420);
            var t = Ui.Text(p.transform, "The arena is closed", 52, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.Strip(true, -40, 80, 30);
            int need = Ladder.UnlockCleared;
            var b = Ui.Text(p.transform, $"Clear all {need} breaches of {GameData.Districts[0].name} to fight rival guilds here.", 34, Palette.TextDim, TextAnchor.MiddleCenter);
            b.rectTransform.Strip(true, -140, 120, 60);
            var bar = Bar.Make(p.transform, Palette.Gold, new Color(1, 1, 1, 0.12f));
            bar.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 110, 700, 28);
            bar.Set(Mathf.Clamp01(Save.cleared / (float)need), true);
            var c = Ui.Text(p.transform, $"{Mathf.Min(Save.cleared, need)} / {need}", 30, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            c.rectTransform.AtC(0.5f, 0, 0, 60, 300, 50);
        }

        /// <summary>The weekly rank reward: what this rank pays on Monday, and the button when one is waiting.</summary>
        float Weekly(RectTransform c, LadderState l, string today, float y)
        {
            var p = Ui.Panel(c, Palette.NavyDeep.WithA(0.6f), "weekly");
            p.rectTransform.Strip(true, -y, 130, 30);
            bool ready = l.rewardCrystals > 0;
            string text = ready ? $"Your {l.rewardTier} reward is ready"
                : $"Weekly reward at {Ladder.Tier(l.points)}: <color=#7DD3FC>◆ {Ladder.WeeklyReward(l.points)}</color>\n<size=26><color=#A7ADC4>{(l.weekFights > 0 ? "Paid when the week ends on Monday." : "Fight once this week to earn it.")}</color></size>";
            var t = Ui.Text(p.transform, text, 34, Palette.TextMain, TextAnchor.MiddleLeft, true);
            t.rectTransform.Fill(40, 0, ready ? 380 : 40, 0);
            if (ready)
            {
                var b = Ui.Button(p.transform, $"Claim ◆ {l.rewardCrystals}", () =>
                {
                    int got = Ladder.ClaimWeekly(Save, today);
                    if (got == 0) return;
                    Sfx.Play(Sfx.Coin);
                    Chrome.Toast($"+{got} crystals", Palette.Gold);
                    App.Show(new ArenaScreen());
                }, Ui.Style.Primary, 34);
                b.GetComponent<RectTransform>().At(1, 0.5f, -20, 0, 330, 100);
            }
            return y + 150;
        }

        void Header(LadderState l)
        {
            var tier = Ladder.Tier(l.points);
            var tc = TierColor(tier);
            var p = Ui.Panel(Root, Palette.NavyDeep.WithA(0.62f), "rank");
            p.rectTransform.Strip(true, -145, 400, 30);
            var glow = Ui.Image(p.transform, Art.Glow, tc.WithA(0.4f), "glow");
            glow.rectTransform.At(0, 0.5f, -40, 0, 360, 360);
            var gem = Ui.Image(p.transform, Art.Diamond, tc, "gem");
            gem.rectTransform.At(0, 0.5f, 40, 20, 200, 200);
            gem.gameObject.AddComponent<Pulse>();
            var tt = Ui.Text(p.transform, tier, 54, tc, TextAnchor.MiddleLeft, true).Outlined(new Color(0, 0, 0, 0.8f), 2);
            tt.rectTransform.At(0, 1, 280, -30, 600, 80);
            var pts = Ui.Text(p.transform, $"{l.points} points", 36, Palette.TextMain, TextAnchor.MiddleLeft, true);
            pts.rectTransform.At(0, 1, 280, -110, 600, 56);

            int next = Ladder.NextTierAt(l.points);
            int floor = Ladder.Tiers.Where(t => t.min <= l.points).Select(t => t.min).DefaultIfEmpty(0).Max();
            var bar = Bar.Make(p.transform, tc, new Color(1, 1, 1, 0.12f));
            bar.GetComponent<RectTransform>().At(0, 1, 280, -180, 680, 22);
            bar.Set(next > 0 ? (l.points - floor) / (float)(next - floor) : 1, true);
            var nt = Ui.Text(p.transform, next > 0 ? $"{next - l.points} to {Ladder.Tier(next)}" : "Top tier", 28, Palette.TextDim, TextAnchor.MiddleLeft);
            nt.rectTransform.At(0, 1, 280, -214, 680, 44);

            var tk = Ui.Text(p.transform, $"Tickets  <color=#F2C86B>{l.tickets}</color> / {Ladder.TicketsPerDay}", 36, Palette.TextMain, TextAnchor.MiddleLeft, true);
            tk.rectTransform.At(0, 0, 40, 30, 460, 60);
            // Out of tickets: a few more can be bought with crystals each day.
            string today = LoginCalendar.Today;
            bool canBuy = l.tickets <= 0 && Ladder.ExtraTicketsLeft(Save, today) > 0;
            if (canBuy)
            {
                var buy = Ui.Button(p.transform, $"+1 ticket  ◆ {Ladder.ExtraTicketCrystals}", () => Chrome.Dialog("Buy a ticket?",
                    $"Spend {Ladder.ExtraTicketCrystals} crystals on one more arena ticket? {Ladder.ExtraTicketsLeft(Save, today)} of {Ladder.ExtraTicketsPerDay} left today.", "Buy",
                    () => { if (Chrome.Try(() => Ladder.BuyTicket(Save, today))) App.Show(new ArenaScreen()); }), Ui.Style.Primary, 30);
                buy.GetComponent<RectTransform>().At(1, 0, -30, 22, 340, 76);
                buy.SetEnabled(Ladder.BuyTicketBlock(Save, today) == null, Ladder.BuyTicketBlock(Save, today));
            }
            if (!canBuy)
            {
                var rec = Ui.Text(p.transform, $"Wins {l.wins}   Best {l.best}   Team power {Progression.TeamPower(Save):N0}", 28, Palette.TextDim, TextAnchor.MiddleRight);
                rec.rectTransform.At(1, 0, -30, 30, 560, 60);
            }
        }

        float RivalCard(RectTransform c, float y, Rival r, bool canFight, string today)
        {
            var lc = LevelColor(r.level);
            var card = Ui.Panel(c, Palette.NavyDeep.WithA(0.6f), "rival");
            card.rectTransform.Strip(true, -y, 330, 30);
            var edge = Ui.Image(card.transform, Art.Pixel, lc, "edge");
            edge.rectTransform.At(0, 0, 0, 0, 10, 330);

            var name = Ui.Text(card.transform, r.name, 42, Palette.TextMain, TextAnchor.MiddleLeft, true).Shadowed();
            name.rectTransform.At(0, 1, 40, -20, 640, 64);
            var badge = Ui.Panel(card.transform, lc, "level");
            badge.rectTransform.At(1, 1, -30, -24, 170, 56);
            var bt = Ui.Text(badge.transform, r.level.ToString(), 30, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            bt.rectTransform.Fill();
            var pw = Ui.Text(card.transform, $"Power {r.power:N0}   Lv {r.team[0].level}", 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
            pw.rectTransform.At(0, 1, 40, -84, 640, 48);

            for (int i = 0; i < r.team.Count; i++)
            {
                var id = r.team[i].id;
                var ring = Ui.Image(card.transform, Art.Circle, Chrome.UnitColor(id, true), "ring");
                ring.rectTransform.At(0, 0, 40 + i * 140, 30, 124, 124);
                var pic = Ui.Image(ring.transform, id.StartsWith("echo:") ? Chrome.KeyRound(id) : Art.HeroRound(id, ""), Color.white, "pic"); // rivals wear the base look
                pic.rectTransform.Fill(5, 5, 5, 5); pic.preserveAspect = true;
                var tb = Icons.TypeBadgeFor(card.transform, id);
                if (tb) tb.rectTransform.AtC(0, 0, 146 + i * 140, 48, 46, 46);
            }

            var win = Ui.Text(card.transform, $"Win: <color=#F2C86B>+{r.winPoints} pts</color>  <color=#7DD3FC>◆</color> {r.crystals}  <color=#F2C86B>●</color> {r.gold:N0}\nLose: −{r.lossPoints} pts", 28, Palette.TextMain, TextAnchor.MiddleLeft);
            win.rectTransform.At(0, 0, 480, 40, 330, 120);

            var fight = Ui.Button(card.transform, "Fight", () => App.Show(new BattleScreen(r)), r.level == RivalLevel.Hard ? Ui.Style.Danger : Ui.Style.Primary, 38);
            fight.GetComponent<RectTransform>().At(1, 0, -30, 40, 200, 110);
            Ui.SetEnabled(fight, canFight, "No arena tickets left today");
            return y + 350;
        }
    }

    /// <summary>The arena's result: win or loss, points moved, tier change and the payout.</summary>
    public sealed class ArenaResult
    {
        public static void Open(RectTransform root, Rival rival, LadderOutcome o)
        {
            var shade = Ui.Image(root, Art.Pixel, new Color(0, 0, 0, 0), "arena-result");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            App.I.StartCoroutine(Tween.Value(0.4f, k => { if (shade) shade.color = Palette.NavyDeep.WithA(0.72f * k); }, Ease.OutQuad));

            var p = Ui.Panel(shade.transform, new Color(0.06f, 0.06f, 0.1f, 0.96f), "panel");
            p.rectTransform.AtC(0.5f, 0.5f, 0, 40, 920, 820);
            var tc = ArenaScreen.TierColor(o.tierAfter);
            var title = Ui.Text(p.transform, o.won ? "Victory" : "Defeat", 96, o.won ? Palette.GoldLight : Palette.Hex("#F87171"), TextAnchor.MiddleCenter, true)
                .Outlined(new Color(0, 0, 0, 0.8f), 3).Shadowed(6, 0.7f);
            title.rectTransform.Strip(true, -40, 130, 20);
            var vs = Ui.Text(p.transform, "vs " + rival.name, 34, Palette.TextDim, TextAnchor.MiddleCenter, true);
            vs.rectTransform.Strip(true, -170, 56, 20);

            int diff = o.pointsAfter - o.pointsBefore;
            var pts = Ui.Text(p.transform, $"{o.pointsBefore}  →  <color=#{ColorUtility.ToHtmlStringRGB(tc)}>{o.pointsAfter}</color> points  ({(diff >= 0 ? "+" : "−")}{Math.Abs(diff)})", 44, Palette.TextMain, TextAnchor.MiddleCenter, true);
            pts.rectTransform.Strip(true, -260, 70, 20);
            var tier = Ui.Text(p.transform, o.tierAfter != o.tierBefore ? $"New tier: {o.tierAfter}!" : $"Tier: {o.tierAfter}", 40, tc, TextAnchor.MiddleCenter, true);
            tier.rectTransform.Strip(true, -350, 64, 20);
            if (o.tierAfter != o.tierBefore && o.won)
            {
                var g = Ui.Image(p.transform, Art.Glow, tc.WithA(0.5f), "tier-glow");
                g.rectTransform.AtC(0.5f, 1, 0, -380, 700, 220);
                g.transform.SetSiblingIndex(1);
            }
            if (o.won)
            {
                var pay = Ui.Text(p.transform, $"<color=#7DD3FC>◆</color> {o.crystals} crystals    <color=#F2C86B>●</color> {o.gold:N0} gold", 40, Palette.TextMain, TextAnchor.MiddleCenter, true);
                pay.rectTransform.Strip(true, -450, 70, 20);
            }
            else
            {
                var tip = Ui.Text(p.transform, "Train your hunters or upgrade gear, or pick an easier guild.", 32, Palette.TextDim, TextAnchor.MiddleCenter);
                tip.rectTransform.Strip(true, -450, 90, 60);
            }

            var row = Ui.Rect(p.transform, "buttons").Strip(false, 40, 120, 40);
            var map = Ui.Button(row, "Map", () => App.I.Show(new MapScreen()), Ui.Style.Secondary, 40);
            var mrt = map.GetComponent<RectTransform>(); mrt.anchorMin = new Vector2(0, 0); mrt.anchorMax = new Vector2(0.48f, 1); mrt.offsetMin = mrt.offsetMax = Vector2.zero;
            var again = Ui.Button(row, "Arena", () => App.I.Show(new ArenaScreen()), Ui.Style.Primary, 40);
            OverlayBack.Set(shade.gameObject, () => App.I.Show(new ArenaScreen()));
            var art = again.GetComponent<RectTransform>(); art.anchorMin = new Vector2(0.52f, 0); art.anchorMax = new Vector2(1, 1); art.offsetMin = art.offsetMax = Vector2.zero;

            p.transform.localScale = Vector3.one * 0.85f;
            App.I.StartCoroutine(Tween.Value(0.35f, k => { if (p) p.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k); }, Ease.OutBack));
            Sfx.Play(o.won ? Sfx.Coin : Sfx.Click);
        }
    }
}

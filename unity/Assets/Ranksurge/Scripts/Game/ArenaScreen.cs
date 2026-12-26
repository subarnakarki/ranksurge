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

        static Color LevelColor(RivalLevel lv) => lv == RivalLevel.Easy ? Rift.Better : lv == RivalLevel.Even ? Rift.Text : Rift.Bad;

        public override void Back() => App.Show(new HomeScreen());

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.86f);
            string today = LoginCalendar.Today;
            if (!Ladder.Unlocked(Save))
            {
                Locked();
                Chrome.TopBar(Root, Save, "Arena", Back);
                Chrome.BottomNav(Root, Chrome.Tab.Home);
                return;
            }

            var l = Ladder.State(Save, today);
            var view = Scroll.Make(Root, "rivals", 0, 170, 0, 190);
            float y = Header(view.content, l, today);
            y = Weekly(view.content, l, today, y);
            foreach (var r in Ladder.Rivals(Save, today)) y = RivalCard(view.content, y, r, l.tickets > 0);
            Rift.Words(view.content, "New rivals after every fight. Tickets refill each day.", 36, Rift.Dim, TextAnchor.MiddleCenter).rectTransform.Strip(true, -y, 60, 30);
            view.content.sizeDelta = new Vector2(0, y + 100);
            Chrome.TopBar(Root, Save, "Arena", Back);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
        }

        void Locked()
        {
            int need = Ladder.UnlockCleared, left = Mathf.Max(0, need - Save.cleared);
            var p = Rift.Panel(Root, Rift.Box, "locked");
            p.rectTransform.AtC(0.5f, 0.5f, 0, 60, Rift.Wide, 580);
            Rift.Head(p.transform, "Not open yet", 88, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -32, 104, 44);
            Rift.Words(p.transform, $"Seal all {need} breaches of {GameData.Districts[0].name} and rival guilds will fight you here for crystals. {(left == 1 ? "One is" : left + " are")} left.", 42, Rift.Text)
                .rectTransform.Strip(true, -146, 170, 44);
            var bar = Bar.Make(p.transform, Rift.Good, Rift.Lift);
            bar.GetComponent<RectTransform>().Strip(true, -338, 22, 44);
            bar.Set(Mathf.Clamp01(Save.cleared / (float)need), true);
            Rift.Main(p.transform, "Next fight", () => App.Show(new WorldMapScreen())).Rt().AtC(0.5f, 0, 0, 114, 700, 150);
        }

        /// <summary>The weekly rank reward: what this rank pays on Monday, and the button when one is waiting.</summary>
        float Weekly(RectTransform c, LadderState l, string today, float y)
        {
            bool ready = l.rewardCrystals > 0;
            var p = Rift.Row(c, y, 156, "weekly");
            Rift.Words(p, ready ? $"Your {l.rewardTier} reward" : "Weekly reward", 42, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, 32, -18, 600, 58);
            Rift.Words(p, ready ? "Ready to take" : l.weekFights > 0 ? "Paid on Monday" : "Fight once this week to earn it", 36, ready ? Rift.Ask : Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 32, -80, 620, 50);
            if (!ready)
            {
                Rift.Money(p, "crystals", Ladder.WeeklyReward(l.points).ToString(), 48, Rift.Text).Put(1, 0.5f, -32, 0);
                return y + 172;
            }
            var b = Rift.Buy(p, "Collect", "crystals", l.rewardCrystals.ToString(), () =>
            {
                int got = Ladder.ClaimWeekly(Save, today);
                if (got == 0) return;
                Sfx.Play(Sfx.Coin);
                Haptics.Play(Buzz.Light);
                Chrome.Toast($"+{got} crystals", Rift.Ask);
                App.Show(new ArenaScreen());
            }, false, 42);
            b.GetComponent<Image>().color = Rift.Ask;
            foreach (var w in b.GetComponentsInChildren<Text>()) w.color = Rift.Ink;
            b.Rt().At(1, 0.5f, -16, 0, 280, 128);
            return y + 172;
        }

        /// <summary>Your rank, how far the next one is, and the tickets left.</summary>
        float Header(RectTransform c, LadderState l, string today)
        {
            var tier = Ladder.Tier(l.points);
            var tc = TierColor(tier);
            var p = Rift.Row(c, 0, 404, "rank");
            var cup = Ui.Image(p, Icons.Get("line-trophy"), tc, "cup");
            cup.preserveAspect = true;
            cup.rectTransform.At(0, 1, 32, -40, 170, 170);
            Rift.Head(p, tier, 92, tc, TextAnchor.MiddleLeft).Fits(60).rectTransform.At(0, 1, 236, -22, 360, 108);
            Rift.Words(p, $"{l.points} points", 40, Rift.Text, TextAnchor.MiddleRight, true).rectTransform.At(1, 1, -32, -50, 330, 60);
            int next = Ladder.NextTierAt(l.points);
            int floor = Ladder.Tiers.Where(t => t.min <= l.points).Select(t => t.min).DefaultIfEmpty(0).Max();
            var bar = Bar.Make(p, tc, Rift.Lift);
            bar.GetComponent<RectTransform>().At(0, 1, 236, -142, Rift.Wide - 268, 22);
            bar.Set(next > 0 ? (l.points - floor) / (float)(next - floor) : 1, true);
            Rift.Words(p, next > 0 ? $"{next - l.points} more for {Ladder.Tier(next)}. Best so far {l.best}" : $"The top rank. Best so far {l.best}", 36, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 236, -176, Rift.Wide - 268, 52);

            Ui.Image(p, Art.Pixel, Rift.Lift, "line").rectTransform.Strip(true, -250, 3, 32);
            Rift.Coin(p, "arena-ticket").rectTransform.At(0, 0, 32, 28, 96, 96);
            Rift.Head(p, $"{l.tickets} <size=48><color=#B9B2C8>of {Ladder.TicketsPerDay} tickets</color></size>", 80, Rift.Text, TextAnchor.MiddleLeft).rectTransform.At(0, 0, 148, 24, 480, 104);
            // Out of tickets: a few more can be bought with crystals each day.
            if (l.tickets > 0 || Ladder.ExtraTicketsLeft(Save, today) <= 0) return 420;
            var buy = Rift.Buy(p, "One more", "crystals", Ladder.ExtraTicketCrystals.ToString(), () => Chrome.Dialog("Buy a ticket?",
                $"Spend {Ladder.ExtraTicketCrystals} crystals on one more arena ticket? {Ladder.ExtraTicketsLeft(Save, today)} of {Ladder.ExtraTicketsPerDay} left today.", "Buy",
                () => { if (Chrome.Try(() => Ladder.BuyTicket(Save, today))) App.Show(new ArenaScreen()); }), false, 42);
            buy.Rt().At(1, 0, -16, 14, 300, 124);
            string why = Ladder.BuyTicketBlock(Save, today);
            if (why != null) buy.Off(why);
            return 420;
        }

        /// <summary>A rival: who, how strong next to you, their four, what a win pays, and Fight. The even fight's button is the orange one.</summary>
        float RivalCard(RectTransform c, float y, Rival r, bool canFight)
        {
            const float h = 420;
            var card = Rift.Row(c, y, h, "rival");
            Rift.Head(card, r.name, 64, Rift.Text, TextAnchor.MiddleLeft).Fits(44).rectTransform.At(0, 1, 32, -18, 590, 78);
            Rift.Words(card, r.level == RivalLevel.Easy ? "The easiest" : r.level == RivalLevel.Even ? "In between" : "The hardest", 38, LevelColor(r.level), TextAnchor.MiddleRight, true)
                .Fits().rectTransform.At(1, 1, -32, -28, 320, 56);
            Rift.Words(card, $"Power {r.power:N0}, you have {Progression.TeamPower(Save):N0}", 36, Rift.Dim, TextAnchor.MiddleLeft).rectTransform.At(0, 1, 32, -94, 880, 50);
            for (int i = 0; i < r.team.Count; i++)
            {
                var id = r.team[i].id;
                var ring = Ui.Image(card, Art.Circle, Rift.Lift, "ring");
                ring.rectTransform.At(0, 1, 32 + i * 142, -158, 126, 126);
                var pic = Ui.Image(ring.transform, id.StartsWith("echo:") ? Chrome.KeyRound(id) : Art.HeroRound(id, ""), Color.white, "pic"); // rivals wear the base look
                pic.rectTransform.Fill(5, 5, 5, 5); pic.preserveAspect = true;
                var tb = Icons.TypeBadgeFor(card, id);
                if (tb) tb.rectTransform.AtC(0, 1, 136 + i * 142, -264, 48, 48);
            }
            Rift.Words(card, $"Win +{r.winPoints} points, lose −{r.lossPoints}", 36, Rift.Text, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 0, 32, 66, 580, 50);
            var pay = Rift.Money(card, "crystals", r.crystals.ToString(), 36, Rift.Text).Put(0, 0, 32, 12);
            Rift.Money(card, "gold", r.gold.ToString("N0"), 36, Rift.Text).Put(0, 0, 32 + pay.sizeDelta.x + 32, 12);

            void Go() => App.Show(new BattleScreen(r));
            var fight = r.level == RivalLevel.Even ? Ui.Button(card, "Fight", Go, Ui.Style.Primary, 52) : Ui.Button(card, "Fight", Go, Ui.Style.Secondary, 52);
            fight.Rt().At(1, 0, -20, 20, 300, 150);
            fight.SetEnabled(canFight, "No tickets left today");
            return y + h + 16;
        }
    }

    /// <summary>The arena's result: win or loss, points moved, tier change and the payout.</summary>
    public sealed class ArenaResult
    {
        public static void Open(RectTransform root, Rival rival, LadderOutcome o, FightReview review)
        {
            var shade = Ui.Image(root, Art.Pixel, new Color(0, 0, 0, 0), "arena-result");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            App.I.StartCoroutine(Tween.Value(0.4f, k => { if (shade) shade.color = Palette.NavyDeep.WithA(0.72f * k); }, Ease.OutQuad));

            var p = Rift.Panel(shade.transform, Rift.Box, "panel");
            p.rectTransform.AtC(0.5f, 0.5f, 0, 40, 960, 960);
            var tc = ArenaScreen.TierColor(o.tierAfter);
            Rift.Head(p.transform, o.won ? "You won" : "You lost", 132, o.won ? Rift.Ask : Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -28, 150, 48);
            Rift.Words(p.transform, "Against " + rival.name, 42, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.Strip(true, -178, 60, 48);
            int diff = o.pointsAfter - o.pointsBefore;
            Rift.Head(p.transform, $"{(diff >= 0 ? "+" : "−")}{Math.Abs(diff)} points", 84, diff >= 0 ? Rift.Better : Rift.Bad, TextAnchor.MiddleLeft).rectTransform.Strip(true, -262, 100, 48);
            Rift.Words(p.transform, o.tierAfter != o.tierBefore ? $"You are now <color=#{ColorUtility.ToHtmlStringRGB(tc)}>{o.tierAfter}</color>, with {o.pointsAfter} points" : $"{o.tierAfter}, {o.pointsAfter} points", 42, Rift.Text, TextAnchor.MiddleLeft)
                .Fits().rectTransform.Strip(true, -364, 60, 48);
            if (o.won)
            {
                var first = Rift.Money(p.transform, "crystals", $"{o.crystals} crystals", 46, Rift.Text).Put(0, 1, 48, -462);
                Rift.Money(p.transform, "gold", $"{o.gold:N0} gold", 46, Rift.Text).Put(0, 1, 48 + first.sizeDelta.x + 40, -462);
            }
            else Rift.Words(p.transform, "Train your hunters or give them better gear. The weaker guild is a safer fight.", 40, Rift.Text).rectTransform.Strip(true, -456, 120, 48);

            Rift.Button(p.transform, "Home", () => App.I.Show(new HomeScreen()), 44, Rift.Lift).Rt().At(0, 0, 40, 214, 430, 130);
            BattleReportPage.Button(p.transform, root, new BattleReport(review.Totals) { place = "Against " + rival.name, foes = "Rivals" }, Rift.Lift).Rt().At(1, 0, -40, 214, 430, 130);
            Rift.Main(p.transform, "Next rival", () => App.I.Show(new ArenaScreen())).Rt().Strip(false, 36, 158, 40);
            OverlayBack.Set(shade.gameObject, () => App.I.Show(new ArenaScreen()));

            p.transform.localScale = Vector3.one * 0.85f;
            App.I.StartCoroutine(Tween.Value(0.35f, k => { if (p) p.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k); }, Ease.OutBack));
            Sfx.Play(o.won ? Sfx.Coin : Sfx.Click);
        }
    }
}

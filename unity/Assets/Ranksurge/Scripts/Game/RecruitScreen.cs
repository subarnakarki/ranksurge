using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Recruit: spend crystals to bring hunters through a rift, with a reveal each time.</summary>
    public sealed class RecruitScreen : GameScreen
    {
        float _spark, _spin;
        SpriteRenderer _ring, _core;
        bool _busy;
        // Set by a tap during the reveal: the rest of the cards land at once.
        bool _skip;
        // The running reveal, so "Again" can stop it before starting the next call's reveal.
        Coroutine _revealCo;

        static readonly HunterRank[] Ranks = { HunterRank.S, HunterRank.A, HunterRank.B, HunterRank.C, HunterRank.D };

        /// <summary>The tutorial's free 10-pull: no buttons, the reveal starts at once and has one way on.</summary>
        readonly bool _tutorial;

        public RecruitScreen(bool tutorial = false) { _tutorial = tutorial; }

        protected override void Build()
        {
            Chrome.WorldBackdrop(World, Art.MenuBackdrop(Save), 0, 0.55f);
            _ring = Fx.GlowSprite(Art.RingTex, new Vector3(0, 1.6f, 0), Palette.SurgeGold, 6.5f, 0, 2.2f);
            _core = Fx.GlowSprite(Art.GlowTex, new Vector3(0, 1.6f, 0), Palette.Amber, 7f, 0, 1.6f);
            _ring.transform.SetParent(World, true);
            _core.transform.SetParent(World, true);
            if (_tutorial) { BuildTutorial(); return; }

            Chrome.TopBar(Root, Save, "Recruit", () => App.Show(new HomeScreen()));

            const float dockH = 860;
            var dock = Rift.Dock(Root, dockH);
            int until = Recruit.UntilGuarantee(Save.pity);
            Rift.Head(dock, until == 1 ? "The next one is S rank" : $"S rank within {until}", 76, Rift.Text, TextAnchor.MiddleLeft).rectTransform.Strip(true, -42, 92, Rift.Side);
            var bar = Bar.Make(dock, Rift.Ask, Rift.Lift);
            bar.GetComponent<RectTransform>().Strip(true, -146, 20, Rift.Side);
            bar.Set(Save.pity / (float)Recruit.SRankGuarantee, true);
            // The chance of each rank, in its own cell, so a rank and its number can't come apart.
            const float gap = 12, cw = (Rift.Wide - 4 * gap) / 5;
            for (int i = 0; i < Ranks.Length; i++)
            {
                var cell = Rift.Panel(dock, Rift.Box, "odds").rectTransform.At(0, 1, Rift.Side + i * (cw + gap), -190, cw, 92);
                Rift.Head(cell, Ranks[i].ToString(), 60, Palette.Rank(Ranks[i].ToString()), TextAnchor.MiddleCenter).rectTransform.At(0, 0.5f, 8, 0, 50, 80);
                Rift.Words(cell, $"{Recruit.Odds[Ranks[i]]:0.#}%", 38, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.At(0, 0.5f, 64, 0, cw - 66, 80);
            }
            Rift.Words(dock, "Someone you already have gains a star, up to 6. After that, copies turn into shards.", 36, Rift.Dim).rectTransform.Strip(true, -300, 100, Rift.Side);

            bool one = Save.crystals >= Recruit.CostSingle, ten = Save.crystals >= Recruit.CostTen;
            const float half = (Rift.Wide - 20) / 2;
            var b1 = Rift.Buy(dock, "Recruit 1", "crystals", Recruit.CostSingle.ToString(), () => Call(1), one && !ten, 48);
            b1.Rt().At(0, 1, Rift.Side, -412, half, 160);
            if (!one) b1.Off(Short(Recruit.CostSingle));
            var b10 = Rift.Buy(dock, "Recruit 10", "crystals", Recruit.CostTen + ", 1 free", () => AskTen(() => Call(10)), ten, 48);
            b10.Rt().At(1, 1, -Rift.Side, -412, half, 160);
            if (!ten) b10.Off(Short(Recruit.CostTen));

            // Out of crystals: the one thing that brings more.
            float upper = dockH + 30;
            if (!one)
            {
                Rift.Main(Root, "Next fight", () => App.Show(new WorldMapScreen()), "Every new breach pays crystals", 64).Rt().At(0.5f, 0, 0, upper, 760, 150);
                upper += 176;
            }
            var shop = Rift.Panel(Root, Rift.Ink.WithA(0.88f), "shards");
            shop.rectTransform.Strip(false, upper, 128, Rift.Side);
            shop.Tappable(() => App.Show(new ShardShopScreen(() => new RecruitScreen())));
            Rift.Money(shop.transform, "shards", $"{Save.shards:N0} shards", 42, Rift.Text).Put(0, 0.5f, 28, 0);
            Rift.Words(shop.transform, "Open the shop", 40, Rift.Text, TextAnchor.MiddleRight, true).rectTransform.Fill(500, 0, 40, 0);
            if (Save.sTickets > 0)
            {
                // Day 7 of the daily rewards gives an S-rank ticket: one guaranteed S-rank hunter.
                var ticket = Rift.Panel(Root, Rift.Ask, "ticket");
                ticket.rectTransform.Strip(false, upper + 146, 136, Rift.Side);
                ticket.Tappable(() => Chrome.Dialog("Use the S-rank ticket?", $"It recruits one S-rank hunter. You have {Save.sTickets}.", "Use it", UseTicket));
                Rift.Coin(ticket.transform, "s-ticket").rectTransform.At(0, 0.5f, 24, 0, 96, 96);
                Rift.Words(ticket.transform, Save.sTickets == 1 ? "Use your S-rank ticket" : $"Use an S-rank ticket ({Save.sTickets})", 44, Rift.Ink, TextAnchor.MiddleLeft, true).Fits().rectTransform.Fill(142, 0, 30, 0);
            }
            Chrome.BottomNav(Root, Chrome.Tab.Recruit);
            Guide.Once(Guide.SummonIntro, "Recruit hunters",
                $"Crystals bring new hunters. Ten at once costs less, and one in every {Recruit.SRankGuarantee} is S rank for certain. They wait for you in Hunters.", top: true);
        }

        /// <summary>During a reveal, Back does what a tap does: shows every card, then leaves by Continue.</summary>
        public override void Back()
        {
            if (!_busy) { App.Show(new HomeScreen()); return; }
            if (!_skip) _skip = true;
            else if (_exits && _exits.interactable) App.Show(new RecruitScreen());
        }

        CanvasGroup _exits;

        string Short(int cost) => $"Needs {cost - Save.crystals:N0} more crystals";

        const string AskKey = "rs.summon.ask-off";

        /// <summary>Asks before a call of ten, unless the player turned the question off for today.</summary>
        void AskTen(Action go)
        {
            if (_busy) return;
            if (Save.crystals < Recruit.CostTen || PlayerPrefs.GetString(AskKey, "") == LoginCalendar.Today) { go(); return; }
            bool quiet = false;
            var panel = Chrome.Dialog("Recruit ten?", $"This spends {Recruit.CostTen} crystals. You'll have {Save.crystals - Recruit.CostTen:N0} left.\n\n\n", "Recruit 10", () =>
            {
                if (quiet) { PlayerPrefs.SetString(AskKey, LoginCalendar.Today); PlayerPrefs.Save(); }
                go();
            });
            Button box = null;
            box = Ui.Button(panel, "Don't ask again today", () =>
            {
                quiet = !quiet;
                box.SetLabel((quiet ? "✓  " : "") + "Don't ask again today");
            }, Ui.Style.Ghost, 38);
            box.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 250, 844, 104);
        }

        /// <summary>The free pull: rolled once and saved before the reveal, so a relaunch replays the same cards.</summary>
        void BuildTutorial()
        {
            var results = Tutorial.OpenSummon(Save, TutorialFlow.Pacing, new Rng(DateTime.UtcNow.Ticks ^ 0x5eed), TutorialFlow.Now);
            App.Persist();
            _busy = true;
            _skip = false;
            TutorialPrompt.Show("sera", "Ten hunters, on the house. Tap to open the rift.", null, () => _revealCo = App.StartCoroutine(Reveal(results)));
        }

        void UseTicket()
        {
            if (_busy) return;
            RecruitResult got = default;
            var rng = new Rng(DateTime.UtcNow.Ticks ^ Save.stats.recruits * 104729L);
            if (!Chrome.Try(() => got = Progression.UseSTicket(Save, rng))) return;
            App.Persist();
            _busy = true;
            _skip = false;
            _revealCo = App.StartCoroutine(Reveal(new List<RecruitResult> { got }));
        }

        public override void Tick(float dt)
        {
            _spin += dt;
            if (_ring) _ring.transform.rotation = Quaternion.Euler(0, 0, _spin * 25f);
            if (_core) _core.transform.localScale = Vector3.one * (7f + Mathf.Sin(_spin * 2.2f) * 0.4f);
            _spark -= dt;
            if (_spark > 0) return;
            _spark = _busy ? 0.015f : 0.05f;
            var p = new Vector3(0, 1.6f, 0) + (Vector3)(UnityEngine.Random.insideUnitCircle.normalized * 2.6f);
            Fx.Burst(Fx.Kind.Spark, p, Palette.SurgeGold, 1, 1.5f, 0.12f, 0.9f, Mathf.Atan2(1.6f - p.y, -p.x) * Mathf.Rad2Deg, 20);
        }

        void Call(int count)
        {
            if (_busy) return;
            List<RecruitResult> results = null;
            var rng = new Rng(DateTime.UtcNow.Ticks ^ Save.stats.recruits * 7919L);
            if (!Chrome.Try(() => results = Progression.Recruit(Save, count, rng))) return;
            _busy = true;
            _skip = false;
            _revealCo = App.StartCoroutine(Reveal(results, count));
        }

        // The reveal's cards are laid out on a fixed 1040 x 1200 stage, scaled to fit above the exit row.
        public const float ExitWait = 0.4f;
        const float StageW = 1040, StageH = 1200, ExitRow = 200;

        /// <param name="repeat">The crystal call size that produced these results (1 or 10), offered
        /// again in the exits; 0 for the S-ticket and tutorial reveals, which were not crystal calls.</param>
        IEnumerator Reveal(List<RecruitResult> results, int repeat = 0)
        {
            var best = results.Max(r => r.rank);
            var col = Palette.Rank(best.ToString());
            var shade = Ui.Image(FullRoot, Art.Pixel, new Color(0, 0, 0, 0), "reveal");
            shade.rectTransform.Fill();
            // A tap anywhere during the reveal skips the build-up and shows every card at once.
            HunterPeek.OnTap(shade, () => _skip = true);
            // Its own canvas, sorted above the screen's safe-area UI (top bar, gate panel, bottom nav),
            // which would otherwise draw over the cards and the buttons.
            var overlay = shade.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 50;
            shade.gameObject.AddComponent<GraphicRaycaster>();

            // The screen's own controls (Call buttons, bottom nav) go away for the reveal, so nothing
            // shows through the shade under the result buttons.
            foreach (Transform c in Root) c.gameObject.SetActive(false);

            // Everything the player reads or taps sits inside the safe area: a row of exits along the
            // bottom, and above it a stage for the cards that scales down on short or notched screens.
            var safe = Ui.Rect(shade.rectTransform, "safe");
            safe.anchorMin = Root.anchorMin; safe.anchorMax = Root.anchorMax;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var stage = Ui.Rect(safe, "stage");
            stage.Fill();
            stage.offsetMin = new Vector2(0, ExitRow);
            stage.offsetMax = new Vector2(0, -30);
            var cards = Ui.Rect(stage, "cards");
            cards.anchorMin = cards.anchorMax = new Vector2(0.5f, 0.5f);
            cards.sizeDelta = new Vector2(StageW, StageH);
            cards.anchoredPosition = Vector2.zero;
            var room = Root.rect;
            float fit = Mathf.Min(1f, room.width / StageW, (room.height - ExitRow - 30) / StageH);
            cards.localScale = Vector3.one * Mathf.Max(0.5f, fit);

            // The way out exists from the start, hidden until the reveal ends, and shows anyway after a while
            // so the player can never be stuck behind the shade.
            var exits = Ui.Rect(safe, "exits");
            exits.Strip(false, 0, ExitRow, 0);
            var exitGroup = exits.gameObject.AddComponent<CanvasGroup>();
            _exits = exitGroup;
            exitGroup.alpha = 0; exitGroup.interactable = false; exitGroup.blocksRaycasts = false;
            if (_tutorial)
            {
                // One way on: the reveal is done, and the step moves to building the team.
                var next = Ui.Button(exits, "Continue", () => { Tutorial.FinishSummon(Save); App.Persist(); TutorialFlow.Go(); }, Ui.Style.Primary, 48);
                next.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 0, 0, 700, 140);
                if (TutorialFlow.AutoPlay) App.StartCoroutine(AutoContinue(exitGroup, next));
            }
            else if (repeat > 0)
            {
                // The same call again without going back to the gate (Subarna, 2026-12-15).
                int cost = repeat == 10 ? Recruit.CostTen : Recruit.CostSingle;
                void Repeat()
                {
                    _busy = false;
                    if (_revealCo != null) App.I.StopCoroutine(_revealCo);
                    UnityEngine.Object.Destroy(shade.gameObject);
                    Call(repeat);
                }
                void AskAgain() { _busy = false; AskTen(Repeat); _busy = true; }
                bool can = Save.crystals >= cost;
                var again = Rift.Buy(exits, $"Recruit {repeat}", "crystals", cost.ToString(), repeat == 10 ? (Action)AskAgain : Repeat, false, 40);
                again.Rt().AtC(0.5f, 0.5f, -346, 0, 316, 150);
                if (!can) again.Off(Short(cost));
                var heroes = Ui.Button(exits, "Hunters", () => { _busy = false; App.Show(new RosterScreen()); }, Ui.Style.Secondary, 42);
                heroes.Rt().AtC(0.5f, 0.5f, -14, 0, 316, 150);
                var ok = Ui.Button(exits, "Continue", () => { _busy = false; App.Show(new RecruitScreen()); }, Ui.Style.Primary, 44);
                ok.Rt().AtC(0.5f, 0.5f, 332, 0, 344, 150);
            }
            else
            {
                var heroes = Ui.Button(exits, "Hunters", () => { _busy = false; App.Show(new RosterScreen()); }, Ui.Style.Secondary, 44);
                heroes.Rt().AtC(0.5f, 0.5f, -244, 0, 468, 140);
                var ok = Ui.Button(exits, "Continue", () => { _busy = false; App.Show(new RecruitScreen()); }, Ui.Style.Primary, 44);
                ok.Rt().AtC(0.5f, 0.5f, 244, 0, 468, 140);
            }
            App.StartCoroutine(ShowExits(exitGroup, results.Count == 1 ? 5f : 9f));
            var skipHint = Hint(cards, results.Count == 1 ? "Tap to reveal" : "Tap to show all", "reveal-all");
            skipHint.AtC(0.5f, 0.5f, 0, -478, 1000, 56);


            // The rift charges up, flashing the colour of the best hunter in the batch.
            Sfx.Play(Sfx.Whoosh, 0.9f, 0.7f);
            var center = new Vector3(0, 1.6f, 0);
            for (int i = 0; i < 3; i++)
            {
                Fx.Flash(Art.RingTex, center, Color.Lerp(Palette.SurgeGold, col, i / 2f), 9f, 2f, 0.45f, 0, 3f, Fx.OrderFx, Ease.InCubic);
                Fx.Burst(Fx.Kind.Spark, center, col, 24, 7f, 0.2f, 0.5f);
                yield return Hold(0.32f);
            }
            Fx.Flash(Art.GlowTex, center, col, 2f, 26f, 0.7f, 0, 4f);
            Fx.Shake(best >= HunterRank.A ? 0.6f : 0.3f);
            App.StartCoroutine(PostFx.Pulse(best >= HunterRank.A ? 1.4f : 0.6f, 0.6f));
            Sfx.Play(best >= HunterRank.A ? Sfx.RevealBig : Sfx.Reveal, 1f);
            Haptics.Play(best == HunterRank.S ? Buzz.Heavy : best == HunterRank.A ? Buzz.Medium : Buzz.Light);
            if (_skip) shade.color = Palette.NavyDeep.WithA(0.78f);
            else yield return Tween.Value(0.3f, k => { if (shade) shade.color = Palette.NavyDeep.WithA(0.78f * k); });

            if (results.Count == 1) yield return Single(cards, results[0]);
            else yield return Grid(cards, results);

            _skip = true;
            if (skipHint) UnityEngine.Object.Destroy(skipHint.gameObject);
            var details = Hint(cards, "Tap a hunter to see what they can do", "hunter-info");
            details.AtC(0.5f, 0.5f, 0, -478, 1000, 56);
            if (results.Any(r => r.isNew) && !_tutorial)
            {
                Rift.Words(cards, "New ones wait in Hunters, ready for the team.", 36, Rift.Dim, TextAnchor.MiddleCenter).Shadowed().rectTransform.AtC(0.5f, 0.5f, 0, -540, 1000, 56);
            }
            yield return ShowExits(exitGroup, 0);
        }

        /// <summary>AutoPlay: presses Continue once it shows.</summary>
        static IEnumerator AutoContinue(CanvasGroup g, Button b)
        {
            while (g && !g.interactable) yield return null;
            yield return TutorialFlow.After(1.5f, () => { if (b) b.onClick.Invoke(); });
        }

        static IEnumerator ShowExits(CanvasGroup g, float after)
        {
            if (after > 0) yield return Tween.WaitReal(after);
            if (!g || g.alpha > 0) yield break;
            // Players tap fast to skip the reveal, so the buttons only work once they have been on screen a moment.
            yield return Tween.Value(0.25f, k => { if (g) g.alpha = Mathf.Max(0.01f, k); });
            yield return Tween.WaitReal(ExitWait);
            if (g) { g.interactable = true; g.blocksRaycasts = true; }
        }

        /// <summary>Waits, unless the player has tapped to skip the reveal.</summary>
        IEnumerator Hold(float seconds)
        {
            for (float t = 0; t < seconds && !_skip; t += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>A short line with an icon, used for the tap hints.</summary>
        static RectTransform Hint(RectTransform parent, string text, string icon)
        {
            var row = Ui.Rect(parent, "hint");
            row.AtC(0.5f, 0.5f, 0, 0, 1000, 56);
            var t = Rift.Words(row, text, 40, Rift.Text, TextAnchor.MiddleCenter, true).Shadowed();
            t.rectTransform.Fill();
            var sprite = Icons.System(icon);
            if (sprite != null)
            {
                float width = Mathf.Min(900, t.preferredWidth);
                var ic = Ui.Image(row, sprite, Color.white, "icon");
                ic.rectTransform.AtC(0.5f, 0.5f, -width / 2 - 34, 0, 50, 50);
                ic.preserveAspect = true;
            }
            return row;
        }

        IEnumerator Single(RectTransform layer, RecruitResult r)
        {
            var card = Card(layer, r, true);
            card.AtC(0.5f, 0.5f, 0, 150, 560, 760);
            yield return Pop(card, r);
            var h = GameData.Hunters[r.hunterId];
            var type = GameData.TypeOf(r.hunterId);
            Rift.Words(layer, h.title, 44, Rift.Text, TextAnchor.MiddleCenter, true).Shadowed().rectTransform.AtC(0.5f, 0.5f, 0, -272, 1000, 60);
            Rift.Words(layer, $"{h.weapon}, {h.role.ToLowerInvariant()}\n<color={Affinities.Hex(type)}>{Affinities.Describe(type)}</color>", 38, Rift.Dim, TextAnchor.UpperCenter).Shadowed()
                .rectTransform.AtC(0.5f, 0.5f, 0, -368, 1000, 120);
        }

        IEnumerator Grid(RectTransform layer, List<RecruitResult> results)
        {
            // Two rows of five tall cards fill the stage's width; a tap lands the rest at once.
            const float w = 200, h = 400, gap = 10;
            var counts = results.GroupBy(r => r.rank).OrderByDescending(g => g.Key).Select(g => $"{g.Count()} <color=#{ColorUtility.ToHtmlStringRGB(Palette.Rank(g.Key.ToString()))}>{g.Key}</color>");
            Rift.Head(layer, string.Join("     ", counts), 68, Rift.Text, TextAnchor.MiddleCenter).Shadowed().rectTransform.AtC(0.5f, 0.5f, 0, 520, 1000, 84);
            for (int i = 0; i < results.Count; i++)
            {
                int row = i / 5, col = i % 5;
                var card = Card(layer, results[i], false);
                card.AtC(0.5f, 0.5f, (col - 2) * (w + gap), 210 - row * (h + 20), w, h);
                yield return Pop(card, results[i], 0.6f);
            }
        }

        /// <summary>What this one brought: a new hunter, a star, or shards.</summary>
        static string Tag(RecruitResult r) => r.isNew ? "New" : r.awakened ? "Awakened" : r.shards > 0 ? $"+{r.shards} shards" : $"{r.starsAfter} stars";

        RectTransform Card(RectTransform parent, RecruitResult r, bool big)
        {
            float k = big ? 1.8f : 1f;
            var rc = Palette.Rank(r.rank.ToString());
            var hc = Chrome.UnitColor(r.hunterId, true);
            var card = Rift.Panel(parent, Rift.Box, "card");
            var glow = Ui.Image(card.transform, Art.Glow, rc.WithA(r.rank >= HunterRank.A ? 0.8f : 0.4f), "glow");
            glow.rectTransform.Fill(-60 * k, -60 * k, -60 * k, -60 * k);
            glow.transform.SetAsFirstSibling();
            if (r.rank >= HunterRank.A) glow.gameObject.AddComponent<Pulse>();

            // The painting fills the card above the name, cropped at the sides like a gacha card.
            float nameH = big ? 124 : 104;
            var box = Ui.Rect(card.rectTransform, "art").Fill(5, nameH, 5, 5);
            box.gameObject.AddComponent<RectMask2D>();
            var tint = Ui.Image(box, Art.GradientV, Color.Lerp(hc, rc, 0.4f).WithA(0.45f), "tint");
            tint.rectTransform.Fill();
            float boxH = (big ? 760 : 400) - nameH - 5;
            var pic = Ui.Image(box, Art.HeroBody(r.hunterId), Color.white, "pic");
            pic.preserveAspect = true;
            pic.rectTransform.At(0.5f, 1, 0, 0, boxH * 0.8f, boxH);

            var frame = Ui.Image(card.transform, Art.CutEdge, rc, "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var badge = Ui.Image(card.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 6, -6, 62 * k, 62 * k);
            Rift.Head(badge.transform, r.rank.ToString(), (int)(42 * k), Rift.Ink, TextAnchor.MiddleCenter).rectTransform.Fill();

            // Under the painting, in two lines: who, and what this one brought.
            float tagH = big ? 52 : 44;
            Rift.Words(card.transform, Tag(r), big ? 40 : Rift.Small, r.isNew || r.awakened ? Rift.Ask : Rift.Dim, TextAnchor.MiddleCenter, true).Fits().rectTransform.Strip(false, 6, tagH, 4);
            Rift.Head(card.transform, big ? GameData.Hunters[r.hunterId].name : Rift.First(r.hunterId), big ? 72 : 52, Rift.Text, TextAnchor.MiddleCenter).Fits(36)
                .rectTransform.Strip(false, tagH + 2, nameH - tagH - 2, 6);
            var tb = Icons.TypeBadgeFor(card.transform, r.hunterId);
            if (tb) tb.rectTransform.AtC(1, 0, -32 * k, nameH + 32 * k, 54 * k, 54 * k);

            card.Tappable(() => HunterPeek.Show(Save, r.hunterId, Tag(r), () => _busy = false, !_tutorial));
            return card.rectTransform;
        }

        IEnumerator Pop(RectTransform card, RecruitResult r, float dur = 0.9f)
        {
            if (_skip) { card.localScale = Vector3.one; yield break; }
            card.localScale = Vector3.zero;
            if (r.rank >= HunterRank.A) Sfx.Play(Sfx.Ult, 0.3f, r.rank == HunterRank.S ? 0.8f : 1.1f);
            else Sfx.Play(Sfx.Click, 0.6f, 1.2f);
            yield return Tween.Scale(card, Vector3.one, dur * 0.4f, Ease.OutBack, true);
            if (_skip) card.localScale = Vector3.one;
            if (r.rank == HunterRank.S) { Fx.Shake(0.5f); yield return Hold(0.5f); }
        }
    }
}

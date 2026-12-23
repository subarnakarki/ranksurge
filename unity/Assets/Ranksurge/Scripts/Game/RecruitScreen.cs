using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>The Summoning Gate: spend crystals to call hunters through a rift, with a reveal sequence per call.</summary>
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

            Chrome.TopBar(Root, Save, "Summoning Rift", () => App.Show(new HomeScreen()));

            var title = Ui.Text(Root, "Call hunters through the rift", 40, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            title.rectTransform.Strip(true, -150, 60, 30);

            var shop = Ui.Panel(Root, Palette.PanelDark, "shards");
            shop.rectTransform.Strip(false, 780, 120, 30);
            var bal = Ui.Text(shop.transform, $"Shards  {ShardShopScreen.Shards(Save.shards)}", 34, Palette.TextMain, TextAnchor.MiddleLeft, true);
            bal.rectTransform.At(0, 0.5f, 30, 0, 460, 80);
            var shopBtn = Ui.Button(shop.transform, "Shard Shop", () => App.Show(new ShardShopScreen()), Ui.Style.Secondary, 34);
            shopBtn.GetComponent<RectTransform>().At(1, 0.5f, -16, 0, 340, 96);

            var panel = Ui.Panel(Root, Palette.PanelDark, "info");
            panel.rectTransform.Strip(false, 200, 560, 30);
            int until = Recruit.UntilGuarantee(Save.pity);
            var pity = Ui.Text(panel.transform, $"An S-rank hunter is guaranteed within <color=#F2C86B>{until}</color> calls", 32, Palette.TextMain, TextAnchor.MiddleCenter, true);
            pity.rectTransform.Strip(true, -20, 60, 20);
            var bar = Bar.Make(panel.transform, Palette.Gold, Palette.NavyDeep.WithA(0.6f));
            bar.GetComponent<RectTransform>().Strip(true, -90, 22, 60);
            bar.Set(Save.pity / (float)Recruit.SRankGuarantee, true);

            var odds = string.Join("   ", Ranks.Select(r => $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Rank(r.ToString()))}>{r}</color> {Recruit.Odds[r]:0.0}%"));
            var oddsT = Ui.Text(panel.transform, odds, 30, Palette.TextDim, TextAnchor.MiddleCenter, true);
            oddsT.rectTransform.Strip(true, -130, 56, 20);
            var dup = Ui.Text(panel.transform, "A hunter you already have gains a star, up to 6. After that, copies become shards.", 25, Palette.TextDim, TextAnchor.MiddleCenter);
            dup.rectTransform.Strip(true, -186, 44, 20);

            var one = Ui.Button(panel.transform, $"Call ×1\n<size=30>◆ {Recruit.CostSingle}</size>", () => Call(1), Ui.Style.Secondary, 40);
            one.GetComponent<RectTransform>().At(0, 0, 30, 40, 470, 220);
            one.SetEnabled(Save.crystals >= Recruit.CostSingle, Short(Recruit.CostSingle));
            var ten = Ui.Button(panel.transform, $"Call ×10\n<size=30>◆ {Recruit.CostTen}  (save 10%)</size>", () => AskTen(() => Call(10)), Ui.Style.Primary, 40);
            ten.GetComponent<RectTransform>().At(1, 0, -30, 40, 470, 220);
            ten.SetEnabled(Save.crystals >= Recruit.CostTen, Short(Recruit.CostTen));
            if (Save.crystals < Recruit.CostSingle)
            {
                var need = Ui.Text(panel.transform, "Clear breaches and the daily quest to earn crystals.", 26, Palette.Hex("#FCA5A5"), TextAnchor.MiddleCenter, true);
                need.rectTransform.Strip(false, 4, 36, 20);
            }
            if (Save.sTickets > 0)
            {
                // Day 7 of the login calendar gives an S-rank ticket: one guaranteed S-rank hunter.
                var ticket = Ui.Button(Root, $"Use S-rank ticket ({Save.sTickets})", () => Chrome.Dialog("Use the S-rank ticket?",
                    $"It calls one S-rank hunter. You have {Save.sTickets}.", "Use it", UseTicket), Ui.Style.Primary, 36);
                ticket.GetComponent<RectTransform>().Strip(false, 920, 120, 30);
                TutorialFlow.IconLeft(ticket, Icons.Currency("s-ticket"));
            }
            Chrome.BottomNav(Root, Chrome.Tab.Recruit);
            Guide.Once(Guide.SummonIntro, "Summon hunters",
                $"Spend crystals to recruit. Ten at once costs less than ten singles, and at least every {Recruit.SRankGuarantee}th summon is S rank. " +
                "New hunters wait for you in Hunters.", top: true);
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
            var panel = Chrome.Dialog("Call ten hunters?", $"This spends {Recruit.CostTen} crystals. You'll have {Save.crystals - Recruit.CostTen:N0} left.\n\n\n", "Call ×10", () =>
            {
                if (quiet) { PlayerPrefs.SetString(AskKey, LoginCalendar.Today); PlayerPrefs.Save(); }
                go();
            });
            Button box = null;
            box = Ui.Button(panel, "Don't ask again today", () =>
            {
                quiet = !quiet;
                box.SetLabel((quiet ? "✓  " : "") + "Don't ask again today");
            }, Ui.Style.Ghost, 32);
            box.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 215, 560, 90);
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
                var next = Ui.Button(exits, "Continue", () => { Tutorial.FinishSummon(Save); App.Persist(); TutorialFlow.Go(); }, Ui.Style.Primary, 40);
                next.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 0, 0, 520, 120);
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
                var again = Ui.Button(exits, $"Again ×{repeat}  ◆ {cost}", repeat == 10 ? (Action)AskAgain : Repeat, Ui.Style.Primary, 36);
                again.GetComponent<RectTransform>().AtC(0.5f, 0.5f, -360, 0, 330, 120);
                again.SetEnabled(Save.crystals >= cost, Short(cost));
                var ok = Ui.Button(exits, "Continue", () => { _busy = false; App.Show(new RecruitScreen()); }, Ui.Style.Secondary, 36);
                ok.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 0, 0, 330, 120);
                var heroes = Ui.Button(exits, "View hunters", () => { _busy = false; App.Show(new RosterScreen()); }, Ui.Style.Secondary, 36);
                heroes.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 360, 0, 330, 120);
            }
            else
            {
                var ok = Ui.Button(exits, "Continue", () => { _busy = false; App.Show(new RecruitScreen()); }, Ui.Style.Primary, 40);
                ok.GetComponent<RectTransform>().AtC(0.5f, 0.5f, -235, 0, 420, 120);
                var heroes = Ui.Button(exits, "View hunters", () => { _busy = false; App.Show(new RosterScreen()); }, Ui.Style.Secondary, 36);
                heroes.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 235, 0, 420, 120);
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
            if (_skip) shade.color = Palette.NavyDeep.WithA(0.78f);
            else yield return Tween.Value(0.3f, k => { if (shade) shade.color = Palette.NavyDeep.WithA(0.78f * k); });

            if (results.Count == 1) yield return Single(cards, results[0]);
            else yield return Grid(cards, results);

            _skip = true;
            if (skipHint) UnityEngine.Object.Destroy(skipHint.gameObject);
            var details = Hint(cards, "Tap a hunter to see their stats, abilities and story", "hunter-info");
            details.AtC(0.5f, 0.5f, 0, -478, 1000, 56);
            if (results.Any(r => r.isNew) && !_tutorial)
            {
                var hint = Ui.Text(cards, "New hunters are marked New in Hunters. Tap a team slot there to add them.", 26, Palette.TextDim, TextAnchor.MiddleCenter, true).Shadowed();
                hint.rectTransform.AtC(0.5f, 0.5f, 0, -540, 1000, 56);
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
            var t = Ui.Text(row, text, 30, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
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
            var t = Ui.Text(layer, $"{h.title}\n<size=26><color=#A7ADC4>{h.weapon} · {h.role}</color>\n<color={Affinities.Hex(type)}>{Affinities.Describe(type)}</color></size>", 32, Palette.TextMain, TextAnchor.UpperCenter, true).Shadowed();
            t.rectTransform.AtC(0.5f, 0.5f, 0, -330, 1000, 180);
        }

        IEnumerator Grid(RectTransform layer, List<RecruitResult> results)
        {
            // Two rows of five tall cards fill the stage's width; a tap lands the rest at once.
            const float w = 200, h = 400, gap = 10;
            var counts = results.GroupBy(r => r.rank).OrderByDescending(g => g.Key).Select(g => $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Rank(g.Key.ToString()))}>{g.Key}</color> ×{g.Count()}");
            var sum = Ui.Text(layer, string.Join("     ", counts), 36, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            sum.rectTransform.AtC(0.5f, 0.5f, 0, 520, 1000, 60);
            for (int i = 0; i < results.Count; i++)
            {
                int row = i / 5, col = i % 5;
                var card = Card(layer, results[i], false);
                card.AtC(0.5f, 0.5f, (col - 2) * (w + gap), 210 - row * (h + 20), w, h);
                yield return Pop(card, results[i], 0.6f);
            }
        }

        static string Tag(RecruitResult r) => r.isNew ? "<color=#F2C86B>New</color>"
            : r.awakened ? "<color=#F2C86B>Awakened</color>"
            : r.shards > 0 ? $"+{r.shards} <color=#C084FC>◆</color>"
            : $"<color=#F2C86B>{Ui.Stars(r.starsAfter)}</color>";

        RectTransform Card(RectTransform parent, RecruitResult r, bool big)
        {
            float k = big ? 1.8f : 1f;
            var rc = Palette.Rank(r.rank.ToString());
            var hc = Chrome.UnitColor(r.hunterId, true);
            var card = Ui.Panel(parent, new Color(0.07f, 0.065f, 0.075f, 0.97f), "card");
            var glow = Ui.Image(card.transform, Art.Glow, rc.WithA(r.rank >= HunterRank.A ? 0.8f : 0.4f), "glow");
            glow.rectTransform.Fill(-60 * k, -60 * k, -60 * k, -60 * k);
            glow.transform.SetAsFirstSibling();
            if (r.rank >= HunterRank.A) glow.gameObject.AddComponent<Pulse>();

            // The painting fills the card above the name, cropped at the sides like a gacha card.
            float nameH = 64 * k;
            var box = Ui.Rect(card.rectTransform, "art").Fill(5, nameH, 5, 5);
            box.gameObject.AddComponent<RectMask2D>();
            var tint = Ui.Image(box, Art.GradientV, Color.Lerp(hc, rc, 0.4f).WithA(0.45f), "tint");
            tint.rectTransform.Fill();
            float boxH = (big ? 760 : 400) - nameH - 5;
            var pic = Ui.Image(box, Art.HeroBody(r.hunterId), Color.white, "pic");
            pic.preserveAspect = true;
            pic.rectTransform.At(0.5f, 1, 0, 0, boxH * 0.8f, boxH);

            var frame = Ui.Image(card.transform, Art.GlassEdge, rc, "frame");
            frame.rectTransform.Fill(-2, -2, -2, -2);
            var badge = Ui.Image(card.transform, Art.Diamond, rc, "rank");
            badge.rectTransform.At(0, 1, 6, -6, 62 * k, 62 * k);
            var rt = Ui.Text(badge.transform, r.rank.ToString(), (int)(32 * k), Palette.GoldInk, TextAnchor.MiddleCenter, true);
            rt.rectTransform.Fill();

            var tagBg = Ui.Panel(card.transform, Palette.NavyDeep.WithA(0.72f), "tag");
            tagBg.rectTransform.At(1, 1, -6, -10, 112 * k, 40 * k);
            var tag = Ui.Text(tagBg.transform, Tag(r), (int)(24 * k), Palette.TextMain, TextAnchor.MiddleCenter, true);
            tag.rectTransform.Fill(4, 2, 4, 2);
            tag.resizeTextForBestFit = true; tag.resizeTextMinSize = 12; tag.resizeTextMaxSize = (int)(24 * k);

            var tb = Icons.TypeBadgeFor(card.transform, r.hunterId);
            if (tb) tb.rectTransform.AtC(1, 0, -27 * k, nameH + 27 * k, 54 * k, 54 * k);

            // One line for the name: long names shrink rather than wrap over the tag.
            var name = Ui.Text(card.transform, GameData.Hunters[r.hunterId].name, (int)(28 * k), Palette.GoldLight, TextAnchor.MiddleCenter, true).Outlined(Color.black, 2);
            name.rectTransform.Strip(false, 4, nameH - 6, 6);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 14; name.resizeTextMaxSize = (int)(28 * k);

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

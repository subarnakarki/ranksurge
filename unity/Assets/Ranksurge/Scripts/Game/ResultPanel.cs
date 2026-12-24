using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>Victory or defeat overlay: rewards, loot, level-ups, the echo bind and what to do next.</summary>
    public sealed class ResultPanel
    {
        readonly RectTransform _root;
        readonly PlayerSave _save;
        readonly int _district, _breach;
        readonly BreachOutcome _o;
        readonly List<OathId> _oaths;

        public ResultPanel(RectTransform root, PlayerSave save, int district, int breach, BreachOutcome o, List<OathId> oaths)
        {
            _root = root; _save = save; _district = district; _breach = breach; _o = o; _oaths = oaths;
        }

        public void Open()
        {
            var shade = Ui.Image(_root, Art.Pixel, Palette.NavyDeep.WithA(0.0f), "result");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var g = shade.gameObject.AddComponent<CanvasGroup>();
            // Near-opaque: battle HUD (turn strip, AUTO, nameplates) must not bleed through.
            App.I.StartCoroutine(Tween.Value(0.4f, k => { if (shade) shade.color = Palette.NavyDeep.WithA(0.88f * k); }, Ease.OutQuad));

            bool won = _o.won;
            var color = won ? Palette.Gold : Palette.HpEnemy;
            var glow = Ui.Image(shade.transform, Art.Glow, color.WithA(0.55f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -300, 1300, 700);
            var title = Ui.Text(shade.transform, won ? "Victory" : "Defeat", 130, won ? Palette.GoldLight : Palette.TextMain, TextAnchor.MiddleCenter, true)
                .Outlined(color, 4).Shadowed(6, 0.8f);
            // Below the turn-order strip, clear of the stage title text.
            title.rectTransform.AtC(0.5f, 1, 0, -300, 1000, 180);
            App.I.StartCoroutine(TitleIn(title.rectTransform, glow.rectTransform));

            // Panel height follows content (loot capped, "+N more" row) so rows can
            // never run under the buttons; anchored under the title, not centred.
            int lootShown = LootShown(won);
            float contentH = ContentHeight(won, lootShown);
            float buttonsH = won ? 190 : 300; // defeat adds the Strengthen row
            float panelH = Mathf.Clamp(contentH + buttonsH + 80, 560, 1460);
            var panel = Ui.Panel(shade.transform, Palette.PanelDark, "panel");
            panel.rectTransform.At(0.5f, 1, 0, -430, 940, panelH);
            var frame = Ui.Image(panel.transform, Art.GlassEdge, color.WithA(0.5f), "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);
            var body = Ui.Rect(panel.transform, "body").Fill(50, buttonsH, 50, 40);

            if (won)
            {
                // One sound for the best thing in the list: a rank, a level, or the loot.
                if (_o.rankAfter != _o.rankBefore) Sfx.Play(Sfx.RevealBig, 0.8f);
                else if (_o.kaiLevelsGained > 0 || _o.leveledUp.Count > 0) Sfx.Play(Sfx.Reveal, 0.7f, 1.2f);
                else Sfx.Play(Sfx.Coin, 0.6f);
            }
            float y = 0;
            Row(body, ref y, $"{GameData.Districts[_district].name}  {_district + 1}-{_breach + 1}{(_o.tier == Difficulty.Normal ? "" : " · " + Difficulties.Name(_o.tier))}", Palette.TextDim, 34);
            if (won)
            {
                if (_o.firstClear) Row(body, ref y, "First clear!", Palette.Gold, 40);
                Row(body, ref y, (_o.crystals > 0 ? $"<color=#7DD3FC>◆</color> {_o.crystals} crystals    " : "") + $"<color=#F2C86B>●</color> {_o.gold:N0} gold    {_o.xp} XP" + (_o.energySpent > 0 ? $"    <color=#FACC15>−{_o.energySpent} energy</color>" : ""), Palette.TextMain, 36);
                if (_o.dailyQuestCrystals > 0) Row(body, ref y, $"Daily quest done: +{_o.dailyQuestCrystals} crystals", Palette.Hex("#7DD3FC"), 34);
                if (_o.kaiLevelsGained > 0) Row(body, ref y, $"Kai reached level {_save.kai.level}  (+{_o.statPointsGained} stat points)", Palette.GoldLight, 36);
                if (_o.rankAfter != _o.rankBefore) Row(body, ref y, $"Rank up: {_o.rankBefore} → {_o.rankAfter}", Palette.Rank(_o.rankAfter), 46);
                if (_o.leveledUp.Count > 0) Row(body, ref y, "Level up: " + string.Join(", ", _o.leveledUp.Select(GameData.UnitName)), Palette.Heal, 32);
                if (_o.cores != null && _o.cores.Sum() > 0)
                    Row(body, ref y, "+" + string.Join("  +", Infusion.Kinds.Where(a => _o.cores[(int)a] > 0)
                        .Select(a => $"{_o.cores[(int)a]} <color={Affinities.Hex(a)}>{a}</color> core{(_o.cores[(int)a] > 1 ? "s" : "")}")), Palette.TextMain, 32);
                if (_o.stones > 0) Row(body, ref y, $"+{_o.stones} Evolve stone{(_o.stones > 1 ? "s" : "")}  <size=28><color=#A7ADC4>({_save.evolveStones} in all)</color></size>", Palette.Gold, 32);
                if (_o.sigils > 0) Row(body, ref y, $"+{_o.sigils} Surge Sigil{(_o.sigils > 1 ? "s" : "")}  <size=28><color=#A7ADC4>({_save.sigils} in all)</color></size>", Palette.Gold, 32);
                if (_o.readyToEvolve.Count > 0) Row(body, ref y, $"Ready to evolve: {string.Join(", ", _o.readyToEvolve.Select(g => g.name))}", Palette.Gold, 30);
                if (_o.forged != null) Row(body, ref y, $"Echo-forged: <color=#FFB43D>{_o.forged.name}</color>", Palette.Gold, 36);
                if (Resonance.Get(_o.duo?.duo) is Duo duo) Row(body, ref y, $"Duo half: <color=#F9A8D4>{_o.duo.name}</color>  <size=28><color=#A7ADC4>({duo.name})</color></size>", Palette.TextMain, 32);
                if (_o.loot.Count > 0)
                {
                    Row(body, ref y, "Loot  <size=24>· tap an item for details</size>", Palette.TextDim, 30);
                    var loot = _o.loot;
                    for (int i = 0; i < lootShown; i++)
                    {
                        var it = loot[i];
                        int index = i;
                        // The whole row opens the item's details; the badge at the right says so.
                        var row = Ui.Image(body, Art.Pixel, new Color(1, 1, 1, i % 2 == 0 ? 0.05f : 0.02f), "loot-row");
                        row.rectTransform.Strip(true, -y, 68);
                        row.Tappable(() => ItemDetail.Open(loot, index));
                        var tile = ItemTile.Make(row.transform, it, 64);
                        tile.rectTransform.At(0, 1, 0, -2, 64, 64);
                        tile.raycastTarget = false;
                        var t = Ui.Text(row.transform, $"<color={Gear.RarityColors[it.rarity]}>{it.name}</color>  <size=26><color=#A7ADC4>{Gear.SlotName(it.slot)} · {Gear.RarityNames[it.rarity]} · iLv {it.itemLevel}</color></size>", 32, Palette.TextMain, TextAnchor.MiddleLeft, true);
                        t.rectTransform.Fill(80, 0, 64, 0);
                        t.raycastTarget = false;
                        var hint = Ui.Image(row.transform, Icons.Get("line-item-details"), Palette.Gold, "details");
                        hint.preserveAspect = true;
                        hint.rectTransform.AtC(1, 0.5f, -28, 0, 46, 46);
                        hint.raycastTarget = false;
                        y += 74;
                    }
                    if (loot.Count > lootShown)
                    {
                        var more = Row(body, ref y, $"+{loot.Count - lootShown} more  <size=26><color=#F2C86B>· tap to see all {loot.Count}</color></size>", Palette.TextDim, 30);
                        more.Tappable(() => ItemList.Open(ItemArt.ByRarity(loot).ToList(), "Loot"));
                    }
                }
                if (_o.autoSalvaged > 0) Row(body, ref y, $"Auto-salvaged {_o.autoSalvaged} item{(_o.autoSalvaged > 1 ? "s" : "")} into {_o.autoGold:N0} gold", Palette.TextDim, 30);
                if (_o.overflow > 0) Row(body, ref y, $"Stash full: {_o.overflow} item{(_o.overflow > 1 ? "s" : "")} turned into {_o.overflowGold:N0} gold", Palette.Amber, 30);
                if (_o.districtCleared >= 0) Row(body, ref y, $"{GameData.Districts[_o.districtCleared].name} is safe again!", Palette.Gold, 38);
                if (_o.joined != null && _o.joined.Count > 0)
                {
                    string names = string.Join(" and ", _o.joined.Select(GameData.UnitName));
                    Row(body, ref y, $"{names} joined the Lantern House", Palette.Gold, 32);
                    Chrome.Toast($"{names} joined the Lantern House", Palette.Gold);
                }
                if (_o.tierUnlocked)
                {
                    Row(body, ref y, $"{Difficulties.Name(_o.tierOpened)} unlocked: stronger monsters, bigger rewards", Palette.Gold, 32);
                    Chrome.Toast($"{Difficulties.Name(_o.tierOpened)} difficulty unlocked. Pick it on the Kaelport map.");
                }
                if (_o.echoOffer != null) EchoOffer(body, ref y);
                if (_o.echoShards > 0)
                {
                    var ep = _save.EchoOf(_o.echoShardsFor);
                    string need = ep.tier >= EchoRank.MaxTier ? "max rank" : $"{ep.shards} / {EchoRank.CostToNext(ep.tier)}";
                    Row(body, ref y, $"+{_o.echoShards} {GameData.Monsters[_o.echoShardsFor].name} Echo shards  <size=28><color=#A7ADC4>({need})</color></size>", Palette.Gold, 34);
                }
            }
            else
            {
                Row(body, ref y, "Your team fell. Train hunters, upgrade skills or equip better gear, then try again.", Palette.TextMain, 34, 110);
            }

            var next = Ui.Rect(panel.transform, "buttons").Strip(false, 40, 120, 40);
            int nd = _district, nb = _breach; var nt = _o.tier;
            bool hasNext = won && TryNext(out nd, out nb, out nt);
            if (Tutorial.Active(_save))
            {
                // The guided Stage 1 has one way on: Continue to Kai's level up after a win, Retry after a loss.
                var one = won
                    ? Ui.Button(next, "Continue  ›", TutorialFlow.Go, Ui.Style.Primary, 40)
                    : Ui.Button(next, "Retry", () => App.I.Show(new BattleScreen(_district, _breach, _oaths)), Ui.Style.Primary, 40);
                one.GetComponent<RectTransform>().AtC(0.5f, 0.5f, 0, 0, 520, 120);
                if (TutorialFlow.AutoPlay) App.I.StartCoroutine(TutorialFlow.After(2.5f, () => { if (one) one.onClick.Invoke(); }));
                g.alpha = 0;
                App.I.StartCoroutine(Tween.Then(Tween.Wait(0.25f), () => App.I.StartCoroutine(Tween.Fade(g, 1, 0.3f, false))));
                return;
            }
            var map = Ui.Button(next, "Map", () => Leave(() => App.I.Show(new MapScreen(_district))), Ui.Style.Secondary, 40);
            map.GetComponent<RectTransform>().At(0, 0.5f, 0, 0, won ? 250 : 380, 120);
            OverlayBack.Set(shade.gameObject, () => { if (map) map.onClick.Invoke(); });
            if (won)
            {
                // Redo the same breach from here (Subarna, 2026-12-15), through the map's energy gate.
                var redo = Ui.Button(next, "Redo", () => { if (BreachSheet.EnoughForReplay(_save, _district, _breach, _o.tier)) Leave(() => App.I.Show(new BattleScreen(_district, _breach, _oaths, _o.tier))); }, Ui.Style.Secondary, 40);
                redo.GetComponent<RectTransform>().AtC(0.5f, 0.5f, -15, 0, 250, 120);
            }
            string ending = won && _o.districtCleared >= 0 ? Story.EndingId(_o.districtCleared) : null;
            if (ending != null && !Story.Seen(_save, ending))
            {
                int cleared = _o.districtCleared;
                var b = Ui.Button(next, "Continue  ›", () => { BindIfFirst(); App.I.Show(new CutsceneScreen(ending, () => new HomeScreen())); }, Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, won ? 300 : 420, 120);
            }
            else if (won && hasNext)
            {
                var b = Ui.Button(next, "Next breach", () =>
                {
                    if (!BreachSheet.EnoughForReplay(_save, nd, nb, nt)) return;
                    // A district's first breach on Normal plays its opening scene first, like the map.
                    if (nb == 0 && nt == Difficulty.Normal) { BindIfFirst(); CutsceneScreen.PlayOnce(Story.OpeningId(nd), () => new BattleScreen(nd, nb, _oaths)); }
                    else Leave(() => App.I.Show(new BattleScreen(nd, nb, _oaths, nt)));
                }, Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 300, 120);
            }
            else if (!won)
            {
                var b = Ui.Button(next, "Retry", () => { if (BreachSheet.EnoughForReplay(_save, _district, _breach, _o.tier)) App.I.Show(new BattleScreen(_district, _breach, _oaths, _o.tier)); }, Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 420, 120);
                var h = Ui.Button(panel.transform, "Strengthen hunters", () => App.I.Show(new RosterScreen()), Ui.Style.Ghost, 34);
                h.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 215, 600, 90);
            }
            else
            {
                var b = Ui.Button(next, "Hunters", () => Leave(() => App.I.Show(new RosterScreen())), Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 300, 120);
            }

            g.alpha = 0;
            App.I.StartCoroutine(Tween.Then(Tween.Wait(0.25f), () => App.I.StartCoroutine(Tween.Fade(g, 1, 0.3f, false))));
        }

        /// <summary>Where "Next breach" goes (2026-12-15: it used to stop at the district boundary):
        /// the next breach in this district, else the next district's first breach on this tier,
        /// else the next tier's first breach once that tier is unlocked.</summary>
        bool TryNext(out int d, out int b, out Difficulty t)
        {
            d = _district; b = _breach; t = _o.tier;
            if (_breach + 1 < GameData.BreachesPerDistrict && Progression.IsBreachOpen(_save, _district, _breach + 1, t)) { b = _breach + 1; return true; }
            if (_district + 1 < GameData.Districts.Length && Progression.IsBreachOpen(_save, _district + 1, 0, t)) { d = _district + 1; b = 0; return true; }
            if (t != Difficulty.Hard)
            {
                var nt = t == Difficulty.Normal ? Difficulty.Medium : Difficulty.Hard;
                if (Difficulties.Unlocked(_save, nt)) { d = 0; b = 0; t = nt; return true; }
            }
            return false;
        }

        static IEnumerator TitleIn(RectTransform t, RectTransform glow)
        {
            t.localScale = Vector3.one * 2.4f;
            yield return Tween.Value(0.35f, k => { if (t) t.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, k); }, Ease.OutBack);
            Fx.Shake(0.3f);
            while (glow)
            {
                glow.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(Time.unscaledTime * 3f));
                yield return null;
            }
        }

        // Loot rows shown: as many as fit under the title within the max panel
        // height, at least 1 when loot exists (a busy final clear with the tier unlock
        // row needs the room); the rest collapse to "+N more", which opens the full list.
        int LootShown(bool won)
        {
            if (!won || _o.loot.Count == 0) return 0;
            int shown = Mathf.Min(5, _o.loot.Count);
            while (shown > 1 && ContentHeight(won, shown) + 270 > 1460) shown--;
            return shown;
        }

        // Mirrors the Row heights in Open so the panel can be sized before building.
        float ContentHeight(bool won, int lootShown)
        {
            float y = 56; // district row (34+22)
            if (!won) return y + 110;
            if (_o.firstClear) y += 62;
            y += 58; // crystals/gold/XP
            if (_o.dailyQuestCrystals > 0) y += 56;
            if (_o.kaiLevelsGained > 0) y += 58;
            if (_o.rankAfter != _o.rankBefore) y += 68;
            if (_o.leveledUp.Count > 0) y += 54;
            if (_o.stones > 0) y += 54;
            if (_o.sigils > 0) y += 54;
            if (_o.readyToEvolve.Count > 0) y += 52;
            if (_o.forged != null) y += 58;
            if (_o.cores != null && _o.cores.Sum() > 0) y += 54;
            if (Resonance.Get(_o.duo?.duo) != null) y += 54;
            if (_o.loot.Count > 0)
            {
                y += 52 + lootShown * 74;
                if (_o.loot.Count > lootShown) y += 52;
            }
            if (_o.autoSalvaged > 0) y += 52;
            if (_o.overflow > 0) y += 52;
            if (_o.districtCleared >= 0) y += 60;
            if (_o.joined != null && _o.joined.Count > 0) y += 54;
            if (_o.tierUnlocked) y += 60;
            if (_o.echoOffer != null) y += 190;
            if (_o.echoShards > 0) y += 56;
            return y;
        }

        static Text Row(RectTransform body, ref float y, string text, Color color, int size, float height = 0)
        {
            float h = height > 0 ? height : size + 22;
            var t = Ui.Text(body, text, size, color, TextAnchor.MiddleLeft, true);
            t.rectTransform.Strip(true, -y, h);
            y += h;
            return t;
        }

        /// <summary>The first bind for a boss always works and the ending says Kai bound it, so leaving the result
        /// screen without pressing Bind binds it anyway (story fixes, pick 2). Later tries are left to the player.</summary>
        /// <returns>True when it bound the Echo just now.</returns>
        bool BindIfFirst()
        {
            if (_o.echoOffer == null || _save.EchoOf(_o.echoOffer) != null || !Progression.FirstBindTry(_save, _o.echoOffer)) return false;
            bool ok = false;
            return Chrome.Try(() => ok = Progression.BindEcho(_save, _district, new Rng(System.DateTime.Now.Ticks & 0x7fffffff))) && ok;
        }

        /// <summary>Binds a first Echo if needed, opens the next screen, then tells the player, so the toast
        /// lands on the new screen (App.Show clears the old one, toasts included).</summary>
        void Leave(System.Action show)
        {
            bool bound = BindIfFirst();
            show();
            if (bound) Chrome.Toast($"{GameData.Districts[_district].bossName}'s echo joined your hunters", Palette.Gold);
        }

        void EchoOffer(RectTransform body, ref float y)
        {
            var d = GameData.Districts[_district];
            y += 10;
            var box = Ui.Panel(body, new Color(0.25f, 0.1f, 0.08f, 0.8f), "echo");
            box.rectTransform.Strip(true, -y, 170);
            var pic = Ui.Image(box.transform, Art.MonsterRound(d.bossMonsterId, true), Color.white, "pic");
            pic.rectTransform.At(0, 0.5f, 16, 0, 140, 140);
            pic.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(box.transform, d.bossMonsterId);
            if (tb) tb.rectTransform.AtC(0, 0.5f, 135, -49, 46, 46);
            var t = Ui.Text(box.transform, $"The {d.bossName}'s echo lingers. Bind it to fight at your side.", 28, Palette.TextMain, TextAnchor.MiddleLeft);
            t.rectTransform.Fill(176, 70, 20, 10);
            Button bind = null;
            string bindLabel = Progression.FirstBindTry(_save, d.bossMonsterId) ? "Bind" : $"Bind ({Breach.EchoBindChance:P0})";
            bind = Ui.Button(box.transform, bindLabel, () =>
            {
                bool ok = false;
                if (!Chrome.Try(() => ok = Progression.BindEcho(_save, _district, new Rng(System.DateTime.Now.Ticks & 0x7fffffff)))) return;
                bind.SetEnabled(false);
                if (ok)
                {
                    bind.SetLabel("Bound!");
                    Sfx.Play(Sfx.RevealBig, 0.9f);
                    Chrome.Toast($"{d.bossName}'s echo joined your hunters", Palette.Gold);
                    App.I.StartCoroutine(Tween.Punch(pic.transform, 0.3f, 0.4f));
                }
                else
                {
                    bind.SetLabel("It escaped");
                    Sfx.Play(Sfx.Defeat, 0.5f, 1.4f);
                    Chrome.Toast("The echo slipped away. Beat the boss again to retry.");
                }
            }, Ui.Style.Primary, 30);
            bind.GetComponent<RectTransform>().At(1, 0, -16, 12, 280, 64);
            y += 180;
        }
    }
}

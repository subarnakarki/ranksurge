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
            var shade = Ui.Image(_root, Art.Pixel, new Color(0, 0, 0, 0.0f), "result");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            var g = shade.gameObject.AddComponent<CanvasGroup>();
            App.I.StartCoroutine(Tween.Value(0.4f, k => { if (shade) shade.color = new Color(0, 0, 0, 0.72f * k); }, Ease.OutQuad));

            bool won = _o.won;
            var color = won ? Palette.SurgeGold : Palette.HpEnemy;
            var glow = Ui.Image(shade.transform, Art.Glow, color.WithA(0.55f), "glow");
            glow.rectTransform.AtC(0.5f, 1, 0, -380, 1300, 700);
            var title = Ui.Text(shade.transform, won ? "VICTORY" : "DEFEAT", 130, won ? Palette.SurgeCore : Palette.Parchment, TextAnchor.MiddleCenter, true)
                .Outlined(color, 4).Shadowed(6, 0.8f);
            title.rectTransform.AtC(0.5f, 1, 0, -380, 1000, 180);
            App.I.StartCoroutine(TitleIn(title.rectTransform, glow.rectTransform));

            var panel = Ui.Panel(shade.transform, Palette.PanelDark, "panel");
            panel.rectTransform.AtC(0.5f, 0.5f, 0, -80, 940, 980);
            var frame = Ui.Image(panel.transform, Art.RoundedOutline, color.WithA(0.5f), "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);
            var body = Ui.Rect(panel.transform, "body").Fill(50, 220, 50, 40);

            float y = 0;
            Row(body, ref y, $"{GameData.Districts[_district].name}  {_district + 1}-{_breach + 1}", Palette.TextDim, 34);
            if (won)
            {
                if (_o.firstClear) Row(body, ref y, "First clear!", Palette.SurgeGold, 40);
                Row(body, ref y, $"<color=#7DD3FC>◆</color> {_o.crystals} crystals    <color=#F5B83D>●</color> {_o.gold:N0} gold    {_o.xp} XP", Palette.Parchment, 36);
                if (_o.dailyQuestCrystals > 0) Row(body, ref y, $"Daily quest done: +{_o.dailyQuestCrystals} crystals", Palette.Hex("#7DD3FC"), 34);
                if (_o.kaiLevelsGained > 0) Row(body, ref y, $"Kai reached level {_save.kai.level}  (+{_o.statPointsGained} stat points)", Palette.SurgeCore, 36);
                if (_o.rankAfter != _o.rankBefore) Row(body, ref y, $"RANK UP: {_o.rankBefore} → {_o.rankAfter}", Palette.Rank(_o.rankAfter), 46);
                if (_o.leveledUp.Count > 0) Row(body, ref y, "Level up: " + string.Join(", ", _o.leveledUp.Select(GameData.UnitName)), Palette.Heal, 32);
                if (_o.cores != null && _o.cores.Sum() > 0)
                    Row(body, ref y, "+" + string.Join("  +", Infusion.Kinds.Where(a => _o.cores[(int)a] > 0)
                        .Select(a => $"{_o.cores[(int)a]} <color={Affinities.Hex(a)}>{a}</color> core{(_o.cores[(int)a] > 1 ? "s" : "")}")), Palette.Parchment, 32);
                if (_o.stones > 0) Row(body, ref y, $"+{_o.stones} Evolve stone{(_o.stones > 1 ? "s" : "")}  <size=28><color=#B9B2A6>({_save.evolveStones} in all)</color></size>", Palette.SurgeGold, 32);
                if (_o.readyToEvolve.Count > 0) Row(body, ref y, $"Ready to evolve: {string.Join(", ", _o.readyToEvolve.Select(g => g.name))}", Palette.SurgeGold, 30);
                if (_o.forged != null) Row(body, ref y, $"Echo-forged: <color=#FFB43D>{_o.forged.name}</color>", Palette.SurgeGold, 36);
                if (Resonance.Get(_o.duo?.duo) is Duo duo) Row(body, ref y, $"Duo half: <color=#F9A8D4>{_o.duo.name}</color>  <size=28><color=#B9B2A6>({duo.name})</color></size>", Palette.Parchment, 32);
                if (_o.loot.Count > 0)
                {
                    // Show as much loot as fits above the rows below it and the buttons; the rest is in the stash.
                    float below = (_o.districtCleared >= 0 ? 60 : 0) + (_o.echoOffer != null ? 190 : 0) + (_o.echoShards > 0 ? 56 : 0);
                    int fit = Mathf.Clamp((int)((BodyRoom - y - 52 - below) / 74), 1, 5);
                    Row(body, ref y, _o.loot.Count > fit ? $"Loot  <size=26>(+{_o.loot.Count - fit} more in your stash)</size>" : "Loot", Palette.TextDim, 30);
                    foreach (var it in _o.loot.Take(fit))
                    {
                        var tile = ItemTile.Make(body, it, 64);
                        tile.rectTransform.At(0, 1, 0, -y - 2, 64, 64);
                        var t = Ui.Text(body, $"<color={Gear.RarityColors[it.rarity]}>{it.name}</color>  <size=26><color=#B9B2A6>{Gear.SlotName(it.slot)} · {Gear.RarityNames[it.rarity]} · iLv {it.itemLevel}</color></size>", 32, Palette.Parchment, TextAnchor.MiddleLeft, true);
                        t.rectTransform.Strip(true, -y, 68); t.rectTransform.offsetMin = new Vector2(80, t.rectTransform.offsetMin.y);
                        y += 74;
                    }
                }
                if (_o.districtCleared >= 0) Row(body, ref y, $"{GameData.Districts[_o.districtCleared].name} is safe again!", Palette.SurgeGold, 38);
                if (_o.echoOffer != null) EchoOffer(body, ref y);
                if (_o.echoShards > 0)
                {
                    var ep = _save.EchoOf(_o.echoShardsFor);
                    string need = ep.tier >= EchoRank.MaxTier ? "max rank" : $"{ep.shards} / {EchoRank.CostToNext(ep.tier)}";
                    Row(body, ref y, $"+{_o.echoShards} {GameData.Monsters[_o.echoShardsFor].name} Echo shards  <size=28><color=#B9B2A6>({need})</color></size>", Palette.SurgeGold, 34);
                }
            }
            else
            {
                Row(body, ref y, "Your team fell. Train hunters, upgrade skills or equip better gear, then try again.", Palette.Parchment, 34, 110);
            }

            var next = Ui.Rect(panel.transform, "buttons").Strip(false, 40, 120, 40);
            bool hasNext = won && _breach + 1 < GameData.BreachesPerDistrict && Progression.IsBreachOpen(_save, _district, _breach + 1);
            var map = Ui.Button(next, "Map", () => App.I.Show(new MapScreen(_district)), Ui.Style.Secondary, 40);
            map.GetComponent<RectTransform>().At(0, 0.5f, 0, 0, 380, 120);
            string ending = won && _o.districtCleared >= 0 ? Story.EndingId(_o.districtCleared) : null;
            if (ending != null && !Story.Seen(_save, ending))
            {
                int cleared = _o.districtCleared;
                var b = Ui.Button(next, "Continue  ›", () => App.I.Show(new CutsceneScreen(ending, () => new HomeScreen())), Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 420, 120);
            }
            else if (won && hasNext)
            {
                var b = Ui.Button(next, "Next breach", () => App.I.Show(new BattleScreen(_district, _breach + 1, _oaths)), Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 420, 120);
            }
            else if (!won)
            {
                var b = Ui.Button(next, "Retry", () => App.I.Show(new BattleScreen(_district, _breach, _oaths)), Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 420, 120);
                var h = Ui.Button(panel.transform, "Strengthen hunters", () => App.I.Show(new RosterScreen()), Ui.Style.Ghost, 34);
                h.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 200, 600, 90);
            }
            else
            {
                var b = Ui.Button(next, "Hunters", () => App.I.Show(new RosterScreen()), Ui.Style.Primary, 40);
                b.GetComponent<RectTransform>().At(1, 0.5f, 0, 0, 420, 120);
            }

            g.alpha = 0;
            App.I.StartCoroutine(Tween.Then(Tween.Wait(0.25f), () => App.I.StartCoroutine(Tween.Fade(g, 1, 0.3f, false))));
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

        /// <summary>Height of the reward body above the button strip (panel 980, body from 220, buttons from 820).</summary>
        const float BodyRoom = 600;

        static void Row(RectTransform body, ref float y, string text, Color color, int size, float height = 0)
        {
            float h = height > 0 ? height : size + 22;
            var t = Ui.Text(body, text, size, color, TextAnchor.MiddleLeft, true);
            t.rectTransform.Strip(true, -y, h);
            y += h;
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
            var t = Ui.Text(box.transform, $"The {d.bossName}'s echo lingers. Bind it to fight at your side.", 28, Palette.Parchment, TextAnchor.MiddleLeft);
            t.rectTransform.Fill(176, 70, 20, 10);
            Button bind = null;
            bind = Ui.Button(box.transform, $"Bind ({Breach.EchoBindChance:P0})", () =>
            {
                bool ok = false;
                if (!Chrome.Try(() => ok = Progression.BindEcho(_save, _district, new Rng(System.DateTime.Now.Ticks & 0x7fffffff)))) return;
                bind.SetEnabled(false);
                if (ok)
                {
                    bind.SetLabel("Bound!");
                    Sfx.Play(Sfx.RevealBig, 0.9f);
                    Chrome.Toast($"{d.bossName}'s echo joined your hunters", Palette.SurgeGold);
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

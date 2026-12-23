using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The tutorial's team step: the four team slots, then one button at a time. First "Auto-equip best" puts the best
    /// hunter from the free pull on the team and gears everyone; then "Fight Old Market 1" starts Stage 1.
    /// </summary>
    public sealed class TeamUpScreen : GameScreen
    {
        protected override void Build()
        {
            Chrome.WorldBackdrop(World, Art.MenuBackdrop(Save), 0, 0.55f);
            var title = Ui.Text(Root, "Your team", 64, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            title.rectTransform.Strip(true, -140, 90, 30);
            var power = Ui.Text(Root, $"Team power  {Progression.TeamPower(Save):N0}", 34, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            power.rectTransform.Strip(true, -230, 50, 30);

            string best = Tutorial.BestNewHunter(Save);
            var slots = Ui.Rect(Root, "slots");
            slots.AtC(0.5f, 0.5f, 0, 160, 1020, 520);
            for (int i = 0; i < 4; i++)
            {
                string key = i < Save.team.Count ? Save.team[i] : "";
                Slot(slots, i, key, key == best && !string.IsNullOrEmpty(key));
            }

            bool equip = Tutorial.Step(Save) == TutorialStep.TeamUp;
            var btn = equip
                ? Ui.Button(Root, "Auto-equip best", AutoEquip, Ui.Style.Primary, 44)
                : Ui.Button(Root, "Fight Old Market 1", () => App.Show(new BattleScreen(0, 0)), Ui.Style.Primary, 44);
            var brt = btn.GetComponent<RectTransform>();
            brt.AtC(0.5f, 0, 0, 380, 680, 140);
            TutorialFlow.IconLeft(btn, equip ? Icons.System("auto-equip") : Icons.System("breach"), 80);

            string name = best != null ? GameData.UnitName(best) : "our new hunter";
            string line = equip
                ? $"{name} is the strongest from the rift. Tap Auto-equip best to bring them in."
                : "Geared up. Old Market 1 is still open. Let's clear it.";
            TutorialPrompt.Show("kai", line, brt, AutoPlayTap(btn), top: true);
        }

        /// <summary>AutoPlay presses the one button once the prompt closes.</summary>
        static System.Action AutoPlayTap(Button b) => () => { if (TutorialFlow.AutoPlay && b) b.onClick.Invoke(); };

        void AutoEquip()
        {
            var best = Tutorial.BestNewHunter(Save);
            bool wasOn = best != null && Save.team.Contains(best);
            var placed = Tutorial.TeamUp(Save, TutorialFlow.Now);
            App.Persist();
            Sfx.Play(Sfx.Reveal, 0.6f);
            App.Show(new TeamUpScreen());
            // After Show, which clears the old screen and its toasts.
            if (placed != null && !wasOn) Chrome.Toast($"{GameData.UnitName(placed)} joined the team", Palette.SurgeCore);
        }

        void Slot(RectTransform parent, int i, string key, bool highlight)
        {
            const float w = 240, h = 420;
            var card = Ui.Panel(parent, Palette.NavyDeep.WithA(0.7f), "slot" + i);
            card.rectTransform.AtC(0.5f, 0.5f, (i - 1.5f) * (w + 20), 0, w, h);
            if (highlight)
            {
                var halo = Ui.Image(card.transform, Art.Glow, Palette.Gold.WithA(0.55f), "halo");
                halo.rectTransform.Fill(-40, -40, -40, -40);
                halo.raycastTarget = false;
                halo.transform.SetAsFirstSibling();
            }
            if (string.IsNullOrEmpty(key))
            {
                var empty = Ui.Text(card.transform, "Empty", 32, Palette.TextDim, TextAnchor.MiddleCenter, true);
                empty.rectTransform.Fill();
                return;
            }
            var face = Ui.Image(card.transform, Art.HeroRound(key), Color.white, "face");
            face.rectTransform.AtC(0.5f, 1, 0, -120, 200, 200);
            face.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(card.transform, key);
            if (tb) tb.rectTransform.AtC(0.5f, 1, 71, -191, 56, 56);
            string rank = key == "kai" ? GameData.RankOf(Save.kai.level) : (GameData.Hunters.TryGetValue(key, out var hd) && hd.rank.HasValue ? hd.rank.Value.ToString() : "");
            var name = Ui.Text(card.transform, GameData.UnitName(key), 28, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            name.rectTransform.AtC(0.5f, 1, 0, -250, w - 10, 44);
            var r = Ui.Text(card.transform, rank, 44, Palette.Rank(rank), TextAnchor.MiddleCenter, true).Shadowed();
            r.rectTransform.AtC(0.5f, 1, 0, -305, w, 56);
            var p = Ui.Text(card.transform, $"Power {Progression.Power(Save, key):N0}", 24, Palette.TextDim, TextAnchor.MiddleCenter, true);
            p.rectTransform.AtC(0.5f, 1, 0, -360, w, 36);
        }
    }

    /// <summary>
    /// Kai's rank-up: Surge Sigils and gold lift him to the next license rank at once (E to D in the tutorial).
    /// The tutorial grants the materials on the way in, so the one button always works there.
    /// </summary>
    public sealed class RankUpScreen : GameScreen
    {
        Image _face;
        Text _rank;

        protected override void Build()
        {
            // Normally granted with the Stage 1 win; granting here too covers a save from before that (no-op otherwise).
            if (Tutorial.Step(Save) == TutorialStep.RankUp && Tutorial.GrantRankUp(Save, TutorialFlow.Pacing)) App.Persist();

            Chrome.WorldBackdrop(World, Art.MenuBackdrop(Save), 0, 0.55f);
            var title = Ui.Text(Root, "Rank up", 64, Palette.GoldLight, TextAnchor.MiddleCenter, true).Shadowed();
            title.rectTransform.Strip(true, -140, 90, 30);
            var icon = Ui.Image(Root, Icons.System("rank-up"), Color.white, "icon");
            icon.rectTransform.AtC(0.5f, 1, -260, -185, 80, 80);
            icon.preserveAspect = true;

            var glow = Ui.Image(Root, Art.Glow, Palette.Gold.WithA(0.5f), "glow");
            glow.rectTransform.AtC(0.5f, 0.5f, 0, 300, 700, 700);
            glow.raycastTarget = false;
            _face = Ui.Image(Root, Art.HeroRound("kai"), Color.white, "kai");
            _face.rectTransform.AtC(0.5f, 0.5f, 0, 300, 460, 460);
            _face.preserveAspect = true;
            var tb = Icons.TypeBadgeFor(_face.transform, "kai");
            if (tb) tb.rectTransform.AtC(0.5f, 0.5f, 163, -163, 104, 104);

            string now = GameData.RankOf(Save.kai.level);
            int nextLevel = Progression.KaiNextRankLevel(Save);
            string next = nextLevel > 0 ? GameData.RankOf(nextLevel) : now;
            _rank = Ui.Text(Root, nextLevel > 0 ? $"<color=#{Hex(now)}>{now}</color>  ›  <color=#{Hex(next)}>{next}</color>" : now, 96, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed(6);
            _rank.rectTransform.AtC(0.5f, 0.5f, 0, -20, 900, 130);
            var lv = Ui.Text(Root, nextLevel > 0 ? $"Kai  Lv {Save.kai.level}  ›  Lv {nextLevel}" : "Kai is at the top rank", 36, Palette.TextMain, TextAnchor.MiddleCenter, true).Shadowed();
            lv.rectTransform.AtC(0.5f, 0.5f, 0, -110, 900, 56);

            var cost = Progression.KaiRankUpCost(Save);
            var costRow = Ui.Rect(Root, "cost");
            costRow.AtC(0.5f, 0.5f, 0, -210, 900, 80);
            Cost(costRow, -200, Icons.Currency("sigil"), $"{Save.sigils}/{cost.sigils} Surge Sigil", Save.sigils >= cost.sigils);
            Cost(costRow, 220, Icons.Currency("gold"), $"{Save.gold:N0}/{cost.gold:N0} gold", Save.gold >= cost.gold);

            var btn = Ui.Button(Root, "Rank up Kai", RankUp, Ui.Style.Primary, 44);
            var brt = btn.GetComponent<RectTransform>();
            brt.AtC(0.5f, 0, 0, 380, 620, 140);
            TutorialFlow.IconLeft(btn, Icons.System("rank-up"), 80);
            bool guided = Tutorial.Step(Save) == TutorialStep.RankUp;
            btn.SetEnabled(guided || Progression.KaiRankUpBlock(Save) == null, Progression.KaiRankUpBlock(Save));

            if (guided)
                TutorialPrompt.Show("kai", "Stage 1 paid out a Surge Sigil. That's enough to make D rank. Tap Rank up Kai.", brt,
                    () => { if (TutorialFlow.AutoPlay && btn) btn.onClick.Invoke(); }, top: true);
        }

        static string Hex(string rank) => ColorUtility.ToHtmlStringRGB(Palette.Rank(rank));

        static void Cost(RectTransform row, float x, Sprite icon, string text, bool enough)
        {
            var img = Ui.Image(row, icon, Color.white, "icon");
            img.rectTransform.AtC(0.5f, 0.5f, x - 150, 0, 64, 64);
            img.preserveAspect = true;
            var t = Ui.Text(row, text, 32, enough ? Palette.TextMain : Palette.Bad, TextAnchor.MiddleLeft, true).Shadowed();
            t.rectTransform.AtC(0.5f, 0.5f, x + 40, 0, 320, 64);
        }

        public override void Back() => App.Show(new HomeScreen());

        void RankUp()
        {
            bool guided = Tutorial.Step(Save) == TutorialStep.RankUp;
            int gained = 0;
            if (!Chrome.Try(() => gained = guided ? Tutorial.RankUpKai(Save, TutorialFlow.Pacing, TutorialFlow.Now) : Progression.KaiRankUp(Save))) return;
            App.Persist();
            string rank = GameData.RankOf(Save.kai.level);
            Sfx.Play(Sfx.RevealBig, 0.9f);
            Fx.Shake(0.4f);
            App.StartCoroutine(PostFx.Pulse(1.2f, 0.6f));
            if (_face) _face.sprite = Art.HeroRound("kai");
            if (_rank) _rank.text = $"<color=#{Hex(rank)}>{rank}</color>";
            Chrome.Toast($"Kai is now {rank} rank (+{gained} levels)", Palette.SurgeCore);
            if (guided)
                TutorialPrompt.Show("kai", $"{rank} rank. Now the Old Market has a boss, and I want it.", null, TutorialFlow.Go);
            else App.Show(new RankUpScreen());
        }
    }
}

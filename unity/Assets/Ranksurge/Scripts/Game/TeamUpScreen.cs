using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The tutorial's team step: the four team slots, then one button at a time. First "Bring in the best" puts the best
    /// hunter from the free pull on the team and gears everyone; then "Start fight" starts Stage 1.
    /// </summary>
    public sealed class TeamUpScreen : GameScreen
    {
        protected override void Build()
        {
            Chrome.WorldBackdrop(World, Art.MenuBackdrop(Save), 0, 0.55f);
            Rift.Title(Root, "Your team", $"Team power {Progression.TeamPower(Save):N0}");
            string best = Tutorial.BestNewHunter(Save);
            for (int i = 0; i < Progression.TeamSize; i++)
            {
                string key = i < Save.team.Count ? Save.team[i] : "";
                Slot(i, key, key == best && !string.IsNullOrEmpty(key));
            }

            bool equip = Tutorial.Step(Save) == TutorialStep.TeamUp;
            var btn = Rift.Main(Root, equip ? "Bring in the best" : "Start fight", equip ? AutoEquip : (System.Action)(() => App.Show(new BattleScreen(0, 0))),
                equip ? "And put their gear on" : Arena.StageName(0, 0));
            btn.Rt().AtC(0.5f, 0, 0, 230, 800, 170);

            string name = best != null ? GameData.UnitName(best) : "Our new hunter";
            string line = equip
                ? $"{name} is the strongest one you recruited. Tap the button to bring them in."
                : $"Everyone has gear on. {Arena.StageName(0, 0)} is still open. Let's clear it.";
            TutorialPrompt.Show("kai", line, btn.Rt(), AutoPlayTap(btn), top: true, hint: equip ? "Tap Bring in the best" : "Tap Start fight");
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
            if (placed != null && !wasOn) Chrome.Toast($"{GameData.UnitName(placed)} joined the team", Rift.Good);
        }

        /// <summary>One of the four places: picture, name, rank and power. The new hunter's is yellow and says so.</summary>
        void Slot(int i, string key, bool isNew)
        {
            const float gap = 16, w = (1016 - 3 * gap) / 4, h = 520, face = 320;
            var card = Rift.Panel(Root, Rift.Box, "slot" + i);
            card.rectTransform.AtC(0.5f, 0.5f, (i - 1.5f) * (w + gap), 40, w, h);
            if (string.IsNullOrEmpty(key))
            {
                Rift.Words(card.transform, "Empty", 40, Rift.Dim, TextAnchor.MiddleCenter, true).rectTransform.Fill();
                return;
            }
            Rift.Portrait(card.transform, key, w, face);
            var tb = Icons.TypeBadgeFor(card.transform, key);
            if (tb) tb.rectTransform.At(1, 1, -8, -(face - 72), 64, 64);
            string rank = key == "kai" ? GameData.KaiRank(Save.cleared) : (GameData.Hunters.TryGetValue(key, out var hd) && hd.rank.HasValue ? hd.rank.Value.ToString() : "");
            Rift.Head(card.transform, Rift.First(key), 60, Rift.Text, TextAnchor.MiddleCenter).Fits(40).rectTransform.Strip(true, -face - 10, 72, 8);
            Rift.Words(card.transform, $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Rank(rank))}>{rank} rank</color>", 38, Rift.Text, TextAnchor.MiddleCenter, true).rectTransform.Strip(true, -face - 84, 50, 4);
            Rift.Words(card.transform, $"Power {Progression.Power(Save, key):N0}", 34, Rift.Dim, TextAnchor.MiddleCenter).Fits().rectTransform.Strip(true, -face - 136, 48, 4);
            if (!isNew) return;
            Rift.Outline(card.transform, Rift.Ask, 6);
            var tag = Rift.Panel(card.transform, Rift.Ask, "new", 0.5f);
            tag.rectTransform.At(0, 1, 0, 0, 104, 58);
            Rift.Words(tag.transform, "New", 38, Rift.Ink, TextAnchor.MiddleCenter, true).rectTransform.Fill();
        }
    }

    /// <summary>
    /// Kai's level boost: Surge Sigils and gold lift him several levels at once (1 to 10 in the tutorial). His rank stays
    /// where the story has it: only a boss's fall raises that (GameData.KaiRank).
    /// The tutorial grants the materials on the way in, so the one button always works there.
    /// </summary>
    public sealed class RankUpScreen : GameScreen
    {
        Text _level;

        protected override void Build()
        {
            // Normally granted with the Stage 1 win; granting here too covers a save from before that (no-op otherwise).
            if (Tutorial.Step(Save) == TutorialStep.RankUp && Tutorial.GrantRankUp(Save, TutorialFlow.Pacing)) App.Persist();

            Chrome.WorldBackdrop(World, Art.MenuBackdrop(Save), 0, 0.55f);
            string rank = GameData.KaiRank(Save.cleared);
            Rift.Title(Root, "Make Kai stronger", $"{rank} rank, power {Progression.Power(Save, "kai"):N0}");
            var pic = Rift.Panel(Root, Rift.Box, "kai");
            pic.rectTransform.AtC(0.5f, 0.5f, 0, 160, 640, 450); // clear of the line Kai says above it, on a short phone too
            Rift.Portrait(pic.transform, "kai", 640, 450);
            var tb = Icons.TypeBadgeFor(pic.transform, "kai");
            if (tb) tb.rectTransform.At(1, 0, -14, 14, 104, 104);

            int nextLevel = Progression.KaiNextBoostLevel(Save);
            _level = Rift.Head(Root, nextLevel > 0 ? $"Level {Save.kai.level} to <color=#7EE0B5>{nextLevel}</color>" : $"Level {Save.kai.level}", 132, Rift.Text, TextAnchor.MiddleCenter).Shadowed(6);
            _level.rectTransform.AtC(0.5f, 0.5f, 0, -166, 960, 160);

            var cost = Progression.KaiBoostCost(Save);
            Cost(-250, "sigil", $"{Save.sigils} of {cost.sigils}", "Surge Sigil", Save.sigils >= cost.sigils);
            Cost(250, "gold", $"{Chrome.Short(Save.gold)} of {Chrome.Short(cost.gold)}", "Gold", Save.gold >= cost.gold);

            var btn = Rift.Main(Root, "Level up Kai", LevelUp);
            var brt = btn.Rt();
            brt.AtC(0.5f, 0, 0, 230, 800, 170);
            bool guided = Tutorial.Step(Save) == TutorialStep.RankUp;
            btn.SetEnabled(guided || Progression.KaiBoostBlock(Save) == null, Progression.KaiBoostBlock(Save));

            if (guided)
                TutorialPrompt.Show("kai", "The first breach paid out a Surge Sigil. That's enough to get a lot stronger. Tap Level up Kai.", brt,
                    () => { if (TutorialFlow.AutoPlay && btn) btn.onClick.Invoke(); }, top: true, hint: "Tap Level up Kai");
        }

        /// <summary>What it takes and what you have. Red words when it is not enough.</summary>
        void Cost(float x, string kind, string amount, string name, bool enough)
        {
            var box = Rift.Panel(Root, Rift.Box, "cost:" + kind);
            box.rectTransform.AtC(0.5f, 0.5f, x, -330, 484, 136);
            Rift.Coin(box.transform, kind).rectTransform.At(0, 0.5f, 20, 0, 92, 92);
            Rift.Words(box.transform, amount, 44, enough ? Rift.Text : Rift.Bad, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, 132, -16, 336, 56);
            Rift.Words(box.transform, enough ? name : name + ", not enough", 36, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 132, -70, 336, 50);
        }

        public override void Back() => App.Show(new HomeScreen());

        void LevelUp()
        {
            bool guided = Tutorial.Step(Save) == TutorialStep.RankUp;
            int gained = 0;
            if (!Chrome.Try(() => gained = guided ? Tutorial.RankUpKai(Save, TutorialFlow.Pacing, TutorialFlow.Now) : Progression.KaiBoost(Save))) return;
            App.Persist();
            Sfx.Play(Sfx.RevealBig, 0.9f);
            Haptics.Play(Buzz.Medium);
            Fx.Shake(0.4f);
            App.StartCoroutine(PostFx.Pulse(1.2f, 0.6f));
            if (_level) _level.text = $"Level {Save.kai.level}";
            Chrome.Toast($"Kai is now level {Save.kai.level} (+{gained} levels)", Rift.Good);
            if (guided)
                TutorialPrompt.Show("kai", "Still E rank on paper. The Old Market has a boss, and I want it.", null, TutorialFlow.Go);
            else App.Show(new RankUpScreen());
        }
    }
}

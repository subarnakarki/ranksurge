using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>One loot screen for a chain of repeat runs: wins, everything earned added up, and the gear that dropped.</summary>
    public static class RepeatResult
    {
        const int MaxTiles = 10;
        const float Width = 984;

        public static void Open(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, RepeatOutcome r,
            Difficulty tier = Difficulty.Normal)
        {
            var shade = Popup.Shade(root, Rift.Ink.WithA(0.9f), "repeat-result");
            void Close() { if (shade) Object.Destroy(shade.gameObject); }

            bool any = r.wins > 0;
            var panel = Rift.Panel(shade.transform, Rift.Box, "panel");
            // Its width first: words measured in a panel that has none yet wrap at every letter, and made it many screens tall.
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, Width, 1000);
            Rift.Head(panel.transform, BattleReport.RepeatLine(r), 112, any ? Rift.Ask : Rift.Text, TextAnchor.MiddleLeft).Fits(70).rectTransform.Strip(true, -26, 128, 44);
            string place = $"{Arena.StageName(d, b)}{(tier == Difficulty.Normal ? "" : ", " + Difficulties.Name(tier))}";
            Rift.Words(panel.transform, r.stoppedByLoss ? $"{place}. The loss ended the {times} repeats early" : place, 40, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.Strip(true, -152, 56, 46);
            float mx = 46;
            void Got(string kind, string amount)
            {
                var m = Rift.Money(panel.transform, kind, amount, 46, Rift.Text).Put(0, 1, mx, -226);
                mx += m.sizeDelta.x + 32;
            }
            if (r.crystals > 0) Got("crystals", r.crystals.ToString());
            Got("gold", Chrome.Short(r.gold));
            Got("xp", Chrome.Short(r.xp));
            if (r.energySpent > 0) Got("energy", "−" + r.energySpent);

            var lines = new List<string>();
            if (r.kaiLevelsGained > 0) lines.Add($"Kai +{r.kaiLevelsGained} levels, {r.statPointsGained} stat points to spend");
            if (r.leveledUp.Count > 0) lines.Add("Leveled up: " + string.Join(", ", r.leveledUp.Select(GameData.UnitName)));
            if (r.stones > 0) lines.Add($"Evolve stones +{r.stones}");
            var cores = Infusion.Kinds.Where(a => r.cores[(int)a] > 0).Select(a => $"<color={Affinities.Hex(a)}>{a} +{r.cores[(int)a]}</color>").ToList();
            if (cores.Count > 0) lines.Add("Cores: " + string.Join("  ", cores));
            if (r.echoShards > 0) lines.Add($"Echo shards +{r.echoShards} for {GameData.UnitName("echo:" + r.echoShardsFor)}");
            if (r.dailyQuestCrystals > 0) lines.Add($"Daily quest done: +{r.dailyQuestCrystals} crystals");
            if (r.autoSalvaged > 0) lines.Add($"Sold {r.autoSalvaged} drop{(r.autoSalvaged > 1 ? "s" : "")} by your rule for {r.autoGold:N0} gold");
            if (r.overflow > 0) lines.Add($"<color=#FFCF6B>Stash full: {r.overflow} item{(r.overflow > 1 ? "s" : "")} turned into {r.overflowGold:N0} gold</color>");
            const float w = 166, h = 224, gap = 16;
            var all = ItemArt.ByRarity(r.loot).ToList();
            var shown = all.Take(MaxTiles).ToList();
            float top = 316, gear = 74 + (shown.Count + 4) / 5 * (h + gap) + (all.Count > MaxTiles ? 124 : 0);
            const float buttons = 386;
            if (lines.Count > 0)
            {
                var summary = Rift.Words(panel.transform, string.Join("\n", lines), 38, Rift.Text);
                summary.rectTransform.Strip(true, -top, 100, 46);
                // The gear and the buttons always stay on the screen: a summary too long for the rest shrinks to it.
                float room = shade.rectTransform.rect.height - 40 - top - 24 - gear - buttons, tall = Mathf.Min(summary.preferredHeight, Mathf.Max(100, room));
                if (tall < summary.preferredHeight) summary.Fits(20);
                summary.rectTransform.Strip(true, -top, tall, 46);
                top += tall + 24;
            }
            Rift.Words(panel.transform, r.loot.Count == 0 ? "No gear dropped" : $"{r.loot.Count} gear. Tap one to look at it", 40, Rift.Text, TextAnchor.MiddleLeft, true).rectTransform.Strip(true, -top, 56, 46);
            for (int i = 0; i < shown.Count; i++)
            {
                int nth = i;
                var tile = Rift.GearTile(panel.transform, shown[i], 118);
                tile.color = Rift.Lift;
                tile.rectTransform.At(0, 1, 46 + (i % 5) * (w + gap - 1), -(top + 74 + (i / 5) * (h + gap)), w, h);
                tile.Tappable(() => ItemDetail.Open(all, nth));
            }
            float bottom = top + 74 + (shown.Count + 4) / 5 * (h + gap);
            if (all.Count > MaxTiles)
            {
                Rift.Button(panel.transform, $"See all {all.Count}", () => ItemList.Open(all, "Gear"), 40, Rift.Lift).Rt().Strip(true, -bottom, 104, 46);
                bottom += 124;
            }
            panel.rectTransform.AtC(0.5f, 0.5f, 0, 0, Width, bottom + buttons);

            var report = new BattleReport(r.fights.ToArray()) { place = place, result = BattleReport.RepeatLine(r) };
            Rift.Button(panel.transform, $"{times} more", () => { Close(); BreachSheet.Repeat(root, s, d, b, times, oaths, tier); }, 44, Rift.Lift).Rt().At(0, 0, 46, 214, 436, 130);
            BattleReportPage.Button(panel.transform, root, report, Rift.Lift).Rt().At(1, 0, -46, 214, 436, 130);
            Rift.Main(panel.transform, "Done", () => App.I.Show(new MapScreen(d))).Rt().Strip(false, 36, 158, 46);
        }
    }
}

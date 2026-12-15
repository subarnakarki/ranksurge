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
        const int MaxTiles = 15;

        public static void Open(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, RepeatOutcome r,
            Difficulty tier = Difficulty.Normal)
        {
            var shade = Ui.Image(root, Art.Pixel, Palette.NavyDeep.WithA(0.88f), "repeat-result");
            shade.rectTransform.Fill();
            shade.raycastTarget = true;
            void Close() { if (shade) Object.Destroy(shade.gameObject); }

            bool any = r.wins > 0;
            var color = any ? Palette.Gold : Palette.HpEnemy;
            var panel = Ui.Panel(shade.transform, Palette.PanelDark, "panel");
            panel.rectTransform.anchorMin = new Vector2(0, 0.5f); panel.rectTransform.anchorMax = new Vector2(1, 0.5f);
            panel.rectTransform.offsetMin = new Vector2(40, -760); panel.rectTransform.offsetMax = new Vector2(-40, 760);
            var frame = Ui.Image(panel.transform, Art.GlassEdge, color.WithA(0.5f), "frame");
            frame.rectTransform.Fill(-3, -3, -3, -3);

            var title = Ui.Text(panel.transform, $"Repeat ×{times}", 72, any ? Palette.GoldLight : Palette.TextMain, TextAnchor.MiddleCenter, true).Outlined(color, 3);
            title.rectTransform.Strip(true, -30, 100, 30);
            string record = r.stoppedByLoss ? $"{r.wins} of {times} won. A loss ended the chain early." : $"{r.wins} of {r.runs} won";
            var sub = Ui.Text(panel.transform, $"{GameData.Districts[d].name}  {d + 1}-{b + 1}{(tier == Difficulty.Normal ? "" : " · " + Difficulties.Name(tier))}  ·  {record}", 30, Palette.TextDim, TextAnchor.MiddleCenter, true);
            sub.rectTransform.Strip(true, -132, 50, 30);

            var lines = new List<string>
            {
                (r.crystals > 0 ? $"<color=#7DD3FC>◆</color> {r.crystals} crystals    " : "") + $"<color=#F2C86B>●</color> {r.gold:N0} gold    {r.xp} XP" + (r.energySpent > 0 ? $"    <color=#FACC15>−{r.energySpent} energy</color>" : ""),
            };
            if (r.kaiLevelsGained > 0) lines.Add($"Kai +{r.kaiLevelsGained} levels, {r.statPointsGained} stat points to spend");
            if (r.rankAfter != r.rankBefore) lines.Add($"<color=#F2C86B>RANK UP: {r.rankBefore} → {r.rankAfter}</color>");
            if (r.leveledUp.Count > 0) lines.Add("Leveled up: " + string.Join(", ", r.leveledUp.Select(GameData.UnitName)));
            if (r.stones > 0) lines.Add($"Evolve stones +{r.stones}");
            var cores = Infusion.Kinds.Where(a => r.cores[(int)a] > 0).Select(a => $"<color={Affinities.Hex(a)}>{a} +{r.cores[(int)a]}</color>").ToList();
            if (cores.Count > 0) lines.Add("Cores: " + string.Join("  ", cores));
            if (r.echoShards > 0) lines.Add($"Echo shards +{r.echoShards} for {GameData.UnitName("echo:" + r.echoShardsFor)}");
            if (r.dailyQuestCrystals > 0) lines.Add($"<color=#7DD3FC>Daily quest done: +{r.dailyQuestCrystals} crystals</color>");
            if (r.autoSalvaged > 0) lines.Add($"Auto-salvaged {r.autoSalvaged} item{(r.autoSalvaged > 1 ? "s" : "")} into {r.autoGold:N0} gold");
            if (r.overflow > 0) lines.Add($"<color=#E39B2E>Stash full: {r.overflow} item{(r.overflow > 1 ? "s" : "")} turned into {r.overflowGold:N0} gold</color>");
            var summary = Ui.Text(panel.transform, string.Join("\n", lines), 32, Palette.TextMain, TextAnchor.UpperCenter, true);
            summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            summary.rectTransform.Strip(true, -200, 60 + lines.Count * 46, 40);

            float top = 200 + 60 + lines.Count * 46 + 20;
            var lootLabel = Ui.Text(panel.transform, r.loot.Count == 0 ? "No gear dropped" : $"Gear  ·  {r.loot.Count}", 28, Palette.TextDim, TextAnchor.MiddleLeft, true);
            lootLabel.rectTransform.Strip(true, -top, 50, 50);
            const float size = 150, gap = 18;
            var all = ItemArt.ByRarity(r.loot).ToList();
            var shown = all.Take(MaxTiles).ToList();
            for (int i = 0; i < shown.Count; i++)
            {
                var tile = ItemTile.Make(panel.transform, shown[i], size);
                tile.rectTransform.At(0, 1, 50 + (i % 5) * (size + gap), -(top + 60 + (i / 5) * (size + gap)), size, size);
                ItemTile.Tappable(tile, all, i);
            }
            if (all.Count > 0)
            {
                var tapHint = Ui.Text(panel.transform, "Tap an item for details", 24, Palette.TextDim, TextAnchor.MiddleRight, true);
                tapHint.rectTransform.Strip(true, -top, 50, 50);
                tapHint.raycastTarget = false;
            }
            if (all.Count > MaxTiles)
            {
                var more = Ui.Text(panel.transform, $"+{all.Count - MaxTiles} more  <size=24><color=#F2C86B>· tap to see all {all.Count}</color></size>", 26, Palette.TextDim, TextAnchor.MiddleLeft, true);
                more.rectTransform.Strip(true, -(top + 60 + 3 * (size + gap)), 46, 50);
                more.Tappable(() => ItemList.Open(all, "Gear"));
            }

            var again = Ui.Button(panel.transform, $"Again ×{times}", () => { Close(); BreachSheet.Repeat(root, s, d, b, times, oaths, tier); },
                any ? Ui.Style.Primary : Ui.Style.Secondary, 40);
            again.GetComponent<RectTransform>().AtC(0.5f, 0, -230, 90, 420, 120);
            var done = Ui.Button(panel.transform, "Done", () => App.I.Show(new MapScreen(d)), Ui.Style.Secondary, 40);
            done.GetComponent<RectTransform>().AtC(0.5f, 0, 230, 90, 420, 120);
        }
    }
}

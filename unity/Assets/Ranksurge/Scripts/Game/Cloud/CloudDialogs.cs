using System;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>The questions cloud save asks. Neither answer is highlighted: only the player knows which is right.</summary>
    public static class CloudDialogs
    {
        public static DateTime Local(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime;

        /// <summary>When a save was last written or replaced, in the player's own time.</summary>
        public static string When(long ms) => ms > 0 ? Local(ms).ToString("MMM d, h:mm tt") : "earlier";

        public static RectTransform Which(PlayerSave local, PlayerSave cloud, Action keepCloud, Action keepLocal) =>
            Chrome.Dialog("Choose a save", "Both have progress the other doesn't. The one you don't pick stays in Settings for 30 days.\n\n" +
                $"This phone, {When(local.meta.savedAt)}\n{SaveSync.Describe(local)}\n{SaveSync.DescribeOwned(local)}\n\n" +
                $"Cloud, {When(cloud.meta.savedAt)}\n{SaveSync.Describe(cloud)}\n{SaveSync.DescribeOwned(cloud)}",
                "Keep cloud", keepCloud, "Keep this phone", keepLocal, Ui.Style.Secondary);

        public static RectTransform Account(PlayerSave local, Action useHere, Action startNew) =>
            Chrome.Dialog("A different account", $"The game on this phone was saved under another account:\n{SaveSync.Describe(local)}\n{SaveSync.DescribeOwned(local)}\n\n" +
                "Use it for this account, or start a new game? If you start new, this one stays in Settings for 30 days.",
                "Use this game", useHere, "Start new", startNew, Ui.Style.Secondary);
    }
}

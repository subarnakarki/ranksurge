using System;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// Where a save came from and how far it has got, so the game can tell which of two copies (this phone and
    /// the cloud) to keep. Stored inside the save.
    /// </summary>
    [Serializable]
    public sealed class SaveMeta
    {
        /// <summary>Goes up by one every time the save is written.</summary>
        public int revision;
        /// <summary>When it was last written, as Unix milliseconds (UTC).</summary>
        public long savedAt;
        /// <summary>The phone that last wrote it. Random per install.</summary>
        public string deviceId = "";
        /// <summary>The cloud account it belongs to, once signed in. "" before that.</summary>
        public string playerId = "";
        /// <summary>The cloud revision this copy was last in step with (0: never synced).</summary>
        public int syncedRevision;
    }

    public enum SyncChoice
    {
        /// <summary>Both copies are the same save at the same point: nothing to do.</summary>
        Same,
        /// <summary>The phone's copy is newer (or the cloud has none): upload it.</summary>
        KeepLocal,
        /// <summary>The cloud's copy is newer (or the phone is fresh): download it.</summary>
        KeepCloud,
        /// <summary>Both moved on since they last matched, so the player chooses.</summary>
        Ask,
    }

    /// <summary>A one-line summary of a save, for the "which one do you want to keep?" choice.</summary>
    public struct SaveSummary
    {
        public int cleared, hunters, stars, kaiLevel, crystals;
        /// <summary>Breaches sealed on Medium and Hard (plans/2026-12-15-story-difficulty.md).</summary>
        public int clearedMedium, clearedHard;
        public long savedAt;
        public double score;
    }

    /// <summary>Rules for keeping a phone's save and its cloud copy in step.</summary>
    public static class SaveSync
    {
        /// <summary>Call before each write: bumps the revision and stamps the time and device.</summary>
        public static void Stamp(PlayerSave s, string deviceId, long nowMs)
        {
            if (s.meta == null) s.meta = new SaveMeta();
            s.meta.revision++;
            s.meta.savedAt = nowMs;
            if (!string.IsNullOrEmpty(deviceId)) s.meta.deviceId = deviceId;
        }

        /// <summary>Call after an upload or a download succeeds: both copies now match at this revision.</summary>
        public static void MarkSynced(PlayerSave s, string playerId)
        {
            if (s.meta == null) s.meta = new SaveMeta();
            s.meta.syncedRevision = s.meta.revision;
            if (!string.IsNullOrEmpty(playerId)) s.meta.playerId = playerId;
        }

        /// <summary>How far a save has got, for comparing two copies that both moved on.</summary>
        public static SaveSummary Summarize(PlayerSave s) => new SaveSummary
        {
            cleared = s.cleared,
            clearedMedium = s.clearedMedium,
            clearedHard = s.clearedHard,
            hunters = s.hunters.Count,
            stars = s.hunters.Sum(h => h.stars),
            kaiLevel = s.kai?.level ?? 1,
            crystals = s.crystals,
            savedAt = s.meta?.savedAt ?? 0,
            score = (s.cleared + s.clearedMedium + s.clearedHard) * 1000 + s.hunters.Sum(h => h.stars * 40 + h.level * 5) + (s.kai?.level ?? 1) * 20 + (s.stats?.recruits ?? 0),
        };

        /// <summary>A save that has done nothing yet (new install): never worth keeping over a cloud copy.</summary>
        public static bool IsFresh(PlayerSave s) =>
            s.cleared == 0 && (s.stats?.recruits ?? 0) == 0 && (s.kai?.level ?? 1) <= 1 && (s.meta?.syncedRevision ?? 0) == 0;

        /// <summary>
        /// Which copy to keep when the game starts or comes back online.
        /// The cloud copy wins on a fresh install. A copy that only one side changed since they last matched wins.
        /// If both changed (two phones played offline), the player chooses.
        /// </summary>
        public static SyncChoice Choose(PlayerSave local, PlayerSave cloud)
        {
            if (cloud == null) return local == null ? SyncChoice.Same : SyncChoice.KeepLocal;
            if (local == null) return SyncChoice.KeepCloud;
            var lm = local.meta ?? new SaveMeta();
            var cm = cloud.meta ?? new SaveMeta();

            // A different account's save on this phone (another player signed in): the account's copy wins.
            if (lm.playerId != "" && cm.playerId != "" && lm.playerId != cm.playerId) return SyncChoice.KeepCloud;
            if (IsFresh(local)) return SyncChoice.KeepCloud;

            if (lm.syncedRevision == 0)
            {
                // Never synced before: a phone save made before cloud save existed. Keep it unless the cloud
                // already has more progress, in which case ask.
                return Summarize(cloud).score > Summarize(local).score ? SyncChoice.Ask : SyncChoice.KeepLocal;
            }

            bool localMoved = lm.revision > lm.syncedRevision;
            bool cloudMoved = cm.revision > lm.syncedRevision;
            if (!localMoved && !cloudMoved) return SyncChoice.Same;
            if (localMoved && !cloudMoved) return SyncChoice.KeepLocal;
            if (cloudMoved && !localMoved) return SyncChoice.KeepCloud;
            return SyncChoice.Ask;
        }

        /// <summary>Describes a save for the choice dialog: "Breach 28 cleared · Medium 3 · 9 hunters · Kai Lv 18".</summary>
        public static string Describe(PlayerSave s)
        {
            var m = Summarize(s);
            string tiers = (m.clearedMedium > 0 ? $" · Medium {m.clearedMedium}" : "") + (m.clearedHard > 0 ? $" · Hard {m.clearedHard}" : "");
            return $"Breach {m.cleared} cleared{tiers} · {m.hunters} hunters · Kai Lv {m.kaiLevel}";
        }
    }
}

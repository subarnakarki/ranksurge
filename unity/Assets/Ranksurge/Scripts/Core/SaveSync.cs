using System;
using System.Collections.Generic;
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
        /// <summary>The upload this copy was last in step with ("": never synced). Every upload gets its own random id.</summary>
        public string uploadId = "";
        /// <summary>What the progress looked like at that moment (SaveSync.Print), to tell whether this phone played on since.</summary>
        public string syncedPrint = "";
        /// <summary>Uploads sent without an answer yet. Written before sending, so one that did arrive is known as ours.</summary>
        public List<SentUpload> sent = new List<SentUpload>();
        /// <summary>The last upload of each phone that this copy grew from, so a phone can tell that its own is in here.</summary>
        public List<PastUpload> past = new List<PastUpload>();
    }

    [Serializable]
    public sealed class SentUpload { public string id = "", print = ""; }

    [Serializable]
    public sealed class PastUpload { public string device = "", id = ""; }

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
        /// <summary>This phone's game belongs to another account and this account has none: may it be used here?</summary>
        AskAccount,
    }

    /// <summary>A one-line summary of a save, for the "which one do you want to keep?" choice.</summary>
    public struct SaveSummary
    {
        public int cleared, hunters, stars, kaiLevel, crystals, shards, gear;
        /// <summary>Breaches sealed on Medium and Hard (plans/2026-12-15-story-difficulty.md).</summary>
        public int clearedMedium, clearedHard;
        public long savedAt;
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

        /// <summary>Call when this copy matches the cloud's upload <paramref name="uploadId"/>.</summary>
        public static void MarkSynced(PlayerSave s, string playerId, string uploadId, string print)
        {
            var m = s.meta = s.meta ?? new SaveMeta();
            m.uploadId = uploadId ?? "";
            m.syncedPrint = print ?? "";
            m.sent = new List<SentUpload>();
            if (!string.IsNullOrEmpty(playerId)) m.playerId = playerId;
        }

        /// <summary>Remembers an upload before it is sent. The last few are enough: once one is confirmed the list is emptied.</summary>
        public static void MarkSent(PlayerSave s, string uploadId, string print)
        {
            var m = s.meta = s.meta ?? new SaveMeta();
            m.sent = m.sent ?? new List<SentUpload>();
            m.sent.Add(new SentUpload { id = uploadId, print = print });
            while (m.sent.Count > 8) m.sent.RemoveAt(0);
        }

        /// <summary>True when the cloud copy is, or grew from, an upload this phone sent but never heard back about. That
        /// upload then counts as synced.</summary>
        public static bool Recognise(PlayerSave s, string playerId, PlayerSave cloud)
        {
            var mine = s.meta?.sent?.LastOrDefault(u => u != null && u.id != "" && (u.id == cloud.meta.uploadId || cloud.meta.past.Any(p => p.id == u.id)));
            if (mine == null) return false;
            MarkSynced(s, playerId, mine.id, mine.print);
            return true;
        }

        /// <summary>The list for a new upload: this phone's entry is now <paramref name="uploadId"/>.</summary>
        public static List<PastUpload> Past(SaveMeta m, string device, string uploadId)
        {
            var list = (m.past ?? new List<PastUpload>()).Where(p => p.device != device).ToList();
            list.Add(new PastUpload { device = device, id = uploadId });
            while (list.Count > 10) list.RemoveAt(0);
            return list;
        }

        /// <summary>
        /// True when the cloud's copy has clearly overtaken this phone's one, so this one is only worth a short-lived copy.
        /// False when the cloud's is behind (another phone started over), or didn't grow from what this phone uploaded.
        /// </summary>
        public static bool Overtaken(PlayerSave local, PlayerSave cloud, string device)
        {
            var l = Summarize(local); var c = Summarize(cloud);
            if (c.cleared < l.cleared || c.clearedMedium < l.clearedMedium || c.clearedHard < l.clearedHard || c.kaiLevel < l.kaiLevel
                || c.hunters < l.hunters || c.stars < l.stars) return false;
            // Counters that only ever go up, and the day the game began: lower or different means another game took its place.
            if (cloud.installedAt != local.installedAt || cloud.gearCounter < local.gearCounter || (cloud.stats?.battles ?? 0) < (local.stats?.battles ?? 0)
                || (cloud.stats?.recruits ?? 0) < (local.stats?.recruits ?? 0)) return false;
            var own = local.meta.past.FirstOrDefault(p => p.device == device);
            return own == null || own.id != local.meta.uploadId || cloud.meta.past.Any(p => p.id == own.id);
        }

        /// <summary>Gives a save that replaces this phone's one (a new game, a backup) its account and place in the sync, so it goes up as the next step.</summary>
        public static void Inherit(PlayerSave next, SaveMeta old)
        {
            old = old ?? new SaveMeta();
            next.meta = new SaveMeta
            {
                revision = old.revision, savedAt = old.savedAt, deviceId = old.deviceId, playerId = old.playerId, uploadId = old.uploadId,
                syncedPrint = old.syncedPrint, sent = new List<SentUpload>(old.sent ?? new List<SentUpload>()),
                past = new List<PastUpload>(old.past ?? new List<PastUpload>()),
            };
        }

        /// <summary>
        /// A short fingerprint of a save's progress. Leaves out what changes by itself or by only opening the game (energy
        /// refilling, daily and weekly resets, tips seen), so that never counts as progress. Anything these pay out shows
        /// up elsewhere, as gold, crystals or items. New fields count as progress until someone lists them here.
        /// </summary>
        /// <param name="copy">A copy of the save. It is changed.</param>
        public static string Print(PlayerSave copy, Func<PlayerSave, string> toJson)
        {
            copy.meta = new SaveMeta();
            copy.energy = new EnergyState { freeRefills = copy.energy?.freeRefills ?? 0 };
            copy.daily = new DailyState();
            copy.missions = new MissionState { achievementsClaimed = copy.missions?.achievementsClaimed ?? 0 };
            var l = copy.ladder ?? new LadderState();
            copy.ladder = new LadderState { points = l.points, best = l.best, fights = l.fights, wins = l.wins };
            copy.analytics = new List<AnalyticsEvent>();
            copy.installedAt = 0;
            copy.guideSeen = 0;
            copy.tipsSeen = new List<string>();
            copy.unseen = new List<string>();
            ulong h = 14695981039346656037UL; // FNV-1a
            foreach (char c in toJson(copy)) h = unchecked((h ^ c) * 1099511628211UL);
            return h.ToString("x16");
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
            shards = s.shards,
            gear = s.inventory.Count,
            savedAt = s.meta?.savedAt ?? 0,
        };

        /// <summary>False for a game that has only just begun: never worth keeping over another copy.</summary>
        public static bool HasProgress(PlayerSave s)
        {
            if (s.cleared > 0 || s.clearedMedium > 0 || s.clearedHard > 0 || (s.stats?.recruits ?? 0) > 0 || (s.kai?.level ?? 1) > 1) return true;
            // Riches count too: a gift or a code can come before the first fight.
            var n = Progression.NewSave();
            return s.crystals > n.crystals || s.gold > n.gold || s.shards > n.shards || s.sTickets > n.sTickets || s.sigils > n.sigils
                || s.skillBooks > n.skillBooks || s.evolveStones > n.evolveStones || s.inventory.Count > n.inventory.Count
                || s.hunters.Count > n.hunters.Count || s.echoes.Count > n.echoes.Count || s.skins.Count > n.skins.Count || (s.login?.claimed ?? 0) > 0;
        }

        /// <summary>
        /// Which copy to keep when the game starts, comes back, or an upload is refused. When only one side moved on since
        /// they last matched, that side wins. When both did, or they never matched, the player chooses.
        /// </summary>
        /// <param name="playerId">The account signed in now.</param>
        public static SyncChoice Choose(PlayerSave local, PlayerSave cloud, string playerId, Func<PlayerSave, string> print)
        {
            var lm = local.meta ?? new SaveMeta();
            bool otherAccount = !string.IsNullOrEmpty(lm.playerId) && lm.playerId != (playerId ?? "");
            if (cloud == null) return otherAccount && HasProgress(local) ? SyncChoice.AskAccount : SyncChoice.KeepLocal;
            string mine = print(local);
            if (mine == print(cloud)) return SyncChoice.Same;
            if (otherAccount || string.IsNullOrEmpty(lm.uploadId))
            {
                if (!HasProgress(local)) return SyncChoice.KeepCloud;
                return !HasProgress(cloud) && !otherAccount ? SyncChoice.KeepLocal : SyncChoice.Ask;
            }
            bool localMoved = mine != lm.syncedPrint, cloudMoved = cloud.meta?.uploadId != lm.uploadId;
            if (localMoved) return cloudMoved ? SyncChoice.Ask : SyncChoice.KeepLocal;
            return cloudMoved ? SyncChoice.KeepCloud : SyncChoice.Same;
        }

        /// <summary>What a save owns, for the choice dialog: "1,200 crystals · 30 shards · 41 gear".</summary>
        public static string DescribeOwned(PlayerSave s)
        {
            var m = Summarize(s);
            string N(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            return $"{N(m.crystals)} crystals · {N(m.shards)} shards · {N(m.gear)} gear";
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

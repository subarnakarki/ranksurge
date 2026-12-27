using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>A save that was replaced by another copy and is kept on this phone for a while.</summary>
    public sealed class KeptSave
    {
        public int slot;
        /// <summary>When it was replaced, as Unix milliseconds (UTC).</summary>
        public long at;
        /// <summary>False when it was replaced without a question (it was only behind). Such a copy gives way first.</summary>
        public bool chosen;
        public string json;
    }

    /// <summary>
    /// Keeps the losing copy whenever one save replaces another, so a wrong answer can be undone in Settings for 30 days.
    /// Storage comes in as functions, so the rules can be tested without Unity. See plans/2026-12-26-cloud-saves.md.
    /// </summary>
    public sealed class SaveKeeper
    {
        /// <summary>The last slot is only for copies replaced without a question, the others only for the rest.</summary>
        public const int Slots = 11, AutoSlot = Slots - 1;
        public const long KeepMs = 30L * 24 * 3600 * 1000;

        readonly string _key;
        readonly Func<string, string> _get;
        readonly Action<string, string> _set;

        public SaveKeeper(string key, Func<string, string> get, Action<string, string> set) { _key = key + ".kept."; _get = get; _set = set; }

        List<KeptSave> Stored() => Enumerable.Range(0, Slots).Select(Read).Where(k => k != null).ToList();

        /// <summary>Every kept save younger than 30 days, newest first. Older ones are only hidden until their slot is
        /// needed, so a wrong date on the phone never erases one.</summary>
        public List<KeptSave> All(long nowMs) => Stored().Where(k => nowMs - k.at <= KeepMs).OrderByDescending(k => k.at).ToList();

        /// <summary>
        /// Keeps a save. Throws when the phone can't write, and the caller must then not replace anything. Only one copy
        /// replaced without a question is held at a time, so switching between phones never pushes out the ones that matter.
        /// Past ten asked-about copies the oldest gives way: refusing would leave the player's choice undone.
        /// <paramref name="into"/> overwrites one slot: the save restored from it takes the place of the one kept.
        /// </summary>
        public void Keep(string json, long nowMs, bool chosen, int into = -1)
        {
            if (!chosen) { Put(AutoSlot, json, nowMs, false); return; }
            if (into >= 0 && into != AutoSlot) { Put(into, json, nowMs, true); return; }
            var held = Stored().Where(k => k.slot != AutoSlot).ToList();
            var same = held.FirstOrDefault(k => k.json == json);
            int free = Enumerable.Range(0, AutoSlot).FirstOrDefault(i => held.All(k => k.slot != i));
            Put(same != null ? same.slot : held.Count < AutoSlot ? free : held.OrderBy(k => k.at).First().slot, json, nowMs, true);
        }

        /// <summary>True while its slot still holds this very copy. A list on screen can be older than the slots.</summary>
        public bool Holds(KeptSave kept) { var k = Read(kept.slot); return k != null && k.at == kept.at && k.json == kept.json; }

        void Put(int slot, string json, long nowMs, bool chosen) => _set(_key + slot, nowMs + "|" + (chosen ? "1" : "0") + "|" + json);

        public void Clear(int slot) => _set(_key + slot, "");

        KeptSave Read(int slot)
        {
            var text = _get(_key + slot);
            if (string.IsNullOrEmpty(text)) return null;
            var p = text.Split(new[] { '|' }, 3);
            return p.Length == 3 && long.TryParse(p[0], out long at) ? new KeptSave { slot = slot, at = at, chosen = p[1] == "1", json = p[2] } : null;
        }
    }
}

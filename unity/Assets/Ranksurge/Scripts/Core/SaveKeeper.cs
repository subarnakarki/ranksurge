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
        public const int Slots = 5;
        public const long KeepMs = 30L * 24 * 3600 * 1000;

        readonly string _key;
        readonly Func<string, string> _get;
        readonly Action<string, string> _set;

        public SaveKeeper(string key, Func<string, string> get, Action<string, string> set) { _key = key + ".kept."; _get = get; _set = set; }

        /// <summary>Every kept save younger than 30 days, newest first. Older ones are emptied.</summary>
        public List<KeptSave> All(long nowMs)
        {
            var list = new List<KeptSave>();
            for (int i = 0; i < Slots; i++)
            {
                var k = Read(i);
                if (k == null) continue;
                // A clock that was ahead must not keep a copy for ever, nor one that is behind throw it away.
                if (nowMs - k.at > KeepMs) { Clear(i); continue; }
                list.Add(k);
            }
            return list.OrderByDescending(k => k.at).ToList();
        }

        /// <summary>
        /// Keeps a save. Throws when the phone can't write, and the caller must then not replace anything. Only one copy
        /// replaced without a question is held at a time, so switching between phones never pushes out the ones that matter.
        /// <paramref name="into"/> overwrites one slot: the save restored from it takes the place of the one kept.
        /// </summary>
        public void Keep(string json, long nowMs, bool chosen, int into = -1)
        {
            if (into >= 0) { Put(into, json, nowMs, chosen); return; }
            var all = All(nowMs);
            var used = all.Select(k => k.slot).ToList();
            var auto = all.Where(k => !k.chosen).ToList();
            int free = Enumerable.Range(0, Slots).Where(i => !used.Contains(i)).DefaultIfEmpty(-1).First();
            int slot = !chosen && auto.Count > 0 ? auto[0].slot : free >= 0 ? free : (auto.LastOrDefault() ?? all.Last()).slot;
            Put(slot, json, nowMs, chosen);
        }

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

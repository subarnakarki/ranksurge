using System;
using System.Collections.Generic;
using System.Text;

namespace Ranksurge.Core
{
    /// <summary>
    /// The last errors on this phone, newest last. Nothing leaves the phone: the player can copy the report in Settings.
    /// The same error again only raises its count, so one that repeats every frame doesn't push the others out.
    /// </summary>
    [Serializable]
    public sealed class ErrorLog
    {
        public const int Max = 20, StackLength = 1500, MessageLength = 400;

        [Serializable]
        public sealed class Entry
        {
            public string message = "", stack = "", build = "", place = "", first = "", last = "";
            public int count = 1;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>Adds an error. True when it is one not listed yet, so the caller knows to write the list down.</summary>
        public bool Add(string message, string stack, string build, string place, DateTime utc)
        {
            message = Cut(message, MessageLength);
            stack = Cut(stack, StackLength);
            string when = utc.ToString("yyyy-MM-dd HH:mm:ss") + " UTC";
            entries ??= new List<Entry>();
            foreach (var e in entries)
                if (e.message == message && e.stack == stack && e.build == build) { e.count++; e.last = when; return false; }
            entries.Add(new Entry { message = message, stack = stack, build = build ?? "", place = place ?? "", first = when, last = when });
            if (entries.Count > Max) entries.RemoveRange(0, entries.Count - Max);
            return true;
        }

        /// <summary>The text the player copies: the phone, then each error, newest first.</summary>
        public string Report(string header)
        {
            var b = new StringBuilder(header).Append('\n');
            if (entries == null || entries.Count == 0) return b.Append("No errors recorded.").ToString();
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                b.Append("\n[").Append(e.last).Append(e.count > 1 ? ", " + e.count + " times since " + e.first : "").Append("] ")
                    .Append(e.place).Append(", ").Append(e.build).Append('\n').Append(e.message).Append('\n').Append(e.stack.TrimEnd()).Append('\n');
            }
            return b.ToString();
        }

        static string Cut(string s, int max) => string.IsNullOrEmpty(s) ? "" : s.Length <= max ? s : s.Substring(0, max) + "...";
    }
}

using System;
using System.Globalization;

namespace Ranksurge.Core
{
    /// <summary>
    /// Compares the calendar days the save remembers ("yyyy-MM-dd") with today. A reward resets only on a later day,
    /// so moving the phone's date back and forth pays nothing twice. A date more than two days behind counts as new
    /// again, so a player whose clock was far ahead isn't locked out until the real date catches up.
    /// See plans/2026-12-23-save-safety-review.md, finding 4.
    /// </summary>
    public static class CalendarDay
    {
        public const int BackLimit = 2;

        /// <summary>True when today is a new day compared with the stored one.</summary>
        public static bool IsNew(string stored, string today)
        {
            if (string.IsNullOrEmpty(stored)) return true;
            if (stored == today) return false;
            if (!Read(stored, out var a) || !Read(today, out var b)) return true;
            double days = (b - a).TotalDays;
            return days > 0 || days < -BackLimit;
        }

        static bool Read(string day, out DateTime d) =>
            DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    }
}

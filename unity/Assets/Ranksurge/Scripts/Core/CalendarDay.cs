using System;
using System.Globalization;

namespace Ranksurge.Core
{
    /// <summary>
    /// Compares the calendar days the save remembers ("yyyy-MM-dd") with today. A reward resets only on a later day,
    /// so moving the phone's date back a day or two and forward again pays nothing twice. A date more than two days behind
    /// counts as new again, so a player whose clock was far ahead isn't locked out until the real date catches up. That
    /// does pay again each time the date is moved by three days or more, but no more than moving it forward always has:
    /// without a server's clock neither can be stopped.
    /// See plans/2026-12-23-save-safety-review.md, finding 4.
    /// </summary>
    public static class CalendarDay
    {
        public const int BackLimit = 2;

        /// <summary>True when today is a new day compared with the stored one.</summary>
        public static bool IsNew(string stored, string today, int backLimit = BackLimit)
        {
            if (string.IsNullOrEmpty(stored)) return true;
            if (stored == today) return false;
            if (!Read(stored, out var a) || !Read(today, out var b)) return true;
            double days = (b - a).TotalDays;
            return days > 0 || days < -backLimit;
        }

        /// <summary>The Monday of a day's week as "yyyy-MM-dd", or the text itself when it isn't a date.</summary>
        public static string WeekOf(string day) =>
            Read(day, out var d) ? d.AddDays(-(((int)d.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : day;

        static bool Read(string day, out DateTime d) =>
            DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    }
}

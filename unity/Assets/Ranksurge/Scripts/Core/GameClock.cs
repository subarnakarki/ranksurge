using System;

namespace Ranksurge.Core
{
    /// <summary>
    /// The time the rules go by. Normally the device's own. While an action runs (Actions.Run) it is the server's, also on the
    /// phone, so both get the same result and moving the phone's clock changes nothing.
    /// </summary>
    public static class GameClock
    {
        [ThreadStatic] static long _now;
        [ThreadStatic] static string _today;

        /// <summary>Unix seconds.</summary>
        public static long Now => _now > 0 ? _now : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        /// <summary>The player's day as "yyyy-MM-dd" while an action runs, or null.</summary>
        public static string Today => _today;

        /// <summary>Holds the time still until disposed.</summary>
        public static IDisposable Hold(long now, string today)
        {
            var was = new Held { now = _now, today = _today };
            _now = now; _today = today;
            return was;
        }

        sealed class Held : IDisposable
        {
            public long now; public string today;
            public void Dispose() { _now = now; _today = today; }
        }
    }
}

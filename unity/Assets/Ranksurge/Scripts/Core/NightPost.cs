using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>A boss that fell for the first time since the last front page.</summary>
    public sealed class BossNews
    {
        public int district, turns;
        public Difficulty tier;
        /// <summary>Who struck the last blow. "" when it wasn't a hit from one of the team.</summary>
        public string who = "";
    }

    /// <summary>One front page.</summary>
    public sealed class NightPage
    {
        public string headline, caption;
        /// <summary>Whose boss is in the picture.</summary>
        public int district;
        public List<(string head, string body)> stories = new List<(string, string)>();
        /// <summary>Rewards that can be collected now, the same count as on Today.</summary>
        public int ready;
    }

    /// <summary>
    /// The Kaelport Night Post: what happened while the player was away, as a newspaper's front page. Every line is a fact from
    /// their own save, so nothing is ever claimed that did not happen (plans/2026-12-24-dark-screens-build.md, step 4).
    /// </summary>
    public static class NightPost
    {
        public const int HoursAway = 4, Stories = 2;

        static readonly Dictionary<string, string> After = new Dictionary<string, string>
        {
            ["old-market"] = "The bazaar reopens.", ["harbor-7"] = "Ships dock again.", ["subway-9"] = "Trains run by morning.",
            ["skyline"] = "The towers light up.", ["red-spire"] = "The Spire goes quiet.", ["rift-core"] = "The Rift Core goes dark.",
            ["hollow-sun"] = "Daylight is back.",
        };

        /// <summary>Whether a player last here at <paramref name="last"/> gets a page. Not in the guided start, and not before the first win.</summary>
        public static bool Due(PlayerSave s, long last, long now) => last > 0 && now - last >= HoursAway * 3600L && s.cleared > 0 && !Tutorial.Active(s);

        /// <summary>Whether this save has beaten that boss. News kept on the phone can outlive a save that was started again.</summary>
        static bool True(PlayerSave s, BossNews n) => n != null && n.district >= 0 && n.district < GameData.Districts.Length
            && Difficulties.Cleared(s, n.tier) >= (n.district + 1) * GameData.BreachesPerDistrict;

        public static NightPage Write(PlayerSave s, BossNews news, string today, long now)
        {
            var p = new NightPage { ready = Today.Ready(s, today, now) };
            const int per = GameData.BreachesPerDistrict;
            bool more = s.cleared < GameData.Districts.Length * per, fell = True(s, news);
            int next = System.Math.Min(s.cleared / per, GameData.Districts.Length - 1);
            var there = GameData.Districts[next];
            if (fell)
            {
                var d = GameData.Districts[news.district];
                p.district = news.district;
                p.headline = news.tier != Difficulty.Normal ? $"{d.bossName} falls again, on {news.tier}."
                    : $"{d.bossName} falls. " + (After.TryGetValue(d.id, out var line) ? line : $"{d.name} is free.");
                p.caption = string.IsNullOrEmpty(news.who) ? $"It took {news.turns} turns." : $"{First(news.who)} struck the last blow, {news.turns} turns in.";
            }
            else
            {
                p.district = next;
                int left = per - s.cleared % per;
                p.headline = more ? $"{there.bossName} still holds {there.name}." : "Kaelport is quiet. Every district is free.";
                p.caption = !more ? $"{there.bossName}, beaten." : left == 1 ? "Only the boss is left there." : $"{left} breaches left there.";
            }

            void Story(string head, string body) { if (p.stories.Count < Stories) p.stories.Add((head, body)); }
            var day = Today.List(s, today, now);
            var trips = day.Where(c => c.kind == ChoreKind.Trip).ToList();
            var home = trips.Where(c => c.state == ChoreState.Ready).ToList();
            if (home.Count == 1) Story($"{First(home[0].who)} is back", $"Brought {home[0].pays.Words}.");
            else if (home.Count > 1)
            {
                var all = new Haul();
                foreach (var c in home) all.Add(c.pays);
                Story($"{home.Count} hunters are back", $"Together they brought {all.Words}.");
            }
            if (fell && more && news.tier == Difficulty.Normal && news.district == next - 1) Story($"A breach opens over {there.name}", $"{there.bossName} waits at the end of it.");
            int have = Energy.Amount(s, now), cap = Energy.Cap(s, now);
            if (have >= cap) Story("Energy is full", $"{have} ready to spend.");
            foreach (var c in day.Where(c => c.kind == ChoreKind.Login && c.state == ChoreState.Ready)) Story("A gift is waiting", $"It holds {c.pays.Words}.");
            foreach (var c in trips.Where(c => c.state == ChoreState.Open).Take(1))
                Story($"{First(c.who)} is still out", $"Back in {Clock(Expeditions.SecondsLeft(Expeditions.TripOf(s, c.who), now))}.");
            if (have < cap) Story($"Energy is at {have}", $"It fills up at {cap}.");
            int met = s.hunters.Count + 1, every = GameData.Hunters.Count;
            Story($"{met} of {every} hunters met", met < every ? "The rest are still out there." : "The guild is complete.");
            return p;
        }

        static string First(string key) => key.StartsWith("echo:") ? GameData.UnitName(key) : GameData.UnitName(key).Split(' ')[0];
        static string Clock(long seconds) => seconds >= 3600 ? $"{seconds / 3600} h {seconds / 60 % 60} min" : $"{System.Math.Max(1, seconds / 60)} min";
    }
}

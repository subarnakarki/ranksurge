using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Ranksurge.Core
{
    /// <summary>
    /// Everything the server keeps about one player (plans/2026-12-31-no-save-files.md). The phone holds a copy to draw from,
    /// and changes it only by running the same actions the server ran.
    /// </summary>
    [Serializable]
    public sealed class Account
    {
        public PlayerSave progress = new PlayerSave();
        /// <summary>The fight that was started and not finished. Starting another one drops it.</summary>
        public StartedFight fight = new StartedFight();
        /// <summary>The last sale, for its Undo. The phone never sends gear back, it only asks for this.</summary>
        public HeldSale sale = new HeldSale();
        /// <summary>The latest time and day this account has seen. Neither ever goes back, so changing the time zone pays nothing twice.</summary>
        public long now;
        public string day = "";

        public static Account New(long now, string today)
        {
            var a = new Account { progress = Progression.NewSave(storyStart: true) };
            Analytics.Boot(a.progress, now);
            Analytics.Log(a.progress, "first_boot", now);
            a.Settle(now, today);
            return a;
        }

        /// <summary>
        /// Brings the clocks up to date: energy, and what starts again each day and week. Screens do this too whenever they
        /// read those, so both sides do it before and after every action.
        /// </summary>
        public void Settle(long time, string today)
        {
            now = Math.Max(now, time);
            if (string.CompareOrdinal(today, day) > 0) day = today;
            using (GameClock.Hold(now, day))
            {
                Energy.Amount(progress, now);
                Energy.RefillsLeft(progress, day);
                Missions.DailyProgress(progress, 0, day);
                Ladder.State(progress, day);
            }
        }

        /// <summary>The player's day at this time, from how many minutes their clock is ahead of UTC.</summary>
        public static string DayAt(long now, int minutesAhead) =>
            DateTimeOffset.FromUnixTimeSeconds(now).AddMinutes(Math.Max(-12 * 60, Math.Min(14 * 60, minutesAhead))).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// Makes numbers with a fraction exactly the same on every device after reading them from text: a reader may be off in
        /// the last bit, and a fight would then not replay the same.
        /// </summary>
        public Account Exact()
        {
            foreach (var g in progress.inventory.Concat(sale.items))
                for (int i = 0; i < g.subs.Count; i++) { var r = g.subs[i]; r.value = Exact(r.value); g.subs[i] = r; }
            return this;
        }

        public static double Exact(double v) => Math.Round(v * 10000) / 10000;

        /// <summary>A short mark of the whole account. Phone and server compare it after every action; when it differs, the phone takes the server's copy.</summary>
        public string Mark() => StateMark.Of(this);
    }

    public enum FightKind { None, Breach, Arena, Prologue }

    [Serializable]
    public sealed class StartedFight
    {
        public FightKind kind;
        public int district, breach;
        public Difficulty tier;
        public List<int> oaths = new List<int>();
        public RivalLevel rival;
        /// <summary>The day the rivals were drawn for.</summary>
        public string day = "";
        public int seed;
        /// <summary>
        /// The mark of everyone in the fight as they were at the start. The phone knows the dice once it has started, so a
        /// team or gear changed after that would let a changed game pick the one that wins.
        /// </summary>
        public string fighters = "";

        /// <summary>The setup of a fight that is being ended. Refused when anyone in it has changed since the start.</summary>
        public BattleSetup Again(PlayerSave s)
        {
            var setup = Setup(s);
            return StateMark.Of(setup) == fighters ? setup : throw new RulesException("Your team changed after this fight started, so it doesn't count");
        }

        public BattleSetup Setup(PlayerSave s) =>
            kind == FightKind.Breach ? Progression.TeamSetup(s, district, breach, seed, oaths.Select(o => (OathId)o), tier)
            : kind == FightKind.Arena ? Ladder.Setup(s, Rival(s), seed, day)
            : kind == FightKind.Prologue ? Tutorial.PrologueSetup(new TutorialPacing(), seed)
            : throw new RulesException("That fight isn't running any more");

        public Battle.Options Options => kind == FightKind.Prologue ? Tutorial.PrologueOptions() : null;
        public Rival Rival(PlayerSave s) => Ladder.Drawn(s, day)[(int)rival];
    }

    [Serializable]
    public sealed class HeldSale
    {
        public List<int> places = new List<int>();
        public List<GearItem> items = new List<GearItem>();
        public int gold;
        /// <summary>Pieces in the stash before the sale.</summary>
        public int stash;

        public static HeldSale Of(Sale sale, int stash) => new HeldSale { stash = stash, places = sale.items.Select(x => x.at).ToList(), items = sale.items.Select(x => x.item).ToList(), gold = sale.gold };

        public Sale Back()
        {
            if (items.Count == 0) throw new RulesException("There is no sale to take back");
            var sale = new Sale { gold = gold };
            for (int i = 0; i < items.Count; i++) sale.items.Add((places[i], items[i]));
            return sale;
        }
    }

    /// <summary>Turns an object's fields into one short mark. A missing text or list counts as an empty one, as Unity writes both the same.</summary>
    static class StateMark
    {
        static readonly Dictionary<Type, FieldInfo[]> Known = new Dictionary<Type, FieldInfo[]>();

        public static string Of(object o)
        {
            ulong h = 14695981039346656037UL;
            Add(ref h, o, o.GetType());
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        static FieldInfo[] Fields(Type t)
        {
            lock (Known)
            {
                if (!Known.TryGetValue(t, out var f))
                    Known[t] = f = t.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(x => x.FieldType != typeof(SaveMeta)).OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
                return f;
            }
        }

        static void Add(ref ulong h, object v, Type t)
        {
            if (t == typeof(string)) { var s = (string)v ?? ""; Mix(ref h, s.Length); foreach (char c in s) Mix(ref h, c); }
            else if (t == typeof(int)) Mix(ref h, (int)v);
            else if (t == typeof(bool)) Mix(ref h, (bool)v ? 1 : 0);
            else if (t == typeof(long)) Mix(ref h, (long)v);
            else if (t == typeof(double)) Mix(ref h, BitConverter.DoubleToInt64Bits((double)v));
            else if (t.IsEnum) Mix(ref h, Convert.ToInt32(v));
            else if (typeof(IList).IsAssignableFrom(t))
            {
                var list = (IList)v;
                Mix(ref h, list?.Count ?? 0);
                if (list == null) return;
                var of = t.IsArray ? t.GetElementType() : t.GetGenericArguments()[0];
                foreach (var x in list) Add(ref h, x, of);
            }
            else
            {
                if (v == null) v = Activator.CreateInstance(t);
                foreach (var f in Fields(t)) Add(ref h, f.GetValue(v), f.FieldType);
            }
        }

        static void Mix(ref ulong h, long v) { unchecked { h ^= (ulong)v; h *= 1099511628211UL; h ^= h >> 29; } }
    }
}

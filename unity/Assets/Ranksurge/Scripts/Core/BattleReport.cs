using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What one move did over a fight.</summary>
    public sealed class MoveTotals { public int used; public double damage, healed, shield; }

    /// <summary>What one fighter did and had done to them (plans/2026-12-26-battle-report.md, "How things are counted").</summary>
    public sealed class FighterTotals
    {
        public string id, name, defId;
        public Side side;
        public UnitKind kind;
        public bool boss;
        public Affinity affinity;
        /// <summary>The level, or the lowest and highest when several fights are added up.</summary>
        public int lowLevel, level;
        /// <summary>The turn they fell on, 0 while standing. Added up over several fights they were in: 0, see <see cref="falls"/>.</summary>
        public int fell;
        public int falls, fights = 1;

        /// <summary>What left health bars and shields. Damage past the health left is not counted.</summary>
        public double dealt, taken;
        /// <summary>The part of <see cref="taken"/> that their own shield soaked up.</summary>
        public double blocked;
        /// <summary>The part of <see cref="dealt"/> that their Reflect shield sent back.</summary>
        public double reflected;
        /// <summary>Health given back, what went past full health, and health received.</summary>
        public double healed, healOver, healGot;
        public double shield, shieldGot;
        public int hits, crits, kills, acted;
        /// <summary>Turns lost to Stun or Charm, and turns their own Stun and Charm cost others.</summary>
        public int lost, cost;
        /// <summary>Own hits that missed because of Blind, and hits their own Blind made miss.</summary>
        public int missed, madeMiss;
        public int cleansed;
        /// <summary>Turns taken from the other side's bars and won for their own; 1 is a whole turn.</summary>
        public double pushed, gained;
        public double best;
        public string bestMove, bestOn;

        public readonly Dictionary<string, MoveTotals> moves = new Dictionary<string, MoveTotals>();
        /// <summary>Damage taken from each fighter, by id. Burn and Poison are in <see cref="fromStatus"/>.</summary>
        public readonly Dictionary<string, double> from = new Dictionary<string, double>();
        public readonly Dictionary<StatusId, double> fromStatus = new Dictionary<StatusId, double>();
        /// <summary>Damage their own Burn and Poison did.</summary>
        public readonly Dictionary<StatusId, double> ticks = new Dictionary<StatusId, double>();
        /// <summary>How often they put each status on someone, and got it.</summary>
        public readonly Dictionary<StatusId, int> gave = new Dictionary<StatusId, int>(), got = new Dictionary<StatusId, int>();

        public bool Hunter => kind == UnitKind.Hunter;
        /// <summary>The roster key: "haru", or "echo:goblin". A monster's own id.</summary>
        public string key => kind == UnitKind.Echo ? "echo:" + defId : defId;
        /// <summary>"Haru", "Goblin Warlord Echo", "Hive Knight".</summary>
        public string First => Hunter ? name.Split(' ')[0] : name;
    }

    /// <summary>
    /// Adds up what everyone did in a fight from its events alone, so it works for any battle. Used by the battle report, by the
    /// loss page (through <see cref="FightReview"/>) and by agent-tools/battle-report.
    /// </summary>
    public sealed class FightTotals
    {
        public bool won;
        public int turns;
        public readonly List<FighterTotals> fighters = new List<FighterTotals>();

        readonly Dictionary<string, FighterTotals> _by = new Dictionary<string, FighterTotals>();
        readonly Dictionary<string, double> _hp = new Dictionary<string, double>(), _shield = new Dictionary<string, double>();
        /// <summary>Who last put a status on someone: its ticks, lost turns and misses are theirs.</summary>
        readonly Dictionary<(string, StatusId), FighterTotals> _giver = new Dictionary<(string, StatusId), FighterTotals>();
        FighterTotals _actor;
        MoveTotals _move;
        string _moveName;

        FightTotals() { }

        /// <param name="units">Everyone in the fight, at its start.</param>
        public FightTotals(IEnumerable<UnitState> units)
        {
            var all = units.ToList(); var nth = new Dictionary<string, int>();
            foreach (var u in all)
            {
                // Three wraiths are Wraith 1, 2 and 3, or nobody could tell whose hit was whose.
                string name = u.name ?? u.defId, twin = u.side + name;
                if (u.kind != UnitKind.Hunter && all.Count(x => x.side == u.side && x.name == u.name) > 1) { Add(nth, twin); name += " " + nth[twin]; }
                var f = new FighterTotals { id = u.id, name = name, defId = u.defId, side = u.side, kind = u.kind, boss = u.boss, affinity = u.affinity, level = u.level, lowLevel = u.level };
                fighters.Add(f); _by[u.id] = f; _hp[u.id] = u.hp; _shield[u.id] = u.shield;
            }
        }

        public static FightTotals Of(Battle.Result r) { var t = new FightTotals(r.units); t.Note(r.events); return t; }

        FighterTotals By(string id) => id != null && _by.TryGetValue(id, out var f) ? f : null;
        static void Add<T>(Dictionary<T, double> d, T k, double v) { d.TryGetValue(k, out var x); d[k] = x + v; }
        static void Add<T>(Dictionary<T, int> d, T k, int v = 1) { d.TryGetValue(k, out var x); d[k] = x + v; }
        FighterTotals Giver(FighterTotals on, StatusId s) => _giver.TryGetValue((on.id, s), out var g) ? g : null;

        public void Note(IEnumerable<BattleEvent> events)
        {
            foreach (var e in events)
            {
                if (e.turn > turns) turns = e.turn;
                if (e.type == EventType.End) { won = e.winner == Side.Ally; continue; }
                var src = By(e.sourceId); var t = By(e.targetId ?? e.unitId);
                if (t == null) continue;
                switch (e.type)
                {
                    case EventType.Skill:
                        _actor = t; _moveName = e.skillName ?? "";
                        t.acted++;
                        if (!t.moves.TryGetValue(_moveName, out _move)) t.moves[_moveName] = _move = new MoveTotals();
                        _move.used++;
                        break;
                    case EventType.Damage: if (src != null) Hit(e, src, t); break;
                    case EventType.StatusTick:
                        double lost = Math.Max(0, _hp[t.id] - e.hp);
                        _hp[t.id] = e.hp; t.taken += lost;
                        Add(t.fromStatus, e.status, lost);
                        var burner = Giver(t, e.status);
                        if (burner == null) break;
                        burner.dealt += lost; Add(burner.ticks, e.status, lost);
                        if (e.hp <= 0) burner.kills++;
                        break;
                    case EventType.Heal:
                        double up = Math.Max(0, e.hp - _hp[t.id]);
                        _hp[t.id] = e.hp; t.healGot += up;
                        if (src == null) break;
                        src.healed += up; src.healOver += Math.Max(0, e.amount - up);
                        if (src == _actor && _move != null) _move.healed += up;
                        break;
                    case EventType.Shield:
                        double more = Math.Max(0, e.shield - _shield[t.id]);
                        _shield[t.id] = e.shield; t.shieldGot += more;
                        if (src == null) break;
                        src.shield += more;
                        if (src == _actor && _move != null) _move.shield += more;
                        break;
                    case EventType.TurnMeterPush:
                        if (src == null) break;
                        if (e.amountF > 0) src.pushed += e.amountF; else src.gained += e.gained;
                        break;
                    case EventType.StatusAdded:
                        if (src == null) break;
                        _giver[(t.id, e.status)] = src;
                        Add(src.gave, e.status); Add(t.got, e.status);
                        break;
                    case EventType.StatusExpired: if (src != null) src.cleansed++; break;
                    case EventType.Stunned:
                        t.lost++;
                        var stunner = Giver(t, e.status);
                        if (stunner != null) stunner.cost++;
                        break;
                    case EventType.Death: t.fell = e.turn; t.falls = 1; break;
                }
            }
        }

        void Hit(BattleEvent e, FighterTotals src, FighterTotals t)
        {
            if (e.miss)
            {
                src.missed++;
                var blinder = Giver(src, StatusId.Blind);
                if (blinder != null) blinder.madeMiss++;
                return;
            }
            double real = e.absorbed + Math.Max(0, _hp[t.id] - e.hp);
            _hp[t.id] = e.hp; _shield[t.id] = e.shield;
            src.dealt += real; t.taken += real; t.blocked += e.absorbed;
            Add(t.from, src.id, real);
            if (e.hp <= 0 && real > 0) src.kills++;
            // Only the one whose turn it is swings: damage from anyone else is a shield hitting back.
            if (src != _actor) { src.reflected += real; return; }
            src.hits++;
            if (e.crit) src.crits++;
            if (_move != null) _move.damage += real;
            if (real > src.best) { src.best = real; src.bestMove = _moveName; src.bestOn = t.name; }
        }

        /// <summary>Several fights as one: the same fighter in two fights is one row, two of a kind in one fight stay two.</summary>
        public static FightTotals Together(IReadOnlyList<FightTotals> fights)
        {
            var all = new FightTotals { won = fights.Any(f => f.won), turns = fights.Sum(f => f.turns) };
            var rows = new Dictionary<string, FighterTotals>();
            foreach (var fight in fights)
            {
                var seen = new Dictionary<string, int>(); var ids = new Dictionary<string, FighterTotals>();
                foreach (var u in fight.fighters)
                {
                    string kind = $"{u.side}/{u.kind}/{u.defId}/{u.boss}";
                    Add(seen, kind); string row = kind + "/" + seen[kind];
                    if (!rows.TryGetValue(row, out var r))
                    {
                        rows[row] = r = new FighterTotals { id = row, name = u.name, defId = u.defId, side = u.side, kind = u.kind, boss = u.boss, affinity = u.affinity, level = u.level, lowLevel = u.lowLevel, fights = 0 };
                        all.fighters.Add(r);
                    }
                    ids[u.id] = r;
                }
                foreach (var u in fight.fighters)
                {
                    var r = ids[u.id];
                    r.fights += u.fights; r.falls += u.falls; r.fell = r.fights == 1 ? u.fell : 0; r.level = Math.Max(r.level, u.level); r.lowLevel = Math.Min(r.lowLevel, u.lowLevel);
                    r.dealt += u.dealt; r.taken += u.taken; r.blocked += u.blocked; r.reflected += u.reflected;
                    r.healed += u.healed; r.healOver += u.healOver; r.healGot += u.healGot; r.shield += u.shield; r.shieldGot += u.shieldGot;
                    r.hits += u.hits; r.crits += u.crits; r.kills += u.kills; r.acted += u.acted; r.lost += u.lost; r.cost += u.cost;
                    r.missed += u.missed; r.madeMiss += u.madeMiss; r.cleansed += u.cleansed; r.pushed += u.pushed; r.gained += u.gained;
                    if (u.best > r.best) { r.best = u.best; r.bestMove = u.bestMove; r.bestOn = u.bestOn; }
                    foreach (var x in u.from) Add(r.from, ids.TryGetValue(x.Key, out var who) ? who.id : x.Key, x.Value);
                    foreach (var x in u.fromStatus) Add(r.fromStatus, x.Key, x.Value);
                    foreach (var x in u.ticks) Add(r.ticks, x.Key, x.Value);
                    foreach (var x in u.gave) Add(r.gave, x.Key, x.Value);
                    foreach (var x in u.got) Add(r.got, x.Key, x.Value);
                    foreach (var x in u.moves)
                    {
                        if (!r.moves.TryGetValue(x.Key, out var m)) r.moves[x.Key] = m = new MoveTotals();
                        m.used += x.Value.used; m.damage += x.Value.damage; m.healed += x.Value.healed; m.shield += x.Value.shield;
                    }
                }
            }
            return all;
        }
    }

    /// <summary>
    /// One battle, or a chain of them, ready to show. These four things are all a battle mode has to give; everything else comes
    /// from the fights themselves.
    /// </summary>
    public sealed class BattleReport
    {
        /// <summary>Where it was: "The Hive Throne", "Against Saltglass Company".</summary>
        public string place = "";
        /// <summary>What the other side is called.</summary>
        public string foes = "Enemies";
        /// <summary>What one fight of a chain is called: "Fight", or "Floor" in a tower.</summary>
        public string one = "Fight";
        /// <summary>How it ended, for a chain or a mode without winning and losing. Left out, a single fight says it by itself.</summary>
        public string result;
        public readonly List<FightTotals> fights = new List<FightTotals>();
        FightTotals _together;

        public BattleReport(params FightTotals[] fights) { this.fights.AddRange(fights); }

        public bool Chain => fights.Count > 1;
        /// <summary>One fight, from 1, or all of them added up for 0.</summary>
        public FightTotals Show(int n) => !Chain ? fights[0] : n > 0 ? fights[n - 1] : _together ??= FightTotals.Together(fights);

        public string ResultLine(int n)
        {
            if (result != null && (n == 0 || !Chain)) return result;
            var f = Show(n);
            string turns = ReportWords.Count(f.turns, "turn");
            return f.won ? $"Won in {turns}" : f.turns >= Battle.Rules.MaxTurns ? $"Out of time after {turns}" : $"Lost in {turns}";
        }

        public static string RepeatLine(RepeatOutcome r) => r.stoppedByLoss ? $"Won {r.wins}, then lost" : $"Won {r.wins} of {r.runs}";
    }

    /// <summary>The sentences of the battle report.</summary>
    public static class ReportWords
    {
        static readonly StatusId[] Lasting = { StatusId.Burn, StatusId.Poison };

        public static string N(double v) => Math.Round(v).ToString("N0", CultureInfo.InvariantCulture);
        /// <summary>For narrow columns: a million and over as "1.02M".</summary>
        public static string Short(double v) => Math.Round(v) < 1e6 ? N(v) : (Math.Floor(Math.Round(v) / 1e4) / 100).ToString("0.00", CultureInfo.InvariantCulture) + "M";
        public static string Count(int n, string one, string many = null) => $"{n} {(n == 1 ? one : many ?? one + "s")}";
        public static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
        static string Turns(double n) => Math.Round(n, 1).ToString("0.#", CultureInfo.InvariantCulture);
        static string Say(List<string> s) => s.Count == 0 ? "" : string.Join(". ", s) + ".";

        /// <summary>"Fell turn 28", "Fell twice", or nothing.</summary>
        public static string Fell(FighterTotals f) => f.falls == 0 ? "" : f.fell > 0 ? $"Fell turn {f.fell}" : $"Fell {Times(f.falls)}";

        public static string Fate(FighterTotals f, string one)
        {
            string end = f.fell > 0 ? $"Fell at turn {f.fell}" : f.fights == 1 ? "Stood to the end" : f.falls == 0 ? "Never fell" : $"Fell in {f.falls} of {f.fights} {one.ToLowerInvariant()}s";
            return f.acted == 0 ? end + ", never acted" : $"{end}, acted {Times(f.acted)}";
        }

        public static string Crits(FighterTotals f, string crit = "crit") => f.hits == 0 ? "" : $"{(f.crits == 0 ? "No" : f.crits.ToString())} {crit}{(f.crits == 1 ? "" : "s")} in {Count(f.hits, "hit")}";

        /// <summary>What their effects led to.</summary>
        public static string Did(FighterTotals f)
        {
            var s = new List<string>();
            foreach (var k in Lasting) if (f.ticks.TryGetValue(k, out var v) && v >= 0.5) s.Add($"{k} did {N(v)} damage");
            bool stun = f.gave.ContainsKey(StatusId.Stun), charm = f.gave.ContainsKey(StatusId.Charm);
            if (f.cost > 0) s.Add($"{(stun && charm ? "Stun and Charm" : charm ? "Charm" : "Stun")} cost the other side {Count(f.cost, "turn")}");
            if (f.madeMiss > 0) s.Add($"Blind made {Count(f.madeMiss, "hit")} miss");
            if (f.cleansed > 0) s.Add($"Cleansed {Count(f.cleansed, "bad effect")}");
            if (f.pushed >= 0.05) s.Add($"Took {Turns(f.pushed)} {(Turns(f.pushed) == "1" ? "turn" : "turns")} from the other side");
            if (f.gained >= 0.05) s.Add($"Gained {Turns(f.gained)} extra {(Turns(f.gained) == "1" ? "turn" : "turns")}");
            return Say(s);
        }

        /// <summary>What the effects on them led to.</summary>
        public static string Felt(FighterTotals f)
        {
            var s = new List<string>();
            foreach (var k in Lasting) if (f.fromStatus.TryGetValue(k, out var v) && v >= 0.5) s.Add($"Lost {N(v)} health to {k}");
            if (f.lost > 0) s.Add($"Lost {Count(f.lost, "turn")}");
            if (f.missed > 0) s.Add($"{Count(f.missed, "hit")} missed");
            return Say(s);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What happened to the team in one fight, gathered from its events: who fell and when, who was hit hardest, who healed or shielded.</summary>
    public sealed class FightReview
    {
        public struct Fall { public string key; public int turn; }

        public readonly List<Fall> Fell = new List<Fall>();
        public int Turns { get; private set; }
        public bool Healed { get; private set; }
        public bool Shielded { get; private set; }
        /// <summary>The team member whose hit felled the boss. Null when there was no boss, or a status finished it.</summary>
        public string LastBlow { get; private set; }

        readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        /// <summary>What everyone on both sides did, for the battle report.</summary>
        public FightTotals Totals { get; }

        readonly HashSet<string> _bosses;
        string _hitBoss;

        /// <param name="units">Everyone in the fight, at its start.</param>
        public FightReview(IEnumerable<UnitState> units)
        {
            _bosses = new HashSet<string>(units.Where(u => u.side == Side.Enemy && u.boss).Select(u => u.id));
            Totals = new FightTotals(units);
            foreach (var u in units.Where(u => u.side == Side.Ally)) _keys[u.id] = u.kind == UnitKind.Hunter ? u.defId : "echo:" + u.defId;
        }

        /// <param name="turn">The turn now, for events that carry none.</param>
        public void Note(IEnumerable<BattleEvent> events, int turn)
        {
            Totals.Note(events);
            if (turn > Turns) Turns = turn;
            foreach (var e in events)
            {
                if (e.type == EventType.Damage && e.targetId != null && _bosses.Contains(e.targetId))
                    _hitBoss = e.sourceId != null && _keys.TryGetValue(e.sourceId, out var by) ? by : null;
                if (e.type == EventType.StatusTick && _bosses.Contains(e.unitId)) _hitBoss = null; // a burn has no one's name on it
                if (e.type == EventType.Death && _bosses.Contains(e.unitId)) LastBlow = _hitBoss;
                if (e.type == EventType.Death) { if (_keys.TryGetValue(e.unitId, out var who)) Fell.Add(new Fall { key = who, turn = e.turn > 0 ? e.turn : turn }); continue; }
                if (e.targetId == null || !_keys.ContainsKey(e.targetId)) continue;
                if (e.type == EventType.Heal) Healed = true;
                else if (e.type == EventType.Shield) Shielded = true;
            }
        }

        /// <summary>Damage taken, the same number the battle report shows.</summary>
        public int Taken(string key) => (int)Math.Round(Totals.fighters.Where(f => f.side == Side.Ally && f.key == key).Sum(f => f.taken));
        /// <summary>The team member who took the most damage, or null when nobody was hit.</summary>
        public string MostHurt => Totals.fighters.Where(f => f.side == Side.Ally && f.taken > 0).OrderByDescending(f => f.taken).FirstOrDefault()?.key;
    }

    /// <summary>One thing to change before a fight: a swap, gear, or an upgrade that costs something.</summary>
    public sealed class TeamFix
    {
        public enum Kind { Shield, Heal, Type, Train, Gear, Enhance, Skill }
        public Kind kind;
        /// <summary>Who to bring in, train or dress, and who a swap takes out ("" for an empty slot).</summary>
        public string who, instead;
        /// <summary>The team slot of a swap.</summary>
        public int slot = -1;
        /// <summary>The foe's type that <see cref="Kind.Type"/> answers.</summary>
        public Affinity type;
        public bool Swap => slot >= 0;
        /// <summary>Spends gold or a skill book, so it can't be taken back.</summary>
        public bool Paid => kind == Kind.Train || kind == Kind.Enhance || kind == Kind.Skill;
        /// <summary>The worn piece to enhance.</summary>
        public string gear;
        public SkillSlot skill;
        /// <summary>The skill is paid with a book instead of gold.</summary>
        public bool book;
        /// <summary>How many levels it buys, and the gold for all of them.</summary>
        public int steps = 1, cost;
    }

    /// <summary>
    /// What a team is missing for a fight, from its types, skills and Power. Only facts, never odds. Everything is read from
    /// the hunters themselves, so a new hunter needs no extra data.
    /// </summary>
    public static class TeamAdvice
    {
        /// <summary>A hunter this much weaker than the one they replace isn't suggested.</summary>
        public const double Enough = 0.7;

        /// <summary>The type to plan for: the boss's, or the most common one. Surge when none matters.</summary>
        public static Affinity FoeType(IReadOnlyList<UnitDef> foes)
        {
            var boss = foes.FirstOrDefault(x => x.boss);
            if (boss != null) return GameData.TypeOf(boss.id);
            var most = foes.Select(x => GameData.TypeOf(x.id)).Where(a => !Affinities.IsNeutral(a)).GroupBy(a => a).OrderByDescending(g => g.Count()).FirstOrDefault();
            return most?.Key ?? Affinity.Surge;
        }

        /// <summary>
        /// The changes worth making, most useful first, each about a different thing: what is free, then upgrades the player can
        /// pay for now. Can be empty. With
        /// <paramref name="firstFree"/> it stops at the first one that costs nothing, so the slower look through the stash
        /// only runs when no swap was found.
        /// </summary>
        public static List<TeamFix> For(PlayerSave s, IReadOnlyList<UnitDef> foes, FightReview fight = null, IEnumerable<OathId> oaths = null, bool firstFree = false)
        {
            var type = FoeType(foes);
            var fixes = new List<TeamFix>();
            var team = s.team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            var free = Progression.RosterKeys(s).Where(k => !team.Contains(k) && !Expeditions.Away(s, k)).ToList();
            int Suits(string k) { var mine = GameData.TypeOf(k); return Affinities.Matchup(mine, type) - Affinities.Matchup(type, mine); }

            TeamFix Bring(TeamFix.Kind kind, IEnumerable<string> who)
            {
                // The best of them, then whoever is missed least: never the team's only shield or healer.
                var power = team.ToDictionary(k => k, k => Progression.Power(s, k));
                bool Only(string k, System.Func<PlayerSave, string, bool> can) => can(s, k) && team.Count(x => can(s, x)) == 1;
                foreach (var k in who.OrderByDescending(k => Suits(k)).ThenByDescending(k => Progression.Power(s, k)))
                {
                    int empty = s.team.IndexOf("");
                    if (empty >= 0) return new TeamFix { kind = kind, who = k, instead = "", slot = empty, type = type };
                    var outgoing = team.Where(x => !(Only(x, TeamHelp.Shields) && !TeamHelp.Shields(s, k)) && !(Only(x, TeamHelp.Heals) && !TeamHelp.Heals(s, k)))
                        .Where(x => Progression.Power(s, k) >= power[x] * Enough && Suits(x) <= Suits(k) && (kind != TeamFix.Kind.Type || Suits(x) < Suits(k)))
                        .OrderBy(Suits).ThenBy(x => power[x]).FirstOrDefault();
                    if (outgoing != null) return new TeamFix { kind = kind, who = k, instead = outgoing, slot = s.team.IndexOf(outgoing), type = type };
                }
                return null;
            }
            void Add(TeamFix f) { if (f != null && fixes.All(x => x.who != f.who || !f.Swap)) fixes.Add(f); }

            if (!team.Any(k => TeamHelp.Shields(s, k))) Add(Bring(TeamFix.Kind.Shield, free.Where(k => TeamHelp.Shields(s, k))));
            if (!team.Any(k => TeamHelp.Heals(s, k)) && oaths?.Contains(OathId.NoHealing) != true) Add(Bring(TeamFix.Kind.Heal, free.Where(k => TeamHelp.Heals(s, k))));
            if (!Affinities.IsNeutral(type)) Add(Bring(TeamFix.Kind.Type, free.Where(k => Suits(k) > 0)));

            if (firstFree && fixes.Count > 0) return fixes.Take(1).ToList();
            var dress = team.FirstOrDefault(k => Progression.BestGear(s, k).Any(g => g.equippedBy != k));
            if (dress != null) Add(new TeamFix { kind = TeamFix.Kind.Gear, who = dress });
            if (firstFree) return fixes;
            foreach (var f in Upgrades(s, team, fight, oaths)) Add(f);
            return fixes;
        }

        /// <summary>One suggestion spends at most this share of the player's gold, unless a single level costs more.</summary>
        public const double Share = 0.25;

        /// <summary>
        /// The upgrades the player can pay for now, at most one of each kind, the most added Power first. By Power and not by
        /// Power for its gold: that put a few hundred gold of small change first and left the rest of the purse unused.
        /// </summary>
        static List<TeamFix> Upgrades(PlayerSave s, List<string> team, FightReview fight, IEnumerable<OathId> oaths)
        {
            var best = new Dictionary<TeamFix.Kind, (TeamFix fix, double gain)>();
            // As many levels as fit in the share, or the first one alone when that is all the player can pay for.
            void Offer(TeamFix f, int most, Func<int, int> cost, double gainEach)
            {
                if (most < 1 || cost(0) > s.gold) return;
                f.cost = cost(0);
                while (f.steps < most && f.cost + cost(f.steps) <= s.gold * Share) f.cost += cost(f.steps++);
                double gain = gainEach * f.steps;
                if (gain > 0 && (!best.TryGetValue(f.kind, out var was) || gain > was.gain)) best[f.kind] = (f, gain);
            }

            // Whoever was hit hardest, else the lowest level.
            var train = team.Where(k => k != "kai" && Progression.LevelOf(s, k) < Progression.LevelCapOf(s, k) && Progression.TrainCost(s, k) <= s.gold);
            train = fight?.MostHurt != null ? train.OrderByDescending(fight.Taken) : train.OrderBy(k => Progression.LevelOf(s, k));
            if (train.FirstOrDefault() is string t)
            {
                int lv = Progression.LevelOf(s, t);
                Offer(new TeamFix { kind = TeamFix.Kind.Train, who = t }, Progression.LevelCapOf(s, t) - lv, n => Training.CostAt(lv + n), PowerAt(s, t, lv + 1) - PowerAt(s, t, lv));
            }

            foreach (var k in team)
            {
                foreach (var g in Progression.GearOf(s, k).Where(g => g.enhance < Gear.MaxEnhance))
                    Offer(new TeamFix { kind = TeamFix.Kind.Enhance, who = k, gear = g.id }, Gear.MaxEnhance - g.enhance, n => Gear.EnhanceCost(g, g.enhance + n), EnhanceGain(s, k, g));

                // Power leaves skills out. A level adds its bonus to one of the three moves a fighter shares their turns between.
                double skill = Progression.Power(s, k) * Battle.Rules.SkillLevelBonus / 3;
                foreach (var move in Battle.SkillsFor(Progression.UnitDefOf(s, k)).Where(x => x.slot <= SkillSlot.Ultimate))
                {
                    // The retry keeps the oaths, and these moves can't be used under them.
                    if (move.slot == SkillSlot.Ultimate && oaths?.Contains(OathId.NoUltimate) == true || move.kind == SkillKind.Heal && oaths?.Contains(OathId.NoHealing) == true) continue;
                    bool book = Progression.SkillUpgradeBlock(s, k, move.slot, true) == null;
                    if (!book && Progression.SkillUpgradeBlock(s, k, move.slot) != null) continue;
                    Offer(new TeamFix { kind = TeamFix.Kind.Skill, who = k, skill = move.slot, book = book }, 1, _ => book ? 0 : Progression.SkillUpgradeCost(s, k, move.slot), skill);
                }
            }
            return best.Values.OrderByDescending(x => x.gain).Select(x => x.fix).ToList();
        }

        /// <summary>Power, plus what it leaves out: speed and crit, at the worth auto-equip gives them (see GearWorth).</summary>
        static double PowerAt(PlayerSave s, string key, int level)
        {
            var b = Progression.BaseStats(s, key, level); var g = Gear.GearBonus(b, Progression.GearOf(s, key));
            return (b.hp + g.hp) / 10 + (b.atk + g.atk) * 2 + b.def + g.def
                + b.atk * 2 * (GearWorth.CritShare * (b.crit + g.crit) + GearWorth.SpdShare * (b.spd + g.spd) / Math.Max(1, Progression.BaseStats(s, key).spd));
        }

        static double EnhanceGain(PlayerSave s, string key, GearItem g)
        {
            int lv = Progression.LevelOf(s, key), was = g.enhance;
            double before = PowerAt(s, key, lv);
            g.enhance++;
            try { return PowerAt(s, key, lv) - before; }
            finally { g.enhance = was; }
        }

        /// <summary>Pays for a suggested upgrade. Throws, and changes nothing, when it can no longer be bought.</summary>
        public static void Buy(PlayerSave s, TeamFix f)
        {
            if (!f.Paid) throw new RulesException("Not an upgrade");
            if (s.gold < f.cost) throw new RulesException("Not enough gold");
            if (f.kind == TeamFix.Kind.Skill) { Progression.UpgradeSkill(s, f.who, f.skill, f.book); return; }
            // All the levels must still be there at the price shown, or none is bought.
            int cost = 0;
            if (f.kind == TeamFix.Kind.Train)
            {
                int lv = Progression.LevelOf(s, f.who);
                if (lv + f.steps > Progression.LevelCapOf(s, f.who)) throw new RulesException("Already at the level cap");
                for (int i = 0; i < f.steps; i++) cost += Training.CostAt(lv + i);
            }
            else
            {
                var g = s.inventory.FirstOrDefault(x => x.id == f.gear) ?? throw new RulesException("No item " + f.gear);
                if (g.enhance + f.steps > Gear.MaxEnhance) throw new RulesException("Item is at max enhance");
                for (int i = 0; i < f.steps; i++) cost += Gear.EnhanceCost(g, g.enhance + i);
            }
            if (cost != f.cost) throw new RulesException("The price has changed");
            for (int i = 0; i < f.steps; i++)
                if (f.kind == TeamFix.Kind.Train) Progression.Train(s, f.who); else Progression.Enhance(s, f.gear);
        }
    }
}

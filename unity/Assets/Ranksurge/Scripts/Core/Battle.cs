using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// The battle engine, ported from packages/battle/src/battle.ts. Pure rules: no UI, no timers, no
    /// UnityEngine. A battle is fully decided by its setup (including the seed) and the actions taken.
    /// With Options.StatusEffects off it produces the same events as the TypeScript module
    /// (checked by tools/parity).
    /// </summary>
    public sealed class Battle
    {
        public static class Rules
        {
            public const double MeterRate = 0.05;
            public const double StartMeterMax = 40;
            public const double UltStart = 30, UltPerAction = 22, UltPerHit = 5;
            /// <summary>Critical chance over 100% raises critical damage by this share of the extra.</summary>
            public const double CritOverflow = 0.5;
            public const double DamageBase = 1.8, CritMult = 1.6, VarianceMin = 0.92, VarianceSpread = 0.16, DefFactor = 0.8;
            public const double HealAtkShare = 0.2;
            public const double ShieldCap = 0.4, HealShieldCap = 0.6;
            public const double SkillLevelBonus = 0.12;
            public const double AiHealThreshold = 0.7;
            public const int MaxAllies = 4, MaxEnemies = 3, MaxTurns = 500;
            // Unity-side status effects.
            public const double AtkUp = 0.25, DefDown = 0.35, BurnShare = 0.05;
            /// <summary>Poison: share of max health lost per stack at turn start; stacks cap.</summary>
            public const double PoisonShare = 0.04;
            public const int PoisonMaxStacks = 3;
            /// <summary>Chance a boss shrugs off Charm when it lands.</summary>
            public const double CharmBossResist = 0.5;
            /// <summary>Chance that a Blinded unit's hit misses.</summary>
            public const double BlindMiss = 0.5;
            /// <summary>Extra damage a Marked unit takes from every hit.</summary>
            public const double MarkTaken = 0.25;
        }

        public sealed class Options
        {
            /// <summary>Buffs and debuffs (ATK Up, DEF Down, Burn, Stun, Charm, Poison). Off = identical to the TypeScript rules.</summary>
            public bool StatusEffects = true;
            /// <summary>
            /// Types (strong/weak damage) and enemy target choice weighted by type, low health and guards.
            /// Off = the TypeScript rule: everyone attacks the foe with the lowest health share.
            /// Parity runs turn both StatusEffects and Affinities off.
            /// </summary>
            public bool Affinities = true;
            /// <summary>The tutorial's scripted-safe fight: allies never drop below 1 HP, so it can't be lost.</summary>
            public bool AlliesHoldAtOne;

            /// <summary>The rules shared with the TypeScript module, for parity runs.</summary>
            public static Options Classic => new Options { StatusEffects = false, Affinities = false };
        }

        sealed class Status { public StatusId id; public int turns; public int stacks = 1; public double power; }

        sealed class Unit
        {
            public string id, name, defId;
            public Side side;
            public UnitKind kind;
            public bool boss;
            public int level;
            /// <summary>Hunter stars (1 to 6), so the battle can show the hunter's rank look. 0 for other units.</summary>
            public int stars;
            public double hp, maxHp, shield, atk, def, spd, crit;
            public double tm, ug;
            public bool usesCharge;
            public Affinity affinity;
            public bool guard;
            public List<SkillDef> skills;
            public int[] skillLevels;
            public int[] cd;
            public List<Status> statuses = new List<Status>();
            public bool Has(StatusId s) => statuses.Any(x => x.id == s);
            /// <summary>The Attack up on this unit, as a share of its attack.</summary>
            public double AtkUp { get { var up = statuses.FirstOrDefault(x => x.id == StatusId.AtkUp); return up == null ? 0 : Math.Max(Rules.AtkUp, up.power); } }
            /// <summary>4-piece set effects this unit's gear unlocks.</summary>
            public List<SetEffect> effects = new List<SetEffect>();
            public bool Has(SetEffect e) => effects.Contains(e);
            /// <summary>Share of absorbed damage this unit's shield sends back (a Reflect set's shield).</summary>
            public double reflect;
            /// <summary>Echo-forged perks this unit's gear unlocks.</summary>
            public List<ForgePerk> perks = new List<ForgePerk>();
            public bool Has(ForgePerk p) => perks.Contains(p);
            /// <summary>The worn weapon's infusion (see Infusion). Surge means none.</summary>
            public Affinity infusion;
            /// <summary>Duo resonance links to teammates wearing the other half of a pair.</summary>
            public List<(DuoEffect effect, Unit partner)> duo = new List<(DuoEffect, Unit)>();
            public Unit Partner(DuoEffect e) => duo.Where(x => x.effect == e && x.partner.hp > 0).Select(x => x.partner).FirstOrDefault();
            /// <summary>Kai's inherited passives (see KaiKit).</summary>
            public List<string> passives = new List<string>();
            public bool HasPassive(string p) => passives.Contains(p);
        }

        public readonly long Seed;
        public readonly IReadOnlyList<OathId> Oaths;
        public readonly Options Opts;
        readonly Rng _rng;
        readonly List<Unit> _units = new List<Unit>();
        int _turn;
        Unit _active;
        Side? _result;
        readonly List<BattleAction> _history = new List<BattleAction>();

        static readonly SkillSlot[] SlotOrder = { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate };

        public Battle(BattleSetup setup, Options options = null)
        {
            if (setup.allies.Count == 0 || setup.allies.Count > Rules.MaxAllies) throw new RulesException($"Allies must be 1 to {Rules.MaxAllies}");
            if (setup.enemies.Count == 0 || setup.enemies.Count > Rules.MaxEnemies) throw new RulesException($"Enemies must be 1 to {Rules.MaxEnemies}");
            Seed = setup.seed;
            Opts = options ?? new Options();
            Oaths = setup.oaths.Distinct().ToList();
            _rng = new Rng(setup.seed);
            double atkBonus = Core.Oaths.AttackBonus(Oaths);
            bool half = Oaths.Contains(OathId.HalfHealth);
            for (int i = 0; i < setup.allies.Count; i++) _units.Add(MakeUnit(setup.allies[i], Side.Ally, i, atkBonus, half));
            for (int i = 0; i < setup.enemies.Count; i++) _units.Add(MakeUnit(setup.enemies[i], Side.Enemy, i, 0, false));
            // Duo resonance: teammates wearing the two halves of a pair are linked for the battle.
            foreach (var (duo, x, y) in Resonance.Pair(setup.allies.Select(d => d.duos).ToList()))
            {
                _units[x].duo.Add((duo.effect, _units[y]));
                _units[y].duo.Add((duo.effect, _units[x]));
            }
        }

        /// <summary>The lowest HP a hit can leave a unit on: 1 for allies in a scripted-safe fight, else 0.</summary>
        double Floor(Unit u) => Opts.AlliesHoldAtOne && u.side == Side.Ally ? Math.Min(1, u.hp) : 0;

        public static List<SkillDef> SkillsFor(UnitDef def)
        {
            if (def.kind == UnitKind.Hunter)
            {
                if (!GameData.Hunters.TryGetValue(def.id, out var h)) throw new RulesException("Unknown hunter: " + def.id);
                return h.skills.Select(s => s.Clone()).ToList();
            }
            if (!GameData.Monsters.TryGetValue(def.id, out var m)) throw new RulesException("Unknown monster: " + def.id);
            var list = m.skills.Select(s => s.Clone()).ToList();
            bool strong = def.kind == UnitKind.Echo || (def.kind == UnitKind.Monster && def.boss);
            if (strong && !list.Any(x => x.kind == SkillKind.All))
            {
                var used = new HashSet<SkillSlot>(list.Select(x => x.slot));
                foreach (var slot in SlotOrder)
                {
                    if (used.Contains(slot)) continue;
                    var r = GameData.Rampage.Clone(); r.slot = slot; list.Add(r); break;
                }
            }
            return list;
        }

        static StatBlock StatsFor(UnitDef def) => def.kind == UnitKind.Hunter
            ? GameData.HunterStats(def.id, def.level, def.stars, def.statPoints)
            : GameData.MonsterStats(def.id, def.level, def.kind == UnitKind.Monster && def.boss, def.kind == UnitKind.Echo, def.kind == UnitKind.Echo ? def.stars : 1);

        static string NameFor(UnitDef def)
        {
            if (def.kind == UnitKind.Hunter) return GameData.Hunters[def.id].name;
            var m = GameData.Monsters[def.id];
            if (def.kind == UnitKind.Echo) return m.name + " Echo";
            return def.nameOverride ?? m.name;
        }

        /// <summary>What a critical hit multiplies damage by. Chance beyond 100% isn't lost: half of it becomes damage.</summary>
        public static double CritDamage(double critChance) => Rules.CritMult + Math.Max(0, critChance - 1) * Rules.CritOverflow;

        /// <summary>A skill that only strengthens allies: no damage, no healing, no shield. Its levels raise the Attack up it gives.</summary>
        internal static bool IsPureBuff(SkillDef sk) =>
            sk.mult == 0 && sk.value == 0 && sk.shieldValue == 0 && sk.statuses.Any(x => x.id == StatusId.AtkUp && x.onAllies);

        static StatusApply[] GrownBuffs(SkillDef sk, double k) =>
            sk.statuses.Select(x => { if (x.id == StatusId.AtkUp) x.power = Rules.AtkUp * k; return x; }).ToArray();

        /// <summary>The move that does the most: damage counts double when it hits every enemy.</summary>
        public static SkillDef StrongestMove(List<SkillDef> skills) =>
            skills.OrderByDescending(x => Math.Max(x.value, x.mult * Math.Max(1, x.hits) * (x.kind == SkillKind.All ? 2 : 1))).First();

        Unit MakeUnit(UnitDef def, Side side, int index, double atkBonus, bool halfHealth)
        {
            var raw = StatsFor(def);
            var b = def.bonus;
            double hp = raw.hp + b.hp, atk = raw.atk + b.atk, dfn = raw.def + b.def, spd = raw.spd + b.spd, crit = raw.crit + b.crit;
            var levels = def.kind != UnitKind.Monster ? def.skillLevels : null;
            var skills = SkillsFor(def);
            if (def.relic != null) { var rs = def.relic.Clone(); rs.slot = SkillSlot.Relic; skills.Add(rs); }
            var passives = def.passives ?? new List<string>();
            // Kai's inherited moves: extra skills, and Tether Storm grown into Hollow Sunfall (see KaiKit).
            if (def.extraSkills != null) foreach (var x in def.extraSkills) if (x != null && !skills.Any(k => k.slot == x.slot)) skills.Add(x.Clone());
            if (passives.Contains(KaiKit.Sunfall))
            {
                int ui = skills.FindIndex(k => k.slot == SkillSlot.Ultimate);
                if (ui >= 0) skills[ui] = KaiKit.HollowSunfall.Clone();
            }
            var perks = def.perks ?? new List<ForgePerk>();
            foreach (var sk in skills)
            {
                if (perks.Contains(ForgePerk.Cleave) && sk.slot == SkillSlot.Basic)
                    sk.statuses = sk.statuses.Append(new StatusApply { id = StatusId.Burn, turns = EchoForge.BurnTurns, chance = EchoForge.BurnChance }).ToArray();
                if (perks.Contains(ForgePerk.Howl) && sk.slot == SkillSlot.Skill && sk.kind != SkillKind.Heal && (sk.kind != SkillKind.Shield || sk.mult != 0))
                    sk.push = sk.push > 0 ? sk.push * EchoForge.HowlPushMult : EchoForge.HowlPush;
                if (perks.Contains(ForgePerk.Rally) && sk.slot == SkillSlot.Ultimate)
                    sk.statuses = sk.statuses.Append(new StatusApply { id = StatusId.AtkUp, turns = EchoForge.RallyTurns, chance = 1, onAllies = true }).ToArray();
            }
            var lvls = new int[skills.Count];
            var strongest = def.kind == UnitKind.Echo && def.stars >= EchoRank.MaxTier ? StrongestMove(skills) : null;
            for (int i = 0; i < skills.Count; i++)
            {
                var sk = skills[i];
                // Inherited skills grow with Kai's skill level.
                int li = sk.slot >= SkillSlot.Inherit1 ? (int)SkillSlot.Skill : (int)sk.slot;
                int lv = levels != null && levels.Length > li ? levels[li] : 1;
                double k = 1 + Rules.SkillLevelBonus * (lv - 1);
                if (sk == strongest) k *= EchoRank.SwornMult;
                if (IsPureBuff(sk)) sk.statuses = GrownBuffs(sk, k);
                sk.mult = sk.mult != 0 ? sk.mult * k : 0;
                sk.value = sk.value != 0 ? sk.value * k : 0;
                sk.shieldValue *= k;
                lvls[i] = lv;
            }
            double maxHp = JsMath.Round(hp);
            bool usesCharge = def.kind == UnitKind.Hunter;
            var cd = new int[skills.Count];
            // A Relic starts half charged, so it can't open every fight.
            int ri = skills.FindIndex(x => x.slot == SkillSlot.Relic);
            if (ri >= 0) cd[ri] = Math.Max(1, skills[ri].cooldown / 2);
            // Kai's inherited skills start half charged too, staggered so they don't all open every fight.
            for (int i = 0; i < skills.Count; i++)
                if (skills[i].slot >= SkillSlot.Inherit1) cd[i] = Math.Max(1, skills[i].cooldown / 2) + (skills[i].slot - SkillSlot.Inherit1) % 2;
            return new Unit
            {
                id = (side == Side.Ally ? "a" : "e") + index,
                name = NameFor(def),
                side = side,
                kind = def.kind,
                defId = def.id,
                boss = def.kind == UnitKind.Monster && def.boss,
                level = def.level,
                stars = def.kind == UnitKind.Hunter || def.kind == UnitKind.Echo ? def.stars : 0,
                hp = halfHealth ? JsMath.Round(maxHp * 0.5) : maxHp,
                maxHp = maxHp,
                shield = 0,
                atk = JsMath.Round(atk * (1 + atkBonus)),
                def = JsMath.Round(dfn),
                spd = spd,
                crit = crit,
                tm = _rng.Next() * Rules.StartMeterMax + (perks.Contains(ForgePerk.RiftStep) ? EchoForge.RiftStepMeter : 0),
                ug = usesCharge ? Math.Max(def.startCharge, Rules.UltStart + (def.stars >= Ascension.AwakenAt ? Ascension.AwakenedUltStart : 0)) : 0,
                usesCharge = usesCharge,
                skills = skills,
                skillLevels = lvls,
                cd = cd,
                affinity = GameData.TypeOf(def.id),
                guard = (def.kind == UnitKind.Hunter && GameData.IsGuard(def.id)) || perks.Contains(ForgePerk.Taunt),
                perks = new List<ForgePerk>(perks),
                effects = def.setEffects != null ? new List<SetEffect>(def.setEffects) : new List<SetEffect>(),
                infusion = def.infusion,
                passives = new List<string>(passives),
            };
        }

        // ---------- reading ----------

        public int Turn => _turn;
        public string ActiveId => _active?.id;
        public Side? Outcome => _result;
        public IReadOnlyList<BattleAction> Actions => _history;

        public List<UnitState> Units => _units.Select(View).ToList();
        public UnitState GetUnit(string id) => View(Find(id));

        /// <summary>Predicts the next n actors without changing the battle.</summary>
        public List<string> TurnOrder(int n = 7)
        {
            var sim = _units.Where(u => u.hp > 0).Select(u => new SimEntry { u = u, tm = u.tm }).ToList();
            var outList = new List<string>();
            if (_active != null) outList.Add(_active.id);
            int guard = 0;
            while (outList.Count < n && sim.Count > 0 && guard++ < 100000)
            {
                var a = PickReady(sim, s => s.tm);
                if (a != null) { a.tm -= 100; outList.Add(a.u.id); continue; }
                foreach (var s in sim) s.tm += s.u.spd * Rules.MeterRate;
            }
            return outList;
        }

        sealed class SimEntry { public Unit u; public double tm; }

        // ---------- playing ----------

        /// <summary>Starts the next turn and returns whose it is, or null if the battle is over.</summary>
        public string NextActor() => NextActor(null);

        /// <summary>
        /// Same as NextActor, and appends any start-of-turn events (burn ticks, stuns, expiries).
        /// A stunned unit loses its turn: its turn ends inside this call and the next actor is returned.
        /// </summary>
        public string NextActor(List<BattleEvent> startEvents)
        {
            while (true)
            {
                if (_result != null) return null;
                if (_active != null) return _active.id;
                var alive = _units.Where(u => u.hp > 0).ToList();
                Unit a;
                while ((a = PickReady(alive, u => u.tm)) == null) foreach (var u in alive) u.tm += u.spd * Rules.MeterRate;
                a.tm -= 100;
                for (int i = 0; i < a.cd.Length; i++) a.cd[i] = Math.Max(0, a.cd[i] - 1);
                _turn++;
                _active = a;
                if (!Opts.StatusEffects || a.statuses.Count == 0) return a.id;

                var ev = startEvents ?? new List<BattleEvent>();
                // Burn ticks at the start of the burning unit's turn.
                var burn = a.statuses.FirstOrDefault(s => s.id == StatusId.Burn);
                if (burn != null)
                {
                    double d = JsMath.Round(a.maxHp * Rules.BurnShare * MarkMult(a));
                    a.hp = Math.Max(Floor(a), a.hp - d);
                    ev.Add(new BattleEvent { type = EventType.StatusTick, turn = _turn, unitId = a.id, status = StatusId.Burn, amount = (int)d, hp = a.hp, shield = a.shield });
                    if (a.hp <= 0)
                    {
                        ev.Add(new BattleEvent { type = EventType.Death, turn = _turn, unitId = a.id });
                        _active = null;
                        CheckEnd(ev);
                        continue;
                    }
                }
                // Poison ticks too, harder per stack.
                var poison = a.statuses.FirstOrDefault(s => s.id == StatusId.Poison);
                if (poison != null)
                {
                    double d = JsMath.Round(a.maxHp * Rules.PoisonShare * Math.Max(1, poison.stacks) * MarkMult(a));
                    a.hp = Math.Max(Floor(a), a.hp - d);
                    ev.Add(new BattleEvent { type = EventType.StatusTick, turn = _turn, unitId = a.id, status = StatusId.Poison, stacks = poison.stacks, amount = (int)d, hp = a.hp, shield = a.shield });
                    if (a.hp <= 0)
                    {
                        ev.Add(new BattleEvent { type = EventType.Death, turn = _turn, unitId = a.id });
                        _active = null;
                        CheckEnd(ev);
                        continue;
                    }
                }
                // Stun and Charm both cost the unit its turn.
                if (a.Has(StatusId.Stun) || a.Has(StatusId.Charm))
                {
                    var why = a.Has(StatusId.Stun) ? StatusId.Stun : StatusId.Charm;
                    ev.Add(new BattleEvent { type = EventType.Stunned, unitId = a.id, turn = _turn, status = why });
                    TickStatuses(a, ev);
                    _active = null;
                    CheckEnd(ev);
                    continue;
                }
                return a.id;
            }
        }

        string _focus;

        /// <summary>
        /// The enemy the player marked for their hunters to focus. Auto hunters aim single-target skills at it until it
        /// falls or the mark is cleared. Null when nothing is marked or the marked enemy is down.
        /// </summary>
        public string Focus
        {
            get
            {
                var u = _focus != null ? _units.FirstOrDefault(x => x.id == _focus) : null;
                return u != null && u.hp > 0 ? u.id : null;
            }
            set
            {
                if (value == null) { _focus = null; return; }
                var u = Find(value);
                if (u.side != Side.Enemy) throw new RulesException("Only an enemy can be the focus target");
                _focus = u.hp > 0 ? u.id : null;
            }
        }

        /// <summary>The order the built-in AI tries skills in: ultimate, Kai's inherited skills (newest first), the Relic, then the skill.</summary>
        public static readonly SkillSlot[] AutoOrder = { SkillSlot.Ultimate, SkillSlot.Inherit4, SkillSlot.Inherit3, SkillSlot.Inherit2, SkillSlot.Inherit1, SkillSlot.Relic, SkillSlot.Skill };

        /// <summary>The action the built-in AI would take for this unit now (Auto and enemies).</summary>
        public BattleAction AutoAction(string actorId)
        {
            var a = Find(actorId);
            string target = a.side == Side.Ally ? Focus : null;
            bool hurt = _units.Any(u => u.side == a.side && u.hp > 0 && u.hp / u.maxHp < Rules.AiHealThreshold);
            foreach (var slot in AutoOrder)
            {
                int i = a.skills.FindIndex(s => s.slot == slot);
                if (i < 0 || !Ready(a, i)) continue;
                if (a.skills[i].kind == SkillKind.Heal && !hurt) continue;
                return new BattleAction(actorId, slot, a.skills[i].kind == SkillKind.Single ? target : null);
            }
            return new BattleAction(actorId, SkillSlot.Basic, target);
        }

        /// <summary>Resolves the active unit's action and returns what happened, in order.</summary>
        public List<BattleEvent> Act(BattleAction action)
        {
            if (_result != null) throw new RulesException("Battle is over");
            if (_active == null) throw new RulesException("No active unit: call NextActor() first");
            if (action.actorId != _active.id) throw new RulesException($"It is {_active.id}'s turn, not {action.actorId}'s");
            var a = _active;
            int i = a.skills.FindIndex(s => s.slot == action.skill);
            if (i < 0) throw new RulesException($"{a.name} has no {action.skill}");
            if (!Ready(a, i)) throw new RulesException($"{a.name}'s {action.skill} is not ready");
            _history.Add(action);

            var s = a.skills[i];
            var ev = new List<BattleEvent> { new BattleEvent { type = EventType.Turn, turn = _turn, unitId = a.id } };
            var foes = _units.Where(u => u.side != a.side && u.hp > 0).ToList();
            var friends = _units.Where(u => u.side == a.side && u.hp > 0).ToList();

            Unit tgt = action.targetId != null ? _units.FirstOrDefault(u => u.id == action.targetId) : null;
            if (tgt == null || tgt.hp <= 0 || tgt.side == a.side) tgt = Opts.Affinities ? ChooseTarget(a, foes) : LowestShare(foes);

            bool isUlt = s.slot == SkillSlot.Ultimate && a.usesCharge;
            if (s.cooldown > 0) a.cd[i] = s.cooldown;
            if (isUlt) a.ug = 0;
            else if (a.usesCharge) a.ug = Math.Min(100, a.ug + Rules.UltPerAction);

            List<Unit> targets = s.kind == SkillKind.Single ? new List<Unit> { tgt }
                : s.kind == SkillKind.All || (s.kind == SkillKind.Shield && s.mult != 0) ? foes : friends;
            if (isUlt) ev.Add(new BattleEvent { type = EventType.Ultimate, unitId = a.id, skillName = s.name, fx = s.fx });
            ev.Add(new BattleEvent
            {
                type = EventType.Skill, unitId = a.id, skill = s.slot, skillName = s.name, kind = s.kind, fx = s.fx, ranged = s.ranged,
                targetIds = targets.Select(t => t.id).ToList(),
            });

            _resolving = s;
            double atk = a.atk * (Opts.StatusEffects ? 1 + a.AtkUp : 1);
            var hitUnits = new List<Unit>();
            bool surged = false;
            void GainMeter(Unit u, double amount)
            {
                double before = u.tm;
                u.tm = Math.Min(100, u.tm + amount);
                ev.Add(new BattleEvent { type = EventType.TurnMeterPush, sourceId = a.id, targetId = u.id, amountF = -amount / 100, gained = Math.Max(0, u.tm - before) / 100, turnMeter = u.tm / 100 });
            }
            void Burn(Unit t, int turns)
            {
                var burn = t.statuses.FirstOrDefault(x => x.id == StatusId.Burn);
                if (burn != null) burn.turns = Math.Max(burn.turns, turns);
                else t.statuses.Add(new Status { id = StatusId.Burn, turns = turns });
                ev.Add(new BattleEvent { type = EventType.StatusAdded, unitId = t.id, sourceId = a.id, status = StatusId.Burn, turns = turns });
            }
            void Hit(Unit t, double mult)
            {
                // Blind: the hit may miss. Rolled only while Blinded, so every other battle's rolls stay the same.
                if (Opts.StatusEffects && a.Has(StatusId.Blind) && _rng.Next() < Rules.BlindMiss)
                {
                    ev.Add(new BattleEvent { type = EventType.Damage, sourceId = a.id, targetId = t.id, amount = 0, miss = true, hp = t.hp, shield = t.shield, fx = s.fx });
                    return;
                }
                bool crit = _rng.Next() < a.crit;
                bool wasAlive = t.hp > 0;
                double variance = Rules.VarianceMin + _rng.Next() * Rules.VarianceSpread;
                double tdef = t.def * (Opts.StatusEffects && t.Has(StatusId.DefDown) ? 1 - Rules.DefDown : 1) * (a.HasPassive(KaiKit.Riftwalk) ? 1 - KaiKit.RiftwalkPierce : 1);
                int matchup = Opts.Affinities ? Affinities.Matchup(a.affinity, t.affinity) : 0;
                double typeMult = matchup > 0 ? Affinities.StrongMult : matchup < 0 ? Affinities.WeakMult : 1;
                double exec = (a.Has(SetEffect.Execute) && t.hp / t.maxHp < GearSets.ExecuteBelow ? GearSets.ExecuteMult : 1)
                    * (a.HasPassive(KaiKit.Hunger) && t.hp / t.maxHp < KaiKit.HungerBelow ? KaiKit.HungerMult : 1);
                double d = JsMath.Round(Rules.DamageBase * atk * mult * (crit ? CritDamage(a.crit) : 1) * variance * typeMult * exec * (t.Has(ForgePerk.Chitin) ? EchoForge.ChitinTaken : 1) * (t.Partner(DuoEffect.GuardLink) != null ? Resonance.GuardLinkTaken : 1) * MarkMult(t) * MarkedBonus(t) * (100 / (100 + tdef * Rules.DefFactor)));
                double absorbed = Math.Min(t.shield, d);
                t.shield -= absorbed;
                t.hp = Math.Max(Floor(t), t.hp - (d - absorbed));
                if (t.usesCharge) t.ug = Math.Min(100, t.ug + Rules.UltPerHit);
                ev.Add(new BattleEvent { type = EventType.Damage, sourceId = a.id, targetId = t.id, amount = (int)d, crit = crit, matchup = matchup, absorbed = absorbed, hp = t.hp, shield = t.shield, fx = s.fx });
                hitUnits.Add(t);
                // Reflect: the shield sends back a share of what it absorbed, also on the hit that breaks it.
                if (absorbed > 0 && t.reflect > 0 && a.hp > 0)
                {
                    double back = JsMath.Round(absorbed * t.reflect * MarkMult(a));
                    a.hp = Math.Max(Floor(a), a.hp - back);
                    ev.Add(new BattleEvent { type = EventType.Damage, sourceId = t.id, targetId = a.id, amount = (int)back, hp = a.hp, shield = a.shield, fx = "shield" });
                }
                if (t.shield <= 0) t.reflect = 0;
                // Duo resonance: crits surge both partners' turn bars (once per action); kills heal both.
                if (crit && !surged && a.hp > 0 && a.Partner(DuoEffect.CritSurge) is Unit cp)
                {
                    surged = true;
                    GainMeter(a, Resonance.CritSurgeMeter);
                    GainMeter(cp, Resonance.CritSurgeMeter);
                }
                if (wasAlive && t.hp <= 0 && a.hp > 0 && a.Partner(DuoEffect.BloodOath) is Unit op)
                    foreach (var u in new[] { a, op })
                    {
                        double h = JsMath.Round(u.maxHp * Resonance.BloodOathHeal);
                        u.hp = Math.Min(u.maxHp, u.hp + h);
                        ev.Add(new BattleEvent { type = EventType.Heal, sourceId = a.id, targetId = u.id, amount = (int)h, hp = u.hp });
                    }
                if (t.hp <= 0 && a.Has(ForgePerk.Hunger) && a.hp > 0)
                {
                    double h = JsMath.Round(a.maxHp * EchoForge.HungerHeal);
                    a.hp = Math.Min(a.maxHp, a.hp + h);
                    ev.Add(new BattleEvent { type = EventType.Heal, sourceId = a.id, targetId = a.id, amount = (int)h, hp = a.hp });
                }
                if (a.Has(SetEffect.Leech) && a.hp > 0 && d > absorbed)
                {
                    double h = JsMath.Round((d - absorbed) * GearSets.LeechShare);
                    a.hp = Math.Min(a.maxHp, a.hp + h);
                    ev.Add(new BattleEvent { type = EventType.Heal, sourceId = a.id, targetId = a.id, amount = (int)h, hp = a.hp });
                }
                if (crit && Opts.StatusEffects && a.Has(SetEffect.Ignite) && t.hp > 0) Burn(t, GearSets.IgniteTurns);
                // Infused weapons: Ember may set the target burning, Frost pushes its turn bar back.
                if (a.infusion == Affinity.Ember && Opts.StatusEffects && t.hp > 0 && _rng.Next() < Infusion.EmberChance) Burn(t, Infusion.EmberTurns);
                if (a.infusion == Affinity.Frost && t.hp > 0 && t.tm > 0)
                {
                    double before = t.tm;
                    t.tm = Math.Max(0, t.tm - Infusion.FrostPush);
                    ev.Add(new BattleEvent { type = EventType.TurnMeterPush, sourceId = a.id, targetId = t.id, amountF = (before - t.tm) / 100, turnMeter = t.tm / 100 });
                }
                if (s.push != 0)
                {
                    double before = t.tm;
                    t.tm = Math.Max(0, t.tm - s.push);
                    ev.Add(new BattleEvent { type = EventType.TurnMeterPush, sourceId = a.id, targetId = t.id, amountF = (before - t.tm) / 100, turnMeter = t.tm / 100 });
                }
            }
            void ShieldAll(double share, double cap, Func<Unit, double> baseOf)
            {
                foreach (var t in friends)
                {
                    double v = JsMath.Round(baseOf(t) * share);
                    t.shield = Math.Min(t.maxHp * cap, t.shield + v);
                    if (a.Has(SetEffect.Reflect)) t.reflect = GearSets.ReflectShare;
                    ev.Add(new BattleEvent { type = EventType.Shield, sourceId = a.id, targetId = t.id, amount = (int)v, shield = t.shield });
                }
            }

            if (s.kind == SkillKind.Single)
            {
                // Multi-strike skills (Tamsin's Burst Mode) hit the same target again while it stands.
                for (int h = 0; h < Math.Max(1, s.hits); h++)
                {
                    if (h > 0 && (tgt.hp <= 0 || a.hp <= 0)) break;
                    Hit(tgt, s.mult != 0 ? s.mult : 1);
                }
                // A kit chain (Brix's Runner Slash) jumps to a second enemy now and then.
                if (s.chainChance > 0 && a.hp > 0 && _rng.Next() < s.chainChance)
                {
                    var hop = foes.Where(f => f != tgt && f.hp > 0).OrderByDescending(f => f.hp / f.maxHp).FirstOrDefault();
                    if (hop != null) Hit(hop, (s.mult != 0 ? s.mult : 1) * s.chainShare);
                }
                // Chain is for basics and skills: ultimates and Relic shots don't chain.
                if (a.Has(SetEffect.Chain) && a.hp > 0 && (s.slot == SkillSlot.Basic || s.slot == SkillSlot.Skill))
                {
                    // The chain jumps to the healthiest other enemy, so it never steals a finishing blow.
                    var next = foes.Where(f => f != tgt && f.hp > 0).OrderByDescending(f => f.hp / f.maxHp).FirstOrDefault();
                    if (next != null) Hit(next, (s.mult != 0 ? s.mult : 1) * GearSets.ChainShare);
                }
                // A Storm-infused weapon arcs a small hit to a second enemy.
                if (a.infusion == Affinity.Storm && a.hp > 0)
                {
                    var others = foes.Where(f => f != tgt && f.hp > 0).ToList();
                    if (others.Count > 0) Hit(others[_rng.Int(others.Count)], (s.mult != 0 ? s.mult : 1) * Infusion.StormShare);
                }
            }
            // An attacker that falls to reflected damage stops hitting the rest of the targets.
            else if (s.kind == SkillKind.All) { foreach (var t in foes) { if (a.hp <= 0) break; Hit(t, s.mult != 0 ? s.mult : 1); } }
            else if (s.kind == SkillKind.Heal)
            {
                foreach (var t in friends)
                {
                    double h = JsMath.Round(t.maxHp * s.value + a.atk * Rules.HealAtkShare);
                    t.hp = Math.Min(t.maxHp, t.hp + h);
                    ev.Add(new BattleEvent { type = EventType.Heal, sourceId = a.id, targetId = t.id, amount = (int)h, hp = t.hp });
                    // The Cleanse set and every Radiant healer remove one bad status from each ally healed.
                    if (a.Has(SetEffect.Cleanse) || (Opts.StatusEffects && a.affinity == Affinity.Radiant))
                    {
                        var bad = t.statuses.FirstOrDefault(x => IsDebuff(x.id));
                        if (bad != null)
                        {
                            t.statuses.Remove(bad);
                            ev.Add(new BattleEvent { type = EventType.StatusExpired, unitId = t.id, sourceId = a.id, status = bad.id }); // a source only when someone took it off
                        }
                    }
                }
                if (s.shieldValue != 0) ShieldAll(s.shieldValue, Rules.HealShieldCap, t => t.maxHp);
            }
            else
            {
                // The prototype sizes team shields from the caster's max health. A zero-value one is a pure team buff.
                if (s.value > 0) ShieldAll(s.value, Rules.ShieldCap, _ => a.maxHp);
                if (s.mult != 0) foreach (var t in foes) { if (a.hp <= 0) break; Hit(t, s.mult); }
            }

            // Status effects (Unity-side). Rolled after all hits so damage rolls match the shared rules.
            if (Opts.StatusEffects && s.statuses.Length > 0)
            {
                foreach (var st in s.statuses)
                {
                    // A heal that hits nobody puts its enemy statuses on every enemy (Amara's Heartstring Philter).
                    var receivers = st.onAllies ? friends : s.kind == SkillKind.Heal && hitUnits.Count == 0 ? foes
                        : st.oneFoe && hitUnits.Count == 0 ? (tgt.side != a.side ? new List<Unit> { tgt } : foes.Take(1).ToList())
                        : hitUnits.Distinct().ToList();
                    foreach (var t in receivers)
                    {
                        if (t.hp <= 0) continue;
                        if (st.ifMarked && !t.Has(StatusId.Mark)) continue;
                        double chance = t.boss && st.bossChance > 0 ? st.bossChance : st.chance;
                        if (chance < 1 && _rng.Next() >= chance) continue;
                        if (st.id == StatusId.Charm && t.boss && _rng.Next() < Rules.CharmBossResist) continue;
                        var existing = t.statuses.FirstOrDefault(x => x.id == st.id);
                        // A unit's own turn ticks its statuses, so a self-buff needs one extra turn to last.
                        int turns = st.turns + (t == a ? 1 : 0);
                        int add = Math.Max(1, st.stacks);
                        int stacks;
                        if (existing != null)
                        {
                            existing.turns = Math.Max(existing.turns, turns);
                            existing.power = Math.Max(existing.power, st.power);
                            if (st.id == StatusId.Poison) existing.stacks = Math.Min(Rules.PoisonMaxStacks, existing.stacks + add);
                            stacks = existing.stacks;
                        }
                        else
                        {
                            stacks = st.id == StatusId.Poison ? Math.Min(Rules.PoisonMaxStacks, add) : 1;
                            t.statuses.Add(new Status { id = st.id, turns = turns, stacks = stacks, power = st.power });
                        }
                        ev.Add(new BattleEvent { type = EventType.StatusAdded, unitId = t.id, sourceId = a.id, status = st.id, turns = st.turns, stacks = stacks });
                    }
                }
            }

            foreach (var t in foes.Append(a))
                if (t.hp <= 0 && !ev.Any(e => e.type == EventType.Death && e.unitId == t.id))
                    ev.Add(new BattleEvent { type = EventType.Death, turn = _turn, unitId = t.id });
            if (isUlt && a.Has(SetEffect.Momentum) && a.hp > 0)
            {
                double before = a.tm;
                a.tm = Math.Min(100, a.tm + GearSets.MomentumMeter);
                ev.Add(new BattleEvent { type = EventType.TurnMeterPush, sourceId = a.id, targetId = a.id, amountF = -GearSets.MomentumMeter / 100, gained = Math.Max(0, a.tm - before) / 100, turnMeter = a.tm / 100 });
            }

            if (isUlt && a.hp > 0 && a.Partner(DuoEffect.RallyCall) is Unit rp) GainMeter(rp, Resonance.RallyCallMeter);
            // Kit turn-meter extras: Nikolai fills the whole team's meters (his own too), Brix his own.
            if (s.allyMeter > 0 && a.hp > 0) foreach (var f in friends) if (f.hp > 0) GainMeter(f, s.allyMeter);
            if (s.selfMeter > 0 && a.hp > 0) GainMeter(a, s.selfMeter);
            _resolving = null;

            if (Opts.StatusEffects) TickStatuses(a, ev);
            _active = null;
            CheckEnd(ev);
            return ev;
        }

        void TickStatuses(Unit a, List<BattleEvent> ev)
        {
            for (int k = a.statuses.Count - 1; k >= 0; k--)
            {
                var st = a.statuses[k];
                st.turns--;
                if (st.turns <= 0)
                {
                    a.statuses.RemoveAt(k);
                    ev.Add(new BattleEvent { type = EventType.StatusExpired, unitId = a.id, status = st.id });
                }
            }
        }

        void CheckEnd(List<BattleEvent> ev)
        {
            if (_result != null) return;
            bool allyAlive = _units.Any(u => u.side == Side.Ally && u.hp > 0);
            bool enemyAlive = _units.Any(u => u.side == Side.Enemy && u.hp > 0);
            if (!enemyAlive) _result = Side.Ally;
            else if (!allyAlive || _turn >= Rules.MaxTurns) _result = Side.Enemy;
            if (_result != null) ev.Add(new BattleEvent { type = EventType.End, turn = _turn, winner = _result.Value });
        }

        // ---------- internals ----------

        Unit Find(string id) => _units.FirstOrDefault(x => x.id == id) ?? throw new RulesException("Unknown unit: " + id);

        BlockedBy Blocked(Unit a, int i)
        {
            var s = a.skills[i];
            if (a.side == Side.Ally && Oaths.Contains(OathId.NoHealing) && s.kind == SkillKind.Heal) return BlockedBy.Oath;
            if (a.side == Side.Ally && Oaths.Contains(OathId.NoUltimate) && s.slot == SkillSlot.Ultimate) return BlockedBy.Oath;
            if (s.slot == SkillSlot.Ultimate && a.usesCharge) return a.ug >= 100 ? BlockedBy.None : BlockedBy.Charge;
            return a.cd[i] == 0 ? BlockedBy.None : BlockedBy.Cooldown;
        }

        bool Ready(Unit a, int i) => i >= 0 && i < a.skills.Count && Blocked(a, i) == BlockedBy.None;

        UnitState View(Unit u)
        {
            var v = new UnitState
            {
                id = u.id, name = u.name, side = u.side, kind = u.kind, defId = u.defId, boss = u.boss, level = u.level,
                hp = u.hp, maxHp = (int)u.maxHp, shield = u.shield, atk = (int)u.atk, def = (int)u.def, spd = u.spd, crit = u.crit,
                turnMeter = Math.Min(1, u.tm / 100), ultCharge = u.usesCharge ? u.ug / 100 : 0, alive = u.hp > 0,
                affinity = u.affinity, guard = u.guard, stars = u.stars, atkUp = u.AtkUp,
            };
            for (int i = 0; i < u.skills.Count; i++)
            {
                var s = u.skills[i];
                var b = Blocked(u, i);
                v.skills.Add(new SkillInfo
                {
                    id = s.slot, name = s.name, description = s.description, kind = s.kind, picksEnemy = s.kind == SkillKind.Single || s.statuses.Any(st => st.oneFoe), fx = s.fx, level = u.skillLevels[i], cooldown = s.cooldown,
                    cooldownLeft = u.cd[i], ready = b == BlockedBy.None, blockedBy = b, ranged = s.ranged,
                });
            }
            foreach (var st in u.statuses) v.statuses.Add(new StatusState { id = st.id, turns = st.turns, stacks = st.stacks });
            return v;
        }

        static T PickReady<T>(List<T> list, Func<T, double> tm) where T : class
        {
            T best = null;
            foreach (var x in list) if (tm(x) >= 100 && (best == null || tm(x) > tm(best))) best = x;
            return best;
        }

        /// <summary>Mark: a Marked unit takes more damage from every source (hits, Burn and Poison ticks, reflected damage).</summary>
        double MarkMult(Unit u) => Opts.StatusEffects && u.Has(StatusId.Mark) ? 1 + Rules.MarkTaken : 1;
        // The skill being resolved, for kit extras read inside Hit (Jola's bonus against Marked targets).
        SkillDef _resolving;
        double MarkedBonus(Unit u) => _resolving != null && _resolving.markedBonus > 0 && Opts.StatusEffects && u.Has(StatusId.Mark) ? 1 + _resolving.markedBonus : 1;

        /// <summary>Statuses a cleanse can remove (it takes the oldest one the unit has).</summary>
        public static bool IsDebuff(StatusId id) =>
            id == StatusId.Stun || id == StatusId.Charm || id == StatusId.Poison || id == StatusId.Burn || id == StatusId.DefDown
            || id == StatusId.Blind || id == StatusId.Mark;

        /// <summary>
        /// How much the attacker wants to hit this foe: type advantage, low health (a finishing blow pulls hardest)
        /// and guards. Never below a small floor, so every foe stays possible.
        /// </summary>
        public static double TargetWeight(Affinity attacker, Affinity defender, double healthShare, bool guard)
        {
            int m = Affinities.Matchup(attacker, defender);
            double w = 1.0;
            if (m > 0) w += 2.0;
            w += (1 - healthShare) * 2.5;
            if (healthShare < 0.35) w += 1.5;
            if (guard) w += 1.2;
            if (m < 0) w *= 0.5;
            return Math.Max(0.15, w);
        }

        /// <summary>
        /// Default single target. Enemies roll among the foes, weighted by TargetWeight, so they spread
        /// their attacks but favour weak types, the wounded and guards. Allies on Auto take the best weight.
        /// </summary>
        Unit ChooseTarget(Unit a, List<Unit> foes)
        {
            if (foes.Count == 1) return foes[0];
            bool riftwalk = a.HasPassive(KaiKit.Riftwalk);
            var w = foes.Select(t => TargetWeight(a.affinity, t.affinity, Math.Min(1, (t.hp + t.shield) / t.maxHp), t.guard && !riftwalk)).ToList();
            if (a.side == Side.Ally)
            {
                int best = 0;
                for (int i = 1; i < foes.Count; i++) if (w[i] > w[best] + 1e-9) best = i;
                return foes[best];
            }
            double total = w.Sum(), x = _rng.Next() * total;
            for (int i = 0; i < foes.Count; i++) { x -= w[i]; if (x < 0) return foes[i]; }
            return foes[foes.Count - 1];
        }

        static Unit LowestShare(List<Unit> list)
        {
            Unit best = null;
            foreach (var u in list) if (best == null || u.hp / u.maxHp < best.hp / best.maxHp) best = u;
            return best;
        }

        // ---------- helpers ----------

        public sealed class Result
        {
            public Side winner;
            public int turns, allyActions, ultimates;
            public List<BattleEvent> events = new List<BattleEvent>();
            /// <summary>Everyone as the fight began, for <see cref="FightTotals"/>.</summary>
            public List<UnitState> units;
        }

        /// <summary>Runs a battle to the end on Auto (balance tests, skip, simulations).</summary>
        public static Result Run(BattleSetup setup, Options opts = null, Func<Battle, string, BattleAction?> choose = null)
        {
            var b = new Battle(setup, opts);
            var r = new Result { units = b.Units };
            string id;
            while ((id = b.NextActor(r.events)) != null)
            {
                var action = choose?.Invoke(b, id) ?? b.AutoAction(id);
                var ev = b.Act(action);
                if (b.Find(id).side == Side.Ally) r.allyActions++;
                if (ev.Any(e => e.type == EventType.Ultimate)) r.ultimates++;
                r.events.AddRange(ev);
            }
            r.winner = b.Outcome.Value;
            r.turns = b.Turn;
            return r;
        }
    }
}

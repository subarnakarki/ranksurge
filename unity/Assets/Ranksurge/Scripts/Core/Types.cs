using System.Globalization;
using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    public enum Side { Ally, Enemy }
    /// <summary>Inherit1 to Inherit4: Kai's inherited skills (see KaiKit). New slots go at the end.</summary>
    public enum SkillSlot { Basic = 0, Skill = 1, Ultimate = 2, Relic = 3, Inherit1 = 4, Inherit2 = 5, Inherit3 = 6, Inherit4 = 7 }
    public enum HunterRank { D, C, B, A, S }
    public enum UnitKind { Hunter, Monster, Echo }

    /// <summary>single: one enemy. all: every enemy. heal: every ally (optional shield). shield: every ally (optionally also hits every enemy).</summary>
    public enum SkillKind { Single, All, Heal, Shield }

    /// <summary>
    /// Charm: the unit loses its turn (bosses resist half the time). Poison: stacks up to 3, each stack hurts at turn start.
    /// Blind: the unit's hits have a chance to miss (Battle.Rules.BlindMiss). Mark: the unit takes more damage from every
    /// source (Battle.Rules.MarkTaken). New statuses go at the end so saved and logged values keep their meaning.
    /// </summary>
    public enum StatusId { None, AtkUp, DefDown, Burn, Stun, Charm, Poison, Blind, Mark }

    /// <summary>
    /// Hunter and monster types. Ember beats Frost, Frost beats Storm, Storm beats Ember.
    /// Radiant and Umbral are a pair: each is strong against the other and neutral to every other type.
    /// Surge, Charm and Venom have no strength or weakness: Charm and Venom get their edge from statuses instead
    /// (Charm skips turns, Venom stacks Poison). Radiant heals cleanse, Radiant skills Blind; Umbral skills Mark.
    /// New types go at the end: saves index infusion cores by type (see Infusion).
    /// Unity-side addition (see Battle.Options.Affinities).
    /// </summary>
    public enum Affinity { Surge, Ember, Frost, Storm, Charm, Venom, Radiant, Umbral }

    public static class Affinities
    {
        public const double StrongMult = 1.3, WeakMult = 0.8;

        /// <summary>No strength or weakness at all.</summary>
        public static bool IsNeutral(Affinity a) => a == Affinity.Surge || a == Affinity.Charm || a == Affinity.Venom;

        /// <summary>Radiant and Umbral: each is strong against the other, and neither is weak to anything.</summary>
        public static bool IsPair(Affinity a) => a == Affinity.Radiant || a == Affinity.Umbral;

        /// <summary>+1 when the attacker is strong against the defender, -1 when weak, 0 otherwise.</summary>
        public static int Matchup(Affinity attacker, Affinity defender)
        {
            if (IsNeutral(attacker) || IsNeutral(defender) || attacker == defender) return 0;
            if (IsPair(attacker) || IsPair(defender)) return IsPair(attacker) && IsPair(defender) ? 1 : 0;
            return Beats(attacker) == defender ? 1 : -1;
        }

        /// <summary>The type this one is strong against (Surge, Charm and Venom: none, returns Surge).</summary>
        public static Affinity Beats(Affinity a) =>
            a == Affinity.Ember ? Affinity.Frost : a == Affinity.Frost ? Affinity.Storm : a == Affinity.Storm ? Affinity.Ember
            : a == Affinity.Radiant ? Affinity.Umbral : a == Affinity.Umbral ? Affinity.Radiant : Affinity.Surge;

        /// <summary>
        /// The type that is strong against this one (Surge, Charm and Venom: none, returns Surge). For Radiant and Umbral
        /// it is the other half of the pair, which they are also strong against.
        /// </summary>
        public static Affinity WeakTo(Affinity a) =>
            a == Affinity.Ember ? Affinity.Storm : a == Affinity.Frost ? Affinity.Ember : a == Affinity.Storm ? Affinity.Frost
            : a == Affinity.Radiant ? Affinity.Umbral : a == Affinity.Umbral ? Affinity.Radiant : Affinity.Surge;

        public static string Name(Affinity a) => a.ToString();

        public static string Hex(Affinity a) =>
            a == Affinity.Ember ? "#FB7A3C" : a == Affinity.Frost ? "#7DD3FC" : a == Affinity.Storm ? "#C4B5FD"
            : a == Affinity.Charm ? "#F472B6" : a == Affinity.Venom ? "#84CC16"
            : a == Affinity.Radiant ? "#FEF3C7" : a == Affinity.Umbral ? "#6366F1" : "#F5B83D";

        public static string Describe(Affinity a) =>
            a == Affinity.Surge ? "Surge: no strength or weakness."
            : a == Affinity.Charm ? "Charm: no strength or weakness. Charm skills make foes lose turns."
            : a == Affinity.Venom ? "Venom: no strength or weakness. Venom skills stack Poison."
            : a == Affinity.Radiant ? "Radiant: strong against Umbral, and Umbral is strong against it. Radiant heals cleanse and its skills Blind."
            : a == Affinity.Umbral ? "Umbral: strong against Radiant, and Radiant is strong against it. Umbral skills Mark foes to take more damage."
            : $"{a}: strong against {Beats(a)}, weak against {WeakTo(a)}.";

        /// <summary>One line for a unit sheet: what this type deals to which types. Null for neutral types.</summary>
        public static string SheetLine(Affinity a) =>
            IsNeutral(a) ? null
            : IsPair(a) ? $"deals {StrongMult * 100:0}% to {Beats(a)} and takes {StrongMult * 100:0}% from {WeakTo(a)}"
            : $"deals {StrongMult * 100:0}% to {Beats(a)}, {WeakMult * 100:0}% to {WeakTo(a)}";
    }

    /// <summary>A status a skill applies. Unity-side addition to the shared rules (see Battle.Options.StatusEffects).</summary>
    [Serializable]
    public struct StatusApply
    {
        public StatusId id;
        public int turns;
        /// <summary>0 to 1. 1 always applies.</summary>
        public double chance;
        /// <summary>True: goes on the caster's team instead of the targets.</summary>
        public bool onAllies;
        /// <summary>Poison stacks added per hit (0 counts as 1).</summary>
        public int stacks;
        /// <summary>Only lands on a target that is already Marked (Anton's Coal and Iron).</summary>
        public bool ifMarked;
        /// <summary>Above 0: the chance used on bosses instead of <see cref="chance"/> (Kiri's Kite Cyclone).</summary>
        public double bossChance;
        /// <summary>On a skill that hits nobody (a pure team shield or buff): goes on the chosen enemy (Oren's Harbor Beacon).</summary>
        public bool oneFoe;
        /// <summary>Above 0: Attack up of this size instead of the standard one (a pure buff that grew with its skill level).</summary>
        public double power;

        public StatusApply(StatusId id, int turns, double chance = 1, bool onAllies = false, int stacks = 1)
        { this.id = id; this.turns = turns; this.chance = chance; this.onAllies = onAllies; this.stacks = stacks; ifMarked = false; bossChance = 0; oneFoe = false; power = 0; }
    }

    public sealed class SkillDef
    {
        public SkillSlot slot;
        public string name;
        public SkillKind kind;
        /// <summary>Damage multiplier on attack (0 = none).</summary>
        public double mult;
        /// <summary>Heal or shield size as a fraction of max health.</summary>
        public double value;
        public double shieldValue;
        /// <summary>Turn bar pushed back on each target, in percent.</summary>
        public double push;
        public int cooldown;
        public bool ranged;
        /// <summary>Effect key for the renderer. Not used by the rules.</summary>
        public string fx;
        public StatusApply[] statuses = Array.Empty<StatusApply>();
        /// <summary>One line for the skill tooltip.</summary>
        public string description = "";
        // Unity-side kit extras for the Radiant, Umbral and winter hunters (plans/2026-12-20-new-hunters-join.md).
        /// <summary>Single-target strikes per use (Tamsin's Burst Mode). 0 counts as 1.</summary>
        public int hits;
        /// <summary>Turn bar, in percent, filled on every ally after the skill (Nikolai's Open the Sack).</summary>
        public double allyMeter;
        /// <summary>Turn bar, in percent, filled on the caster after the skill (Brix's Christmas Eve Express).</summary>
        public double selfMeter;
        /// <summary>Extra damage share against a Marked target (Jola's Nine Lives Rend: 0.5 is 50% more).</summary>
        public double markedBonus;
        /// <summary>Chance that a single-target hit jumps to a second enemy for <see cref="chainShare"/> of its power (Brix's Runner Slash).</summary>
        public double chainChance, chainShare;

        public SkillDef Clone()
        {
            var c = (SkillDef)MemberwiseClone();
            c.statuses = (StatusApply[])statuses.Clone();
            return c;
        }
    }

    public struct StatBlock
    {
        public double hp, atk, def, spd, crit;
        public StatBlock(double hp, double atk, double def, double spd, double crit)
        { this.hp = hp; this.atk = atk; this.def = def; this.spd = spd; this.crit = crit; }
        public static StatBlock operator -(StatBlock a, StatBlock b) =>
            new StatBlock(a.hp - b.hp, a.atk - b.atk, a.def - b.def, a.spd - b.spd, a.crit - b.crit);
        public static StatBlock operator +(StatBlock a, StatBlock b) =>
            new StatBlock(a.hp + b.hp, a.atk + b.atk, a.def + b.def, a.spd + b.spd, a.crit + b.crit);
    }

    [Serializable]
    public struct StatPoints
    {
        public int str, vit, agi;
        public StatPoints(int str, int vit, int agi) { this.str = str; this.vit = vit; this.agi = agi; }
    }

    /// <summary>One unit going into a battle.</summary>
    public sealed class UnitDef
    {
        public UnitKind kind;
        /// <summary>hunterId or monsterId.</summary>
        public string id;
        public int level = 1;
        public int stars = 1;
        public StatPoints statPoints;
        public int[] skillLevels; // [basic, skill, ultimate]
        public bool boss;
        public string nameOverride;
        public StatBlock bonus;
        /// <summary>The worn Relic's skill, already scaled, or null.</summary>
        public SkillDef relic;
        /// <summary>4-piece set effects from worn gear.</summary>
        public List<SetEffect> setEffects;
        /// <summary>Perks from Echo-forged gear whose Echo is bound.</summary>
        public List<ForgePerk> perks;
        /// <summary>The worn weapon's infusion (see Infusion). Surge means none.</summary>
        public Affinity infusion;
        /// <summary>Duo halves worn, as "id:half" (see Resonance). Paired with teammates when the battle starts.</summary>
        public List<string> duos;
        /// <summary>Ultimate charge (0 to 100) at the start of the battle. The tutorial's prologue fight uses 100 for Sera.</summary>
        public double startCharge;
        /// <summary>Kai's inherited skills (Inherit slots), already chosen by KaiKit.Apply, or null.</summary>
        public List<SkillDef> extraSkills;
        /// <summary>Kai's inherited passives (KaiKit.Hunger, Riftwalk, Sunfall), or null.</summary>
        public List<string> passives;

        public static UnitDef Hunter(string id, int level, int stars = 1) => new UnitDef { kind = UnitKind.Hunter, id = id, level = level, stars = stars };
        public static UnitDef Monster(string id, int level, bool boss = false, string name = null) => new UnitDef { kind = UnitKind.Monster, id = id, level = level, boss = boss, nameOverride = name };
        public static UnitDef Echo(string id, int level) => new UnitDef { kind = UnitKind.Echo, id = id, level = level };
    }

    public enum OathId { NoHealing, NoUltimate, HalfHealth }

    public sealed class BattleSetup
    {
        public long seed;
        public List<UnitDef> allies = new List<UnitDef>();
        public List<UnitDef> enemies = new List<UnitDef>();
        public List<OathId> oaths = new List<OathId>();
    }

    public enum BlockedBy { None, Cooldown, Charge, Oath, Stunned }

    public struct SkillInfo
    {
        public SkillSlot id;
        public string name;
        public string description;
        public SkillKind kind;
        /// <summary>The player taps an enemy for it: single-target skills, and team skills that put a status on one enemy (Oren's Harbor Beacon).</summary>
        public bool picksEnemy;
        public string fx;
        public int level;
        public int cooldown;
        public int cooldownLeft;
        public bool ready;
        public BlockedBy blockedBy;
        public bool ranged;
    }

    public struct StatusState
    {
        public StatusId id;
        public int turns;
        public int stacks;
    }

    public sealed class UnitState
    {
        public string id, name, defId;
        public Side side;
        public UnitKind kind;
        public bool boss;
        public int level;
        /// <summary>Hunter stars (1 to 6); 0 for monsters and Echoes.</summary>
        public int stars;
        public double hp, shield;
        public int maxHp, atk, def;
        public double spd, crit;
        /// <summary>0 to 1. The unit acts at 1.</summary>
        public double turnMeter;
        /// <summary>0 to 1. Ultimate ready at 1. Monsters stay at 0.</summary>
        public double ultCharge;
        public bool alive;
        public Affinity affinity;
        /// <summary>Tanks and bruisers draw more enemy attacks.</summary>
        public bool guard;
        public List<SkillInfo> skills = new List<SkillInfo>();
        public List<StatusState> statuses = new List<StatusState>();
        /// <summary>The Attack up on this unit now, as a share of its attack (0 for none).</summary>
        public double atkUp;
    }

    public struct BattleAction
    {
        public string actorId;
        public SkillSlot skill;
        /// <summary>Optional for single-target skills: defaults to a target chosen by type, health and guards (see Battle.ChooseTarget).</summary>
        public string targetId;
        public BattleAction(string actorId, SkillSlot skill, string targetId = null) { this.actorId = actorId; this.skill = skill; this.targetId = targetId; }
    }

    public enum EventType { Turn, Skill, Ultimate, Damage, Heal, Shield, TurnMeterPush, Death, End, StatusAdded, StatusExpired, StatusTick, Stunned }

    /// <summary>Everything the renderer needs to animate one step. Fields unused by a type stay default.</summary>
    public sealed class BattleEvent
    {
        public EventType type;
        /// <summary>Turn, death, status tick, stunned and end: the turn it happened on. One NextActor call can pass several.</summary>
        public int turn;
        public string unitId;    // turn, skill, ultimate, death, status*
        public string sourceId;  // damage, heal, shield, push
        public string targetId;
        public SkillSlot skill;
        public string skillName;
        public SkillKind kind;
        public string fx;
        public bool ranged;
        public List<string> targetIds;
        public int amount;
        public double amountF;
        public bool crit;
        /// <summary>Damage only: the hit missed (the attacker was Blinded). amount is 0.</summary>
        public bool miss;
        /// <summary>Damage only: +1 strong against the target's type, -1 weak, 0 neutral.</summary>
        public int matchup;
        /// <summary>Health and shields can be fractional (shield caps are a share of max health), as in the TypeScript rules. Round for display.</summary>
        public double absorbed;
        public double hp;
        public double shield;
        public double turnMeter;
        /// <summary>Turn meter boosts only: how much of the bar really filled, 0 to 1. amountF is what was given, also past a full bar.</summary>
        public double gained;
        public Side winner;
        public StatusId status;
        public int turns;
        /// <summary>Poison stacks after the event (StatusAdded, StatusTick).</summary>
        public int stacks;

        /// <summary>Canonical line used to compare with the TypeScript rules (tools/parity).</summary>
        public override string ToString()
        {
            switch (type)
            {
                case EventType.Turn: return $"turn {turn} {unitId}";
                case EventType.Skill: return $"skill {unitId} {Slot(skill)} {skillName} {targetIds?.Count}:{string.Join(",", targetIds ?? new List<string>())}";
                case EventType.Ultimate: return $"ultimate {unitId} {skillName}";
                case EventType.Damage: return $"damage {sourceId}>{targetId} {amount} {(crit ? "crit" : "-")} abs{Js(absorbed)} hp{Js(hp)} sh{Js(shield)}{(miss ? " miss" : "")}";
                case EventType.Heal: return $"heal {sourceId}>{targetId} {amount} hp{Js(hp)}";
                case EventType.Shield: return $"shield {sourceId}>{targetId} {amount} sh{Js(shield)}";
                case EventType.TurnMeterPush: return $"push {sourceId}>{targetId} {amountF.ToString("0.000000", CultureInfo.InvariantCulture)} tm{turnMeter.ToString("0.000000", CultureInfo.InvariantCulture)}";
                case EventType.Death: return $"death {unitId}";
                case EventType.End: return $"end {(winner == Side.Ally ? "ally" : "enemy")}";
                default: return $"{type} {unitId} {status} {turns} {amount}";
            }
        }

        /// <summary>Number formatted like JavaScript's String(x) for the values battles produce.</summary>
        public static string Js(double x) => x.ToString("R", CultureInfo.InvariantCulture);

        public static string Slot(SkillSlot s) => s == SkillSlot.Basic ? "basic" : s == SkillSlot.Skill ? "skill" : "ultimate";
    }

    public class RulesException : Exception { public RulesException(string m) : base(m) { } }
}

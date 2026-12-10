// Benchmark-only battle, ported from apps/client/src/battle/benchBattle.ts so both engines
// draw the same fight: a fixed 4 v 4 where every unit has an ultimate. Not the game's rules.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Bench
{
    public enum Side { Ally, Enemy }
    public enum Kind { Single, All, Heal, Shield }
    public enum Slot { Basic, Skill, Ultimate }

    public class Unit
    {
        public string Id, Name, DefId, Skill, Ult, Fx;
        public Side Side;
        public bool Boss, Alive = true;
        public float Hp, MaxHp, Shield, Atk, Spd, TurnMeter, UltCharge;
        public Kind SkillKind, UltKind;
        public Kind KindOf(Slot s) => s == Slot.Ultimate ? UltKind : s == Slot.Skill ? SkillKind : Kind.Single;
    }

    public abstract class Ev { }
    public class UltimateEv : Ev { public string Unit; }
    public class SkillEv : Ev { public string Unit; public string Fx; }
    public class DamageEv : Ev { public string Src, Tgt; public int Amount; public bool Crit; }
    public class HealEv : Ev { public string Tgt; public int Amount; }
    public class ShieldEv : Ev { public string Tgt; public int Amount; }
    public class PushEv : Ev { public string Tgt; }
    public class DeathEv : Ev { public string Unit; }
    public class EndEv : Ev { public Side Winner; }

    public class BenchBattle
    {
        public readonly List<Unit> Units = new List<Unit>();
        public Side? Outcome;
        string active;
        readonly Random rng;

        static Unit Def(string name, string defId, float hp, float atk, float spd, string role, string skill, string ult, string fx, bool boss = false) => new Unit
        {
            Name = name, DefId = defId, Hp = hp, MaxHp = hp, Atk = atk, Spd = spd, Boss = boss, Skill = skill, Ult = ult, Fx = fx,
            SkillKind = role == "heal" ? Kind.Heal : role == "tank" ? Kind.Shield : Kind.Single,
            UltKind = role == "heal" ? Kind.Heal : Kind.All,
        };

        public BenchBattle(int seed)
        {
            rng = new Random(seed);
            var allies = new[]
            {
                Def("Kai", "kai", 1200, 150, 108, "dps", "Surge Hook", "Tether Storm", "chain"),
                Def("Sera Vance", "sera", 1200, 150, 118, "dps", "Arc Storm", "Heaven's Verdict", "volt"),
                Def("Narae Seol", "mina", 1200, 150, 104, "heal", "Mend", "Sanctuary", "spirit"),
                Def("Gunho Pyo", "doha", 2000, 150, 92, "tank", "Bulwark", "Titan Wall", "punch"),
            };
            var enemies = new[]
            {
                Def("Goblin", "goblin", 900, 85, 96, "dps", "Club", "Frenzy", "claw"),
                Def("Goblin Warlord", "goblin", 4200, 130, 92, "dps", "Cleave", "Warlord's Rage", "slash", true),
                Def("Goblin", "goblin", 900, 85, 98, "dps", "Club", "Frenzy", "claw"),
                Def("Breach Wolf", "wolf", 800, 95, 116, "dps", "Bite", "Pack Howl", "claw"),
            };
            for (int i = 0; i < allies.Length; i++) { allies[i].Id = "a" + i; allies[i].Side = Side.Ally; Units.Add(allies[i]); }
            for (int i = 0; i < enemies.Length; i++) { enemies[i].Id = "e" + i; enemies[i].Side = Side.Enemy; Units.Add(enemies[i]); }
            foreach (var u in Units) u.TurnMeter = (float)rng.NextDouble() * 0.5f;
        }

        public Unit Get(string id) => Units.First(u => u.Id == id);
        List<Unit> Living(Side s) => Units.Where(u => u.Alive && u.Side == s).ToList();
        void Charge(Unit u, float x) => u.UltCharge = Math.Min(1, u.UltCharge + x);
        public void ForceUltimate(string id) => Get(id).UltCharge = 1;

        public string NextActor()
        {
            if (Outcome != null) return null;
            if (active != null) return active;
            var alive = Units.Where(u => u.Alive).ToList();
            Unit best = alive[0];
            float bestT = float.MaxValue;
            foreach (var u in alive) { float t = (1 - u.TurnMeter) / u.Spd; if (t < bestT) { bestT = t; best = u; } }
            foreach (var u in alive) u.TurnMeter = Math.Min(1, u.TurnMeter + bestT * u.Spd);
            best.TurnMeter = 0;
            active = best.Id;
            return active;
        }

        public List<string> TurnOrder(int n) => Units.Where(u => u.Alive)
            .OrderBy(u => u.Id == active ? -1 : (1 - u.TurnMeter) / u.Spd).Take(n).Select(u => u.Id).ToList();

        public (Slot slot, string target) AutoAction(string id)
        {
            var me = Get(id);
            var foes = Living(me.Side == Side.Ally ? Side.Enemy : Side.Ally);
            var target = foes.OrderBy(f => f.Hp).FirstOrDefault();
            var slot = me.UltCharge >= 1 ? Slot.Ultimate : rng.NextDouble() < 0.35 ? Slot.Skill : Slot.Basic;
            return (slot, target?.Id);
        }

        public List<Ev> Act(string actorId, Slot slot, string targetId)
        {
            var output = new List<Ev>();
            if (Outcome != null || actorId != active) return output;
            active = null;
            var me = Get(actorId);
            var foes = Living(me.Side == Side.Ally ? Side.Enemy : Side.Ally);
            var friends = Living(me.Side);
            var picked = targetId != null ? Get(targetId) : null;
            var target = picked != null && picked.Alive && picked.Side != me.Side ? picked : foes[0];
            var kind = me.KindOf(slot);
            if (slot == Slot.Ultimate) { me.UltCharge = 0; output.Add(new UltimateEv { Unit = me.Id }); }
            else Charge(me, slot == Slot.Skill ? 0.25f : 0.2f);
            var targets = kind == Kind.All ? foes : kind == Kind.Heal || kind == Kind.Shield ? friends : new List<Unit> { target };
            output.Add(new SkillEv { Unit = me.Id, Fx = me.Fx });
            if (kind == Kind.Heal)
            {
                foreach (var f in targets)
                {
                    int amt = (int)Math.Round(f.MaxHp * (slot == Slot.Ultimate ? 0.3f : 0.15f));
                    f.Hp = Math.Min(f.MaxHp, f.Hp + amt);
                    output.Add(new HealEv { Tgt = f.Id, Amount = amt });
                }
            }
            else if (kind == Kind.Shield)
            {
                foreach (var f in targets)
                {
                    int amt = (int)Math.Round(f.MaxHp * 0.15f);
                    f.Shield += amt;
                    output.Add(new ShieldEv { Tgt = f.Id, Amount = amt });
                }
            }
            else
            {
                float mult = slot == Slot.Ultimate ? 2.2f : slot == Slot.Skill ? 1.6f : 1f;
                foreach (var t in targets) Hit(me, t, mult, output);
                if (slot == Slot.Skill && target.Alive)
                {
                    target.TurnMeter = Math.Max(0, target.TurnMeter - 0.3f);
                    output.Add(new PushEv { Tgt = target.Id });
                }
            }
            if (Living(Side.Enemy).Count == 0) Outcome = Side.Ally;
            else if (Living(Side.Ally).Count == 0) Outcome = Side.Enemy;
            if (Outcome != null) output.Add(new EndEv { Winner = Outcome.Value });
            return output;
        }

        void Hit(Unit src, Unit tgt, float mult, List<Ev> output)
        {
            bool crit = rng.NextDouble() < 0.2;
            int amount = (int)Math.Round(src.Atk * mult * (crit ? 1.5f : 1f) * (0.9f + (float)rng.NextDouble() * 0.2f));
            float absorbed = Math.Min(tgt.Shield, amount);
            tgt.Shield -= absorbed;
            tgt.Hp = Math.Max(0, tgt.Hp - (amount - absorbed));
            Charge(tgt, 0.08f);
            output.Add(new DamageEv { Src = src.Id, Tgt = tgt.Id, Amount = amount, Crit = crit });
            if (tgt.Hp <= 0 && tgt.Alive) { tgt.Alive = false; output.Add(new DeathEv { Unit = tgt.Id }); }
        }
    }
}

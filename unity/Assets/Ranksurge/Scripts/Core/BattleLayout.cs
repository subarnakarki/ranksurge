using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>
    /// The universal battle layout's rules as plain maths (plans/2026-12-21-universal-battle-layout.md):
    /// the viewport safe box every unit is fitted into, which ally stands in which slot, how a wave is
    /// packed by footprint so a big boss never stands over its adds, how far a melee lunge goes, and the
    /// sizes the battle uses. No engine types, so dotnet tests it; Game/BattleFraming.cs applies it.
    /// </summary>
    public static class BattleLayout
    {
        // ---------- the safe box (viewport: 0 bottom-left, 1 top-right) ----------

        /// <summary>The playfield every unit's bounds must sit in: below the turn bar and boss card,
        /// above the skill tray, clear of the side edges.</summary>
        public const float SafeXMin = 0.10f, SafeXMax = 0.90f, SafeYMin = 0.24f, SafeYMax = 0.62f;
        /// <summary>Padding inside the safe box, as a share of the box (split between both sides of an axis).</summary>
        public const float FitPad = 0.09f;
        /// <summary>The allies' bounds also clear this much of the left edge (the 15–20% margin).</summary>
        public const float AllyLeftMargin = 0.15f;
        /// <summary>
        /// How the box applies up and down: the units' footprints (their bounds where they meet the
        /// ground) sit inside the box's height, and the tops of their bodies stay below this line, so
        /// overhead plates keep room under the turn bar and the boss card. Side to side, the whole
        /// bounds (wings included) sit inside the box. Fitting whole bodies into the box's 38% height
        /// would shrink every unit to about half its size (measured 2026-12-21).
        /// </summary>
        public const float BodyTopMax = 0.72f;
        /// <summary>The slot table's side-to-side spread (1 = framing v3's): pulled in 20% so the field
        /// fits the box's width without the camera backing off as far.</summary>
        public const float FormationSpread = 0.8f;

        /// <summary>The camera starts this much farther back along its line of sight than the old
        /// battle pose, and this many degrees steeper, before the fit pulls it back further if needed.</summary>
        public const float CameraPullBack = 1.13f, CameraPitchLift = 2.5f;
        /// <summary>The fit never pulls the camera back past this multiple of the starting distance.</summary>
        public const float MaxPullBack = 2.0f;

        /// <summary>Back-row units are drawn this much smaller than the front row.</summary>
        public const float BackRowScale = 0.90f;
        /// <summary>Idle overhead plates (not acting, targetable or focused) are drawn at this scale.</summary>
        public const float IdlePlateScale = 0.85f;

        /// <summary>Unit heights: a hunter, an ordinary monster, an Echo and a boss.</summary>
        public const float AllyHeight = 3.9f, EnemyHeight = 3.3f, EchoHeight = 4.3f, BossHeight = 5.3f;
        /// <summary>Bosses drawn bigger than the rest. The Eclipse Wyrm, the season's last boss, is 30%
        /// bigger (Subarna, 2026-12-21: "the final dragon boss should be bigger").</summary>
        public static readonly Dictionary<string, float> BossScale = new Dictionary<string, float> { ["drake"] = 1.3f };

        /// <summary>How tall a unit stands in the arena, before any back-row scaling.</summary>
        public static float HeightOf(UnitState u)
        {
            if (u.side == Side.Ally) return AllyHeight;
            if (u.boss) return BossHeight * (BossScale.TryGetValue(u.defId ?? "", out var k) ? k : 1f);
            return u.kind == UnitKind.Echo ? EchoHeight : EnemyHeight;
        }

        /// <summary>The padded box the fit aims for: Left, Right, Bottom, Top in viewport units.</summary>
        public static (float l, float r, float b, float t) FitBox()
        {
            float px = (SafeXMax - SafeXMin) * FitPad * 0.5f, py = (SafeYMax - SafeYMin) * FitPad * 0.5f;
            return (Math.Max(SafeXMin + px, AllyLeftMargin), SafeXMax - px, SafeYMin + py, SafeYMax - py);
        }

        /// <summary>
        /// One step of the camera fit. In: the projected bounds of every unit, side to side
        /// (<paramref name="l"/>, <paramref name="r"/>), the footprints' lowest and highest points
        /// (<paramref name="footB"/>, <paramref name="footT"/>) and the highest body top
        /// (<paramref name="top"/>). Out: how much the camera's distance must grow (1 = it fits) and how
        /// far the field must move (viewport units): centred side to side in the padded box, footprints
        /// centred up and down unless that would lift a body top past BodyTopMax or a foot under the box.
        /// </summary>
        public static (float scale, float dx, float dy) FitStep(float l, float r, float footB, float footT, float top)
        {
            var box = FitBox();
            float scale = Math.Max((r - l) / (box.r - box.l), Math.Max((footT - footB) / (box.t - box.b), (top - footB) / (BodyTopMax - box.b)));
            float dx = (box.l + box.r) * 0.5f - (l + r) * 0.5f;
            float dy = (box.b + box.t) * 0.5f - (footB + footT) * 0.5f;
            if (top + dy > BodyTopMax) dy = BodyTopMax - top;
            dy = Math.Max(dy, box.b - footB);
            return (scale, dx, dy);
        }

        // ---------- allies: role-based slots ----------

        /// <summary>Weapons that fight from range: a hunter carrying one stands in the back pair.</summary>
        static readonly HashSet<string> RangedWeapons = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Staff", "Bow", "Rail rifle", "Revolvers", "Javelins", "Drones", "Flash camera", "Foam cannon", "Flask launcher",
            "Harp", "Storm kite", "Lantern", "Censer", "Atomizer", "Needles", "Candelabra staff", "Spindle staff",
            "Boomerang", "Gilded crook", "Lens shield",
        };

        /// <summary>True for a hunter who belongs in the back pair: a ranged weapon, or a healer, support or ranged role.</summary>
        public static bool Backline(string weapon, string role)
        {
            if (weapon != null && RangedWeapons.Contains(weapon)) return true;
            var r = (role ?? "").ToLowerInvariant();
            return r.Contains("heal") || r.Contains("support") || r.Contains("ranged");
        }

        /// <summary>True when a healer or support (they take the back corner, the safest slot).</summary>
        public static bool Carer(string role)
        {
            var r = (role ?? "").ToLowerInvariant();
            return r.Contains("heal") || r.Contains("support");
        }

        /// <summary>What the slot picker needs to know about a team member.</summary>
        public struct Member
        {
            public bool backline, carer;
            public double maxHp;
            public Member(bool backline, bool carer, double maxHp) { this.backline = backline; this.carer = carer; this.maxHp = maxHp; }
        }

        /// <summary>
        /// Which ally slot each team member takes (slots 0 and 1 the front pair, 1 nearest the enemy;
        /// 2 and 3 the back pair, 2 the back corner). Melee hunters fill the front, the highest health
        /// first; if fewer than two are melee the highest-health of the rest stand in. Healers and
        /// supports take the back corner first. Ties keep the team's own order, so it is stable.
        /// </summary>
        public static int[] AllySlots(IList<Member> team)
        {
            int n = team.Count;
            var order = Enumerable.Range(0, n)
                .OrderBy(i => team[i].backline ? 1 : 0)
                .ThenByDescending(i => team[i].maxHp)
                .ThenBy(i => i).ToList();
            var front = order.Take(Math.Min(2, n)).ToList();
            var back = order.Skip(front.Count)
                .OrderBy(i => team[i].carer ? 0 : 1)
                .ThenBy(i => team[i].backline ? 0 : 1)
                .ThenBy(i => i).ToList();
            var slot = new int[n];
            // The tougher front-liner takes slot 1, the one nearest the enemy.
            if (front.Count > 0) slot[front[0]] = front.Count > 1 ? 1 : 0;
            if (front.Count > 1) slot[front[1]] = 0;
            for (int k = 0; k < back.Count; k++) slot[back[k]] = 2 + Math.Min(k, 1) + Math.Max(0, k - 1);
            return slot;
        }

        // ---------- enemies: packing by footprint ----------

        /// <summary>A point on the battle ground in formation axes: side (screen-right) and away (up the screen, farther from the camera).</summary>
        public struct P2
        {
            public float side, away;
            public P2(float side, float away) { this.side = side; this.away = away; }
            public static float Dist(P2 a, P2 b) => (float)Math.Sqrt((a.side - b.side) * (a.side - b.side) + (a.away - b.away) * (a.away - b.away));
        }

        /// <summary>Clear ground kept between two units' footprints.</summary>
        public const float PackGap = 0.4f;
        /// <summary>How far a unit that fits no slot slides toward the camera per try, and how many tries.</summary>
        const float SlideStep = 0.35f; const int SlideTries = 24;

        /// <summary>
        /// Places a wave. <paramref name="radii"/> are each enemy's footprint radius (half its bounds'
        /// width on the ground); <paramref name="placed"/> are units already standing (the team) with
        /// their radii. The largest enemy takes <paramref name="bigAnchor"/>, pushed straight back by its
        /// own size (straight back) so its front edge sits where a normal unit's would; every smaller one takes the first
        /// of <paramref name="slots"/> (in preference order: forward, lower-centre-right) whose footprint
        /// clears everything placed by PackGap, or slides from its best slot toward the camera until it
        /// does. Returns a spot per enemy, in the input order.
        /// </summary>
        public static P2[] PackEnemies(IList<float> radii, P2 bigAnchor, IList<P2> slots, IList<(P2 at, float r)> placed, float normalRadius = 1f)
        {
            var taken = new List<(P2 at, float r)>(placed);
            var result = new P2[radii.Count];
            var order = Enumerable.Range(0, radii.Count).OrderByDescending(i => radii[i]).ThenBy(i => i).ToList();
            var free = new List<P2>(slots);
            bool Clear(P2 p, float r) => taken.All(t => P2.Dist(p, t.at) >= r + t.r + PackGap);
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                float r = radii[i];
                P2 spot;
                if (k == 0)
                {
                    // The biggest goes to the back-right corner; a body wider than an ordinary unit's
                    // grows straight back from there, never forward over the field and not further
                    // right, where the 3/4 camera would have to back off to keep its wings in frame.
                    float extra = Math.Max(0, r - normalRadius);
                    spot = new P2(bigAnchor.side, bigAnchor.away + extra);
                }
                else
                {
                    int pick = free.FindIndex(p => Clear(p, r));
                    if (pick >= 0) { spot = free[pick]; free.RemoveAt(pick); }
                    else
                    {
                        // Nothing clear: slide the best open slot toward the camera (and a touch left,
                        // toward the field's middle) until the footprint clears.
                        spot = free.Count > 0 ? free[0] : bigAnchor;
                        if (free.Count > 0) free.RemoveAt(0);
                        for (int s = 0; s < SlideTries && !Clear(spot, r); s++)
                            spot = new P2(spot.side - SlideStep * 0.35f, spot.away - SlideStep);
                    }
                }
                result[i] = spot;
                taken.Add((spot, r));
            }
            return result;
        }

        // ---------- lunges ----------

        /// <summary>A melee lunge never ends nearer the target's feet than this (the old fixed stop).</summary>
        public const float LungeStopMin = 3.2f;
        /// <summary>Room left for the swing between the two bodies' edges.</summary>
        public const float LungeReach = 0.6f;
        /// <summary>The longest lunge. The biggest enemy now stands at the back-right corner, about twice
        /// as far from the front row as framing v3's boss slot, so the cap doubled with it.</summary>
        public const float LungeMax = 6f;

        /// <summary>
        /// How far a melee attacker steps toward a target <paramref name="dist"/> away: it stops at the
        /// target's edge plus its own radius and a swing's reach (so it never walks into a big body), and
        /// never nearer than LungeStopMin, and never more than LungeMax.
        /// </summary>
        public static float LungeStep(float dist, float targetRadius, float attackerRadius)
        {
            float stop = Math.Max(LungeStopMin, targetRadius + attackerRadius + LungeReach);
            return Math.Max(0, Math.Min(dist - stop, LungeMax));
        }
    }
}

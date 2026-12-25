using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>Where everyone stands on the battlefield, and the cameras that look at it. Plain numbers: agent-tools/ui-preview uses this file too.</summary>
    public sealed partial class Arena
    {
        // Layout. Allies stand near the camera, enemies across the arena.
        public const float AllyZ = 0f, EnemyZ = 10f;
        /// <summary>The middle enemy of three stands this far back; the farthest feet on the field.</summary>
        public const float EnemyBackZ = EnemyZ + 1.4f;
        // Battle camera. 2026-12-14 polish pass: a little closer and lower than (0, 9, -10) so the
        // bigger hunters read with the golems' presence; HunterModelTests keeps the back row below the enemies' feet.
        // This stays the shared arena camera (cutscenes stage on it); battles use the 3/4 side view below.
        public static readonly Vector3 CamPos = new Vector3(0, 8.5f, -8.9f);
        public static readonly Vector3 CamLook = new Vector3(0, 1f, 6f);
        /// <summary>
        /// On a painted stage the camera looks a little higher, so the whole field sits lower on screen
        /// where the paintings have their floor, and it holds still: a moving camera would slide the
        /// fighters across the painted floor.
        /// </summary>
        public static readonly Vector3 PaintedCamLook = new Vector3(0, 2f, 6f);
        /// <summary>
        /// A story scene in front of a painted stage: closer and lower than the shared camera and aimed down, so a monster stands
        /// above the two portraits instead of behind them. StoryFeet is where it stands; the painting's floor line follows it.
        /// </summary>
        public static readonly Vector3 StoryCamPos = new Vector3(0, 4.2f, -1f), StoryCamLook = new Vector3(0, -1.1f, 10f), StoryFeet = new Vector3(0, 0, EnemyZ + 0.6f);
        /// <summary>Horizontal field of view, so the team fits across every phone.</summary>
        public const float HFov = 43f;
        /// <summary>The battle camera's own horizontal field of view (framing v3,
        /// plans/2026-12-14-battle-framing-v3.md): a touch narrower than the shared one, with the
        /// camera dollied in, so the fighters fill more of the frame.</summary>
        public const float BattleHFov = 42f;

        // ---------- battle layout: the 3/4 side view (plans/2026-12-14-battle-layout-three-quarter.md) ----------

        /// <summary>The battle camera: south-east of the field, looking north-west across it, so the
        /// player's team reads on the left with its fronts showing instead of its backs. Dollied in
        /// from (9.0, 6.5, -3.8) by the framing pass (plans/2026-12-14-battle-framing-v3.md) so the
        /// fighters fill more of the frame.</summary>
        public static readonly Vector3 BattleCamPos = new Vector3(7.6f, 5.7f, -2.3f);
        public static readonly Vector3 BattleCamLook = new Vector3(-0.45f, 1.65f, 5.7f);
        /// <summary>The painted-stage battle view: same camera, looking higher (see PaintedCamLook), so the
        /// fighters sit lower, deeper into each painting's open floor (plans/2026-12-15-battle-floor-fit.md).</summary>
        public static readonly Vector3 BattlePaintedCamLook = new Vector3(-0.45f, 2.5f, 5.7f);

        /// <summary>Ground axis pointing screen-right from the battle camera (north-east).</summary>
        public static readonly Vector3 FormationSide = new Vector3(0.7071f, 0, 0.7071f);
        /// <summary>Ground axis pointing away from the battle camera (north-west): farther along it reads higher and smaller.</summary>
        public static readonly Vector3 FormationAway = new Vector3(-0.7071f, 0, 0.7071f);
        /// <summary>The middle of the battle field, between the old ally and enemy lines.</summary>
        public static readonly Vector3 FormationCenter = new Vector3(0, 0, 5f);

        static Vector3 Slot(float side, float away) => FormationCenter + FormationSide * side + FormationAway * away;
        /// <summary>A slot of the table, its side-to-side offset pulled in by BattleLayout.FormationSpread.</summary>
        static Vector3 Spread(float side, float away) => Slot(side * BattleLayout.FormationSpread, away);

        /// <summary>The four player slots: front pair first (nearer the camera, lower-left), then the back
        /// pair up the diagonal. Exactly four — the team size. Positions solved 2026-12-15
        /// (plans/2026-12-15-battle-placement.md) so each slot's feet project onto the ground
        /// points Subarna marked on a device screenshot: the field drops into the lower two-thirds
        /// of the screen, the team descending the left diagonal, front slots riding negative away
        /// (toward the camera) so they read bigger. The two left slots moved in a little on
        /// 2026-12-21 (universal layout v2) so the front-left hunter clears the left edge.</summary>
        public static readonly Vector3[] AllySlots = { Spread(-2.6f, -1.6f), Spread(-1.52f, -3.58f), Spread(-3.3f, 3.9f), Spread(-1.19f, 1.13f) };
        /// <summary>Enemy slots, the ally diagonal mirrored: front pair first, then the back slots.
        /// The outer pair sits on Subarna's right-side marks; the inner pair extends the diagonal.</summary>
        public static readonly Vector3[] EnemySlots = { Spread(1.97f, -3.53f), Spread(3.06f, -1.18f), Spread(1.44f, 2.11f), Spread(2.86f, 3.12f) };
        /// <summary>Where the biggest enemy of a wave stands (the boss, when there is one): right of centre
        /// on the enemy side, just behind framing v3's boss slot, so it stays big while its adds stand in
        /// front of it (version 2, after Subarna's phone check of 7-4; version 1 put it in the far corner).
        /// Bodies wider than an ordinary unit grow straight back from here (BattleLayout.PackEnemies).
        /// It replaced framing v3's front-centre boss slot (plans/2026-12-21-universal-battle-layout.md).</summary>
        public static readonly Vector3 BossSlot = Spread(2.4f, 0.4f);
        /// <summary>Where smaller enemies of a wave stand, best first: in front of the boss spot (the front
        /// slot, then lower-centre), then beside it, then the back pair (BattleLayout.PackEnemies takes the first whose footprint is clear).</summary>
        public static readonly Vector3[] AddSlots = { EnemySlots[0], Spread(1.3f, -1.6f), EnemySlots[1], EnemySlots[2], EnemySlots[3] };

        /// <summary>A ground point in formation axes (side, away), for BattleLayout's maths.</summary>
        public static BattleLayout.P2 ToFormation(Vector3 p)
        {
            var d = p - FormationCenter;
            return new BattleLayout.P2(Vector3.Dot(d, FormationSide), Vector3.Dot(d, FormationAway));
        }
        /// <summary>Back from formation axes to a ground point.</summary>
        public static Vector3 FromFormation(BattleLayout.P2 p) => Slot(p.side, p.away);
        /// <summary>The middle of the player's formation, for camera focus.</summary>
        public static readonly Vector3 AllyAnchor = Slot(-2.33f, 0f);
    }
}

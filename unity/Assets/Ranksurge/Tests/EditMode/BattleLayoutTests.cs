using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using static Ranksurge.Core.BattleLayout;
using static Ranksurge.Core.ScreenLayout;

namespace Ranksurge.Tests
{
    /// <summary>The universal battle layout's maths (plans/2026-12-21-universal-battle-layout.md).</summary>
    public class BattleLayoutTests
    {
        [Test]
        public void TheFitBoxSitsInsideTheSafeBoxAndClearsTheLeftMargin()
        {
            var b = FitBox();
            Assert.GreaterOrEqual(b.l, AllyLeftMargin);
            Assert.GreaterOrEqual(b.l, SafeXMin);
            Assert.LessOrEqual(b.r, SafeXMax);
            Assert.Greater(b.b, SafeYMin);
            Assert.Less(b.t, SafeYMax);
            // 8–10% padding in all.
            Assert.That(FitPad, Is.InRange(0.08f, 0.10f));
        }

        [Test]
        public void AFieldTooWideAsksTheCameraBackAndCentresIt()
        {
            var b = FitBox();
            var s = FitStep(0.02f, 0.98f, 0.3f, 0.5f, 0.6f);
            Assert.Greater(s.scale, 1.1f, "a field wider than the box needs pulling back");
            var ok = FitStep(b.l + 0.02f, b.r - 0.02f, b.b + 0.02f, b.t - 0.02f, BodyTopMax - 0.02f);
            Assert.Less(ok.scale, 1f, "a field inside the box already fits");
            Assert.AreEqual(0, ok.dx, 1e-4);
            var off = FitStep(0.0f, 0.4f, 0.3f, 0.5f, 0.6f);
            Assert.Greater(off.dx, 0, "a field on the left moves right");
            var tall = FitStep(0.3f, 0.7f, 0.3f, 0.4f, 0.95f);
            Assert.Greater(tall.scale, 1f, "a body reaching into the header needs pulling back");
            var high = FitStep(0.3f, 0.7f, 0.45f, 0.5f, 0.7f);
            Assert.LessOrEqual(0.7f + high.dy, BodyTopMax + 1e-4, "centring never lifts a head into the header");
        }

        [Test]
        public void MeleeTakeTheFrontAndHealersTheBackCorner()
        {
            var team = new[]
            {
                new Member(true, true, 9000),    // healer
                new Member(false, false, 12000), // melee
                new Member(true, false, 8000),   // archer
                new Member(false, false, 20000), // tank
            };
            var slot = AllySlots(team);
            Assert.AreEqual(1, slot[3], "the toughest melee takes the front slot nearest the enemy");
            Assert.AreEqual(0, slot[1]);
            Assert.AreEqual(2, slot[0], "the healer takes the back corner");
            Assert.AreEqual(3, slot[2]);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, slot);
        }

        [Test]
        public void AnAllRangedTeamPutsItsToughestInFront()
        {
            var team = new[] { new Member(true, false, 5000), new Member(true, false, 9000), new Member(true, true, 7000) };
            var slot = AllySlots(team);
            Assert.AreEqual(1, slot[1]);
            Assert.AreEqual(0, slot[2]);
            Assert.AreEqual(2, slot[0]);
        }

        [Test]
        public void SmallTeamsAndOneMemberStillGetSlots()
        {
            Assert.AreEqual(new[] { 0 }, AllySlots(new[] { new Member(false, false, 1) }));
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, AllySlots(new[] { new Member(false, false, 1), new Member(true, false, 2) }));
        }

        [Test]
        public void TheRoleWordsAndWeaponsPickTheBackline()
        {
            Assert.IsTrue(Backline("Bow", "Lightning, slows"));
            Assert.IsTrue(Backline("Staff", "Fire damage"));
            Assert.IsTrue(Backline("Dagger", "Healer"));
            Assert.IsFalse(Backline("Katana", "Single-target burst"));
            Assert.IsFalse(Backline("Chain blade", "Damage dealer"));
            Assert.IsTrue(Carer("Support, shields"));
        }

        static readonly P2 Anchor = new P2(3f, 2.6f);
        static readonly P2[] Slots = { new P2(1.97f, -3.53f), new P2(3.06f, -1.18f), new P2(1.44f, 2.11f), new P2(2.86f, 3.12f) };
        static readonly (P2, float)[] Team = { (new P2(-2.95f, -1.51f), 0.7f), (new P2(-1.52f, -3.58f), 0.7f), (new P2(-3.64f, 3.96f), 0.7f), (new P2(-1.19f, 1.13f), 0.7f) };

        static void AssertClear(P2[] at, float[] r)
        {
            for (int i = 0; i < at.Length; i++)
            {
                for (int j = i + 1; j < at.Length; j++)
                    Assert.GreaterOrEqual(P2.Dist(at[i], at[j]), r[i] + r[j] + PackGap - 1e-3, $"enemies {i} and {j} overlap");
                foreach (var t in Team)
                    Assert.GreaterOrEqual(P2.Dist(at[i], t.Item1), r[i] + t.Item2 + PackGap - 1e-3, $"enemy {i} stands on an ally");
            }
        }

        [Test]
        public void ABigBossGoesBackRightAndItsAddsStandClearInFront()
        {
            var r = new[] { 1f, 3.2f, 1f }; // add, wyrm, add
            var at = PackEnemies(r, Anchor, Slots, Team);
            Assert.GreaterOrEqual(at[1].side, Anchor.side, "boss on the right");
            Assert.GreaterOrEqual(at[1].away, Anchor.away, "boss at the back");
            Assert.Less(at[0].away, at[1].away, "add ahead of the boss");
            Assert.Less(at[2].away, at[1].away, "add ahead of the boss");
            AssertClear(at, r);
        }

        [Test]
        public void AnOrdinaryWaveFillsTheForwardSlotsWithoutOverlap()
        {
            var r = new[] { 0.9f, 1f, 0.8f };
            var at = PackEnemies(r, Anchor, Slots, Team);
            AssertClear(at, r);
            Assert.AreEqual(Anchor.side, at[1].side, 1e-3, "the biggest takes the back-right anchor");
        }

        [Test]
        public void ASoloBossStandsBackRight()
        {
            var at = PackEnemies(new[] { 3f }, Anchor, Slots, Team);
            Assert.GreaterOrEqual(at[0].side, Anchor.side);
            AssertClear(at, new[] { 3f });
        }

        [Test]
        public void LungesStopAtTheEdgeOfABigBody()
        {
            Assert.AreEqual(0, LungeStep(3f, 0.6f, 0.6f), 1e-4, "already close: no step");
            Assert.AreEqual(LungeMax, LungeStep(20f, 0.6f, 0.6f), 1e-4, "far: capped");
            float step = LungeStep(7f, 3.2f, 0.7f);
            Assert.AreEqual(7f - (3.2f + 0.7f + LungeReach), step, 1e-4, "stops at the boss's edge plus its own radius");
            Assert.AreEqual(5.6f - LungeStopMin, LungeStep(5.6f, 0.5f, 0.5f), 1e-4, "small targets keep the old stop");
        }

        [Test]
        public void TheEclipseWyrmIsBiggerThanOtherBosses()
        {
            var wyrm = new UnitState { side = Side.Enemy, boss = true, defId = "drake" };
            var orc = new UnitState { side = Side.Enemy, boss = true, defId = "orc" };
            Assert.Greater(HeightOf(wyrm), HeightOf(orc) * 1.2f);
            Assert.AreEqual(BossHeight, HeightOf(orc));
            Assert.AreEqual(AllyHeight, HeightOf(new UnitState { side = Side.Ally, defId = "kai" }));
        }

        [Test]
        public void StackedPlatesSeparateVerticallyAndStayInBounds()
        {
            var bounds = new Box(0, 0, 1080, 1200);
            var plates = new[] { new Box(100, 200, 150, 60), new Box(130, 210, 150, 60), new Box(110, 190, 150, 60), new Box(300, 200, 150, 60) };
            var o = SeparateVertical(plates, bounds);
            for (int i = 0; i < o.Length; i++)
            {
                Assert.AreEqual(plates[i].x, o[i].x, 1e-3, "plates only move up and down");
                for (int j = i + 1; j < o.Length; j++) Assert.IsFalse(o[i].Overlaps(o[j]), $"plates {i} and {j} still overlap");
                Assert.LessOrEqual(o[i].Top, bounds.Top + 1e-3);
                Assert.GreaterOrEqual(o[i].Bottom, bounds.Bottom - 1e-3);
            }
            Assert.AreEqual(plates[3].y, o[3].y, 1e-3, "a plate with room is left alone");
            Assert.Greater(o[1].y, o[0].y, "the higher anchor stays on top");
        }

        [Test]
        public void PlatesPinnedUnderTheHeaderGoDown()
        {
            var bounds = new Box(0, 0, 1080, 400);
            var o = SeparateVertical(new[] { new Box(0, 195, 150, 60), new Box(20, 190, 150, 60) }, bounds);
            Assert.IsFalse(o[0].Overlaps(o[1]));
            Assert.LessOrEqual(o[0].Top, 200 + 1e-3);
        }
    }
}

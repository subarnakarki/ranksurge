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
        public void TheFitKeepsTheTunedPoseAndOnlyBacksOffALittle()
        {
            // Version 2: fighters keep their full size; the camera starts on the tuned pose.
            Assert.AreEqual(1f, CameraPullBack);
            Assert.AreEqual(0f, CameraPitchLift);
            Assert.LessOrEqual(MaxPullBack, 1.15f, "the fit may shrink fighters by about 10% at most");
            var ok = FitStep(0.1f, 0.9f, 0.3f, 0.7f);
            Assert.LessOrEqual(ok.scale, 1f, "a field inside the frame fits as it is");
            Assert.AreEqual(0, ok.dx, 1e-4);
            Assert.AreEqual(0, ok.dy, 1e-4, "a field that fits doesn't move up or down");
            Assert.Greater(FitStep(-0.05f, 0.9f, 0.3f, 0.7f).scale, 1f, "a body past the edge needs backing off");
            Assert.Greater(FitStep(0.02f, 0.8f, 0.3f, 0.7f).dx, 0, "a field crowding the left edge slides right");
            var high = FitStep(0.1f, 0.9f, 0.3f, 0.9f);
            Assert.Less(high.dy, 0, "a head under the header moves the field down");
            Assert.GreaterOrEqual(0.3f + high.dy, FeetMin - 1e-4, "but never pushes the feet onto the skill tray");
            var low = FitStep(0.1f, 0.9f, 0.15f, 0.6f);
            Assert.Greater(low.dy, 0, "feet on the skill tray move the field up");
            Assert.Greater(FitStep(0.1f, 0.9f, 0.18f, 0.86f).scale, 1f, "too tall for the room between tray and header: back off");
        }

        [Test]
        public void ACoreIsNarrowerThanAWideModelsBox()
        {
            Assert.AreEqual(CoreShare * 6.9f, CoreRadius(3.8f, 6.9f), 1e-4, "a wyrm's wings don't count as body");
            Assert.AreEqual(0.6f, CoreRadius(0.6f, 3.9f), 1e-4, "a slim hunter keeps its own radius");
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

        // Arena's v2 tables (boss spot, add slots in order, ally slots), so the real layout is what's tested.
        static readonly P2 Anchor = new P2(2.4f, 0.4f);
        static readonly P2[] Slots = { new P2(1.97f, -3.53f), new P2(1.3f, -1.6f), new P2(3.06f, -1.18f), new P2(1.44f, 2.11f), new P2(2.86f, 3.12f) };
        static readonly (P2, float)[] Team = { (new P2(-2.6f, -1.6f), 0.9f), (new P2(-1.52f, -3.58f), 0.9f), (new P2(-3.3f, 3.9f), 0.9f), (new P2(-1.19f, 1.13f), 0.9f) };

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
            var r = new[] { CoreRadius(1.45f, 3.3f), CoreRadius(3.8f, 6.9f), CoreRadius(1.45f, 3.3f) }; // wraith, Eclipse Wyrm, wraith
            var at = PackEnemies(r, Anchor, Slots, Team);
            Assert.AreEqual(Anchor.side, at[1].side, 1e-3, "boss on its spot, right of centre");
            Assert.GreaterOrEqual(at[1].away, Anchor.away, "boss at or behind its spot");
            Assert.Less(at[0].away, at[1].away, "add ahead of the boss");
            Assert.Less(at[2].away, at[1].away, "add ahead of the boss");
            Assert.AreEqual(Slots[0].side, at[0].side, 1e-3, "first add on the front slot");
            Assert.AreEqual(Slots[1].side, at[2].side, 1e-3, "second add on the lower-centre slot, not slid");
            foreach (var p in at) Assert.Greater(p.side, 0f, "no enemy in the team's half");
            AssertClear(at, r);
        }

        [Test]
        public void AnOrdinaryWaveFillsTheForwardSlotsWithoutOverlap()
        {
            var r = new[] { 0.8f, 0.83f, 0.75f };
            var at = PackEnemies(r, Anchor, Slots, Team);
            AssertClear(at, r);
            foreach (var p in at) Assert.Greater(p.side, 0f, "no enemy in the team's half");
            Assert.AreEqual(Anchor.side, at[1].side, 1e-3, "the biggest takes the back-right anchor");
        }

        [Test]
        public void ASoloBossStandsBackRight()
        {
            var at = PackEnemies(new[] { 1.4f }, Anchor, Slots, Team);
            Assert.AreEqual(Anchor.side, at[0].side, 1e-3);
            AssertClear(at, new[] { 1.4f });
        }

        [Test]
        public void ABiggerMinionNeverStandsInFrontOfASmallerOne()
        {
            // Broodling, wolf, Hive Soldier: the biggest takes the far spot, then the smallest goes in front.
            var radii = new[] { 0.54f, 0.83f, 0.66f };
            var at = PackEnemies(radii, Anchor, Slots, Team);
            AssertClear(at, radii);
            Assert.AreEqual(Slots[0].away, at[0].away, 1e-3, "the smallest takes the front slot");
            Assert.Greater(at[2].away, at[0].away, "the wolf stands behind it");
        }

        [Test]
        public void LungesStopAtTheEdgeOfABigBody()
        {
            Assert.AreEqual(0, LungeStep(3f, 0.6f, 0.6f), 1e-4, "already close: no step");
            Assert.AreEqual(LungeMax, LungeStep(20f, 0.6f, 0.6f), 1e-4, "far: capped");
            float step = LungeStep(7f, 3.2f, 0.7f);
            Assert.AreEqual(7f - (3.2f + 0.7f + LungeReach), step, 1e-4, "stops at the boss's edge plus its own radius");
            Assert.AreEqual(5.6f - LungeStopMin, LungeStep(5.6f, 0.5f, 0.5f), 1e-4, "small targets keep the old stop");
            Assert.AreEqual(5f - (0.6f + 1.4f), LungeStep(5f, 0.6f, 0.6f, 1.4f), 1e-4, "a short reach (the Anchorback) comes closer");
            Assert.AreEqual(5f - (0.6f + 1f), LungeStep(5f, 0.6f, 1f, 0.5f), 1e-4, "but never into the target");
            Assert.AreEqual(LungeStep(7f, 0.6f, 0.6f), LungeStep(7f, 0.6f, 0.6f, 5f), 1e-4, "a long reach keeps the common stop");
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
        public void MinionsStandBelowTheirBosses()
        {
            // Length per metre of height, from the FBX bind poses: long bodies are what made minions outgrow bosses. Tails are
            // left out on both sides: the wolf's is over a third of its length, and counting it made the body tiny.
            foreach (var (id, minion, boss) in new[] { ("wolf", 1.361f, 1.031f), ("ant", 1.586f, 0.917f) })
            {
                float h = HeightOf(new UnitState { side = Side.Enemy, kind = UnitKind.Monster, defId = id });
                float b = HeightOf(new UnitState { side = Side.Enemy, kind = UnitKind.Monster, defId = id, boss = true });
                Assert.AreEqual(BossHeight, b, id + ": bosses keep their size");
                Assert.Less(h, b * 0.5f, id + " height");
                Assert.Less(h * minion, b * boss * 0.75f, id + " length");
                Assert.AreEqual(EchoHeight, HeightOf(new UnitState { side = Side.Enemy, kind = UnitKind.Echo, defId = id }), id + ": Echoes keep their size");
            }
            Assert.AreEqual(EnemyHeight, MinionHeight("goblin"), 1e-4f);
            foreach (var id in MinionScale.Keys) Assert.IsTrue(GameData.Monsters.ContainsKey(id), id);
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

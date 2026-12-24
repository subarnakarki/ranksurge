using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;
using static Ranksurge.Core.ScreenLayout;

namespace Ranksurge.Tests
{
    /// <summary>The home pins and story boxes stay clear of fixed buttons and of each other (UI fixes plan 1.0).</summary>
    public class ScreenLayoutTests
    {
        static readonly Box Screen = new Box(0, 0, 1080, 1800);
        // The home rail: a column on the right edge, like HomeScreen.Rail.
        static readonly Box Rail = new Box(540 - 78, -200, 130, 560);

        [Test]
        public void ALabelUnderTheRailMovesToItsLeft()
        {
            var pins = new[] { new Box(470, -150, 240, 170) };
            var o = Declutter(pins, new[] { Rail }, Screen);
            Assert.IsFalse(o[0].Overlaps(Rail), "pin clear of the rail");
            Assert.LessOrEqual(o[0].Right, Rail.Left);
            Assert.AreEqual(-150, o[0].y, 0.01f, "only moved sideways");
        }

        [Test]
        public void LabelsOnOnePointSpreadApart()
        {
            var pins = Enumerable.Range(0, 4).Select(_ => new Box(0, 300, 240, 170)).ToArray();
            var o = Declutter(pins, new Box[0], Screen, passes: 40);
            for (int i = 0; i < o.Length; i++)
                for (int j = i + 1; j < o.Length; j++)
                    Assert.IsFalse(o[i].Overlaps(o[j]), $"pins {i} and {j} overlap");
        }

        [Test]
        public void LabelsStayOnScreen()
        {
            var pins = new[] { new Box(600, 950, 240, 170), new Box(-700, -950, 240, 170) };
            var o = Declutter(pins, new Box[0], Screen);
            foreach (var b in o)
            {
                Assert.GreaterOrEqual(b.Left, Screen.Left - 0.01f);
                Assert.LessOrEqual(b.Right, Screen.Right + 0.01f);
                Assert.GreaterOrEqual(b.Bottom, Screen.Bottom - 0.01f);
                Assert.LessOrEqual(b.Top, Screen.Top + 0.01f);
            }
        }

        [Test]
        public void ClearLabelsDoNotMove()
        {
            var pins = new[] { new Box(-300, 200, 240, 170), new Box(100, 200, 240, 170) };
            var o = Declutter(pins, new[] { Rail }, Screen);
            Assert.AreEqual(pins[0].x, o[0].x); Assert.AreEqual(pins[0].y, o[0].y);
            Assert.AreEqual(pins[1].x, o[1].x); Assert.AreEqual(pins[1].y, o[1].y);
        }

        [Test]
        public void TheStoryBoxKeepsItsSpotWhenClear()
        {
            float y = BestBand(250, 170, 2000, new[] { new Band(1200, 1400) }, 320);
            Assert.AreEqual(320, y, 0.01f);
        }

        [Test]
        public void TheStoryBoxMovesOffAStageItWouldCover()
        {
            // Stage 1-1 low on the map, the boss (the focus) high, another stage in the middle.
            var keep = new List<Band> { new Band(300, 480), new Band(950, 1150), new Band(1700, 1950, 10) };
            float y = BestBand(250, 170, 2050, keep, 320);
            foreach (var b in keep) Assert.IsFalse(y < b.hi && y + 250 > b.lo, $"box {y}..{y + 250} covers {b.lo}..{b.hi}");
        }

        [Test]
        public void TheFocusCountsMostWhenNothingIsClear()
        {
            var keep = new List<Band> { new Band(170, 1000), new Band(1000, 2000, 10) };
            float y = BestBand(250, 170, 2000, keep, 1500);
            Assert.LessOrEqual(y + 250, 1000.01f, "covers a plain stage, not the focus");
        }

        [Test]
        public void AClampThatCausesAnOverlapIsResolved()
        {
            // Clear of each other at first; pulling the top one on screen lands it on the other.
            var pins = new[] { new Box(-200, 1000, 240, 170), new Box(-200, 800, 240, 170) };
            var o = Declutter(pins, new Box[0], Screen);
            Assert.IsFalse(o[0].Overlaps(o[1]), "clamped pin pushed off the other");
            foreach (var b in o) Assert.LessOrEqual(b.Top, Screen.Top + 0.01f);
        }

        [Test]
        public void ANarrowClearGapBetweenBandsIsFound()
        {
            // Off the 10 px grid: the only clear spot for a 100 px box is exactly 103..203.
            var bands = new[] { new Band(0, 103), new Band(203, 600) };
            float y = BestBand(100, 0, 600, bands, 300);
            Assert.AreEqual(103, y, 0.01f);
        }

        [Test]
        public void TheThreeDViewIsDrawnAtMost1080Wide()
        {
            Assert.AreEqual(1f, RenderScale(720, 1600));
            Assert.AreEqual(1f, RenderScale(1080, 2400));
            Assert.AreEqual(1080, 1440 * RenderScale(1440, 3200), 0.5f);
            Assert.AreEqual(RenderScale(1440, 3200), RenderScale(3200, 1440), "the short side counts, however it is held");
            Assert.GreaterOrEqual(RenderScale(4000, 4000), 0.5f, "never blurred past half");
        }

        [Test]
        public void ReusingTheLastResultGivesTheSameAnswer()
        {
            var pins = Enumerable.Range(0, 5).Select(i => new Box(i * 40, 300, 240, 170)).ToArray();
            var fresh = Declutter(pins, new[] { Rail }, Screen);
            var used = new Box[5];
            for (int i = 0; i < 5; i++) used[i] = new Box(999, 999, 9, 9);
            Assert.AreSame(used, Declutter(pins, new[] { Rail }, Screen, into: used));
            CollectionAssert.AreEqual(fresh, used);
            Assert.AreSame(used, SeparateVertical(pins, Screen, into: used));
            CollectionAssert.AreEqual(SeparateVertical(pins, Screen), used);
            Assert.AreEqual(3, Declutter(pins.Take(3).ToArray(), new[] { Rail }, Screen, into: used).Length, "a different count gets a new array");
        }
    }
}

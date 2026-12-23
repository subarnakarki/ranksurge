using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Hit weight, combat text times, frame statistics and group effects (plans/2026-12-23-battle-feel-and-size-build.md).</summary>
    public class BattleFeelTests
    {
        static IEnumerable<BattleFeel.Weight> All()
        {
            foreach (var basic in new[] { true, false }) foreach (var strong in new[] { true, false })
                foreach (var crit in new[] { true, false }) foreach (var ult in new[] { true, false }) foreach (var ko in new[] { true, false })
                    yield return BattleFeel.Of(basic, strong, crit, ult, ko);
        }

        [Test]
        public void EveryHitStopStaysBetween60And90Ms()
        {
            foreach (var w in All()) Assert.That(w.Stop, Is.InRange(0.06f, 0.09f));
        }

        [Test]
        public void StrongerResultsNeverFeelWeaker()
        {
            var basic = BattleFeel.Of(true, false, false, false, false);
            var skill = BattleFeel.Of(false, false, false, false, false);
            var crit = BattleFeel.Of(true, false, true, false, false);
            Assert.Less(basic.Shake, skill.Shake);
            Assert.Less(skill.Shake, crit.Shake);
            foreach (var w in All())
            {
                Assert.GreaterOrEqual(w.Stop, basic.Stop);
                Assert.GreaterOrEqual(w.Shake, basic.Shake);
                Assert.LessOrEqual(w.Shake, BattleFeel.Ultimate.Shake, "weights take the strongest part; they never add up");
            }
            var ultKill = BattleFeel.Of(false, false, true, true, true);
            Assert.AreEqual(BattleFeel.Ultimate.Shake, ultKill.Shake);
            Assert.AreEqual(Buzz.Heavy, ultKill.Buzz);
            Assert.AreEqual(Buzz.None, basic.Buzz);
        }

        [Test]
        public void CombatTextStaysReadableAtHighSpeed()
        {
            Assert.AreEqual(0.9f, BattleFeel.TextSeconds(BattleFeel.NumberSeconds, 1), 0.001f);
            Assert.AreEqual(0.636f, BattleFeel.TextSeconds(BattleFeel.NumberSeconds, 2), 0.01f);
            Assert.Greater(BattleFeel.TextSeconds(BattleFeel.NumberSeconds, 3), 0.5f);
        }

        [Test]
        public void ChainsAndGroupSlamsLandOnTheContactFrame()
        {
            Assert.AreEqual(BattleFeel.ChainFlight, BattleFeel.Lead("chain", SkillKind.Single));
            Assert.AreEqual(BattleFeel.ChainFlight, BattleFeel.Lead("surge-hook", SkillKind.Single));
            Assert.AreEqual(BattleFeel.QuakeSpread, BattleFeel.Lead("slam", SkillKind.All));
            Assert.AreEqual(0f, BattleFeel.Lead("slam", SkillKind.Single), "a single slam has no build-up");
            Assert.AreEqual(0f, BattleFeel.Lead("slash", SkillKind.Single));
        }

        [Test]
        public void OnlyAHookPullsItsTarget()
        {
            foreach (var h in GameData.Hunters.Values)
                foreach (var s in h.skills.Where(s => s.fx == "surge-hook"))
                    Assert.IsFalse(s.ranged, h.id + ": a throw knocks its target back, it does not pull");
        }

        [Test]
        public void ARepeatedCutInIsShorter()
        {
            var full = BattleFeel.Cutin(true); var again = BattleFeel.Cutin(false);
            Assert.AreEqual(1.29f, full.open + full.hold + full.close, 0.001f);
            Assert.AreEqual(0.6f, again.open + again.hold + again.close, 0.001f);
        }

        [Test]
        public void FrameStatsFindTheSlowFrames()
        {
            var s = new FrameStats(200);
            Assert.AreEqual((0f, 0f, 0f), s.Read());
            for (int i = 0; i < 300; i++) s.Add(999);    // pushed out by the next 200
            for (int i = 0; i < 188; i++) s.Add(16);
            for (int i = 0; i < 9; i++) s.Add(30);
            for (int i = 0; i < 3; i++) s.Add(120);
            Assert.AreEqual((16f, 30f, 120f), s.Read());
        }

        /// <summary>
        /// A skill that hits everyone must show its hit on everyone. Reads the effect code: each group skill's
        /// effect must not be one that calls impact for the first target alone (eight skills did, 2026-12-23).
        /// </summary>
        [Test]
        public void GroupSkillsShowTheirHitOnEveryTarget()
        {
            string dir = GameDir();
            string code = File.ReadAllText(Path.Combine(dir, "SkillFx.cs")) + "\n" + File.ReadAllText(Path.Combine(dir, "SkillFx.Signature.cs"));
            var skills = GameData.Hunters.Values.SelectMany(h => h.skills).Concat(GameData.Monsters.Values.SelectMany(m => m.skills));
            var keys = skills.Where(s => s.kind == SkillKind.All).Select(s => s.fx).Distinct().ToList();
            Assert.Greater(keys.Count, 15);
            foreach (var key in keys)
            {
                var call = Regex.Match(code, "case \"" + Regex.Escape(key) + "\": return (?:kind == SkillKind\\.All \\? )?(\\w+)\\(");
                // An unknown key plays Sweep for a group skill (SkillFx.Play).
                string name = call.Success ? call.Groups[1].Value : "Sweep";
                var body = Regex.Match(code, "static IEnumerator " + name + "\\(IFxUnit a.*?\\r?\\n        \\}", RegexOptions.Singleline);
                Assert.IsTrue(body.Success, $"{key}: effect {name} not found");
                StringAssert.Contains("impact(", body.Value, key);
                StringAssert.DoesNotContain("impact(0)", body.Value, $"{key}: {name} only hits the first target");
            }
        }

        static string GameDir()
        {
            const string rel = "Assets/Ranksurge/Scripts/Game";
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppDomain.CurrentDomain.BaseDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                    foreach (var p in new[] { Path.Combine(d.FullName, rel), Path.Combine(d.FullName, "unity", rel) })
                        if (Directory.Exists(p)) return p;
            Assert.Fail("Game scripts folder not found");
            return null;
        }
    }
}

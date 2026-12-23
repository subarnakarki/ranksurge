using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The errors kept on the phone for "Copy error report", and the version the build is checked against.</summary>
    public class ErrorLogTests
    {
        static readonly DateTime Noon = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void OnlyTheLastTwentyAreKept()
        {
            var log = new ErrorLog();
            for (int i = 0; i < 25; i++) Assert.IsTrue(log.Add("error " + i, "at A", "b1", "HomeScreen", Noon));
            Assert.AreEqual(ErrorLog.Max, log.entries.Count);
            Assert.AreEqual("error 5", log.entries[0].message);
            Assert.AreEqual("error 24", log.entries[19].message);
        }

        [Test]
        public void AnErrorEveryFrameIsCountedNotRepeated()
        {
            var log = new ErrorLog();
            Assert.IsTrue(log.Add("first", "at A", "b1", "HomeScreen", Noon));
            Assert.IsTrue(log.Add("every frame", "at B", "b1", "BattleScreen", Noon));
            for (int i = 0; i < 500; i++) Assert.IsFalse(log.Add("every frame", "at B", "b1", "BattleScreen", Noon.AddSeconds(i)));
            Assert.AreEqual(2, log.entries.Count);
            StringAssert.Contains("501 times", log.Report("phone"));
            Assert.IsTrue(log.Add("every frame", "at B", "b2", "BattleScreen", Noon), "the same error in a newer build is news");
        }

        [Test]
        public void TheReportNamesTheBuildScreenAndErrorNewestFirst()
        {
            var log = new ErrorLog();
            StringAssert.Contains("No errors", log.Report("phone"));
            log.Add("old", "at A", "Build 7", "HomeScreen", Noon);
            log.Add("new", new string('x', 9000), "Build 8", "GearScreen", Noon);
            var text = log.Report("phone");
            StringAssert.StartsWith("phone\n", text);
            StringAssert.Contains("GearScreen, Build 8", text);
            Assert.Less(text.IndexOf("new", StringComparison.Ordinal), text.IndexOf("old", StringComparison.Ordinal));
            Assert.Less(text.Length, 2500, "a long stack is cut");
        }

        [Test]
        public void TheVersionIsThreeNumbers() => Assert.IsTrue(Regex.IsMatch(GameVersion.Name, @"^\d+\.\d+\.\d+$"), GameVersion.Name);
    }
}

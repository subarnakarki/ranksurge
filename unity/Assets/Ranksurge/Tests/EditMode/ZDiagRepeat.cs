using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    // TEMPORARY verification harness for the proposed stallskulk fix. Not part of any fix.
    // Ends in Assert.Fail on purpose: the failure message IS the report (read it in the CI log).
    public class ZDiagRepeat
    {
        static PlayerSave FreshSave()
        {
            var s = Progression.NewSave();
            s.cleared = Difficulties.Total; s.energy.amount = 1000; s.energy.lastTick = 1; s.clearedMedium = 1;
            return s;
        }

        static void CheckRepeat(StringBuilder sb, string label)
        {
            var r = Progression.RepeatBreach(FreshSave(), 0, 0, 3, 1, null, null, 1, Difficulty.Medium);
            sb.AppendLine($"{label}: RepeatBreach x3 runs={r.runs} wins={r.wins} stoppedByLoss={r.stoppedByLoss}");
        }

        [Test]
        public void Diag()
        {
            var sb = new StringBuilder();
            var nick = GameData.Monsters["stallskulk"].skills.First(sk => sk.name == "Venom Nick");
            sb.AppendLine($"Venom Nick as shipped: mult={nick.mult} cd={nick.cooldown}");

            CheckRepeat(sb, "baseline (mult 1.5)");
            nick.mult = 1.25;
            CheckRepeat(sb, "candidate mult 1.25");
            nick.mult = 1.0;
            CheckRepeat(sb, "candidate mult 1.0 ");
            nick.mult = 1.5;
            CheckRepeat(sb, "restored  (mult 1.5)");

            Assert.Fail("DIAG REPORT:\n" + sb);
        }
    }
}

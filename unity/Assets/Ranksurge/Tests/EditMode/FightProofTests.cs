using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>The server pays only for a fight it can play again itself.</summary>
    public class FightProofTests
    {
        static readonly PlayerSave Strong = ServerTrial.Team(7, 0);

        static (BattleSetup setup, string moves, string mark) Fight(int n)
        {
            var p = ServerTrial.Play(Strong, 7, n).Split(':');
            return (ServerTrial.Setup(Strong, 7, n), p[0], p[1]);
        }

        [Test]
        public void EveryFightReplaysToTheSameNumbers()
        {
            for (int first = 0; first < ServerTrial.Fights; first += ServerTrial.MaxPerCall)
            {
                var lines = Enumerable.Range(first, ServerTrial.MaxPerCall).Select(i => ServerTrial.Play(ServerTrial.Team(11, i), 11, i));
                CollectionAssert.IsEmpty(ServerTrial.Check(11, first, string.Join("\n", lines)));
            }
        }

        [Test]
        public void TheTrialHasWinsAndLosses()
        {
            var outcomes = Enumerable.Range(0, ServerTrial.FightsPerTeam).Select(Fight).Select(f => FightProof.Replay(f.setup, f.moves).Outcome).ToList();
            Assert.Contains(Side.Ally, outcomes);
            Assert.Contains(Side.Enemy, outcomes);
        }

        [Test]
        public void MovesThatStopEarlyOrGoOnAreRefused()
        {
            var f = Fight(0);
            Assert.Throws<RulesException>(() => FightProof.Replay(f.setup, f.moves.Substring(2)));
            Assert.Throws<RulesException>(() => FightProof.Replay(f.setup, ""));
            Assert.Throws<RulesException>(() => FightProof.Replay(f.setup, f.moves + "0-"));
        }

        [Test]
        public void MadeUpMovesAreRefused()
        {
            var f = Fight(0);
            foreach (var bad in new[] { null, "0", "9-", "0z", "x-", new string('0', 5000) })
                Assert.Throws<RulesException>(() => FightProof.Replay(f.setup, bad), bad ?? "null");
            // An ultimate before it is charged.
            Assert.Throws<RulesException>(() => FightProof.Replay(f.setup, string.Concat(Enumerable.Repeat("2-", 40))));
        }

        [Test]
        public void ADifferentFightHasADifferentMark()
        {
            Assert.AreNotEqual(Fight(0).mark, Fight(1).mark);
            var lines = ServerTrial.Play(Strong, 7, 0).Split(':');
            Assert.AreEqual(1, ServerTrial.Check(7, 0, lines[0] + ":0000000000000000").Count);
        }

        [Test]
        public void TheMarkSeesCooldowns()
        {
            // The same fight twice, but the relics recharge for longer in one: at the start only that counter differs.
            string After(int cooldown)
            {
                var setup = ServerTrial.Setup(Strong, 7, 0);
                foreach (var u in setup.allies) { u.relic = GameData.Hunters["sera"].skills[1].Clone(); u.relic.cooldown = cooldown; }
                return FightProof.Mark(new Battle(setup));
            }
            Assert.AreEqual(After(4), After(4));
            Assert.AreNotEqual(After(4), After(8));
        }
    }
}

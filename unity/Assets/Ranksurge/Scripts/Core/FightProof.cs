using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ranksurge.Core
{
    /// <summary>
    /// A finished fight as the player's own moves, so the server can play it again and see who really won
    /// (plans/2026-12-31-no-save-files.md). Enemy moves are never sent: the server works them out itself, or a changed game
    /// could make the enemies play badly.
    /// </summary>
    public static class FightProof
    {
        const char NoTarget = '-';
        /// <summary>No fight has more turns than this, so a longer list is refused unread.</summary>
        const int MaxLength = Battle.Rules.MaxTurns * 2;

        /// <summary>Two characters per move of the player's team: the skill's slot, then the target's place in Units, or - for none.</summary>
        public static string Moves(Battle b)
        {
            var units = b.Units;
            var text = new StringBuilder();
            foreach (var a in b.Actions)
            {
                if (units.Find(u => u.id == a.actorId).side != Side.Ally) continue;
                int target = a.targetId == null ? -1 : units.FindIndex(u => u.id == a.targetId);
                text.Append((char)('0' + (int)a.skill)).Append(target < 0 ? NoTarget : (char)('a' + target));
            }
            return text.ToString();
        }

        /// <summary>
        /// Plays the fight again from its setup and the player's moves. Throws RulesException when a move breaks the rules, or
        /// when the moves end before the fight does or go on after it.
        /// </summary>
        public static Battle Replay(BattleSetup setup, string moves, Battle.Options options = null)
        {
            if (moves == null || moves.Length % 2 != 0 || moves.Length > MaxLength) throw new RulesException("The fight's moves can't be read");
            var b = new Battle(setup, options);
            var units = b.Units;
            int at = 0;
            string actor;
            while (b.Outcome == null && (actor = b.NextActor()) != null)
            {
                if (units.Find(u => u.id == actor).side == Side.Enemy) { b.Act(b.AutoAction(actor)); continue; }
                if (at >= moves.Length) throw new RulesException("The fight's moves stop before it is over");
                int slot = moves[at] - '0', target = moves[at + 1] - 'a';
                if (slot < 0 || slot > (int)SkillSlot.Inherit4 || (moves[at + 1] != NoTarget && (target < 0 || target >= units.Count)))
                    throw new RulesException("The fight's moves can't be read");
                b.Act(new BattleAction(actor, (SkillSlot)slot, moves[at + 1] == NoTarget ? null : units[target].id));
                at += 2;
            }
            if (at < moves.Length) throw new RulesException("The fight's moves go on after it is over");
            return b;
        }

        /// <summary>A short mark of how a fight stands, down to the last bit of every number. Two devices that disagree anywhere give different marks.</summary>
        public static string Mark(Battle b)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Add(long v) { for (int i = 0; i < 8; i++) { h ^= (byte)(v >> (i * 8)); h *= 1099511628211UL; } }
                void AddNumber(double v) => Add(BitConverter.DoubleToInt64Bits(v));
                Add(b.Outcome == null ? -1 : (int)b.Outcome.Value);
                Add(b.Turn);
                foreach (var u in b.Units)
                {
                    AddNumber(u.hp); AddNumber(u.shield); AddNumber(u.spd); AddNumber(u.crit); AddNumber(u.turnMeter); AddNumber(u.ultCharge);
                    Add(u.maxHp); Add(u.atk); Add(u.def); AddNumber(u.atkUp);
                    foreach (var k in u.skills) Add(k.cooldownLeft);
                    Add(u.statuses.Count);
                    foreach (var x in u.statuses) { Add((int)x.id); Add(x.turns); Add(x.stacks); }
                }
                return h.ToString("x16", CultureInfo.InvariantCulture);
            }
        }
    }

    /// <summary>
    /// The fights of the server trial. The phone and the server each make the same teams from a number, the phone plays, and
    /// the server replays. Goes away when the trial is done.
    /// </summary>
    public static class ServerTrial
    {
        public const int Fights = 200, FightsPerTeam = 20, MaxPerCall = 50;

        /// <summary>A strong, well equipped player with every breach open, always the same for the same number.</summary>
        public static PlayerSave Team(int seed, int fight)
        {
            var rng = new Rng(seed * 1000003L + fight / FightsPerTeam);
            var s = Progression.NewSave(1000000);
            s.cleared = s.clearedMedium = s.clearedHard = GameData.Districts.Length * GameData.BreachesPerDistrict;
            for (int i = 0; i < 6; i++) Progression.Recruit(s, 10, rng);
            for (int i = 0; i < 40; i++) Progression.AddLoot(s, new[] { Gear.RollItem(rng, 1 + rng.Int(60), rng.Int(2) == 0) });
            s.kai.level = 10 + rng.Int(50);
            foreach (var h in s.hunters) { h.level = 10 + rng.Int(50); h.skillLevels = new[] { 1 + rng.Int(5), 1 + rng.Int(5), 1 + rng.Int(5) }; }
            var team = new List<string> { "kai" };
            while (team.Count < Progression.TeamSize)
            {
                var id = s.hunters[rng.Int(s.hunters.Count)].id;
                if (!team.Contains(id)) team.Add(id);
            }
            Progression.SetTeam(s, team);
            foreach (var key in team) Progression.AutoEquip(s, key);
            return s;
        }

        public static BattleSetup Setup(PlayerSave s, int seed, int fight)
        {
            var rng = new Rng(seed * 7919L + fight);
            // Every fourth is an arena fight: its rivals are worked out from the player's own team.
            if (fight % 4 == 3) return Ladder.Setup(s, Ladder.Drawn(s, "2026-12-31")[rng.Int(3)], seed + fight, "2026-12-31");
            return Progression.TeamSetup(s, rng.Int(GameData.Districts.Length), rng.Int(GameData.BreachesPerDistrict), seed + fight, null, (Difficulty)rng.Int(3));
        }

        /// <summary>Plays one fight like a player who tries everything: any skill that is ready, on any living enemy. Returns "moves:mark".</summary>
        public static string Play(PlayerSave s, int seed, int fight)
        {
            var pick = new Rng(seed * 31L + fight);
            var setup = Setup(s, seed, fight);
            var b = new Battle(setup);
            string actor;
            while (b.Outcome == null && (actor = b.NextActor()) != null)
            {
                var u = b.GetUnit(actor);
                if (u.side == Side.Enemy || pick.Int(2) == 0) { b.Act(b.AutoAction(actor)); continue; }
                var ready = u.skills.Where(k => k.ready).ToList();
                var foes = b.Units.Where(x => x.side == Side.Enemy && x.alive).ToList();
                var skill = ready[pick.Int(ready.Count)];
                b.Act(new BattleAction(actor, skill.id, skill.picksEnemy ? foes[pick.Int(foes.Count)].id : null));
            }
            return FightProof.Moves(b) + ":" + FightProof.Mark(b) + StateMark.Of(setup);
        }

        /// <summary>Replays fights from <paramref name="first"/> on, one per line. Returns a line for each that came out differently.</summary>
        public static List<string> Check(int seed, int first, string fights)
        {
            var lines = (fights ?? "").Split('\n');
            if (first < 0 || first + lines.Length > Fights || lines.Length > MaxPerCall) throw new RulesException("Too many fights");
            var bad = new List<string>();
            PlayerSave s = null;
            for (int i = 0; i < lines.Length; i++)
            {
                int fight = first + i;
                if (s == null || fight % FightsPerTeam == 0) s = Team(seed, fight);
                var p = lines[i].Split(':');
                try
                {
                    var setup = Setup(s, seed, fight);
                    var mark = FightProof.Mark(FightProof.Replay(setup, p[0])) + StateMark.Of(setup);
                    if (p.Length != 2 || mark != p[1]) bad.Add($"fight {fight}: phone {(p.Length == 2 ? p[1] : "?")}, server {mark}");
                }
                catch (RulesException e) { bad.Add($"fight {fight}: {e.Message}"); }
            }
            return bad;
        }

        /// <summary>Calls one server function by name with its parameters and returns its reply.</summary>
        public delegate Task<string> Call(string function, params (string name, object value)[] with);

        /// <summary>The body Cloud Code expects: the parameters as JSON.</summary>
        public static string Body((string name, object value)[] with) =>
            "{\"params\":{" + string.Join(",", with.Select(w => $"\"{w.name}\":" + (w.value is int n ? n.ToString(CultureInfo.InvariantCulture) : $"\"{((string)w.value).Replace("\n", "\\n")}\""))) + "}}";

        /// <summary>
        /// The whole trial, the same on a phone and in agent-tools/server-check: how long a call takes, whether a repeated
        /// request changes anything, and whether the server gets the same fights. <paramref name="breathe"/> lets the screen draw between fights.
        /// </summary>
        public static async Task<string> Run(Call call, int seed, Func<double> ms, Func<Task> breathe)
        {
            async Task<(string reply, int took)> Timed(string function, params (string, object)[] with)
            {
                double from = ms();
                var reply = await call(function, with);
                return (reply, (int)Math.Round(ms() - from));
            }
            var first = await Timed("TrialLoad");
            var loads = new List<int>();
            for (int i = 0; i < 5; i++) loads.Add((await Timed("TrialLoad")).took);
            var taps = new List<int>();
            string request = null, reply = null;
            for (int i = 0; i < 8; i++)
            {
                request = Guid.NewGuid().ToString("N");
                var t = await Timed("TrialSummon", ("request", request));
                reply = t.reply; taps.Add(t.took);
            }
            bool once = (await call("TrialSummon", ("request", request))) == reply && reply.Split(':')[0] == await call("TrialLoad");

            var bad = new List<string>();
            double playing = 0;
            int replaying = 0;
            for (int from = 0; from < Fights; from += MaxPerCall)
            {
                var lines = new List<string>();
                PlayerSave s = null;
                for (int i = from; i < from + MaxPerCall; i++)
                {
                    double start = ms();
                    if (s == null || i % FightsPerTeam == 0) s = Team(seed, i);
                    lines.Add(Play(s, seed, i));
                    playing += ms() - start;
                    if (i % 5 == 4) await breathe();
                }
                var t = await Timed("TrialFights", ("seed", seed), ("first", from), ("fights", string.Join("\n", lines)));
                replaying += t.took;
                if (!string.IsNullOrEmpty(t.reply)) bad.AddRange(t.reply.Split('\n'));
            }
            taps.Sort();
            return $"Fights the same on the server: {Fights - bad.Count} of {Fights}\n" +
                $"A summon: usually {taps[taps.Count / 2]} ms, slowest {taps[taps.Count - 1]} ms\n" +
                $"First call: {first.took} ms, then loading {string.Join(", ", loads)} ms\n" +
                $"Repeated request paid once: {(once ? "yes" : "NO")}\n" +
                $"{Fights} fights: {playing:0} ms here, {replaying} ms for the server's {Fights / MaxPerCall} calls\n" +
                $"Test number {seed}" + string.Concat(bad.Take(10).Select(b => "\n" + b));
        }
    }
}

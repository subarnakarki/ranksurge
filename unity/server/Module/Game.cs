using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Ranksurge.Core;

namespace Ranksurge.Server
{
    /// <summary>
    /// The game's server without Unity's cloud around it: takes a request, changes the player's record by the rules, and answers.
    /// See plans/2026-12-31-no-save-files.md.
    /// </summary>
    public sealed class Game
    {
        const int Tries = 5, MostText = 200_000;
        const string Update = "There is a new version of the game. Update it to go on playing";

        readonly IRecordStore _store;
        readonly Func<long> _clock;
        readonly Func<int> _dice;
        readonly Action<string, Exception> _log;

        public Game(IRecordStore store, Func<long> clock = null, Func<int> dice = null, Action<string, Exception> log = null)
        {
            _store = store;
            _clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            _dice = dice ?? (() => RandomNumberGenerator.GetInt32(int.MaxValue));
            _log = log ?? ((_, __) => { });
        }

        static bool Known(GameRequest q) => q.session != null && q.session.Length == 32 && q.session.All(char.IsLetterOrDigit);

        /// <summary>Starts a session, and makes the player's record the first time.</summary>
        public Task<GameReply> Open(GameRequest q) => Change(q, (record, isNew) =>
        {
            long now = _clock();
            string day = Account.DayAt(now, q.minutesAhead);
            if (isNew) record.account = Account.New(now, day);
            var a = record.account;
            if (a.progress.version > PlayerSave.Version) return Task.FromResult((new GameReply { kind = ReplyKind.Update, message = Update }, false));
            try { Progression.Migrate(a.progress); Progression.Validate(a.progress); }
            catch (Exception e)
            {
                _log("open", e);
                return Task.FromResult((new GameReply { kind = ReplyKind.Refused, message = "Your game can't be opened right now. Nothing is lost. Please tell us" }, false));
            }
            a.Settle(now, day);
            // The numbers go on where they were, so a request from before that arrives late is still known as old.
            var session = record.sessions.Find(s => s.id == q.session) ?? new PlayerRecord.Session { id = q.session };
            if (q.number > session.number) { session.number = q.number; session.reply = null; }
            record.sessions.Remove(session);
            record.sessions.Add(session);
            while (record.sessions.Count > PlayerRecord.MostSessions) record.sessions.RemoveAt(0);
            record.version++;
            return Task.FromResult((new GameReply { now = a.now, day = a.day, version = record.version, mark = a.Mark(), after = Json.Write(a) }, true));
        });

        /// <summary>Does what the player asked, in order, until something is refused.</summary>
        public Task<GameReply> Play(GameRequest q) => Change(q, (record, isNew) =>
        {
            var session = record.sessions.Find(s => s.id == q.session);
            if (isNew || session == null || q.number <= 0 || q.number < session.number || (q.number == session.number && session.reply == null)) return Task.FromResult((new GameReply { kind = ReplyKind.Reopen }, false));
            if (q.number == session.number)
            {
                // The answer was lost on the way. The phone still has the copy it asked from, unless it was out of date even then.
                var old = session.reply;
                old.again = true;
                if (old.after == Later) { old.after = Json.Write(record.account); old.version = record.version; old.mark = record.account.Mark(); }
                return Task.FromResult((old, false));
            }
            if (q.actions == null || !GameRequest.Fits(q.actions) || q.actions.Sum(x => (x?.name?.Length ?? 0) + (x?.words?.Sum(w => w?.Length ?? 0) ?? 0)) > MostText)
                return Task.FromResult((new GameReply { kind = ReplyKind.Reopen }, false));

            long now = Math.Max(_clock(), record.account.now);
            string day = Account.DayAt(now, q.minutesAhead);
            if (string.CompareOrdinal(day, record.account.day) < 0) day = record.account.day;
            var reply = new GameReply { now = now, day = day, seeds = q.actions.Select(_ => _dice()).ToList() };
            string before = Json.Write(record.account);

            var account = record.account;
            account.Settle(now, day);
            int done = 0;
            try
            {
                for (; done < q.actions.Count; done++) Actions.Run(account, q.actions[done]?.name, q.actions[done]?.words, reply.seeds[done], now, day);
            }
            catch (Exception e)
            {
                reply.kind = ReplyKind.Refused;
                reply.message = e is RulesException ? e.Message : "That didn't work. Try again";
                if (!(e is RulesException)) _log(q.actions[done]?.name, e);
                // The refused action may have changed something before it stopped: start over and do only the good ones.
                account = Json.Read<Account>(before).Exact();
                account.Settle(now, day);
                reply.seeds.RemoveRange(done, reply.seeds.Count - done);
                for (int i = 0; i < done; i++) Actions.Run(account, q.actions[i].name, q.actions[i].words, reply.seeds[i], now, day);
            }
            account.Settle(now, day);
            record.account = account;

            bool outdated = q.version != record.version;
            record.version++;
            reply.version = record.version;
            reply.mark = account.Mark();
            session.number = q.number;
            record.sessions.Remove(session);
            record.sessions.Add(session);
            // Kept for a repeat, without the account itself: a repeat gets it as it is by then.
            bool whole = outdated || reply.kind == ReplyKind.Refused;
            session.reply = Json.Read<GameReply>(Json.Write(reply));
            if (whole) session.reply.after = Later;
            if (reply.kind == ReplyKind.Refused) reply.after = Json.Write(account);
            else if (outdated) reply.before = before;
            return Task.FromResult((reply, true));
        });

        /// <summary>Stands for the account in a kept reply.</summary>
        const string Later = "*";

        /// <summary>Loads the record, changes it, and writes it. When another request got in between, starts again from the new record.</summary>
        async Task<GameReply> Change(GameRequest q, Func<PlayerRecord, bool, Task<(GameReply reply, bool write)>> change)
        {
            if (q == null || q.rules != GameRequest.RulesNow) return new GameReply { kind = ReplyKind.Update, message = q != null && q.rules > GameRequest.RulesNow ? "The game is being updated. Try again in a few minutes" : Update };
            if (!Known(q)) return new GameReply { kind = ReplyKind.Reopen };
            for (int i = 0; i < Tries; i++)
            {
                var (json, writeLock) = await _store.Load();
                var record = json == null ? new PlayerRecord() : Json.Read<PlayerRecord>(json);
                record.account.Exact();
                var (reply, write) = await change(record, json == null);
                if (!write || await _store.Save(Json.Write(record), writeLock)) return reply;
            }
            throw new Exception("The record kept changing");
        }
    }
}

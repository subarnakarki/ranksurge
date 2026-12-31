using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ranksurge.Core
{
    [Serializable] public sealed class ActionCall { public string name = ""; public string[] words = new string[0]; }

    /// <summary>What the phone sends. A request is known by its session and number, so the same one is never done twice.</summary>
    [Serializable]
    public sealed class GameRequest
    {
        /// <summary>Goes up whenever the rules or the actions change. Phone and server must have the same, or their results differ.</summary>
        public const int RulesNow = 1;
        public int rules = RulesNow;
        /// <summary>One start of the game on one phone.</summary>
        public string session = "";
        public int number;
        /// <summary>The version of the account the phone has.</summary>
        public long version;
        /// <summary>How many minutes the phone's clock is ahead of UTC, for when its day starts.</summary>
        public int minutesAhead;
        public List<ActionCall> actions = new List<ActionCall>();

        /// <summary>The most actions, and the most heavy ones, the server does in one request.</summary>
        public const int MostActions = 40, MostHeavy = 3;
        public static bool Fits(List<ActionCall> actions) => actions.Count <= MostActions && actions.Count(a => Actions.IsHeavy(a?.name)) <= MostHeavy;
    }

    public enum ReplyKind
    {
        Ok,
        /// <summary>The rules refused the last action tried. Those before it are done.</summary>
        Refused,
        /// <summary>The server doesn't know this session any more. Nothing was done.</summary>
        Reopen,
        /// <summary>The game and the server have different rules.</summary>
        Update,
    }

    [Serializable]
    public sealed class GameReply
    {
        public ReplyKind kind;
        public string message = "";
        /// <summary>The dice for each action that was done, in order. As many as were done.</summary>
        public List<int> seeds = new List<int>();
        public long now;
        public string day = "";
        public long version;
        /// <summary>The account's mark after all of it.</summary>
        public string mark = "";
        /// <summary>The account as it was before the actions, when the phone's copy was out of date. "" otherwise.</summary>
        public string before = "";
        /// <summary>The account as it is now, when the phone must simply take it. "" otherwise.</summary>
        public string after = "";
        /// <summary>True when this answers a request that was already done.</summary>
        public bool again;
    }

    /// <summary>How the phone reaches the server. Both calls throw when no answer came.</summary>
    public interface IGameServer
    {
        /// <summary>Starts a session. The reply holds the account in "after".</summary>
        Task<GameReply> Open(GameRequest request);
        Task<GameReply> Play(GameRequest request);
        Account Read(string account);
        string Write(Account account);
        /// <summary>No answer came, or an unusable one. Waits, or shows "No connection" until the player taps Try again.</summary>
        Task Lost(int tries, Exception why);
    }

    /// <summary>
    /// The phone's side: a copy of the account to draw from, and one request at a time to change it. Nothing is written to the
    /// phone. Without Unity, so the tests play it against the real server code (unity/server/Tests).
    /// Everything must happen on one thread, as Unity's main thread does by itself.
    /// </summary>
    public sealed class OnlineGame
    {
        readonly IGameServer _server;
        readonly Func<int> _minutesAhead;
        readonly Func<double> _seconds;
        readonly string _session = Guid.NewGuid().ToString("N");
        readonly List<ActionCall> _waiting = new List<ActionCall>();
        Task _busy = Task.CompletedTask;
        int _number;
        bool _asking;
        /// <summary>The account as it was before choices made while a request is on its way. Null when there are none.</summary>
        string _clean;
        long _version, _now;
        double _nowAt;

        public Account Account { get; private set; }
        public PlayerSave Save => Account?.progress;
        /// <summary>The whole account was replaced, so every screen must be drawn again.</summary>
        public event Action Replaced;
        /// <summary>How often the phone's result differed from the server's. Should stay 0; the server's copy is used when it happens.</summary>
        public int Differences { get; private set; }
        /// <summary>True while a request is on its way, or free changes wait to be sent.</summary>
        public bool Unsent => !_busy.IsCompleted || _waiting.Count > 0;

        /// <param name="seconds">A clock that only runs forward, however the phone's date is set.</param>
        public OnlineGame(IGameServer server, Func<int> minutesAhead, Func<double> seconds) { _server = server; _minutesAhead = minutesAhead; _seconds = seconds; }

        /// <summary>The server's time now, as well as the phone can tell. Never ahead of it.</summary>
        public long Now => _now + (long)Math.Max(0, _seconds() - _nowAt);
        public string Day
        {
            get { var d = Account.DayAt(Now, _minutesAhead()); return Account != null && string.CompareOrdinal(d, Account.day) < 0 ? Account.day : d; }
        }

        public Task Open() => Next(OpenNow);

        /// <summary>
        /// A choice that costs nothing: it shows at once and is sent soon after (see Send). Throws RulesException when the rules
        /// refuse it, and then nothing changed.
        /// </summary>
        public object Choose(string name, params string[] words)
        {
            if (!Actions.IsFree(name)) throw new ArgumentException(name + " must wait for the server");
            // The server does what was asked first and this after it. So must the phone, once the answer is here.
            if (_asking && _clean == null) _clean = _server.Write(Account);
            var result = Actions.Run(Account, name, words, 0, Now, Day);
            _waiting.Add(new ActionCall { name = name, words = words });
            if (_waiting.Count >= GameRequest.MostActions && _busy.IsCompleted) _ = Send();
            return result;
        }

        /// <summary>Sends the free changes that wait. Called a moment after the last one and when the game goes to the back.</summary>
        public Task Send() => Next(async () => { while (_waiting.Count > 0) await Ask(null); });

        /// <summary>
        /// Does an action on the server and returns its result. Throws RulesException, with words for the player, when it was
        /// refused. Waits as long as it takes: without a connection Lost holds it, so it is never half known whether it happened.
        /// </summary>
        public async Task<object> Do(string name, params string[] words)
        {
            object result = null;
            await Next(async () => result = await Ask(new ActionCall { name = name, words = words }));
            return result;
        }

        /// <summary>One thing at a time, in the order asked.</summary>
        Task Next(Func<Task> what)
        {
            async Task Run(Task before) { try { await before; } catch (Exception) { } await what(); }
            return _busy = Run(_busy);
        }

        async Task OpenNow()
        {
            var request = new GameRequest { session = _session, number = _number, minutesAhead = _minutesAhead() };
            var reply = await Answer(() => _server.Open(request));
            if (reply.kind != ReplyKind.Ok) throw new RulesException(reply.message);
            _clean = null;
            Account = _server.Read(reply.after).Exact();
            Time(reply);
            ChooseAgain();
            Replaced?.Invoke();
        }

        async Task<GameReply> Answer(Func<Task<GameReply>> ask)
        {
            for (int tries = 1; ; tries++)
                try { return await ask() ?? throw new Exception("Empty answer"); }
                catch (Exception e) when (!(e is RulesException)) { await _server.Lost(tries, e); }
        }

        void Time(GameReply r) { _version = r.version; _now = r.now; _nowAt = _seconds(); }

        /// <summary>Puts the choices that wait on a copy that was just taken from the server. One that no longer fits is dropped.</summary>
        void ChooseAgain()
        {
            if (_waiting.Count == 0) return;
            var was = _server.Write(Account);
            for (int i = 0; i < _waiting.Count; i++)
                try { Actions.Run(Account, _waiting[i].name, _waiting[i].words, 0, Now, Day); }
                catch (RulesException) { _waiting.RemoveAt(i); Account = _server.Read(was).Exact(); i = -1; } // it may be half done: start over without it
        }

        /// <summary>The first choices that wait, as many as fit in one request beside the main action.</summary>
        List<ActionCall> Batch(ActionCall main)
        {
            var sent = new List<ActionCall>();
            foreach (var w in _waiting)
            {
                sent.Add(w);
                if (main != null) sent.Add(main);
                bool fits = GameRequest.Fits(sent);
                if (main != null) sent.RemoveAt(sent.Count - 1);
                if (!fits) { sent.RemoveAt(sent.Count - 1); break; }
            }
            return sent;
        }

        async Task<object> Ask(ActionCall main)
        {
            if (Account == null) await OpenNow();
            while (true)
            {
                var sent = Batch(main);
                int free = sent.Count;
                bool withMain = main != null && free == _waiting.Count;
                if (withMain) sent.Add(main);
                var request = new GameRequest { session = _session, number = ++_number, version = _version, minutesAhead = _minutesAhead(), actions = sent };
                GameReply reply;
                _asking = true;
                try { reply = await Answer(() => _server.Play(request)); }
                finally { _asking = false; }

                if (reply.kind == ReplyKind.Update) throw new RulesException(reply.message);
                if (reply.kind == ReplyKind.Reopen)
                {
                    await OpenNow(); // the choices still wait and go on again
                    if (main == null) return null;
                    throw new RulesException("Your game was open somewhere else. This is how it is now");
                }
                bool mainRefused = false;
                if (reply.kind == ReplyKind.Refused)
                {
                    int done = reply.seeds.Count;
                    mainRefused = done >= free;
                    // A choice that was refused goes too. The rest were not tried.
                    _waiting.RemoveRange(0, mainRefused ? free : done + 1);
                }
                else _waiting.RemoveRange(0, free);

                bool later = _clean != null, replaced = later || reply.before != "" || reply.after != "";
                if (reply.after != "") Account = _server.Read(reply.after).Exact();
                else if (reply.before != "") Account = _server.Read(reply.before).Exact();
                else if (later) Account = _server.Read(_clean).Exact();
                _clean = null;

                object result = null;
                bool lost = reply.after != "";
                if (reply.after == "")
                {
                    try
                    {
                        Account.Settle(reply.now, reply.day);
                        // Choices are on the phone's copy already, unless it is the server's from before them.
                        for (int i = reply.before != "" ? 0 : free; i < sent.Count; i++)
                            result = Actions.Run(Account, sent[i].name, sent[i].words, reply.seeds[i], reply.now, reply.day);
                        Account.Settle(reply.now, reply.day);
                    }
                    // The server did it, so this copy must be wrong. Never told as a refusal.
                    catch (Exception) { lost = true; }
                }
                Time(reply);
                // Choices for the next request are on this copy already: then it can only be compared after that one.
                bool ahead = !replaced && _waiting.Count > 0;
                if (!ahead && Account.Mark() != reply.mark) { Differences++; await OpenNow(); }
                else if (replaced) { ChooseAgain(); Replaced?.Invoke(); }

                if (mainRefused) throw new RulesException(reply.message);
                if (reply.kind == ReplyKind.Refused || !withMain) { if (main == null) return null; continue; }
                if (lost) throw new RulesException("That went through. This is how your game is now");
                return result;
            }
        }
    }
}

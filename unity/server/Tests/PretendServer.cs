using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ranksurge.Core;

namespace Ranksurge.Server.Tests
{
    /// <summary>A database in memory with Cloud Save's write lock.</summary>
    sealed class PretendStore : IRecordStore
    {
        public string Json;
        public int Lock, Writes;
        /// <summary>Another request that gets in just before the next write.</summary>
        public Func<Task> Between;

        public Task<(string json, string writeLock)> Load() => Task.FromResult((Json, Json == null ? null : Lock.ToString()));

        public async Task<bool> Save(string json, string writeLock)
        {
            var other = Between; Between = null;
            if (other != null) await other();
            if (writeLock != (Json == null ? null : Lock.ToString())) return false;
            Json = json; Lock++; Writes++;
            return true;
        }

        public Task Delete() { Json = null; return Task.CompletedTask; }

        public PlayerRecord Record { get => Server.Json.Read<PlayerRecord>(Json); set { Json = Server.Json.Write(value); Lock++; } }
        public PlayerSave Progress => Record.account.progress;
        public void Change(Action<Account> how) { var r = Record; how(r.account); r.version++; Record = r; }
        /// <summary>Changes the account without anyone being told, for setting a test up.</summary>
        public void Quietly(Action<Account> how) { var r = Record; how(r.account); Record = r; }
    }

    /// <summary>Runs a test on one thread, as the game does on Unity's main thread.</summary>
    static class OneThread
    {
        sealed class Line : System.Threading.SynchronizationContext
        {
            public readonly System.Collections.Concurrent.BlockingCollection<Action> Work = new System.Collections.Concurrent.BlockingCollection<Action>();
            public override void Post(System.Threading.SendOrPostCallback d, object state) => Work.Add(() => d(state));
        }

        public static void Run(Func<Task> what)
        {
            var was = System.Threading.SynchronizationContext.Current;
            var line = new Line();
            System.Threading.SynchronizationContext.SetSynchronizationContext(line);
            try
            {
                var task = what();
                task.ContinueWith(_ => line.Work.CompleteAdding(), TaskScheduler.Default);
                foreach (var next in line.Work.GetConsumingEnumerable()) next();
                task.GetAwaiter().GetResult();
            }
            finally { System.Threading.SynchronizationContext.SetSynchronizationContext(was); }
        }
    }

    /// <summary>The way between a phone and the real server code: everything passes as text, and answers can get lost.</summary>
    sealed class Wire : IGameServer
    {
        public readonly PretendStore Store;
        public long Clock = 1_800_000_000;
        public int Lost_, Calls;
        /// <summary>The numbers of the calls (from 1) whose answer never arrives, and those that never reach the server.</summary>
        public readonly HashSet<int> LoseAnswer = new HashSet<int>(), LoseRequest = new HashSet<int>();
        /// <summary>While set, answers are ready but stay on the way until it is finished.</summary>
        public TaskCompletionSource<bool> Hold;
        public readonly List<string> Broken = new List<string>();
        int _dice = 7;

        public Wire(PretendStore store) { Store = store; }

        public Game Server => new Game(Store, () => Clock, () => _dice = unchecked(_dice * 1103515245 + 12345) & 0x7fffffff, (name, e) => Broken.Add(name + ": " + e));

        async Task<GameReply> Pass(GameRequest q, Func<GameRequest, Task<GameReply>> to)
        {
            int n = ++Calls;
            if (LoseRequest.Contains(n)) throw new TimeoutException();
            var hold = Hold;
            var reply = await to(Json.Read<GameRequest>(Json.Write(q)));
            if (hold != null) await hold.Task; // the rest runs when the test lets go
            if (LoseAnswer.Contains(n)) throw new TimeoutException();
            return Json.Read<GameReply>(Json.Write(reply));
        }

        public Task<GameReply> Open(GameRequest q) => Pass(q, Server.Open);
        public Task<GameReply> Play(GameRequest q) => Pass(q, x => RefuseAll ? Task.FromResult(new GameReply { kind = ReplyKind.Reopen }) : Server.Play(x));
        /// <summary>The server answers every request with Reopen.</summary>
        public bool RefuseAll;
        public Account Read(string account) => Json.Read<Account>(account);
        public string Write(Account account) => Json.Write(account);
        public Task Lost(int tries, Exception why) { Lost_++; return tries > 10 ? throw new Exception("Gave up", why) : Task.CompletedTask; }

        public OnlineGame Phone(int minutesAhead = 0) => new OnlineGame(this, () => minutesAhead, () => Clock);

        public static async Task<(Wire wire, OnlineGame phone)> Start(int minutesAhead = 0)
        {
            var w = new Wire(new PretendStore());
            var p = w.Phone(minutesAhead);
            await p.Open();
            return (w, p);
        }

        /// <summary>A strong player with everything open, on a phone that has just opened the game.</summary>
        public static async Task<(Wire wire, OnlineGame phone)> StartStrong()
        {
            var (w, _) = await Start();
            w.Store.Change(a =>
            {
                a.progress = ServerTrial.Team(5, 0);
                var s = a.progress;
                s.tutorialStep = (int)TutorialStep.Done; s.gold = 5_000_000; s.crystals = 50_000;
                s.kai.level = 60; s.kai.unspentPoints = 40; s.shards = 5000; s.skillBooks = 5; s.sTickets = 2; s.sigils = 30; s.evolveStones = 50; s.cores = new[] { 0, 5, 5, 5 };
            });
            var p = w.Phone();
            await p.Open();
            return (w, p);
        }

        /// <summary>Plays a started fight on Auto on the phone and sends the moves.</summary>
        public static async Task<FightResult> Fight(OnlineGame p, string name, params string[] words)
        {
            var setup = (BattleSetup)await p.Do(name, words);
            return (FightResult)await p.Do("fight-end", Auto(setup, p.Account.fight.Options));
        }

        public static string Auto(BattleSetup setup, Battle.Options options = null)
        {
            var b = new Battle(setup, options);
            string who;
            while (b.Outcome == null && (who = b.NextActor()) != null) b.Act(b.AutoAction(who));
            return FightProof.Moves(b);
        }
    }
}

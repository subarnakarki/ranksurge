using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>What one action needs besides the account: the server's dice and its time.</summary>
    public sealed class ActionContext
    {
        public int seed;
        public long now;
        public string today;
        public Rng Rng() => new Rng(seed);
    }

    /// <summary>How a fight that was played ended.</summary>
    public sealed class FightResult
    {
        public Side winner;
        public BreachOutcome breach;
        public LadderOutcome arena;
        public Rival rival;
    }

    /// <summary>
    /// Every way a player's progress can change, by name. The phone sends the name and a few words; the server runs the action
    /// and answers with its dice and time; the phone then runs the same action and gets the same result. So an action must
    /// take nothing from the phone but choices, check everything it is told, and use only the dice and time it is given.
    /// </summary>
    public static class Actions
    {
        const int MostGear = Progression.StashLimit * 2;
        static readonly TutorialPacing Pacing = new TutorialPacing();

        delegate object Act(Account a, Words w, ActionContext c);

        /// <summary>The words sent with an action, read one after another. Anything missing or odd is refused.</summary>
        sealed class Words
        {
            readonly string[] _all; int _at;
            public Words(string[] all) { _all = all ?? Array.Empty<string>(); }
            public string Text() => _at < _all.Length ? _all[_at++] ?? "" : throw new RulesException("Something was missing. Try again");
            public int Number() => int.TryParse(Text(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n) ? n : throw new RulesException("That number can't be read");
            public int Number(int from, int to) { int n = Number(); return n >= from && n <= to ? n : throw new RulesException("That number is out of range"); }
            public bool Yes() => Text() == "1";
            public T One<T>() where T : struct, Enum { var v = (T)Enum.ToObject(typeof(T), Number()); return Enum.IsDefined(typeof(T), v) ? v : throw new RulesException("That choice doesn't exist"); }
            /// <summary>All the words that are left.</summary>
            public string[] Rest(int most)
            {
                var r = _all.Skip(_at).Select(x => x ?? "").ToArray();
                _at = _all.Length;
                return r.Length <= most ? r : throw new RulesException("That is too much at once");
            }
        }

        static object Did(Action act) { act(); return null; }
        static GearItem Item(PlayerSave s, string id) => s.inventory.FirstOrDefault(g => g.id == id) ?? throw new RulesException("That piece is gone");
        static SkillSlot Skill(Words w) => (SkillSlot)w.Number(0, 2);
        static List<int> OathList(Words w)
        {
            var oaths = w.Rest(Oaths.All.Count).Select(x => new Words(new[] { x }).One<OathId>()).ToList();
            if (oaths.Distinct().Count() != oaths.Count) throw new RulesException("Each oath can only be sworn once");
            return oaths.Select(o => (int)o).ToList();
        }

        static readonly Dictionary<string, Act> All = new Dictionary<string, Act>
        {
            // ---------- fights: started, played on the phone, and played again here ----------
            ["fight-breach"] = (a, w, c) =>
            {
                var f = new StartedFight { kind = FightKind.Breach, district = w.Number(), breach = w.Number(), tier = w.One<Difficulty>(), oaths = OathList(w), seed = c.seed, day = c.today };
                var setup = f.Setup(a.progress);
                if (Energy.Amount(a.progress, c.now) < Energy.CostFor(a.progress, f.district, f.breach, f.tier)) throw new RulesException("Not enough energy");
                f.fighters = StateMark.Of(setup);
                a.fight = f;
                return setup;
            },
            ["fight-arena"] = (a, w, c) =>
            {
                var f = new StartedFight { kind = FightKind.Arena, rival = w.One<RivalLevel>(), seed = c.seed, day = c.today };
                var setup = f.Setup(a.progress);
                Ladder.TakeTicket(a.progress, c.today);
                f.fighters = StateMark.Of(setup);
                a.fight = f;
                return setup;
            },
            ["fight-prologue"] = (a, w, c) =>
            {
                if (Tutorial.Step(a.progress) != TutorialStep.PrologueBattle) throw new RulesException("The prologue is over");
                a.fight = new StartedFight { kind = FightKind.Prologue, seed = c.seed, day = c.today };
                var setup = a.fight.Setup(a.progress);
                a.fight.fighters = StateMark.Of(setup);
                return setup;
            },
            ["fight-end"] = (a, w, c) => EndFight(a, w.Text(), c),
            ["repeat"] = (a, w, c) =>
            {
                int d = w.Number(), b = w.Number(); var tier = w.One<Difficulty>(); int times = w.Number();
                return Progression.RepeatBreach(a.progress, d, b, times, c.seed, OathList(w).Select(o => (OathId)o), c.today, c.now, tier);
            },
            ["bind"] = (a, w, c) => Progression.BindEcho(a.progress, w.Number(), c.Rng()),
            ["catch-up"] = (a, w, c) => (Progression.BindMissed(a.progress, c.Rng()), Missions.TakeLate(a.progress, c.today)),

            // ---------- hunters ----------
            ["recruit"] = (a, w, c) =>
            {
                int n = w.Number();
                return n == 1 || n == 10 ? Progression.Recruit(a.progress, n, c.Rng()) : throw new RulesException("Recruit 1 or 10");
            },
            ["s-ticket"] = (a, w, c) => Progression.UseSTicket(a.progress, c.Rng()),
            ["train"] = (a, w, c) => Did(() => Training.To(a.progress, w.Text(), w.Number())),
            ["skill"] = (a, w, c) => Did(() => Progression.UpgradeSkill(a.progress, w.Text(), Skill(w), w.Yes())),
            ["stat"] = (a, w, c) => Did(() => Progression.SpendStatPoint(a.progress, w.Text(), w.Number())),
            ["stat-reset"] = (a, w, c) => Progression.ResetStatPoints(a.progress),
            ["kai-boost"] = (a, w, c) => Progression.KaiBoost(a.progress),
            ["echo-rank"] = (a, w, c) => Did(() => EchoRank.RankUp(a.progress, w.Text())),
            ["sigil"] = (a, w, c) => Did(() => Sigils.Place(a.progress, w.Text(), w.Yes())),
            ["sigil-refund"] = (a, w, c) => Sigils.Refund(a.progress, w.Text()),
            ["skin-buy"] = (a, w, c) => Did(() => Skins.Buy(a.progress, w.Text())),

            // ---------- gear ----------
            ["enhance"] = (a, w, c) => Did(() => Progression.Enhance(a.progress, w.Text())),
            ["evolve"] = (a, w, c) => Did(() => GearGrowth.Evolve(a.progress, w.Text(), c.Rng())),
            ["infuse"] = (a, w, c) => Did(() => Infusion.Infuse(a.progress, w.Text(), w.One<Affinity>())),
            ["sell"] = (a, w, c) =>
            {
                var going = new HashSet<string>(w.Rest(MostGear));
                var items = a.progress.inventory.Where(g => going.Contains(g.id)).ToList();
                if (items.Count == 0 || items.Count != going.Count) throw new RulesException("Some of that gear is gone");
                int stash = Progression.StashCount(a.progress);
                var sale = Selling.Sell(a.progress, items);
                a.sale = HeldSale.Of(sale, stash);
                return sale;
            },
            ["sell-undo"] = (a, w, c) => Did(() =>
            {
                // Without this, selling and taking back after new drops would fill the stash past its limit.
                if (Progression.StashCount(a.progress) + a.sale.items.Count > Math.Max(Progression.StashLimit, a.sale.stash)) throw new RulesException("Your stash has no room for it any more");
                Selling.Undo(a.progress, a.sale.Back());
                a.sale = new HeldSale();
            }),
            ["advice"] = (a, w, c) => Did(() => TeamAdvice.Buy(a.progress, new TeamFix
                { kind = w.One<TeamFix.Kind>(), who = w.Text(), gear = w.Text(), skill = Skill(w), book = w.Yes(), steps = w.Number(1, 100), cost = w.Number() })),

            // ---------- the day ----------
            ["login"] = (a, w, c) => LoginRewards.Claim(a.progress, c.today),
            ["collect"] = (a, w, c) =>
            {
                string id = w.Text();
                var chore = Today.List(a.progress, c.today, c.now).FirstOrDefault(x => x.Id == id && x.state == ChoreState.Ready) ?? throw new RulesException("Nothing to collect here");
                return new List<(Chore chore, Haul got)> { (chore, Today.Collect(a.progress, chore, c.today, c.now)) };
            },
            ["collect-all"] = (a, w, c) => Today.CollectAll(a.progress, c.today, c.now),
            ["goal"] = (a, w, c) => Did(() => Missions.ClaimAchievement(a.progress, w.Number())),
            ["goals"] = (a, w, c) => Missions.ClaimAllAchievements(a.progress),
            ["arena-week"] = (a, w, c) => Ladder.ClaimWeekly(a.progress, c.today),
            ["arena-ticket"] = (a, w, c) => Did(() => Ladder.BuyTicket(a.progress, c.today)),
            ["energy"] = (a, w, c) => Energy.Refill(a.progress, c.today, c.now, w.Yes()),
            ["shop"] = (a, w, c) => ShardShop.Buy(a.progress, w.Text(), w.Text(), c.Rng(), c.today, c.now),
            ["trips"] = (a, w, c) =>
            {
                var words = w.Rest(2 * 20);
                if (words.Length == 0 || words.Length % 2 != 0) throw new RulesException("Pick who goes");
                var trips = Enumerable.Range(0, words.Length / 2).Select(i => (words[2 * i], new Words(new[] { words[2 * i + 1] }).Number())).ToList();
                // One hunter: say why not. Several: everyone who can go goes.
                if (trips.Count == 1) { Expeditions.Start(a.progress, trips[0].Item1, trips[0].Item2, c.now); return new List<string> { trips[0].Item1 }; }
                return Expeditions.SendAgain(a.progress, trips, c.now);
            },
            ["trip-now"] = (a, w, c) => Expeditions.ReturnNow(a.progress, w.Text(), c.now),
            ["trip-collect"] = (a, w, c) => Expeditions.Collect(a.progress, w.Text(), c.now),
            ["trips-collect"] = (a, w, c) => Expeditions.CollectAll(a.progress, c.now),

            // ---------- the guided start ----------
            ["guide-prologue-start"] = (a, w, c) => Did(() => { if (Tutorial.Step(a.progress) == TutorialStep.Prologue) Tutorial.StartPrologue(a.progress, c.now); }),
            ["guide-prologue-end"] = (a, w, c) => Did(() => { if (Tutorial.Step(a.progress) == TutorialStep.Prologue) Tutorial.FinishPrologue(a.progress, c.now); }),
            ["guide-summon"] = (a, w, c) => Tutorial.Step(a.progress) == TutorialStep.FirstSummon ? Tutorial.OpenSummon(a.progress, Pacing, c.Rng(), c.now) : throw new RulesException("The free summon is used"),
            ["guide-summon-end"] = (a, w, c) => Did(() => { if (Tutorial.Granted(a.progress, Tutorial.Reward.Summon)) Tutorial.FinishSummon(a.progress); }),
            ["guide-team"] = (a, w, c) => Tutorial.TeamUp(a.progress, c.now),
            ["guide-boost"] = (a, w, c) => Tutorial.RankUpKai(a.progress, Pacing, c.now),
            ["guide-end"] = (a, w, c) => Did(() => Tutorial.FinishHook(a.progress, Pacing, c.now)),

            ["reset"] = (a, w, c) => Did(() =>
            {
                var fresh = Account.New(c.now, c.today);
                a.progress = fresh.progress; a.fight = fresh.fight; a.sale = fresh.sale;
            }),

            // ---------- free choices: these may show at once, before the server has answered ----------
            ["team"] = (a, w, c) => Did(() => Progression.SetTeam(a.progress, w.Rest(Progression.TeamSize))),
            ["equip"] = (a, w, c) => Did(() => Progression.Equip(a.progress, w.Text(), w.Text())),
            ["move-gear"] = (a, w, c) => Did(() => Progression.MoveGear(a.progress, w.Text(), w.Text(), w.Yes())),
            ["best-gear"] = (a, w, c) => Did(() => Progression.AutoEquip(a.progress, w.Text())),
            ["dress-team"] = (a, w, c) => Progression.DressTeam(a.progress),
            ["worn"] = (a, w, c) => Did(() => Wear(a.progress, w.Rest(2 * MostGear))),
            ["keep-safe"] = (a, w, c) => Did(() => Item(a.progress, w.Text()).locked = w.Yes()),
            ["drop-rule"] = (a, w, c) => Did(() =>
            {
                if (!w.Yes()) { Selling.SetDropRule(a.progress, null); return; }
                Selling.SetDropRule(a.progress, new SellRule { rarities = w.Number(0, 15), upTo = w.One<ItemGrade>(), keepUpgrades = w.Yes(), keepStats = w.Number(0, 31), slotsOff = w.Number(0, 127) });
            }),
            ["look"] = (a, w, c) => Did(() => Skins.Wear(a.progress, w.Text(), w.Text())),
            ["tier"] = (a, w, c) => Did(() => Difficulties.Select(a.progress, w.One<Difficulty>())),
            ["seen-hunters"] = (a, w, c) => Did(() => a.progress.unseen = new List<string>()),
            ["seen-guide"] = (a, w, c) => Did(() => a.progress.guideSeen |= w.Number(0, 255)),
            ["seen-tip"] = (a, w, c) => Did(() => { string id = w.Text(); if (Tips.Get(id) == null) throw new RulesException("No such tip"); Tips.Mark(a.progress, id); }),
            ["tips-again"] = (a, w, c) => Did(() => Tips.Reset(a.progress)),
            ["seen-story"] = (a, w, c) => Did(() => { string id = w.Text(); if (Story.Get(id) == null) throw new RulesException("No such scene"); Story.MarkSeen(a.progress, id); }),
        };

        static readonly HashSet<string> Free = new HashSet<string>
        {
            "team", "equip", "move-gear", "best-gear", "dress-team", "worn", "keep-safe", "drop-rule", "look", "tier",
            "seen-hunters", "seen-guide", "seen-tip", "tips-again", "seen-story",
        };

        /// <summary>Actions that search all the gear or play several fights, so only a few fit in one request.</summary>
        static readonly HashSet<string> Heavy = new HashSet<string> { "best-gear", "dress-team", "repeat" };
        public static bool IsHeavy(string name) => Heavy.Contains(name ?? "");

        public static IEnumerable<string> Names => All.Keys;
        /// <summary>True when the phone may show it at once: it costs nothing, gives nothing and rolls no dice.</summary>
        public static bool IsFree(string name) => Free.Contains(name);

        /// <summary>Runs one action. Throws RulesException when the rules refuse it; the account may then be half changed and must be thrown away.</summary>
        public static object Run(Account a, string name, string[] words, int seed, long now, string today)
        {
            if (name == null || !All.TryGetValue(name, out var act)) throw new RulesException("This version of the game can't do that. Update it and try again");
            using (GameClock.Hold(now, today)) return act(a, new Words(words), new ActionContext { seed = seed, now = now, today = today });
        }

        static FightResult EndFight(Account a, string moves, ActionContext c)
        {
            var f = a.fight;
            var s = a.progress;
            var winner = FightProof.Replay(f.Again(s), moves, f.Options).Outcome ?? throw new RulesException("That fight isn't over");
            var r = new FightResult { winner = winner };
            if (f.kind == FightKind.Breach)
            {
                // The energy was there at the start, but could have been spent on something else since.
                if (winner == Side.Ally && Energy.Amount(s, c.now) < Energy.CostFor(s, f.district, f.breach, f.tier)) throw new RulesException("Not enough energy");
                bool stage1 = f.district == 0 && f.breach == 0 && Tutorial.Step(s) == TutorialStep.Stage1;
                r.breach = Progression.FinishBreach(s, f.district, f.breach, winner, c.Rng(), c.today, c.now, f.tier);
                if (stage1) Tutorial.FinishStage1(s, Pacing, winner, c.now);
            }
            else if (f.kind == FightKind.Arena) { r.rival = f.Rival(s); r.arena = Ladder.Finish(s, r.rival, winner, c.today); }
            else if (winner == Side.Ally) Tutorial.WinPrologue(s, c.now);
            a.fight = new StartedFight();
            return r;
        }

        /// <summary>Who wears what, as piece and wearer in turn, for taking a gear change back. Pieces not named come off.</summary>
        static void Wear(PlayerSave s, string[] words)
        {
            if (words.Length % 2 != 0) throw new RulesException("That gear can't be put back");
            var by = new Dictionary<string, string>();
            var full = new HashSet<string>();
            for (int i = 0; i < words.Length; i += 2)
            {
                string id = words[i], who = words[i + 1];
                if (!Progression.Owns(s, who) || by.ContainsKey(id) || !full.Add(who + "|" + Item(s, id).slot)) throw new RulesException("That gear can't be put back");
                by[id] = who;
            }
            foreach (var g in s.inventory) g.equippedBy = by.TryGetValue(g.id, out var who) ? who : "";
        }

        /// <summary>The words for "worn" that bring back what everyone wears now.</summary>
        public static string[] Worn(PlayerSave s) => s.inventory.Where(g => g.Equipped && Progression.Owns(s, g.equippedBy)).SelectMany(g => new[] { g.id, g.equippedBy }).ToArray();
    }
}

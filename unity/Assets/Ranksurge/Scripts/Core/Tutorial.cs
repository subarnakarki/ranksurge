using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    /// <summary>The guided first-10-minutes steps, in order. Stored as PlayerSave.tutorialStep.</summary>
    public enum TutorialStep { Prologue = 0, PrologueBattle = 1, FirstSummon = 2, TeamUp = 3, Stage1 = 4, RankUp = 5, Hook = 6, Done = 7 }

    /// <summary>
    /// Reward pacing for the tutorial, in one place. The game reads it from the TutorialPacingAsset ScriptableObject
    /// (Resources/TutorialPacing), so the numbers can change without code. These defaults apply when the asset is missing.
    /// </summary>
    [Serializable]
    public sealed class TutorialPacing
    {
        /// <summary>When on, the tutorial's free pull has at least one card of guaranteedMinRank or better.</summary>
        public bool tutorialSummonGuaranteed = true;
        public HunterRank guaranteedMinRank = HunterRank.A;
        /// <summary>Cards in the free tutorial pull.</summary>
        public int summonPulls = 10;
        /// <summary>Levels of Kai and Sera in the prologue fight, and of the goblins they face.</summary>
        public int prologueAllyLevel = 8, prologueEnemyLevel = 5, prologueEnemies = 2;
        /// <summary>Surge Sigils and gold granted after Stage 1, enough to lift Kai from level 1 to 10 on the spot.</summary>
        public int rankUpSigils = 1, rankUpGold = 500;
        /// <summary>Crystals granted when the guide ends.</summary>
        public int completionCrystals = 0;
    }

    /// <summary>
    /// The guided first-10-minutes flow (plans/2026-12-14-first-10-minutes-tutorial.md). Every rule lives here so it can be
    /// tested: a step only advances from the step it expects, and each reward is given at most once (its bit in
    /// tutorialGranted is set in the same call), so a kill and relaunch at any point resumes without repeats.
    /// </summary>
    public static class Tutorial
    {
        [Flags]
        public enum Reward { None = 0, Summon = 1, RankUp = 2, Completion = 4, PrologueStory = 8 }

        public static TutorialStep Step(PlayerSave s) => (TutorialStep)Math.Max(0, Math.Min((int)TutorialStep.Done, s.tutorialStep));
        public static bool Active(PlayerSave s) => s != null && Step(s) < TutorialStep.Done;
        public static bool Granted(PlayerSave s, Reward r) => (s.tutorialGranted & (int)r) != 0;

        /// <summary>Moves to the step after <paramref name="from"/> if the save is still on it. False (and no change) otherwise.</summary>
        public static bool Advance(PlayerSave s, TutorialStep from)
        {
            if (Step(s) != from || from == TutorialStep.Done) return false;
            s.tutorialStep = (int)from + 1;
            return true;
        }

        /// <summary>Marks a reward given. False when it already was, so the caller gives nothing.</summary>
        static bool Take(PlayerSave s, Reward r)
        {
            if (Granted(s, r)) return false;
            s.tutorialGranted |= (int)r;
            return true;
        }

        // ---------- step 1: the prologue fight ----------

        /// <summary>Pre-built Kai and Sera (Sera's ultimate charged) against a few weak goblins at Old Market.</summary>
        public static BattleSetup PrologueSetup(TutorialPacing p, long seed)
        {
            var setup = new BattleSetup { seed = seed };
            setup.allies.Add(new UnitDef { kind = UnitKind.Hunter, id = "kai", level = p.prologueAllyLevel, skillLevels = new[] { 1, 1, 1 } });
            setup.allies.Add(new UnitDef { kind = UnitKind.Hunter, id = "sera", level = p.prologueAllyLevel, skillLevels = new[] { 1, 1, 1 }, startCharge = 100 });
            for (int i = 0; i < Math.Max(1, Math.Min(Battle.Rules.MaxEnemies, p.prologueEnemies)); i++)
                setup.enemies.Add(UnitDef.Monster("goblin", p.prologueEnemyLevel));
            return setup;
        }

        /// <summary>The prologue fight's options: allies hold at 1 HP, so it can't be lost.</summary>
        public static Battle.Options PrologueOptions() => new Battle.Options { AlliesHoldAtOne = true };

        /// <summary>
        /// The prologue fight's guided casts: Kai's skill once, then Sera's ultimate once. On each of their turns until
        /// that cast is made, Required says which skill is the only one the player can use.
        /// </summary>
        public sealed class PrologueGuide
        {
            public bool kaiSkill, seraUlt;
            public bool Done => kaiSkill && seraUlt;

            /// <summary>The one skill this ally must use now, or null for a free choice.</summary>
            public SkillSlot? Required(UnitState u)
            {
                if (u == null || u.side != Side.Ally) return null;
                if (u.defId == "kai" && !kaiSkill && Ready(u, SkillSlot.Skill)) return SkillSlot.Skill;
                if (u.defId == "sera" && !seraUlt && Ready(u, SkillSlot.Ultimate)) return SkillSlot.Ultimate;
                return null;
            }

            static bool Ready(UnitState u, SkillSlot slot) => u.skills.Any(x => x.id == slot && x.blockedBy == BlockedBy.None);

            /// <summary>Notes an action that was made.</summary>
            public void Note(UnitState actor, SkillSlot slot)
            {
                if (actor == null) return;
                if (actor.defId == "kai" && slot == SkillSlot.Skill) kaiSkill = true;
                if (actor.defId == "sera" && slot == SkillSlot.Ultimate) seraUlt = true;
            }
        }

        // ---------- step 2: the free 10-pull ----------

        /// <summary>
        /// The free tutorial pull. The first call rolls, gives the hunters and stores them in tutorialPulls; any later call
        /// (a resumed reveal) returns the same cards as already owned and gives nothing. No crystals are spent.
        /// </summary>
        public static List<RecruitResult> FreeSummon(PlayerSave s, TutorialPacing p, Rng rng)
        {
            if (!Take(s, Reward.Summon))
                return s.tutorialPulls.Select(id => new RecruitResult { hunterId = id, rank = GameData.Hunters[id].rank ?? HunterRank.D, starsAfter = s.Hunter(id)?.stars ?? 1 }).ToList();
            int pity = s.pity;
            var results = Recruit.Roll(rng, ref pity, Math.Max(1, p.summonPulls), p.tutorialSummonGuaranteed ? (HunterRank?)p.guaranteedMinRank : null);
            s.pity = pity;
            s.stats.recruits += results.Count;
            Missions.Track(s, MissionKind.Recruit, results.Count);
            Progression.AddRecruits(s, results);
            s.tutorialPulls = results.Select(r => r.hunterId).ToList();
            return results;
        }

        // ---------- step 3: one-tap team ----------

        /// <summary>The best hunter the free pull gave: highest rank, then the strongest.</summary>
        public static string BestNewHunter(PlayerSave s) =>
            s.tutorialPulls.Distinct().Where(id => s.Hunter(id) != null)
                .OrderByDescending(id => GameData.Hunters[id].rank ?? HunterRank.D).ThenByDescending(id => Progression.Power(s, id)).FirstOrDefault();

        /// <summary>
        /// "Auto-equip best": puts the best new hunter on the team (in the weakest non-Kai slot, unless already on it),
        /// fills any other empty slots with the next best hunters from the free pull (a story-start save begins with
        /// Kai and Sera only), then gives everyone on the team their best gear. Returns the best hunter placed, or null.
        /// </summary>
        public static string AutoTeam(PlayerSave s)
        {
            var best = BestNewHunter(s);
            var team = s.team.ToList();
            bool changed = false;
            if (best != null && !team.Contains(best))
            {
                int slot = team.IndexOf("");
                if (slot < 0)
                {
                    slot = Enumerable.Range(0, team.Count).Where(i => team[i] != "kai")
                        .OrderBy(i => Progression.Power(s, team[i])).DefaultIfEmpty(-1).First();
                }
                if (slot >= 0) { team[slot] = best; changed = true; }
            }
            var next = s.tutorialPulls.Distinct().Where(id => s.Hunter(id) != null && !team.Contains(id))
                .OrderByDescending(id => GameData.Hunters[id].rank ?? HunterRank.D).ThenByDescending(id => Progression.Power(s, id)).ToList();
            for (int i = 0, n = 0; i < team.Count && n < next.Count; i++)
                if (team[i] == "") { team[i] = next[n++]; changed = true; }
            if (changed) Progression.SetTeam(s, team);
            foreach (var key in s.team.Where(k => !string.IsNullOrEmpty(k))) Progression.AutoEquip(s, key);
            return best;
        }

        // ---------- step 5: Kai's level boost (saved as RankUp; his rank itself only rises when a boss falls) ----------

        /// <summary>Grants the Surge Sigils and gold for Kai's first level boost, once.</summary>
        public static bool GrantRankUp(PlayerSave s, TutorialPacing p)
        {
            if (!Take(s, Reward.RankUp)) return false;
            s.sigils += p.rankUpSigils;
            s.gold += p.rankUpGold;
            return true;
        }

        // ---------- step actions the screens call (each safe to call again after a relaunch) ----------

        /// <summary>The prologue cutscene starts (or restarts after a relaunch).</summary>
        public static void StartPrologue(PlayerSave s, long now) => Analytics.Log(s, "prologue_start", now);

        /// <summary>The prologue cutscene ended or was skipped.</summary>
        public static void FinishPrologue(PlayerSave s, long now)
        {
            Analytics.Log(s, "prologue_complete", now);
            Story.MarkSeen(s, Story.PrologueId);
            Advance(s, TutorialStep.Prologue);
        }

        /// <summary>The prologue fight was won.</summary>
        public static void WinPrologue(PlayerSave s, long now)
        {
            if (Step(s) != TutorialStep.PrologueBattle) return;
            Analytics.Log(s, "first_battle_win", now);
            Advance(s, TutorialStep.PrologueBattle);
        }

        /// <summary>The summon screen opens: rolls the free pull once (or returns the stored one).</summary>
        public static List<RecruitResult> OpenSummon(PlayerSave s, TutorialPacing p, Rng rng, long now)
        {
            var r = FreeSummon(s, p, rng);
            Analytics.Log(s, "first_summon", now);
            return r;
        }

        /// <summary>The reveal was watched (or skipped).</summary>
        public static void FinishSummon(PlayerSave s) => Advance(s, TutorialStep.FirstSummon);

        /// <summary>The "Auto-equip best" tap. Returns the hunter placed.</summary>
        public static string TeamUp(PlayerSave s, long now)
        {
            if (Step(s) != TutorialStep.TeamUp) return null;
            var best = AutoTeam(s);
            Analytics.Log(s, "team_edited", now);
            Advance(s, TutorialStep.TeamUp);
            return best;
        }

        /// <summary>Old Market 1 finished. A win moves on and grants the level boost materials, in the same call as the
        /// breach's own rewards, so the save written after it holds both or neither.</summary>
        public static void FinishStage1(PlayerSave s, TutorialPacing p, Side winner, long now)
        {
            if (Step(s) != TutorialStep.Stage1 || winner != Side.Ally) return;
            Analytics.Log(s, "stage1_clear", now);
            Advance(s, TutorialStep.Stage1);
            GrantRankUp(s, p);
        }

        /// <summary>The level-up tap: Kai takes his boost and the step moves on together. Returns the levels gained.</summary>
        public static int RankUpKai(PlayerSave s, TutorialPacing p, long now)
        {
            if (Step(s) != TutorialStep.RankUp) return 0;
            GrantRankUp(s, p); // a no-op unless an older build skipped it
            // Never a dead end: if Kai can't take the boost (an odd save), the step still moves on.
            int gained = Progression.KaiBoostBlock(s) == null ? Progression.KaiBoost(s) : 0;
            Analytics.Log(s, "first_rankup", now);
            Advance(s, TutorialStep.RankUp);
            return gained;
        }

        /// <summary>The hook was shown: the guide ends and free play begins.</summary>
        public static void FinishHook(PlayerSave s, TutorialPacing p, long now)
        {
            if (Complete(s, p)) Analytics.Log(s, "tutorial_complete", now);
        }

        // ---------- the end ----------

        /// <summary>Ends the guide from the hook step, once, and gives the completion reward if any.</summary>
        public static bool Complete(PlayerSave s, TutorialPacing p)
        {
            if (!Advance(s, TutorialStep.Hook)) return false;
            if (Take(s, Reward.Completion)) s.crystals += p.completionCrystals;
            return true;
        }
    }

    /// <summary>
    /// Named analytics events for the first session, each logged once with seconds since install. The save keeps them
    /// (so a resumed step doesn't log twice) and the game also writes each to the log (see Sink).
    /// </summary>
    public static class Analytics
    {
        /// <summary>The tutorial funnel, in the order a full run logs them.</summary>
        public static readonly string[] Funnel =
        {
            "first_boot", "prologue_start", "prologue_complete", "first_battle_win", "first_summon",
            "team_edited", "stage1_clear", "first_rankup", "tutorial_complete",
        };

        /// <summary>Called with each new event (name, seconds since install). The game points it at its log.</summary>
        public static Action<string, long> Sink;

        /// <summary>Sets the install time on first boot. True the first time.</summary>
        public static bool Boot(PlayerSave s, long now)
        {
            if (s.installedAt > 0) return false;
            s.installedAt = now;
            return true;
        }

        /// <summary>Logs an event once. False when it was already logged.</summary>
        public static bool Log(PlayerSave s, string name, long now)
        {
            if (s.analytics == null) s.analytics = new List<AnalyticsEvent>();
            if (s.analytics.Any(e => e.name == name)) return false;
            if (s.installedAt <= 0) s.installedAt = now;
            var ev = new AnalyticsEvent { name = name, seconds = Math.Max(0, now - s.installedAt) };
            s.analytics.Add(ev);
            Sink?.Invoke(ev.name, ev.seconds);
            return true;
        }

        /// <summary>The logged events as text lines, "name +Ns", in the order logged.</summary>
        public static string Report(PlayerSave s) =>
            string.Join("\n", (s.analytics ?? new List<AnalyticsEvent>()).Select(e => $"{e.name} +{e.seconds}s"));
    }
}

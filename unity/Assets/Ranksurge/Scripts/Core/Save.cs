using System;
using System.Collections.Generic;
using System.Linq;

namespace Ranksurge.Core
{
    [Serializable] public sealed class KaiProgress { public int level = 1, xp, unspentPoints; public StatPoints statPoints; public int[] skillLevels = { 1, 1, 1 }; /// <summary>"" for the base look, or a skin id (see Skins).</summary>
        public string look = "";
        public SigilCount sigils = new SigilCount();
        /// <summary>Free resets of the stat points. Every player gets one: the points were rebalanced in 2.2.</summary>
        public int statResets = 1; }
    [Serializable] public sealed class HunterProgress { public string id; public int level = 1, xp, stars = 1; public int[] skillLevels = { 1, 1, 1 }; /// <summary>"" for the base look, "awakened" at 6 stars, or a skin id (see Skins).</summary>
        public string look = "";
        public SigilCount sigils = new SigilCount(); }
    [Serializable] public sealed class EchoProgress { public string id; public int level = 1, xp; public string rank; /// <summary>Echo rank 1 to 5 and the Echo shards saved toward the next.</summary>
    public int tier = 1, shards; public int[] skillLevels = { 1, 1, 1 }; }
    [Serializable] public sealed class DailyState { public string day = ""; public int clears; public bool claimed; }
    /// <summary>Daily login rewards: the last day a reward was claimed and how many have been claimed in all.</summary>
    [Serializable] public sealed class LoginState { public string lastDay = ""; public int claimed; }
    [Serializable] public sealed class AnalyticsEvent { public string name; public long seconds; }
    [Serializable] public sealed class SaveStats { public int battles, wins, losses, bindAttempts, recruits; }

    /// <summary>
    /// Auto-salvage for new drops (see Progression.AddLoot). Every field is zero by default, which means off:
    /// nothing is salvaged until the player switches a rarity on. A drop is salvaged only when its rarity and its
    /// slot are both on. It never touches what is already in the stash, locked gear or special pieces.
    /// </summary>
    [Serializable] public sealed class AutoSalvage
    {
        /// <summary>One bit per rarity switched on: 1 Common, 2 Rare, 4 Epic, 8 Legendary.</summary>
        public int rarities;
        /// <summary>One bit per gear slot switched off, so every slot starts on. Relics are never salvaged.</summary>
        public int slotsOff;
        /// <summary>False (the default) keeps a drop that would be the best upgrade waiting for any hunter (Selling.IsBestUpgrade).</summary>
        public bool salvageUpgrades;
        /// <summary>The highest item rank taken (see ItemGrade). 0, the default and every save from before ranks, is any rank.</summary>
        public int upToRank;
        /// <summary>One bit per extra stat (SubStat order) whose best possible roll is kept.</summary>
        public int keepStats;

        public ItemGrade UpTo => upToRank <= 0 || upToRank > (int)ItemGrade.S ? ItemGrade.S : (ItemGrade)upToRank;
        public bool RarityOn(int rarity) => rarity >= 0 && rarity < 31 && (rarities & (1 << rarity)) != 0;
        public bool SlotOn(GearSlot slot) => slot != GearSlot.Relic && (slotsOff & (1 << (int)slot)) == 0;
        public bool Any => rarities != 0;
        public void SetRarity(int rarity, bool on) { if (on) rarities |= 1 << rarity; else rarities &= ~(1 << rarity); }
        public void SetSlot(GearSlot slot, bool on) { if (on) slotsOff &= ~(1 << (int)slot); else slotsOff |= 1 << (int)slot; }
    }

    /// <summary>What happened to a batch of drops on the way into the stash (see Progression.AddLoot).</summary>
    public sealed class LootResult
    {
        /// <summary>Drops that went into the stash.</summary>
        public List<GearItem> kept = new List<GearItem>();
        /// <summary>Drops auto-salvaged by the player's settings, and the gold they gave.</summary>
        public int autoSalvaged, autoGold;
        /// <summary>Drops turned into gold because the stash was full, and the gold they gave.</summary>
        public int overflow, overflowGold;
    }

    /// <summary>
    /// The player's save, ported from packages/battle/src/save.ts. Plain serializable data (JsonUtility-friendly):
    /// lists instead of dictionaries. Unit keys: "kai", a hunter id ("sera") or "echo:" + monster id.
    /// </summary>
    [Serializable]
    public sealed class PlayerSave
    {
        /// <summary>Goes up whenever a field or a piece of content is added, so an older game refuses the save instead of dropping what it doesn't know.</summary>
        public const int Version = 4;
        public int version = Version;
        public KaiProgress kai = new KaiProgress();
        public List<HunterProgress> hunters = new List<HunterProgress>();
        public List<EchoProgress> echoes = new List<EchoProgress>();
        /// <summary>Four slots, any order, at least one filled. Empty string = free slot.</summary>
        public List<string> team = new List<string>();
        /// <summary>Breaches cleared in order: 4 = Old Market done, 28 = all seven districts.</summary>
        public int cleared;
        /// <summary>Breaches cleared on Medium and Hard, and the tier picked on the map (0 Normal, 1 Medium, 2 Hard).
        /// See Difficulties.</summary>
        public int clearedMedium, clearedHard, tier;
        public int crystals, gold, pity;
        public List<GearItem> inventory = new List<GearItem>();
        public DailyState daily = new DailyState();
        public SaveStats stats = new SaveStats();
        public bool tutorialDone;
        /// <summary>First-play guide steps already shown (bit flags, see Guide).</summary>
        public int guideSeen;
        public LoginState login = new LoginState();
        public LadderState ladder = new LadderState();
        public int gearCounter;
        /// <summary>Hunters recruited since the player last opened the Hunters screen (shown with a NEW badge).</summary>
        public List<string> unseen = new List<string>();
        /// <summary>Daily missions and achievements (see Missions).</summary>
        public MissionState missions = new MissionState();
        /// <summary>Shards from duplicates of max-star hunters, spent in the Shard Shop.</summary>
        public int shards;
        /// <summary>Skill books from the Shard Shop: each pays for one skill upgrade instead of gold.</summary>
        public int skillBooks;
        /// <summary>Evolve stones from boss breaches, spent to evolve gear that grows.</summary>
        public int evolveStones;
        /// <summary>Skins bought with crystals (see Skins). Kept forever.</summary>
        public List<string> skins = new List<string>();
        /// <summary>Infusion cores, indexed by Affinity (Surge unused): Ember, Frost and Storm.</summary>
        public int[] cores = new int[4];
        /// <summary>Tutorial tips already shown (see Tips).</summary>
        public List<string> tipsSeen = new List<string>();
        /// <summary>Boss ids whose guaranteed Echo-forged piece has been paid out, so pre-update players
        /// who cleared a boss before forged gear existed still get theirs on the next win, once.</summary>
        public List<string> forgedClaimed = new List<string>();
        /// <summary>Story scenes already watched (see Story), so each plays once and can be replayed from the menu.</summary>
        public List<string> storySeen = new List<string>();
        /// <summary>Boss ids whose Echo has had its first bind try. The first try always binds (the story says it does); later tries roll.</summary>
        public List<string> bindTried = new List<string>();
        /// <summary>Revision, time, device and account, for keeping this phone and the cloud copy in step (see SaveSync).</summary>
        public SaveMeta meta = new SaveMeta();
        /// <summary>Auto-salvage settings for new drops. Off by default.</summary>
        public AutoSalvage autoSalvage = new AutoSalvage();
        /// <summary>Energy for replays (see Energy). All zero until first counted, which fills the meter.</summary>
        public EnergyState energy = new EnergyState();
        /// <summary>The 30-day monthly pass (see MonthlyPass). Switched off until Google Play payments exist.</summary>
        public PassState pass = new PassState();
        /// <summary>Hunters away on expeditions (see Expeditions).</summary>
        public ExpeditionState expeditions = new ExpeditionState();
        /// <summary>The guided first-10-minutes step (see Tutorial). New saves start at 0; saves from before version 2 are Done.</summary>
        public int tutorialStep;
        /// <summary>Tutorial rewards already given (bits of Tutorial.Reward), so a resumed step never gives one twice.</summary>
        public int tutorialGranted;
        /// <summary>The hunters the tutorial's free 10-pull gave, in order, so a resumed reveal shows the same cards.</summary>
        public List<string> tutorialPulls = new List<string>();
        /// <summary>Unix seconds of the first boot, for analytics' time since install. 0 until set.</summary>
        public long installedAt;
        /// <summary>Analytics events already logged once (see Analytics), with seconds since install.</summary>
        public List<AnalyticsEvent> analytics = new List<AnalyticsEvent>();
        /// <summary>Surge Sigils to place on hunters (see Sigils). The tutorial spends the first on Kai's level boost.</summary>
        public int sigils;
        /// <summary>Sigil refunds used so far (Sigils.FreeRefunds in all).</summary>
        public int sigilRefunds;
        /// <summary>S-rank tickets: each recruits one random S-rank hunter (Progression.UseSTicket).</summary>
        public int sTickets;
        /// <summary>Content this version doesn't know, kept until one does (see SaveParking).</summary>
        public ParkedContent parked = new ParkedContent();

        public HunterProgress Hunter(string id) => hunters.FirstOrDefault(h => h.id == id);
        public EchoProgress EchoOf(string id) => echoes.FirstOrDefault(h => h.id == id);
    }

    public sealed class BreachOutcome
    {
        public bool won, firstClear;
        public int crystals, gold, xp, kaiLevelsGained, statPointsGained, dailyQuestCrystals;
        public List<GearItem> loot = new List<GearItem>();
        public string rankBefore, rankAfter;
        public List<string> leveledUp = new List<string>();
        public int districtCleared = -1;
        /// <summary>Hunters who joined the team with this win (Narae and Gunho after the Goblin Warlord, in a story-start save).</summary>
        public List<string> joined = new List<string>();
        /// <summary>Monster id whose echo the player may now try to bind, or null.</summary>
        public string echoOffer;
        /// <summary>Echo shards this win gave a bound Echo, and which one.</summary>
        public int echoShards;
        /// <summary>Evolve stones from a boss win, and weapons that just became ready to evolve.</summary>
        public int stones;
        /// <summary>Surge Sigils from this win: 1 for a boss first clear on Medium or Hard, else 0.</summary>
        public int sigils;
        public List<GearItem> readyToEvolve = new List<GearItem>();
        /// <summary>Infusion cores this win dropped, indexed by Affinity.</summary>
        public int[] cores = new int[4];
        /// <summary>A duo half that dropped from this boss win, or null.</summary>
        public GearItem duo;
        /// <summary>The boss's Echo-forged piece, if it dropped.</summary>
        public GearItem forged;
        public string echoShardsFor;
        /// <summary>Drops auto-salvaged, and drops turned into gold because the stash was full (gold already paid).</summary>
        public int autoSalvaged, autoGold, overflow, overflowGold;
        /// <summary>Energy this fight took: a replay's cost on a win, 1 on a loss, nothing for a first clear.</summary>
        public int energySpent;
        /// <summary>The story tier this fight was on.</summary>
        public Difficulty tier;
        /// <summary>True when this win opened the next story tier (see tierOpened).</summary>
        public bool tierUnlocked;
        public Difficulty tierOpened;
    }

    /// <summary>What a chain of repeat runs on a cleared breach came to, added up.</summary>
    public sealed class RepeatOutcome
    {
        public int runs, wins;
        public int crystals, gold, xp, kaiLevelsGained, statPointsGained, dailyQuestCrystals, stones, echoShards;
        public int[] cores = new int[4];
        public List<GearItem> loot = new List<GearItem>();
        public List<string> leveledUp = new List<string>();
        public string echoShardsFor;
        /// <summary>What everyone did in each run, for the battle report.</summary>
        public List<FightTotals> fights = new List<FightTotals>();
        /// <summary>True when a loss ended the chain before every run was played.</summary>
        public bool stoppedByLoss;
        /// <summary>Drops auto-salvaged, and drops turned into gold because the stash was full (gold already paid).</summary>
        public int autoSalvaged, autoGold, overflow, overflowGold;
        public int energySpent;
    }

    /// <summary>Everything that changes the save between battles. Each action validates first, then mutates.</summary>
    public static class Progression
    {
        public const int TeamSize = 4;
        public const int MaxSkillLevel = 5;
        public const int SkillLevelReq = 5;
        /// <summary>The vertical slice starts the player with these three hunters.</summary>
        public static readonly string[] StarterHunters = { "sera", "mina", "doha" };
        /// <summary>A new game (the story start) begins with Sera only. Narae and Gunho join when the Goblin Warlord falls,
        /// where the Old Market ending introduces them (plans/2026-12-21-story-fixes.md, pick 1).</summary>
        public static readonly string[] StoryStarters = { "sera" };
        public static readonly string[] JoinAfterOldMarket = { "mina", "doha" };

        /// <summary>A fresh save. <paramref name="storyStart"/>: the game's new-player start (Sera only); otherwise the
        /// three-hunter vertical slice the rules tests use.</summary>
        public static PlayerSave NewSave(int crystals = 1000, bool storyStart = false)
        {
            var s = new PlayerSave { crystals = crystals };
            var starters = storyStart ? StoryStarters : StarterHunters;
            foreach (var id in starters) s.hunters.Add(new HunterProgress { id = id });
            s.team = new List<string> { "kai" };
            s.team.AddRange(starters.Take(TeamSize - 1));
            while (s.team.Count < TeamSize) s.team.Add("");
            s.inventory.Add(new GearItem { id = "starter-blade", slot = GearSlot.Weapon, rarity = 0, itemLevel = 1, name = "Worn Chain Blade", equippedBy = "kai" });
            return s;
        }

        // ---------- reading ----------

        public static bool Owns(PlayerSave s, string key) =>
            key == "kai" || (key.StartsWith("echo:") ? s.EchoOf(key.Substring(5)) != null : s.Hunter(key) != null);

        public static List<string> RosterKeys(PlayerSave s)
        {
            var keys = new List<string> { "kai" };
            keys.AddRange(s.hunters.Select(h => h.id));
            keys.AddRange(s.echoes.Select(e => "echo:" + e.id));
            return keys;
        }

        public static int LevelOf(PlayerSave s, string key) => key == "kai" ? s.kai.level : key.StartsWith("echo:") ? Echo(s, key).level : Hunter(s, key).level;
        public static int[] SkillLevelsOf(PlayerSave s, string key) => key == "kai" ? s.kai.skillLevels : key.StartsWith("echo:") ? Echo(s, key).skillLevels : Hunter(s, key).skillLevels;
        public static int StarsOf(PlayerSave s, string key) => key == "kai" || key.StartsWith("echo:") ? 1 : Hunter(s, key).stars;

        static HunterProgress Hunter(PlayerSave s, string key) => s.Hunter(key) ?? throw new RulesException("Not owned: " + key);
        static EchoProgress Echo(PlayerSave s, string key) => s.EchoOf(key.Substring(5)) ?? throw new RulesException("Not owned: " + key);

        /// <summary>A unit's own stats with its Surge Sigils, before gear.</summary>
        public static StatBlock BaseStats(PlayerSave s, string key) => BaseStats(s, key, LevelOf(s, key));

        /// <summary>The same at another level, for the training preview.</summary>
        public static StatBlock BaseStats(PlayerSave s, string key, int level) => Sigils.Apply(s, key, OwnStats(s, key, level));

        /// <summary>Stats from level, stars, rank and stat points alone: what the battle works out by itself.</summary>
        internal static StatBlock OwnStats(PlayerSave s, string key, int level)
        {
            if (key == "kai") return GameData.HunterStats("kai", level, 1, s.kai.statPoints);
            if (key.StartsWith("echo:")) { var ep = Echo(s, key); return GameData.MonsterStats(ep.id, level, echo: true, echoTier: ep.tier); }
            return GameData.HunterStats(key, level, Hunter(s, key).stars);
        }

        public static IEnumerable<GearItem> GearOf(PlayerSave s, string key) => s.inventory.Where(g => g.equippedBy == key);

        public static StatBlock TotalStats(PlayerSave s, string key) { var b = BaseStats(s, key); return b + Gear.GearBonus(b, GearOf(s, key)); }

        /// <summary>Battle definition for an owned unit, with gear applied.</summary>
        public static UnitDef UnitDefOf(PlayerSave s, string key)
        {
            var def = BareDefOf(s, key);
            var worn = GearOf(s, key).ToList();
            def.relic = Relics.SkillFor(worn.FirstOrDefault(g => g.slot == GearSlot.Relic));
            def.setEffects = GearSets.Effects(worn);
            def.perks = worn.Select(g => EchoForge.ActivePerk(s, g)).Where(p => p != ForgePerk.None).Distinct().ToList();
            def.infusion = worn.FirstOrDefault(g => Infusion.CanInfuse(g))?.infusion ?? Affinity.Surge;
            def.duos = Resonance.Tags(worn);
            return def;
        }

        static UnitDef BareDefOf(PlayerSave s, string key)
        {
            // Sigils and gear both come on top of the stats the battle works out by itself.
            var bonus = TotalStats(s, key) - OwnStats(s, key, LevelOf(s, key));
            if (key == "kai")
            {
                var kai = new UnitDef { kind = UnitKind.Hunter, id = "kai", level = s.kai.level, statPoints = s.kai.statPoints, skillLevels = (int[])s.kai.skillLevels.Clone(), bonus = bonus };
                KaiKit.Apply(kai, KaiKit.BossesBeaten(s));
                return kai;
            }
            if (key.StartsWith("echo:")) { var e = Echo(s, key); return new UnitDef { kind = UnitKind.Echo, id = e.id, level = e.level, stars = EchoRank.Clamp(e.tier), skillLevels = (int[])e.skillLevels.Clone(), bonus = bonus }; }
            var h = Hunter(s, key);
            return new UnitDef { kind = UnitKind.Hunter, id = key, level = h.level, stars = h.stars, skillLevels = (int[])h.skillLevels.Clone(), bonus = bonus };
        }

        /// <summary>Power of one unit (prototype formula).</summary>
        public static int Power(PlayerSave s, string key)
        {
            var b = BaseStats(s, key);
            var g = Gear.GearBonus(b, GearOf(s, key));
            return JsMath.RoundInt(JsMath.Round(b.hp + g.hp) / 10 + JsMath.Round(b.atk + g.atk) * 2 + JsMath.Round(b.def + g.def));
        }

        public static int TeamPower(PlayerSave s) => s.team.Where(k => !string.IsNullOrEmpty(k)).Sum(k => Power(s, k));

        static int Index(int district, int breach) => district * GameData.BreachesPerDistrict + breach;

        public static bool IsBreachOpen(PlayerSave s, int district, int breach, Difficulty tier = Difficulty.Normal) =>
            breach >= 0 && breach < GameData.BreachesPerDistrict && district >= 0 && district < GameData.Districts.Length
            && Difficulties.Unlocked(s, tier) && Index(district, breach) <= Difficulties.Cleared(s, tier);

        public static bool IsBreachCleared(PlayerSave s, int district, int breach, Difficulty tier = Difficulty.Normal) =>
            Index(district, breach) < Difficulties.Cleared(s, tier);

        // ---------- breach flow ----------

        public static BattleSetup TeamSetup(PlayerSave s, int district, int breach, long seed, IEnumerable<OathId> oaths = null,
            Difficulty tier = Difficulty.Normal)
        {
            if (!IsBreachOpen(s, district, breach, tier)) throw new RulesException($"Breach {district}:{breach} is locked on {Difficulties.Name(tier)}");
            return new BattleSetup
            {
                seed = seed,
                allies = s.team.Where(k => !string.IsNullOrEmpty(k)).Select(k => UnitDefOf(s, k)).ToList(),
                enemies = Breach.Enemies(district, breach, tier),
                oaths = (oaths ?? Enumerable.Empty<OathId>()).ToList(),
            };
        }

        /// <summary>Applies a finished battle. On a loss only counters change. today drives the daily quest (null skips it).</summary>
        /// <remarks>A replay of a cleared breach takes its energy cost on a win and 1 on a loss; the screen checks the
        /// player has enough before the fight starts (see Energy). now is Unix seconds; 0 reads the clock.</remarks>
        public static BreachOutcome FinishBreach(PlayerSave s, int district, int breach, Side winner, Rng rng, string today = null, long now = 0,
            Difficulty tier = Difficulty.Normal)
        {
            if (!IsBreachOpen(s, district, breach, tier)) throw new RulesException($"Breach {district}:{breach} is locked on {Difficulties.Name(tier)}");
            if (now == 0) now = Energy.Now();
            var o = new BreachOutcome { rankBefore = GameData.KaiRank(s.cleared), tier = tier };
            o.rankAfter = o.rankBefore;
            int replayCost = Energy.CostFor(s, district, breach, tier);
            s.stats.battles++;
            if (winner != Side.Ally) { s.stats.losses++; o.energySpent = Energy.Spend(s, Math.Min(replayCost, Energy.LossCost), now); return o; }
            o.energySpent = Energy.Spend(s, replayCost, now);

            s.stats.wins++;
            // Gold, XP, gear and gear growth use the tier's level; first-clear crystals pay on Normal only.
            int idx = Index(district, breach), L = Difficulties.RewardLevel(district, breach, tier);
            bool firstClear = idx == Difficulties.Cleared(s, tier);
            var rw = Breach.Rewards(L, firstClear, tier == Difficulty.Normal);
            s.crystals += rw.crystals;
            int tierBonus = 0;
            s.gold += rw.gold;

            int kl = s.kai.level, kx = s.kai.xp;
            int gained = Breach.GainXp(ref kl, ref kx, rw.xp);
            s.kai.level = kl; s.kai.xp = kx;
            s.kai.unspentPoints += gained * GameData.StatPointsPerLevel;

            foreach (var key in s.team)
            {
                if (string.IsNullOrEmpty(key) || key == "kai") continue;
                if (key.StartsWith("echo:"))
                {
                    var e = Echo(s, key); int l = e.level, x = e.xp;
                    if (Breach.GainXp(ref l, ref x, rw.xp, Math.Max(e.level, EchoRank.LevelCap(e.tier))) > 0) o.leveledUp.Add(key);
                    e.level = l; e.xp = x;
                }
                else
                {
                    var h = Hunter(s, key); int l = h.level, x = h.xp;
                    if (Breach.GainXp(ref l, ref x, rw.xp, Breach.HunterLevelCap) > 0) o.leveledUp.Add(key);
                    h.level = l; h.xp = x;
                }
            }

            var d = GameData.Districts[district];
            var enemies = Breach.Enemies(district, breach, tier).Select(e => e.kind == UnitKind.Monster && e.boss);
            var loot = Gear.RollLoot(rng, L, enemies, d.bossName, district);
            bool isBoss = breach == GameData.BreachesPerDistrict - 1;
            // The boss's Echo-forged piece: guaranteed until it has been paid out once (first win, or the
            // next win for players who cleared the boss before forged gear existed), then a replay chance.
            // Owning one already (e.g. from the replay chance) also counts as paid out.
            if (isBoss && EchoForge.Of(d.bossMonsterId) != null)
            {
                s.forgedClaimed = s.forgedClaimed ?? new List<string>();
                bool guaranteed = !s.forgedClaimed.Contains(d.bossMonsterId)
                    && !s.inventory.Any(g => g.forged == d.bossMonsterId);
                if (guaranteed || rng.Next() < EchoForge.ReplayChance)
                {
                    var forged = EchoForge.Roll(rng, d.bossMonsterId, L, district);
                    loot.Insert(0, forged);
                    o.forged = forged;
                    if (!s.forgedClaimed.Contains(d.bossMonsterId)) s.forgedClaimed.Add(d.bossMonsterId);
                }
            }
            if (isBoss && rng.Next() < Resonance.DropChance)
            {
                o.duo = Resonance.Roll(rng, s, L, district);
                loot.Add(o.duo);
            }
            var added = AddLoot(s, loot);
            loot = added.kept;
            o.autoSalvaged = added.autoSalvaged; o.autoGold = added.autoGold;
            o.overflow = added.overflow; o.overflowGold = added.overflowGold;
            o.readyToEvolve = GearGrowth.AddXp(s, s.team, L);
            o.cores = Infusion.Roll(rng, isBoss);
            Infusion.Add(s, o.cores);
            if (isBoss)
            {
                o.stones = GearGrowth.StonesPerBossWin + (firstClear ? 1 : 0);
                s.evolveStones += o.stones;
                // Surge Sigils: the tiers' own reward, one for each boss's first clear on Medium or Hard, 14 in
                // all. They go on hunters (see Sigils).
                if (firstClear && tier != Difficulty.Normal) { o.sigils = 1; s.sigils += 1; }
            }

            if (firstClear)
            {
                Difficulties.SetCleared(s, tier, idx + 1);
                if (idx + 1 == Difficulties.Total)
                {
                    // Sealing the last breach of a tier for the first time opens the next tier.
                    if (tier < Difficulty.Hard)
                    {
                        o.tierUnlocked = true;
                        o.tierOpened = tier + 1;
                    }
                    // Sealing Medium or Hard pays the one-time tier bonus (per-stage first-clear
                    // crystals are Normal-only, so this is the tiers' only crystal payout).
                    if (tier != Difficulty.Normal)
                    {
                        tierBonus = Difficulties.TierCompletionCrystals;
                        s.crystals += tierBonus;
                    }
                }
            }

            if (today != null)
            {
                if (CalendarDay.IsNew(s.daily.day, today)) s.daily = new DailyState { day = today };
                s.daily.clears++;
                if (s.daily.clears >= Breach.DailyQuestBreaches && !s.daily.claimed)
                {
                    s.daily.claimed = true;
                    s.crystals += Breach.DailyQuestCrystals;
                    o.dailyQuestCrystals = Breach.DailyQuestCrystals;
                }
            }

            Missions.Track(s, MissionKind.Win, 1, today);
            if (isBoss) Missions.Track(s, MissionKind.BossWin, 1, today);

            o.won = true; o.firstClear = firstClear; o.crystals = rw.crystals + tierBonus; o.gold = rw.gold; o.xp = rw.xp; o.loot = loot;
            o.kaiLevelsGained = gained; o.statPointsGained = gained * GameData.StatPointsPerLevel; o.rankAfter = GameData.KaiRank(s.cleared);
            // The district ending scene belongs to the Normal story.
            o.districtCleared = isBoss && firstClear && tier == Difficulty.Normal ? district : -1;
            o.echoOffer = isBoss && s.EchoOf(d.bossMonsterId) == null ? d.bossMonsterId : null;
            if (isBoss && district == 0) o.joined = JoinTeam(s, JoinAfterOldMarket);
            if (isBoss && s.EchoOf(d.bossMonsterId) is EchoProgress bound && bound.tier < EchoRank.MaxTier)
            {
                // Beating a boss again feeds its bound Echo's rank.
                bound.shards += EchoRank.ShardsPerBossWin;
                o.echoShards = EchoRank.ShardsPerBossWin;
                o.echoShardsFor = d.bossMonsterId;
            }
            return o;
        }

        /// <summary>Adds the hunters not yet owned to the roster and to any empty team slots. Returns the ones added.</summary>
        public static List<string> JoinTeam(PlayerSave s, IEnumerable<string> ids)
        {
            var added = new List<string>();
            foreach (var id in ids)
            {
                if (s.Hunter(id) != null || !GameData.Hunters.ContainsKey(id)) continue;
                s.hunters.Add(new HunterProgress { id = id });
                added.Add(id);
                int slot = s.team.IndexOf("");
                if (slot >= 0) s.team[slot] = id;
            }
            return added;
        }

        public static readonly int[] RepeatCounts = { 3, 5, 10 };

        /// <summary>The most runs one repeat can chain: 10, or 20 with the monthly pass.</summary>
        public static int MaxRepeat(PlayerSave s, long now = 0) => MonthlyPass.Active(s, now == 0 ? Energy.Now() : now) ? MonthlyPass.RepeatMax : 10;

        /// <summary>Repeat buttons to show: ×3, ×5, ×10, and ×20 with the monthly pass.</summary>
        public static int[] RepeatChoices(PlayerSave s, long now = 0) => MaxRepeat(s, now) > 10 ? new[] { 3, 5, 10, MonthlyPass.RepeatMax } : RepeatCounts;

        /// <summary>How many runs of this breach the player's energy pays for now.</summary>
        public static int RunsAffordable(PlayerSave s, int district, int breach, long now, Difficulty tier = Difficulty.Normal)
        {
            int cost = Energy.CostFor(s, district, breach, tier);
            return cost <= 0 ? MaxRepeat(s, now) : Math.Min(MaxRepeat(s, now), Energy.Amount(s, now) / cost);
        }

        /// <summary>
        /// Fights a cleared breach several times on Auto, one after another, and pays out each win as usual. Stops at
        /// the first loss. Returns the total, for one combined loot screen.
        /// </summary>
        public static RepeatOutcome RepeatBreach(PlayerSave s, int district, int breach, int times, long seed,
            IEnumerable<OathId> oaths = null, string today = null, long now = 0, Difficulty tier = Difficulty.Normal)
        {
            if (!IsBreachCleared(s, district, breach, tier)) throw new RulesException("Clear this breach first to repeat it");
            if (now == 0) now = Energy.Now();
            int max = MaxRepeat(s, now);
            if (times < 1 || times > max) throw new RulesException($"Repeat 1 to {max} times");
            int need = Energy.Cost(district, breach) * times, have = Energy.Amount(s, now);
            if (have < need) throw new RulesException($"Not enough energy: {times} runs need {need}, you have {have}");
            var oathList = (oaths ?? Enumerable.Empty<OathId>()).ToList();
            var rng = new Rng(seed);
            var r = new RepeatOutcome();
            for (int i = 0; i < times; i++)
            {
                var result = Battle.Run(TeamSetup(s, district, breach, seed + 7919L * (i + 1), oathList, tier));
                var o = FinishBreach(s, district, breach, result.winner, rng, today, now, tier);
                r.runs++;
                r.fights.Add(FightTotals.Of(result));
                r.energySpent += o.energySpent;
                if (!o.won) { r.stoppedByLoss = i < times - 1; break; }
                r.wins++;
                r.crystals += o.crystals; r.gold += o.gold; r.xp += o.xp;
                r.kaiLevelsGained += o.kaiLevelsGained; r.statPointsGained += o.statPointsGained;
                r.dailyQuestCrystals += o.dailyQuestCrystals; r.stones += o.stones;
                for (int k = 0; k < r.cores.Length && k < o.cores.Length; k++) r.cores[k] += o.cores[k];
                r.loot.AddRange(o.loot);
                r.autoSalvaged += o.autoSalvaged; r.autoGold += o.autoGold;
                r.overflow += o.overflow; r.overflowGold += o.overflowGold;
                foreach (var key in o.leveledUp) if (!r.leveledUp.Contains(key)) r.leveledUp.Add(key);
                if (o.echoShards > 0) { r.echoShards += o.echoShards; r.echoShardsFor = o.echoShardsFor; }
            }
            return r;
        }

        /// <summary>Tries to bind a district boss's echo after clearing its boss breach. The first try for a boss always
        /// binds, so the story's ending stays true; later tries succeed 70% of the time.</summary>
        public static bool BindEcho(PlayerSave s, int district, Rng rng)
        {
            if (district < 0 || district >= GameData.Districts.Length) throw new RulesException("Unknown district: " + district);
            var d = GameData.Districts[district];
            if (s.cleared < Index(district, GameData.BreachesPerDistrict - 1) + 1) throw new RulesException(d.bossName + " has not been defeated");
            if (s.EchoOf(d.bossMonsterId) != null) throw new RulesException(d.bossName + "'s echo is already bound");
            s.stats.bindAttempts++;
            if (s.bindTried == null) s.bindTried = new List<string>();
            bool first = !s.bindTried.Contains(d.bossMonsterId);
            if (first) s.bindTried.Add(d.bossMonsterId);
            bool bound = first || rng.Next() < Breach.EchoBindChance;
            if (bound) s.echoes.Add(new EchoProgress { id = d.bossMonsterId, level = GameData.BreachLevel(district, GameData.BreachesPerDistrict - 1), rank = d.rank });
            return bound;
        }

        /// <summary>True when the next bind try for this boss is its first, which always binds.</summary>
        public static bool FirstBindTry(PlayerSave s, string bossMonsterId) => s.bindTried == null || !s.bindTried.Contains(bossMonsterId);

        /// <summary>Binds the Echo of every beaten boss that never had its first try (the game was closed on the result screen).
        /// The first try always works, as the story says. Returns the districts bound just now.</summary>
        public static List<int> BindMissed(PlayerSave s, Rng rng)
        {
            var bound = new List<int>();
            for (int d = 0; d < GameData.Districts.Length; d++)
            {
                var boss = GameData.Districts[d].bossMonsterId;
                if (s.cleared < Index(d, GameData.BreachesPerDistrict - 1) + 1 || s.EchoOf(boss) != null || !FirstBindTry(s, boss)) continue;
                if (BindEcho(s, d, rng)) bound.Add(d);
            }
            return bound;
        }

        // ---------- progression actions ----------

        public static void SetTeam(PlayerSave s, IList<string> team)
        {
            if (team.Count != TeamSize) throw new RulesException("Team needs 4 slots");
            var used = team.Where(k => !string.IsNullOrEmpty(k)).ToList();
            if (used.Count == 0) throw new RulesException("The team needs at least one hunter");
            if (used.Distinct().Count() != used.Count) throw new RulesException("A unit can only be in one slot");
            foreach (var k in used) if (!Owns(s, k)) throw new RulesException("Not owned: " + k);
            foreach (var k in used) if (!s.team.Contains(k) && Expeditions.Away(s, k)) throw new RulesException(GameData.UnitName(k) + " is away on a trip");
            s.team = team.Select(k => k ?? "").ToList();
        }

        public static void SpendStatPoint(PlayerSave s, string stat, int count = 1)
        {
            if (count < 1) throw new RulesException("Count must be a positive whole number");
            if (s.kai.unspentPoints < count) throw new RulesException("Not enough stat points");
            var p = s.kai.statPoints;
            if (stat == "str") p.str += count; else if (stat == "vit") p.vit += count; else if (stat == "agi") p.agi += count;
            else throw new RulesException("Unknown stat: " + stat);
            s.kai.statPoints = p;
            s.kai.unspentPoints -= count;
        }

        /// <summary>Gives back every spent stat point, once for free. Returns how many.</summary>
        public static int ResetStatPoints(PlayerSave s)
        {
            var p = s.kai.statPoints;
            int n = p.str + p.vit + p.agi;
            if (s.kai.statResets <= 0) throw new RulesException("The free reset is used");
            if (n == 0) throw new RulesException("No points to take back");
            s.kai.statResets--;
            s.kai.statPoints = new StatPoints();
            s.kai.unspentPoints += n;
            return n;
        }

        public static int TrainCost(PlayerSave s, string key)
        {
            if (key == "kai") throw new RulesException("Kai levels up only by fighting");
            return Training.CostAt(LevelOf(s, key));
        }

        /// <summary>The highest level training can reach: an Echo's rank sets its cap.</summary>
        public static int LevelCapOf(PlayerSave s, string key) =>
            key.StartsWith("echo:") ? EchoRank.LevelCap(Echo(s, key).tier) : Breach.HunterLevelCap;

        public static void Train(PlayerSave s, string key)
        {
            int cost = TrainCost(s, key);
            if (LevelOf(s, key) >= LevelCapOf(s, key)) throw new RulesException(key.StartsWith("echo:") ? "Rank up the Echo to raise its level cap" : "Already at the level cap");
            if (s.gold < cost) throw new RulesException("Not enough gold");
            s.gold -= cost;
            // Banked XP carries over the purchased level — zeroing it silently deleted XP the unit
            // had already earned toward that level (2026-12-15 review). The next GainXp settles it.
            if (key.StartsWith("echo:")) { var e = Echo(s, key); e.level++; }
            else { var h = Hunter(s, key); h.level++; }
            Missions.Track(s, MissionKind.Train);
        }

        public static int SkillUpgradeCost(PlayerSave s, string key, SkillSlot slot)
        {
            int lv = SkillLevelsOf(s, key)[(int)slot];
            return JsMath.RoundInt(250 * lv * lv * (slot == SkillSlot.Ultimate ? 1.5 : 1));
        }

        /// <summary>Why a skill can't be upgraded now, or null if it can.</summary>
        public static string SkillUpgradeBlock(PlayerSave s, string key, SkillSlot slot, bool useBook = false)
        {
            int lv = SkillLevelsOf(s, key)[(int)slot];
            if (lv >= MaxSkillLevel) return "Max level";
            if (LevelOf(s, key) < lv * SkillLevelReq) return $"Needs Lv {lv * SkillLevelReq}";
            if (useBook) return s.skillBooks > 0 ? null : "No skill books";
            if (s.gold < SkillUpgradeCost(s, key, slot)) return "Not enough gold";
            return null;
        }

        /// <summary>Raises a skill one level, paid in gold, or with a skill book when useBook is set.</summary>
        public static void UpgradeSkill(PlayerSave s, string key, SkillSlot slot, bool useBook = false)
        {
            var why = SkillUpgradeBlock(s, key, slot, useBook);
            if (why != null) throw new RulesException(why);
            if (useBook) s.skillBooks--;
            else s.gold -= SkillUpgradeCost(s, key, slot);
            SkillLevelsOf(s, key)[(int)slot]++;
            Missions.Track(s, MissionKind.Train);
        }

        static GearItem Item(PlayerSave s, string itemId) => s.inventory.FirstOrDefault(g => g.id == itemId) ?? throw new RulesException("No item " + itemId);

        /// <summary>Equips an item (replacing what that unit wore in the slot), or unequips it with null.</summary>
        public static void Equip(PlayerSave s, string itemId, string key)
        {
            var it = Item(s, itemId);
            if (!string.IsNullOrEmpty(key) && !Owns(s, key)) throw new RulesException("Not owned: " + key);
            if (!string.IsNullOrEmpty(key)) foreach (var g in s.inventory) if (g.equippedBy == key && g.slot == it.slot) g.equippedBy = "";
            it.equippedBy = key ?? "";
        }

        /// <summary>
        /// Moves a piece from whoever wears it to another hunter. With <paramref name="swap"/> the first hunter gets what the
        /// second wore in that slot; without it their slot is left empty and the second hunter's old piece goes to the stash.
        /// </summary>
        public static void MoveGear(PlayerSave s, string itemId, string to, bool swap)
        {
            var it = Item(s, itemId);
            string from = it.equippedBy;
            if (string.IsNullOrEmpty(to) || from == to) throw new RulesException("Pick another hunter");
            var old = GearOf(s, to).FirstOrDefault(g => g.slot == it.slot);
            Equip(s, itemId, to);
            if (swap && old != null && !string.IsNullOrEmpty(from)) old.equippedBy = from;
        }

        /// <summary>The gear auto-equip can choose from for a unit: everything in the stash plus what it wears.</summary>
        public static List<GearItem> AutoEquipPool(PlayerSave s, string key) =>
            s.inventory.Where(g => !g.Equipped || g.equippedBy == key).ToList();

        /// <summary>What auto-equip would put on this hunter.</summary>
        public static List<GearItem> BestGear(PlayerSave s, string key) => Gear.BestGear(AutoEquipPool(s, key), GearWorth.For(s, key));

        public static void AutoEquip(PlayerSave s, string key)
        {
            if (!Owns(s, key)) throw new RulesException("Not owned: " + key);
            AutoEquip(s, key, BestGear(s, key));
        }

        /// <summary>Puts on a set already worked out (the preview's), so the search isn't run twice.</summary>
        public static void AutoEquip(PlayerSave s, string key, List<GearItem> pick)
        {
            if (!Owns(s, key)) throw new RulesException("Not owned: " + key);
            var best = new HashSet<string>(pick.Select(g => g.id));
            foreach (var g in s.inventory)
            {
                if (best.Contains(g.id)) g.equippedBy = key;
                else if (g.equippedBy == key) g.equippedBy = "";
            }
        }

        /// <summary>
        /// Puts the best free gear on everyone in the team, in team order, never taking a piece from anybody who wears it.
        /// What one takes off can suit another, so it goes round until nothing changes. Returns how many hunters got something new.
        /// </summary>
        public static int DressTeam(PlayerSave s)
        {
            var dressed = new HashSet<string>();
            for (int round = 0; round < 3; round++)
            {
                bool any = false;
                foreach (var key in s.team.Where(k => !string.IsNullOrEmpty(k)))
                {
                    var best = BestGear(s, key);
                    if (best.All(g => g.equippedBy == key)) continue;
                    AutoEquip(s, key, best);
                    dressed.Add(key); any = true;
                }
                if (!any) break;
            }
            return dressed.Count;
        }

        /// <summary>Whether <see cref="DressTeam"/> would change anything.</summary>
        public static bool TeamHasBetterGear(PlayerSave s) => s.team.Any(k => !string.IsNullOrEmpty(k) && BestGear(s, k).Any(g => g.equippedBy != k));

        public static void Enhance(PlayerSave s, string itemId)
        {
            var it = Item(s, itemId);
            if (it.enhance >= Gear.MaxEnhance) throw new RulesException("Item is at max enhance");
            int cost = Gear.EnhanceCost(it);
            if (s.gold < cost) throw new RulesException("Not enough gold");
            s.gold -= cost;
            it.enhance++;
            Missions.Track(s, MissionKind.Enhance);
        }

        public static void Salvage(PlayerSave s, string itemId)
        {
            var it = Item(s, itemId);
            if (it.Equipped) throw new RulesException("Take it off first");
            if (it.locked) throw new RulesException("It is kept safe. Turn that off first");
            s.gold += Gear.SalvageValue(it);
            s.inventory.Remove(it);
        }

        // ---------- stash limit and auto-salvage ----------

        /// <summary>Most pieces the stash holds. Worn gear doesn't count. The count turns amber at StashWarnAt.</summary>
        public const int StashLimit = 600, StashWarnAt = 540;

        /// <summary>Pieces in the stash, not counting worn gear.</summary>
        public static int StashCount(PlayerSave s) => s.inventory.Count(g => !g.Equipped);

        /// <summary>Free spaces left in the stash (0 when full or over the limit).</summary>
        public static int StashFree(PlayerSave s) => Math.Max(0, StashLimit - StashCount(s));

        /// <summary>
        /// Relics, Echo-forged gear, duo halves, and evolved or infused gear. They are always kept: never bulk
        /// salvaged, never auto-salvaged, and kept even when the stash is full.
        /// </summary>
        public static bool IsSpecial(GearItem g) =>
            g.slot == GearSlot.Relic || !string.IsNullOrEmpty(g.relic) || !string.IsNullOrEmpty(g.forged)
            || !string.IsNullOrEmpty(g.duo) || g.stage > 0 || g.infusion != Affinity.Surge;

        /// <summary>Whether the player's auto-salvage settings would break down this new drop.</summary>
        public static bool WouldAutoSalvage(PlayerSave s, GearItem g)
        {
            var a = s.autoSalvage;
            if (a == null || !a.Any || g.locked || IsSpecial(g)) return false;
            if (!a.RarityOn(g.rarity) || !a.SlotOn(g.slot)) return false;
            if (ItemRank.ForSelling(g) > a.UpTo || Selling.KeepsRoll(a.keepStats, g)) return false;
            return a.salvageUpgrades || !Selling.IsBestUpgrade(s, g);
        }

        /// <summary>
        /// The one way new gear enters the stash. In order: special pieces are always kept; a drop the auto-salvage
        /// settings match becomes gold; otherwise it is kept while there's room; once the stash is full it becomes
        /// gold at its salvage value. Gold is paid into the save. Nothing already in the stash is touched.
        /// </summary>
        public static LootResult AddLoot(PlayerSave s, IEnumerable<GearItem> items)
        {
            var r = new LootResult();
            int free = StashFree(s);
            foreach (var g in items)
            {
                if (g == null) continue;
                if (IsSpecial(g)) { s.inventory.Add(g); r.kept.Add(g); free--; continue; }
                if (WouldAutoSalvage(s, g))
                {
                    int v = Gear.SalvageValue(g);
                    s.gold += v; r.autoSalvaged++; r.autoGold += v;
                    continue;
                }
                if (free > 0) { s.inventory.Add(g); r.kept.Add(g); free--; continue; }
                int gold = Gear.SalvageValue(g);
                s.gold += gold; r.overflow++; r.overflowGold += gold;
            }
            return r;
        }

        /// <summary>The most gear one win of this breach can drop, for the repeat-run space check.</summary>
        public static int MaxDropsPerRun(int district, int breach)
        {
            int n = Breach.Enemies(district, breach).Sum(e => e.kind == UnitKind.Monster && e.boss ? Gear.BossDrops + 1 : 1);
            if (breach == GameData.BreachesPerDistrict - 1) n += 2; // Echo-forged piece and duo half
            return n;
        }

        /// <summary>Locks or unlocks a piece of gear. Returns the new state.</summary>
        public static bool ToggleLock(PlayerSave s, string itemId)
        {
            var it = Item(s, itemId);
            it.locked = !it.locked;
            return it.locked;
        }

        /// <summary>
        /// Gear that bulk salvage would break down: in the stash (not worn), not locked, and at or below the rarity
        /// given (0 Common to 3 Legendary). Special pieces (Relics, Echo-forged gear, duo halves, evolved or infused
        /// gear) are never included, so only plain extras go; they can still be salvaged one at a time.
        /// </summary>
        public static List<GearItem> BulkSalvageList(PlayerSave s, int maxRarity, GearSlot? slot = null) =>
            s.inventory.Where(g => !g.Equipped && !g.locked && g.rarity <= maxRarity && (slot == null || g.slot == slot)
                && !IsSpecial(g)).ToList();

        /// <summary>Breaks down everything BulkSalvageList returns. Returns (pieces, gold).</summary>
        public static (int count, int gold) BulkSalvage(PlayerSave s, int maxRarity, GearSlot? slot = null)
        {
            var list = BulkSalvageList(s, maxRarity, slot);
            int gold = list.Sum(Gear.SalvageValue);
            foreach (var it in list) s.inventory.Remove(it);
            s.gold += gold;
            return (list.Count, gold);
        }

        /// <summary>
        /// Spends crystals on recruits. New hunters join the roster; duplicates add a star (up to 6, which
        /// awakens the hunter), then turn into shards for the Shard Shop. Unity-side addition: the TypeScript slice had no recruit in the save.
        /// </summary>
        public static List<RecruitResult> Recruit(PlayerSave s, int count, Rng rng)
        {
            int cost = count == 10 ? Core.Recruit.CostTen : Core.Recruit.CostSingle * count;
            if (count < 1) throw new RulesException("Count must be at least 1");
            if (s.crystals < cost) throw new RulesException("Not enough crystals");
            s.crystals -= cost;
            Missions.Track(s, MissionKind.Recruit, count);
            int pity = s.pity;
            var results = Core.Recruit.Roll(rng, ref pity, count);
            s.pity = pity;
            s.stats.recruits += count;
            AddRecruits(s, results);
            return results;
        }

        /// <summary>Gives the hunters a recruit rolled: new ones join the roster (and an empty team slot), copies add stars or shards.
        /// Fills each result's isNew, starsAfter, shards and awakened.</summary>
        public static void AddRecruits(PlayerSave s, List<RecruitResult> results)
        {
            for (int i = 0; i < results.Count; i++)
            {
                var r = results[i];
                var h = s.Hunter(r.hunterId);
                if (h == null)
                {
                    h = new HunterProgress { id = r.hunterId };
                    s.hunters.Add(h);
                    r.isNew = true;
                    if (s.unseen == null) s.unseen = new List<string>();
                    if (!s.unseen.Contains(r.hunterId)) s.unseen.Add(r.hunterId);
                    // Fill an empty team slot with the newcomer.
                    int free = s.team.IndexOf("");
                    if (free >= 0) s.team[free] = r.hunterId;
                }
                else
                {
                    var gain = Ascension.AddCopy(s, h);
                    r.shards = gain.shards; r.awakened = gain.awakened;
                }
                r.starsAfter = h.stars;
                results[i] = r;
            }
        }

        /// <summary>Spends one S-rank ticket on one random S-rank hunter from the summon pool. Pity is untouched.</summary>
        public static RecruitResult UseSTicket(PlayerSave s, Rng rng)
        {
            if (s.sTickets < 1) throw new RulesException("No S-rank tickets");
            s.sTickets--;
            var pool = Core.Recruit.Pool[HunterRank.S];
            var list = new List<RecruitResult> { new RecruitResult { hunterId = pool[rng.Int(pool.Length)], rank = HunterRank.S } };
            Missions.Track(s, MissionKind.Recruit, 1);
            s.stats.recruits += 1;
            AddRecruits(s, list);
            return list[0];
        }

        // ---------- Kai's level boost (the tutorial's Surge Sigil) ----------

        /// <summary>The levels a boost lifts Kai to, in order. His rank is separate: only bosses raise it (GameData.KaiRank).</summary>
        public static readonly int[] KaiBoostLevels = { 1, 10, 20, 30, 40, 50 };

        /// <summary>The level Kai's next boost reaches, or 0 past the last one.</summary>
        public static int KaiNextBoostLevel(PlayerSave s)
        {
            foreach (int level in KaiBoostLevels) if (level > s.kai.level) return level;
            return 0;
        }

        /// <summary>Surge Sigils and gold for Kai's next level boost (the first costs the least).</summary>
        public static (int sigils, int gold) KaiBoostCost(PlayerSave s)
        {
            int step = Array.FindLastIndex(KaiBoostLevels, level => level <= s.kai.level) + 1;
            return (step, 500 * step * step);
        }

        /// <summary>Why Kai can't take a level boost now, or null if he can.</summary>
        public static string KaiBoostBlock(PlayerSave s)
        {
            if (KaiNextBoostLevel(s) == 0) return "Kai has no level boosts left";
            var c = KaiBoostCost(s);
            if (s.sigils < c.sigils) return "Not enough Surge Sigils";
            if (s.gold < c.gold) return "Not enough gold";
            return null;
        }

        /// <summary>Spends sigils and gold to lift Kai to his next boost level, with the stat points those levels give.
        /// Returns the levels gained.</summary>
        public static int KaiBoost(PlayerSave s)
        {
            var why = KaiBoostBlock(s);
            if (why != null) throw new RulesException(why);
            var c = KaiBoostCost(s);
            int target = KaiNextBoostLevel(s), gained = target - s.kai.level;
            s.sigils -= c.sigils;
            s.gold -= c.gold;
            s.kai.level = target;
            s.kai.xp = 0;
            s.kai.unspentPoints += gained * GameData.StatPointsPerLevel;
            return gained;
        }

        /// <summary>
        /// Brings a save written by an older build up to date and fixes what can be fixed safely (missing lists,
        /// a team that no longer fits the rules, units the game no longer has), so an update keeps the
        /// player's progress instead of starting over. A save from a newer build is left alone (Validate rejects it).
        /// Add a step here whenever PlayerSave.Version goes up.
        /// </summary>
        public static void Migrate(PlayerSave s)
        {
            if (s == null || s.version > PlayerSave.Version) return;
            if (s.version < 1) s.version = 1;
            // Version 2 adds the guided tutorial. Players with a save from before it skip the tutorial.
            if (s.version == 1) { s.tutorialStep = (int)TutorialStep.Done; s.version = 2; }
            s.version = PlayerSave.Version;
            SaveParking.Sort(s);
            s.tutorialStep = Math.Max(0, Math.Min((int)TutorialStep.Done, s.tutorialStep));
            s.tutorialPulls = (s.tutorialPulls ?? new List<string>()).Where(id => GameData.Hunters.ContainsKey(id ?? "")).ToList();
            s.analytics = (s.analytics ?? new List<AnalyticsEvent>()).Where(e => e != null && !string.IsNullOrEmpty(e.name)).GroupBy(e => e.name).Select(g => g.First()).ToList();
            if (s.sigils < 0) s.sigils = 0;
            if (s.kai.statResets < 0) s.kai.statResets = 0;
            Sigils.Migrate(s);
            if (s.sTickets < 0) s.sTickets = 0;

            s.kai = s.kai ?? new KaiProgress();
            s.login = s.login ?? new LoginState();
            s.ladder = s.ladder ?? new LadderState();
            s.meta = s.meta ?? new SaveMeta();
            s.autoSalvage = s.autoSalvage ?? new AutoSalvage();
            s.energy = s.energy ?? new EnergyState();
            Energy.Migrate(s);
            Expeditions.Migrate(s);
            s.pass = s.pass ?? new PassState();
            if (s.pass.lastClaimDay == null) s.pass.lastClaimDay = "";
            s.autoSalvage.rarities &= 0xF;
            s.autoSalvage.slotsOff &= 0x7F;
            if (s.autoSalvage.upToRank < 0 || s.autoSalvage.upToRank > (int)ItemGrade.S) s.autoSalvage.upToRank = 0;
            s.autoSalvage.keepStats &= 0x1F;
            s.storySeen = (s.storySeen ?? new List<string>()).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
            s.bindTried = (s.bindTried ?? new List<string>()).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
            s.cores = Infusion.Normalize(s.cores);
            s.tipsSeen = (s.tipsSeen ?? new List<string>()).Where(x => Tips.Get(x) != null).Distinct().ToList();
            s.forgedClaimed = (s.forgedClaimed ?? new List<string>()).Where(x => EchoForge.Of(x) != null).Distinct().ToList();
            if (s.meta.deviceId == null) s.meta.deviceId = "";
            if (s.meta.playerId == null) s.meta.playerId = "";
            if (s.meta.revision < 0) s.meta.revision = 0;
            if (s.meta.uploadId == null) s.meta.uploadId = "";
            if (s.meta.syncedPrint == null) s.meta.syncedPrint = "";
            s.meta.sent = (s.meta.sent ?? new List<SentUpload>()).Where(u => u != null && !string.IsNullOrEmpty(u.id)).ToList();
            s.meta.past = (s.meta.past ?? new List<PastUpload>()).Where(u => u != null && !string.IsNullOrEmpty(u.id)).ToList();
            if (s.login.lastDay == null) s.login.lastDay = "";
            if (s.login.claimed < 0) s.login.claimed = 0;
            if (s.kai.level < 1) s.kai.level = 1;
            if (s.kai.skillLevels == null || s.kai.skillLevels.Length != 3) s.kai.skillLevels = new[] { 1, 1, 1 };
            s.hunters = (s.hunters ?? new List<HunterProgress>()).Where(h => h != null && h.id != "kai" && GameData.Hunters.ContainsKey(h.id ?? "")).GroupBy(h => h.id).Select(g => g.First()).ToList();
            s.echoes = (s.echoes ?? new List<EchoProgress>()).Where(e => e != null && GameData.Monsters.ContainsKey(e.id ?? "")).GroupBy(e => e.id).Select(g => g.First()).ToList();
            foreach (var e in s.echoes) EchoRank.Migrate(e);
            foreach (var g in s.inventory)
            {
                if (g.slot == GearSlot.Relic && Relics.Get(g.relic) == null) g.relic = Relics.All[0].id;
                if (!Infusion.CanInfuse(g) || (int)g.infusion < 0 || (int)g.infusion > 3) g.infusion = Affinity.Surge;
                if (Resonance.Get(g.duo) == null || g.duoHalf < 0 || g.duoHalf > 1 || Resonance.HalfSlots[g.duoHalf] != g.slot) { g.duo = null; g.duoHalf = 0; }
                // Items from before sets: Rare and better get a set fixed by their id.
                if (GearSets.Carries(g.slot, g.rarity) && GearSets.Get(g.set) == null) g.set = GearSets.ForOldItem(g);
            }
            foreach (var g in s.inventory)
                if (EchoForge.Of(g.forged) != null && !s.forgedClaimed.Contains(g.forged)) s.forgedClaimed.Add(g.forged);
            foreach (var h in s.hunters) if (h.skillLevels == null || h.skillLevels.Length != 3) h.skillLevels = new[] { 1, 1, 1 };
            foreach (var h in s.hunters)
            {
                h.stars = Math.Max(1, Math.Min(Ascension.MaxStars, h.stars));
            }
            Skins.Migrate(s);
            if (s.shards < 0) s.shards = 0;
            if (s.skillBooks < 0) s.skillBooks = 0;
            foreach (var e in s.echoes) if (e.skillLevels == null || e.skillLevels.Length != 3) e.skillLevels = new[] { 1, 1, 1 };
            s.daily = s.daily ?? new DailyState();
            s.stats = s.stats ?? new SaveStats();
            s.unseen = (s.unseen ?? new List<string>()).Where(k => s.Hunter(k) != null).Distinct().ToList();
            s.cleared = Math.Max(0, s.cleared); Difficulties.Sanitize(s); s.crystals = Math.Max(0, s.crystals); s.gold = Math.Max(0, s.gold); s.pity = Math.Max(0, s.pity);

            // Team: four slots, owned units only, no repeats, never empty.
            var team = (s.team ?? new List<string>()).Select(k => k ?? "").Take(TeamSize).ToList();
            while (team.Count < TeamSize) team.Add("");
            var seen = new HashSet<string>();
            for (int i = 0; i < team.Count; i++)
                if (team[i] != "" && (!Owns(s, team[i]) || !seen.Add(team[i]))) team[i] = "";
            if (team.All(k => k == "")) team[0] = "kai";
            s.team = team;
            SaveParking.FreeGear(s);
        }

        /// <summary>Validates a loaded save; throws on anything it can't trust so the client can start fresh.</summary>
        public static void Validate(PlayerSave s)
        {
            if (s == null) throw new RulesException("Save is empty");
            if (s.version != PlayerSave.Version) throw new RulesException("Unsupported save version: " + s.version);
            if (s.kai == null || s.kai.level < 1) throw new RulesException("Bad kai");
            if (s.cleared < 0 || s.crystals < 0 || s.gold < 0 || s.pity < 0) throw new RulesException("Bad counters");
            if (s.team == null || s.team.Count != TeamSize || s.team.All(string.IsNullOrEmpty)) throw new RulesException("Bad team");
            foreach (var h in s.hunters) if (!GameData.Hunters.ContainsKey(h.id) || h.id == "kai") throw new RulesException("Unknown hunter in save: " + h.id);
            foreach (var e in s.echoes) if (!GameData.Monsters.ContainsKey(e.id)) throw new RulesException("Unknown echo in save: " + e.id);
            foreach (var k in s.team) if (!string.IsNullOrEmpty(k) && !Owns(s, k)) throw new RulesException("Team has a unit the save doesn't own: " + k);
        }
    }
}

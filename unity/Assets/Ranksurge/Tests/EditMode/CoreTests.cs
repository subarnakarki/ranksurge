using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    public class RngTests
    {
        [Test]
        public void MatchesTheTypeScriptSequence()
        {
            var r = new Rng(12345);
            Assert.AreEqual("0.97972827", JsMath.Fixed(r.Next(), 8).ToString("0.00000000", System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual("0.30675226", JsMath.Fixed(r.Next(), 8).ToString("0.00000000", System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual("0.48420542", JsMath.Fixed(r.Next(), 8).ToString("0.00000000", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    public class ContentTests
    {
        static readonly Regex[] Banned =
        {
            new Regex(@"\bgates?\b", RegexOptions.IgnoreCase), new Regex("dungeon break", RegexOptions.IgnoreCase),
            new Regex(@"\barise\b", RegexOptions.IgnoreCase), new Regex("shadow monarch", RegexOptions.IgnoreCase),
            new Regex(@"\bshadow\b", RegexOptions.IgnoreCase), new Regex(@"\bmonarch\b", RegexOptions.IgnoreCase),
        };

        [Test]
        public void NamesAvoidBorrowedTerms()
        {
            var names = GameData.Hunters.Values.SelectMany(h => new[] { h.name, h.title ?? "" }.Concat(h.skills.Select(s => s.name)))
                .Concat(GameData.Monsters.Values.SelectMany(m => new[] { m.name }.Concat(m.skills.Select(s => s.name))))
                .Concat(GameData.Districts.SelectMany(d => new[] { d.name, d.bossName }));
            foreach (var n in names) foreach (var re in Banned) Assert.IsFalse(re.IsMatch(n), n);
        }

        [Test]
        public void OldMarketHasFourBreachesEndingInTheWarlord()
        {
            CollectionAssert.AreEqual(new[] { 2, 3, 3, 3 }, Enumerable.Range(0, 4).Select(b => Breach.Enemies(0, b).Count).ToArray());
            var boss = Breach.Enemies(0, 3)[1];
            Assert.IsTrue(boss.boss);
            Assert.AreEqual("Goblin Warlord", boss.nameOverride);
        }

        [Test]
        public void HollowSunIsTheSeventhDistrictWithItsOwnBoss()
        {
            Assert.AreEqual(7, GameData.Districts.Length);
            var d = GameData.Districts[6];
            Assert.AreEqual("Hollow Sun", d.name);
            Assert.AreEqual(25, GameData.BreachLevel(6, 0));
            Assert.AreEqual(28, GameData.BreachLevel(6, 3));
            foreach (var b in Enumerable.Range(0, 4))
                foreach (var e in Breach.Enemies(6, b))
                    // Enemies come from the district's own pool, which now includes its locals (orrery, Ch7 batch).
                    Assert.IsTrue(e.id == d.bossMonsterId || d.pool.Contains(e.id), e.id);
            var boss = Breach.Enemies(6, 3)[1];
            Assert.IsTrue(boss.boss);
            Assert.AreEqual("Eclipse Wyrm", boss.nameOverride);
            Assert.AreNotEqual(Affinity.Surge, GameData.TypeOf("wraith"));
            Assert.AreNotEqual(Affinity.Surge, GameData.TypeOf("drake"));
            Assert.IsTrue(Missions.Achievements.Any(a => a.title == "Put out the Hollow Sun"));
        }

        [Test]
        public void EveryHunterHasThreeSkillsAndAnEffect()
        {
            foreach (var h in GameData.Hunters.Values)
            {
                Assert.AreEqual(3, h.skills.Length, h.id);
                foreach (var s in h.skills) Assert.IsFalse(string.IsNullOrEmpty(s.fx), h.id + " " + s.name);
            }
        }
    }

    public class BattleTests
    {
        internal static BattleSetup Slice(long seed) => new BattleSetup
        {
            seed = seed,
            allies = { UnitDef.Hunter("kai", 6), UnitDef.Hunter("sera", 6), UnitDef.Hunter("mina", 6), UnitDef.Hunter("doha", 6) },
            enemies = Breach.Enemies(0, 3),
        };

        [Test]
        public void SameSeedSameBattle()
        {
            var a = Battle.Run(Slice(77));
            var b = Battle.Run(Slice(77));
            CollectionAssert.AreEqual(a.events.Select(e => e.ToString()).ToArray(), b.events.Select(e => e.ToString()).ToArray());
        }

        [Test]
        public void EveryBattleEnds()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var r = Battle.Run(Slice(seed));
                Assert.AreEqual(EventType.End, r.events.Last().type);
                Assert.Less(r.turns, 400);
            }
        }

        [Test]
        public void StatusEffectsShowUpAndCanBeTurnedOff()
        {
            var on = Enumerable.Range(1, 30).SelectMany(s => Battle.Run(Slice(s)).events).ToList();
            Assert.IsTrue(on.Any(e => e.type == EventType.StatusAdded));
            var off = Enumerable.Range(1, 30).SelectMany(s => Battle.Run(Slice(s), new Battle.Options { StatusEffects = false }).events).ToList();
            Assert.IsFalse(off.Any(e => e.type == EventType.StatusAdded || e.type == EventType.Stunned || e.type == EventType.StatusTick));
        }

        [Test]
        public void ManualChoicesAreRespected()
        {
            var b = new Battle(Slice(5));
            string id;
            while ((id = b.NextActor()) != null)
            {
                var u = b.GetUnit(id);
                if (u.side == Side.Ally && u.skills[(int)SkillSlot.Skill].blockedBy == BlockedBy.None)
                {
                    var ev = b.Act(new BattleAction(id, SkillSlot.Skill));
                    Assert.IsTrue(ev.Any(e => e.type == EventType.Skill && e.skill == SkillSlot.Skill));
                    return;
                }
                b.Act(b.AutoAction(id));
            }
            Assert.Fail("No ally skill was ever ready");
        }

        [Test]
        public void AutoHuntersHitTheFocusUntilItFalls()
        {
            var b = new Battle(Slice(9));
            var enemies = b.Units.Where(u => u.side == Side.Enemy).Select(u => u.id).ToList();
            string mark = enemies.Last();
            b.Focus = mark;
            Assert.AreEqual(mark, b.Focus);
            int hits = 0;
            string id;
            while ((id = b.NextActor()) != null)
            {
                bool ally = b.GetUnit(id).side == Side.Ally;
                bool marked = b.Focus != null;
                var ev = b.Act(b.AutoAction(id));
                if (!ally || !marked) continue;
                foreach (var e in ev.Where(e => e.type == EventType.Skill && e.kind == SkillKind.Single && e.unitId == id))
                {
                    CollectionAssert.AreEqual(new[] { mark }, e.targetIds);
                    hits++;
                }
                if (b.GetUnit(mark).hp <= 0) Assert.IsNull(b.Focus);
            }
            Assert.Greater(hits, 0);
            Assert.IsNull(b.Focus);
        }

        [Test]
        public void OnlyAnEnemyCanBeTheFocus()
        {
            var b = new Battle(Slice(9));
            Assert.Throws<RulesException>(() => b.Focus = b.Units.First(u => u.side == Side.Ally).id);
            b.Focus = b.Units.First(u => u.side == Side.Enemy).id;
            b.Focus = null;
            Assert.IsNull(b.Focus);
        }
    }

    public class SaveCodeTests
    {
        const string Json = "{\"cleared\":12,\"crystals\":4500,\"name\":\"Kai \u00e9\"}";

        [Test]
        public void CodeRoundTrips()
        {
            var code = SaveCode.Encode(Json);
            StringAssert.StartsWith("RS1-", code);
            Assert.AreEqual(Json, SaveCode.Decode(code));
            Assert.IsTrue(SaveCode.LooksLikeCode(code));
        }

        [Test]
        public void SpacesAndLineBreaksFromPastingAreIgnored()
        {
            var code = SaveCode.Encode(Json);
            var messy = "  " + code.Substring(0, 10) + "\n" + code.Substring(10, 5) + " \r\n" + code.Substring(15) + "\n";
            Assert.AreEqual(Json, SaveCode.Decode(messy));
        }

        [Test]
        public void CutShortOrForeignTextIsRefused()
        {
            var code = SaveCode.Encode(Json);
            Assert.Throws<RulesException>(() => SaveCode.Decode(code.Substring(0, code.Length - 6)));
            Assert.Throws<RulesException>(() => SaveCode.Decode("hello"));
            Assert.Throws<RulesException>(() => SaveCode.Decode(""));
            Assert.IsFalse(SaveCode.LooksLikeCode("hello"));
        }

        [Test]
        public void PlainCodesStillRead()
        {
            var plain = "RS0-" + System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Json));
            Assert.AreEqual(Json, SaveCode.Decode(plain));
        }
    }

    /// <summary>Skins as they work when switched on (Features.Skins is off for the MVP).</summary>
    public class SkinTests
    {
        bool _was;
        [SetUp] public void On() { _was = Features.Skins; Features.Skins = true; }
        [TearDown] public void Restore() => Features.Skins = _was;

        [Test]
        public void BuyingASkinSpendsCrystalsOnceAndLetsItBeWorn()
        {
            var s = Progression.NewSave(crystals: 1000);
            var k = Skins.Get("kai.lantern");
            Assert.IsNotNull(k);
            Assert.Throws<RulesException>(() => Skins.Wear(s, "kai", k.id), "Can't wear a skin before buying it");
            Skins.Buy(s, k.id);
            Assert.AreEqual(1000 - k.price, s.crystals);
            Assert.IsTrue(Skins.Owns(s, k.id));
            Assert.Throws<RulesException>(() => Skins.Buy(s, k.id), "A skin is bought once");
            Assert.AreEqual(1000 - k.price, s.crystals);
            Skins.Wear(s, "kai", k.id);
            Assert.AreEqual(k.id, Skins.LookOf(s, "kai"));
            Skins.Wear(s, "kai", "");
            Assert.AreEqual("", s.kai.look);
            Assert.Throws<RulesException>(() => Skins.Wear(s, "kai", Ascension.AwakenedLook), "Kai has no awakened look");
        }

        [Test]
        public void SkinsNeedCrystalsAndTheRightHunter()
        {
            var s = Progression.NewSave(crystals: 10);
            Assert.Throws<RulesException>(() => Skins.Buy(s, "kai.lantern"));
            Assert.AreEqual(10, s.crystals);
            Assert.IsEmpty(s.skins);
            s.crystals = 5000;
            Skins.Buy(s, "kai.lantern");
            var h = s.hunters.First();
            Assert.Throws<RulesException>(() => Ascension.SetLook(s, h.id, "kai.lantern"), "Kai's skin doesn't fit another hunter");
            Assert.Throws<RulesException>(() => Skins.Buy(s, "no.such-skin"));
        }

        [Test]
        public void MigrateDropsUnknownSkinsAndLooksThatCantBeWorn()
        {
            var s = Progression.NewSave();
            s.skins = null;
            s.kai.look = "kai.lantern";
            Progression.Migrate(s);
            Assert.IsNotNull(s.skins);
            Assert.AreEqual("", s.kai.look, "A skin that isn't owned comes off");
            s.skins = new List<string> { "kai.lantern", "kai.lantern", "gone.skin" };
            s.kai.look = "kai.lantern";
            Progression.Migrate(s);
            Assert.AreEqual(new[] { "kai.lantern" }, s.skins.ToArray());
            Assert.AreEqual("kai.lantern", s.kai.look);
            Progression.Validate(s);
        }
    }

    /// <summary>Skins switched off, as in the MVP (plans/2026-12-15-skins-off-for-mvp.md).</summary>
    public class SkinsOffTests
    {
        bool _was;
        [SetUp] public void Off() { _was = Features.Skins; Features.Skins = false; }
        [TearDown] public void Restore() => Features.Skins = _was;

        [Test]
        public void SkinsAreOffByDefault()
        {
            Features.Skins = _was;
            Assert.IsFalse(Features.Skins, "Skins stay off for the MVP");
            Assert.IsFalse(Skins.Enabled);
        }

        [Test]
        public void NoSkinIsOfferedBoughtOrWorn()
        {
            var s = Progression.NewSave(crystals: 5000);
            Assert.IsEmpty(Skins.For("kai").ToList());
            var e = Assert.Throws<RulesException>(() => Skins.Buy(s, "kai.lantern"));
            StringAssert.Contains("aren't available", e.Message);
            Assert.AreEqual(5000, s.crystals, "Nothing is spent");
            Assert.IsEmpty(s.skins);
            s.skins.Add("kai.lantern");
            Assert.Throws<RulesException>(() => Skins.Wear(s, "kai", "kai.lantern"), "An owned skin can't be put on either");
            Assert.AreEqual("", s.kai.look);
            Skins.Wear(s, "kai", "");
        }

        [Test]
        public void AWornSkinReadsAsTheBaseLookAndIsKept()
        {
            var s = Progression.NewSave();
            s.skins = new List<string> { "kai.lantern" };
            s.kai.look = "kai.lantern";
            Assert.AreEqual("", Skins.LookOf(s, "kai"), "Nothing renders the skin while skins are off");
            Progression.Migrate(s);
            Assert.AreEqual(new[] { "kai.lantern" }, s.skins.ToArray(), "Bought skins stay on the save");
            Assert.AreEqual("kai.lantern", s.kai.look, "The worn skin is kept for when skins come back");
            Progression.Validate(s);
            Features.Skins = true;
            Assert.AreEqual("kai.lantern", Skins.LookOf(s, "kai"), "Turning skins on brings it back");
        }

        [Test]
        public void MigrateStillDropsSkinsThatArentOwned()
        {
            var s = Progression.NewSave();
            s.kai.look = "kai.lantern";
            Progression.Migrate(s);
            Assert.AreEqual("", s.kai.look);
        }

        [Test]
        public void TheAwakenedLookStillWorks()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First();
            h.stars = Ascension.MaxStars;
            Ascension.SetLook(s, h.id, Ascension.AwakenedLook);
            Assert.AreEqual(Ascension.AwakenedLook, Skins.LookOf(s, h.id));
            Ascension.SetLook(s, h.id, "");
            Assert.AreEqual("", h.look);
        }
    }


    public class NudgeTests
    {
        [Test]
        public void WhatNextFollowsWhatIsWaiting()
        {
            var s = Progression.NewSave();
            s.gold = 0;
            s.unseen.Clear();
            Assert.AreEqual(Nudges.Where.Daily, Nudges.WhatNext(s, 2, true).where);
            Assert.AreEqual(Nudges.Where.Missions, Nudges.WhatNext(s, 2, false).where);
            StringAssert.Contains("2 mission", Nudges.WhatNext(s, 2, false).text);
            s.kai.unspentPoints = 3;
            StringAssert.Contains("3 stat points", Nudges.WhatNext(s, 0, false).text);
            s.kai.unspentPoints = 0;
            Assert.AreEqual(Nudges.Where.Map, Nudges.WhatNext(s, 0, false).where);
            StringAssert.Contains("1-1", Nudges.WhatNext(s, 0, false).text);
            Assert.AreEqual(0, Nudges.Barracks(s));
        }

        [Test]
        public void GoldForTrainingLightsTheBarracks()
        {
            var s = Progression.NewSave();
            s.unseen.Clear();
            s.gold = 0;
            Assert.IsEmpty(Nudges.Trainable(s));
            s.gold = 1000000;
            Assert.IsNotEmpty(Nudges.Trainable(s));
            Assert.IsFalse(Nudges.Trainable(s).Contains("kai"));
            Assert.AreEqual(Nudges.Trainable(s).Count, Nudges.Barracks(s));
            var next = Nudges.WhatNext(s, 0, false);
            Assert.AreEqual(Nudges.Where.Barracks, next.where);
            StringAssert.StartsWith("Train ", next.text);
        }
    }

    public class ProgressionTests
    {
        static GearItem Plain(string id, int rarity) =>
            new GearItem { id = id, slot = Gear.Slots[0], rarity = rarity, itemLevel = 10, name = id };

        [Test]
        public void LockedGearCantBeSalvaged()
        {
            var s = Progression.NewSave();
            s.inventory.Add(Plain("g1", 0));
            Assert.IsTrue(Progression.ToggleLock(s, "g1"));
            Assert.Throws<RulesException>(() => Progression.Salvage(s, "g1"));
            Assert.IsFalse(Progression.ToggleLock(s, "g1"));
            Progression.Salvage(s, "g1");
            Assert.IsFalse(s.inventory.Any(g => g.id == "g1"));
        }

        [Test]
        public void BulkSalvageSkipsLockedWornSpecialAndHigherRarity()
        {
            var s = Progression.NewSave();
            s.inventory.Clear();
            s.inventory.Add(Plain("common", 0));
            s.inventory.Add(Plain("rare", 1));
            s.inventory.Add(Plain("epic", 2));
            var locked = Plain("locked", 0); locked.locked = true; s.inventory.Add(locked);
            var worn = Plain("worn", 0); worn.equippedBy = "kai"; s.inventory.Add(worn);
            var relic = Plain("relic", 0); relic.relic = "x"; s.inventory.Add(relic);
            var evolved = Plain("evolved", 0); evolved.stage = 1; s.inventory.Add(evolved);

            CollectionAssert.AreEquivalent(new[] { "common", "rare" }, Progression.BulkSalvageList(s, 1).Select(g => g.id));
            int gold = s.gold;
            int expect = Gear.SalvageValue(s.inventory[0]) + Gear.SalvageValue(s.inventory[1]);
            var (count, got) = Progression.BulkSalvage(s, 1);
            Assert.AreEqual(2, count);
            Assert.AreEqual(expect, got);
            Assert.AreEqual(gold + expect, s.gold);
            CollectionAssert.AreEquivalent(new[] { "epic", "locked", "worn", "relic", "evolved" }, s.inventory.Select(g => g.id));
        }

        [Test]
        public void NewSaveIsValid()
        {
            var s = Progression.NewSave();
            Progression.Validate(s);
            CollectionAssert.AreEqual(new[] { "kai", "sera", "mina", "doha" }, s.team);
            Assert.AreEqual(1000, s.crystals);
        }

        [Test]
        public void StarterTeamCanClearOldMarketWithStatusEffects()
        {
            var s = Progression.NewSave();
            var rng = new Rng(3);
            for (int step = 0; step < 40 && s.cleared < 4; step++)
            {
                int idx = s.cleared;
                var setup = Progression.TeamSetup(s, 0, idx, 100 + step);
                var r = Battle.Run(setup);
                Progression.FinishBreach(s, 0, idx, r.winner, rng);
                foreach (var k in s.team.ToList()) if (k != "") Progression.AutoEquip(s, k);
                while (s.kai.unspentPoints > 0) Progression.SpendStatPoint(s, "str");
            }
            Assert.AreEqual(4, s.cleared, "Old Market should be clearable with the starter team");
        }

        [Test]
        public void RepeatRunsAddUpAndNeedAClearedBreach()
        {
            var s = Progression.NewSave();
            Assert.Throws<RulesException>(() => Progression.RepeatBreach(s, 0, 0, 3, 1));
            s.cleared = 1;
            int gold = s.gold, items = s.inventory.Count, battles = s.stats.battles;
            var r = Progression.RepeatBreach(s, 0, 0, 5, 42);
            Assert.AreEqual(5, r.runs, "the starter team should win the first breach every time");
            Assert.AreEqual(5, r.wins);
            Assert.IsFalse(r.stoppedByLoss);
            Assert.AreEqual(gold + r.gold, s.gold);
            Assert.AreEqual(items + r.loot.Count, s.inventory.Count);
            Assert.AreEqual(battles + 5, s.stats.battles);
            Assert.AreEqual(1, s.cleared, "replays don't count as new clears");
            Assert.Throws<RulesException>(() => Progression.RepeatBreach(s, 0, 0, 11, 1));
        }

        [Test]
        public void RecruitAddsHuntersAndKeepsPity()
        {
            var s = Progression.NewSave(crystals: 100000);
            var rng = new Rng(11);
            int sSeen = 0;
            for (int i = 0; i < 10; i++)
            {
                var res = Progression.Recruit(s, 10, rng);
                Assert.AreEqual(10, res.Count);
                sSeen += res.Count(r => r.rank == HunterRank.S);
            }
            Assert.GreaterOrEqual(sSeen, 2, "100 recruits must give at least two S-Rank results");
            Assert.Less(s.pity, Recruit.SRankGuarantee);
            Progression.Validate(s);
            Assert.AreEqual(100, s.stats.recruits);
            Assert.GreaterOrEqual(s.crystals, 100000 - 10 * Recruit.CostTen);
        }

        [Test]
        public void LoginRewardsOncePerDayAndLoop()
        {
            var s = Progression.NewSave(crystals: 0);
            Assert.IsTrue(LoginRewards.CanClaim(s, "2026-12-11"));
            var r = LoginRewards.Claim(s, "2026-12-11");
            Assert.AreEqual(LoginRewards.Cycle[0].crystals, s.crystals);
            Assert.IsFalse(LoginRewards.CanClaim(s, "2026-12-11"));
            Assert.Throws<RulesException>(() => LoginRewards.Claim(s, "2026-12-11"));
            // A missed day doesn't reset the calendar.
            LoginRewards.Claim(s, "2026-12-14");
            Assert.AreEqual(2, s.login.claimed);
            Assert.AreEqual(2, LoginRewards.NextDay(s));
            for (int d = 0; d < LoginRewards.Days - 2; d++) LoginRewards.Claim(s, "2027-01-0" + (d + 1));
            Assert.AreEqual(0, LoginRewards.NextDay(s), "After day 7 the calendar starts again");
            int total = LoginRewards.Cycle.Sum(c => c.crystals);
            Assert.AreEqual(total, s.crystals);
            Progression.Validate(s);
        }

        [Test]
        public void NewHuntersAreRecruitableAndTyped()
        {
            foreach (var pool in Recruit.Pool.Values)
                foreach (var id in pool)
                {
                    Assert.IsTrue(GameData.Hunters.ContainsKey(id), id);
                    Assert.AreEqual(GameData.Hunters[id].rank, Recruit.Pool.First(p => p.Value.Contains(id)).Key, id);
                    Assert.IsTrue(GameData.AffinityOf.ContainsKey(id), id + " needs a type");
                }
        }

        [Test]
        public void TeamRules()
        {
            var s = Progression.NewSave();
            Assert.Throws<RulesException>(() => Progression.SetTeam(s, new[] { "", "", "", "" }));
            Progression.SetTeam(s, new[] { "sera", "", "mina", "" }); // Kai can sit out
            Assert.AreEqual("sera", s.team[0]);
            Progression.Validate(s);
            Assert.Throws<RulesException>(() => Progression.SetTeam(s, new[] { "kai", "sera", "sera", "" }));
            Assert.Throws<RulesException>(() => Progression.SetTeam(s, new[] { "kai", "yuna", "", "" }));
            Progression.SetTeam(s, new[] { "kai", "mina", "", "" });
            Assert.AreEqual("mina", s.team[1]);
        }
    
        [Test]
        public void MigrateRepairsOldSavesInsteadOfWipingThem()
        {
            var s = Progression.NewSave();
            Progression.Recruit(s, 10, new Rng(3));
            int hunters = s.hunters.Count, crystals = s.crystals;
            // What an older build or a damaged write might leave behind.
            s.version = 0; s.unseen = null; s.daily = null;
            s.team = new List<string> { "ghost", "sera", "sera" };
            s.hunters.Add(new HunterProgress { id = "not-a-hunter" });
            Progression.Migrate(s);
            Progression.Validate(s);
            Assert.AreEqual(PlayerSave.Version, s.version);
            Assert.AreEqual(hunters, s.hunters.Count);
            Assert.AreEqual(crystals, s.crystals);
            CollectionAssert.AreEqual(new[] { "", "sera", "", "" }, s.team);
            var newer = Progression.NewSave(); newer.version = PlayerSave.Version + 1;
            Progression.Migrate(newer);
            Assert.Throws<RulesException>(() => Progression.Validate(newer));
        }

        [Test]
        public void TypeTriangleIsConsistent()
        {
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Ember, Affinity.Frost));
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Frost, Affinity.Storm));
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Storm, Affinity.Ember));
            Assert.AreEqual(-1, Affinities.Matchup(Affinity.Frost, Affinity.Ember));
            Assert.AreEqual(0, Affinities.Matchup(Affinity.Surge, Affinity.Ember));
            Assert.AreEqual(0, Affinities.Matchup(Affinity.Storm, Affinity.Storm));
            foreach (var id in GameData.Hunters.Keys) Assert.IsTrue(GameData.AffinityOf.ContainsKey(id), id);
        }

        [Test]
        public void EnemiesSpreadTheirAttacks()
        {
            var hits = new Dictionary<string, int>();
            for (int seed = 1; seed <= 40; seed++)
            {
                var r = Battle.Run(BattleTests.Slice(seed));
                foreach (var e in r.events.Where(e => e.type == EventType.Damage && e.targetId != null && e.targetId.StartsWith("a")))
                    hits[e.targetId] = (hits.TryGetValue(e.targetId, out var n) ? n : 0) + 1;
            }
            Assert.GreaterOrEqual(hits.Count, 3, "enemies should hit at least three different hunters");
            int total = hits.Values.Sum();
            Assert.Less(hits.Values.Max(), total * 0.6, "no single hunter should take most of the hits");
        }

        [Test]
        public void StrongHitsAreMarked()
        {
            var ev = Enumerable.Range(1, 20).SelectMany(s => Battle.Run(BattleTests.Slice(s)).events).Where(e => e.type == EventType.Damage).ToList();
            Assert.IsTrue(ev.Any(e => e.matchup == 1));
            var classic = Enumerable.Range(1, 20).SelectMany(s => Battle.Run(BattleTests.Slice(s), Battle.Options.Classic).events).Where(e => e.type == EventType.Damage);
            Assert.IsTrue(classic.All(e => e.matchup == 0));
        }
}
}

namespace Ranksurge.Tests
{
    public class MissionTests
    {
        [TearDown] public void ClearClock() => Missions.Clock = null;

        [Test]
        public void ActionsCountOnlyWhenADayIsKnown()
        {
            var s = Progression.NewSave(5000);
            s.gold = 100000;
            Missions.Clock = null;
            Progression.Train(s, s.hunters[0].id);
            Assert.AreEqual(0, Missions.DailyProgress(s, 4, "2026-12-11"));
            Missions.Clock = () => "2026-12-11";
            Progression.Train(s, s.hunters[0].id);
            Progression.Recruit(s, 1, new Rng(7));
            Assert.AreEqual(1, Missions.DailyProgress(s, 4, "2026-12-11"));
            Assert.AreEqual(1, Missions.DailyProgress(s, 2, "2026-12-11"));
        }

        [Test]
        public void DailiesResetAndPayOnce()
        {
            var s = Progression.NewSave(0);
            Missions.Clock = () => "2026-12-11";
            Missions.Track(s, MissionKind.Recruit);
            Assert.Throws<RulesException>(() => Missions.ClaimDaily(s, 0, "2026-12-11"));
            int before = s.crystals;
            Missions.ClaimDaily(s, 2, "2026-12-11");
            Assert.AreEqual(before + Missions.Dailies[2].crystals, s.crystals);
            Assert.Throws<RulesException>(() => Missions.ClaimDaily(s, 2, "2026-12-11"));
            Assert.Throws<RulesException>(() => Missions.ClaimChest(s, "2026-12-11"));
            Assert.IsFalse(Missions.DailyDone(s, 2, "2026-12-12"));
            Assert.IsFalse(Missions.DailyClaimed(s, 2, "2026-12-12"));
        }

        [Test]
        public void ChestOpensAfterEveryDaily()
        {
            var s = Progression.NewSave(0);
            string d = "2026-12-11";
            foreach (MissionKind k in System.Enum.GetValues(typeof(MissionKind))) Missions.Track(s, k, 10, d);
            for (int i = 0; i < Missions.Dailies.Length; i++) Missions.ClaimDaily(s, i, d);
            int before = s.crystals;
            Missions.ClaimChest(s, d);
            Assert.AreEqual(before + Missions.ChestCrystals, s.crystals);
            Assert.AreEqual(0, Missions.Claimable(s, d) - Enumerable.Range(0, Missions.Achievements.Length).Count(i => Missions.AchievementDone(s, i)));
        }

        [Test]
        public void AchievementsPayOnceWhenReached()
        {
            var s = Progression.NewSave(0);
            Assert.Throws<RulesException>(() => Missions.ClaimAchievement(s, 0));
            s.cleared = 4;
            Missions.ClaimAchievement(s, 0);
            Assert.AreEqual(Missions.Achievements[0].crystals, s.crystals);
            Assert.Throws<RulesException>(() => Missions.ClaimAchievement(s, 0));
            Assert.AreEqual(0, Missions.AchievementProgress(s, 1));
        }
    }

    public class LadderTests
    {
        static PlayerSave Ready()
        {
            var s = Progression.NewSave();
            s.cleared = Ladder.UnlockCleared;
            return s;
        }

        [Test]
        public void ArenaOpensAfterTheFirstDistrict()
        {
            var s = Progression.NewSave();
            var rival = Ladder.Rivals(s, "2026-12-11")[0];
            Assert.Throws<RulesException>(() => Ladder.Setup(s, rival, 1, "2026-12-11"));
            s.cleared = Ladder.UnlockCleared;
            Assert.AreEqual(3, Ladder.Setup(s, rival, 1, "2026-12-11").enemies.Count);
        }

        [Test]
        public void RivalsGetHarderAndChangeAfterAFight()
        {
            var s = Ready();
            var a = Ladder.Rivals(s, "2026-12-11");
            var again = Ladder.Rivals(s, "2026-12-11");
            Assert.AreEqual(a.Select(r => r.name), again.Select(r => r.name));
            Assert.Less(a[0].power, a[1].power);
            Assert.Less(a[1].power, a[2].power);
            Ladder.Finish(s, a[1], Side.Ally, "2026-12-11");
            var b = Ladder.Rivals(s, "2026-12-11");
            Assert.AreNotEqual(a.SelectMany(r => r.team.Select(u => u.id)), b.SelectMany(r => r.team.Select(u => u.id)));
        }

        [Test]
        public void TicketsRunOutAndRefillNextDay()
        {
            var s = Ready();
            var rival = Ladder.Rivals(s, "2026-12-11")[0];
            for (int i = 0; i < Ladder.TicketsPerDay; i++) Ladder.Finish(s, rival, Side.Enemy, "2026-12-11");
            Assert.Throws<RulesException>(() => Ladder.Setup(s, rival, 1, "2026-12-11"));
            Assert.Throws<RulesException>(() => Ladder.Finish(s, rival, Side.Ally, "2026-12-11"));
            Assert.AreEqual(Ladder.TicketsPerDay, Ladder.State(s, "2026-12-12").tickets);
        }

        [Test]
        public void WinsPayAndLossesNeverGoBelowZero()
        {
            var s = Ready();
            var rival = Ladder.Rivals(s, "2026-12-11")[2];
            int crystals = s.crystals, gold = s.gold;
            var lost = Ladder.Finish(s, rival, Side.Enemy, "2026-12-11");
            Assert.AreEqual(0, lost.pointsAfter);
            Assert.AreEqual(crystals, s.crystals);
            var won = Ladder.Finish(s, rival, Side.Ally, "2026-12-11");
            Assert.AreEqual(rival.winPoints, won.pointsAfter);
            Assert.AreEqual(crystals + rival.crystals, s.crystals);
            Assert.AreEqual(gold + rival.gold, s.gold);
            Assert.AreEqual(1, s.ladder.wins);
            Assert.AreEqual(2, s.stats.battles);
            Assert.AreEqual("Bronze", Ladder.Tier(99));
            Assert.AreEqual("Silver", Ladder.Tier(100));
            Assert.AreEqual(300, Ladder.NextTierAt(150));
            Assert.AreEqual(0, Ladder.NextTierAt(5000));
        }

        [Test]
        public void EveryHunterHasALookForItsPortrait()
        {
            foreach (var h in GameData.Hunters.Values) Assert.IsNotEmpty(h.look, h.id);
        }

        [Test]
        public void UpgradePreviewsMatchWhatTheUpgradeDoes()
        {
            var s = Progression.NewSave();
            s.gold = 1000000;
            var it = Gear.RollItem(new Rng(5), 10);
            it.slot = GearSlot.Weapon;
            s.inventory.Add(it);
            var up = UpgradePreview.Enhance(it);
            Assert.AreEqual(1, up.Count);
            Assert.AreEqual("ATK", up[0].label);
            Progression.Enhance(s, it.id);
            Assert.AreEqual(System.Math.Round(Gear.ItemStats(it).atk).ToString("N0"), up[0].to);

            var skill = UpgradePreview.Skill(s, "sera", SkillSlot.Skill);
            Assert.IsTrue(skill.Exists(c => c.label == "Power"), "a damage skill shows its power");
            var heal = UpgradePreview.Skill(s, "mina", SkillSlot.Skill);
            Assert.IsNotEmpty(heal);

            var train = UpgradePreview.Train(s, "sera");
            var atkNext = train.Find(c => c.label == "ATK").to;
            Progression.Train(s, "sera");
            Assert.AreEqual(System.Math.Round(Progression.TotalStats(s, "sera").atk).ToString("N0"), atkNext);
            Assert.IsEmpty(UpgradePreview.Train(s, "kai"));
        }

        [Test]
        public void DuplicatesAddStarsThenAwakenThenGiveShards()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First(x => x.id != "kai");
            var rank = GameData.Hunters[h.id].rank ?? HunterRank.B;
            var before = GameData.HunterStats(h.id, 1, 2);
            var hardened = GameData.HunterStats(h.id, 1, 3);
            Assert.Greater(hardened.def / before.def, 1.08 * 1.09, "3 stars adds the star bonus and the hardened bonus");
            while (h.stars < Ascension.MaxStars - 1) Assert.IsTrue(Ascension.AddCopy(s, h).starUp);
            Assert.AreEqual("", h.look);
            var g = Ascension.AddCopy(s, h);
            Assert.IsTrue(g.awakened);
            Assert.AreEqual(Ascension.MaxStars, h.stars);
            Assert.AreEqual(Ascension.AwakenedLook, h.look, "Awakening puts on the awakened look");
            Assert.AreEqual(0, s.shards);
            g = Ascension.AddCopy(s, h);
            Assert.IsFalse(g.starUp);
            Assert.AreEqual(Ascension.ShardsPerCopy[rank], g.shards);
            Assert.AreEqual(Ascension.ShardsPerCopy[rank], s.shards);
            Assert.AreEqual(Ascension.MaxStars, h.stars);
            Ascension.SetLook(s, h.id, "");
            Assert.AreEqual("", h.look);
            Assert.Throws<RulesException>(() => Ascension.SetLook(s, h.id, "gold-skin"));
            Progression.Validate(s);
        }

        [Test]
        public void AwakenedHuntersStartWithMoreUltimateCharge()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First(x => x.id != "kai");
            var setup = new BattleSetup { seed = 3 };
            setup.allies.Add(Progression.UnitDefOf(s, h.id));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            double plain = new Battle(setup).Units.First(u => u.side == Side.Ally).ultCharge;
            h.stars = Ascension.MaxStars;
            setup.allies[0] = Progression.UnitDefOf(s, h.id);
            double awake = new Battle(setup).Units.First(u => u.side == Side.Ally).ultCharge;
            Assert.AreEqual(plain + Ascension.AwakenedUltStart / 100.0, awake, 0.001);
        }

        [Test]
        public void BattleUnitsCarryHunterStarsForTheirRankLook()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First(x => x.id != "kai");
            h.stars = 4;
            var setup = new BattleSetup { seed = 3 };
            setup.allies.Add(Progression.UnitDefOf(s, h.id));
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            var units = new Battle(setup).Units;
            Assert.AreEqual(4, units.First(u => u.side == Side.Ally).stars);
            Assert.AreEqual(0, units.First(u => u.side == Side.Enemy).stars);
        }

        [Test]
        public void EchoRanksRiseWithShardsFromBossWinsAndTheShop()
        {
            var s = Progression.NewSave();
            s.cleared = 4;
            string boss = GameData.Districts[0].bossMonsterId;
            Assert.Throws<RulesException>(() => EchoRank.RankUp(s, boss), "Not bound yet");
            var first = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(1));
            Assert.AreEqual(boss, first.echoOffer);
            Assert.AreEqual(0, first.echoShards, "No shards before the Echo is bound");
            s.echoes.Add(new EchoProgress { id = boss, level = 30, rank = "C" });
            var e = s.EchoOf(boss);
            Assert.AreEqual(1, e.tier);

            var again = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(2));
            Assert.AreEqual(EchoRank.ShardsPerBossWin, again.echoShards);
            Assert.AreEqual(boss, again.echoShardsFor);
            Assert.AreEqual(EchoRank.ShardsPerBossWin, e.shards);
            Assert.Throws<RulesException>(() => EchoRank.RankUp(s, boss), "Needs 10 shards");

            s.shards = 1000;
            var offer = ShardShop.Offer("echo");
            Assert.Contains(boss, ShardShop.Choices(s, offer));
            ShardShop.Buy(s, "echo", boss);
            Assert.AreEqual(EchoRank.ShardsPerBossWin + EchoRank.ShardsPerPurchase, e.shards);
            Assert.AreEqual(1000 - offer.price, s.shards);

            EchoRank.RankUp(s, boss);
            Assert.AreEqual(2, e.tier);
            Assert.AreEqual(0, e.shards);
            Assert.AreEqual(EchoRank.LevelCap(2), Progression.LevelCapOf(s, "echo:" + boss));
            Assert.AreEqual(2, Progression.UnitDefOf(s, "echo:" + boss).stars);

            e.tier = EchoRank.MaxTier;
            Assert.IsFalse(ShardShop.Choices(s, offer).Contains(boss), "A sworn Echo needs no shards");
            Assert.Throws<RulesException>(() => EchoRank.RankUp(s, boss));
            Assert.AreEqual(0, Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(3)).echoShards);
        }

        [Test]
        public void HigherEchoRanksAreStrongerAndCapLevels()
        {
            string boss = GameData.Districts[0].bossMonsterId;
            var low = GameData.MonsterStats(boss, 30, echo: true, echoTier: 1);
            var high = GameData.MonsterStats(boss, 30, echo: true, echoTier: 5);
            Assert.Greater(high.atk, low.atk);
            Assert.Greater(high.hp, low.hp);
            Assert.AreEqual(1.28, EchoRank.StatMult(5), 1e-9);
            Assert.Less(EchoRank.LevelCap(1), EchoRank.LevelCap(5));
            var bad = new EchoProgress { id = boss, tier = 9, shards = -3 };
            EchoRank.Migrate(bad);
            Assert.AreEqual(EchoRank.MaxTier, bad.tier);
            Assert.AreEqual(0, bad.shards);
        }

        [Test]
        public void GearHasSixSlotsAndBossesCanDropRelics()
        {
            var rng = new Rng(11);
            var seen = new HashSet<GearSlot>();
            for (int i = 0; i < 400; i++) seen.Add(Gear.RollItem(rng, 10).slot);
            Assert.AreEqual(6, seen.Count, "Normal drops cover the six worn slots");
            Assert.IsFalse(seen.Contains(GearSlot.Relic), "Relics only come from bosses");

            int relics = 0;
            for (int i = 0; i < 200; i++)
                relics += Gear.RollLoot(rng, 10, new[] { false, true }).Count(g => g.slot == GearSlot.Relic);
            Assert.Greater(relics, 20);
            Assert.Less(relics, 120);

            foreach (var slot in Gear.Slots)
            {
                var it = Gear.RollItem(new Rng(3), 20, boss: true, slot: slot);
                Assert.AreEqual(slot, it.slot);
                Assert.IsNotEmpty(Gear.MainLine(it), slot + " has a main stat");
            }
            Assert.Greater(Gear.ItemStats(Gear.RollItem(new Rng(3), 20, slot: GearSlot.Helm)).hp, 0);
            Assert.Greater(Gear.ItemStats(Gear.RollItem(new Rng(3), 20, slot: GearSlot.Boots)).spd, 0);
            Assert.Greater(Gear.ItemStats(Gear.RollItem(new Rng(3), 20, slot: GearSlot.Ring)).crit, 0);
        }

        [Test]
        public void AWornRelicAddsASkillThatStartsHalfCharged()
        {
            var s = Progression.NewSave();
            var relic = Gear.RollItem(new Rng(9), 10, boss: true, slot: GearSlot.Relic);
            relic.relic = "idol";
            s.inventory.Add(relic);
            Progression.Equip(s, relic.id, "kai");
            var def = Progression.UnitDefOf(s, "kai");
            Assert.IsNotNull(def.relic);
            Assert.AreEqual(Relics.Get("idol").skill.mult * Relics.Power(relic), def.relic.mult, 1e-9);

            var setup = new BattleSetup { seed = 4 };
            setup.allies.Add(def);
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            var b = new Battle(setup);
            var kai = b.Units.First(u => u.side == Side.Ally);
            var info = kai.skills.First(x => x.id == SkillSlot.Relic);
            Assert.AreEqual(BlockedBy.Cooldown, info.blockedBy);
            Assert.AreEqual(2, info.cooldownLeft);

            // Old saves: a Relic with no skill is repaired. One this version doesn't know is kept aside as it is,
            // never turned into another Relic, and comes back when it is known.
            relic.relic = "";
            Progression.Migrate(s);
            Assert.AreEqual(Relics.All[0].id, relic.relic);
            relic.relic = "gone";
            Progression.Migrate(s);
            Assert.AreEqual("gone", s.parked.gear.Single().relic);
            Assert.IsFalse(s.inventory.Contains(relic));
            relic.relic = Relics.All[1].id;
            Progression.Migrate(s);
            Assert.IsTrue(s.inventory.Contains(relic));
            Assert.AreEqual(Relics.All[1].id, relic.relic);
        }

        [Test]
        public void AutoEquipFillsEverySlotIncludingTheRelic()
        {
            var s = Progression.NewSave();
            var rng = new Rng(21);
            foreach (var slot in Gear.Slots) s.inventory.Add(Gear.RollItem(rng, 10, slot: slot));
            Progression.AutoEquip(s, "kai");
            var worn = Progression.GearOf(s, "kai").Select(g => g.slot).ToList();
            CollectionAssert.AreEquivalent(Gear.Slots, worn);
        }

        static List<GearItem> SetPieces(string set, int count)
        {
            var slots = new[] { GearSlot.Weapon, GearSlot.Helm, GearSlot.Armor, GearSlot.Boots };
            var list = new List<GearItem>();
            for (int i = 0; i < count; i++)
            {
                var it = Gear.RollItem(new Rng(40 + i), 10, slot: slots[i], minRarity: 1);
                it.set = set; it.subs.Clear();
                list.Add(it);
            }
            return list;
        }

        [Test]
        public void RareDropsBelongToTheirDistrictsSets()
        {
            var rng = new Rng(5);
            for (int i = 0; i < 200; i++)
            {
                var it = Gear.RollItem(rng, 10, district: 2);
                if (it.rarity == 0) Assert.IsNull(it.set);
                else Assert.AreEqual(2, GearSets.Get(it.set).district);
            }
            var s = Progression.NewSave();
            var old = Gear.RollItem(new Rng(1), 10, minRarity: 2);
            old.set = null;
            s.inventory.Add(old);
            Progression.Migrate(s);
            Assert.IsNotNull(GearSets.Get(old.set), "Old Rare items get a set");
            string first = old.set;
            old.set = null; Progression.Migrate(s);
            Assert.AreEqual(first, old.set, "and always the same one");
        }

        [Test]
        public void TwoSetPiecesAddAStatAndFourChangeSkills()
        {
            var b = new StatBlock(1000, 100, 50, 100, 0.1);
            var none = Gear.GearBonus(b, SetPieces("brawler", 1));
            var two = Gear.GearBonus(b, SetPieces("brawler", 2));
            var twoMain = Gear.GearBonus(b, SetPieces("brawler", 2).Select(g => { g.set = null; return g; }));
            Assert.AreEqual(twoMain.atk + 15, two.atk, 1e-6, "2 pieces: ATK +15% of base");
            Assert.IsEmpty(GearSets.Effects(SetPieces("brawler", 3)));
            CollectionAssert.AreEqual(new[] { SetEffect.Execute }, GearSets.Effects(SetPieces("brawler", 4)));
            Assert.AreEqual(0, none.atk - Gear.GearBonus(b, SetPieces("brawler", 1).Select(g => { g.set = null; return g; })).atk, 1e-6);
        }

        /// <summary>Hunter vs one golem, with the hunter about to act.</summary>
        static Battle HunterVsGolem(string hunter, bool boss, int seed, out string me)
        {
            var setup = new BattleSetup { seed = seed };
            setup.allies.Add(UnitDef.Hunter(hunter, 20));
            var g = UnitDef.Monster("golem", 20); g.boss = boss;
            setup.enemies.Add(g);
            var b = new Battle(setup);
            me = b.NextActor();
            while (b.GetUnit(me).side != Side.Ally) { b.Act(b.AutoAction(me)); me = b.NextActor(); }
            return b;
        }

        [Test]
        public void PoisonStacksToThreeAndHurtsPerStack()
        {
            var b = HunterVsGolem("wren", false, 3, out var me);
            var ev = b.Act(new BattleAction(me, SkillSlot.Skill, "e0"));
            var add = ev.First(e => e.type == EventType.StatusAdded && e.status == StatusId.Poison);
            Assert.AreEqual(3, add.stacks, "Web Drop puts on 3 stacks");
            var start = new List<BattleEvent>();
            for (int i = 0; i < 6 && !start.Any(e => e.type == EventType.StatusTick); i++)
            {
                var id = b.NextActor(start);
                if (start.Any(e => e.type == EventType.StatusTick)) break;
                b.Act(b.AutoAction(id));
            }
            var tick = start.First(e => e.type == EventType.StatusTick);
            Assert.AreEqual(StatusId.Poison, tick.status);
            var golem = b.GetUnit("e0");
            Assert.AreEqual(Math.Round(golem.maxHp * Battle.Rules.PoisonShare * 3), tick.amount, 1.0);
            Assert.LessOrEqual(Battle.Rules.PoisonMaxStacks, 3);
        }

        [Test]
        public void CharmSkipsTheTurnAndBossesSometimesResist()
        {
            var b = HunterVsGolem("mirelle", false, 5, out var me);
            var ev = b.Act(new BattleAction(me, SkillSlot.Skill, "e0"));
            Assert.IsTrue(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Charm), "Heart's Command always charms a normal foe");
            var start = new List<BattleEvent>();
            for (int i = 0; i < 6 && !start.Any(e => e.type == EventType.Stunned); i++) { var id = b.NextActor(start); if (!start.Any(e => e.type == EventType.Stunned)) b.Act(b.AutoAction(id)); }
            var skip = start.First(e => e.type == EventType.Stunned);
            Assert.AreEqual("e0", skip.unitId);
            Assert.AreEqual(StatusId.Charm, skip.status);

            int landed = 0, tries = 40;
            for (int seed = 0; seed < tries; seed++)
            {
                var bb = HunterVsGolem("mirelle", true, seed, out var m2);
                if (bb.Act(new BattleAction(m2, SkillSlot.Skill, "e0")).Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Charm)) landed++;
            }
            Assert.Greater(landed, 0, "Bosses can be charmed");
            Assert.Less(landed, tries, "Bosses sometimes resist Charm");
        }

        [Test]
        public void CharmAndVenomAreNeutralTypes()
        {
            foreach (var t in new[] { Affinity.Charm, Affinity.Venom })
                foreach (Affinity o in Enum.GetValues(typeof(Affinity)))
                {
                    Assert.AreEqual(0, Affinities.Matchup(t, o));
                    Assert.AreEqual(0, Affinities.Matchup(o, t));
                }
            Assert.AreEqual(Affinity.Charm, GameData.TypeOf("suki"));
            Assert.AreEqual(Affinity.Venom, GameData.TypeOf("rin"));
            Assert.AreEqual(50, GameData.Hunters.Count, "17 hunters, the 20 painted-card hunters and the 13 hunters of 2026-12-20");
        }

        [Test]
        public void RadiantAndUmbralAreAPairStrongAgainstEachOther()
        {
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Radiant, Affinity.Umbral));
            Assert.AreEqual(1, Affinities.Matchup(Affinity.Umbral, Affinity.Radiant));
            Assert.AreEqual(0, Affinities.Matchup(Affinity.Radiant, Affinity.Radiant));
            Assert.AreEqual(0, Affinities.Matchup(Affinity.Umbral, Affinity.Umbral));
            foreach (var t in new[] { Affinity.Radiant, Affinity.Umbral })
                foreach (var o in new[] { Affinity.Surge, Affinity.Ember, Affinity.Frost, Affinity.Storm, Affinity.Charm, Affinity.Venom })
                {
                    Assert.AreEqual(0, Affinities.Matchup(t, o), $"{t} vs {o}");
                    Assert.AreEqual(0, Affinities.Matchup(o, t), $"{o} vs {t}");
                }
            Assert.AreEqual(Affinity.Umbral, Affinities.Beats(Affinity.Radiant));
            Assert.AreEqual(Affinity.Umbral, Affinities.WeakTo(Affinity.Radiant));
            Assert.AreEqual(Affinity.Radiant, Affinities.Beats(Affinity.Umbral));
            Assert.IsFalse(Affinities.IsNeutral(Affinity.Radiant));
            Assert.That(Affinities.SheetLine(Affinity.Umbral), Does.Contain("takes 130% from Radiant"));
            Assert.That(Affinities.SheetLine(Affinity.Ember), Does.Contain("80% to Storm"));
            Assert.IsNull(Affinities.SheetLine(Affinity.Charm));
            // Saves index cores by type and keep weapon infusions as 0 to 3, so the old values may never move.
            Assert.AreEqual(0, (int)Affinity.Surge); Assert.AreEqual(1, (int)Affinity.Ember);
            Assert.AreEqual(2, (int)Affinity.Frost); Assert.AreEqual(3, (int)Affinity.Storm);
            Assert.AreEqual(6, (int)StatusId.Poison);
            Assert.AreEqual("Pick Ember, Frost or Storm", Infusion.Block(new PlayerSave(), new GearItem { slot = GearSlot.Weapon }, Affinity.Radiant));
        }

        [Test]
        public void ExpeditionCoresAreSpreadForTypesWithoutACore()
        {
            Assert.AreEqual(Affinity.Frost, Expeditions.CoreType("suki"), "Charm brings Frost");
            Assert.AreEqual(Affinity.Storm, Expeditions.CoreType("rin"), "Venom brings Storm");
            Assert.AreEqual(Affinity.Ember, Expeditions.CoreType("kai"), "Surge brings Ember");
            Assert.AreEqual(Affinity.Storm, Expeditions.CoreType("lio"));
            Assert.AreEqual(Affinity.Ember, Expeditions.CoreType("no-such-hunter"));
        }

        static SkillDef TestRelic(SkillKind kind, StatusApply? st, double mult = 1, int cooldown = 0) => new SkillDef
        {
            slot = SkillSlot.Relic, name = "Test", kind = kind, mult = mult, value = kind == SkillKind.Heal ? 0.05 : 0, cooldown = cooldown, fx = "arrow",
            statuses = st != null ? new[] { st.Value } : Array.Empty<StatusApply>(),
        };

        /// <summary>Kai with a test relic against golems, with Kai about to act.</summary>
        static Battle KaiWithRelic(SkillDef relic, int seed, out string me, int golems = 1)
        {
            var setup = new BattleSetup { seed = seed };
            var kai = UnitDef.Hunter("kai", 20);
            kai.relic = relic;
            kai.bonus = new StatBlock(20000, 0, 0, 0, 0);
            setup.allies.Add(kai);
            for (int i = 0; i < golems; i++) setup.enemies.Add(UnitDef.Monster("golem", 20));
            var b = new Battle(setup);
            me = b.NextActor();
            while (b.GetUnit(me).side != Side.Ally) { b.Act(b.AutoAction(me)); me = b.NextActor(); }
            return b;
        }

        static readonly string[] Dec20Hunters = { "liv", "estelle", "nikolai", "oren", "tamsin", "isolde", "anton", "jola", "malik", "rowan", "brix", "kiri", "noelle" };

        [Test]
        public void TheDec20HuntersJoinWithFullKits()
        {
            foreach (var id in Dec20Hunters)
            {
                Assert.IsTrue(GameData.Hunters.TryGetValue(id, out var h), id);
                Assert.AreEqual(3, h.skills.Length, id);
                CollectionAssert.AreEqual(new[] { SkillSlot.Basic, SkillSlot.Skill, SkillSlot.Ultimate }, h.skills.Select(k => k.slot).ToArray(), id);
                Assert.IsTrue(Recruit.Pool[h.rank.Value].Contains(id), id + " is recruitable at its rank");
                Assert.IsTrue(GameData.AffinityOf.ContainsKey(id), id + " needs a type");
            }
            Assert.AreEqual(5, Dec20Hunters.Count(id => GameData.TypeOf(id) == Affinity.Radiant));
            Assert.AreEqual(5, Dec20Hunters.Count(id => GameData.TypeOf(id) == Affinity.Umbral));
            Assert.AreEqual(HunterRank.S, GameData.Hunters["liv"].rank);
            Assert.AreEqual(HunterRank.S, GameData.Hunters["isolde"].rank);
            Assert.IsTrue(GameData.IsGuard("oren") && GameData.IsGuard("anton"), "Oren and Anton are front-liners");
            // Every skill name across the roster is unique, so each gets its own icon.
            var names = GameData.Hunters.Values.SelectMany(h => h.skills).Select(k => k.name).ToList();
            Assert.AreEqual(names.Count, names.Distinct().Count(), "Duplicate skill name: " + string.Join(", ", names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
        }

        [Test]
        public void MultiHitSkillsStrikeEachTime()
        {
            var relic = TestRelic(SkillKind.Single, null, mult: 0.01);
            relic.hits = 3;
            var b = KaiWithRelic(relic, 3, out var me);
            var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
            Assert.AreEqual(3, ev.Count(e => e.type == EventType.Damage && e.sourceId == me && e.targetId == "e0"));
        }

        [Test]
        public void SelfMeterSkillsRefillTheCaster()
        {
            var relic = TestRelic(SkillKind.Single, null, mult: 0.01);
            relic.selfMeter = 30;
            var b = KaiWithRelic(relic, 3, out var me);
            var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
            Assert.IsTrue(ev.Any(e => e.type == EventType.TurnMeterPush && e.targetId == me && Math.Abs(e.amountF + 0.3) < 1e-9));
        }

        [Test]
        public void AllyMeterSkillsFillTheWholeTeamCasterIncluded()
        {
            var relic = TestRelic(SkillKind.Shield, null, mult: 0);
            relic.allyMeter = 15;
            var b = KaiWithRelic(relic, 3, out var me);
            var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
            Assert.IsTrue(ev.Any(e => e.type == EventType.TurnMeterPush && e.targetId == me && Math.Abs(e.amountF + 0.15) < 1e-9));
        }

        [Test]
        public void HarborBeaconAsksForAnEnemyTapAndBlindsTheTappedOne()
        {
            var setup = new BattleSetup { seed = 7 };
            setup.allies.Add(UnitDef.Hunter("oren", 20));
            setup.allies.Add(UnitDef.Hunter("liv", 20));
            setup.enemies.Add(UnitDef.Monster("golem", 20));
            setup.enemies.Add(UnitDef.Monster("golem", 20));
            var b = new Battle(setup);
            var oren = b.Units.First(u => u.defId == "oren");
            Assert.IsTrue(oren.skills.First(k => k.id == SkillSlot.Skill).picksEnemy, "Harbor Beacon asks for an enemy tap");
            Assert.IsTrue(oren.skills.First(k => k.id == SkillSlot.Basic).picksEnemy);
            Assert.IsFalse(b.Units.First(u => u.defId == "liv").skills.First(k => k.id == SkillSlot.Skill).picksEnemy, "Saint's Procession needs no tap");
            // Oren's turn: the Blind lands on the enemy the player tapped.
            for (int i = 0; i < 20; i++)
            {
                var id = b.NextActor();
                if (id == oren.id)
                {
                    var ev = b.Act(new BattleAction(id, SkillSlot.Skill, "e1"));
                    Assert.IsTrue(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Blind && e.unitId == "e1"));
                    Assert.IsFalse(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Blind && e.unitId == "e0"));
                    return;
                }
                b.Act(b.AutoAction(id));
            }
            Assert.Fail("Oren never got a turn");
        }

        [Test]
        public void IfMarkedStatusesSkipUnmarkedTargets()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var b = KaiWithRelic(TestRelic(SkillKind.Single, new StatusApply(StatusId.Stun, 1) { ifMarked = true }, mult: 0.01), seed, out var me);
                var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
                Assert.IsFalse(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Stun), "No stun on an unmarked target");
            }
        }

        [Test]
        public void OneFoeStatusesLandOnTheChosenEnemyOfATeamShield()
        {
            var relic = TestRelic(SkillKind.Shield, new StatusApply(StatusId.Blind, 2) { oneFoe = true }, mult: 0);
            relic.value = 0.1;
            var b = KaiWithRelic(relic, 5, out var me, golems: 2);
            var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e1"));
            Assert.IsTrue(ev.Any(e => e.type == EventType.Shield && e.targetId == me));
            Assert.IsTrue(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Blind && e.unitId == "e1"));
            Assert.IsFalse(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Blind && e.unitId == "e0"));
        }

        [Test]
        public void BlindMakesHitsMissSometimes()
        {
            int misses = 0, hits = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var b = KaiWithRelic(TestRelic(SkillKind.Single, new StatusApply(StatusId.Blind, 3)), seed, out var me);
                var ev = b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
                Assert.IsTrue(ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Blind && e.unitId == "e0"));
                // The golem's next action is Blinded.
                for (int i = 0; i < 6; i++)
                {
                    var id = b.NextActor();
                    if (id == null) break;
                    if (id != "e0") { b.Act(new BattleAction(id, SkillSlot.Basic, "e0")); continue; }
                    double before = b.GetUnit(me).hp;
                    var dmg = b.Act(b.AutoAction(id)).Where(e => e.type == EventType.Damage && e.sourceId == "e0").ToList();
                    foreach (var d in dmg)
                    {
                        if (d.miss) { misses++; Assert.AreEqual(0, d.amount); } else hits++;
                    }
                    if (dmg.Count > 0 && dmg.All(d => d.miss)) Assert.AreEqual(before, b.GetUnit(me).hp, 1e-6, "A miss deals nothing");
                    break;
                }
            }
            Assert.Greater(misses, 0, "Blinded hits miss sometimes");
            Assert.Greater(hits, 0, "Blinded hits still land sometimes");
        }

        [Test]
        public void MarkedFoesTakeAQuarterMoreDamage()
        {
            double NextBasic(StatusApply? st)
            {
                var b = KaiWithRelic(TestRelic(SkillKind.Single, st, mult: 0.01), 11, out var me);
                b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
                for (int i = 0; i < 10; i++)
                {
                    var id = b.NextActor();
                    if (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); continue; }
                    return b.Act(new BattleAction(id, SkillSlot.Basic, "e0")).First(e => e.type == EventType.Damage && e.targetId == "e0").amount;
                }
                throw new Exception("Kai never acted again");
            }
            double plain = NextBasic(null), marked = NextBasic(new StatusApply(StatusId.Mark, 3));
            Assert.AreEqual(plain * (1 + Battle.Rules.MarkTaken), marked, 1.5);
        }

        [Test]
        public void MarkAlsoRaisesBurnTicks()
        {
            double Tick(bool mark)
            {
                var relic = TestRelic(SkillKind.Single, null, mult: 0.01);
                relic.statuses = mark
                    ? new[] { new StatusApply(StatusId.Burn, 3), new StatusApply(StatusId.Mark, 3) }
                    : new[] { new StatusApply(StatusId.Burn, 3) };
                var b = KaiWithRelic(relic, 11, out var me);
                b.Act(new BattleAction(me, SkillSlot.Relic, "e0"));
                for (int i = 0; i < 10; i++)
                {
                    var start = new List<BattleEvent>();
                    var id = b.NextActor(start);
                    var tick = start.FirstOrDefault(e => e.type == EventType.StatusTick && e.unitId == "e0" && e.status == StatusId.Burn);
                    if (tick != null) return tick.amount;
                    b.Act(b.GetUnit(id).side == Side.Ally ? new BattleAction(id, SkillSlot.Basic, "e0") : b.AutoAction(id));
                }
                throw new Exception("No Burn tick");
            }
            double plain = Tick(false), marked = Tick(true);
            Assert.AreEqual(plain * (1 + Battle.Rules.MarkTaken), marked, 1.5);
        }

        [Test]
        public void ReflectAlsoReturnsDamageOnTheHitThatBreaksTheShield()
        {
            // A tiny Reflect shield that the golem's next hit breaks.
            var setup = new BattleSetup { seed = 3 };
            var kai = UnitDef.Hunter("kai", 20);
            kai.relic = TestRelic(SkillKind.Shield, null);
            kai.relic.mult = 0; kai.relic.value = 0.0005;
            kai.setEffects = new List<SetEffect> { SetEffect.Reflect };
            kai.bonus = new StatBlock(20000, 0, 0, 0, 0);
            setup.allies.Add(kai);
            setup.enemies.Add(UnitDef.Monster("golem", 20));
            var b = new Battle(setup);
            var all = Drive(b, (bb, id) => new BattleAction(id, SkillSlot.Relic, null),
                ev => ev.Any(e => e.type == EventType.Damage && e.sourceId == "e0" && e.absorbed > 0), 40);
            var hit = all.Last(e => e.type == EventType.Damage && e.sourceId == "e0" && e.absorbed > 0);
            Assert.AreEqual(0, hit.shield, 1e-6, "The golem's hit broke the shield");
            Assert.IsTrue(all.Any(e => e.type == EventType.Damage && e.fx == "shield" && e.targetId == "e0"), "The breaking hit is reflected");
        }

        [Test]
        public void AnAttackerKilledByReflectStopsHittingTheRest()
        {
            UnitDef Jax(double hpBonus) { var j = UnitDef.Hunter("jax", 20); j.bonus = new StatBlock(hpBonus, 0, 0, 500, 0); return j; }
            Battle Make(double hpBonus)
            {
                var setup = new BattleSetup { seed = 9 };
                var kai = UnitDef.Hunter("kai", 20);
                kai.relic = TestRelic(SkillKind.Shield, null);
                kai.relic.mult = 0; kai.relic.value = 0.4;
                kai.setEffects = new List<SetEffect> { SetEffect.Reflect };
                kai.bonus = new StatBlock(20000, 0, 0, 1000, 0);
                setup.allies.Add(kai);
                var toma = UnitDef.Hunter("toma", 20); toma.bonus = new StatBlock(20000, 0, 0, 0, 0);
                setup.allies.Add(toma);
                setup.enemies.Add(Jax(hpBonus));
                return new Battle(setup);
            }
            double jaxHp = Make(0).GetUnit("e0").maxHp;
            var b = Make(-(jaxHp - 5));
            List<BattleEvent> fireball = null;
            for (int i = 0; i < 40 && fireball == null; i++)
            {
                var id = b.NextActor();
                if (id == null) break;
                if (id == "e0") fireball = b.Act(new BattleAction(id, SkillSlot.Skill, null));
                else b.Act(id == "a0" ? new BattleAction(id, SkillSlot.Relic, null) : new BattleAction(id, SkillSlot.Basic, null));
            }
            Assert.IsNotNull(fireball, "Jax cast Fireball");
            Assert.IsTrue(fireball.Any(e => e.type == EventType.Damage && e.fx == "shield" && e.targetId == "e0" && e.hp <= 0), "Reflect killed Jax");
            Assert.AreEqual(1, fireball.Count(e => e.type == EventType.Damage && e.sourceId == "e0"), "Jax stopped after the first target");
        }

        [Test]
        public void RadiantHealsCleanseABadStatus()
        {
            var was = GameData.AffinityOf["kai"];
            try
            {
                // A heal relic that also Blinds Kai's own team: the next heal must remove the Blind first.
                GameData.AffinityOf["kai"] = Affinity.Radiant;
                var b = KaiWithRelic(TestRelic(SkillKind.Heal, new StatusApply(StatusId.Blind, 5, onAllies: true), mult: 0, cooldown: 1), 4, out var me);
                b.Act(new BattleAction(me, SkillSlot.Relic, null));
                Assert.IsTrue(b.GetUnit(me).statuses.Any(st => st.id == StatusId.Blind), "Kai is Blinded by the test relic");
                for (int i = 0; i < 20; i++)
                {
                    var id = b.NextActor();
                    if (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); continue; }
                    var u = b.GetUnit(id);
                    if (!u.skills.Any(x => x.id == SkillSlot.Relic && x.ready)) { b.Act(new BattleAction(id, SkillSlot.Basic, "e0")); continue; }
                    var ev = b.Act(new BattleAction(id, SkillSlot.Relic, null));
                    Assert.IsTrue(ev.Any(e => e.type == EventType.StatusExpired && e.status == StatusId.Blind && e.unitId == me), "The Radiant heal removed the Blind");
                    return;
                }
                Assert.Fail("The relic never came back");
            }
            finally { GameData.AffinityOf["kai"] = was; }
        }

        static Battle Duel(SetEffect? effect, string hunter = "kai", int enemies = 2, int seed = 7)
        {
            var setup = new BattleSetup { seed = seed };
            var me = UnitDef.Hunter(hunter, 20);
            if (effect != null) me.setEffects = new List<SetEffect> { effect.Value };
            setup.allies.Add(me);
            for (int i = 0; i < enemies; i++) setup.enemies.Add(UnitDef.Monster("golem", 20));
            return new Battle(setup);
        }

        [Test]
        public void ChainAndLeechSetsChangeASingleHit()
        {
            List<BattleEvent> Basic(Battle b)
            {
                var id = b.NextActor();
                while (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); id = b.NextActor(); }
                return b.Act(new BattleAction(id, SkillSlot.Basic, "e0"));
            }
            var plain = Basic(Duel(null)).Count(e => e.type == EventType.Damage);
            var chain = Basic(Duel(SetEffect.Chain)).Where(e => e.type == EventType.Damage).ToList();
            Assert.AreEqual(plain + 1, chain.Count, "The hit chains to a second enemy");
            Assert.AreEqual("e1", chain.Last().targetId);
            var leech = Basic(Duel(SetEffect.Leech));
            Assert.IsTrue(leech.Any(e => e.type == EventType.Heal && e.sourceId == e.targetId), "Leech heals the attacker");
        }

        // Drives a battle: allies take the given action when ready (else basic), enemies auto.
        // Returns every event seen, stopping when stop() says so or after maxActions.
        static List<BattleEvent> Drive(Battle b, System.Func<Battle, string, BattleAction> allyAction,
            System.Func<List<BattleEvent>, bool> stop, int maxActions = 200)
        {
            var all = new List<BattleEvent>();
            for (int i = 0; i < maxActions; i++)
            {
                var id = b.NextActor();
                if (id == null) break;
                var action = b.GetUnit(id).side == Side.Ally ? allyAction(b, id) : b.AutoAction(id);
                all.AddRange(b.Act(action));
                if (stop(all)) break;
            }
            return all;
        }

        static BattleAction ReadyOrBasic(Battle b, string id, SkillSlot slot, string target = null)
        {
            var u = b.GetUnit(id);
            bool ready = u.skills.Any(x => x.id == slot && x.ready);
            return ready ? new BattleAction(id, slot, target) : new BattleAction(id, SkillSlot.Basic, target);
        }

        [Test]
        public void ChainDoesNotFireOnUltimatesOrRelicShots()
        {
            // Relic Marked Shot is single-target but must not chain.
            var setup = new BattleSetup { seed = 7 };
            var kai = UnitDef.Hunter("kai", 20);
            kai.setEffects = new List<SetEffect> { SetEffect.Chain };
            kai.relic = Relics.Get("mark").skill.Clone();
            kai.bonus = new StatBlock(10000, 0, 0, 0, 0);
            setup.allies.Add(kai);
            setup.enemies.Add(UnitDef.Monster("golem", 20));
            setup.enemies.Add(UnitDef.Monster("golem", 20));
            var b = new Battle(setup);
            List<BattleEvent> shot = null;
            // Drive manually so we can capture the Relic action's own events.
            for (int i = 0; i < 60 && shot == null; i++)
            {
                var id = b.NextActor();
                if (id == null) break;
                if (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); continue; }
                var a = ReadyOrBasic(b, id, SkillSlot.Relic, "e0");
                var ev = b.Act(a);
                if (a.skill == SkillSlot.Relic) shot = ev;
            }
            Assert.IsNotNull(shot, "Relic shot was used");
            Assert.AreEqual(1, shot.Count(e => e.type == EventType.Damage), "Marked Shot does not chain");
        }

        [Test]
        public void ReflectCleanseIgniteMomentumExecuteInBattle()
        {
            // Ignite: guaranteed crits (bonus crit) set the target burning.
            var igniteSetup = new BattleSetup { seed = 3 };
            var kai = UnitDef.Hunter("kai", 20);
            kai.setEffects = new List<SetEffect> { SetEffect.Ignite };
            kai.bonus = new StatBlock(0, 0, 0, 0, 1);
            igniteSetup.allies.Add(kai);
            igniteSetup.enemies.Add(UnitDef.Monster("golem", 20));
            var ib = new Battle(igniteSetup);
            var iev = Drive(ib, (bb, id) => new BattleAction(id, SkillSlot.Basic, "e0"),
                ev => ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Burn && e.unitId == "e0"), 30);
            Assert.IsTrue(iev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Burn), "Crits ignite");

            // Momentum: after the ultimate, the wearer gains 30% turn meter.
            var mb = Duel(SetEffect.Momentum, enemies: 1);
            var mev = Drive(mb, (bb, id) => ReadyOrBasic(bb, id, SkillSlot.Ultimate),
                ev => ev.Any(e => e.type == EventType.Ultimate), 60);
            Assert.IsTrue(mev.Any(e => e.type == EventType.TurnMeterPush && e.sourceId == e.targetId
                && System.Math.Abs(e.amountF + GearSets.MomentumMeter / 100) < 1e-9), "Ultimate grants turn meter");

            // Reflect: shields Gunho casts send damage back at the attacker.
            var rb = Duel(SetEffect.Reflect, hunter: "doha", enemies: 1);
            var rev = Drive(rb, (bb, id) => ReadyOrBasic(bb, id, SkillSlot.Skill),
                ev => ev.Any(e => e.type == EventType.Damage && e.fx == "shield" && e.targetId.StartsWith("e")), 80);
            Assert.IsTrue(rev.Any(e => e.type == EventType.Damage && e.fx == "shield" && e.targetId.StartsWith("e")),
                "Shield reflects damage back");

            // Cleanse: Narae's heal clears a harmful status (demon Hellfire burns the team).
            var cleanseSetup = new BattleSetup { seed = 5 };
            var mina = UnitDef.Hunter("mina", 20);
            mina.setEffects = new List<SetEffect> { SetEffect.Cleanse };
            mina.bonus = new StatBlock(10000, 0, 0, 0, 0);
            cleanseSetup.allies.Add(mina);
            cleanseSetup.enemies.Add(UnitDef.Monster("demon", 20));
            var cb = new Battle(cleanseSetup);
            bool cleansed = false;
            for (int i = 0; i < 80 && !cleansed; i++)
            {
                var id = cb.NextActor();
                if (id == null) break;
                if (cb.GetUnit(id).side != Side.Ally) { cb.Act(cb.AutoAction(id)); continue; }
                bool burning = cb.Units.Any(u => u.side == Side.Ally && u.statuses.Any(st => st.id == StatusId.Burn));
                var a = burning ? ReadyOrBasic(cb, id, SkillSlot.Skill) : new BattleAction(id, SkillSlot.Basic, "e0");
                var ev = cb.Act(a);
                cleansed = a.skill == SkillSlot.Skill
                    && ev.Any(e => e.type == EventType.StatusExpired && e.status == StatusId.Burn);
            }
            Assert.IsTrue(cleansed, "Heal cleanses Burn");

            // Execute: same seed and actions, the hit that lands below 35% health deals 40% more.
            int FinalHit(SetEffect? effect)
            {
                var setup = new BattleSetup { seed = 11 };
                var me = UnitDef.Hunter("kai", 8);
                if (effect != null) me.setEffects = new List<SetEffect> { effect.Value };
                me.bonus = new StatBlock(100000, 0, 0, 0, 0);
                setup.allies.Add(me);
                setup.enemies.Add(UnitDef.Monster("golem", 25));
                var b = new Battle(setup);
                for (int i = 0; i < 200; i++)
                {
                    var id = b.NextActor();
                    if (id == null) break;
                    if (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); continue; }
                    var foe = b.GetUnit("e0");
                    bool low = foe.hp / foe.maxHp < GearSets.ExecuteBelow;
                    var ev = b.Act(new BattleAction(id, SkillSlot.Basic, "e0"));
                    if (low) return ev.First(e => e.type == EventType.Damage && e.targetId == "e0").amount;
                }
                return -1;
            }
            int plainHit = FinalHit(null), execHit = FinalHit(SetEffect.Execute);
            Assert.Greater(plainHit, 0);
            Assert.AreEqual(plainHit * GearSets.ExecuteMult, execHit, 1.5, "Execute hit deals 40% more");
        }

        [Test]
        public void AutoEquipKeepsFourPieceSetsForgedAndEvolvedGear()
        {
            var s = Progression.NewSave();
            var pieces = SetPieces("storm", 4);
            foreach (var it in pieces) { s.inventory.Add(it); Progression.Equip(s, it.id, "kai"); }
            // A slightly stronger non-set weapon: auto-equip must not break the 4-piece Chain set for it.
            var better = Gear.RollItem(new Rng(99), 11, slot: GearSlot.Weapon, minRarity: 3);
            better.set = "brawler"; better.subs.Clear();
            s.inventory.Add(better);
            Assert.Greater(Gear.ItemScore(better), Gear.ItemScore(pieces[0]), "Setup: the swap really is tempting");
            Progression.AutoEquip(s, "kai");
            CollectionAssert.Contains(Progression.UnitDefOf(s, "kai").setEffects, SetEffect.Chain,
                "Auto-equip keeps the 4-piece set");

            // Forged and evolved pieces outscore plain equivalents.
            var plain = Gear.RollItem(new Rng(7), 10, slot: GearSlot.Weapon, minRarity: 3);
            var forged = Gear.RollItem(new Rng(7), 10, slot: GearSlot.Weapon, minRarity: 3);
            forged.forged = "goblin";
            Assert.AreEqual(Gear.ItemScore(plain) + Gear.ForgedScore, Gear.ItemScore(forged));
            var evolved = Gear.RollItem(new Rng(7), 10, slot: GearSlot.Weapon, minRarity: 3);
            evolved.stage = 2;
            Assert.Greater(Gear.ItemScore(evolved), Gear.ItemScore(plain) + Gear.StageScore,
                "Evolution stage adds score on top of its stronger main stat");
        }

        [Test]
        public void PreUpdatePlayersStillGetTheGuaranteedForgedPiece()
        {
            var s = Progression.NewSave();
            s.cleared = 8; // Old Market and Harbor already cleared before forged gear existed.
            var o = Progression.FinishBreach(s, 1, 3, Side.Ally, new Rng(1));
            Assert.IsNotNull(o.forged, "Guaranteed piece pays out on the next boss win");
            Assert.AreEqual("wolf", o.forged.forged);
            // And only once: after salvaging it, replays are back to the 15% chance.
            Progression.Salvage(s, o.forged.id);
            int again = 0;
            for (int i = 0; i < 60; i++) if (Progression.FinishBreach(s, 1, 3, Side.Ally, new Rng(200 + i)).forged != null) again++;
            Assert.Less(again, 25, "No second guarantee after salvage");
        }

        [Test]
        public void SetEffectsReachBattleUnitsFromWornGear()
        {
            var s = Progression.NewSave();
            foreach (var it in SetPieces("rail", 4)) { s.inventory.Add(it); Progression.Equip(s, it.id, "kai"); }
            CollectionAssert.Contains(Progression.UnitDefOf(s, "kai").setEffects, SetEffect.Momentum);
        }

        [Test]
        public void BossesDropTheirEchoForgedPieceOnTheFirstWin()
        {
            var s = Progression.NewSave();
            s.cleared = 3;
            var o = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(1));
            Assert.IsNotNull(o.forged);
            Assert.AreEqual("goblin", o.forged.forged);
            Assert.AreEqual(3, o.forged.rarity);
            Assert.AreEqual(EchoForge.Of("goblin").slot, o.forged.slot);
            Assert.Contains(o.forged, s.inventory);
            int again = 0;
            for (int i = 0; i < 60; i++) if (Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(100 + i)).forged != null) again++;
            Assert.Greater(again, 2); Assert.Less(again, 25);
        }

        [Test]
        public void EchoForgedPerksWakeOnlyWhileTheirEchoIsBound()
        {
            var s = Progression.NewSave();
            var plate = EchoForge.Roll(new Rng(2), "golem", 20, 3);
            s.inventory.Add(plate);
            Progression.Equip(s, plate.id, "kai");
            Assert.IsEmpty(Progression.UnitDefOf(s, "kai").perks);
            s.echoes.Add(new EchoProgress { id = "golem", level = 20, rank = "B" });
            var def = Progression.UnitDefOf(s, "kai");
            CollectionAssert.AreEqual(new[] { ForgePerk.Taunt }, def.perks);
            var setup = new BattleSetup { seed = 1 };
            setup.allies.Add(def);
            setup.enemies.Add(UnitDef.Monster("goblin", 1));
            Assert.IsTrue(new Battle(setup).Units.First(u => u.side == Side.Ally).guard, "Taunt makes the wearer a guard");

            // Cleave: basic attacks can set the target burning (50% chance, so try a few seeds).
            bool burned = false;
            for (int seed = 0; seed < 40 && !burned; seed++)
            {
                var cleave = new UnitDef { kind = UnitKind.Hunter, id = "kai", level = 10, perks = new List<ForgePerk> { ForgePerk.Cleave } };
                var setup2 = new BattleSetup { seed = seed };
                setup2.allies.Add(cleave);
                setup2.enemies.Add(UnitDef.Monster("golem", 10));
                var b = new Battle(setup2);
                var id = b.NextActor();
                while (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); id = b.NextActor(); }
                var ev = b.Act(new BattleAction(id, SkillSlot.Basic, "e0"));
                burned = ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Burn && e.unitId == "e0");
            }
            Assert.IsTrue(burned, "Cleave basic attacks apply Burn");
        }

        [Test]
        public void HowlPushesTurnMetersBackTwentyPercentMore()
        {
            // Lio's Volt Arrow pushes 20; with Howl it pushes 24, never a flat +20 on top.
            double best = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var lio = new UnitDef { kind = UnitKind.Hunter, id = "lio", level = 10, perks = new List<ForgePerk> { ForgePerk.Howl } };
                var setup = new BattleSetup { seed = seed };
                setup.allies.Add(lio);
                setup.enemies.Add(UnitDef.Monster("golem", 10));
                var b = new Battle(setup);
                var id = b.NextActor();
                while (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); id = b.NextActor(); }
                var ev = b.Act(new BattleAction(id, SkillSlot.Skill, "e0"));
                foreach (var e in ev.Where(e => e.type == EventType.TurnMeterPush))
                {
                    Assert.LessOrEqual(e.amountF, 0.24 + 1e-9, "Howl scales the push by 20%, it doesn't add a flat 20");
                    best = System.Math.Max(best, e.amountF);
                }
            }
            Assert.Greater(best, 0.20, "Howl pushes more than the base 20%");
        }

        [Test]
        public void WornWeaponsGrowAndEvolveWithBossStones()
        {
            var s = Progression.NewSave();
            var blade = s.inventory.First(g => g.equippedBy == "kai" && g.slot == GearSlot.Weapon);
            var before = Gear.ItemStats(blade).atk;
            Assert.IsNotNull(GearGrowth.Block(s, blade));
            var o = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(1));
            Assert.AreEqual(GameData.BreachLevel(0, 0), blade.growXp, "Item XP is the breach level");
            blade.growXp = GearGrowth.Thresholds[0];
            Assert.That(GearGrowth.Block(s, blade), Does.Contain("stone"));
            s.cleared = 3;
            var boss = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(2));
            Assert.AreEqual(GearGrowth.StonesPerBossWin + 1, boss.stones, "First boss clear gives an extra stone");
            int subs = blade.subs.Count;
            GearGrowth.Evolve(s, blade.id, new Rng(3));
            Assert.AreEqual(1, blade.stage);
            Assert.AreEqual(subs + 1, blade.subs.Count, "Evolving adds an extra stat");
            Assert.Greater(Gear.ItemStats(blade).atk, before);
            Assert.AreEqual(1, s.evolveStones);
            Assert.That(GearGrowth.Block(s, blade), Does.Contain("item XP"));
        }

        [Test]
        public void BreachesDropCoresThatInfuseAndSwapAWeapon()
        {
            var s = Progression.NewSave();
            var blade = s.inventory.First(g => g.equippedBy == "kai" && g.slot == GearSlot.Weapon);
            var armour = s.inventory.FirstOrDefault(g => g.slot != GearSlot.Weapon);
            Assert.That(Infusion.Block(s, blade, Affinity.Ember), Does.Contain("core"), "No cores yet");
            if (armour != null) Assert.That(Infusion.Block(s, armour, Affinity.Ember), Does.Contain("weapons"));

            s.cleared = 3;
            var boss = Progression.FinishBreach(s, 0, 3, Side.Ally, new Rng(2));
            Assert.AreEqual(Infusion.BossCores, boss.cores.Sum(), "A boss win drops two cores");
            Assert.AreEqual(Infusion.BossCores, s.cores.Sum());
            int drops = 0;
            for (int i = 0; i < 400; i++) drops += Infusion.Roll(new Rng(100 + i), false).Sum();
            Assert.That(drops, Is.InRange(140, 260), "About half of normal wins drop a core");

            s.cores = new[] { 0, 1, 1, 0 };
            Infusion.Infuse(s, blade.id, Affinity.Ember);
            Assert.AreEqual(Affinity.Ember, blade.infusion);
            Assert.AreEqual(0, Infusion.Cores(s, Affinity.Ember));
            Assert.AreEqual(Affinity.Ember, Progression.UnitDefOf(s, "kai").infusion, "The wearer's battle unit carries it");
            Assert.That(Infusion.Block(s, blade, Affinity.Ember), Does.Contain("Already"));
            Infusion.Infuse(s, blade.id, Affinity.Frost);
            Assert.AreEqual(Affinity.Frost, blade.infusion, "Infusion can be swapped");
            Assert.Throws<RulesException>(() => Infusion.Infuse(s, blade.id, Affinity.Storm), "Out of Storm cores");

            // Old saves load with no cores and nothing infused; a bad value on armour is cleared.
            s.cores = null;
            if (armour != null) armour.infusion = Affinity.Storm;
            Progression.Migrate(s);
            Assert.AreEqual(4, s.cores.Length);
            if (armour != null) Assert.AreEqual(Affinity.Surge, armour.infusion);
            Assert.AreEqual(Affinity.Frost, blade.infusion);
        }

        static Battle InfusedDuel(Affinity infusion, int seed = 7, int enemies = 2)
        {
            var setup = new BattleSetup { seed = seed };
            var me = UnitDef.Hunter("kai", 20);
            me.infusion = infusion;
            me.bonus = new StatBlock(100000, 0, 0, 0, 0);
            setup.allies.Add(me);
            for (int i = 0; i < enemies; i++) setup.enemies.Add(UnitDef.Monster("golem", 20));
            return new Battle(setup);
        }

        [Test]
        public void InfusedWeaponsBurnSlowAndChain()
        {
            List<BattleEvent> Basic(Battle b)
            {
                var id = b.NextActor();
                while (b.GetUnit(id).side != Side.Ally) { b.Act(b.AutoAction(id)); id = b.NextActor(); }
                return b.Act(new BattleAction(id, SkillSlot.Basic, "e0"));
            }
            // Storm: a single hit arcs to the second enemy for a quarter of the damage.
            var plainAll = Basic(InfusedDuel(Affinity.Surge));
            var plain = plainAll.Where(e => e.type == EventType.Damage).ToList();
            var storm = Basic(InfusedDuel(Affinity.Storm)).Where(e => e.type == EventType.Damage).ToList();
            Assert.AreEqual(plain.Count + 1, storm.Count, "Storm chains a second hit");
            Assert.AreEqual("e1", storm.Last().targetId);
            Assert.Less(storm.Last().amount, storm.First().amount, "The chained hit is smaller");

            // Frost: every hit pushes the target's turn meter back.
            var frost = Basic(InfusedDuel(Affinity.Frost));
            Assert.IsTrue(frost.Any(e => e.type == EventType.TurnMeterPush && e.targetId == "e0" && e.amountF > 0), "Frost slows the target");
            Assert.IsFalse(plainAll.Any(e => e.type == EventType.TurnMeterPush), "No push without Frost");

            // Ember: over a few hits, the target catches fire.
            var eb = InfusedDuel(Affinity.Ember, seed: 3, enemies: 1);
            var eev = Drive(eb, (bb, id) => new BattleAction(id, SkillSlot.Basic, "e0"),
                ev => ev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Burn && e.unitId == "e0"), 40);
            Assert.IsTrue(eev.Any(e => e.type == EventType.StatusAdded && e.status == StatusId.Burn && e.sourceId == "a0"), "Ember burns");
        }

        [Test]
        public void DuoHalvesLinkTwoDifferentTeammates()
        {
            var both = new List<string> { "lanterns:0", "lanterns:1" };
            Assert.IsEmpty(Resonance.Pair(new List<List<string>> { both, null }), "One hunter wearing both halves gets nothing");
            var links = Resonance.Pair(new List<List<string>> { new List<string> { "lanterns:0" }, null, new List<string> { "lanterns:1", "oath:1" } });
            Assert.AreEqual(1, links.Count);
            Assert.AreEqual(("lanterns", 0, 2), (links[0].duo.id, links[0].a, links[0].b));

            // Drops favour the missing half of a pair the player owns one side of.
            var s = Progression.NewSave();
            var first = Resonance.Roll(new Rng(4), s, 10, 0);
            Assert.AreEqual(Resonance.HalfSlots[first.duoHalf], first.slot);
            Assert.GreaterOrEqual(first.rarity, 2);
            s.inventory.Add(first);
            var second = Resonance.Roll(new Rng(9), s, 10, 0);
            Assert.AreEqual(first.duo, second.duo);
            Assert.AreEqual(1 - first.duoHalf, second.duoHalf);

            // Worn by two teammates, both halves show their partner; a bad save value is cleared.
            s.inventory.Add(second);
            s.team = new List<string> { "kai", "echo:wolf" }.Concat(s.team.Skip(2)).ToList();
            first.equippedBy = "kai";
            Assert.IsNull(Resonance.PartnerOf(s, first));
            Assert.AreEqual(new List<string> { first.duo + ":" + first.duoHalf }, Progression.UnitDefOf(s, "kai").duos);
            var junk = Gear.RollItem(new Rng(1), 5, slot: GearSlot.Helm);
            junk.duo = "lanterns";
            s.inventory.Add(junk);
            Progression.Migrate(s);
            Assert.IsNull(junk.duo, "A helm can't be a duo half");
            Assert.AreEqual(first.duo, second.duo);
        }

        [Test]
        public void DuoResonanceSurgesGuardsAndRallies()
        {
            Battle Pair(string duo, double crit = 0)
            {
                var setup = new BattleSetup { seed = 11 };
                var a = UnitDef.Hunter("kai", 20); a.duos = new List<string> { duo + ":0" }; a.bonus = new StatBlock(100000, 0, 0, 0, crit);
                var b = UnitDef.Hunter("doha", 20); b.duos = new List<string> { duo + ":1" }; b.bonus = new StatBlock(100000, 0, 0, 0, 0);
                setup.allies.Add(a); setup.allies.Add(b);
                setup.enemies.Add(UnitDef.Monster("golem", 20));
                return new Battle(setup);
            }
            // Twin Lanterns: Kai's guaranteed crit gives both partners turn meter.
            var cev = Drive(Pair("lanterns", 1), (bb, id) => new BattleAction(id, SkillSlot.Basic, "e0"),
                ev => ev.Any(e => e.type == EventType.Damage && e.sourceId == "a0"), 20);
            Assert.IsTrue(cev.Any(e => e.type == EventType.TurnMeterPush && e.sourceId == "a0" && e.targetId == "a1" && e.amountF < 0), "The partner surges");
            Assert.IsTrue(cev.Any(e => e.type == EventType.TurnMeterPush && e.sourceId == "a0" && e.targetId == "a0" && e.amountF < 0), "The critter surges");

            // Mirror Aegis: the same enemy hit lands softer on a linked partner.
            int Taken(Battle b) => Drive(b, (bb, id) => new BattleAction(id, SkillSlot.Basic, "e0"),
                ev => ev.Count(e => e.type == EventType.Damage && e.sourceId == "e0") >= 3, 60)
                .Where(e => e.type == EventType.Damage && e.sourceId == "e0").Take(3).Sum(e => e.amount);
            Assert.Less(Taken(Pair("aegis")), Taken(Pair("none")), "Guard Link cuts damage");

            // Warhorns: Kai's ultimate gives Doha turn meter.
            var rev = Drive(Pair("horns"), (bb, id) => ReadyOrBasic(bb, id, SkillSlot.Ultimate, "e0"),
                ev => ev.Any(e => e.type == EventType.Ultimate), 80);
            var ult = rev.FindLastIndex(e => e.type == EventType.Ultimate);
            Assert.IsTrue(rev.Skip(ult).Any(e => e.type == EventType.TurnMeterPush && e.amountF <= -Resonance.RallyCallMeter / 100 + 1e-9), "Rally Call fires");
        }

        [Test]
        public void ShardShopSellsHuntersBooksAndGear()
        {
            var s = Progression.NewSave();
            Assert.Throws<RulesException>(() => ShardShop.Buy(s, "book"), "No shards yet");
            s.shards = 2000;
            ShardShop.Buy(s, "book");
            Assert.AreEqual(1, s.skillBooks);
            Assert.AreEqual(2000 - ShardShop.Offer("book").price, s.shards);

            int items = s.inventory.Count;
            var crate = ShardShop.Buy(s, "crate", rng: new Rng(5));
            Assert.AreEqual(items + 1, s.inventory.Count);
            Assert.GreaterOrEqual(crate.item.rarity, 2, "The crate gives Epic or better");

            var pickS = ShardShop.Offer("pick-s");
            var choice = ShardShop.Choices(s, pickS).First();
            Assert.AreEqual(HunterRank.S, GameData.Hunters[choice].rank);
            Assert.Throws<RulesException>(() => ShardShop.Buy(s, "pick-s", "kai"), "Only hunters from the list");
            bool owned = s.Hunter(choice) != null;
            int stars = owned ? s.Hunter(choice).stars : 0;
            var r = ShardShop.Buy(s, "pick-s", choice);
            Assert.AreEqual(!owned, r.isNew);
            Assert.AreEqual(owned ? stars + 1 : 1, s.Hunter(choice).stars);

            // A hunter at max stars can't be bought again: it would only turn into shards.
            s.Hunter(choice).stars = Ascension.MaxStars;
            Assert.IsFalse(ShardShop.Choices(s, pickS).Contains(choice));
            Progression.Validate(s);
        }

        [Test]
        public void SkillBooksPayForAnUpgradeInsteadOfGold()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First(x => x.id != "kai");
            h.level = 20;
            s.gold = 0;
            Assert.AreEqual("No skill books", Progression.SkillUpgradeBlock(s, h.id, SkillSlot.Skill, useBook: true));
            s.skillBooks = 1;
            Progression.UpgradeSkill(s, h.id, SkillSlot.Skill, useBook: true);
            Assert.AreEqual(2, h.skillLevels[(int)SkillSlot.Skill]);
            Assert.AreEqual(0, s.skillBooks);
            Assert.AreEqual(0, s.gold);
        }

        [Test]
        public void OldSavesMigrateToAscension()
        {
            var s = Progression.NewSave();
            var h = s.hunters.First(x => x.id != "kai");
            h.look = null; h.stars = 9; s.shards = -4; s.skillBooks = -1;
            Progression.Migrate(s);
            Assert.AreEqual(Ascension.MaxStars, h.stars);
            Assert.AreEqual("", h.look);
            Assert.AreEqual(0, s.shards);
            Assert.AreEqual(0, s.skillBooks);
            h.stars = 4; h.look = Ascension.AwakenedLook;
            Progression.Migrate(s);
            Assert.AreEqual("", h.look, "Only awakened hunters keep the awakened look");
            Progression.Validate(s);
        }
        static PlayerSave Played(int cleared)
        {
            var s = Progression.NewSave();
            s.cleared = cleared; s.stats.recruits = cleared;
            return s;
        }

        [Test]
        public void FreshInstallTakesTheCloudCopy()
        {
            var local = Progression.NewSave();
            var cloud = Played(8);
            SaveSync.Stamp(cloud, "phone-a", 1000); SaveSync.MarkSynced(cloud, "p1");
            Assert.AreEqual(SyncChoice.KeepCloud, SaveSync.Choose(local, cloud));
            Assert.AreEqual(SyncChoice.KeepLocal, SaveSync.Choose(local, null));
        }

        [Test]
        public void OnlyTheSideThatMovedWins()
        {
            var a = Played(4);
            SaveSync.Stamp(a, "phone-a", 1000); SaveSync.MarkSynced(a, "p1");
            var cloud = Clone(a);
            Assert.AreEqual(SyncChoice.Same, SaveSync.Choose(a, cloud));

            a.cleared = 5; SaveSync.Stamp(a, "phone-a", 2000);
            Assert.AreEqual(SyncChoice.KeepLocal, SaveSync.Choose(a, cloud), "This phone played on: upload");

            var b = Clone(cloud); b.cleared = 6; SaveSync.Stamp(b, "phone-b", 3000);
            var stale = Clone(cloud);
            Assert.AreEqual(SyncChoice.KeepCloud, SaveSync.Choose(stale, b), "Another phone played on: download");
            Assert.AreEqual(SyncChoice.Ask, SaveSync.Choose(a, b), "Both played offline: the player picks");
        }

        [Test]
        public void SavesFromBeforeCloudSaveAreKeptOrAskedAbout()
        {
            var old = Played(10);
            var cloud = Played(2);
            SaveSync.Stamp(cloud, "phone-b", 1000); SaveSync.MarkSynced(cloud, "p1");
            Assert.AreEqual(SyncChoice.KeepLocal, SaveSync.Choose(old, cloud));
            var ahead = Played(20);
            SaveSync.Stamp(ahead, "phone-b", 1000); SaveSync.MarkSynced(ahead, "p1");
            Assert.AreEqual(SyncChoice.Ask, SaveSync.Choose(Played(1), ahead), "The cloud has more progress: ask");
            var other = Played(3); other.meta.playerId = "p2"; other.meta.syncedRevision = 1; other.meta.revision = 1;
            Assert.AreEqual(SyncChoice.KeepCloud, SaveSync.Choose(other, cloud), "Another account's save gives way");
        }

        [Test]
        public void MigrateRepairsSaveMeta()
        {
            var s = Progression.NewSave();
            s.meta = null;
            Progression.Migrate(s);
            Assert.IsNotNull(s.meta);
            s.meta.revision = 3; s.meta.syncedRevision = 9; s.meta.deviceId = null;
            Progression.Migrate(s);
            Assert.AreEqual(0, s.meta.syncedRevision);
            Assert.AreEqual("", s.meta.deviceId);
        }

        static PlayerSave Clone(PlayerSave s)
        {
            var c = Progression.NewSave();
            c.cleared = s.cleared; c.stats.recruits = s.stats.recruits;
            c.meta = new SaveMeta { revision = s.meta.revision, savedAt = s.meta.savedAt, deviceId = s.meta.deviceId, playerId = s.meta.playerId, syncedRevision = s.meta.syncedRevision };
            return c;
        }
        [Test]
        public void StatBreakdownAddsUpToTheTotal()
        {
            var s = Progression.NewSave();
            var rng = new Rng(7);
            for (int i = 0; i < 6; i++) { var it = Gear.RollItem(rng, 8); it.id = "g" + i; s.inventory.Add(it); }
            var hunter = s.hunters.First(h => h.id != "kai");
            hunter.level = 12; hunter.stars = 4;
            s.kai.level = 9; s.kai.statPoints = new StatPoints { str = 3, vit = 2, agi = 1 };
            foreach (var key in new[] { "kai", hunter.id })
            {
                Progression.AutoEquip(s, key);
                var p = StatDetail.Breakdown(s, key);
                var t = Progression.TotalStats(s, key);
                var sum = StatDetail.Values(p.total); var want = StatDetail.Values(t);
                for (int k = 0; k < 5; k++) Assert.AreEqual(want[k], sum[k], 1e-6, key + " " + StatDetail.Names[k]);
                Assert.AreEqual(Progression.Power(s, key), StatDetail.Power(t));
                var b = Progression.BaseStats(s, key);
                Assert.AreEqual(b.atk, p.withoutGear.atk, 1e-6);
            }
            Assert.Greater(StatDetail.Breakdown(s, hunter.id).stars.atk + StatDetail.Breakdown(s, hunter.id).stars.hp, 0);
            Assert.Greater(StatDetail.Breakdown(s, "kai").points.atk, 0);
        }

        [Test]
        public void SwappingAnItemShowsTheNewTotals()
        {
            var s = Progression.NewSave();
            var key = s.hunters.First(h => h.id != "kai").id;
            var weak = Gear.RollItem(new Rng(1), 1); weak.id = "weak"; weak.slot = GearSlot.Weapon; weak.rarity = 0; weak.subs.Clear();
            var strong = Gear.RollItem(new Rng(2), 20); strong.id = "strong"; strong.slot = GearSlot.Weapon; strong.rarity = 3; strong.subs.Clear();
            s.inventory.Add(weak); s.inventory.Add(strong);
            weak.equippedBy = key;
            var now = Progression.TotalStats(s, key);
            var with = StatDetail.WithItem(s, key, strong);
            Assert.Greater(with.atk, now.atk);
            Assert.AreEqual(now.hp, with.hp, 1e-6, "A weapon swap leaves health alone");
            var bare = StatDetail.WithoutSlot(s, key, GearSlot.Weapon);
            Assert.AreEqual(Progression.BaseStats(s, key).atk, bare.atk, 1e-6);
            strong.equippedBy = key; weak.equippedBy = "";
            Assert.AreEqual(Progression.TotalStats(s, key).atk, with.atk, 1e-6, "The preview matches equipping it");
        }

        static PlayerSave BareSave()
        {
            var s = Progression.NewSave();
            s.inventory.Clear(); s.echoes.Clear(); s.cores = new int[4];
            s.gold = 0; s.skillBooks = 0; s.evolveStones = 0; s.shards = 0; s.cleared = 0; s.stats.battles = 0;
            return s;
        }

        [Test]
        public void TipsShowInTeachingOrderOnceEach()
        {
            var s = BareSave();
            Assert.IsNull(Tips.Next(s), "Nothing to explain before anything drops");
            s.skillBooks = 1; s.cleared = 2;
            var item = Gear.RollItem(new Rng(3), 5); item.id = "loot"; s.inventory.Add(item);
            Assert.AreEqual("gear", Tips.Next(s).id, "Gear comes first even when later tips are unlocked");
            Tips.Mark(s, "gear");
            Assert.AreEqual("skills", Tips.Next(s).id);
            Tips.Mark(s, "skills"); Tips.Mark(s, "skills");
            Assert.AreEqual(1, s.tipsSeen.Count(x => x == "skills"), "Marking twice keeps one entry");
            Assert.AreNotEqual("gear", Tips.Next(s)?.id);
            Assert.IsFalse(Tips.All.Any(t => t.battle && Tips.Next(s) == t), "Battle tips never show in town");
        }

        [Test]
        public void TipsUnlockFromTheSave()
        {
            var s = BareSave();
            bool On(string id) => Tips.Get(id).unlocked(s);
            Assert.IsFalse(On("shop")); s.shards = Tips.ShopShards; Assert.IsTrue(On("shop"));
            Assert.IsFalse(On("infusion")); s.cores[(int)Affinity.Ember] = 1; Assert.IsTrue(On("infusion"));
            Assert.IsFalse(On("grow")); s.evolveStones = 1; Assert.IsTrue(On("grow"));
            Assert.IsFalse(On(Tips.TurnBar)); s.stats.battles = 1; Assert.IsTrue(On(Tips.TurnBar));
            var item = Gear.RollItem(new Rng(4), 5); item.id = "worn"; item.equippedBy = "kai"; s.inventory.Add(item);
            s.gold = Tips.EnhanceGold - 1; Assert.IsFalse(On("enhance"));
            s.gold = Tips.EnhanceGold; Assert.IsTrue(On("enhance"));
            Assert.IsFalse(On("gear"), "An equipped item needs no gear tip");
            Assert.AreEqual(Tips.All.Length, Tips.All.Select(t => t.id).Distinct().Count(), "Tip ids are unique");
        }

        [Test]
        public void HandbookKeepsSeenTipsAndResetBringsThemBack()
        {
            var s = BareSave();
            Assert.AreEqual(0, Tips.Handbook(s).Count);
            s.skillBooks = 1;
            Assert.AreEqual(new[] { "skills" }, Tips.Handbook(s).Select(t => t.id).ToArray());
            Tips.Mark(s, Tips.Statuses); Tips.Mark(s, "skills"); s.skillBooks = 0;
            CollectionAssert.AreEquivalent(new[] { "skills", Tips.Statuses }, Tips.Handbook(s).Select(t => t.id).ToArray(),
                "A seen tip stays readable after its unlock is spent");
            Tips.Reset(s);
            Assert.AreEqual(0, s.tipsSeen.Count);
            s.tipsSeen = new List<string> { "skills", "skills", "gone" };
            Progression.Migrate(s);
            Assert.AreEqual(new[] { "skills" }, s.tipsSeen.ToArray(), "Migrate drops unknown and repeated ids");
        }
}

    public class StashTests
    {
        static double Score(List<GearItem> worn)
        {
            double t = worn.Sum(i => (double)Gear.ItemScore(i) + (i.Equipped ? 0.5 : 0));
            foreach (var kv in GearSets.Count(worn))
            {
                if (kv.Value >= GearSets.TwoPiece) t += Gear.TwoPieceScore;
                if (kv.Value >= GearSets.FourPiece) t += Gear.FourPieceScore;
            }
            return t;
        }

        /// <summary>Tries every combination, for checking BestGear on small stashes.</summary>
        static double BruteForceBest(List<GearItem> items)
        {
            var bySlot = Gear.Slots.Select(sl => items.Where(i => i.slot == sl).ToList()).Where(l => l.Count > 0).ToList();
            double best = double.NegativeInfinity;
            var cur = new List<GearItem>();
            void Go(int i)
            {
                if (i == bySlot.Count) { best = System.Math.Max(best, Score(cur)); return; }
                foreach (var it in bySlot[i]) { cur.Add(it); Go(i + 1); cur.RemoveAt(cur.Count - 1); }
            }
            Go(0);
            return best;
        }

        static List<GearItem> Stash(int seed, int perSlot, int forgedPerSlot)
        {
            var rng = new Rng(seed);
            var sets = GearSets.All.Select(x => x.id).ToArray();
            var items = new List<GearItem>();
            int n = 0;
            foreach (var slot in Gear.Slots)
                for (int k = 0; k < perSlot; k++)
                {
                    var it = Gear.RollItem(rng, 5 + k % 20, slot: slot);
                    it.id = "g" + n++;
                    it.set = k % 3 == 0 ? "" : sets[k % sets.Length];
                    if (k < forgedPerSlot) it.forged = "goblin";
                    items.Add(it);
                }
            return items;
        }

        [Test]
        public void BestGearMatchesTryingEveryCombinationOnSmallStashes()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var items = Stash(seed, 3, seed % 2);
                var pick = Gear.BestGear(items);
                Assert.AreEqual(BruteForceBest(items), Score(pick), 1e-6, "seed " + seed);
                Assert.AreEqual(pick.Count, pick.Select(i => i.slot).Distinct().Count(), "One item per slot");
            }
        }

        [Test]
        public void BestGearStaysFastOnAHugeStash()
        {
            // The crash report: about 2,750 items after many repeat runs, with dozens of forged pieces per slot.
            var items = Stash(42, 430, 40);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var pick = Gear.BestGear(items);
            watch.Stop();
            Assert.Less(watch.ElapsedMilliseconds, 2000, "Auto-equip best finishes quickly");
            Assert.AreEqual(Gear.Slots.Length, pick.Count, "Every slot filled");
            Assert.AreEqual(pick.Count, pick.Select(i => i.slot).Distinct().Count(), "One item per slot");
        }

        static GearItem Plain(string id, GearSlot slot, int rarity, int level = 5) =>
            new GearItem { id = id, slot = slot, rarity = rarity, itemLevel = level, name = id };

        static PlayerSave FullSave(int extra = 0)
        {
            var s = Progression.NewSave();
            for (int i = 0; s.inventory.Count(g => !g.Equipped) < Progression.StashLimit + extra; i++)
                s.inventory.Add(Plain("fill" + i, GearSlot.Helm, 0));
            return s;
        }

        [Test]
        public void AFullStashTurnsDropsIntoGoldButKeepsSpecialPieces()
        {
            var s = FullSave();
            Assert.AreEqual(0, Progression.StashFree(s));
            int gold = s.gold, count = s.inventory.Count;
            var rare = Plain("rare", GearSlot.Boots, 1);
            var forged = Plain("forged", GearSlot.Weapon, 3); forged.forged = "goblin";
            var r = Progression.AddLoot(s, new[] { rare, forged });
            Assert.AreEqual(1, r.overflow);
            Assert.AreEqual(Gear.SalvageValue(rare), r.overflowGold);
            Assert.AreEqual(gold + Gear.SalvageValue(rare), s.gold, "The gold is paid");
            CollectionAssert.AreEqual(new[] { forged }, r.kept);
            Assert.AreEqual(count + 1, s.inventory.Count);
            Assert.IsFalse(s.inventory.Contains(rare));
        }

        [Test]
        public void WornGearDoesNotCountTowardTheStashLimit()
        {
            var s = Progression.NewSave();
            int worn = s.inventory.Count(g => g.Equipped);
            Assert.Greater(worn, 0, "Setup: the new save wears a starter blade");
            Assert.AreEqual(Progression.StashLimit - (s.inventory.Count - worn), Progression.StashFree(s));
        }

        [Test]
        public void DropsFillTheLastFreeSpacesThenOverflow()
        {
            var s = FullSave();
            s.inventory.RemoveAt(s.inventory.Count - 1);
            s.inventory.RemoveAt(s.inventory.Count - 1);
            var r = Progression.AddLoot(s, Enumerable.Range(0, 5).Select(i => Plain("d" + i, GearSlot.Ring, 0)));
            Assert.AreEqual(2, r.kept.Count);
            Assert.AreEqual(3, r.overflow);
        }

        [Test]
        public void AutoSalvageTakesOnlyNewDropsMatchingRarityAndSlot()
        {
            var s = Progression.NewSave();
            var old = Plain("old", GearSlot.Weapon, 0);
            s.inventory.Add(old);
            s.autoSalvage.SetRarity(0, true);
            s.autoSalvage.salvageUpgrades = true;
            foreach (var sl in Gear.Slots) s.autoSalvage.SetSlot(sl, sl == GearSlot.Weapon);
            var commonWeapon = Plain("cw", GearSlot.Weapon, 0);
            var rareWeapon = Plain("rw", GearSlot.Weapon, 1);
            var commonBoots = Plain("cb", GearSlot.Boots, 0);
            var locked = Plain("lk", GearSlot.Weapon, 0); locked.locked = true;
            var infused = Plain("inf", GearSlot.Weapon, 0); infused.stage = 1;
            var r = Progression.AddLoot(s, new[] { commonWeapon, rareWeapon, commonBoots, locked, infused });
            Assert.AreEqual(1, r.autoSalvaged);
            Assert.AreEqual(Gear.SalvageValue(commonWeapon), r.autoGold);
            CollectionAssert.AreEquivalent(new[] { rareWeapon, commonBoots, locked, infused }, r.kept);
            CollectionAssert.Contains(s.inventory, old, "Gear already in the stash is never touched");
            Assert.AreEqual(0, r.overflow);
        }

        [Test]
        public void AutoSalvageIsOffByDefaultAndNeverTakesRelics()
        {
            var s = Progression.NewSave();
            var r = Progression.AddLoot(s, new[] { Plain("c", GearSlot.Helm, 0) });
            Assert.AreEqual(0, r.autoSalvaged, "Off until a rarity is switched on");
            Assert.IsTrue(s.autoSalvage.SlotOn(GearSlot.Helm), "Slots start on");
            Assert.IsFalse(s.autoSalvage.SlotOn(GearSlot.Relic));
            for (int k = 0; k < 4; k++) s.autoSalvage.SetRarity(k, true);
            s.autoSalvage.salvageUpgrades = true;
            var relic = Relics.Roll(new Rng(3), 5, false, null);
            Assert.AreEqual(0, Progression.AddLoot(s, new[] { relic }).autoSalvaged);
        }

        [Test]
        public void AutoSalvageKeepsUpgradesByDefault()
        {
            var s = Progression.NewSave();
            s.autoSalvage.SetRarity(0, true);
            // Kai wears a weak starter blade, so a stronger Common weapon is an upgrade and is kept.
            var strong = Plain("strong", GearSlot.Weapon, 0, 30);
            Assert.IsTrue(Progression.IsUpgradeForTeam(s, strong));
            Assert.AreEqual(0, Progression.AddLoot(s, new[] { strong }).autoSalvaged);
            // Every team slot wears something better: a weak drop goes.
            foreach (var key in s.team.Where(k => k != ""))
            {
                var best = Plain("best-" + key, GearSlot.Helm, 3, 40); best.equippedBy = key;
                s.inventory.Add(best);
            }
            Assert.AreEqual(1, Progression.AddLoot(s, new[] { Plain("weak", GearSlot.Helm, 0, 1) }).autoSalvaged);
        }

        [Test]
        public void AHugeSaveMigratesWithNothingLost()
        {
            var s = FullSave(2150);
            s.autoSalvage = null;
            int count = s.inventory.Count;
            Progression.Migrate(s);
            Assert.AreEqual(count, s.inventory.Count);
            Assert.IsNotNull(s.autoSalvage);
            Assert.IsFalse(s.autoSalvage.Any);
            Assert.AreEqual(0, Progression.StashFree(s));
        }

        [Test]
        public void BulkSalvageBySlotOnlyTakesThatSlot()
        {
            var s = Progression.NewSave();
            s.inventory.Add(Plain("b1", GearSlot.Boots, 0));
            s.inventory.Add(Plain("b2", GearSlot.Boots, 1));
            s.inventory.Add(Plain("b3", GearSlot.Boots, 2));
            s.inventory.Add(Plain("h1", GearSlot.Helm, 0));
            var lk = Plain("b4", GearSlot.Boots, 0); lk.locked = true; s.inventory.Add(lk);
            var (n, _) = Progression.BulkSalvage(s, 1, GearSlot.Boots);
            Assert.AreEqual(2, n);
            CollectionAssert.AreEquivalent(new[] { "b3", "h1", "b4" }, s.inventory.Where(g => !g.Equipped).Select(g => g.id));
        }

        [Test]
        public void RepeatRunsReportGearTurnedIntoGold()
        {
            var s = Progression.NewSave();
            s.cleared = 4;
            var full = FullSave();
            s.inventory = full.inventory;
            s.inventory.Add(new GearItem { id = "kai-w", slot = GearSlot.Weapon, rarity = 3, itemLevel = 60, enhance = 10, equippedBy = "kai", name = "w" });
            var r = Progression.RepeatBreach(s, 0, 0, 10, 77);
            Assert.Greater(r.wins, 0, "Setup: Kai wins the first breach");
            Assert.AreEqual(0, r.loot.Count(g => !Progression.IsSpecial(g)), "No plain drop got into a full stash");
            Assert.Greater(r.overflow, 0, "Drops past the limit became gold");
            Assert.LessOrEqual(r.overflow, r.wins * Progression.MaxDropsPerRun(0, 0));
        }

        [Test]
        public void AutoEquipWithAPickWearsExactlyThatPick()
        {
            var s = Progression.NewSave();
            s.inventory.AddRange(Stash(5, 8, 1));
            var pick = Gear.BestGear(Progression.AutoEquipPool(s, "kai"));
            Progression.AutoEquip(s, "kai", pick);
            var worn = s.inventory.Where(i => i.equippedBy == "kai").ToList();
            CollectionAssert.AreEquivalent(pick, worn);
            // Running plain auto-equip again changes nothing.
            Progression.AutoEquip(s, "kai");
            CollectionAssert.AreEquivalent(pick, s.inventory.Where(i => i.equippedBy == "kai").ToList());
        }
    }

    public class EnergyTests
    {
        const long T0 = 1_800_000_000;
        const string Day1 = "2027-01-04", Day2 = "2027-01-05";

        [Test]
        public void ANewOrOldSaveStartsWithAFullMeter()
        {
            var s = Progression.NewSave();
            Assert.AreEqual(Energy.BaseCap, Energy.Amount(s, T0));
            var old = Progression.NewSave(); old.energy = null; Progression.Migrate(old);
            Assert.AreEqual(Energy.BaseCap, Energy.Amount(old, T0), "a save from before energy gets a full meter");
            s.cleared = Difficulties.Total;
            Assert.AreEqual(Energy.BaseCap + 5 * Energy.CapPerRank, Energy.Cap(s, T0), "S rank adds 10 to the cap");
        }

        [Test]
        public void EnergyComesBackOneEverySixMinutesUpToTheCap()
        {
            var s = Progression.NewSave();
            Energy.Tick(s, T0);
            s.energy.amount = 40;
            s.energy.lastTick = T0;
            Assert.AreEqual(40, Energy.Amount(s, T0 + 359));
            Assert.AreEqual(41, Energy.Amount(s, T0 + 360));
            Assert.AreEqual(Energy.SecondsPerPoint, Energy.SecondsToNext(s, T0 + 360));
            Assert.AreEqual(50, Energy.Amount(s, T0 + 3600));
            Assert.AreEqual(Energy.BaseCap, Energy.Amount(s, T0 + 30 * 86400), "a big jump forward gives at most a full meter");
            Assert.AreEqual(0, Energy.SecondsToNext(s, T0 + 30 * 86400));
        }

        [Test]
        public void AClockSetBackGivesNothingAndStartsTheTimerAgain()
        {
            var s = Progression.NewSave();
            Energy.Tick(s, T0);
            s.energy.amount = 10; s.energy.lastTick = T0;
            // The clock was a year ahead and is set right: nothing for the gap, then one point every six minutes as usual.
            long back = T0 - 365L * 86400;
            Assert.AreEqual(10, Energy.Amount(s, back));
            Assert.AreEqual(10, Energy.Amount(s, back + 100));
            Assert.AreEqual(11, Energy.Amount(s, back + 360));
            Assert.AreEqual(20, Energy.Amount(s, back + 3600));
            // Going back again and again gives nothing.
            for (int i = 1; i <= 20; i++) Assert.AreEqual(20, Energy.Amount(s, back - i * 3600));
        }

        [Test]
        public void ReplaysCostEnergyAndFirstClearsAreFree()
        {
            Assert.AreEqual(5, Energy.Cost(0, 0));
            Assert.AreEqual(7, Energy.Cost(0, 3), "a boss costs 2 more");
            Assert.AreEqual(13, Energy.Cost(6, 3));
            var s = Progression.NewSave();
            Energy.Tick(s, T0);
            var first = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(1), Day1, T0);
            Assert.AreEqual(0, first.energySpent);
            Assert.AreEqual(Energy.BaseCap, Energy.Amount(s, T0));
            var again = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(2), Day1, T0);
            Assert.AreEqual(5, again.energySpent);
            Assert.AreEqual(Energy.BaseCap - 5, Energy.Amount(s, T0));
            var lost = Progression.FinishBreach(s, 0, 0, Side.Enemy, new Rng(3), Day1, T0);
            Assert.AreEqual(1, lost.energySpent, "a lost replay costs only 1");
            Assert.AreEqual(Energy.BaseCap - 6, Energy.Amount(s, T0));
            Assert.AreEqual(Energy.BaseCap - 5, Energy.Amount(s, T0 + 360), "spending from a full meter starts the timer");
        }

        [Test]
        public void ReplaysPayNoCrystalsButFirstClearsStillDo()
        {
            Assert.AreEqual(0, Breach.Rewards(28, false).crystals);
            Assert.AreEqual((50 + 12 * 28) * 3, Breach.Rewards(28, true).crystals);
            Assert.Greater(Breach.Rewards(28, false).gold, 0);
            var s = Progression.NewSave();
            Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(1), null, T0);
            int c = s.crystals;
            var o = Progression.FinishBreach(s, 0, 0, Side.Ally, new Rng(2), null, T0);
            Assert.AreEqual(0, o.crystals);
            Assert.AreEqual(c, s.crystals);
        }

        [Test]
        public void RepeatChecksEnergyForEveryRunAndTakesIt()
        {
            var s = Progression.NewSave();
            s.cleared = 1;
            Energy.Tick(s, T0);
            s.energy.amount = 24;
            Assert.AreEqual(4, Progression.RunsAffordable(s, 0, 0, T0));
            var ex = Assert.Throws<RulesException>(() => Progression.RepeatBreach(s, 0, 0, 5, 42, null, null, T0));
            StringAssert.Contains("energy", ex.Message);
            var r = Progression.RepeatBreach(s, 0, 0, 4, 42, null, null, T0);
            Assert.AreEqual(4, r.wins);
            Assert.AreEqual(20, r.energySpent);
            Assert.AreEqual(4, Energy.Amount(s, T0));
            Assert.AreEqual(0, r.crystals, "replays pay no crystals");
            Assert.Throws<RulesException>(() => Progression.RepeatBreach(s, 0, 0, 11, 1, null, null, T0));
        }

        [Test]
        public void RefillsCost50Then100Then150UpToTenADay()
        {
            var s = Progression.NewSave(crystals: 5000);
            Energy.Tick(s, T0);
            s.energy.amount = 0;
            Assert.AreEqual(50, Energy.RefillPrice(s, Day1));
            Assert.AreEqual(Energy.BaseCap, Energy.Refill(s, Day1, T0));
            Assert.AreEqual(4950, s.crystals);
            Assert.AreEqual(100, Energy.RefillPrice(s, Day1));
            Energy.Refill(s, Day1, T0);
            Assert.AreEqual(2 * Energy.BaseCap, Energy.Amount(s, T0), "refills go past the cap");
            Assert.AreEqual(150, Energy.RefillPrice(s, Day1));
            for (int i = 2; i < Energy.MaxRefillsPerDay; i++) Energy.Refill(s, Day1, T0);
            Assert.AreEqual(Energy.MaxStored, Energy.Amount(s, T0), "stored energy stops at 999");
            s.energy.amount = 0;
            Assert.AreEqual(0, Energy.RefillsLeft(s, Day1));
            Assert.Throws<RulesException>(() => Energy.Refill(s, Day1, T0));
            Assert.AreEqual(50, Energy.RefillPrice(s, Day2), "prices reset the next day");
            var poor = Progression.NewSave(crystals: 40);
            Assert.Throws<RulesException>(() => Energy.Refill(poor, Day1, T0));
        }

        [Test]
        public void FreeRefillsComeFromTheChestAndDaySevenAndCostNothing()
        {
            var s = Progression.NewSave();
            for (int d = 0; d < LoginRewards.Days; d++) LoginRewards.Claim(s, "2027-02-0" + (d + 1));
            Assert.AreEqual(1, s.energy.freeRefills, "day 7 of the login calendar gives one");
            StringAssert.Contains("energy refill", LoginRewards.Cycle[6].Label);
            Energy.Tick(s, T0);
            s.energy.amount = 3;
            int crystals = s.crystals;
            Energy.Refill(s, Day1, T0, free: true);
            Assert.AreEqual(3 + Energy.BaseCap, Energy.Amount(s, T0));
            Assert.AreEqual(crystals, s.crystals);
            Assert.AreEqual(0, s.energy.freeRefills);
            Assert.AreEqual(Energy.MaxRefillsPerDay, Energy.RefillsLeft(s, Day1), "free refills don't use up paid ones");
            Assert.Throws<RulesException>(() => Energy.Refill(s, Day1, T0, free: true));
        }

        [Test]
        public void TheShardShopTonicGivesThirtyEnergyTwiceADay()
        {
            var s = Progression.NewSave();
            s.shards = 100;
            Energy.Tick(s, T0);
            s.energy.amount = 0;
            ShardShop.Buy(s, "tonic", null, null, Day1, T0);
            Assert.AreEqual(Energy.TonicEnergy, Energy.Amount(s, T0));
            Assert.AreEqual(100 - Energy.TonicShards, s.shards);
            ShardShop.Buy(s, "tonic", null, null, Day1, T0);
            Assert.Throws<RulesException>(() => ShardShop.Buy(s, "tonic", null, null, Day1, T0));
            Assert.AreEqual(100 - 2 * Energy.TonicShards, s.shards, "a refused tonic takes no shards");
            ShardShop.Buy(s, "tonic", null, null, Day2, T0);
            Assert.AreEqual(3 * Energy.TonicEnergy, Energy.Amount(s, T0));
        }

        [Test]
        public void ExtraLadderTicketsCost50AndStopAtFiveADay()
        {
            var s = Progression.NewSave(crystals: 1000);
            s.cleared = Ladder.UnlockCleared;
            Ladder.State(s, Day1).tickets = 0;
            Ladder.BuyTicket(s, Day1);
            Assert.AreEqual(1, Ladder.State(s, Day1).tickets);
            Assert.AreEqual(950, s.crystals);
            for (int i = 1; i < Ladder.ExtraTicketsPerDay; i++) Ladder.BuyTicket(s, Day1);
            Assert.Throws<RulesException>(() => Ladder.BuyTicket(s, Day1));
            Assert.AreEqual(Ladder.ExtraTicketsPerDay, Ladder.ExtraTicketsLeft(s, Day2), "the limit resets the next day");
            Assert.Throws<RulesException>(() => Ladder.BuyTicket(Progression.NewSave(crystals: 1000), Day1), "locked before the arena opens");
        }

        [Test]
        public void TheMonthlyPassIsOffUntilPaymentsExist()
        {
            var s = Progression.NewSave();
            Assert.IsFalse(MonthlyPass.Enabled);
            Assert.Throws<RulesException>(() => MonthlyPass.Grant(s, T0));
            Assert.IsFalse(MonthlyPass.Active(s, T0));
            Assert.AreEqual(10, Progression.MaxRepeat(s, T0));
            CollectionAssert.AreEqual(Progression.RepeatCounts, Progression.RepeatChoices(s, T0));
        }

        [Test]
        public void TheMonthlyPassRulesWorkOnceSwitchedOn()
        {
            MonthlyPass.Enabled = true;
            try
            {
                var s = Progression.NewSave();
                int c = s.crystals;
                MonthlyPass.Grant(s, T0);
                Assert.AreEqual(c + MonthlyPass.BonusCrystals, s.crystals);
                Assert.AreEqual(30, MonthlyPass.DaysLeft(s, T0));
                Assert.AreEqual(Energy.BaseCap + MonthlyPass.CapBonusAmount, Energy.Cap(s, T0));
                Assert.AreEqual(MonthlyPass.RepeatMax, Progression.MaxRepeat(s, T0));
                CollectionAssert.Contains(Progression.RepeatChoices(s, T0), 20);
                MonthlyPass.Claim(s, Day1, T0);
                Assert.AreEqual(c + MonthlyPass.BonusCrystals + MonthlyPass.DailyCrystals, s.crystals);
                Assert.AreEqual(1, s.energy.freeRefills);
                Assert.Throws<RulesException>(() => MonthlyPass.Claim(s, Day1, T0));
                MonthlyPass.Grant(s, T0 + 10 * MonthlyPass.DaySeconds);
                Assert.AreEqual(60, MonthlyPass.DaysLeft(s, T0), "buying again before it runs out adds 30 days to the end");
                Assert.IsFalse(MonthlyPass.Active(s, T0 + 61 * MonthlyPass.DaySeconds));
                Assert.AreEqual(Energy.BaseCap, Energy.Cap(s, T0 + 61 * MonthlyPass.DaySeconds));
            }
            finally { MonthlyPass.Enabled = false; }
        }
    }

    public class ExpeditionTests
    {
        const long T0 = 1_800_000_000;

        static PlayerSave WithBench()
        {
            var s = Progression.NewSave(crystals: 500);
            s.cleared = 8;
            s.hunters.Add(new HunterProgress { id = "aya" });
            s.hunters.Add(new HunterProgress { id = "toma" });
            s.hunters.Add(new HunterProgress { id = "lio" });
            s.hunters.Add(new HunterProgress { id = "pip" });
            return s;
        }

        [Test]
        public void OnlyBenchedHuntersCanGoAndNotBeforeTheFirstDistrict()
        {
            var s = WithBench();
            s.cleared = 3;
            Assert.IsNotNull(Expeditions.StartBlock(s, "aya", 2, T0), "locked before breach 4");
            s.cleared = 8;
            Assert.IsNull(Expeditions.StartBlock(s, "aya", 2, T0));
            Assert.IsNotNull(Expeditions.StartBlock(s, "aya", 3, T0), "only 2, 4 or 8 hours");
            Assert.IsNotNull(Expeditions.StartBlock(s, "kai", 2, T0), "Kai stays with the guild");
            Assert.IsNotNull(Expeditions.StartBlock(s, "eira", 2, T0), "a hunter you don't own");
            Progression.SetTeam(s, new List<string> { "kai", "aya", "", "" });
            Assert.IsNotNull(Expeditions.StartBlock(s, "aya", 2, T0), "on the team");
            CollectionAssert.DoesNotContain(Expeditions.Bench(s), "aya");
        }

        [Test]
        public void ThreeTripsAtOnceAndAwayHuntersCantJoinTheTeam()
        {
            var s = WithBench();
            Expeditions.Start(s, "aya", 2, T0);
            Expeditions.Start(s, "toma", 4, T0);
            Expeditions.Start(s, "lio", 8, T0);
            Assert.Throws<RulesException>(() => Expeditions.Start(s, "pip", 2, T0), "all three slots in use");
            Assert.Throws<RulesException>(() => Expeditions.Start(s, "aya", 2, T0), "already away");
            Assert.Throws<RulesException>(() => Progression.SetTeam(s, new List<string> { "kai", "aya", "", "" }));
            Assert.AreEqual(3, Expeditions.Slots(s, T0));
        }

        [Test]
        public void ATripPaysWhenItIsBackAndScalesWithLength()
        {
            var s = WithBench();
            int gold = s.gold, stones = s.evolveStones, books = s.skillBooks;
            Expeditions.Start(s, "aya", 8, T0);
            Assert.Throws<RulesException>(() => Expeditions.Collect(s, "aya", T0 + 8 * 3600 - 1), "not back yet");
            Assert.AreEqual(0, Expeditions.ReadyCount(s, T0 + 8 * 3600 - 1));
            Assert.AreEqual(1, Expeditions.ReadyCount(s, T0 + 8 * 3600));
            var r = Expeditions.Collect(s, "aya", T0 + 8 * 3600);
            Assert.AreEqual(gold + r.gold, s.gold);
            Assert.AreEqual(stones + 2, s.evolveStones);
            Assert.AreEqual(books + 1, s.skillBooks);
            Assert.AreEqual(4, Infusion.Cores(s, Affinity.Frost), "Aya is Frost, so Frost cores");
            Assert.IsTrue(s.Hunter("aya").level > 1, "the hunter earns XP");
            Assert.IsFalse(Expeditions.Away(s, "aya"));
            var two = Expeditions.Preview("toma", 2, 8);
            var eight = Expeditions.Preview("toma", 8, 8);
            Assert.AreEqual(two.gold * 4, eight.gold);
            Assert.AreEqual(0, two.stones); Assert.AreEqual(0, two.books); Assert.AreEqual(1, two.coreCount);
            Assert.Greater(Expeditions.Preview("toma", 2, 20).gold, two.gold, "further in pays more");
            Assert.AreEqual(Affinity.Ember, Expeditions.CoreType("toma"));
        }

        [Test]
        public void ReturnNowCostsACrystalPerTwoMinutesLeft()
        {
            var s = WithBench();
            var t = Expeditions.Start(s, "aya", 2, T0);
            Assert.AreEqual(60, Expeditions.ReturnNowCost(t, T0), "2 hours = 60 crystals");
            Assert.AreEqual(1, Expeditions.ReturnNowCost(t, T0 + 2 * 3600 - 1));
            // Its own trip: a clock set back starts a trip again from then.
            var other = WithBench();
            Assert.AreEqual(60, Expeditions.ReturnNowCost(Expeditions.Start(other, "aya", 2, T0), T0 - 5000), "a clock set back never costs more");
            s.crystals = 10;
            Assert.Throws<RulesException>(() => Expeditions.ReturnNow(s, "aya", T0 + 60));
            Assert.IsTrue(Expeditions.Away(s, "aya"), "a refused return leaves the trip running");
            s.crystals = 100;
            var r = Expeditions.ReturnNow(s, "aya", T0 + 600);
            Assert.AreEqual(55, r.crystalsPaid);
            Assert.AreEqual(45, s.crystals);
            Assert.IsFalse(Expeditions.Away(s, "aya"));
        }

        [Test]
        public void CollectAllAndMigrateTidyUp()
        {
            var s = WithBench();
            Expeditions.Start(s, "aya", 2, T0);
            Expeditions.Start(s, "toma", 8, T0);
            Assert.AreEqual(1, Expeditions.CollectAll(s, T0 + 3 * 3600).Count);
            Assert.IsTrue(Expeditions.Away(s, "toma"));
            s.expeditions.trips.Add(new ExpeditionTrip { hunterId = "nobody", hours = 2 });
            s.expeditions.trips.Add(new ExpeditionTrip { hunterId = "toma", hours = 2 });
            Progression.Migrate(s);
            Assert.AreEqual(1, s.expeditions.trips.Count, "unknown hunters and doubles are dropped");
            var old = Progression.NewSave(); old.expeditions = null; Progression.Migrate(old);
            Assert.IsNotNull(old.expeditions);
        }

        [Test]
        public void ThePassAddsAFourthSlot()
        {
            var s = WithBench();
            MonthlyPass.Enabled = true;
            try
            {
                MonthlyPass.Grant(s, T0);
                Assert.AreEqual(4, Expeditions.Slots(s, T0));
                Expeditions.Start(s, "aya", 2, T0); Expeditions.Start(s, "toma", 2, T0);
                Expeditions.Start(s, "lio", 2, T0); Expeditions.Start(s, "pip", 2, T0);
            }
            finally { MonthlyPass.Enabled = false; }
        }
    }
}

namespace Ranksurge.Tests
{
    /// <summary>Kai's one rank comes from the bosses beaten, never his level (plans/2026-12-24-kai-rank-follows-story.md).</summary>
    public class KaiRankTests
    {
        const int B = GameData.BreachesPerDistrict;

        [Test]
        public void EachRankWaitsForItsBoss()
        {
            Assert.AreEqual("E", GameData.KaiRank(0));
            Assert.AreEqual("E", GameData.KaiRank(1), "the first stage alone gives no rank");
            Assert.AreEqual("E", GameData.KaiRank(B - 1), "Goblin Warlord not beaten");
            Assert.AreEqual("D", GameData.KaiRank(B));
            Assert.AreEqual("D", GameData.KaiRank(2 * B - 1), "Moonfang Alpha not beaten");
            Assert.AreEqual("C", GameData.KaiRank(2 * B));
            Assert.AreEqual("B", GameData.KaiRank(3 * B));
            Assert.AreEqual("A", GameData.KaiRank(4 * B));
            Assert.AreEqual("A", GameData.KaiRank(5 * B), "the Crimson Warlord adds to the A look");
            Assert.AreEqual("A", GameData.KaiRank(7 * B - 1), "S waits for the Eclipse Wyrm in Hollow Sun");
            Assert.AreEqual("S", GameData.KaiRank(7 * B));
        }

        [Test]
        public void ThroughTheWholeStoryOnlyBossWinsRankKaiUp()
        {
            var s = Progression.NewSave();
            s.kai.level = 60; // far past every old level threshold
            var ups = new List<string>();
            for (int d = 0; d < GameData.Districts.Length; d++)
                for (int b = 0; b < B; b++)
                {
                    var o = Progression.FinishBreach(s, d, b, Side.Ally, new Rng(d * 10 + b));
                    if (o.rankBefore != o.rankAfter) ups.Add($"{GameData.Districts[d].bossName}:{b + 1} {o.rankBefore}>{o.rankAfter}");
                }
            CollectionAssert.AreEqual(new[]
            {
                "Goblin Warlord:4 E>D", "Moonfang Alpha:4 D>C", "Hive Knight:4 C>B", "Iron Colossus:4 B>A", "Eclipse Wyrm:4 A>S",
            }, ups);
        }

        [Test]
        public void LosingToABossOrReplayingItNeverRanksHimUp()
        {
            var s = Progression.NewSave();
            for (int b = 0; b < B - 1; b++) Progression.FinishBreach(s, 0, b, Side.Ally, new Rng(b));
            var lost = Progression.FinishBreach(s, 0, B - 1, Side.Enemy, new Rng(9));
            Assert.AreEqual("E", lost.rankAfter);
            Progression.FinishBreach(s, 0, B - 1, Side.Ally, new Rng(9));
            var again = Progression.FinishBreach(s, 0, B - 1, Side.Ally, new Rng(10));
            Assert.AreEqual("D", again.rankBefore);
            Assert.AreEqual("D", again.rankAfter);
        }
    }
}

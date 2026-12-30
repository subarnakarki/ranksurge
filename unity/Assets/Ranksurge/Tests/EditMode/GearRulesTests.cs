using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>Item ranks, what counts as better, selling and moving gear (plans/2026-12-24-team-and-gear-build.md).</summary>
    public class GearRulesTests
    {
        static int _n;
        static GearItem Piece(GearSlot slot, int rarity = 3, int level = 10, string set = "", string on = "", params (SubStat stat, double value)[] subs)
        {
            var g = new GearItem { id = "t" + ++_n, slot = slot, rarity = rarity, itemLevel = level, name = "Rift-forged Test", set = set, equippedBy = on };
            foreach (var (stat, value) in subs) g.subs.Add(new SubRoll { stat = stat, value = value });
            return g;
        }

        static PlayerSave Save(params string[] hunters)
        {
            var s = Progression.NewSave();
            s.inventory.Clear();
            foreach (var h in hunters) if (!Progression.Owns(s, h)) s.hunters.Add(new HunterProgress { id = h, level = 20 });
            return s;
        }

        static readonly (SubStat, double)[] Best = { (SubStat.AtkPct, 8), (SubStat.Crit, 0.05), (SubStat.HpPct, 8) };
        static readonly (SubStat, double)[] Worst = { (SubStat.AtkPct, 3), (SubStat.Crit, 0.02), (SubStat.HpPct, 3) };
        static readonly (SubStat, double)[] Middling = { (SubStat.AtkPct, 5), (SubStat.Crit, 0.03), (SubStat.HpPct, 5) };

        // ---------- ranks ----------

        [Test]
        public void RankIsHowHighTheExtraStatsRolled()
        {
            Assert.AreEqual(ItemGrade.S, ItemRank.Of(Piece(GearSlot.Helm, subs: Best)));
            Assert.AreEqual(ItemGrade.D, ItemRank.Of(Piece(GearSlot.Helm, subs: Worst)));
            Assert.AreEqual(ItemGrade.C, ItemRank.Of(Piece(GearSlot.Helm, subs: Middling)));
            Assert.AreEqual(ItemGrade.None, ItemRank.Of(Piece(GearSlot.Helm, 0)));
            Assert.AreEqual(ItemGrade.D, ItemRank.ForSelling(Piece(GearSlot.Helm, 0)), "a Common sells with the lowest rank");
            Assert.IsTrue(ItemRank.IsBest(new SubRoll { stat = SubStat.Spd, value = 4 }));
            Assert.IsFalse(ItemRank.IsBest(new SubRoll { stat = SubStat.Spd, value = 3 }));
        }

        [Test]
        public void EveryDropRollsInsideTheRanges()
        {
            var rng = new Rng(11);
            var drops = Enumerable.Range(0, 500).SelectMany(_ => Gear.RollLoot(rng, 30, new[] { true }, "Test", 3)).ToList();
            foreach (var r in drops.SelectMany(g => g.subs))
            {
                var (min, max) = ItemRank.Range(r.stat);
                Assert.GreaterOrEqual(r.value, min - 1e-9, r.stat.ToString());
                Assert.LessOrEqual(r.value, max + 1e-9, r.stat.ToString());
            }
            Assert.IsTrue(drops.Any(g => ItemRank.Of(g) == ItemGrade.S) && drops.Any(g => ItemRank.Of(g) == ItemGrade.D));
        }

        [Test]
        public void EnhancingKeepsTheRank()
        {
            var g = Piece(GearSlot.Boots, subs: Middling);
            var before = ItemRank.Of(g);
            g.enhance = Gear.MaxEnhance;
            Assert.AreEqual(before, ItemRank.Of(g));
        }

        // ---------- better or weaker ----------

        [Test]
        public void GainCountsScoresAndSetBonuses()
        {
            var worn = new[]
            {
                Piece(GearSlot.Weapon, set: "rail"), Piece(GearSlot.Armor, set: "rail"), Piece(GearSlot.Boots, set: "rail"), Piece(GearSlot.Helm, set: "storm"),
            };
            var fit = new GearFit(worn);
            var fourth = Piece(GearSlot.Helm, set: "rail");
            Assert.AreEqual(Gear.FourPieceScore, fit.Gain(fourth), 1e-6, "the same piece in the set completes four");
            Assert.AreEqual(-Gear.TwoPieceScore, new GearFit(worn.Take(2)).Gain(Piece(GearSlot.Weapon)), 1e-6, "breaking a pair costs its bonus");
            Assert.AreEqual(Gear.ItemScore(fourth, GearWorth.Anyone), new GearFit(new GearItem[0]).Gain(fourth), 1e-6, "an empty slot gains the whole piece");
            Assert.AreEqual(0, fit.Gain(worn[0]), "what is already on changes nothing");
            Assert.AreEqual("Better", GearFit.Words(50));
            Assert.AreEqual("About the same", GearFit.Words(-2));
            Assert.AreEqual("Weaker", GearFit.Words(-50));
        }

        [Test]
        public void PercentStatsAreWorthMoreToAStrongerHunter()
        {
            var roll = Piece(GearSlot.Helm, level: 1, subs: new[] { (SubStat.AtkPct, 8.0) }); var flat = Piece(GearSlot.Helm, level: 1);
            double At(int level) { var to = new GearWorth(GameData.HunterStats("haru", level)); return Gear.ItemScore(roll, to) - Gear.ItemScore(flat, to); }
            var own = GameData.HunterStats("haru", 72);
            Assert.AreEqual(own.atk * 0.08 * 3, At(72), 1e-6, "8% attack is worth the attack it adds, at 3 points each");
            Assert.Greater(At(72), At(5) * 3);
        }

        [Test]
        public void BetterAgreesWithWhatAutoEquipPicks()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var s = Save("haru"); s.Hunter("haru").level = 6 * seed; var rng = new Rng((uint)seed);
                for (int i = 0; i < 60; i++) { var g = Gear.RollItem(rng, 1 + i % (6 * seed)); g.id = "g" + i; s.inventory.Add(g); }
                Progression.AutoEquip(s, "haru");
                var fit = new GearFit(s, "haru");
                foreach (var g in s.inventory.Where(g => !g.Equipped)) Assert.LessOrEqual(fit.Gain(g), 0.51, $"seed {seed}: one swap should not beat the best set");
            }
        }

        [Test]
        public void DressingTheTeamNeverTakesGearFromOthersAndLeavesNothingBetter()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var s = Save("haru", "toma", "mina", "yuna"); var rng = new Rng((uint)seed);
                Progression.SetTeam(s, new[] { "kai", "haru", "toma", "" });
                for (int i = 0; i < 80; i++) { var g = Gear.RollItem(rng, 1 + i % 20); g.id = "g" + i; g.equippedBy = ""; s.inventory.Add(g); }
                Progression.AutoEquip(s, "yuna"); // not in the team
                var hers = Progression.GearOf(s, "yuna").Select(g => g.id).OrderBy(x => x).ToList();
                var before = s.inventory.ToDictionary(g => g.id, g => g.equippedBy);
                var undo = new WornGear(s);

                Assert.IsTrue(Progression.TeamHasBetterGear(s));
                Assert.AreEqual(3, Progression.DressTeam(s), $"seed {seed}: all three had nothing on");
                CollectionAssert.AreEqual(hers, Progression.GearOf(s, "yuna").Select(g => g.id).OrderBy(x => x).ToList(), "gear somebody wears is never taken");
                Assert.IsFalse(s.inventory.Any(g => g.equippedBy == "mina"), "only the team is dressed");
                foreach (var key in new[] { "kai", "haru", "toma" })
                    Assert.IsFalse(Progression.GearOf(s, key).GroupBy(g => g.slot).Any(x => x.Count() > 1), $"seed {seed}: {key} wears two in one place");
                Assert.IsFalse(Progression.TeamHasBetterGear(s), $"seed {seed}: the button must go away once it was used");
                Assert.AreEqual(0, Progression.DressTeam(s));

                undo.Restore(s);
                foreach (var g in s.inventory) Assert.AreEqual(before[g.id], g.equippedBy);
            }
        }

        [Test]
        public void ASwapOfWholeSetsIsCountedTogetherAndSaysWhy()
        {
            GearItem[] Four(string set, int level) => new[] { GearSlot.Weapon, GearSlot.Armor, GearSlot.Boots, GearSlot.Helm }.Select(x => Piece(x, level: level, set: set)).ToArray();
            var old = Four("rail", 10); var fresh = Four("rift", 14);
            var fit = new GearFit(old);
            Assert.AreEqual(fresh.Sum(g => Gear.ItemScore(g, GearWorth.Anyone)) - old.Sum(g => Gear.ItemScore(g, GearWorth.Anyone)), fit.Gain(fresh), 1e-6, "one full set for another: only the pieces differ");
            Assert.Less(fresh.Sum(g => fit.Gain(g)), fit.Gain(fresh), "one at a time each only breaks the old set");
            Assert.IsNotNull(fit.Why(fresh));
            Assert.IsNull(fit.Why(old), "nothing changes");
        }

        [Test]
        public void EvolutionAndPowersAreNotCalledASet()
        {
            GearItem[] Four(string set) => new[] { GearSlot.Weapon, GearSlot.Armor, GearSlot.Boots, GearSlot.Helm }.Select(x => Piece(x, set: set)).ToArray();
            var fit = new GearFit(Four("rail"));
            var evolved = Four("rift"); evolved[0].stage = 1;
            Assert.AreEqual("it is further evolved", fit.Why(evolved));
            var forged = Four("rift"); forged[0].forged = "colossus";
            Assert.AreEqual("it has the stronger power", fit.Why(forged));
            Assert.AreEqual("it is less evolved", new GearFit(evolved).Why(Piece(GearSlot.Weapon, set: "rift")));
            Assert.AreEqual("it completes more of a set", new GearFit(Four("rail").Take(3)).Why(Piece(GearSlot.Helm, rarity: 0, level: 1, set: "rail")));
        }

        [Test]
        public void EveryRealSuggestionSaysWhy()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var s = Save("haru"); s.Hunter("haru").level = 6 * seed; var rng = new Rng((uint)seed);
                void Find(int n, int level) { for (int i = 0; i < n; i++) { var g = Gear.RollItem(rng, level); g.id = $"g{level}-{i}"; s.inventory.Add(g); } }
                Find(40, 3 * seed); Progression.AutoEquip(s, "haru"); Find(40, 6 * seed);
                var fit = new GearFit(s, "haru"); var best = Progression.BestGear(s, "haru");
                string why = fit.Why(best);
                if (fit.Gain(best) > GearFit.Near) Assert.IsNotNull(why, $"seed {seed}");
                Assert.GreaterOrEqual(fit.Gain(best), -0.51, $"seed {seed}: the best set is never worse than what is on");
                if (why == null || !why.EndsWith(" matters most")) continue;
                StatBlock With(IEnumerable<GearItem> on) => Gear.GearBonus(Progression.BaseStats(s, "haru"), on);
                var was = With(Progression.GearOf(s, "haru")); var now = With(best); string stat = why.Replace(" matters most", "");
                double up = stat == "health" ? now.hp - was.hp : stat == "attack" ? now.atk - was.atk : stat == "defense" ? now.def - was.def : stat == "speed" ? now.spd - was.spd : now.crit - was.crit;
                Assert.Greater(up, 0, $"seed {seed}: says {stat} matters most, so it must go up");
            }
        }

        [Test]
        public void AnOldRuleWithEveryKindOfGearOffIsOff()
        {
            var s = Save();
            s.autoSalvage = new AutoSalvage { rarities = 0b0011 };
            foreach (var x in SellRule.Slots) s.autoSalvage.SetSlot(x, false);
            Assert.IsTrue(s.autoSalvage.Any, "the rarity is still on, so Settings must ask DropRule instead");
            Assert.IsNull(Selling.DropRule(s));
        }

        [Test]
        public void SetChangesAreSaidBeforeWearing()
        {
            var worn = new[] { Piece(GearSlot.Weapon, set: "rail"), Piece(GearSlot.Armor, set: "rail"), Piece(GearSlot.Boots, set: "rail"), Piece(GearSlot.Helm) };
            var fit = new GearFit(worn);
            var up = fit.SetChanges(Piece(GearSlot.Helm, set: "rail"), GearSlot.Helm);
            Assert.IsTrue(up.Single().good);
            StringAssert.Contains("set complete", up[0].text);
            var down = new GearFit(worn.Take(2)).SetChanges(null, GearSlot.Weapon);
            Assert.IsFalse(down.Single().good);
            Assert.IsFalse(fit.SetLines().Single().complete);
            StringAssert.Contains("3 of 4", fit.SetLines()[0].text); StringAssert.Contains("One more", fit.SetLines()[0].text);
            Assert.IsEmpty(new GearFit(new GearItem[0]).SetLines());
            // Every set with a bonus on is listed, not only the nearest.
            var mixed = new GearFit(worn.Take(3).Append(Piece(GearSlot.Ring, set: "rift")).Append(Piece(GearSlot.Accessory, set: "rift")).Append(Piece(GearSlot.Helm, set: "mender"))).SetLines();
            Assert.AreEqual(2, mixed.Count);
            StringAssert.Contains("Riftwalker 2 of 4", mixed[1].text);
        }

        // ---------- moving ----------

        [Test]
        public void MovingGearSwapsOrLeavesTheSlotEmpty()
        {
            var s = Save("haru", "noelle");
            var hers = Piece(GearSlot.Helm, on: "noelle"); var his = Piece(GearSlot.Helm, level: 4, on: "haru");
            s.inventory.AddRange(new[] { hers, his });
            var undo = new WornGear(s);
            Progression.MoveGear(s, hers.id, "haru", true);
            Assert.AreEqual("haru", hers.equippedBy); Assert.AreEqual("noelle", his.equippedBy);
            undo.Restore(s);
            Assert.AreEqual("noelle", hers.equippedBy); Assert.AreEqual("haru", his.equippedBy);
            Progression.MoveGear(s, hers.id, "haru", false);
            Assert.AreEqual("haru", hers.equippedBy); Assert.IsFalse(his.Equipped);
            Assert.Throws<RulesException>(() => Progression.MoveGear(s, hers.id, "haru", true));
        }

        // ---------- selling ----------

        [Test]
        public void SellingTakesARankAndEverythingBelowButNeverSpecialGear()
        {
            var s = Save();
            var good = Piece(GearSlot.Ring, subs: Best); var low = Piece(GearSlot.Ring, subs: Worst); var common = Piece(GearSlot.Ring, 0, 1);
            var safe = Piece(GearSlot.Ring, subs: Worst); safe.locked = true;
            var worn = Piece(GearSlot.Ring, subs: Worst, on: "kai");
            var relic = Piece(GearSlot.Relic, subs: Worst); var evolved = Piece(GearSlot.Weapon, subs: Worst); evolved.stage = 1;
            var infused = Piece(GearSlot.Weapon, subs: Worst); infused.infusion = Affinity.Ember;
            s.inventory.AddRange(new[] { good, low, common, safe, worn, relic, evolved, infused });
            var rule = new SellRule { keepUpgrades = false };
            CollectionAssert.AreEquivalent(new[] { low, common }, Selling.List(s, rule));
            rule.upTo = ItemGrade.S;
            CollectionAssert.AreEquivalent(new[] { good, low, common }, Selling.List(s, rule));
            rule.rarities = 1;
            CollectionAssert.AreEquivalent(new[] { common }, Selling.List(s, rule));
        }

        [Test]
        public void KeepRulesHoldBackUpgradesAndBestRolls()
        {
            var s = Save();
            foreach (var g in Gear.Slots.Where(x => x != GearSlot.Ring)) s.inventory.Add(Piece(g, level: 60, on: "kai", subs: Best));
            foreach (var h in s.hunters.ToList()) foreach (var g in Gear.Slots) s.inventory.Add(Piece(g, level: 60, on: h.id, subs: Best));
            var first = Piece(GearSlot.Ring, level: 40, subs: Worst); var second = Piece(GearSlot.Ring, level: 5, subs: Worst);
            var fast = Piece(GearSlot.Ring, level: 1, subs: new[] { (SubStat.Spd, 4.0), (SubStat.HpPct, 3.0), (SubStat.AtkPct, 3.0) });
            s.inventory.AddRange(new[] { first, second, fast });
            var up = Selling.BestUpgrades(s);
            Assert.AreSame(first, up.Keys.Single(), "only the best ring for Kai's empty slot");
            CollectionAssert.AreEqual(new[] { "kai" }, up[first]);
            CollectionAssert.AreEquivalent(new[] { second, fast }, Selling.List(s, new SellRule { upTo = ItemGrade.B }));
            CollectionAssert.AreEquivalent(new[] { second }, Selling.List(s, new SellRule { upTo = ItemGrade.B, keepStats = 1 << (int)SubStat.Spd }));
        }

        [Test]
        public void ASaleCanBeUndone()
        {
            var s = Save();
            var all = Enumerable.Range(0, 6).Select(i => Piece(GearSlot.Ring, level: i + 1, subs: Worst)).ToList();
            s.inventory.AddRange(all);
            int gold = s.gold;
            var sale = Selling.Sell(s, new[] { all[1], all[4] });
            Assert.AreEqual(Gear.SalvageValue(all[1]) + Gear.SalvageValue(all[4]), sale.gold);
            Assert.AreEqual(gold + sale.gold, s.gold);
            Assert.AreEqual(4, s.inventory.Count);
            Selling.Undo(s, sale);
            CollectionAssert.AreEqual(all, s.inventory, "every piece is back in its place");
            Assert.AreEqual(gold, s.gold);
            Assert.Throws<RulesException>(() => { s.gold += 999999; Selling.Undo(s, sale); }, "not twice");
        }

        [Test]
        public void SellingRefusesWornAndSafeGear()
        {
            var s = Save();
            var worn = Piece(GearSlot.Ring, on: "kai"); var safe = Piece(GearSlot.Ring); safe.locked = true; var spare = Piece(GearSlot.Ring);
            s.inventory.AddRange(new[] { worn, safe, spare });
            Assert.Throws<RulesException>(() => Selling.Sell(s, new[] { spare, worn }));
            Assert.Throws<RulesException>(() => Selling.Sell(s, new[] { spare, safe }));
            Assert.AreEqual(3, s.inventory.Count, "a refused sale takes nothing");
        }

        // ---------- new drops ----------

        [Test]
        public void NewDropsFollowTheSameRule()
        {
            var s = Save();
            Assert.IsNull(Selling.DropRule(s), "off until the player turns it on");
            var rule = new SellRule { upTo = ItemGrade.C, keepUpgrades = false, keepStats = 1 << (int)SubStat.Spd };
            Selling.SetDropRule(s, rule);
            Assert.IsTrue(Selling.Same(rule, Selling.DropRule(s)));
            Assert.IsTrue(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, subs: Worst)));
            Assert.IsFalse(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, subs: Best)));
            Assert.IsFalse(Progression.WouldAutoSalvage(s, Piece(GearSlot.Relic, subs: Worst)));
            Assert.IsFalse(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, subs: new[] { (SubStat.Spd, 4.0), (SubStat.HpPct, 3.0), (SubStat.AtkPct, 3.0) })));
            rule.slot = GearSlot.Helm;
            Selling.SetDropRule(s, rule);
            Assert.IsTrue(Selling.Same(rule, Selling.DropRule(s)));
            Assert.IsFalse(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, subs: Worst)));
            Selling.SetDropRule(s, null);
            Assert.IsNull(Selling.DropRule(s));
        }

        [Test]
        public void ANewDropThatIsTheBestUpgradeForAnyHunterStays()
        {
            var s = Save("noelle");
            foreach (var k in s.team.Where(k => k != "")) foreach (var g in Gear.Slots) s.inventory.Add(Piece(g, level: 60, on: k, subs: Best));
            foreach (var h in s.hunters.Where(h => h.id != "noelle" && !s.team.Contains(h.id)).ToList()) foreach (var g in Gear.Slots) s.inventory.Add(Piece(g, level: 60, on: h.id, subs: Best));
            Assert.IsFalse(s.team.Contains("noelle"), "she is off the team, with no gear on");
            Selling.SetDropRule(s, new SellRule());
            var first = Piece(GearSlot.Ring, level: 40, subs: Worst);
            Assert.IsFalse(Progression.WouldAutoSalvage(s, first), "the only ring for Noelle's empty place");
            s.inventory.Add(first);
            Assert.IsTrue(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, level: 5, subs: Worst)), "a better one already waits for her");
            Assert.IsFalse(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, level: 50, subs: Worst)));
        }

        [Test]
        public void ADropRuleKeepsItsOwnSlots()
        {
            var s = Save();
            s.autoSalvage = new AutoSalvage { rarities = 0b0011, salvageUpgrades = true };
            s.autoSalvage.SetSlot(GearSlot.Weapon, false); s.autoSalvage.SetSlot(GearSlot.Helm, false);
            var rule = Selling.DropRule(s);
            Assert.AreEqual("Common and Rare, any rank, not weapon or helm", Selling.Describe(rule));
            Selling.SetDropRule(s, rule);
            Assert.IsFalse(s.autoSalvage.SlotOn(GearSlot.Weapon) || s.autoSalvage.SlotOn(GearSlot.Helm), "opening and saving never widens it");
            Assert.IsTrue(s.autoSalvage.SlotOn(GearSlot.Ring));
            Assert.IsTrue(Selling.Same(rule, Selling.DropRule(s)));
            Assert.IsFalse(Selling.Same(new SellRule { rarities = 0b0011, upTo = ItemGrade.S, keepUpgrades = false }, rule));
        }

        [Test]
        public void ARuleForNothingOrOnlyRelicsIsOff()
        {
            var s = Save();
            var none = new SellRule(); foreach (var x in SellRule.Slots) none.SetSlot(x, false);
            foreach (var rule in new[] { none, new SellRule { slot = GearSlot.Relic }, new SellRule { rarities = 0 }, new SellRule { upTo = ItemGrade.None } })
            {
                Assert.IsFalse(rule.Sells);
                Selling.SetDropRule(s, rule);
                Assert.IsNull(Selling.DropRule(s));
                Assert.IsFalse(s.autoSalvage.Any);
            }
        }

        [Test]
        public void EnhancedGearStaysUnlessThePlayerSaysSo()
        {
            var s = Save();
            var better = Piece(GearSlot.Ring, subs: Worst); better.enhance = 1; var plain = Piece(GearSlot.Ring, subs: Worst);
            s.inventory.AddRange(new[] { better, plain });
            CollectionAssert.AreEquivalent(new[] { plain }, Selling.List(s, new SellRule { keepUpgrades = false }));
            CollectionAssert.AreEquivalent(new[] { better, plain }, Selling.List(s, new SellRule { keepUpgrades = false, keepEnhanced = false }));
        }

        [Test]
        public void PuttingGearBackIsRefusedOnceAPieceIsGone()
        {
            var s = Save();
            var old = Piece(GearSlot.Ring, on: "kai"); var better = Piece(GearSlot.Ring, level: 20);
            s.inventory.AddRange(new[] { old, better });
            var undo = new WornGear(s);
            Progression.Equip(s, better.id, "kai");
            Selling.Sell(s, new[] { old });
            Assert.Throws<RulesException>(() => undo.Restore(s));
            Assert.AreEqual("kai", better.equippedBy, "the place is not left empty");
        }

        [Test]
        public void AutoSalvageFromAnOlderSaveKeepsMeaningAnyRank()
        {
            var s = Save();
            s.autoSalvage = new AutoSalvage { rarities = 0b0011, salvageUpgrades = true };
            Assert.IsTrue(Progression.WouldAutoSalvage(s, Piece(GearSlot.Ring, 1, subs: Best)));
            Assert.AreEqual(ItemGrade.S, Selling.DropRule(s).upTo);
            s.autoSalvage.upToRank = 99; s.autoSalvage.keepStats = -1;
            Progression.Migrate(s);
            Assert.AreEqual(0, s.autoSalvage.upToRank);
            Assert.AreEqual(0x1F, s.autoSalvage.keepStats);
        }

        [Test]
        public void RulesReadInPlainWords()
        {
            Assert.AreEqual("Any rarity, rank C and below", Selling.Describe(new SellRule()));
            Assert.AreEqual("Common and Rare, any rank, ring only", Selling.Describe(new SellRule { rarities = 3, upTo = ItemGrade.S, slot = GearSlot.Ring }));
            Assert.AreEqual("Attack\u00A0+8%, Crit\u00A0+5%, Health\u00A0+8%", StatWords.Subs(Piece(GearSlot.Helm, subs: Best)));
        }
    }
}

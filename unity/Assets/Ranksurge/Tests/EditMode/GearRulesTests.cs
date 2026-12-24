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
        public void SetChangesAreSaidBeforeWearing()
        {
            var worn = new[] { Piece(GearSlot.Weapon, set: "rail"), Piece(GearSlot.Armor, set: "rail"), Piece(GearSlot.Boots, set: "rail"), Piece(GearSlot.Helm) };
            var fit = new GearFit(worn);
            var up = fit.SetChanges(Piece(GearSlot.Helm, set: "rail"), GearSlot.Helm);
            Assert.IsTrue(up.Single().good);
            StringAssert.Contains("set complete", up[0].text);
            var down = new GearFit(worn.Take(2)).SetChanges(null, GearSlot.Weapon);
            Assert.IsFalse(down.Single().good);
            Assert.IsFalse(fit.SetLine().Value.complete);
            StringAssert.Contains("3 of 4. One more", fit.SetLine().Value.text);
            Assert.IsNull(new GearFit(new GearItem[0]).SetLine());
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

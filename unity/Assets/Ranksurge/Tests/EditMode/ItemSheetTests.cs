using System.Linq;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    public class ItemSheetTests
    {
        static GearItem Weapon() => new GearItem
        {
            id = "w1", slot = GearSlot.Weapon, rarity = 2, itemLevel = 10, enhance = 3, name = "Test Blade", set = "brawler",
            subs = { new SubRoll { stat = SubStat.AtkPct, value = 6 }, new SubRoll { stat = SubStat.Crit, value = 0.05 } },
        };

        [Test]
        public void ListsMainStatsSubstatsAndUpgrades()
        {
            var it = Weapon();
            var secs = ItemSheet.Build(null, it);
            var titles = secs.Select(x => x.title).ToList();
            CollectionAssert.Contains(titles, "Main stats");
            CollectionAssert.Contains(titles, "Extra stats");
            CollectionAssert.Contains(titles, "Set: Market Brawler");
            CollectionAssert.Contains(titles, "Upgrade");
            CollectionAssert.Contains(titles, "Where it is");
            var subs = secs.First(x => x.title == "Extra stats").lines;
            CollectionAssert.AreEqual(new[] { "Attack\u00A0+6%", "Crit\u00A0+5%" }, subs);
            var up = secs.First(x => x.title == "Upgrade").lines;
            Assert.AreEqual("Enhanced 3 of 10", up[0]);
            StringAssert.StartsWith("Next enhance costs", up[1]);
            Assert.AreEqual("In your stash", secs.Last().lines[0]);
        }

        [Test]
        public void WeaponsShowGrowthAndFullEnhanceReadsDone()
        {
            var it = Weapon();
            it.enhance = Gear.MaxEnhance;
            it.growXp = 40;
            var secs = ItemSheet.Build(null, it);
            Assert.AreEqual("Fully enhanced", secs.First(x => x.title == "Upgrade").lines[1]);
            var special = secs.First(x => x.title == "Special").lines;
            Assert.IsTrue(special.Any(l => l.Contains("40 of 100 item XP")));
        }

        [Test]
        public void WornItemsNameTheHunterAndCountTheSet()
        {
            var s = Progression.NewSave();
            var it = Weapon();
            it.equippedBy = "kai";
            var helm = new GearItem { id = "h1", slot = GearSlot.Helm, rarity = 1, itemLevel = 5, name = "Test Helm", set = "brawler", equippedBy = "kai" };
            s.inventory.Add(it); s.inventory.Add(helm);
            var secs = ItemSheet.Build(s, it);
            var set = secs.First(x => x.title.StartsWith("Set")).lines;
            StringAssert.StartsWith("2 of 4 worn by", set[0]);
            StringAssert.StartsWith("Worn by", secs.Last().lines[0]);
        }

        [Test]
        public void PlainItemsHaveNoSpecialOrSetSection()
        {
            var it = new GearItem { id = "a1", slot = GearSlot.Armor, rarity = 0, itemLevel = 1, name = "Rag Vest" };
            var secs = ItemSheet.Build(null, it);
            Assert.IsFalse(secs.Any(x => x.title == "Special"));
            Assert.IsFalse(secs.Any(x => x.title.StartsWith("Set")));
            CollectionAssert.AreEqual(new[] { "None" }, secs.First(x => x.title == "Extra stats").lines);
            Assert.AreEqual("Armor, Common, Lv 1", ItemSheet.Subtitle(it));
        }

        [Test]
        public void RelicsShowTheirScaledPercentage()
        {
            var it = new GearItem { id = "r1", slot = GearSlot.Relic, rarity = 2, itemLevel = 10, name = "Rift Lantern", relic = "lantern" };
            var special = ItemSheet.Build(null, it).First(x => x.title == "Special").lines;
            Assert.IsTrue(special.Any(l => l.Contains("16.2%")), string.Join(" | ", special));
            Assert.IsFalse(special.Any(l => l.Contains("14%")));
            var plain = new GearItem { id = "r2", slot = GearSlot.Relic, rarity = 0, name = "Rift Lantern", relic = "lantern" };
            Assert.AreEqual("Heals every ally for 14% of their health.", Relics.SkillFor(plain).description);
        }
    }
}

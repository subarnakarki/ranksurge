using System;
using System.Collections.Generic;

namespace Ranksurge.Core
{
    /// <summary>
    /// What duplicates are worth. Each copy of a hunter you already have adds a star, up to 6. Every star adds 8%
    /// to health, attack and defense; 3 stars adds a passive, and 6 stars awakens the hunter (a passive, a charged
    /// ultimate at the start of battle and an awakened look). Copies of a 6-star hunter become shards for the
    /// Shard Shop, so a duplicate is never wasted, and the rarer the hunter, the more it is worth.
    /// </summary>
    public static class Ascension
    {
        public const int MaxStars = 6, HardenedAt = 3, AwakenAt = 6;
        public const double HardenedBonus = 0.10, AwakenedAtkBonus = 0.12, AwakenedUltStart = 30;
        public const string AwakenedLook = "awakened";

        public static readonly Dictionary<HunterRank, int> ShardsPerCopy = new Dictionary<HunterRank, int>
        { { HunterRank.S, 120 }, { HunterRank.A, 45 }, { HunterRank.B, 18 }, { HunterRank.C, 8 }, { HunterRank.D, 5 } };

        public static bool Awakened(int stars) => stars >= AwakenAt;

        public struct Gain { public bool starUp, awakened; public int shards; }

        /// <summary>One more copy of a hunter the player already has: a star, or shards at max stars.</summary>
        public static Gain AddCopy(PlayerSave s, HunterProgress h)
        {
            var g = new Gain();
            if (h.stars < MaxStars)
            {
                h.stars++;
                g.starUp = true;
                if (h.stars == AwakenAt) { g.awakened = true; h.look = AwakenedLook; }
                return g;
            }
            var rank = GameData.Hunters[h.id].rank ?? HunterRank.B;
            g.shards = ShardsPerCopy[rank];
            s.shards += g.shards;
            return g;
        }

        /// <summary>The ascension track for the hunter screen: what each milestone gives and whether it is unlocked.</summary>
        public static List<(int stars, string text, bool unlocked)> Track(int stars) => new List<(int, string, bool)>
        {
            (2, "Every star: +8% health, attack and defense", stars >= 2),
            (HardenedAt, $"Battle-hardened: +{HardenedBonus * 100:0}% health and defense", stars >= HardenedAt),
            (AwakenAt, $"Awakened: +{AwakenedAtkBonus * 100:0}% attack, ultimate starts {AwakenedUltStart:0}% more charged, awakened look", stars >= AwakenAt),
            (AwakenAt + 1, "Every copy after that: shards for the Shard Shop", stars >= AwakenAt),
        };

        /// <summary>Chooses the look a hunter wears: "" (base), "awakened" at 6 stars, or a skin they own.</summary>
        public static void SetLook(PlayerSave s, string hunterId, string look) => Skins.Wear(s, hunterId, look);
    }

    public enum ShopCurrency { Shards, Crystals }

    public enum OfferKind { PickHunter, SkillBook, GearCrate, EchoShards, EnergyTonic }

    /// <summary>One thing for sale. Paid offers (skins, crystal packs, a season pass) will join this list later
    /// with their own currency; for now everything is bought with what the game hands out.</summary>
    public sealed class ShopOffer
    {
        public string id, name, description;
        public OfferKind kind;
        public ShopCurrency currency;
        public int price;
        public HunterRank rank; // for PickHunter
    }

    public struct ShopResult { public string hunterId, echoId; public bool isNew; public int starsAfter; public bool awakened; public GearItem item; }

    /// <summary>Spends shards on a hunter of the player's choice, skill books or a gear crate.</summary>
    public static class ShardShop
    {
        public static readonly List<ShopOffer> Offers = new List<ShopOffer>
        {
            new ShopOffer { id = "pick-s", kind = OfferKind.PickHunter, rank = HunterRank.S, currency = ShopCurrency.Shards, price = 600,
                name = "Choose an S-rank hunter", description = "Any S-rank hunter. One you already have gains a star." },
            new ShopOffer { id = "pick-a", kind = OfferKind.PickHunter, rank = HunterRank.A, currency = ShopCurrency.Shards, price = 220,
                name = "Choose an A-rank hunter", description = "Any A-rank hunter. One you already have gains a star." },
            new ShopOffer { id = "book", kind = OfferKind.SkillBook, currency = ShopCurrency.Shards, price = 40,
                name = "Skill book", description = "Pays for one skill upgrade instead of gold." },
            new ShopOffer { id = "crate", kind = OfferKind.GearCrate, currency = ShopCurrency.Shards, price = 90,
                name = "Epic gear crate", description = "One Epic or better item at your current breach level." },
            new ShopOffer { id = "echo", kind = OfferKind.EchoShards, currency = ShopCurrency.Shards, price = 60,
                name = "Echo shards", description = "5 Echo shards for a bound Echo of your choice, toward its next rank." },
            new ShopOffer { id = "tonic", kind = OfferKind.EnergyTonic, currency = ShopCurrency.Shards, price = Energy.TonicShards,
                name = "Energy tonic", description = "30 energy for replays, even past the cap. Twice a day." },
        };

        public static ShopOffer Offer(string id) => Offers.Find(o => o.id == id) ?? throw new RulesException("No offer " + id);

        static int Balance(PlayerSave s, ShopCurrency c) => c == ShopCurrency.Shards ? s.shards : s.crystals;

        static void Pay(PlayerSave s, ShopOffer o)
        {
            if (Balance(s, o.currency) < o.price) throw new RulesException(o.currency == ShopCurrency.Shards ? "Not enough shards" : "Not enough crystals");
            if (o.currency == ShopCurrency.Shards) s.shards -= o.price; else s.crystals -= o.price;
        }

        /// <summary>Hunters a PickHunter offer can give: every hunter of its rank that isn't already at max stars.</summary>
        public static List<string> Choices(PlayerSave s, ShopOffer o)
        {
            var list = new List<string>();
            if (o.kind == OfferKind.EchoShards)
            {
                foreach (var e in s.echoes) if (e.tier < EchoRank.MaxTier) list.Add(e.id);
                return list;
            }
            if (o.kind != OfferKind.PickHunter) return list;
            foreach (var id in Recruit.Pool[o.rank])
            {
                var h = s.Hunter(id);
                if (h == null || h.stars < Ascension.MaxStars) list.Add(id);
            }
            return list;
        }

        /// <summary>The level of a bought piece: the next Normal breach, or the hardest breach cleared on Medium or Hard.</summary>
        public static int CrateLevel(PlayerSave s) => Math.Max(Math.Min(s.cleared + 1, Difficulties.Total), Difficulties.BestLevel(s));

        public static ShopResult Buy(PlayerSave s, string offerId, string hunterId = null, Rng rng = null, string today = null, long now = 0)
        {
            var o = Offer(offerId);
            var r = new ShopResult();
            switch (o.kind)
            {
                case OfferKind.PickHunter:
                    if (!Choices(s, o).Contains(hunterId ?? "")) throw new RulesException("Pick a hunter from the list");
                    Pay(s, o);
                    var h = s.Hunter(hunterId);
                    if (h == null)
                    {
                        h = new HunterProgress { id = hunterId };
                        s.hunters.Add(h);
                        r.isNew = true;
                        if (s.unseen == null) s.unseen = new List<string>();
                        if (!s.unseen.Contains(hunterId)) s.unseen.Add(hunterId);
                        int free = s.team.IndexOf("");
                        if (free >= 0) s.team[free] = hunterId;
                    }
                    else r.awakened = Ascension.AddCopy(s, h).awakened;
                    r.hunterId = hunterId;
                    r.starsAfter = h.stars;
                    break;
                case OfferKind.EchoShards:
                    if (!Choices(s, o).Contains(hunterId ?? "")) throw new RulesException("Pick an Echo from the list");
                    Pay(s, o);
                    s.EchoOf(hunterId).shards += EchoRank.ShardsPerPurchase;
                    r.echoId = hunterId;
                    break;
                case OfferKind.EnergyTonic:
                    if (now == 0) now = Energy.Now();
                    var why = Energy.TonicBlock(s, today, now);
                    if (why != null) throw new RulesException(why);
                    Pay(s, o);
                    Energy.Tonic(s, today, now);
                    break;
                case OfferKind.SkillBook:
                    Pay(s, o);
                    s.skillBooks++;
                    break;
                case OfferKind.GearCrate:
                    // A bought piece is never turned into gold, so the stash needs a free space first.
                    if (Progression.StashFree(s) == 0) throw new RulesException("Your stash is full. Salvage some gear first");
                    Pay(s, o);
                    rng = rng ?? new Rng(DateTime.UtcNow.Ticks);
                    int level = CrateLevel(s);
                    var item = Gear.RollItem(rng, level, minRarity: 2);
                    s.inventory.Add(item);
                    r.item = item;
                    break;
            }
            return r;
        }
    }
}

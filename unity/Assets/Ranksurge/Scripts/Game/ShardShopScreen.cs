using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Shop: copies of a hunter past 6 stars turn into shards, and shards buy a hunter of the player's
    /// choice, skill books or a gear crate. Offers come from Core's ShardShop list, so later offers (skins, crystal
    /// packs, a season pass) appear here without a new screen.
    /// </summary>
    public sealed class ShardShopScreen : GameScreen
    {
        readonly System.Func<GameScreen> _back;
        public ShardShopScreen(System.Func<GameScreen> back = null) { _back = back ?? (() => new HomeScreen()); }

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.88f);
            var view = Scroll.Make(Root, "offers", 0, 170, 0, 190);
            var c = view.content;
            Rift.Money(c, "shards", $"{Save.shards:N0} shards", 56, Rift.Text).Put(0, 1, Rift.Side, -8);
            Rift.Money(c, "skill-book", $"{Save.skillBooks} skill book{(Save.skillBooks == 1 ? "" : "s")}", 44, Rift.Text).Put(1, 1, -Rift.Side, -16);
            Rift.Words(c, "Once a hunter has 6 stars, every new copy of them turns into shards.", 38, Rift.Dim).rectTransform.Strip(true, -108, 104, Rift.Side);
            float y = 228;
            // Skins are off for the MVP (Features.Skins): no Wardrobe button.
            if (Skins.Enabled)
            {
                Rift.Button(c, "Skins for your hunters", () => App.Show(new WardrobeScreen()), 44, Rift.Lift).Rt().Strip(true, -y, 124, Rift.Side);
                y += 140;
            }
            foreach (var o in ShardShop.Offers) y = Offer(c, o, y);
            c.sizeDelta = new Vector2(0, y + 40);
            Chrome.TopBar(Root, Save, "Shop", Back);
            Chrome.BottomNav(Root, Chrome.Tab.Home);
        }

        float Offer(RectTransform list, ShopOffer o, float y)
        {
            const float h = 270;
            var row = Rift.Row(list, y, h, "offer-" + o.id);
            var icon = Ui.Image(row, Icon(o), Color.white, "icon");
            icon.preserveAspect = true;
            icon.rectTransform.At(0, 0.5f, 20, 0, 160, 160);
            Rift.Head(row, o.name, 58, Rift.Text, TextAnchor.MiddleLeft).Fits(42).rectTransform.At(0, 1, 204, -16, 460, 74);
            string about = o.description;
            if (o.kind == OfferKind.EnergyTonic) about += $" {Energy.TonicsLeft(Save, LoginCalendar.Today)} left today.";
            Rift.Words(row, about, 36, Rift.Dim).Fits().rectTransform.At(0, 1, 204, -92, 450, 160);
            string why = Save.shards < o.price ? $"Needs {o.price - Save.shards:N0} more shards"
                : o.kind == OfferKind.EnergyTonic ? Energy.TonicBlock(Save, LoginCalendar.Today, Energy.Now())
                : Picker(o) && ShardShop.Choices(Save, o).Count == 0 ? "No hunter can use this right now" : null;
            var buy = Rift.Buy(row, Picker(o) ? "Choose" : "Buy", "shards", o.price.ToString("N0"), () => Pick(o), false, 46);
            buy.Rt().At(1, 0.5f, -20, 0, 270, 180);
            if (why != null) buy.SetEnabled(false, why);
            return y + h + 16;
        }

        static Sprite Icon(ShopOffer o) => Icons.Get("offer-" + o.kind.ToString().ToLowerInvariant());

        /// <summary>Offers that open a list to choose from: a hunter, or the Echo the shards go to.</summary>
        static bool Picker(ShopOffer o) => o.kind == OfferKind.PickHunter || o.kind == OfferKind.EchoShards;

        public override void Back() => App.Show(_back());

        void Pick(ShopOffer o)
        {
            if (!Picker(o))
            {
                string what = o.kind == OfferKind.SkillBook ? "a skill book" : o.kind == OfferKind.EnergyTonic ? $"{Energy.TonicEnergy} energy" : "an Epic or better gear item";
                Chrome.Dialog(o.name, $"Spend {o.price} shards on {what}?", "Buy", () => Buy(o, null));
                return;
            }
            // A page over the shop with everyone this offer can go to.
            Image sheet = null;
            sheet = Rift.Sheet("picker", () => Rift.Close(sheet));
            var list = Scroll.Make(sheet.rectTransform, "list", 0, 0, 0, 200);
            float y = 0;
            foreach (var id in ShardShop.Choices(Save, o))
            {
                bool echo = o.kind == OfferKind.EchoShards;
                string key = echo ? "echo:" + id : id, name, state, what;
                if (echo)
                {
                    var e = Save.EchoOf(id);
                    name = GameData.Monsters[id].name + " Echo";
                    state = $"Rank {e.tier}, {e.shards} of {EchoRank.CostToNext(e.tier)} Echo shards";
                    what = $"{EchoRank.ShardsPerPurchase} Echo shards for {name}";
                }
                else
                {
                    var h = Save.Hunter(id);
                    name = GameData.Hunters[id].name;
                    state = h == null ? "Not with you yet" : $"{h.stars} stars, will have {h.stars + 1}" + (h.stars + 1 == Ascension.AwakenAt ? " and awaken" : "");
                    what = h == null ? $"recruit {name}" : $"give {name} a star, from {h.stars} to {h.stars + 1}";
                }
                var row = Rift.Row(list.content, y, 190, "pick-" + id);
                Rift.Portrait(Ui.Rect(row, "face").At(0, 1, 0, 0, 180, 190), key, 180, 190);
                Rift.Head(row, name, 58, Rift.Text, TextAnchor.MiddleLeft).Fits(42).rectTransform.At(0, 1, 206, -24, 720, 74);
                Rift.Words(row, state, 38, Rift.Dim, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, 206, -102, 720, 54);
                row.GetComponent<Image>().Tappable(() => Chrome.Dialog(name, $"Spend {o.price} shards {(echo ? "on" : "to")} {what}?", "Buy", () => { Rift.Close(sheet); Buy(o, id); }));
                y += 206;
            }
            list.content.sizeDelta = new Vector2(0, y + 60);
            Rift.Header(sheet.transform, o.name, $"{o.price} shards. Tap who it goes to", () => Rift.Close(sheet));
        }

        void Buy(ShopOffer o, string hunterId)
        {
            ShopResult r = default;
            if (!Chrome.Try(() => r = ShardShop.Buy(Save, o.id, hunterId, null, LoginCalendar.Today))) return;
            Sfx.Play(Sfx.Ult, 0.25f, 1.2f);
            Haptics.Play(Buzz.Light);
            string msg = o.kind switch
            {
                OfferKind.SkillBook => $"Skill book added. You have {Save.skillBooks}.",
                OfferKind.EnergyTonic => $"+{Energy.TonicEnergy} energy. You have {Energy.Amount(Save, Energy.Now())}.",
                OfferKind.EchoShards => $"{GameData.Monsters[r.echoId].name} Echo now has {Save.EchoOf(r.echoId).shards} Echo shards.",
                OfferKind.GearCrate => r.item != null ? $"{r.item.name} ({Gear.RarityNames[r.item.rarity]}) is in your gear." : "Gear added.",
                _ => r.isNew ? $"{GameData.Hunters[r.hunterId].name} joined your hunters."
                    : r.awakened ? $"{GameData.Hunters[r.hunterId].name} awakened!"
                    : $"{GameData.Hunters[r.hunterId].name} is now at {r.starsAfter} stars.",
            };
            App.Show(new ShardShopScreen(_back));
            Chrome.Toast(msg, Rift.Ask);
        }
    }
}

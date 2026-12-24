using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Shard Shop: copies of a hunter past 6 stars turn into shards, and shards buy a hunter of the player's
    /// choice, skill books or a gear crate. Offers come from Core's ShardShop list, so later offers (skins, crystal
    /// packs, a season pass) appear here without a new screen.
    /// </summary>
    public sealed class ShardShopScreen : GameScreen
    {
        public static readonly Color ShardColor = Palette.Hex("#C084FC");
        public static string Shards(int n) => $"<color=#C084FC>◆</color> {n:N0}";

        protected override void Build()
        {
            Chrome.TopBar(Root, Save, "Shard Shop", Back);

            var head = Ui.Panel(Root, Palette.PanelDark, "balance");
            head.rectTransform.Strip(true, -150, 170, 30);
            var bal = Ui.Text(head.transform, $"Shards  {Shards(Save.shards)}      Skill books  <color=#F2C86B>{Save.skillBooks}</color>", 38, Palette.TextMain, TextAnchor.MiddleCenter, true);
            bal.rectTransform.Strip(true, -14, 70, 20);
            var how = Ui.Text(head.transform, "A hunter at 6 stars turns every new copy into shards.", 27, Palette.TextDim, TextAnchor.MiddleCenter);
            how.rectTransform.Strip(true, -86, 60, 20);

            // Skins are off for the MVP (Features.Skins): no Wardrobe button, and the offers move up into its space.
            if (Skins.Enabled)
            {
                var wardrobe = Ui.Button(Root, "Wardrobe: skins for your hunters  ›", () => App.Show(new WardrobeScreen()), Ui.Style.Secondary, 32);
                wardrobe.GetComponent<RectTransform>().Strip(true, -340, 96, 30);
            }
            var view = Scroll.Make(Root, "offers", 30, 200, 30, Skins.Enabled ? 456 : 340);
            float y = 0;
            foreach (var o in ShardShop.Offers)
            {
                var row = Ui.Panel(view.content, Palette.PanelMid, "offer-" + o.id);
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(0, 230);
                var icon = Ui.Image(row.transform, Icon(o), Color.white, "icon");
                icon.preserveAspect = true;
                icon.rectTransform.At(0, 0.5f, 30, 0, 130, 130);
                var name = Ui.Text(row.transform, o.name, 38, Palette.GoldLight, TextAnchor.MiddleLeft, true);
                name.rectTransform.At(0, 1, 190, -24, 540, 60);
                var desc = Ui.Text(row.transform, o.description, 28, Palette.TextDim, TextAnchor.UpperLeft);
                desc.rectTransform.At(0, 1, 190, -92, 520, 110);
                bool afford = Save.shards >= o.price;
                bool any = !Picker(o) || ShardShop.Choices(Save, o).Count > 0;
                if (o.kind == OfferKind.EnergyTonic)
                {
                    int left = Energy.TonicsLeft(Save, LoginCalendar.Today);
                    desc.text = $"{o.description} <color=#FACC15>{left} left today.</color>";
                    any = Energy.TonicBlock(Save, LoginCalendar.Today, Energy.Now()) == null;
                }
                var buy = Ui.Button(row.transform, $"{(Picker(o) ? "Choose" : "Buy")}\n<size=30>{Shards(o.price)}</size>",
                    () => Pick(o), Ui.Style.Primary, 36);
                buy.GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 250, 170);
                buy.SetEnabled(afford && any, !afford ? $"Needs {o.price - Save.shards:N0} more shards"
                    : o.kind == OfferKind.EnergyTonic ? Energy.TonicBlock(Save, LoginCalendar.Today, Energy.Now()) : "No hunter can use this right now");
                y += 250;
            }
            view.content.sizeDelta = new Vector2(0, y);
            Chrome.BottomNav(Root, Chrome.Tab.Recruit);
        }

        static Sprite Icon(ShopOffer o) => Icons.Get("offer-" + o.kind.ToString().ToLowerInvariant());

        /// <summary>Offers that open a list to choose from: a hunter, or the Echo the shards go to.</summary>
        static bool Picker(ShopOffer o) => o.kind == OfferKind.PickHunter || o.kind == OfferKind.EchoShards;

        public override void Back() => App.Show(new RecruitScreen());

        void Pick(ShopOffer o)
        {
            if (!Picker(o))
            {
                string what = o.kind == OfferKind.SkillBook ? "a skill book" : o.kind == OfferKind.EnergyTonic ? $"{Energy.TonicEnergy} energy" : "an Epic or better gear item";
                Chrome.Dialog(o.name, $"Spend {o.price} shards on {what}?", "Buy", () => Buy(o, null));
                return;
            }
            // Hunter picker: a sheet over the shop with every hunter this offer can give.
            var shade = Popup.Shade(Root, Palette.NavyDeep.WithA(0.75f), "picker");
            var panel = Ui.Panel(shade.transform, Palette.PanelMid, "panel");
            panel.rectTransform.Fill(30, 180, 30, 180);
            var t = Ui.Text(panel.transform, o.name, 44, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            t.rectTransform.Strip(true, -20, 70, 20);
            var close = Ui.Button(panel.transform, "Close", () => Object.Destroy(shade.gameObject), Ui.Style.Secondary, 36);
            close.GetComponent<RectTransform>().AtC(0.5f, 0, 0, 80, 360, 110);
            var list = Scroll.Make(panel.rectTransform, "list", 20, 160, 20, 110);
            float y = 0;
            foreach (var id in ShardShop.Choices(Save, o))
            {
                if (o.kind == OfferKind.EchoShards) { y = EchoRow(list.content, shade, o, id, y); continue; }
                var h = Save.Hunter(id);
                var d = GameData.Hunters[id];
                var row = Ui.Panel(list.content, Palette.PanelDark, "pick-" + id);
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(0, 170);
                var pic = Ui.Image(row.transform, Art.HeroRound(id), Color.white, "pic");
                pic.rectTransform.At(0, 0.5f, 16, 0, 140, 140);
                var tb = Icons.TypeBadgeFor(row.transform, id);
                if (tb) tb.rectTransform.AtC(0, 0.5f, 135, -49, 46, 46);
                var n = Ui.Text(row.transform, d.name, 36, Palette.TextMain, TextAnchor.MiddleLeft, true);
                n.rectTransform.At(0, 1, 180, -18, 560, 60);
                string state = h == null ? "<color=#4ADE80>Not owned yet</color>"
                    : $"<color=#F2C86B>{Ui.Stars(h.stars)}</color> → <color=#F2C86B>{Ui.Stars(h.stars + 1)}</color>" + (h.stars + 1 == Ascension.AwakenAt ? "  awakens" : "");
                var s = Ui.Text(row.transform, state, 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
                s.rectTransform.At(0, 0, 180, 20, 560, 60);
                string what = h == null ? $"recruit {d.name}" : $"give {d.name} a star ({h.stars}★ to {h.stars + 1}★)";
                row.Tappable(() => Chrome.Dialog(d.name, $"Spend {o.price} shards to {what}?", "Buy", () => { Object.Destroy(shade.gameObject); Buy(o, id); }));
                y += 186;
            }
            list.content.sizeDelta = new Vector2(0, y);
        }

        float EchoRow(RectTransform content, UnityEngine.UI.Image shade, ShopOffer o, string id, float y)
        {
            var e = Save.EchoOf(id);
            string name = GameData.Monsters[id].name + " Echo";
            var row = Ui.Panel(content, Palette.PanelDark, "pick-echo-" + id);
            row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
            row.rectTransform.pivot = new Vector2(0.5f, 1);
            row.rectTransform.anchoredPosition = new Vector2(0, -y);
            row.rectTransform.sizeDelta = new Vector2(0, 170);
            var pic = Ui.Image(row.transform, Art.MonsterRound(id, true), Color.white, "pic");
            pic.rectTransform.At(0, 0.5f, 16, 0, 140, 140);
            var tb = Icons.TypeBadgeFor(row.transform, id);
            if (tb) tb.rectTransform.AtC(0, 0.5f, 135, -49, 46, 46);
            var n = Ui.Text(row.transform, name, 36, Palette.TextMain, TextAnchor.MiddleLeft, true);
            n.rectTransform.At(0, 1, 180, -18, 560, 60);
            int need = EchoRank.CostToNext(e.tier);
            var st = Ui.Text(row.transform, $"Rank {e.tier}  ·  <color=#F2C86B>{e.shards} / {need}</color> Echo shards", 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
            st.rectTransform.At(0, 0, 180, 20, 560, 60);
            row.Tappable(() => Chrome.Dialog(name, $"Spend {o.price} shards on {EchoRank.ShardsPerPurchase} Echo shards for {name}?", "Buy", () => { Object.Destroy(shade.gameObject); Buy(o, id); }));
            return y + 186;
        }

        void Buy(ShopOffer o, string hunterId)
        {
            ShopResult r = default;
            if (!Chrome.Try(() => r = ShardShop.Buy(Save, o.id, hunterId, null, LoginCalendar.Today))) return;
            Sfx.Play(Sfx.Ult, 0.25f, 1.2f);
            string msg = o.kind switch
            {
                OfferKind.SkillBook => $"Skill book added. You have {Save.skillBooks}.",
                OfferKind.EnergyTonic => $"+{Energy.TonicEnergy} energy. You have {Energy.Amount(Save, Energy.Now())}.",
                OfferKind.EchoShards => $"{GameData.Monsters[r.echoId].name} Echo now has {Save.EchoOf(r.echoId).shards} Echo shards.",
                OfferKind.GearCrate => r.item != null ? $"{r.item.name} ({Gear.RarityNames[r.item.rarity]}) is in your gear." : "Gear added.",
                _ => r.isNew ? $"{GameData.Hunters[r.hunterId].name} joined your hunters."
                    : r.awakened ? $"{GameData.Hunters[r.hunterId].name} awakened!"
                    : $"{GameData.Hunters[r.hunterId].name} is now {r.starsAfter}★.",
            };
            App.Show(new ShardShopScreen());
            Chrome.Toast(msg, Palette.Gold);
        }
    }
}

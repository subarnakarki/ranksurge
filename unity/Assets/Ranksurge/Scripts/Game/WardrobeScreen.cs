using System;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Wardrobe: every skin in the game, what it costs in crystals and whether it is owned or worn.
    /// Tapping one opens <see cref="SkinPreviewScreen"/>, where the skin is seen on the 3D model before buying.
    /// Skins only change looks. See plans/2026-12-12-skins-and-shop.md.
    /// </summary>
    public sealed class WardrobeScreen : GameScreen
    {
        readonly Func<GameScreen> _back;

        public WardrobeScreen(Func<GameScreen> back = null) { _back = back ?? (() => new ShardShopScreen()); }

        public static string Crystals(int n) => $"<color=#7DD3FC>◆</color> {n:N0}";

        protected override void Build()
        {
            Chrome.UiBackdrop(FullRoot, Art.MenuBackdrop(Save), 0.85f);
            Chrome.TopBar(Root, Save, "Wardrobe", Back);

            var head = Ui.Panel(Root, Palette.PanelDark, "about");
            head.rectTransform.Strip(true, -150, 150, 30);
            var t = Ui.Text(head.transform, "Skins change how a hunter looks, never their stats.", 30, Palette.TextMain, TextAnchor.MiddleCenter, true);
            t.rectTransform.Strip(true, -14, 60, 20);
            var t2 = Ui.Text(head.transform, "Bought once with crystals and kept forever. Tap one to see it first.", 26, Palette.TextDim, TextAnchor.MiddleCenter);
            t2.rectTransform.Strip(true, -76, 56, 20);

            var view = Scroll.Make(Root, "skins", 30, 200, 30, 320);
            float y = 0;
            foreach (var k in Skins.All)
            {
                var row = Ui.Panel(view.content, Palette.PanelMid, "skin-" + k.id);
                row.rectTransform.anchorMin = new Vector2(0, 1); row.rectTransform.anchorMax = new Vector2(1, 1);
                row.rectTransform.pivot = new Vector2(0.5f, 1);
                row.rectTransform.anchoredPosition = new Vector2(0, -y);
                row.rectTransform.sizeDelta = new Vector2(0, 230);
                var ring = Ui.Image(row.transform, Art.Circle, Palette.Hex(string.IsNullOrEmpty(k.glow) ? "#F2C86B" : k.glow), "ring");
                ring.rectTransform.At(0, 0.5f, 26, 0, 156, 156);
                var pic = Ui.Image(row.transform, Art.HeroRound(k.hunter, ""), Palette.Hex(k.tint), "pic");
                pic.rectTransform.At(0, 0.5f, 34, 0, 140, 140);
                var tb = Icons.TypeBadgeFor(row.transform, k.hunter);
                if (tb) tb.rectTransform.AtC(0, 0.5f, 159, -55, 46, 46);
                var name = Ui.Text(row.transform, k.name, 38, Palette.GoldLight, TextAnchor.MiddleLeft, true);
                name.rectTransform.At(0, 1, 200, -20, 520, 58);
                var who = Ui.Text(row.transform, $"{GameData.UnitName(k.hunter)}  ·  {Skins.TierNames[(int)k.tier]} skin", 28, Palette.TextMain, TextAnchor.MiddleLeft);
                who.rectTransform.At(0, 1, 200, -80, 520, 48);
                bool owned = Skins.Owns(Save, k.id), worn = Skins.LookOf(Save, k.hunter) == k.id;
                string state = worn ? "<color=#4ADE80>Worn</color>" : owned ? "<color=#4ADE80>Owned</color>"
                    : !Skins.HasHunter(Save, k.hunter) ? $"Recruit {GameData.UnitName(k.hunter)} to buy" : Crystals(k.price);
                var st = Ui.Text(row.transform, state, 30, Palette.TextDim, TextAnchor.MiddleLeft, true);
                st.rectTransform.At(0, 0, 200, 22, 520, 52);
                var see = Ui.Button(row.transform, "See it", () => App.Show(new SkinPreviewScreen(k.id, () => new WardrobeScreen(_back))), Ui.Style.Primary, 34);
                see.GetComponent<RectTransform>().At(1, 0.5f, -24, 0, 200, 120);
                row.Tappable(() => App.Show(new SkinPreviewScreen(k.id, () => new WardrobeScreen(_back))));
                y += 250;
            }
            var more = Ui.Text(view.content, "More skins arrive with Season 1.", 28, Palette.TextDim, TextAnchor.MiddleCenter);
            more.rectTransform.Strip(true, -y - 10, 60);
            y += 80;
            view.content.sizeDelta = new Vector2(0, y);
            Chrome.BottomNav(Root, Chrome.Tab.Recruit);
        }

        public override void Back() => App.Show(_back());
    }

    /// <summary>
    /// A small 3D stage for one skin: the hunter's model turning slowly in the Old Market arena, buttons to play
    /// its attack and ultimate, a switch to compare with the base look, and Buy or Wear. Nothing is spent until Buy.
    /// </summary>
    public sealed class SkinPreviewScreen : GameScreen
    {
        static readonly Vector3 CamPos = new Vector3(0, 2.1f, -6.2f), CamLook = new Vector3(0, 0.9f, 0);
        /// <summary>The Wardrobe frames a 3.3-unit hunter; battle hunters stand taller (BattleScreen.AllyHeight).</summary>
        const float ModelHeight = 3.3f;
        readonly string _skinId;
        readonly Func<GameScreen> _back;
        Arena _arena;
        Hunter3D _model;
        UnityEngine.UI.Image _flat;
        bool _showSkin = true;
        float _t, _energy;

        public SkinPreviewScreen(string skinId, Func<GameScreen> back) { _skinId = skinId; _back = back; }

        SkinDef Skin => Skins.Get(_skinId);

        protected override void Build()
        {
            var k = Skin;
            if (k == null) { App.Show(_back()); return; }
            App.Camera3D(CamPos, CamLook, Arena.HFov);
            var set = new GameObject("wardrobe-stage").transform;
            set.SetParent(World, false);
            _arena = new Arena(set, 0);
            if (Hunter3D.Has(k.hunter))
            {
                _model = new Hunter3D(set, k.hunter, Chrome.UnitColor(k.hunter, true), ModelHeight);
                var d = CamPos - _model.Root.position; d.y = 0;
                _model.Root.rotation = Quaternion.LookRotation(d);
            }
            else
            {
                // No 3D model: show the painted art with the skin's tint.
                _flat = Ui.Image(Root, Art.HeroBody(k.hunter, ""), Color.white, "art");
                _flat.preserveAspect = true;
                _flat.rectTransform.AtC(0.5f, 1, 0, -620, 900, 900);
            }
            ApplyLook();

            Chrome.TopBar(Root, Save, "", Back);
            Panel(k);
        }

        void Panel(SkinDef k)
        {
            var box = Ui.Panel(Root, Palette.NavyDeep.WithA(0.78f), "skin-panel");
            box.rectTransform.Strip(false, 0, 640);
            var name = Ui.Text(box.transform, k.name, 46, Palette.GoldLight, TextAnchor.MiddleLeft, true);
            name.rectTransform.Strip(true, -24, 64, 40);
            var tb = Icons.TypeBadgeFor(box.transform, k.hunter);
            if (tb) tb.rectTransform.At(1, 1, -40, -24, 56, 56);
            var who = Ui.Text(box.transform, $"{GameData.UnitName(k.hunter)}  ·  {Skins.TierNames[(int)k.tier]} skin  ·  looks only, no stats", 27, Palette.TextDim, TextAnchor.MiddleLeft);
            who.rectTransform.Strip(true, -90, 44, 40);
            var blurb = Ui.Text(box.transform, k.blurb, 28, Palette.TextMain, TextAnchor.UpperLeft);
            blurb.rectTransform.Strip(true, -142, 90, 40);

            // Row 1: play the moves and compare with the base look.
            string[] labels = { "Attack", "Ultimate", _showSkin ? "Show base" : "Show skin" };
            Action[] acts = { () => Play(SkillSlot.Basic), () => Play(SkillSlot.Ultimate), Compare };
            for (int i = 0; i < 3; i++)
            {
                var b = Ui.Button(box.transform, labels[i], acts[i], Ui.Style.Secondary, 30);
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i / 3f, 0); rt.anchorMax = new Vector2((i + 1) / 3f, 0);
                rt.pivot = new Vector2(0.5f, 0);
                rt.offsetMin = new Vector2(20, 200); rt.offsetMax = new Vector2(-20, 300);
                if (i < 2) b.SetEnabled(_model != null);
            }

            // Row 2: Buy, Wear or Worn.
            bool owned = Skins.Owns(Save, k.id), worn = Skins.LookOf(Save, k.hunter) == k.id, has = Skins.HasHunter(Save, k.hunter);
            string label = worn ? "Wearing it" : owned ? "Wear it" : !has ? $"Recruit {GameData.UnitName(k.hunter)} first" : $"Buy  {WardrobeScreen.Crystals(k.price)}";
            var main = Ui.Button(box.transform, label, owned ? (Action)Wear : Buy, Ui.Style.Primary, 38);
            var mrt = main.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0, 0); mrt.anchorMax = new Vector2(1, 0); mrt.pivot = new Vector2(0.5f, 0);
            mrt.offsetMin = new Vector2(30, 60); mrt.offsetMax = new Vector2(-30, 180);
            main.SetEnabled(!worn && has && (owned || Save.crystals >= k.price), !has ? $"Recruit {GameData.UnitName(k.hunter)} first"
                : worn ? null : $"Needs {k.price - Save.crystals:N0} more crystals");
            if (has && !owned && Save.crystals < k.price)
            {
                var need = Ui.Text(box.transform, $"You have {WardrobeScreen.Crystals(Save.crystals)}. Clear breaches and missions for more.", 24, Palette.TextDim, TextAnchor.MiddleCenter, true);
                need.rectTransform.Strip(false, 14, 40, 30);
            }
        }

        void ApplyLook()
        {
            var k = Skin;
            _model?.Wear(_showSkin ? k : null);
            if (_flat != null) _flat.color = _showSkin ? Palette.Hex(k.tint) : Color.white;
        }

        void Compare()
        {
            _showSkin = !_showSkin;
            ApplyLook();
            Sfx.Play(Sfx.Reveal, 0.4f, 1.3f);
            var b = Root.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(x => x.GetComponentInChildren<UnityEngine.UI.Text>()?.text.StartsWith("Show ") == true);
            var txt = b != null ? b.GetComponentInChildren<UnityEngine.UI.Text>() : null;
            if (txt != null) txt.text = _showSkin ? "Show base" : "Show skin";
        }

        void Play(SkillSlot slot)
        {
            if (_model == null) return;
            _model.PlaySkill(slot);
            _energy = slot == SkillSlot.Ultimate ? 1f : 0.5f;
            Sfx.Play(slot == SkillSlot.Ultimate ? Sfx.Ult : Sfx.Reveal, slot == SkillSlot.Ultimate ? 0.25f : 0.5f, 1.1f);
        }

        void Buy()
        {
            var k = Skin;
            Chrome.Dialog(k.name, $"Spend {k.price} crystals on {k.name} for {GameData.UnitName(k.hunter)}? You'll have {Save.crystals - k.price} left. Skins change looks only.", "Buy", () =>
            {
                if (!Chrome.Try(() => Skins.Buy(Save, k.id))) return;
                App.Persist();
                Sfx.Play(Sfx.Ult, 0.25f, 1.2f);
                Chrome.Dialog(k.name, $"{k.name} is yours. Wear it now?", "Wear it", Wear, "Later", () => App.Show(this), closed: () => App.Show(this));
            });
        }

        void Wear()
        {
            var k = Skin;
            if (!Chrome.Try(() => Skins.Wear(Save, k.hunter, k.id))) return;
            App.Persist();
            Sfx.Play(Sfx.Reveal, 0.5f, 1.2f);
            App.Show(new SkinPreviewScreen(_skinId, _back));
            Chrome.Toast($"{GameData.UnitName(k.hunter)} is wearing {k.name}", Palette.Gold);
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _energy = Mathf.MoveTowards(_energy, 0, dt * 0.8f);
            _arena?.Tick(dt, Array.Empty<UnitView>());
            if (_model != null)
            {
                _model.Tick(_t, _energy);
                var d = CamPos - _model.Root.position; d.y = 0;
                _model.Root.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, Mathf.Sin(_t * 0.5f) * 35f, 0);
            }
        }

        public override void Back() => App.Show(_back());
    }
}

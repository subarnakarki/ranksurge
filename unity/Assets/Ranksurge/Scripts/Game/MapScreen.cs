using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// A district: its painted route with four breaches. Sealed ones can be fought again, the next one is lit, and the boss
    /// waits at the end. A freed district can be made home. Back goes to the city map
    /// (plans/2026-12-24-dark-screens-build.md, step 3).
    /// </summary>
    public sealed class MapScreen : GameScreen
    {
        int _district;
        readonly Dictionary<int, RectTransform> _nodes = new Dictionary<int, RectTransform>();

        /// <summary>
        /// Where each breach ring is painted on the district's route map (x from the left, y from the
        /// top, as fractions of the painting), in breach order; the last is the boss. Measured from the
        /// 2026-12-14 paintings. Subway-9's route runs down from the station to the cavern mouth, so its
        /// boss is at the bottom; rift-core's lowest ring is the entry, not a breach.
        /// </summary>
        public static readonly Dictionary<string, Vector2[]> Rings = new Dictionary<string, Vector2[]>
        {
            ["old-market"] = new[] { new Vector2(0.44f, 0.885f), new Vector2(0.583f, 0.638f), new Vector2(0.353f, 0.422f), new Vector2(0.506f, 0.203f) },
            ["harbor-7"] = new[] { new Vector2(0.403f, 0.836f), new Vector2(0.606f, 0.630f), new Vector2(0.439f, 0.409f), new Vector2(0.708f, 0.245f) },
            ["subway-9"] = new[] { new Vector2(0.492f, 0.194f), new Vector2(0.744f, 0.427f), new Vector2(0.50f, 0.544f), new Vector2(0.611f, 0.895f) },
            ["skyline"] = new[] { new Vector2(0.625f, 0.870f), new Vector2(0.315f, 0.668f), new Vector2(0.34f, 0.456f), new Vector2(0.588f, 0.387f) },
            ["red-spire"] = new[] { new Vector2(0.486f, 0.875f), new Vector2(0.494f, 0.683f), new Vector2(0.472f, 0.50f), new Vector2(0.436f, 0.320f) },
            ["rift-core"] = new[] { new Vector2(0.686f, 0.711f), new Vector2(0.325f, 0.570f), new Vector2(0.686f, 0.445f), new Vector2(0.50f, 0.320f) },
            ["hollow-sun"] = new[] { new Vector2(0.369f, 0.864f), new Vector2(0.611f, 0.664f), new Vector2(0.29f, 0.487f), new Vector2(0.58f, 0.376f) },
        };

        /// <summary>Breach marker sizes on the painted map: about the size of the painted rings.</summary>
        public const float NodeSize = 120f, BossSize = 164f;
        /// <summary>Room the route needs from the safe area's bottom and top: bar, button or headline, the biggest marker and a margin.</summary>
        public const float PadBottom = MapPins.Bar + MapPins.Ticket + BossSize * 0.5f + 10, PadTop = PaintedMap.TopBar + MapPins.HeadStrip + BossSize * 0.5f + 10;

        public MapScreen(int district = -1) { _district = district; }

        /// <summary>The district to play next on the selected story tier.</summary>
        public static int CurrentDistrict(PlayerSave s) =>
            Mathf.Clamp(Difficulties.Cleared(s, Difficulties.Selected(s)) / GameData.BreachesPerDistrict, 0, GameData.Districts.Length - 1);

        Difficulty Tier => Difficulties.Selected(Save);

        protected override void Build()
        {
            if (_district < 0) _district = CurrentDistrict(Save);
            var d = GameData.Districts[_district];
            var tier = Tier;
            var rings = Rings.TryGetValue(d.id, out var r) ? r : Rings["old-market"];
            var map = PaintedMap.Make(FullRoot, Root, Art.MapArt(d.id), rings, PadBottom, PadTop);
            MapPins.Shades(FullRoot);

            const int four = GameData.BreachesPerDistrict;
            int done = Enumerable.Range(0, four).Count(b => Progression.IsBreachCleared(Save, _district, b, tier));
            var made = MapPins.Build(map, rings, Enumerable.Range(0, four).Select(b => Pin(b, tier)).ToList());
            for (int b = 0; b < made.Count; b++) _nodes[b] = made[b];

            string on = tier == Difficulty.Normal ? "" : $", {Difficulties.Name(tier)}";
            Rift.Header(Root, d.name, (done == four ? $"All {four} breaches sealed" : $"{done} of {four} sealed") + on, Back, 230);
            EnergyChip();

            bool next = WorldMapScreen.NextFight(Save, tier, out int nd, out int nb) && nd == _district;
            if (next) MapPins.Button(Rift.Main(Root, "Next fight", () => Fight(nb, tier), WorldMapScreen.NameOf(nd, nb)));
            else if (HomeScreen.Freed(Save, _district))
            {
                bool here = HomeScreen.PlaceOf(Save) == _district;
                var b = Rift.Button(Root, here ? "Your team stands here" : "Make this home", () =>
                {
                    if (here) { App.Show(new HomeScreen()); return; }
                    HomeScreen.MakeHome(_district);
                    Sfx.Play(Sfx.Click, 0.6f);
                    Chrome.Toast($"Your team now stands in {d.name}", Rift.Good);
                    App.Show(new MapScreen(_district));
                }, 44, Rift.Ink.WithA(0.88f), here ? Rift.Good : Rift.Text);
                MapPins.Button(b, 560);
            }
            Chrome.BottomNav(Root, Chrome.Tab.Map);
            Greet();
        }

        void Fight(int b, Difficulty tier) => App.Show(new FightScreen(_district, b, tier));

        MapPins.Pin Pin(int b, Difficulty tier)
        {
            bool boss = b == GameData.BreachesPerDistrict - 1, open = Progression.IsBreachOpen(Save, _district, b, tier), cleared = Progression.IsBreachCleared(Save, _district, b, tier);
            var d = GameData.Districts[_district];
            return new MapPins.Pin
            {
                id = "breach" + b, name = Arena.StageName(_district, b), size = boss ? BossSize : NodeSize,
                state = cleared ? MapPins.State.Sealed : open ? MapPins.State.Next : MapPins.State.Locked,
                face = boss ? Art.MonsterRound(d.bossMonsterId, true) : null,
                sub = cleared ? "Fight again" : boss ? d.bossName : open ? $"Enemy level {Difficulties.Level(_district, b, tier)}" : null,
                tap = () => { if (open) Fight(b, tier); else Chrome.Toast($"Seal {Arena.StageName(_district, b - 1)} first"); },
            };
        }

        /// <summary>Fighting a sealed breach again costs energy, so what is left shows here.</summary>
        void EnergyChip()
        {
            var box = Rift.Panel(Root, Rift.Ink.WithA(0.78f), "energy");
            box.rectTransform.At(1, 1, -32, -22, 210, 112);
            var pic = Ui.Image(box.transform, Icons.Currency("energy"), Color.white, "icon");
            pic.preserveAspect = true;
            pic.rectTransform.At(0, 0.5f, 16, 0, 60, 60);
            var t = Rift.Words(box.transform, Energy.Amount(Save, Energy.Now()).ToString(), 40, Rift.Text, TextAnchor.MiddleLeft, true).Fits(28);
            t.rectTransform.Fill(88, 0, 12, 0);
            t.gameObject.AddComponent<EnergyClock>().Bind(Save, t, (sv, now) => Energy.Amount(sv, now).ToString());
            box.Tappable(() => EnergySheet.Open(Save));
        }

        public override void Back() => App.Show(new WorldMapScreen());

        /// <summary>First visit: the guide, then one tip at a time. The login gift waits on Today.</summary>
        void Greet()
        {
            if (Tutorial.Step(Save) == TutorialStep.Hook) { Hook(); return; }
            _nodes.TryGetValue(0, out var first);
            if (Guide.Once(Guide.MapIntro, "Welcome to Kaelport, Hunter",
                "Breaches are tearing open all over the city. Tap the glowing breach to choose your team and start your first fight.", first)) return;
            if (Save.cleared >= 1 && Guide.Once(Guide.AfterFirstWin, "First breach sealed",
                "Breaches pay out crystals and gold. Spend crystals in Recruit to find new hunters, then set your team of four in Hunters.")) return;
            Guide.NextTip();
        }

        /// <summary>
        /// The tutorial's last step: the boss silhouette at stage 4, then the login calendar with Day 7's S-rank ticket.
        /// Closing or claiming the calendar ends the guide and free play begins.
        /// </summary>
        void Hook()
        {
            _nodes.TryGetValue(GameData.BreachesPerDistrict - 1, out var boss);
            var d = GameData.Districts[_district];
            var stages = _nodes.Values.ToList();
            TutorialPrompt.Show("kai", $"That shadow at the end of the road is the {d.bossName}. Clear the breaches before it and he's ours.", boss, () =>
            {
                LoginCalendar.Open(() =>
                {
                    Tutorial.FinishHook(Save, TutorialFlow.Pacing, TutorialFlow.Now);
                    TutorialFlow.MarkCoveredGuides(Save);
                    App.Persist();
                });
                var day7 = Root.Find("login/panel/day" + (LoginRewards.Days - 1)) as RectTransform;
                TutorialPrompt.Show("sera", "Log in each day. Day 7 gives an S-rank ticket: one S-rank hunter, guaranteed.", day7, AutoClaim, top: true);
            }, avoid: stages);
        }

        /// <summary>AutoPlay: claims today's login reward once the calendar's prompt closes.</summary>
        void AutoClaim()
        {
            if (!TutorialFlow.AutoPlay) return;
            var claim = Root.Find("login/panel/button:Claim day " + (LoginRewards.NextDay(Save) + 1));
            var close = Root.Find("login/panel/button:Close");
            var b = (claim ? claim : close)?.GetComponent<Button>();
            if (b) App.StartCoroutine(TutorialFlow.After(1.5f, () => { if (b) b.onClick.Invoke(); }));
        }
    }

    /// <summary>Gently pulses a UI element's scale and alpha.</summary>
    public sealed class Pulse : MonoBehaviour
    {
        Graphic _g; float _a;
        void Awake() { _g = GetComponent<Graphic>(); _a = _g != null ? _g.color.a : 1; }
        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
            transform.localScale = Vector3.one * (0.92f + 0.12f * k);
            if (_g != null) { var c = _g.color; c.a = _a * (0.55f + 0.45f * k); _g.color = c; }
        }
    }

    /// <summary>What starting a breach needs: enough energy, and room in the stash for a chain of repeats. The page itself is FightScreen.</summary>
    public static class BreachSheet
    {
        /// <summary>
        /// Checks the stash has room for what the chain could drop, then runs it. When it might not, the player
        /// can sell spare gear first or go ahead with the extras turned into gold.
        /// </summary>
        public static void Repeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, Difficulty tier = Difficulty.Normal)
        {
            long now = Energy.Now();
            int need = Energy.Cost(d, b) * times;
            if (Energy.Amount(s, now) < need)
            {
                EnergySheet.Short(s, need, times, Progression.RunsAffordable(s, d, b, now, tier), n => Repeat(root, s, d, b, n, oaths, tier));
                return;
            }
            int free = Progression.StashFree(s), could = Progression.MaxDropsPerRun(d, b) * times;
            if (free >= could) { RunRepeat(root, s, d, b, times, oaths, tier); return; }
            string body = free == 0
                ? "Your stash is full, so new drops will turn into gold. Echo-forged, Relic and duo pieces are always kept."
                : $"Your stash has {free} free space{(free > 1 ? "s" : "")}, and this run could drop up to {could}. Drops past the limit turn into gold. Echo-forged, Relic and duo pieces are always kept.";
            Chrome.Dialog("Stash nearly full", body, "Go ahead", () => RunRepeat(root, s, d, b, times, oaths, tier),
                "Sell spare gear", () => new SellSheet(s, null, sale => Chrome.Toast($"Sold {sale.items.Count} pieces for {sale.gold:N0} gold", Palette.Gold)).Open());
        }

        static void RunRepeat(RectTransform root, PlayerSave s, int d, int b, int times, List<OathId> oaths, Difficulty tier)
        {
            RepeatOutcome r;
            try { r = Progression.RepeatBreach(s, d, b, times, System.DateTime.Now.Ticks & 0x7fffffff, oaths, System.DateTime.Now.ToString("yyyy-MM-dd"), 0, tier); }
            catch (RulesException e) { Chrome.Toast(e.Message); return; }
            App.I.Persist();
            Sfx.Play(r.wins > 0 ? Sfx.Victory : Sfx.Defeat, 0.8f);
            RepeatResult.Open(root, s, d, b, times, oaths, r, tier);
        }

        /// <summary>True when the player can afford this fight; otherwise shows the energy dialog. First clears are free.</summary>
        public static bool EnoughForReplay(PlayerSave s, int d, int b, Difficulty tier = Difficulty.Normal)
        {
            int cost = Energy.CostFor(s, d, b, tier);
            if (cost <= 0 || Energy.Amount(s, Energy.Now()) >= cost) return true;
            EnergySheet.Short(s, cost, 1, 0, _ => { });
            return false;
        }
    }
}

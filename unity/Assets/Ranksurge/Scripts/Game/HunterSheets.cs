using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>What opens over the hunter page: where the stats and set bonuses come from, skills, points, stars, sigils, looks and the story.</summary>
    public sealed partial class HunterScreen
    {
        /// <summary>A full page with a list. <paramref name="fill"/> draws it and returns how long it is; what it is handed draws it again, in place.</summary>
        void Sheet(string title, Func<string> sub, Func<RectTransform, Action, float> fill)
        {
            Image sheet = null;
            void Shut() { Rift.Close(sheet); Refresh(); }
            void Draw()
            {
                var at = Scroll.Read(sheet.transform);
                Rift.Reset(sheet);
                Rift.Header(sheet.transform, title, sub(), Shut);
                var list = Scroll.Make(sheet.rectTransform, "list", 0, 20, 0, 206);
                list.content.sizeDelta = new Vector2(0, fill(list.content, Draw) + 60);
                Scroll.Write(sheet.transform, at);
            }
            sheet = Rift.Sheet("hunter-sheet", Shut);
            Draw();
        }

        /// <summary>A paragraph as high as it needs to be. Returns the height.</summary>
        static float Para(Transform parent, string text, float x, float y, float w, int size, Color c, bool bold = false)
        {
            // About half the letter size a letter, with room to spare: the font's own measure isn't ready before the first frame.
            int lines = Mathf.Max(1, Mathf.CeilToInt(text.Length * size * 0.52f / w));
            float h = lines * size * 1.32f + 6;
            Rift.Words(parent, text, size, c, TextAnchor.UpperLeft, bold).Fits().rectTransform.At(0, 1, x, -y, w, h);
            return h;
        }

        static float Heading(RectTransform c, string text, float y)
        {
            Rift.Head(c, text, 64, Rift.Text, TextAnchor.MiddleLeft).rectTransform.At(0, 1, Rift.Side, -y, Rift.Wide, 84);
            return y + 96;
        }

        // ---------- stats ----------

        void Numbers() => Sheet("Stats", () => $"Power {Progression.Power(Save, _key):N0}, {StatDetail.Power(StatDetail.Breakdown(Save, _key).withoutGear):N0} before gear", (c, again) =>
        {
            var p = StatDetail.Breakdown(Save, _key);
            double[] total = StatDetail.Values(p.total), bare = StatDetail.Values(p.withoutGear), start = StatDetail.Values(p.start);
            var from = new (string name, double[] v)[]
            {
                ("levels", StatDetail.Values(p.levels)), ("stars", StatDetail.Values(p.stars)), ("points", StatDetail.Values(p.points)),
                ("sigils", StatDetail.Values(p.sigils)), ("gear", StatDetail.Values(p.gear)),
            };
            float y = 10;
            for (int i = 0; i < total.Length; i++)
            {
                Rift.Words(c, StatDetail.Names[i], 46, Rift.Text, TextAnchor.LowerLeft, true).rectTransform.At(0, 1, Rift.Side, -y, 400, 84);
                Rift.Head(c, StatDetail.Format(i, total[i]), 84, Rift.Text, TextAnchor.LowerRight).rectTransform.At(1, 1, -Rift.Side, -y, 460, 92);
                var bits = new List<string> { $"Starts at {StatDetail.Format(i, start[i])}" };
                foreach (var (name, v) in from) if (StatDetail.Format(i, Math.Abs(v[i])) != StatDetail.Format(i, 0)) bits.Add($"{name} {StatDetail.FormatDelta(i, v[i])}");
                string line = string.Join(", ", bits) + $". Before gear: {StatDetail.Format(i, bare[i])}.";
                if (i == 4 && total[i] > 1) line += $" Over 100% adds {(Battle.CritDamage(total[i]) - Battle.Rules.CritMult) * 100:0}% crit damage.";
                y += 98 + Mathf.Max(106, Para(c, line, Rift.Side, y + 94, Rift.Wide, 38, Rift.Dim)) + 26;
            }
            var sets = new GearFit(Save, _key).SetLines();
            if (sets.Count > 0) y = Heading(c, "Gear sets", y);
            foreach (var (complete, text) in sets) y += Para(c, text, Rift.Side, y, Rift.Wide, 38, complete ? Rift.Better : Rift.Text) + 16;
            return y;
        });

        // ---------- skills ----------

        void Skills() => Sheet("Skills", () => $"{Save.gold:N0} gold" + (Save.skillBooks > 0 ? $", {Save.skillBooks} skill {(Save.skillBooks == 1 ? "book" : "books")}" : ""), (c, again) =>
        {
            float y = 10;
            // Kai's inherited skills show once, in the list of bosses below.
            foreach (var s in HunterPeek.SkillsOf(Save, _key).Where(x => !Kai || x.id < SkillSlot.Inherit1)) y = Skill(c, s, y, again);
            if (!Kai) return y;
            y = Heading(c, "Taken from bosses", y + 10);
            int beaten = KaiKit.BossesBeaten(Save);
            foreach (var x in KaiKit.All)
            {
                bool learned = x.district < beaten;
                var icon = Icons.Skill(x.Name) ?? Art.S(x.skill != null ? Chrome.SkillIcon(x.skill.fx, x.skill.kind) : Art.ChainTex);
                y = About(c, icon, x.Name, learned ? "Learned" : $"Beat the {x.boss} to learn it", learned ? Rift.Better : Rift.Dim, x.Description, learned, y) + 30;
            }
            return y;
        });

        /// <summary>A round icon, a name, a line under it and a description. Returns where it ends.</summary>
        float About(RectTransform c, Sprite icon, string name, string state, Color tone, string text, bool lit, float y)
        {
            const float left = Rift.Side + 156;
            var disc = Ui.Image(c, Art.Circle, Color.Lerp(Rift.Box, Chrome.KeyColor(_key), lit ? 0.35f : 0.08f), "icon");
            disc.rectTransform.At(0, 1, Rift.Side, -y - 4, 128, 128);
            var pic = Ui.Image(disc.transform, icon, lit ? Color.white : Color.white.WithA(0.4f), "pic");
            pic.preserveAspect = true;
            pic.rectTransform.Fill(22, 22, 22, 22);
            Rift.Words(c, name, 46, lit ? Rift.Text : Rift.Dim, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, left, -y, Rift.Wide - 156, 62);
            Rift.Words(c, state, 38, tone, TextAnchor.MiddleLeft).Fits().rectTransform.At(0, 1, left, -y - 62, Rift.Wide - 156, 54);
            return y + 146 + Para(c, text, Rift.Side, y + 146, Rift.Wide, 38, lit ? Rift.Text : Rift.Dim);
        }

        /// <summary>"Hits for about 778, then 871 at the next level." The share of attack behind a hit is left out: the hit says it.</summary>
        static string NextLevel(List<StatChange> change)
        {
            string One(StatChange x)
            {
                string from = x.from.TrimStart('≈'), to = x.to.TrimStart('≈');
                string Of(string n) => n.Replace(" max HP", " of their health");
                return x.label == "Hit" ? $"Hits for about {from}, then {to} at the next level" : x.label == "Hit on each enemy" ? $"Hits each enemy for about {from}, then {to} at the next level"
                    : x.label == "Heal" ? $"Heals {from.Replace(" max HP", "")}, then {Of(to)}" : x.label == "Shield" ? $"Shields {from.Replace(" max HP", "")}, then {Of(to)}" : $"{x.label} {from}, then {to}";
            }
            return string.Join(". ", change.Where(x => x.label != "Power" || change.Count == 1).Select(One)) + ".";
        }

        float Skill(RectTransform c, SkillInfo s, float y, Action again)
        {
            var slot = s.id;
            string kind = slot == SkillSlot.Ultimate ? "ultimate" : slot == SkillSlot.Skill ? "skill, cooldown " + s.cooldown
                : slot == SkillSlot.Relic ? "relic, cooldown " + s.cooldown : slot >= SkillSlot.Inherit1 ? "inherited, cooldown " + s.cooldown : "basic attack";
            y = About(c, Icons.Skill(s.name) ?? Art.S(Chrome.SkillIcon(s.fx, s.kind)), s.name, $"Level {s.level} {kind}", Rift.Dim, s.description, true, y);
            // A Relic's skill and Kai's inherited skills have no level of their own, so there is nothing to upgrade.
            if (slot > SkillSlot.Ultimate) return y + 50;
            var change = UpgradePreview.Skill(Save, _key, slot);
            if (change.Count > 0)
                y += 8 + Para(c, NextLevel(change), Rift.Side, y + 8, Rift.Wide, 38, Rift.Better);
            string block = Progression.SkillUpgradeBlock(Save, _key, slot);
            int cost = Progression.SkillUpgradeCost(Save, _key, slot);
            bool max = block == "Max level", book = !max && Save.skillBooks > 0 && Progression.SkillUpgradeBlock(Save, _key, slot, useBook: true) == null;
            void Up(bool useBook)
            {
                if (!Chrome.Try(() => Progression.UpgradeSkill(Save, _key, slot, useBook))) return;
                Sfx.Play(Sfx.Ult, 0.25f, 1.4f);
                again();
            }
            // A level that is still to come is said on the button itself: a grey button with a price explained nothing.
            string label = max ? "Highest level" : block != null && block != "Not enough gold" ? block.Replace("Lv", "level") : $"Upgrade for {cost:N0} gold";
            var b = Rift.Button(c, label, () => Up(false), 42, null, block == null ? Rift.Good : (Color?)null);
            b.Rt().At(0, 1, Rift.Side, -y - 18, book ? 620 : Rift.Wide, 116);
            b.SetEnabled(block == null, block == "Not enough gold" ? $"Needs {cost - Save.gold:N0} more gold" : block);
            if (book) Rift.Button(c, "Use a book", () => Up(true), 42, null, Rift.Good).Rt().At(1, 1, -Rift.Side, -y - 18, Rift.Wide - 636, 116);
            return y + 190;
        }

        // ---------- points, stars, rank and sigils ----------

        void Grow() => Sheet(Kai ? "Points" : Echo ? "Rank" : "Stars", GrowLine, (c, again) =>
        {
            float y = Kai ? Points(c, again) : Echo ? EchoTrack(c, again) : StarTrack(c);
            return Echo ? y : SigilRows(c, y, again);
        });

        string GrowLine()
        {
            if (Kai) return Save.kai.unspentPoints > 0 ? $"{Save.kai.unspentPoints} to spend" : $"Each level gives {GameData.StatPointsPerLevel}";
            if (Echo) { var e = Save.EchoOf(_key.Substring(5)); return $"Rank {e.tier}, {EchoRank.Names[e.tier - 1]}"; }
            return $"{Save.Hunter(_key).stars} of {Ascension.MaxStars}";
        }

        float Points(RectTransform c, Action again)
        {
            var sp = Save.kai.statPoints;
            int left = Save.kai.unspentPoints;
            var rows = new[]
            {
                ("str", "Strength", sp.str, $"+{GameData.StrAtk:0.#} attack a point"),
                ("vit", "Vitality", sp.vit, $"+{GameData.VitHp:0} health and +{GameData.VitDef:0.#} defense a point"),
                ("agi", "Agility", sp.agi, $"+{GameData.AgiSpd:0.#} speed and +{GameData.AgiCrit * 100:0.##}% crit a point"),
            };
            float y = 10;
            foreach (var (id, name, have, gives) in rows)
            {
                Rift.Words(c, $"{name} {have}", 48, Rift.Text, TextAnchor.LowerLeft, true).rectTransform.At(0, 1, Rift.Side, -y, 600, 62);
                Rift.Words(c, gives, 38, Rift.Dim).Fits().rectTransform.At(0, 1, Rift.Side, -y - 66, 600, 96);
                void Spend(int n)
                {
                    if (!Chrome.Try(() => Progression.SpendStatPoint(Save, id, n))) return;
                    Sfx.Play(Sfx.Coin, 0.5f);
                    again();
                }
                var one = Rift.Button(c, "+1", () => Spend(1), 48, null, Rift.Good);
                one.Rt().At(1, 1, -Rift.Side - 176, -y - 4, 160, 132);
                one.SetEnabled(left >= 1, $"No points left. Each level gives {GameData.StatPointsPerLevel}.");
                var five = Rift.Button(c, "+5", () => Spend(5), 48, null, Rift.Good);
                five.Rt().At(1, 1, -Rift.Side, -y - 4, 160, 132);
                five.SetEnabled(left >= 5, "Needs 5 points");
                y += 180;
            }
            int spent = sp.str + sp.vit + sp.agi;
            if (Save.kai.statResets > 0 && spent > 0)
            {
                Rift.Button(c, "Take all points back, free, once", () => Chrome.Dialog("Take all points back?", $"All {spent} spent points come back for you to spend again. You can do this once.", "Take back", () =>
                {
                    int n = 0;
                    if (!Chrome.Try(() => n = Progression.ResetStatPoints(Save))) return;
                    Chrome.Toast($"{n} points to spend", Rift.Good);
                    again();
                }), 42).Rt().At(0, 1, Rift.Side, -y, Rift.Wide, 116);
                y += 150;
            }
            return y + 10;
        }

        /// <summary>One milestone: a tick when it is reached, what it needs, and what it gives.</summary>
        static float Mile(RectTransform c, string need, string gives, bool have, float y)
        {
            var mark = Ui.Image(c, have ? Art.Circle : Art.CircleRing, have ? Rift.Better : Rift.Dim, "mark");
            mark.rectTransform.At(0, 1, Rift.Side, -y - 6, 48, 48);
            Rift.Words(c, have ? need + ", reached" : need, 44, have ? Rift.Text : Rift.Dim, TextAnchor.MiddleLeft, true).rectTransform.At(0, 1, Rift.Side + 76, -y, Rift.Wide - 76, 60);
            return y + 64 + Para(c, gives, Rift.Side + 76, y + 64, Rift.Wide - 76, 38, have ? Rift.Text : Rift.Dim) + 26;
        }

        float StarTrack(RectTransform c)
        {
            int stars = Save.Hunter(_key).stars;
            float top = 10;
            var pic = Rift.Panel(c, Rift.Box, "stars");
            pic.rectTransform.Strip(true, -top, 420, Rift.Side);
            Rift.Portrait(Ui.Rect(pic.transform, "face").At(0, 1, 0, 0, 400, 420), _key, 400, 420);
            Rift.Head(pic.transform, stars == 1 ? "1 star" : $"{stars} stars", 92, Rift.Text, TextAnchor.LowerLeft).rectTransform.At(0, 1, 440, -70, 500, 120);
            for (int i = 0; i < Ascension.MaxStars; i++)
            {
                var star = Ui.Image(pic.transform, Icons.Get(i < stars ? "star" : "star-empty"), i < stars ? Color.white : Color.white.WithA(0.45f), "star");
                star.preserveAspect = true;
                star.rectTransform.At(0, 1, 440 + i * 84, -216, 74, 74);
            }
            top += 450;
            float y = top + Para(c, stars < Ascension.MaxStars ? $"Meet {Rift.First(_key)} again at Recruit to add a star."
                : $"All stars reached. Meeting {Rift.First(_key)} again gives {Ascension.ShardsPerCopy[GameData.Hunters[_key].rank ?? HunterRank.B]} shards.", Rift.Side, top, Rift.Wide, 40, Rift.Dim) + 30;
            foreach (var (at, text, have) in Ascension.Track(stars)) y = Mile(c, at > Ascension.MaxStars ? "After that" : $"{at} stars", text, have, y);
            return y;
        }

        float EchoTrack(RectTransform c, Action again)
        {
            var e = Save.EchoOf(_key.Substring(5));
            bool top = e.tier >= EchoRank.MaxTier;
            int need = EchoRank.CostToNext(e.tier);
            float y = 10 + Para(c, top ? "The highest rank. This echo is sworn to you." : $"{e.shards} of {need} echo shards. Beat its boss again, or buy them in the Shop.", Rift.Side, 10, Rift.Wide, 40, Rift.Dim) + 24;
            if (!top)
            {
                var b = Rift.Main(c, "Rank up", () =>
                {
                    if (!Chrome.Try(() => EchoRank.RankUp(Save, e.id))) return;
                    Sfx.Play(Sfx.Ult, 0.3f, 1.2f);
                    Chrome.Toast($"{GameData.UnitName(_key)} is rank {e.tier}", Rift.Good);
                    _to = CanTrain ? Training.Suggest(Save, _key) : Level;
                    again();
                }, e.shards >= need ? $"{need} echo shards" : $"Needs {need - e.shards} more echo {(need - e.shards == 1 ? "shard" : "shards")}");
                b.Rt().At(0.5f, 1, 0, -y, Rift.Wide, 156);
                if (e.shards < need) b.Off($"Rank {e.tier + 1} takes {need} echo shards");
                y += 196;
            }
            foreach (var (tier, text, have) in EchoRank.Track(e.tier)) y = Mile(c, $"Rank {tier}", text, have, y);
            return y;
        }

        /// <summary>Surge Sigils on this hunter: +1% attack or health each, five at most, and two refunds for the whole game.</summary>
        float SigilRows(RectTransform c, float y, Action again)
        {
            var on = Sigils.On(Save, _key);
            // Before the first one there is nothing to decide here yet.
            if (Save.sigils == 0 && on.Total == 0 && Save.sigilRefunds == 0 && !Difficulties.Unlocked(Save, Difficulty.Medium)) return y;
            y = Heading(c, $"Surge Sigils, {on.Total} of {Sigils.MaxPerHunter}", y + 20);
            y += Para(c, (on.Total > 0 ? $"Now +{on.atk}% attack and +{on.hp}% health. " : "") + $"You have {Save.sigils} to place. Each Medium and Hard boss pays one the first time.", Rift.Side, y, Rift.Wide, 38, Rift.Dim) + 20;
            var why = Sigils.Block(Save, _key);
            float w = (Rift.Wide - 16) / 2;
            for (int i = 0; i < 2; i++)
            {
                bool attack = i == 0;
                var b = Rift.Button(c, attack ? "+1% attack" : "+1% health", () =>
                {
                    if (!Chrome.Try(() => Sigils.Place(Save, _key, attack))) return;
                    Sfx.Play(Sfx.Reveal, 0.6f, 1.2f);
                    again();
                }, 44, null, Rift.Good);
                b.Rt().At(i, 1, attack ? Rift.Side : -Rift.Side, -y, w, 124);
                b.SetEnabled(why == null, why);
            }
            y += 140;
            if (on.Total > 0)
            {
                int left = Sigils.RefundsLeft(Save);
                var back = Rift.Button(c, $"Take them back, {left} of {Sigils.FreeRefunds} left", () => Chrome.Dialog("Take these sigils back?",
                    $"All {on.Total} sigils on {GameData.UnitName(_key)} come back to you. You can do this {(left == 1 ? "one more time" : "twice")}, on any hunter.", "Take back", () =>
                    {
                        if (Chrome.Try(() => Sigils.Refund(Save, _key))) again();
                    }), 42);
                back.Rt().At(0, 1, Rift.Side, -y, Rift.Wide, 116);
                back.SetEnabled(left > 0, Sigils.RefundBlock(Save, _key));
                y += 132;
            }
            return y;
        }

        // ---------- the painting, looks and story ----------

        /// <summary>The hunter's whole painting, as wide as the screen, filling it down to <paramref name="low"/> from the bottom.</summary>
        static void Painting(Transform sheet, string key, float low)
        {
            var body = Chrome.KeyBody(key);
            if (body == null) return;
            var box = Ui.Rect(sheet, "painting").Fill(0, low, 0, 0);
            box.gameObject.AddComponent<RectMask2D>();
            float w = body.rect.width, h = body.rect.height, tall = box.rect.height, k = Mathf.Max(1080 / w, tall / h);
            // Cut at the feet, never at the head.
            Ui.Image(box, body, Color.white, "art").rectTransform.At(0.5f, 1, 0, 0, w * k, h * k);
            Ui.Image(box, Art.GradientV, Rift.Ink.WithA(0.85f), "shade").rectTransform.Strip(true, 0, 360);
        }

        /// <summary>The painting with the looks they can wear: the base one, Awakened at 6 stars, and every skin while skins are on.</summary>
        void Looks()
        {
            Image sheet = null;
            bool changed = false;
            void Shut() { Rift.Close(sheet); if (changed) App.Show(this); }
            void Draw()
            {
                Rift.Reset(sheet);
                var hp = Save.Hunter(_key);
                var looks = new List<(string id, string name, bool have, string note)> { ("", "Base look", true, null) };
                if (hp != null) looks.Add((Ascension.AwakenedLook, "Awakened", Ascension.Awakened(hp.stars), $"at {Ascension.AwakenAt} stars"));
                foreach (var k in Skins.For(_key)) looks.Add((k.id, k.name, Skins.Owns(Save, k.id), $"{k.price} crystals"));
                int rows = looks.Count < 2 ? 0 : (looks.Count + 1) / 2;
                float dockH = rows * 140 + (Skins.Enabled ? 140 : 0) + (rows > 0 ? 90 : 0);
                Painting(sheet.transform, _key, dockH);
                Rift.Header(sheet.transform, GameData.UnitName(_key), GameData.Hunters[_key].title, Shut);
                if (dockH == 0) return;
                var dock = Rift.Dock(sheet.transform, dockH);
                string now = Skins.LookOf(Save, _key);
                float w = (Rift.Wide - 16) / 2;
                for (int i = 0; i < looks.Count && rows > 0; i++)
                {
                    var (id, name, have, note) = looks[i];
                    bool on = now == id, skin = Skins.Get(id) != null;
                    var b = Rift.Choice(dock, have ? name : $"{name}, {note}", on, () =>
                    {
                        if (on) return;
                        if (skin && !Skins.Owns(Save, id)) { App.Show(new SkinPreviewScreen(id, () => this)); return; }
                        if (!Chrome.Try(() => Skins.Wear(Save, _key, id))) return;
                        Sfx.Play(Sfx.Reveal, 0.5f, 1.2f);
                        changed = true;
                        Draw();
                    }, 42);
                    b.Rt().At(i % 2, 1, i % 2 == 0 ? Rift.Side : -Rift.Side, -56 - i / 2 * 140, w, 124);
                    b.SetEnabled(have || skin, $"Opens at {Ascension.AwakenAt} stars");
                }
                if (Skins.Enabled) Rift.Button(dock, "Open the Wardrobe", () => App.Show(new WardrobeScreen(() => this)), 42).Rt().At(0, 1, Rift.Side, -56 - rows * 140, Rift.Wide, 124);
            }
            sheet = Rift.Sheet("looks", Shut);
            Draw();
        }

        /// <summary>Who they are, over their painting, with one button when there is something to do.</summary>
        static void Story(string key, string button, Action act)
        {
            Image sheet = null;
            sheet = Rift.Sheet("story", () => Rift.Close(sheet));
            bool echo = key.StartsWith("echo:");
            var h = echo ? null : GameData.Hunters[key];
            string text = echo ? "A boss you beat, bound to your side. It fights with its old fury." : h.lore;
            var type = GameData.TypeOf(key);
            float textH = Mathf.Ceil(text.Length * 42 * 0.52f / Rift.Wide) * 42 * 1.32f + 6, dockH = 60 + 64 + textH + 40 + (button != null ? 190 : 0);
            Painting(sheet.transform, key, dockH);
            Rift.Header(sheet.transform, GameData.UnitName(key), echo ? "Boss echo" : h.title, () => Rift.Close(sheet));
            var dock = Rift.Dock(sheet.transform, dockH);
            Rift.Words(dock, echo ? $"{type} type" : $"{type} type, {h.weapon.ToLowerInvariant()}, {TeamHelp.Role(key).ToLowerInvariant()}", 42, Rift.Good, TextAnchor.MiddleLeft, true).Fits().rectTransform.At(0, 1, Rift.Side, -46, Rift.Wide, 60);
            Para(dock, text, Rift.Side, 120, Rift.Wide, 42, Rift.Text);
            if (button != null) Rift.Main(dock, button, act).Rt().At(0.5f, 0, 0, 40, Rift.Wide, 156);
        }

        /// <summary>A hunter the player has not met yet: the painting, the story and where to meet them.</summary>
        public static void Meet(string key) => Story(key, "Go to Recruit", () => App.I.Show(new RecruitScreen()));
    }
}

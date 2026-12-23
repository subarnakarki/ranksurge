using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Effects of the hunters who joined on 2026-12-20 (plans/2026-12-20-new-hunters-join.md, PR 2).
    /// The S ranks (Liv, Isolde) get a signature effect on every ability, a longer ultimate with a field
    /// tint, and a standing aura of motes. The A ranks (Estelle, Anton, Brix, Noelle) get a signature
    /// ultimate. Everyone else's new keys (flash, umbral-mark, gift-sack, ...) get a plain kit effect.
    /// Effects are particles and flashes only: nothing glows over a 3D hunter's body (Subarna, 2026-12-15).
    /// </summary>
    public static partial class SkillFx
    {
        /// <summary>Every living unit on the field, set by the battle screen, for effects that reach both sides
        /// (Liv's dawn heals her allies and blinds the enemies).</summary>
        public static Func<IEnumerable<IFxUnit>> Field;

        static readonly Color Candle = new Color(1f, 0.86f, 0.52f), Dawn = new Color(1f, 0.93f, 0.75f);
        static readonly Color Indigo = new Color(0.39f, 0.4f, 0.95f), Thread = new Color(0.66f, 0.55f, 1f);

        static IEnumerator Signature(string fx, SkillKind kind, bool ult, IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            switch (fx)
            {
                // ---- S rank: Liv ----
                case "candle-hymn": return CandleHymn(a, ts, impact);
                case "saints-procession": return SaintsProcession(a, ts, impact);
                case "longest-dawn": return LongestDawn(a, ts, impact);
                // ---- S rank: Isolde ----
                case "spindle-prick": return SpindlePrick(a, ts, impact);
                case "twelve-nights": return TwelveNights(a, ts, impact);
                case "year-shut": return YearShut(a, ts, impact);
                // ---- A rank signature ultimates ----
                case "topper-nova": return TopperNova(a, ts, c, impact);
                case "coal-iron": return CoalIron(a, ts, c, impact);
                case "eve-express": return EveExpress(a, ts, c, impact);
                case "silent-night": return SilentNight(a, ts, c, impact);
                // ---- kit effects ----
                case "star-thrust": return StarThrust(a, ts, c, impact);
                case "tinsel-flash": return TinselFlash(a, ts, c, impact);
                case "gift-sack": return GiftSack(a, ts, c, impact);
                case "full-beam": return FullBeam(a, ts, c, impact);
                case "flash": return CameraFlash(a, ts, c, impact, kind == SkillKind.All);
                case "umbral-mark": return UmbralMark(a, ts, impact);
                case "nine-lives": return NineLives(a, ts, c, impact);
            }
            return null;
        }

        // ---------- shared pieces ----------

        /// <summary>A dim wash over the whole field behind the units, for the S-rank ultimates.</summary>
        static IEnumerator FieldTint(Color c, float peak, float hold, float fade)
        {
            var cam = App.I.Cam.transform;
            var sr = Fx.GlowSprite(Art.GlowTex, cam.position + cam.forward * 12f, c.WithA(0), 60f, 0, 1.2f, Fx.OrderBack);
            yield return Tween.Value(0.25f, k => { if (sr) sr.color = c.WithA(peak * k); });
            yield return new WaitForSeconds(hold);
            yield return Tween.Value(fade, k => { if (sr) sr.color = c.WithA(peak * (1 - k)); });
            if (sr) UnityEngine.Object.Destroy(sr.gameObject);
        }

        static void Sigil(Vector3 at, Color c, float size)
        {
            Fx.Flash(Art.HexTex, at, c, size * 0.3f, size, 0.55f, UnityEngine.Random.Range(0, 60), 2.4f);
            Fx.Flash(Art.RingTex, at, c, size * 0.2f, size * 1.2f, 0.45f, 0, 2f);
        }

        static List<IFxUnit> Others(IFxUnit a, bool enemiesOfCaster)
        {
            if (Field == null) return new List<IFxUnit>();
            return Field().Where(u => u != null && (u.IsEnemy != a.IsEnemy) == enemiesOfCaster).ToList();
        }

        /// <summary>The caster's standing aura: sparse motes, called each frame from the unit's tick.</summary>
        public static void Aura(string defId, IFxUnit u, float dt, ref float timer)
        {
            float every = defId == "liv" ? 0.22f : defId == "isolde" ? 0.26f : 0;
            if (every <= 0) return;
            timer += dt;
            if (timer < every) return;
            timer = 0;
            var feet = u.Feet + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0.1f, 0);
            if (defId == "liv")
            {
                // Candle motes rising around her, and now and then a ring of hymn light at her feet.
                Fx.Burst(Fx.Kind.Ember, feet, Candle, 1, 0.9f, 0.16f, 2.2f, 90, 25, 0.2f);
                if (UnityEngine.Random.value < 0.12f) Fx.Flash(Art.RingTex, u.Feet, Candle.WithA(0.5f), 0.6f, 2.4f, 1.2f, 0, 1.1f, Fx.OrderBack);
            }
            else
            {
                // Indigo motes drifting up like loose thread, and now and then a faint sigil underfoot.
                Fx.Burst(Fx.Kind.Ember, feet, UnityEngine.Random.value < 0.5f ? Indigo : Thread, 1, 0.7f, 0.15f, 2.4f, 80, 60, 0.3f);
                if (UnityEngine.Random.value < 0.1f) Fx.Flash(Art.HexTex, u.Feet, Indigo.WithA(0.45f), 0.6f, 2.2f, 1.3f, UnityEngine.Random.Range(0, 60), 1.1f, Fx.OrderBack);
            }
        }

        // ---------- Liv ----------

        static IEnumerator CandleHymn(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            var t = ts[0];
            // Seven candle flames light in a crown above her, then a ray of candlelight lands on the target.
            var crown = a.Top + Vector3.up * 0.5f;
            for (int i = 0; i < 7; i++)
            {
                float ang = (i / 7f) * Mathf.PI * 2;
                Fx.Burst(Fx.Kind.Ember, crown + new Vector3(Mathf.Cos(ang) * 0.8f, Mathf.Sin(ang) * 0.25f, 0), Candle, 3, 0.8f, 0.22f, 0.7f, 90, 30, 0.05f);
            }
            Sfx.Play(Sfx.Heal, 0.5f, 1.3f);
            yield return new WaitForSeconds(0.22f);
            var ray = Fx.Line(Art.BeamTex, Candle, 0.1f, 2, 3f);
            ray.SetPosition(0, crown); ray.SetPosition(1, t.Center);
            yield return Tween.Value(0.14f, k => { if (ray) ray.widthMultiplier = Mathf.Lerp(0.1f, 0.9f, k); }, Ease.OutCubic);
            Fx.Flash(Art.GlowTex, t.Center, Dawn, 1f, 3.2f, 0.35f, 0, 3f);
            Fx.Burst(Fx.Kind.Spark, t.Center, Candle, 16, 7f, 0.22f, 0.4f);
            Fx.Impact(t.Center, Candle, 0.9f);
            Sfx.Play(Sfx.Hit, 0.7f, 1.2f);
            impact(0);
            yield return Tween.Value(0.2f, k => { if (ray) ray.widthMultiplier = Mathf.Lerp(0.9f, 0, k); }, Ease.InQuad);
            if (ray) UnityEngine.Object.Destroy(ray.gameObject);
        }

        static IEnumerator SaintsProcession(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            yield return Charge(a, Candle, 0.3f);
            Sfx.Play(Sfx.Heal, 0.8f, 0.9f);
            // A procession of candle flames walks from Liv to each ally in turn; each ally gets a halo and a hymn ring.
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                for (int k = 0; k < 4; k++)
                    App.I.StartCoroutine(Fx.Projectile(a.Center + new Vector3(0, 0.3f * k, 0), t.Top, Candle, 0.45f, 0.35f + k * 0.05f, 0.5f, Fx.Kind.Ember));
            }
            yield return new WaitForSeconds(0.42f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Flash(Art.RingTex, t.Top + Vector3.up * 0.3f, Dawn, 0.4f, 1.5f, 0.9f, 0, 2.4f);
                Fx.Flash(Art.RingTex, t.Feet, Candle, 0.5f, 3.4f, 0.7f, 0, 2f, Fx.OrderBack);
                Fx.Burst(Fx.Kind.Plus, t.Feet + Vector3.up * 0.5f, Dawn, 8, 1.8f, 0.35f, 1f, 90, 50, 0.8f);
                Fx.Burst(Fx.Kind.Ember, t.Feet, Candle, 16, 2.4f, 0.18f, 1.2f, 90, 40, 0.8f);
                impact(i);
                yield return new WaitForSeconds(0.06f);
            }
            yield return new WaitForSeconds(0.35f);
        }

        static IEnumerator LongestDawn(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            // The field darkens to the longest night, then a gold dawn breaks behind the allies.
            App.I.StartCoroutine(FieldTint(new Color(0.15f, 0.18f, 0.45f), 0.55f, 1.3f, 0.6f));
            yield return Charge(a, Candle, 0.45f);
            Sfx.Play(Sfx.Ult, 0.49f, 0.9f);
            var center = ts.Count > 0 ? Centroid(ts) : a.Center;
            var sun = center + Vector3.up * 3.5f;
            Fx.Flash(Art.GlowTex, sun, Dawn, 2f, 14f, 1.4f, 0, 2.6f, Fx.OrderBack, Ease.OutCubic, 0.5f);
            for (int r = 0; r < 12; r++)
                Fx.Flash(Art.BeamTex, sun, Candle, 1f, 10f, 1.1f, r * 30f, 2f, Fx.OrderBack, Ease.OutCubic, 0.4f);
            Fx.Shake(0.5f);
            yield return new WaitForSeconds(0.3f);
            // Allies: candlelight falls on each, then a shield of light closes around them.
            Sfx.Play(Sfx.Heal, 0.9f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Burst(Fx.Kind.Ember, t.Top + Vector3.up * 2.5f, Candle, 26, 2.5f, 0.22f, 1.4f, -90, 50, 1f);
                Fx.Flash(Art.RingTex, t.Feet, Dawn, 0.5f, 4.5f, 0.8f, 0, 2.2f, Fx.OrderBack);
                var hex = Fx.GlowSprite(Art.HexTex, t.Center, Candle, 0.5f, 0, 2.2f);
                App.I.StartCoroutine(HexPulse(hex, 3.6f));
                Fx.Burst(Fx.Kind.Plus, t.Feet + Vector3.up * 0.5f, Dawn, 10, 2f, 0.38f, 1.1f, 90, 50, 0.8f);
                impact(i);
                yield return new WaitForSeconds(0.07f);
            }
            // Enemies: the sunrise blinds them.
            yield return new WaitForSeconds(0.2f);
            Sfx.Play(Sfx.Boom, 0.6f, 1.4f);
            foreach (var e in Others(a, true))
            {
                Fx.Flash(Art.GlowTex, e.Center, Color.white, 1.5f, 5f, 0.45f, 0, 3.2f);
                Fx.Burst(Fx.Kind.Spark, e.Center, Dawn, 22, 9f, 0.25f, 0.45f);
            }
            Fx.Shake(0.6f);
            yield return new WaitForSeconds(0.45f);
        }

        // ---------- Isolde ----------

        /// <summary>A glowing indigo thread that winds from one point to another, then fades.</summary>
        static IEnumerator Spin(Vector3 from, Vector3 to, float dur, float sway, Color c)
        {
            const int n = 14;
            var lr = Fx.Line(Art.BeamTex, c, 0.18f, n, 2.8f);
            float seed = UnityEngine.Random.value * 10;
            yield return Tween.Value(dur, k =>
            {
                if (!lr) return;
                for (int i = 0; i < n; i++)
                {
                    float f = i / (n - 1f) * k;
                    var p = Vector3.Lerp(from, to, f) + Vector3.up * Mathf.Sin(f * 9f + seed) * sway * (1 - f);
                    lr.SetPosition(i, p);
                }
            }, Ease.OutCubic);
            yield return Tween.Value(0.3f, k => { if (lr) lr.widthMultiplier = 0.18f * (1 - k); }, Ease.InQuad);
            if (lr) UnityEngine.Object.Destroy(lr.gameObject);
        }

        static IEnumerator SpindlePrick(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            var t = ts[0];
            Fx.Burst(Fx.Kind.Ember, a.Center, Thread, 10, 1.6f, 0.18f, 0.6f);
            Sfx.Play(Sfx.Whoosh, 0.6f, 1.3f);
            yield return Spin(a.Center, t.Center, 0.24f, 0.6f, Indigo);
            Fx.Flash(Art.SparkTex, t.Center, Thread, 0.4f, 2.4f, 0.25f, 35, 3.2f);
            Sigil(t.Center, Indigo, 2.4f);
            Fx.Impact(t.Center, Indigo, 0.8f);
            Sfx.Play(Sfx.Hit, 0.7f, 1.3f);
            impact(0);
            yield return new WaitForSeconds(0.15f);
        }

        static IEnumerator TwelveNights(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            yield return Charge(a, Indigo, 0.3f);
            Sfx.Play(Sfx.Ult, 0.32f, 1.4f);
            // Twelve indigo candles light in a row over the enemies, then each one strikes down.
            var center = Centroid(ts);
            var marks = new List<Vector3>();
            for (int i = 0; i < 12; i++)
            {
                var p = center + new Vector3((i - 5.5f) * 0.7f, 3.2f + Mathf.Sin(i) * 0.2f, 0);
                marks.Add(p);
                Fx.Flash(Art.GlowTex, p, Thread, 0.2f, 0.9f, 0.9f, 0, 2.6f, Fx.OrderFx, Ease.OutCubic, 0.6f);
            }
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < marks.Count; i++)
            {
                var t = ts[i % ts.Count];
                App.I.StartCoroutine(Fx.Bolt(marks[i], t.Center, Indigo, 0.3f, 0.25f, 8, 0.25f));
                if (i >= marks.Count - ts.Count)
                {
                    int ti = i - (marks.Count - ts.Count);
                    Sigil(ts[ti].Center, Indigo, 2.6f);
                    Fx.Impact(ts[ti].Center, Indigo, 0.9f);
                    impact(ti);
                }
                Sfx.Play(Sfx.Zap, 0.35f, 1.5f + i * 0.03f);
                yield return new WaitForSeconds(0.045f);
            }
            Fx.Shake(0.4f);
            yield return new WaitForSeconds(0.25f);
        }

        static IEnumerator YearShut(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            // The field goes indigo-black; a black eclipse rises over the enemies, threads from every
            // enemy wind into it, and it slams shut.
            App.I.StartCoroutine(FieldTint(new Color(0.12f, 0.08f, 0.35f), 0.7f, 1.6f, 0.7f));
            yield return Charge(a, Indigo, 0.5f);
            Sfx.Play(Sfx.Ult, 0.52f, 0.75f);
            var center = Centroid(ts);
            var eclipse = center + Vector3.up * 3.2f;
            Fx.Burst(Fx.Kind.Smoke, eclipse, new Color(0.05f, 0.03f, 0.12f, 0.9f), 18, 1.2f, 1.6f, 1.6f, 90, 360, 0.6f);
            var ring = Fx.GlowSprite(Art.RingTex, eclipse, Thread, 1f, 0, 2.6f);
            App.I.StartCoroutine(Tween.Value(1.3f, k => { if (ring) { ring.transform.localScale = Vector3.one * Mathf.Lerp(1f, 5f, Ease.OutCubic(Mathf.Min(1, k * 2))); ring.transform.Rotate(0, 0, 300 * Time.deltaTime); } }));
            foreach (var t in ts) App.I.StartCoroutine(Spin(t.Center, eclipse, 0.5f, 0.9f, Thread));
            foreach (var t in ts) Fx.Burst(Fx.Kind.Ember, t.Center, Thread, 14, 2.5f, 0.2f, 0.8f, 90, 60);
            yield return new WaitForSeconds(0.65f);
            // Shut: the ring snaps closed and every enemy is struck at once.
            yield return Tween.Value(0.12f, k => { if (ring) ring.transform.localScale = Vector3.one * Mathf.Lerp(5f, 0.3f, k); }, Ease.InCubic);
            if (ring) UnityEngine.Object.Destroy(ring.gameObject);
            Sfx.Play(Sfx.Boom, 1f, 0.7f);
            Fx.Flash(Art.GlowTex, eclipse, Thread, 1f, 10f, 0.5f, 0, 3.2f);
            for (int i = 0; i < ts.Count; i++)
            {
                App.I.StartCoroutine(Fx.Bolt(eclipse, ts[i].Center, Indigo, 0.6f, 0.4f, 12, 0.5f));
                Sigil(ts[i].Center, Indigo, 3.4f);
                Fx.Burst(Fx.Kind.Spark, ts[i].Center, Thread, 24, 10f, 0.25f, 0.45f);
                Fx.Impact(ts[i].Center, Indigo, 1.4f);
                impact(i);
            }
            Fx.Shake(0.9f);
            yield return Fx.HitStop(Fx.HitStopMax);
            yield return new WaitForSeconds(0.4f);
        }

        // ---------- A-rank signature ultimates ----------

        static IEnumerator TopperNova(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var t = ts[0];
            var home = a.Body.position;
            yield return Charge(a, Dawn, 0.35f);
            // The star on her spear blooms, she thrusts, and it goes nova on the target.
            var star = a.Top + Vector3.up * 0.4f;
            for (int i = 0; i < 4; i++) Fx.Flash(Art.SparkTex, star, Dawn, 0.5f, 2.6f, 0.4f, i * 45, 3.2f);
            yield return DashTo(a, Toward(a, t, 1.3f), 0.14f);
            Sfx.Play(Sfx.Boom, 0.8f, 1.3f);
            Fx.Flash(Art.GlowTex, t.Center, Color.white, 1.5f, 9f, 0.5f, 0, 3.4f);
            for (int i = 0; i < 5; i++) Fx.Flash(Art.SparkTex, t.Center, c, 1.5f, 7f, 0.45f, i * 72, 3f);
            Fx.Flash(Art.RingTex, t.Center, c, 0.5f, 7f, 0.5f, 0, 2.4f);
            Fx.Burst(Fx.Kind.Spark, t.Center, Dawn, 50, 13f, 0.28f, 0.5f);
            Fx.Impact(t.Center, c, 1.5f);
            impact(0);
            Fx.Shake(0.7f);
            yield return Fx.HitStop(Fx.HitStopMax);
            yield return new WaitForSeconds(0.15f);
            yield return Return(a, home, 0.25f);
        }

        static IEnumerator CoalIron(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var t = ts[0];
            var home = a.Body.position;
            var coal = new Color(1f, 0.45f, 0.18f);
            yield return Windup(a, 0.25f);
            Fx.Burst(Fx.Kind.Ember, a.Center, coal, 18, 2f, 0.2f, 0.8f);
            yield return DashTo(a, Toward(a, t, 1.2f), 0.14f);
            // The iron switches crack down; the coal bursts in orange fire edged with indigo.
            Sfx.Play(Sfx.Chain, 0.9f, 0.8f);
            for (int i = 0; i < 3; i++) Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.2f), 2.6f, 4.2f, 0.25f, 200 + i * 20, 3.2f);
            Sfx.Play(Sfx.Boom, 0.9f, 0.8f);
            Fx.Burst(Fx.Kind.Debris, t.Feet, new Color(0.15f, 0.13f, 0.14f), 18, 6.5f, 0.32f, 0.9f, 90, 140, 0.4f, 0.5f, 400);
            Fx.Burst(Fx.Kind.Ember, t.Center, coal, 40, 7f, 0.28f, 0.9f);
            Fx.Flash(Art.RingTex, t.Feet, Indigo, 0.5f, 6f, 0.45f, 0, 2.4f);
            Fx.Impact(t.Center, coal, 1.5f);
            impact(0);
            Fx.Shake(0.8f);
            yield return Fx.HitStop(Fx.HitStopMax);
            yield return new WaitForSeconds(0.15f);
            yield return Return(a, home, 0.25f);
        }

        static IEnumerator EveExpress(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var home = a.Body.position;
            yield return Charge(a, c, 0.35f);
            // A lightning sleigh run: he streaks across the whole enemy line, leaving a crackling trail.
            Sfx.Play(Sfx.Ult, 0.42f, 1.3f);
            var order = ts.OrderBy(t => t.Center.x).ToList();
            var prev = a.Center;
            for (int i = 0; i < order.Count; i++)
            {
                var t = order[i];
                App.I.StartCoroutine(Fx.Bolt(prev, t.Center, c, 0.6f, 0.4f, 12, 0.4f));
                Fx.Burst(Fx.Kind.Frost, t.Feet, Color.white, 12, 4f, 0.2f, 0.6f, 90, 120, 0.4f);
                Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.3f), 2.6f, 4.4f, 0.22f, 10, 3.4f);
                Fx.Impact(t.Center, c, 1.2f);
                impact(ts.IndexOf(t));
                Sfx.Play(Sfx.Zap, 0.8f, 1f + i * 0.1f);
                prev = t.Center;
                yield return new WaitForSeconds(0.09f);
            }
            Fx.Burst(Fx.Kind.Spark, prev, c, 40, 14f, 0.3f, 0.45f);
            Fx.Shake(0.6f);
            yield return Fx.HitStop(Fx.HitStopMin);
            yield return Return(a, home, 0.2f);
        }

        static IEnumerator SilentNight(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            // A gust of snow, every bell on the field rings, and frost cuts open an X across each enemy.
            Fx.Burst(Fx.Kind.Smoke, a.Feet, new Color(0.9f, 0.95f, 1f, 0.7f), 14, 3f, 1.4f, 1f, 90, 140, 0.6f);
            Fx.Burst(Fx.Kind.Frost, a.Center, Color.white, 30, 5f, 0.2f, 1f);
            Sfx.Play(Sfx.Whoosh, 0.9f, 0.7f);
            yield return new WaitForSeconds(0.25f);
            var bell = new Color(1f, 0.82f, 0.4f);
            foreach (var t in ts) Fx.Burst(Fx.Kind.Spark, t.Top + Vector3.up * 0.4f, bell, 8, 3f, 0.2f, 0.5f);
            Sfx.Play(Sfx.Ice, 0.8f, 1.4f);
            yield return new WaitForSeconds(0.15f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.4f), 3f, 4.6f, 0.3f, 45, 3.4f);
                Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.4f), 3f, 4.6f, 0.3f, 135, 3.4f);
                Fx.Burst(Fx.Kind.Frost, t.Center, c, 18, 6f, 0.22f, 0.7f);
                Fx.Impact(t.Center, c, 1.2f);
                impact(i);
                yield return new WaitForSeconds(0.08f);
            }
            Fx.Shake(0.6f);
            yield return Fx.HitStop(Fx.HitStopMin);
            yield return new WaitForSeconds(0.2f);
        }

        // ---------- kit effects (B, C and D ranks, and the A ranks' other abilities) ----------

        static IEnumerator StarThrust(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var t = ts[0];
            var home = a.Body.position;
            yield return Windup(a, 0.15f);
            yield return DashTo(a, Toward(a, t, 1.3f), 0.13f);
            Fx.Flash(Art.SparkTex, t.Center, Dawn, 0.8f, 3.6f, 0.25f, 0, 3.2f);
            Fx.Flash(Art.SparkTex, t.Center, Dawn, 0.8f, 3.6f, 0.25f, 90, 3.2f);
            Fx.Impact(t.Center, c, 1f);
            Sfx.Play(Sfx.Slash, 0.8f, 1.2f);
            impact(0);
            yield return new WaitForSeconds(0.1f);
            yield return Return(a, home, 0.22f);
        }

        static IEnumerator TinselFlash(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.25f);
            Sfx.Play(Sfx.Zap, 0.6f, 1.6f);
            var green = new Color(0.45f, 0.9f, 0.55f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Burst(Fx.Kind.Spark, t.Center, i % 2 == 0 ? c : green, 22, 8f, 0.22f, 0.45f);
                Fx.Flash(Art.GlowTex, t.Center, Color.white, 1f, 3.8f, 0.35f, 0, 3f);
                Fx.Impact(t.Center, c, 0.8f);
                impact(i);
            }
            Fx.Shake(0.3f);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator GiftSack(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            Fx.Flash(Art.GlowTex, a.Center, c, 1f, 3f, 0.4f, 0, 2.6f);
            Sfx.Play(Sfx.Heal, 0.7f, 1.2f);
            var red = new Color(0.95f, 0.3f, 0.3f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                App.I.StartCoroutine(Fx.Projectile(a.Center, t.Top, i % 2 == 0 ? c : red, 0.5f, 0.35f, 1.4f, Fx.Kind.Glow));
            }
            yield return new WaitForSeconds(0.36f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Burst(Fx.Kind.Petal, t.Top, i % 2 == 0 ? c : red, 12, 3f, 0.3f, 1f, 90, 120, 0.3f, 0.5f, 200);
                Fx.Flash(Art.RingTex, t.Feet, c, 0.5f, 3f, 0.5f, 0, 2f, Fx.OrderBack);
                impact(i);
            }
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator FullBeam(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            // Shields close on the team, then the lens throws one wide beam across the enemy line.
            foreach (var f in Others(a, false))
            {
                var hex = Fx.GlowSprite(Art.HexTex, f.Center, c, 0.5f, 0, 2.2f);
                App.I.StartCoroutine(HexPulse(hex, 3.2f));
            }
            Sfx.Play(Sfx.Shield, 0.8f);
            yield return Charge(a, c, 0.3f);
            var center = Centroid(ts);
            var beam = Fx.Line(Art.BeamTex, Color.Lerp(c, Color.white, 0.4f), 0.2f, 2, 3.2f);
            beam.SetPosition(0, a.Center); beam.SetPosition(1, center);
            Sfx.Play(Sfx.Ult, 0.35f, 1.4f);
            yield return Tween.Value(0.2f, k => { if (beam) beam.widthMultiplier = Mathf.Lerp(0.2f, 3f, k); }, Ease.OutExpo);
            for (int i = 0; i < ts.Count; i++)
            {
                Fx.Flash(Art.GlowTex, ts[i].Center, Color.white, 1.5f, 5f, 0.4f, 0, 3f);
                Fx.Impact(ts[i].Center, c, 1f);
                impact(i);
            }
            Fx.Shake(0.5f);
            yield return Tween.Value(0.3f, k => { if (beam) beam.widthMultiplier = Mathf.Lerp(3f, 0, k); }, Ease.InQuad);
            if (beam) UnityEngine.Object.Destroy(beam.gameObject);
        }

        static IEnumerator CameraFlash(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool all)
        {
            // The flashbulb pops at the camera, then a white burst on the target(s).
            Fx.Flash(Art.GlowTex, a.Top, Color.white, 0.5f, all ? 5f : 3f, 0.3f, 0, 3.5f);
            Fx.Burst(Fx.Kind.Spark, a.Top, Color.white, all ? 24 : 12, 8f, 0.2f, 0.35f);
            Sfx.Play(Sfx.Zap, 0.6f, 2f);
            yield return new WaitForSeconds(0.1f);
            for (int i = 0; i < ts.Count; i++)
            {
                Fx.Flash(Art.GlowTex, ts[i].Center, Color.white, 1f, all ? 4.5f : 3.4f, 0.3f, 0, 3.2f);
                Fx.Flash(Art.RingTex, ts[i].Center, c, 0.4f, 3f, 0.35f, 0, 2.2f);
                Fx.Impact(ts[i].Center, c, 0.8f);
                impact(i);
            }
            if (all) Fx.Shake(0.35f);
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator UmbralMark(IFxUnit a, List<IFxUnit> ts, Action<int> impact)
        {
            yield return Charge(a, Indigo, 0.25f);
            Sfx.Play(Sfx.HeavyHit, 0.7f, 0.8f);
            for (int i = 0; i < ts.Count; i++)
            {
                Sigil(ts[i].Center, Indigo, 2.8f);
                Fx.Burst(Fx.Kind.Ember, ts[i].Center, Thread, 12, 2.5f, 0.2f, 0.7f);
                Fx.Impact(ts[i].Center, Indigo, 0.9f);
                impact(i);
            }
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator NineLives(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var t = ts[0];
            var home = a.Body.position;
            yield return Windup(a, 0.2f);
            yield return DashTo(a, Toward(a, t, 1.1f), 0.12f);
            // Nine claw marks rip across the target, faster each time; the ninth lands the damage.
            for (int i = 0; i < 9; i++)
            {
                Fx.Flash(Art.SlashTex, t.Center + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.3f), Color.Lerp(c, Color.white, 0.3f), 2f, 3.4f, 0.18f, UnityEngine.Random.Range(0, 360), 3.2f);
                Sfx.Play(Sfx.Slash, 0.4f, 1.2f + i * 0.05f);
                yield return new WaitForSeconds(0.05f - i * 0.003f);
            }
            Fx.Burst(Fx.Kind.Spark, t.Center, c, 30, 10f, 0.25f, 0.45f);
            Fx.Impact(t.Center, c, 1.4f);
            impact(0);
            Fx.Shake(0.6f);
            yield return Fx.HitStop(Fx.HitStopMax);
            yield return Return(a, home, 0.22f);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>What a choreography needs from a unit on the battlefield.</summary>
    public interface IFxUnit
    {
        Vector3 Center { get; }
        Vector3 Top { get; }
        Vector3 Feet { get; }
        Transform Body { get; }
        bool IsEnemy { get; }
    }

    /// <summary>
    /// One choreography per skill effect key. Each moves the attacker, plays effects and calls
    /// impact(i) at the moment target i is hit, so the battle screen can show damage in sync.
    /// </summary>
    public static partial class SkillFx
    {
        public static IEnumerator Play(string fx, SkillKind kind, bool ultimate, IFxUnit a, List<IFxUnit> targets, Color color, Action<int> impact)
        {
            switch (fx)
            {
                case "chain": return Chain(a, targets, color, impact, false);
                case "surge-hook": return Chain(a, targets, color, impact, true);
                case "tether-storm": return TetherStorm(a, targets, color, impact);
                case "slash": return kind == SkillKind.All ? Sweep(a, targets, color, impact, false) : Slash(a, targets, color, impact, 1);
                case "crimson-arc": return Sweep(a, targets, Palette.Hex("#F43F5E"), impact, true);
                case "claw": return Claw(a, targets, color, impact);
                case "punch": return Punch(a, targets, color, impact, false);
                case "meteor-fist": return Punch(a, targets, color, impact, true);
                case "slam": return kind == SkillKind.All ? Quake(a, targets, color, impact) : Punch(a, targets, color, impact, false);
                case "arrow": return Arrow(a, targets, color, impact, false);
                case "volt-arrow": return Arrow(a, targets, color, impact, true);
                case "volt": return Volt(a, targets, color, impact);
                case "spark": return kind == SkillKind.All ? ThunderRain(a, targets, color, impact) : Volt(a, targets, color, impact);
                case "thunder-rain": return ThunderRain(a, targets, color, impact);
                case "arc-storm": return ArcStorm(a, targets, color, impact);
                case "fire": return Fire(a, targets, color, impact, false);
                case "fireball": return Fire(a, targets, color, impact, true);
                case "meteor": return Meteor(a, targets, color, impact);
                case "ice": return Ice(a, targets, color, impact, false);
                case "ice-lance": return Ice(a, targets, color, impact, true);
                case "blizzard": return Blizzard(a, targets, color, impact);
                case "petals": return Petals(a, targets, color, impact);
                case "spirit": return Spirit(a, targets, color, impact);
                case "acid": return Acid(a, targets, color, impact);
                case "hell": return Hell(a, targets, color, impact);
                case "verdict": return Verdict(a, targets, color, impact);
                case "rampage": return Rampage(a, targets, color, impact);
                case "heal": return Heal(a, targets, color, impact, false);
                case "sanctuary": return Heal(a, targets, color, impact, true);
                case "shield": return Shield(a, targets, color, impact, false);
                case "titan-wall": return Shield(a, targets, color, impact, true);
                default:
                    // Signature and kit effects of the 2026-12-20 hunters (SkillFx.Signature.cs).
                    var sig = Signature(fx, kind, ultimate, a, targets, color, impact);
                    if (sig != null) return sig;
                    break;
            }
            // Unknown key: pick by kind so new content still animates.
            switch (kind)
            {
                case SkillKind.Heal: return Heal(a, targets, color, impact, false);
                case SkillKind.Shield: return Shield(a, targets, color, impact, false);
                case SkillKind.All: return Sweep(a, targets, color, impact, false);
                default: return Slash(a, targets, color, impact, 1);
            }
        }

        /// <summary>Seconds before the clip's contact frame that an effect starts, when its own build-up is part of the move.</summary>
        public static float Lead(string fx) => fx == "tether-storm" ? 0.15f : 0f;

        /// <summary>
        /// Plays one target's effect on every target, 0.08 s apart, and ends when the last one has.
        /// Group skills use this so that everyone they hit is seen being hit.
        /// </summary>
        static IEnumerator Each(List<IFxUnit> ts, Func<int, IEnumerator> one)
        {
            var running = new List<Coroutine>();
            for (int i = 0; i < ts.Count; i++)
            {
                if (i > 0) yield return new WaitForSeconds(0.08f);
                running.Add(App.I.StartCoroutine(one(i)));
            }
            foreach (var r in running) yield return r;
        }

        // ---------- movement ----------

        static Vector3 Toward(IFxUnit a, IFxUnit t, float stop) => t.Center + (a.Center - t.Center).normalized * stop;

        /// <summary>
        /// True while the battle screen moves this unit itself, in time with its 3D clip. Body moves
        /// and squashes below then do nothing, so the effects land on the clip's contact frame.
        /// </summary>
        static bool Still(IFxUnit a) => a is UnitView v && v.Staged;

        static IEnumerator MoveBody(IFxUnit a, Vector3 to, float dur, Func<float, float> ease)
        {
            if (Still(a)) yield break;
            yield return Tween.Move(a.Body, to, dur, ease);
        }

        static IEnumerator DashTo(IFxUnit a, Vector3 worldCenter, float dur)
        {
            if (Still(a)) yield break;
            var off = a.Body.position - a.Center;
            Sfx.Play(Sfx.Whoosh, 0.6f);
            yield return MoveBody(a, worldCenter + off, dur, Ease.InCubic);
        }

        static IEnumerator Return(IFxUnit a, Vector3 home, float dur) => MoveBody(a, home, dur, Ease.OutCubic);

        static IEnumerator Windup(IFxUnit a, float dur = 0.18f)
        {
            if (Still(a)) yield break;
            var b = a.Body; var s = b.localScale;
            yield return Tween.Value(dur, k => { if (b) b.localScale = new Vector3(s.x * (1 - 0.06f * k), s.y * (1 + 0.08f * k), s.z); }, Ease.OutQuad);
            yield return Tween.Value(0.08f, k => { if (b) b.localScale = Vector3.Lerp(new Vector3(s.x * 0.94f, s.y * 1.08f, s.z), s, k); }, Ease.OutQuad);
        }

        static IEnumerator Charge(IFxUnit a, Color c, float dur = 0.35f)
        {
            Fx.Flash(Art.RingTex, a.Center, c, 3.2f, 0.6f, dur, 0, 2.5f, Fx.OrderFx, Ease.InQuad, 0.6f);
            if (Still(a))
            {
                // A staged 3D hunter already wound up in its clip and is on the contact frame now:
                // the glow shows, but the hit doesn't wait for it.
                Fx.Burst(Fx.Kind.Glow, a.Center, c, 8, -3.5f, 0.35f, dur * 0.8f, 90, 360, 1.6f);
                yield break;
            }
            for (int i = 0; i < 3; i++)
            {
                Fx.Burst(Fx.Kind.Glow, a.Center, c, 4, -3.5f, 0.35f, dur * 0.8f, 90, 360, 1.6f);
                yield return new WaitForSeconds(dur / 3);
            }
        }

        // ---------- blades and chains ----------

        static IEnumerator Chain(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool hook)
        {
            var t = ts[0];
            yield return Windup(a);
            Sfx.Play(Sfx.Chain, 0.8f);
            var from = a.Center + Vector3.up * (a.IsEnemy ? -0.3f : 0.4f);
            var lr = Fx.Line(Art.ChainTex, c, 0.32f, 2, 2.6f, true, 3f);
            var glow = Fx.Line(Art.BeamTex, c, 0.7f, 2, 1.4f);
            yield return Tween.Value(0.16f, k => { var p = Vector3.Lerp(from, t.Center, k); lr.SetPosition(0, from); lr.SetPosition(1, p); glow.SetPosition(0, from); glow.SetPosition(1, p); }, Ease.OutCubic);
            Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.3f), 1.8f, 2.6f, 0.22f, UnityEngine.Random.Range(0, 360), 3f);
            Fx.Impact(t.Center, c, hook ? 1.3f : 1f);
            Sfx.Play(hook ? Sfx.HeavyHit : Sfx.Hit, 0.8f);
            // The target's own hit reaction does the yank (UnitView.Pull), so it does not fight the knock-back.
            var hooked = hook ? t as UnitView : null;
            if (hooked != null) hooked.PullToward = from;
            impact(0);
            if (hooked != null) hooked.PullToward = null;
            if (hook)
            {
                // Gold sigil flares as the target is pulled in.
                Fx.Flash(Art.HexTex, t.Center, c, 1.2f, 2.2f, 0.5f, 0, 2f);
                Fx.Shake(0.35f);
                yield return Fx.HitStop(0.07f);
                yield return new WaitForSeconds(0.12f);
            }
            yield return Tween.Value(0.18f, k => { var p = Vector3.Lerp(t.Center, from, k); if (lr) lr.SetPosition(1, p); if (glow) glow.SetPosition(1, p); }, Ease.InCubic);
            UnityEngine.Object.Destroy(lr.gameObject); UnityEngine.Object.Destroy(glow.gameObject);
        }

        static IEnumerator TetherStorm(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var home = a.Body.position;
            yield return Charge(a, c, 0.4f);
            // Kai rises, the chain spins out into a molten gold storm over every enemy.
            yield return MoveBody(a, home + Vector3.up * 1.1f, 0.25f, Ease.OutCubic);
            var center = Centroid(ts);
            var lines = new List<LineRenderer>();
            for (int i = 0; i < 6; i++) lines.Add(Fx.Line(Art.ChainTex, c, 0.28f, 2, 3f, true, 3f));
            Sfx.Play(Sfx.Chain, 1f);
            Sfx.Play(Sfx.Ult, 0.42f);
            var vortex = Fx.GlowSprite(Art.RingTex, center, c, 1f, 0, 3f);
            // 360-degree chain vortex around Kai himself: two counter-rotating horizontal
            // chain rings (XZ plane) plus the lines lashing out to the enemies.
            var rings = new List<LineRenderer>();
            for (int i = 0; i < 2; i++) rings.Add(Fx.Line(Art.ChainTex, Palette.SurgeGold, 0.22f, 25, 3f, true, 3f));
            // Short enough that the burst lands while Kai is still in the move, not back in idle.
            float dur = 0.55f, t = 0;
            int hitTick = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                var src = a.Center + Vector3.up * 0.4f;
                for (int i = 0; i < lines.Count; i++)
                {
                    float ang = (i / (float)lines.Count) * 360f + k * 900f;
                    float r = Mathf.Lerp(0.5f, 3.2f, Mathf.Sin(k * Mathf.PI));
                    var tip = center + Quaternion.Euler(0, 0, ang) * Vector3.right * r;
                    lines[i].SetPosition(0, src); lines[i].SetPosition(1, tip);
                }
                if (vortex) { vortex.transform.localScale = Vector3.one * Mathf.Lerp(1f, 6f, k); vortex.transform.Rotate(0, 0, 400 * Time.deltaTime); }
                for (int ri = 0; ri < rings.Count; ri++)
                {
                    float rr = Mathf.Lerp(0.6f, 2.6f, Mathf.Sin(k * Mathf.PI)) * (ri == 0 ? 1f : 0.72f);
                    float spin = k * (ri == 0 ? 1080f : -840f);
                    var c0 = a.Center + Vector3.up * (ri == 0 ? 0.2f : -0.5f);
                    for (int seg = 0; seg < 25; seg++)
                    {
                        float ang = (seg / 24f) * 360f + spin;
                        rings[ri].SetPosition(seg, c0 + Quaternion.Euler(0, ang, 0) * Vector3.right * rr
                            + Vector3.up * Mathf.Sin((seg / 24f) * Mathf.PI * 4 + spin * Mathf.Deg2Rad) * 0.18f);
                    }
                }
                if (k > hitTick * 0.25f + 0.2f && hitTick < 3)
                {
                    hitTick++;
                    foreach (var tt in ts) { Fx.Burst(Fx.Kind.Spark, tt.Center, c, 10, 8f, 0.3f, 0.3f); Fx.Flash(Art.SlashTex, tt.Center, c, 1.5f, 2.2f, 0.2f, UnityEngine.Random.Range(0, 360), 3f); }
                    Sfx.Play(Sfx.Slash, 0.6f, 1f + hitTick * 0.1f);
                    Fx.Shake(0.2f);
                }
                yield return null;
            }
            foreach (var l in lines) UnityEngine.Object.Destroy(l.gameObject);
            foreach (var l in rings) UnityEngine.Object.Destroy(l.gameObject);
            if (vortex) UnityEngine.Object.Destroy(vortex.gameObject);
            Fx.Flash(Art.GlowTex, center, Palette.SurgeCore, 2f, 9f, 0.45f, 0, 3.5f);
            Fx.Flash(Art.RingTex, center, c, 1f, 10f, 0.55f, 0, 3f);
            Fx.Burst(Fx.Kind.Ember, center, c, 60, 7f, 0.25f, 1.1f, 90, 360, 1.5f);
            Sfx.Play(Sfx.Boom, 0.9f);
            Fx.Shake(0.9f);
            for (int i = 0; i < ts.Count; i++) { Fx.Impact(ts[i].Center, c, 1.4f); impact(i); }
            yield return Fx.HitStop(0.1f);
            yield return MoveBody(a, home, 0.3f, Ease.OutCubic);
        }

        static IEnumerator Slash(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, int hits)
        {
            var t = ts[0];
            var home = a.Body.position;
            yield return Windup(a);
            yield return DashTo(a, Toward(a, t, 1.4f), 0.14f);
            Sfx.Play(Sfx.Slash, 0.9f);
            float rot = a.IsEnemy ? 200 : 20;
            Fx.Flash(Art.SlashTex, t.Center, Color.Lerp(c, Color.white, 0.25f), 2.4f, 3.2f, 0.22f, rot, 3.2f);
            Fx.Burst(Fx.Kind.Spark, t.Center, c, 16, 10f, 0.3f, 0.3f, rot - 60, 70);
            Fx.Impact(t.Center, c);
            Sfx.Play(Sfx.Hit, 0.7f);
            impact(0);
            Fx.Shake(0.25f);
            yield return Fx.HitStop(0.05f);
            yield return new WaitForSeconds(0.08f);
            yield return Return(a, home, 0.22f);
        }

        static IEnumerator Claw(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var home = a.Body.position;
            yield return Windup(a, 0.14f);
            var center = Centroid(ts);
            yield return DashTo(a, center + (a.Center - center).normalized * 1.3f, 0.13f);
            yield return Each(ts, i => ClawOne(ts[i], c, () => impact(i)));
            yield return Return(a, home, 0.22f);
        }

        static IEnumerator ClawOne(IFxUnit t, Color c, Action hit)
        {
            for (int i = 0; i < 3; i++)
            {
                var off = new Vector3((i - 1) * 0.35f, 0, 0);
                Fx.Flash(Art.SparkTex, t.Center + off, Color.Lerp(c, Color.white, 0.3f), 2.4f, 2.8f, 0.18f, -65, 3f);
            }
            Fx.Burst(Fx.Kind.Spark, t.Center, c, 12, 8f, 0.28f, 0.3f);
            Fx.Impact(t.Center, c, 0.8f);
            Sfx.Play(Sfx.Hit, 0.7f, 0.9f);
            hit();
            Fx.Shake(0.2f);
            yield return new WaitForSeconds(0.1f);
        }

        static IEnumerator Sweep(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool big)
        {
            var home = a.Body.position;
            var center = Centroid(ts);
            yield return Windup(a, 0.2f);
            if (big) yield return Charge(a, c, 0.3f);
            yield return DashTo(a, center + (a.Center - center).normalized * 2.0f, 0.16f);
            Sfx.Play(Sfx.Slash, 1f, big ? 0.8f : 1f);
            float rot = a.IsEnemy ? 190 : 10;
            Fx.Flash(Art.SlashTex, center, Color.Lerp(c, Color.white, 0.2f), big ? 5f : 3.8f, big ? 7.5f : 5.5f, 0.3f, rot, 3.5f);
            if (big) Fx.Flash(Art.SlashTex, center + Vector3.up * 0.3f, c, 4f, 6.5f, 0.35f, rot + 25, 3f);
            for (int i = 0; i < ts.Count; i++) { Fx.Impact(ts[i].Center, c, big ? 1.2f : 0.9f); impact(i); }
            Fx.Shake(big ? 0.7f : 0.4f);
            yield return Fx.HitStop(big ? 0.09f : 0.05f);
            yield return new WaitForSeconds(0.1f);
            yield return Return(a, home, 0.25f);
        }

        static IEnumerator Punch(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool meteor)
        {
            var t = ts[0];
            var home = a.Body.position;
            yield return Windup(a, meteor ? 0.25f : 0.15f);
            if (meteor)
            {
                // Leap high, then drop onto the target fist first.
                var apex = Toward(a, t, 1.2f) + Vector3.up * 3f;
                Sfx.Play(Sfx.Whoosh, 0.8f);
                yield return MoveBody(a, apex + (a.Body.position - a.Center), 0.25f, Ease.OutCubic);
                Fx.Flash(Art.GlowTex, a.Center, c, 1f, 2.5f, 0.2f, 0, 3f);
                yield return MoveBody(a, Toward(a, t, 1.1f) + (a.Body.position - a.Center), 0.12f, Ease.InCubic);
            }
            else yield return DashTo(a, Toward(a, t, 1.2f), 0.13f);
            Fx.Impact(t.Center, c, meteor ? 1.6f : 1f);
            Fx.GroundRing(t.Feet, c, 0.5f, meteor ? 6f : 3.5f, 0.4f, 2.5f);
            if (meteor) Fx.Burst(Fx.Kind.Debris, t.Feet, Palette.Parchment, 16, 6f, 0.3f, 0.9f, 90, 140, 0.4f, 0.5f, 400);
            Fx.Burst(Fx.Kind.Smoke, t.Feet, new Color(0.25f, 0.22f, 0.2f, 0.6f), 8, 1.5f, 1.2f, 0.9f, 90, 160, 0.6f);
            Sfx.Play(meteor ? Sfx.Boom : Sfx.HeavyHit, 0.9f);
            impact(0);
            Fx.Shake(meteor ? 0.8f : 0.4f);
            yield return Fx.HitStop(meteor ? 0.1f : 0.06f);
            yield return new WaitForSeconds(0.1f);
            yield return Return(a, home, 0.25f);
        }

        static IEnumerator Quake(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var home = a.Body.position;
            yield return MoveBody(a, home + Vector3.up * 0.8f, 0.2f, Ease.OutCubic);
            yield return MoveBody(a, home, 0.1f, Ease.InCubic);
            Sfx.Play(Sfx.Boom, 0.9f);
            Fx.Shake(0.8f);
            Fx.GroundRing(a.Feet, c, 1f, 9f, 0.6f, 2.2f);
            yield return new WaitForSeconds(0.15f);
            for (int i = 0; i < ts.Count; i++)
            {
                Fx.Burst(Fx.Kind.Debris, ts[i].Feet, c, 10, 5f, 0.25f, 0.8f, 90, 120, 0.4f, 0.5f, 300);
                Fx.Burst(Fx.Kind.Smoke, ts[i].Feet, new Color(0.3f, 0.27f, 0.24f, 0.6f), 6, 1.5f, 1.1f, 0.8f, 90, 160, 0.5f);
                Fx.Impact(ts[i].Center, c, 0.9f);
                impact(i);
            }
            yield return Fx.HitStop(0.06f);
        }

        static IEnumerator Rampage(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            // The boss roars: red pulse, then shockwaves roll over the whole team.
            var b = Still(a) ? null : a.Body; var s = a.Body.localScale;
            Sfx.Play(Sfx.Ult, 0.49f, 0.6f);
            Fx.Flash(Art.GlowTex, a.Center, Palette.Ember, 2f, 7f, 0.5f, 0, 2.5f);
            yield return Tween.Value(0.35f, k => { if (b) b.localScale = s * (1 + 0.12f * Mathf.Sin(k * Mathf.PI)); }, Ease.Linear);
            Fx.Shake(0.6f);
            for (int w = 0; w < 2; w++)
            {
                Fx.GroundRing(a.Feet, c, 1f, 14f, 0.6f, 2.5f);
                yield return new WaitForSeconds(0.18f);
            }
            Sfx.Play(Sfx.Boom, 0.8f);
            for (int i = 0; i < ts.Count; i++) { Fx.Impact(ts[i].Center, c, 1.1f); impact(i); }
            Fx.Shake(0.7f);
            yield return Fx.HitStop(0.08f);
        }

        // ---------- ranged ----------

        static IEnumerator Arrow(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool volt)
        {
            var t = ts[0];
            yield return Windup(a, 0.2f);
            Sfx.Play(Sfx.Whoosh, 0.7f, 1.4f);
            yield return Fx.Projectile(a.Center, t.Center, c, 0.9f, 0.2f, 0.25f, Fx.Kind.Spark, Art.SparkTex);
            Fx.Impact(t.Center, c);
            Sfx.Play(Sfx.Hit, 0.7f, 1.2f);
            impact(0);
            if (volt)
            {
                Sfx.Play(Sfx.Zap, 0.7f);
                App.I.StartCoroutine(Fx.Bolt(t.Top + Vector3.up * 2f, t.Center, c, 0.4f, 0.3f));
                Fx.Shake(0.3f);
            }
            yield return new WaitForSeconds(0.15f);
        }

        static IEnumerator Volt(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            var t = ts[0];
            yield return Charge(a, c, 0.24f);
            Sfx.Play(Sfx.Zap, 0.9f);
            App.I.StartCoroutine(Fx.Bolt(a.Center, t.Center, c, 0.45f, 0.35f, 14, 0.5f));
            yield return new WaitForSeconds(0.05f);
            Fx.Impact(t.Center, c, 1.1f);
            impact(0);
            Fx.Shake(0.3f);
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator ThunderRain(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.35f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Sfx.Play(Sfx.Zap, 0.8f, 0.9f + i * 0.08f);
                App.I.StartCoroutine(Fx.Bolt(t.Center + new Vector3(UnityEngine.Random.Range(-1f, 1f), 9f, 0), t.Center, c, 0.6f, 0.4f, 16, 0.6f));
                Fx.Impact(t.Center, c, 1.2f);
                Fx.GroundRing(t.Feet, c, 0.5f, 4f, 0.35f, 2.5f);
                impact(i);
                Fx.Shake(0.35f);
                yield return new WaitForSeconds(0.14f);
            }
            yield return new WaitForSeconds(0.25f);
        }

        static IEnumerator ArcStorm(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.4f);
            var home = a.Body.position;
            yield return MoveBody(a, home + Vector3.up * 0.8f, 0.2f, Ease.OutCubic);
            Sfx.Play(Sfx.Ult, 0.35f, 1.2f);
            // Lightning leaps from the caster to each enemy in turn, then all of them burst.
            var prev = a.Center;
            for (int i = 0; i < ts.Count; i++)
            {
                Sfx.Play(Sfx.Zap, 0.9f, 1f + i * 0.12f);
                App.I.StartCoroutine(Fx.Bolt(prev, ts[i].Center, c, 0.55f, 0.45f, 14, 0.6f));
                Fx.Impact(ts[i].Center, c, 1.2f);
                impact(i);
                Fx.Shake(0.3f);
                prev = ts[i].Center;
                yield return new WaitForSeconds(0.13f);
            }
            var center = Centroid(ts);
            Fx.Flash(Art.GlowTex, center, Color.white, 2f, 8f, 0.35f, 0, 3f);
            Fx.Burst(Fx.Kind.Spark, center, c, 40, 14f, 0.3f, 0.45f, 90, 360, 2f);
            Fx.Shake(0.5f);
            yield return Fx.HitStop(0.08f);
            yield return MoveBody(a, home, 0.25f, Ease.OutCubic);
        }

        static IEnumerator Fire(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool big)
        {
            yield return Charge(a, c, big ? 0.35f : 0.2f);
            var target = big ? Centroid(ts) : ts[0].Center;
            Sfx.Play(Sfx.Fire, 0.7f);
            yield return Fx.Projectile(a.Center, target, c, big ? 1.6f : 1f, big ? 0.38f : 0.28f, 0.9f, Fx.Kind.Ember);
            Sfx.Play(big ? Sfx.Boom : Sfx.HeavyHit, 0.8f);
            Fx.Flash(Art.GlowTex, target, Palette.Hex("#FFD7A0"), 1f, big ? 7f : 3.5f, 0.35f, 0, 3.5f);
            Fx.Burst(Fx.Kind.Ember, target, c, big ? 60 : 25, big ? 7f : 5f, 0.28f, 0.9f, 90, 360, big ? 1.2f : 0.4f);
            Fx.Burst(Fx.Kind.Smoke, target, new Color(0.18f, 0.12f, 0.1f, 0.7f), big ? 14 : 6, 1.6f, 1.6f, 1.1f, 90, 360, big ? 1.2f : 0.4f);
            for (int i = 0; i < ts.Count; i++) { Fx.Impact(ts[i].Center, c, big ? 1.1f : 1f); impact(i); }
            Fx.Shake(big ? 0.6f : 0.3f);
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator Meteor(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.45f);
            var center = Centroid(ts);
            var start = center + new Vector3(4.5f, 9f, 0);
            Sfx.Play(Sfx.Fire, 0.9f, 0.7f);
            var rock = Fx.GlowSprite(Art.GlowTex, start, c, 2.4f, 0, 3.5f, Fx.OrderFx + 2);
            yield return Tween.Value(0.55f, k =>
            {
                if (!rock) return;
                var p = Vector3.Lerp(start, center, k);
                rock.transform.position = p;
                Fx.Burst(Fx.Kind.Ember, p, c, 4, 1.5f, 0.6f, 0.5f, 0, 360, 0.6f);
                Fx.Burst(Fx.Kind.Smoke, p, new Color(0.15f, 0.1f, 0.08f, 0.6f), 1, 0.5f, 1.4f, 0.8f, 0, 360, 0.5f);
            }, Ease.InQuad);
            if (rock) UnityEngine.Object.Destroy(rock.gameObject);
            Sfx.Play(Sfx.Boom, 1f);
            Fx.Flash(Art.GlowTex, center, Color.white, 2f, 12f, 0.4f, 0, 4f);
            Fx.Flash(Art.RingTex, center, c, 1f, 13f, 0.6f, 0, 3f);
            Fx.Burst(Fx.Kind.Debris, center, Palette.Ember, 30, 9f, 0.35f, 1f, 90, 160, 1f, 0.5f, 500);
            Fx.Burst(Fx.Kind.Ember, center, c, 80, 9f, 0.28f, 1.2f, 90, 360, 1.5f);
            Fx.Burst(Fx.Kind.Smoke, center, new Color(0.2f, 0.14f, 0.1f, 0.75f), 20, 2.5f, 2f, 1.4f, 90, 360, 1.5f);
            for (int i = 0; i < ts.Count; i++) { Fx.Impact(ts[i].Center, c, 1.3f); impact(i); }
            Fx.Shake(1.1f);
            yield return Fx.HitStop(0.12f);
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator Ice(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool lance)
        {
            yield return Charge(a, c, 0.22f);
            Sfx.Play(Sfx.Ice, 0.7f);
            yield return Each(ts, i => IceOne(a, ts[i], c, () => impact(i), lance));
        }

        static IEnumerator IceOne(IFxUnit a, IFxUnit t, Color c, Action hit, bool lance)
        {
            yield return Fx.Projectile(a.Center, t.Center, c, lance ? 1.6f : 1f, lance ? 0.16f : 0.24f, lance ? 0.1f : 0.4f, Fx.Kind.Frost, Art.ShardTex);
            Fx.Impact(t.Center, c, lance ? 1.3f : 1f);
            Fx.Burst(Fx.Kind.Frost, t.Center, Color.Lerp(c, Color.white, 0.4f), lance ? 26 : 14, 6f, 0.35f, 0.7f, 90, 360, 0.3f, 0.5f, 300);
            Fx.Flash(Art.HexTex, t.Center, c, 1.4f, 2.4f, 0.45f, 0, 1.8f);
            Sfx.Play(Sfx.Hit, 0.6f, 1.3f);
            hit();
            Fx.Shake(lance ? 0.45f : 0.25f);
            if (lance) yield return Fx.HitStop(0.06f);
            yield return new WaitForSeconds(0.15f);
        }

        static IEnumerator Blizzard(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.4f);
            var center = Centroid(ts);
            Sfx.Play(Sfx.Ice, 0.9f, 0.8f);
            for (int w = 0; w < 10; w++)
            {
                var p = center + new Vector3(UnityEngine.Random.Range(-4.5f, 4.5f), 6f, 0);
                Fx.Burst(Fx.Kind.Frost, p, Color.Lerp(c, Color.white, 0.5f), 6, 9f, 0.35f, 0.7f, -100, 30, 0.6f, 0.3f, 200);
                yield return new WaitForSeconds(0.05f);
            }
            Sfx.Play(Sfx.Ice, 1f, 0.6f);
            for (int i = 0; i < ts.Count; i++)
            {
                Fx.Flash(Art.HexTex, ts[i].Center, c, 1.5f, 3f, 0.6f, 0, 2f);
                Fx.Impact(ts[i].Center, c, 1.1f);
                impact(i);
            }
            Fx.Flash(Art.RingTex, center, c, 2f, 11f, 0.55f, 0, 2.5f);
            Fx.Shake(0.6f);
            yield return Fx.HitStop(0.07f);
        }

        static IEnumerator Petals(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Windup(a, 0.18f);
            Sfx.Play(Sfx.Whoosh, 0.6f, 1.3f);
            yield return Each(ts, i => PetalsOne(a, ts[i], c, () => impact(i)));
        }

        static IEnumerator PetalsOne(IFxUnit a, IFxUnit t, Color c, Action hit)
        {
            // Petals in the hunter's own colour, lightened: crimson for Yuna, rose for Odette.
            var petal = Color.Lerp(c, Color.white, 0.35f);
            for (int i = 0; i < 8; i++)
            {
                Fx.Burst(Fx.Kind.Petal, Vector3.Lerp(a.Center, t.Center, i / 8f), petal, 4, 2.5f, 0.35f, 0.7f, 0, 360, 0.4f, 0.5f, 360);
                yield return new WaitForSeconds(0.025f);
            }
            Fx.Flash(Art.SlashTex, t.Center, petal, 2f, 3f, 0.25f, 30, 3f);
            Fx.Flash(Art.SlashTex, t.Center, petal, 2f, 3f, 0.25f, 150, 3f);
            Fx.Burst(Fx.Kind.Petal, t.Center, petal, 20, 5f, 0.35f, 0.9f, 90, 360, 0.3f, 0.5f, 420);
            Fx.Impact(t.Center, c);
            Sfx.Play(Sfx.Slash, 0.8f, 1.2f);
            hit();
            yield return new WaitForSeconds(0.15f);
        }

        static IEnumerator Spirit(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.22f);
            Sfx.Play(Sfx.Whoosh, 0.6f, 0.8f);
            yield return Each(ts, i => SpiritOne(a, ts[i], c, () => impact(i)));
        }

        static IEnumerator SpiritOne(IFxUnit a, IFxUnit t, Color c, Action hit)
        {
            var wisps = new List<Coroutine>();
            for (int i = 0; i < 3; i++)
            {
                var off = new Vector3((i - 1) * 0.6f, 0.2f, 0);
                wisps.Add(App.I.StartCoroutine(Fx.Projectile(a.Center + off, t.Center, c, 0.7f, 0.3f + i * 0.06f, 1.2f + i * 0.3f, Fx.Kind.Glow)));
            }
            yield return new WaitForSeconds(0.42f);
            Fx.Impact(t.Center, c, 1.1f);
            Sfx.Play(Sfx.Hit, 0.7f, 0.8f);
            hit();
            yield return new WaitForSeconds(0.1f);
        }

        static IEnumerator Acid(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Windup(a, 0.2f);
            yield return Each(ts, i => AcidOne(a, ts[i], c, () => impact(i)));
        }

        static IEnumerator AcidOne(IFxUnit a, IFxUnit t, Color c, Action hit)
        {
            yield return Fx.Projectile(a.Center, t.Center, c, 0.9f, 0.32f, 1.2f, Fx.Kind.Glow);
            Fx.Burst(Fx.Kind.Glow, t.Center, c, 20, 4f, 0.45f, 0.7f, -90, 220, 0.3f);
            Fx.Burst(Fx.Kind.Smoke, t.Center, c.WithA(0.45f), 6, 1f, 1.1f, 0.9f, 90, 120, 0.3f);
            Fx.Impact(t.Center, c, 0.8f);
            Sfx.Play(Sfx.Fire, 0.5f, 1.5f);
            hit();
            yield return new WaitForSeconds(0.15f);
        }

        static IEnumerator Hell(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.3f);
            Sfx.Play(Sfx.Fire, 0.9f, 0.7f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Burst(Fx.Kind.Ember, t.Feet, c, 40, 7f, 0.3f, 0.8f, 90, 40, 0.8f);
                Fx.Burst(Fx.Kind.Smoke, t.Feet, new Color(0.15f, 0.05f, 0.12f, 0.7f), 8, 3f, 1.3f, 0.9f, 90, 50, 0.6f);
                Fx.Flash(Art.GlowTex, t.Center, c, 1f, 3.5f, 0.35f, 0, 3f);
                Fx.Impact(t.Center, c, 0.9f);
                impact(i);
                yield return new WaitForSeconds(0.08f);
            }
            Fx.Shake(0.5f);
            yield return new WaitForSeconds(0.2f);
        }

        static IEnumerator Verdict(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact)
        {
            yield return Charge(a, c, 0.45f);
            Sfx.Play(Sfx.Ult, 0.42f, 1.3f);
            var pillars = new List<LineRenderer>();
            foreach (var t in ts)
            {
                var lr = Fx.Line(Art.BeamTex, c, 0.1f, 2, 3.5f);
                lr.SetPosition(0, t.Center + Vector3.up * 12f); lr.SetPosition(1, t.Feet);
                pillars.Add(lr);
            }
            yield return Tween.Value(0.35f, k => { foreach (var p in pillars) if (p) p.widthMultiplier = Mathf.Lerp(0.1f, 2.2f, k); }, Ease.OutExpo);
            Sfx.Play(Sfx.Boom, 0.9f);
            for (int i = 0; i < ts.Count; i++)
            {
                Fx.Impact(ts[i].Center, c, 1.3f);
                Fx.GroundRing(ts[i].Feet, c, 0.5f, 5f, 0.45f, 2.5f);
                impact(i);
            }
            Fx.Shake(0.8f);
            yield return Fx.HitStop(0.1f);
            yield return Tween.Value(0.3f, k => { foreach (var p in pillars) if (p) p.widthMultiplier = Mathf.Lerp(2.2f, 0f, k); }, Ease.InQuad);
            foreach (var p in pillars) if (p) UnityEngine.Object.Destroy(p.gameObject);
        }

        // ---------- support ----------

        static IEnumerator Heal(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool big)
        {
            yield return Charge(a, c, big ? 0.4f : 0.25f);
            Sfx.Play(Sfx.Heal, 0.8f);
            if (big)
            {
                var center = Centroid(ts);
                Fx.Flash(Art.RingTex, center, c, 1f, 12f, 0.9f, 0, 2.2f);
                Fx.Flash(Art.HexTex, center, c, 3f, 8f, 0.9f, 0, 1.2f);
            }
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                Fx.Flash(Art.GlowTex, t.Center, c, 1f, 3.2f, 0.5f, 0, 2f);
                Fx.Burst(Fx.Kind.Plus, t.Feet + Vector3.up * 0.5f, Color.Lerp(c, Color.white, 0.3f), big ? 10 : 6, 1.8f, 0.35f, 1f, 90, 50, 0.8f);
                Fx.Burst(Fx.Kind.Ember, t.Feet, c, 14, 2.5f, 0.18f, 1f, 90, 40, 0.8f);
                impact(i);
            }
            yield return new WaitForSeconds(0.35f);
        }

        static IEnumerator Shield(IFxUnit a, List<IFxUnit> ts, Color c, Action<int> impact, bool big)
        {
            if (big)
            {
                var home = a.Body.position;
                yield return MoveBody(a, home + Vector3.up * 0.6f, 0.18f, Ease.OutCubic);
                yield return MoveBody(a, home, 0.1f, Ease.InCubic);
                Fx.Shake(0.5f);
                Sfx.Play(Sfx.HeavyHit, 0.8f, 0.7f);
                Fx.GroundRing(a.Feet, c, 1f, 12f, 0.6f, 2.5f);
            }
            else yield return Charge(a, c, 0.22f);
            Sfx.Play(Sfx.Shield, 0.8f);
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                var hex = Fx.GlowSprite(Art.HexTex, t.Center, c, 0.5f, 0, 2.2f);
                App.I.StartCoroutine(HexPulse(hex, big ? 3.6f : 3f));
                impact(i);
            }
            yield return new WaitForSeconds(0.45f);
        }

        static IEnumerator HexPulse(SpriteRenderer hex, float size)
        {
            yield return Tween.Value(0.25f, k => { if (hex) hex.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, size, k); }, Ease.OutBack);
            yield return new WaitForSeconds(0.35f);
            yield return Tween.Fade(hex, 0, 0.4f);
            if (hex) UnityEngine.Object.Destroy(hex.gameObject);
        }

        static Vector3 Centroid(List<IFxUnit> ts)
        {
            var c = Vector3.zero;
            foreach (var t in ts) c += t.Center;
            return ts.Count > 0 ? c / ts.Count : Vector3.zero;
        }
    }
}
